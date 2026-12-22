using System.IO.Compression;
using IWEngine.Crypto;

namespace IWEngine.Formats;

/// <summary>
/// Reads and decrypts/decompresses a Call of Duty: Black Ops II (T6) FastFile (.ff) into raw zone bytes.
/// Supports signed PC zones ("TAff0100"), unsigned encrypted ("TAffu100"), OAT signed ("ABff0100"), and unencrypted ("TAsvu100").
/// </summary>
internal static class T6FastFile
{
	const int ZoneVersionPc = 147;
	const int StreamCount = 4;
	const int XChunkSize = 0x8000;
	const int VanillaBufferSize = 0x80000;
	const int BlockHashesCount = 200;

	static readonly byte[] Salsa20KeyPc =
	[
		0x64, 0x1D, 0x8A, 0x2F, 0xE3, 0x1D, 0x3A, 0xA6, 0x36, 0x22, 0xBB, 0xC9, 0xCE, 0x85, 0x87, 0x22,
		0x9D, 0x42, 0xB0, 0xF8, 0xED, 0x9B, 0x92, 0x41, 0x30, 0xBF, 0x88, 0xB6, 0x5E, 0xDC, 0x50, 0xBE
	];

	/// <summary>
	/// Decrypts and decompresses an entire T6 PC FastFile stream into its raw XFile + XAssetList byte buffer.
	/// </summary>
	public static byte[] Decompress( Stream source, string zoneName )
	{
		Span<byte> header = stackalloc byte[12];
		ReadExact( source, header );

		var magic = Encoding.ASCII.GetString( header[..8] );
		var version = BinaryPrimitives.ReadUInt32LittleEndian( header[8..] );
		if ( version != ZoneVersionPc )
			throw new InvalidDataException( $"Unsupported T6 FastFile version {version} (expected {ZoneVersionPc})." );

		bool isSigned;
		bool isEncrypted;
		switch ( magic )
		{
			case "TAff0100":
			case "ABff0100":
				isSigned = true;
				isEncrypted = true;
				break;
			case "TAffu100":
				isSigned = false;
				isEncrypted = true;
				break;
			case "TAsvu100":
				isSigned = false;
				isEncrypted = false;
				break;
			default:
				throw new InvalidDataException( $"Unknown T6 FastFile magic '{magic}'." );
		}

		long filePos = 12;
		string effectiveZoneName = zoneName;
		if ( isSigned )
		{
			// Auth header: 8-byte magic ("PHEEBs71"), 4-byte flags, 32-byte zone name, 256-byte RSA signature
			Span<byte> authHeader = stackalloc byte[300];
			ReadExact( source, authHeader );
			filePos += 300;

			var authMagic = Encoding.ASCII.GetString( authHeader[..8] );
			if ( authMagic != "PHEEBs71" )
				throw new InvalidDataException( $"Invalid T6 auth header magic '{authMagic}'." );

			// Read embedded null-terminated zone name (used as Salsa20 IV seed)
			var nameBytes = authHeader.Slice( 12, 32 );
			int nullIdx = nameBytes.IndexOf( (byte)0 );
			if ( nullIdx > 0 )
				effectiveZoneName = Encoding.ASCII.GetString( nameBytes[..nullIdx] );
		}

		// Initialize 4-stream Salsa20 state if encrypted
		byte[] blockHashes = null;
		int[] streamBlockIndices = null;
		Salsa20[] ciphers = null;
		if ( isEncrypted )
		{
			blockHashes = new byte[BlockHashesCount * StreamCount * Sha1.HashSize];
			int nameLen = Math.Min( effectiveZoneName.Length, 31 );
			if ( nameLen <= 0 )
				throw new InvalidDataException( "T6 FastFile has empty zone name." );

			int nameOffset = 0;
			for ( int i = 0; i < blockHashes.Length; i += 4 )
			{
				byte c = (byte)effectiveZoneName[nameOffset++];
				blockHashes[i] = c;
				blockHashes[i + 1] = c;
				blockHashes[i + 2] = c;
				blockHashes[i + 3] = c;
				if ( nameOffset >= nameLen ) nameOffset = 0;
			}

			streamBlockIndices = new int[StreamCount];
			ciphers = new Salsa20[StreamCount];
			for ( int s = 0; s < StreamCount; s++ )
				ciphers[s] = new Salsa20( Salsa20KeyPc );
		}

		var output = new MemoryStream( (int)Math.Min( Math.Max( source.Length * 2, 65536 ), int.MaxValue / 2 ) );
		var rawChunk = new byte[XChunkSize];
		var decryptedChunk = new byte[XChunkSize];
		var inflatedChunk = new byte[XChunkSize];
		Span<byte> sizeBuf = stackalloc byte[4];
		Span<byte> shaBuf = stackalloc byte[Sha1.HashSize];

		long vanillaOffset = filePos % VanillaBufferSize;
		int currentStream = 0;

		while ( true )
		{
			// Handle vanilla buffer 0x80000 boundary padding before reading the 4-byte chunk size
			if ( vanillaOffset + 4 > VanillaBufferSize )
			{
				int skip = (int)(VanillaBufferSize - vanillaOffset);
				if ( !TryReadExact( source, sizeBuf[..skip] ) )
					break;
				vanillaOffset = 0;
			}

			vanillaOffset = (vanillaOffset + 4) % VanillaBufferSize;

			if ( !TryReadExact( source, sizeBuf ) )
				break;

			uint chunkSize = BinaryPrimitives.ReadUInt32LittleEndian( sizeBuf );
			if ( chunkSize == 0 )
				break;
			if ( chunkSize > XChunkSize )
				throw new InvalidDataException( $"T6 XChunk size {chunkSize} exceeds max {XChunkSize}." );

			if ( !TryReadExact( source, rawChunk.AsSpan( 0, (int)chunkSize ) ) )
				throw new EndOfStreamException( $"T6 XChunk truncated (expected {chunkSize} bytes)." );

			vanillaOffset = (vanillaOffset + chunkSize) % VanillaBufferSize;

			ReadOnlySpan<byte> toInflate;
			if ( isEncrypted )
			{
				int blockIdx = streamBlockIndices[currentStream];
				int hashOffset = (blockIdx * StreamCount + currentStream) * Sha1.HashSize;

				ciphers[currentStream].SetIv( blockHashes.AsSpan( hashOffset, 8 ) );
				ciphers[currentStream].Process( rawChunk.AsSpan( 0, (int)chunkSize ), decryptedChunk.AsSpan( 0, (int)chunkSize ) );

				Sha1.ComputeHash( decryptedChunk.AsSpan( 0, (int)chunkSize ), shaBuf );

				int nextBlockIdx = (blockIdx + 1) % BlockHashesCount;
				streamBlockIndices[currentStream] = nextBlockIdx;
				int nextHashOffset = (nextBlockIdx * StreamCount + currentStream) * Sha1.HashSize;
				for ( int k = 0; k < Sha1.HashSize; k++ )
					blockHashes[nextHashOffset + k] ^= shaBuf[k];

				toInflate = decryptedChunk.AsSpan( 0, (int)chunkSize );
			}
			else
			{
				toInflate = rawChunk.AsSpan( 0, (int)chunkSize );
			}

			// Raw deflate inflate (inflateInit2 -15)
			using ( var ms = new MemoryStream( isEncrypted ? decryptedChunk : rawChunk, 0, (int)chunkSize, writable: false ) )
			using ( var deflate = new DeflateStream( ms, CompressionMode.Decompress ) )
			{
				int read;
				while ( (read = deflate.Read( inflatedChunk, 0, inflatedChunk.Length )) > 0 )
					output.Write( inflatedChunk, 0, read );
			}

			currentStream = (currentStream + 1) % StreamCount;
		}

		return output.ToArray();
	}

	static void ReadExact( Stream stream, Span<byte> buffer )
	{
		if ( !TryReadExact( stream, buffer ) )
			throw new EndOfStreamException( "Unexpected EOF reading T6 FastFile." );
	}

	static bool TryReadExact( Stream stream, Span<byte> buffer )
	{
		int total = 0;
		while ( total < buffer.Length )
		{
			int r = stream.Read( buffer[total..] );
			if ( r <= 0 ) return false;
			total += r;
		}
		return true;
	}
}
