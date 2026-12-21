using System.Buffers.Binary;
using System.Text;

namespace Frostbite;

internal enum FrostbiteAudioCodec
{
	Unknown = 0,
	Pcm16BigEndian = 2,
	EaXas1 = 4,
	EaOpus = 14
}

internal sealed class DecodedAudioStream
{
	public FrostbiteAudioCodec Codec;
	public int Channels;
	public int SampleRate;
	public byte[] Pcm16LittleEndian;
	public List<ReadOnlyMemory<byte>> OpusPackets;
}

/// <summary>
/// Parses Frostbite NewWave sound banks (0xB2C465F6, SBle/SBbe) and decodes EA SPS audio streams
/// natively in pure C# (EA XAS1 ADPCM, EA Opus raw packet extraction, and PCM16BE).
/// </summary>
internal static class AudioResource
{
	public const uint NewWaveBankResourceTypeHash = 0xB2C465F6;

	const uint DatasetMagic = 0x44534554; // 'DSET'
	const uint HashChunks = 0x3191B1B7; // fnv1("Chunks")
	const uint HashSegments = 0x00E1DE93; // fnv1("Segments")
	const uint HashVariations = 0x77E59EAF; // fnv1("Variations")

	const uint FieldChunkId = 0xF4369173;
	const uint FieldSegmentOffset = 0xE8E591DD;
	const uint FieldMemoryChunk = 0x4E5B3721;
	const uint FieldStreamChunk = 0x678C1CBC;
	const uint FieldFirstSegment = 0xE4660A62;

	// Standard EA XAS v1 ADPCM predictor filter table (fixed-point / 256)
	static readonly int[,] XasCoefs =
	{
		{ 0, 0 },
		{ 240, 0 },
		{ 460, -208 },
		{ 392, -220 }
	};

