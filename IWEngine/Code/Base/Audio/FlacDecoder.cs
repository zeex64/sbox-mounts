namespace IWEngine.Audio;

/// <summary>
/// Pure managed RFC 9639 FLAC audio decoder producing 16-bit little-endian interleaved PCM.
/// Supports both standard <c>fLaC</c>-framed streams and raw FLAC frame sequences as stored in BO2 sound banks.
/// </summary>
internal static class FlacDecoder
{
	public readonly record struct DecodedPcm( byte[] Pcm16, int SampleRate, int Channels );

	static readonly int[] SampleRateTable = [0, 88200, 176400, 192000, 8000, 16000, 22050, 24000, 32000, 44100, 48000, 96000];
	static readonly int[] SampleSizeTable = [0, 8, 12, 0, 16, 20, 24, 0];

	public static DecodedPcm Decode( ReadOnlySpan<byte> data, int fallbackSampleRate = 48000, int fallbackChannels = 1 )
	{
		var reader = new BitReader( data );
		int streamSampleRate = fallbackSampleRate;
		int streamChannels = fallbackChannels;
		int streamBitsPerSample = 16;

		// Optional "fLaC" header + metadata blocks
		if ( data.Length >= 4 && data[0] == 'f' && data[1] == 'L' && data[2] == 'a' && data[3] == 'C' )
		{
			reader.SkipBytes( 4 );
			bool isLast = false;
			while ( !isLast && reader.BytesRemaining >= 4 )
			{
				isLast = reader.ReadBits( 1 ) != 0;
				int blockType = (int)reader.ReadBits( 7 );
				int blockLen = (int)reader.ReadBits( 24 );
				if ( blockLen > reader.BytesRemaining )
					break;

				if ( blockType == 0 && blockLen >= 18 ) // STREAMINFO
				{
					int startByte = reader.BytePosition;
					reader.ReadBits( 16 ); // minBlockSize
					reader.ReadBits( 16 ); // maxBlockSize
					reader.ReadBits( 24 ); // minFrameSize
					reader.ReadBits( 24 ); // maxFrameSize
					streamSampleRate = (int)reader.ReadBits( 20 );
					streamChannels = (int)reader.ReadBits( 3 ) + 1;
					streamBitsPerSample = (int)reader.ReadBits( 5 ) + 1;
					int consumed = reader.BytePosition - startByte;
					if ( blockLen > consumed )
						reader.SkipBytes( blockLen - consumed );
				}
				else
				{
					reader.SkipBytes( blockLen );
				}
			}
		}

		using var output = new MemoryStream( Math.Max( data.Length * 3, 4096 ) );
		int[][] channelsBuf = null;
		int outSampleRate = streamSampleRate;
		int outChannels = streamChannels;

		while ( reader.BytesRemaining >= 6 )
		{
			reader.AlignToByte();
			if ( !SeekFrameSync( ref reader ) )
				break;

			// 14-bit sync (0x3FFE) already verified; read sync + reserved + blocking strategy
			uint sync = reader.ReadBits( 14 );
			if ( sync != 0x3FFE ) break;
			uint reserved0 = reader.ReadBits( 1 );
			if ( reserved0 != 0 ) break;
			uint blockingStrategy = reader.ReadBits( 1 );

			int bsCode = (int)reader.ReadBits( 4 );
			int srCode = (int)reader.ReadBits( 4 );
			int chAssign = (int)reader.ReadBits( 4 );
			int ssCode = (int)reader.ReadBits( 3 );
			reader.ReadBits( 1 ); // reserved

			// Frame / sample number (UTF-8 coded)
			ReadUtf8Number( ref reader );

			int blockSize = bsCode switch
			{
				1 => 192,
				>= 2 and <= 5 => 576 << (bsCode - 2),
				6 => (int)reader.ReadBits( 8 ) + 1,
				7 => (int)reader.ReadBits( 16 ) + 1,
				>= 8 and <= 15 => 256 << (bsCode - 8),
				_ => 0,
			};
			if ( blockSize <= 0 || blockSize > 65536 ) break;

			int sampleRate = srCode switch
			{
				0 => streamSampleRate,
				>= 1 and <= 11 => SampleRateTable[srCode],
				12 => (int)reader.ReadBits( 8 ) * 1000,
				13 => (int)reader.ReadBits( 16 ),
				14 => (int)reader.ReadBits( 16 ) * 10,
				_ => streamSampleRate,
			};
			if ( sampleRate > 0 ) outSampleRate = sampleRate;

			int chCount = chAssign < 8 ? chAssign + 1 : (chAssign <= 10 ? 2 : 0);
			if ( chCount <= 0 ) break;
			outChannels = chCount;

			int bitsPerSample = ssCode == 0 ? streamBitsPerSample : SampleSizeTable[ssCode];
			if ( bitsPerSample <= 0 ) bitsPerSample = 16;

			reader.ReadBits( 8 ); // header CRC-8

			if ( channelsBuf == null || channelsBuf.Length != chCount || channelsBuf[0].Length < blockSize )
			{
				channelsBuf = new int[chCount][];
				for ( int c = 0; c < chCount; c++ )
					channelsBuf[c] = new int[Math.Max( blockSize, 4096 )];
			}

			bool frameOk = true;
			for ( int c = 0; c < chCount; c++ )
			{
				int subBits = bitsPerSample;
				if ( (chAssign == 8 && c == 1) || (chAssign == 9 && c == 0) || (chAssign == 10 && c == 1) )
					subBits++;

				if ( !DecodeSubframe( ref reader, channelsBuf[c], blockSize, subBits ) )
				{
					frameOk = false;
					break;
				}
			}

			if ( !frameOk ) break;

			// Stereo decorrelation
			if ( chCount == 2 )
			{
				var ch0 = channelsBuf[0];
				var ch1 = channelsBuf[1];
				if ( chAssign == 8 ) // left-side
				{
					for ( int i = 0; i < blockSize; i++ )
						ch1[i] = ch0[i] - ch1[i];
				}
				else if ( chAssign == 9 ) // right-side
				{
					for ( int i = 0; i < blockSize; i++ )
						ch0[i] = ch0[i] + ch1[i];
				}
				else if ( chAssign == 10 ) // mid-side
				{
					for ( int i = 0; i < blockSize; i++ )
					{
						int mid = ch0[i];
						int side = ch1[i];
						mid = (mid << 1) | (side & 1);
						ch0[i] = (mid + side) >> 1;
						ch1[i] = (mid - side) >> 1;
					}
				}
			}

			// Align and skip 16-bit frame CRC
			reader.AlignToByte();
			if ( reader.BytesRemaining >= 2 )
				reader.ReadBits( 16 );

			// Write interleaved 16-bit signed PCM
			int shiftDown = bitsPerSample > 16 ? bitsPerSample - 16 : 0;
			int shiftUp = bitsPerSample < 16 ? 16 - bitsPerSample : 0;
			var framePcm = new byte[blockSize * chCount * 2];
			int dst = 0;
			for ( int i = 0; i < blockSize; i++ )
			{
				for ( int c = 0; c < chCount; c++ )
				{
					int s = channelsBuf[c][i];
					if ( shiftDown > 0 ) s >>= shiftDown;
					else if ( shiftUp > 0 ) s <<= shiftUp;
					short pcm16 = (short)Math.Clamp( s, short.MinValue, short.MaxValue );
					framePcm[dst++] = (byte)(pcm16 & 0xFF);
					framePcm[dst++] = (byte)((pcm16 >> 8) & 0xFF);
				}
			}
			output.Write( framePcm, 0, framePcm.Length );
		}

		return new DecodedPcm( output.ToArray(), outSampleRate > 0 ? outSampleRate : fallbackSampleRate, Math.Max( 1, outChannels ) );
	}

