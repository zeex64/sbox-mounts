using System.Buffers.Binary;
using System.IO.Compression;
using Frostbite.Oodle;
using Sandbox.Compression;

namespace Frostbite;

/// <summary>Decodes Frostbite CAS block streams (raw, zlib, LZ4, Oodle Kraken/Mermaid/Selkie/Leviathan).</summary>
internal static class CasCodec
{
	const int MaxOutputBytes = 512 * 1024 * 1024;

	public static byte[] Decode( ReadOnlySpan<byte> encoded, int expectedSize = 0 )
	{
		var output = new MemoryStream( expectedSize > 0 ? expectedSize : encoded.Length );
		int pos = 0;

		while ( pos < encoded.Length )
		{
			if ( encoded.Length - pos < 8 )
				throw new InvalidDataException( "Truncated CAS block header." );

			uint decodedHeader = BinaryPrimitives.ReadUInt32BigEndian( encoded.Slice( pos, 4 ) );
			ushort compAndFlags = BinaryPrimitives.ReadUInt16LittleEndian( encoded.Slice( pos + 4, 2 ) );
			int encodedSize = BinaryPrimitives.ReadUInt16BigEndian( encoded.Slice( pos + 6, 2 ) );
			pos += 8;

			byte flags = (byte)(compAndFlags >> 8);
			encodedSize += (flags & 0x0F) << 16;
			int decodedSize = (int)(decodedHeader & 0x00FFFFFFu);
			byte compression = (byte)(compAndFlags & 0x7F);

			if ( decodedSize > MaxOutputBytes || output.Length + decodedSize > MaxOutputBytes )
				throw new InvalidDataException( $"CAS block decoded size {decodedSize} exceeds safety limit." );

			if ( encodedSize > encoded.Length - pos )
				throw new EndOfStreamException( $"Truncated CAS block payload: expected {encodedSize} bytes, {encoded.Length - pos} remaining." );

			var blockInput = encoded.Slice( pos, encodedSize );
			pos += encodedSize;

			switch ( compression )
			{
				case 0x00: // Raw
					if ( blockInput.Length != decodedSize )
						throw new InvalidDataException( $"Raw CAS block size mismatch ({blockInput.Length} != {decodedSize})." );
					output.Write( blockInput );
					break;

				case 0x02: // Zlib (RFC 1950: 2-byte header + raw DEFLATE stream + 4-byte Adler32)
				{
					if ( blockInput.Length < 6 )
						throw new InvalidDataException( "Truncated Zlib CAS block." );
					var buffer = new byte[decodedSize];
					using var ms = new MemoryStream( blockInput.Slice( 2, blockInput.Length - 2 ).ToArray(), writable: false );
					using var deflate = new DeflateStream( ms, CompressionMode.Decompress );
					deflate.ReadExactly( buffer );
					output.Write( buffer );
					break;
				}

				case 0x09: // LZ4
				{
					var buffer = new byte[decodedSize];
					int written = LZ4.DecompressBlock( blockInput, buffer );
					if ( written != decodedSize )
						throw new InvalidDataException( $"LZ4 CAS block decode mismatch ({written} != {decodedSize})." );
					output.Write( buffer );
					break;
				}

				case 0x11: // Oodle Kraken / Mermaid / Selkie / Leviathan
				case 0x15:
				case 0x19:
				{
					var buffer = OodleDecompressor.Decompress( blockInput, decodedSize );
					output.Write( buffer );
					break;
				}

				default:
					throw new NotSupportedException( $"Unsupported Frostbite CAS compression type 0x{compression:X2}." );
			}
		}

		return output.ToArray();
	}