	public static DecodedAudioStream TryDecodeBank( FrostbiteData data, NativeAsset bankResource )
	{
		var bytes = data.ReadAsset( bankResource );
		if ( bytes is null || bytes.Length < 0x30 ) return null;

		bool little;
		if ( bytes[0] == (byte)'S' && bytes[1] == (byte)'B' && bytes[2] == (byte)'l' && bytes[3] == (byte)'e' )
			little = true;
		else if ( bytes[0] == (byte)'S' && bytes[1] == (byte)'B' && bytes[2] == (byte)'b' && bytes[3] == (byte)'e' )
			little = false;
		else
			return null;

		var r = new BankSpanReader( bytes, little );
		ushort datasetCount = r.U16( 10 );
		uint tableOff = r.U32( 24 );
		uint dataOff = r.U32( 32 );
		if ( datasetCount == 0 || datasetCount > 64 || tableOff + datasetCount * 8 > (uint)bytes.Length )
			return null;

		var chunkGuids = new List<Guid>();
		var segmentOffsets = new List<(uint Offset, uint Flag)>();
		var variations = new List<(uint MemChunk, uint StreamChunk, uint FirstSeg)>();

		for ( int i = 0; i < datasetCount; i++ )
		{
			uint dsAddr = r.U32( (int)tableOff + i * 8 );
			if ( dsAddr + 0x48 > (uint)bytes.Length || r.U32( (int)dsAddr ) != DatasetMagic ) continue;

			uint nameHash = r.U32( (int)dsAddr + 8 );
			uint count = r.U32( (int)dsAddr + 0x38 );
			ushort fieldCount = r.U16( (int)dsAddr + 0x3C );
			ushort fieldOff = r.U16( (int)dsAddr + 0x40 );
			if ( count == 0 || count > 65536 || fieldCount > 128 ) continue;

			var fields = new Dictionary<uint, (byte Type, ulong[] Vals, Guid[] Guids)>();
			for ( int f = 0; f < fieldCount; f++ )
			{
				int fp = (int)dsAddr + fieldOff + f * 24;
				if ( fp + 24 > bytes.Length ) break;
				uint fh = r.U32( fp );
				byte ft = bytes[fp + 4];
				byte st = bytes[fp + 5];
				short p1 = (short)r.U16( fp + 6 );
				long p2 = (long)r.U64( fp + 8 );
				uint tbl = r.U32( fp + 16 );

				var vals = new ulong[count];
				Guid[] guids = ft == 8 ? new Guid[count] : null;
				bool ok = true;
				for ( uint row = 0; row < count; row++ )
				{
					long raw;
					if ( st == 0 ) raw = p2;
					else if ( st == 1 ) raw = p2 + (long)p1 * row;
					else if ( st == 2 )
					{
						int shift = p1 & 0xFF;
						int sz = (p1 >> 8) & 0xFF;
						if ( sz < 1 || sz > 8 ) { ok = false; break; }
						raw = p2 + (long)(r.ReadUnsigned( (int)(tbl + (uint)(sz * row)), sz ) << shift);
					}
					else if ( st == 3 )
					{
						int bits = p1 & 0xFF;
						int sz = (p1 >> 8) & 0xFF;
						if ( bits < 1 || bits > 8 || sz < 1 || sz > 8 || p2 < 0 ) { ok = false; break; }
						long bitAddr = tbl + p2 * sz + (long)row * bits / 8;
						int selected = (bytes[(int)bitAddr] >> ((int)(row * bits) % 8)) & ((1 << bits) - 1);
						raw = (long)r.ReadUnsigned( (int)(tbl + selected * sz), sz );
					}
					else if ( st == 4 && (ft == 7 || ft == 8) ) raw = p2;
					else { ok = false; break; }

					vals[row] = (ulong)raw;
					if ( ft == 8 && raw > 0 )
					{
						int gp = (int)dataOff + (int)raw - 1;
						if ( gp + 16 <= bytes.Length ) guids[row] = r.ReadGuid( gp );
					}
				}
				if ( ok ) fields[fh] = (ft, vals, guids);
			}

			if ( fields.TryGetValue( FieldChunkId, out var cid ) && cid.Guids is not null )
			{
				chunkGuids.AddRange( cid.Guids );
			}
			else if ( fields.TryGetValue( FieldSegmentOffset, out var segF ) )
			{
				for ( int row = 0; row < count; row++ )
				{
					uint v = (uint)segF.Vals[row];
					segmentOffsets.Add( (v & 0xFFFFFFFCu, v & 3u) );
				}
			}
			else if ( fields.TryGetValue( FieldMemoryChunk, out var memF ) &&
				fields.TryGetValue( FieldStreamChunk, out var strF ) &&
				fields.TryGetValue( FieldFirstSegment, out var firstF ) )
			{
				for ( int row = 0; row < count; row++ )
					variations.Add( ((uint)memF.Vals[row] >> 1, (uint)strF.Vals[row] >> 1, (uint)firstF.Vals[row]) );
			}
		}

		if ( chunkGuids.Count == 0 ) return null;

		// Pick the first variation's chunk + segment offset
		int chunkIdx = 0;
		uint segOffset = segmentOffsets.Count > 0 ? segmentOffsets[0].Offset : 0;
		if ( variations.Count > 0 )
		{
			var v0 = variations[0];
			if ( v0.FirstSeg < (uint)segmentOffsets.Count )
			{
				var seg = segmentOffsets[(int)v0.FirstSeg];
				segOffset = seg.Offset;
				chunkIdx = seg.Flag != 0 && v0.StreamChunk < (uint)chunkGuids.Count
					? (int)v0.StreamChunk
					: (v0.MemChunk < (uint)chunkGuids.Count ? (int)v0.MemChunk : 0);
			}
			else
			{
				chunkIdx = v0.MemChunk < (uint)chunkGuids.Count ? (int)v0.MemChunk
					: (v0.StreamChunk < (uint)chunkGuids.Count ? (int)v0.StreamChunk : 0);
			}
		}

		var chunkAsset = data.FindChunk( chunkGuids[chunkIdx] );
		if ( chunkAsset is not null )
		{
			var decoded = DecodeSps( data.ReadAsset( chunkAsset ), (int)segOffset );
			if ( decoded is not null ) return decoded;
		}

		// Fallback: try remaining chunks at offset 0 or segOffset (handles streaming-only variations)
		foreach ( var cg in chunkGuids )
		{
			var ca = data.FindChunk( cg );
			if ( ca is null ) continue;
			var cb = data.ReadAsset( ca );
			var d = DecodeSps( cb, (int)segOffset ) ?? DecodeSps( cb, 0 );
			if ( d is not null ) return d;
		}
		return null;
	}