	static bool SeekFrameSync( ref BitReader reader )
	{
		while ( reader.BytesRemaining >= 2 )
		{
			byte b0 = reader.PeekByte( 0 );
			byte b1 = reader.PeekByte( 1 );
			if ( b0 == 0xFF && (b1 & 0xFC) == 0xF8 )
				return true;
			reader.SkipBytes( 1 );
		}
		return false;
	}

	static bool DecodeSubframe( ref BitReader reader, int[] dest, int blockSize, int bitsPerSample )
	{
		if ( reader.BitsRemaining < 8 ) return false;
		uint pad = reader.ReadBits( 1 );
		if ( pad != 0 ) return false;

		int type = (int)reader.ReadBits( 6 );
		int wastedBits = 0;
		if ( reader.ReadBits( 1 ) != 0 )
		{
			wastedBits = 1;
			while ( reader.BitsRemaining > 0 && reader.ReadBits( 1 ) == 0 )
				wastedBits++;
		}
		int effBits = Math.Max( 1, bitsPerSample - wastedBits );

		if ( type == 0 ) // CONSTANT
		{
			int val = reader.ReadSignedBits( effBits );
			for ( int i = 0; i < blockSize; i++ ) dest[i] = val;
		}
		else if ( type == 1 ) // VERBATIM
		{
			for ( int i = 0; i < blockSize; i++ )
				dest[i] = reader.ReadSignedBits( effBits );
		}
		else if ( type is >= 8 and <= 12 ) // FIXED
		{
			int order = type - 8;
			for ( int i = 0; i < order; i++ )
				dest[i] = reader.ReadSignedBits( effBits );

			if ( !DecodeResidual( ref reader, dest, blockSize, order ) )
				return false;

			RestoreFixed( dest, blockSize, order );
		}
		else if ( type is >= 32 and <= 63 ) // LPC
		{
			int order = (type - 32) + 1;
			for ( int i = 0; i < order; i++ )
				dest[i] = reader.ReadSignedBits( effBits );

			int qlpPrecision = (int)reader.ReadBits( 4 ) + 1;
			if ( qlpPrecision == 16 ) return false;
			int qlpShift = reader.ReadSignedBits( 5 );

			Span<int> coefs = stackalloc int[32];
			for ( int i = 0; i < order; i++ )
				coefs[i] = reader.ReadSignedBits( qlpPrecision );

			if ( !DecodeResidual( ref reader, dest, blockSize, order ) )
				return false;

			RestoreLpc( dest, blockSize, order, coefs, qlpShift );
		}
		else
		{
			return false;
		}

		if ( wastedBits > 0 )
		{
			for ( int i = 0; i < blockSize; i++ )
				dest[i] <<= wastedBits;
		}

		return true;
	}

