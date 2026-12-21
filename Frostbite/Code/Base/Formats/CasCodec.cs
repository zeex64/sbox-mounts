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
}