	public static DecodedAudioStream DecodeSps( byte[] chunk, int offset )
	{
		if ( chunk is null || offset < 0 || offset + 12 > chunk.Length || chunk[offset] != 0x48 )
			return null;

		int hdrBlockSize = (chunk[offset + 1] << 16) | (chunk[offset + 2] << 8) | chunk[offset + 3];
		if ( hdrBlockSize < 12 || offset + hdrBlockSize > chunk.Length ) return null;

		byte codecFlags = chunk[offset + 4];
		int versionNibble = codecFlags >> 4;
		int codecId = codecFlags & 0x0F;

		int channels = 1;
		int sampleRate;
		if ( hdrBlockSize >= 14 || versionNibble >= 3 )
		{
			// EAAC v1 14-byte SPS header: 18-bit sample rate across bytes [5..7] >> 6
			sampleRate = (chunk[offset + 5] << 10) | (chunk[offset + 6] << 2) | (chunk[offset + 7] >> 6);
			int chBits = (chunk[offset + 7] >> 2) & 0x0F;
			if ( chBits >= 1 && chBits <= 8 ) channels = chBits;
		}
		else
		{
			// EAAC v0 12-byte SPS header
			uint w = BinaryPrimitives.ReadUInt32BigEndian( chunk.AsSpan( offset + 4, 4 ) );
			channels = (int)((w >> 18) & 0x3F) + 1;
			sampleRate = (int)(w & 0x3FFFF);
		}

		if ( channels < 1 || channels > 8 ) channels = 1;
		if ( sampleRate < 8000 || sampleRate > 192000 ) sampleRate = 48000;

		int pos = offset + hdrBlockSize;

		if ( codecId is 14 or 12 or 15 )
		{
			// EA Opus: each 0x44 block holds [4B blockHdr][4B sampleCountBE][1 raw Opus packet]
			var packets = new List<ReadOnlyMemory<byte>>();
			while ( pos + 4 <= chunk.Length )
			{
				byte bt = chunk[pos];
				int bSize = (chunk[pos + 1] << 16) | (chunk[pos + 2] << 8) | chunk[pos + 3];
				if ( bSize < 4 || pos + bSize > chunk.Length ) break;
				if ( bt == 0x44 && bSize > 8 )
				{
					packets.Add( chunk.AsMemory( pos + 8, bSize - 8 ) );
				}
				pos += bSize;
				if ( bt == 0x45 ) break;
			}
			if ( packets.Count == 0 ) return null;
			// RFC 6716 Opus TOC byte bit 2 reliably indicates stereo vs mono
			int opusChannels = (packets[0].Span[0] & 0x04) != 0 ? 2 : 1;
			return new DecodedAudioStream
			{
				Codec = FrostbiteAudioCodec.EaOpus,
				Channels = opusChannels,
				SampleRate = sampleRate,
				OpusPackets = packets
			};
		}

		if ( codecId == 4 )
		{
			// Infer exact XAS1 channel count from the first 0x44 block (76 bytes per 128 samples per channel)
			int probePos = pos;
			while ( probePos + 8 <= chunk.Length )
			{
				byte bt = chunk[probePos];
				int bSize = (chunk[probePos + 1] << 16) | (chunk[probePos + 2] << 8) | chunk[probePos + 3];
				if ( bSize < 4 || probePos + bSize > chunk.Length ) break;
				if ( bt == 0x44 && bSize >= 84 )
				{
					int totalSamples = (int)BinaryPrimitives.ReadUInt32BigEndian( chunk.AsSpan( probePos + 4, 4 ) );
					int blocks = Math.Max( 1, (totalSamples + 127) / 128 );
					int payloadLen = bSize - 8;
					int detectedCh = payloadLen / (blocks * 76);
					if ( detectedCh >= 1 && detectedCh <= 8 && detectedCh * blocks * 76 == payloadLen )
						channels = detectedCh;
					break;
				}
				probePos += bSize;
				if ( bt == 0x45 ) break;
			}

			// EA XAS1 ADPCM: each 0x44 block has [4B hdr][4B sampleCountBE][N * 76 * channels bytes]
			using var pcmMs = new MemoryStream();
			var scratch = new short[128 * channels];
			while ( pos + 4 <= chunk.Length )
			{
				byte bt = chunk[pos];
				int bSize = (chunk[pos + 1] << 16) | (chunk[pos + 2] << 8) | chunk[pos + 3];
				if ( bSize < 4 || pos + bSize > chunk.Length ) break;
				if ( bt == 0x44 && bSize >= 8 + 76 * channels )
				{
					int totalSamples = (int)BinaryPrimitives.ReadUInt32BigEndian( chunk.AsSpan( pos + 4, 4 ) );
					int dataPos = pos + 8;
					int dataEnd = pos + bSize;
					int frameBytes = 76 * channels;
					int decodedSoFar = 0;

					while ( dataPos + frameBytes <= dataEnd && decodedSoFar < totalSamples )
					{
						int emit = Math.Min( 128, totalSamples - decodedSoFar );
						for ( int ch = 0; ch < channels; ch++ )
						{
							DecodeXas1ChannelBlock( chunk.AsSpan( dataPos + ch * 76, 76 ), scratch, ch, channels );
						}
						for ( int s = 0; s < emit * channels; s++ )
						{
							short sample = scratch[s];
							pcmMs.WriteByte( (byte)(sample & 0xFF) );
							pcmMs.WriteByte( (byte)((sample >> 8) & 0xFF) );
						}
						decodedSoFar += emit;
						dataPos += frameBytes;
					}
				}
				pos += bSize;
				if ( bt == 0x45 ) break;
			}
			if ( pcmMs.Length == 0 ) return null;
			return new DecodedAudioStream
			{
				Codec = FrostbiteAudioCodec.EaXas1,
				Channels = channels,
				SampleRate = sampleRate,
				Pcm16LittleEndian = pcmMs.ToArray()
			};
		}

		if ( codecId == 2 )
		{
			// PCM16 Big-Endian -> PCM16 Little-Endian
			using var pcmMs = new MemoryStream();
			while ( pos + 4 <= chunk.Length )
			{
				byte bt = chunk[pos];
				int bSize = (chunk[pos + 1] << 16) | (chunk[pos + 2] << 8) | chunk[pos + 3];
				if ( bSize < 4 || pos + bSize > chunk.Length ) break;
				if ( bt == 0x44 && bSize > 8 )
				{
					for ( int p = pos + 8; p + 1 < pos + bSize; p += 2 )
					{
						pcmMs.WriteByte( chunk[p + 1] );
						pcmMs.WriteByte( chunk[p] );
					}
				}
				pos += bSize;
				if ( bt == 0x45 ) break;
			}
			if ( pcmMs.Length == 0 ) return null;
			return new DecodedAudioStream
			{
				Codec = FrostbiteAudioCodec.Pcm16BigEndian,
				Channels = channels,
				SampleRate = sampleRate,
				Pcm16LittleEndian = pcmMs.ToArray()
			};
		}

		return null;
	}

