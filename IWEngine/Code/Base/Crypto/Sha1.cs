namespace IWEngine.Crypto;

/// <summary>
/// Pure managed SHA-1 implementation for sandboxed s&amp;box mount code (no System.Security.Cryptography dependency).
/// Used for T6 FastFile Salsa20 IV hash-block chaining.
/// </summary>
internal static class Sha1
{
	public const int HashSize = 20;

	public static void ComputeHash( ReadOnlySpan<byte> data, Span<byte> destination )
	{
		if ( destination.Length < HashSize )
			throw new ArgumentException( "Destination must be at least 20 bytes.", nameof( destination ) );

		uint h0 = 0x67452301;
		uint h1 = 0xEFCDAB89;
		uint h2 = 0x98BADCFE;
		uint h3 = 0x10325476;
		uint h4 = 0xC3D2E1F0;

		Span<uint> w = stackalloc uint[80];
		int fullBlocks = data.Length / 64;
		for ( int b = 0; b < fullBlocks; b++ )
			ProcessBlock( data.Slice( b * 64, 64 ), w, ref h0, ref h1, ref h2, ref h3, ref h4 );

		int rem = data.Length - fullBlocks * 64;
		Span<byte> tail = stackalloc byte[128];
		tail.Clear();
		data.Slice( fullBlocks * 64, rem ).CopyTo( tail );
		tail[rem] = 0x80;

		int padBlocks = rem < 56 ? 1 : 2;
		int totalTailBytes = padBlocks * 64;
		BinaryPrimitives.WriteUInt64BigEndian( tail.Slice( totalTailBytes - 8, 8 ), (ulong)data.Length * 8UL );

		for ( int b = 0; b < padBlocks; b++ )
			ProcessBlock( tail.Slice( b * 64, 64 ), w, ref h0, ref h1, ref h2, ref h3, ref h4 );

		BinaryPrimitives.WriteUInt32BigEndian( destination[0..], h0 );
		BinaryPrimitives.WriteUInt32BigEndian( destination[4..], h1 );
		BinaryPrimitives.WriteUInt32BigEndian( destination[8..], h2 );
		BinaryPrimitives.WriteUInt32BigEndian( destination[12..], h3 );
		BinaryPrimitives.WriteUInt32BigEndian( destination[16..], h4 );
	}

	static void ProcessBlock( ReadOnlySpan<byte> block, Span<uint> w, ref uint h0, ref uint h1, ref uint h2, ref uint h3, ref uint h4 )
	{
		for ( int i = 0; i < 16; i++ )
			w[i] = BinaryPrimitives.ReadUInt32BigEndian( block.Slice( i * 4, 4 ) );

		for ( int i = 16; i < 80; i++ )
			w[i] = Rol( w[i - 3] ^ w[i - 8] ^ w[i - 14] ^ w[i - 16], 1 );

		uint a = h0, b = h1, c = h2, d = h3, e = h4;
		for ( int i = 0; i < 80; i++ )
		{
			uint f, k;
			if ( i < 20 ) { f = (b & c) | (~b & d); k = 0x5A827999; }
			else if ( i < 40 ) { f = b ^ c ^ d; k = 0x6ED9EBA1; }
			else if ( i < 60 ) { f = (b & c) | (b & d) | (c & d); k = 0x8F1BBCDC; }
			else { f = b ^ c ^ d; k = 0xCA62C1D6; }

			uint temp = Rol( a, 5 ) + f + e + k + w[i];
			e = d;
			d = c;
			c = Rol( b, 30 );
			b = a;
			a = temp;
		}

		h0 += a;
		h1 += b;
		h2 += c;
		h3 += d;
		h4 += e;
	}

	static uint Rol( uint v, int bits ) => (v << bits) | (v >> (32 - bits));
}