	/// <summary>Applies a classic Frostbite 3 CAS delta patch stream onto a decoded base asset buffer.</summary>
	public static byte[] ApplyDelta( ReadOnlySpan<byte> baseEncoded, ReadOnlySpan<byte> deltaEncoded )
	{
		var output = new MemoryStream( baseEncoded.Length );
		int bp = 0;
		int dp = 0;

		static byte[] DecodeSingleBlock( ReadOnlySpan<byte> src, ref int pos )
		{
			if ( pos + 8 > src.Length ) return [];
			uint decHdr = BinaryPrimitives.ReadUInt32BigEndian( src.Slice( pos, 4 ) );
			ushort cf = BinaryPrimitives.ReadUInt16LittleEndian( src.Slice( pos + 4, 2 ) );
			int enc = BinaryPrimitives.ReadUInt16BigEndian( src.Slice( pos + 6, 2 ) );
			enc += ((cf >> 8) & 0x0F) << 16;
			int total = 8 + enc;
			if ( pos + total > src.Length ) { pos = src.Length; return []; }
			var slice = src.Slice( pos, total );
			pos += total;
			return Decode( slice, (int)(decHdr & 0x00FFFFFFu) );
		}

		while ( dp + 4 <= deltaEncoded.Length )
		{
			uint header = BinaryPrimitives.ReadUInt32BigEndian( deltaEncoded.Slice( dp, 4 ) );
			int type = (int)(header >> 28);
			int a = (int)((header >> 14) & 0x3FFFu);
			int b = (int)(header & 0x3FFFu);
			dp += 4;

			if ( type == 0 )
			{
				// Copy 'a' full blocks from base, then skip 'b' blocks from base
				for ( int i = 0; i < a; i++ )
				{
					var blk = DecodeSingleBlock( baseEncoded, ref bp );
					output.Write( blk );
				}
				for ( int i = 0; i < b; i++ )
					DecodeSingleBlock( baseEncoded, ref bp );
			}
			else if ( type == 1 )
			{
				// Patch 1 base block with 'a' inline operations
				var baseBlk = DecodeSingleBlock( baseEncoded, ref bp );
				int off = 0;
				for ( int i = 0; i < a && dp + 4 <= deltaEncoded.Length; i++ )
				{
					ushort baseOff = BinaryPrimitives.ReadUInt16BigEndian( deltaEncoded.Slice( dp, 2 ) );
					ushort delLen = BinaryPrimitives.ReadUInt16BigEndian( deltaEncoded.Slice( dp + 2, 2 ) );
					dp += 4;
					if ( baseOff > off && baseOff <= baseBlk.Length )
						output.Write( baseBlk, off, baseOff - off );
					off = Math.Min( baseBlk.Length, baseOff + delLen );
					var ins = DecodeSingleBlock( deltaEncoded, ref dp );
					output.Write( ins );
				}
				if ( off < baseBlk.Length )
					output.Write( baseBlk, off, baseBlk.Length - off );
			}
			else if ( type == 2 )
			{
				// Patch 1 base block with single-byte/short raw inline edits
				var baseBlk = DecodeSingleBlock( baseEncoded, ref bp );
				int endDp = dp + a;
				int off = 0;
				while ( dp + 4 <= endDp && dp + 4 <= deltaEncoded.Length )
				{
					ushort baseOff = BinaryPrimitives.ReadUInt16BigEndian( deltaEncoded.Slice( dp, 2 ) );
					byte delLen = deltaEncoded[dp + 2];
					byte addLen = deltaEncoded[dp + 3];
					dp += 4;
					if ( baseOff > off && baseOff <= baseBlk.Length )
						output.Write( baseBlk, off, baseOff - off );
					off = Math.Min( baseBlk.Length, baseOff + delLen );
					if ( dp + addLen <= deltaEncoded.Length )
					{
						output.Write( deltaEncoded.Slice( dp, addLen ) );
						dp += addLen;
					}
				}
				if ( off < baseBlk.Length )
					output.Write( baseBlk, off, baseBlk.Length - off );
				dp = Math.Max( dp, endDp );
			}
			else if ( type == 3 )
			{
				// Insert 'a' new blocks from delta stream
				for ( int i = 0; i < a; i++ )
				{
					var blk = DecodeSingleBlock( deltaEncoded, ref dp );
					output.Write( blk );
				}
			}
			else
			{
				break;
			}
		}

		// Append any remaining base blocks
		while ( bp + 8 <= baseEncoded.Length )
		{
			var blk = DecodeSingleBlock( baseEncoded, ref bp );
			output.Write( blk );
		}

		return output.ToArray();
	}
}