	static bool DecodeResidual( ref BitReader reader, int[] dest, int blockSize, int predictorOrder )
	{
		if ( reader.BitsRemaining < 6 ) return false;
		int method = (int)reader.ReadBits( 2 );
		if ( method > 1 ) return false;

		int paramBits = method == 0 ? 4 : 5;
		int escapeCode = method == 0 ? 15 : 31;
		int partitionOrder = (int)reader.ReadBits( 4 );
		int numPartitions = 1 << partitionOrder;
		int samplesPerPartition = blockSize >> partitionOrder;

		int sampleIdx = predictorOrder;
		for ( int p = 0; p < numPartitions; p++ )
		{
			int count = p == 0 ? (samplesPerPartition - predictorOrder) : samplesPerPartition;
			if ( count < 0 || sampleIdx + count > blockSize ) return false;

			int riceParam = (int)reader.ReadBits( paramBits );
			if ( riceParam == escapeCode )
			{
				int rawBits = (int)reader.ReadBits( 5 );
				for ( int i = 0; i < count; i++ )
					dest[sampleIdx++] = rawBits > 0 ? reader.ReadSignedBits( rawBits ) : 0;
			}
			else
			{
				for ( int i = 0; i < count; i++ )
				{
					uint q = reader.ReadUnary();
					uint r = riceParam > 0 ? reader.ReadBits( riceParam ) : 0;
					uint u = (q << riceParam) | r;
					dest[sampleIdx++] = (int)((u >> 1) ^ (uint)-(int)(u & 1));
				}
			}
		}

		return true;
	}