	/// <summary>Decodes one 76-byte EA XAS1 block into 128 interleaved PCM16 samples for one channel.</summary>
	static void DecodeXas1ChannelBlock( ReadOnlySpan<byte> block, short[] dst, int channel, int channelCount )
	{
		// 4 sub-blocks of 32 samples each:
		//   Bytes 0..15:  4x 4-byte headers (4 sub-blocks), each header holds hist1 (12b signed + coef index 2b) & hist0 (12b signed + shift 4b)
		//   Bytes 16..75: 15 groups of 4 bytes (one nibble per sample for 30 residual samples across all 4 sub-blocks interleaved!)
		Span<int> hist0 = stackalloc int[4];
		Span<int> hist1 = stackalloc int[4];
		Span<int> coef0 = stackalloc int[4];
		Span<int> coef1 = stackalloc int[4];
		Span<int> shift = stackalloc int[4];

		for ( int g = 0; g < 4; g++ )
		{
			ushort h0 = BinaryPrimitives.ReadUInt16LittleEndian( block.Slice( g * 4, 2 ) );
			ushort h1 = BinaryPrimitives.ReadUInt16LittleEndian( block.Slice( g * 4 + 2, 2 ) );

			int coefIdx = h0 & 0x03;
			int s0 = (short)(h0 & 0xFFF0); // signed 12-bit shifted left 4 -> 16-bit
			int s1 = (short)(h1 & 0xFFF0);
			int sh = h1 & 0x0F;

			coef0[g] = XasCoefs[coefIdx, 0];
			coef1[g] = XasCoefs[coefIdx, 1];
			shift[g] = 12 - sh;
			hist1[g] = s0;
			hist0[g] = s1;

			int outBase = g * 32;
			dst[(outBase + 0) * channelCount + channel] = (short)s0;
			dst[(outBase + 1) * channelCount + channel] = (short)s1;
		}

		// Remaining 30 samples per sub-block are stored in 15 rows of 4 bytes (bytes 16..75), 2 nibbles per byte
		for ( int row = 0; row < 15; row++ )
		{
			int rowOff = 16 + row * 4;
			int samplePair = 2 + row * 2;
			for ( int g = 0; g < 4; g++ )
			{
				byte packed = block[rowOff + g];
				int nHi = (sbyte)(packed & 0xF0) >> 4; // sign-extended high nibble (-8..7)
				int nLo = (sbyte)((packed & 0x0F) << 4) >> 4; // sign-extended low nibble (-8..7)

				int p0 = (nHi << shift[g]) + ((hist0[g] * coef0[g] + hist1[g] * coef1[g] + 128) >> 8);
				p0 = Math.Clamp( p0, -32768, 32767 );
				hist1[g] = hist0[g];
				hist0[g] = p0;

				int p1 = (nLo << shift[g]) + ((hist0[g] * coef0[g] + hist1[g] * coef1[g] + 128) >> 8);
				p1 = Math.Clamp( p1, -32768, 32767 );
				hist1[g] = hist0[g];
				hist0[g] = p1;

				int outBase = g * 32 + samplePair;
				dst[outBase * channelCount + channel] = (short)p0;
				dst[(outBase + 1) * channelCount + channel] = (short)p1;
			}
		}
	}