	static void RestoreFixed( int[] data, int n, int order )
	{
		switch ( order )
		{
			case 0: break;
			case 1:
				for ( int i = 1; i < n; i++ ) data[i] += data[i - 1];
				break;
			case 2:
				for ( int i = 2; i < n; i++ ) data[i] += 2 * data[i - 1] - data[i - 2];
				break;
			case 3:
				for ( int i = 3; i < n; i++ ) data[i] += 3 * data[i - 1] - 3 * data[i - 2] + data[i - 3];
				break;
			case 4:
				for ( int i = 4; i < n; i++ ) data[i] += 4 * data[i - 1] - 6 * data[i - 2] + 4 * data[i - 3] - data[i - 4];
				break;
		}
	}

	static void RestoreLpc( int[] data, int n, int order, ReadOnlySpan<int> coefs, int shift )
	{
		for ( int i = order; i < n; i++ )
		{
			long sum = 0;
			for ( int j = 0; j < order; j++ )
				sum += (long)coefs[j] * data[i - j - 1];
			data[i] += (int)(sum >> shift);
		}
	}

	static ulong ReadUtf8Number( ref BitReader reader )
	{
		uint first = reader.ReadBits( 8 );
		if ( (first & 0x80) == 0 ) return first;
		int extra = 0;
		uint mask = 0x40;
		while ( (first & mask) != 0 && extra < 6 )
		{
			extra++;
			mask >>= 1;
		}
		ulong val = first & (mask - 1);
		for ( int i = 0; i < extra; i++ )
			val = (val << 6) | (reader.ReadBits( 8 ) & 0x3Fu);
		return val;
	}

	ref struct BitReader
	{
		readonly ReadOnlySpan<byte> _data;
		int _bytePos;
		int _bitPos;

		public BitReader( ReadOnlySpan<byte> data )
		{
			_data = data;
			_bytePos = 0;
			_bitPos = 0;
		}

		public int BytePosition => _bytePos;
		public int BytesRemaining => _data.Length - _bytePos;
		public int BitsRemaining => (_data.Length - _bytePos) * 8 - _bitPos;

		public byte PeekByte( int offset ) => _bytePos + offset < _data.Length ? _data[_bytePos + offset] : (byte)0;

		public void SkipBytes( int count )
		{
			_bytePos = Math.Min( _data.Length, _bytePos + count );
			_bitPos = 0;
		}

		public void AlignToByte()
		{
			if ( _bitPos != 0 )
			{
				_bytePos++;
				_bitPos = 0;
			}
		}

		public uint ReadBits( int count )
		{
			uint result = 0;
			while ( count > 0 )
			{
				if ( _bytePos >= _data.Length ) return result << count;
				int avail = 8 - _bitPos;
				int take = Math.Min( count, avail );
				int shift = avail - take;
				uint bits = (uint)((_data[_bytePos] >> shift) & ((1 << take) - 1));
				result = (result << take) | bits;
				_bitPos += take;
				if ( _bitPos == 8 )
				{
					_bitPos = 0;
					_bytePos++;
				}
				count -= take;
			}
			return result;
		}

		public int ReadSignedBits( int count )
		{
			uint u = ReadBits( count );
			int shift = 32 - count;
			return (int)(u << shift) >> shift;
		}

		public uint ReadUnary()
		{
			uint zeros = 0;
			while ( _bytePos < _data.Length )
			{
				byte b = _data[_bytePos];
				int mask = 1 << (7 - _bitPos);
				_bitPos++;
				if ( _bitPos == 8 )
				{
					_bitPos = 0;
					_bytePos++;
				}
				if ( (b & mask) != 0 )
					return zeros;
				zeros++;
			}
			return zeros;
		}
	}
}