	readonly ref struct BankSpanReader( ReadOnlySpan<byte> span, bool little )
	{
		readonly ReadOnlySpan<byte> span = span;
		readonly bool little = little;

		public ushort U16( int pos ) => little
			? BinaryPrimitives.ReadUInt16LittleEndian( span.Slice( pos, 2 ) )
			: BinaryPrimitives.ReadUInt16BigEndian( span.Slice( pos, 2 ) );

		public uint U32( int pos ) => little
			? BinaryPrimitives.ReadUInt32LittleEndian( span.Slice( pos, 4 ) )
			: BinaryPrimitives.ReadUInt32BigEndian( span.Slice( pos, 4 ) );

		public ulong U64( int pos ) => little
			? BinaryPrimitives.ReadUInt64LittleEndian( span.Slice( pos, 8 ) )
			: BinaryPrimitives.ReadUInt64BigEndian( span.Slice( pos, 8 ) );

		public ulong ReadUnsigned( int pos, int size )
		{
			ulong v = 0;
			if ( little )
				for ( int i = size - 1; i >= 0; i-- ) v = (v << 8) | span[pos + i];
			else
				for ( int i = 0; i < size; i++ ) v = (v << 8) | span[pos + i];
			return v;
		}

		public Guid ReadGuid( int pos )
		{
			if ( little ) return new Guid( span.Slice( pos, 16 ) );
			Span<byte> tmp = stackalloc byte[16];
			span.Slice( pos, 16 ).CopyTo( tmp );
			(tmp[0], tmp[3]) = (tmp[3], tmp[0]);
			(tmp[1], tmp[2]) = (tmp[2], tmp[1]);
			(tmp[4], tmp[5]) = (tmp[5], tmp[4]);
			(tmp[6], tmp[7]) = (tmp[7], tmp[6]);
			return new Guid( tmp );
		}
	}
}
