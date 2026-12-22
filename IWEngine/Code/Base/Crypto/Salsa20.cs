namespace IWEngine.Crypto;

/// <summary>
/// Pure managed Salsa20/20 stream cipher (256-bit key, 64-bit nonce/IV, 64-bit block counter).
/// Used to decrypt Call of Duty: Black Ops II (T6) signed and encrypted FastFile XChunks.
/// </summary>
internal sealed class Salsa20
{
	readonly uint[] _state = new uint[16];
	readonly uint[] _working = new uint[16];
	readonly byte[] _keystream = new byte[64];
	int _keystreamPos = 64;

	public Salsa20( ReadOnlySpan<byte> key )
	{
		if ( key.Length != 32 )
			throw new ArgumentException( "Salsa20 requires a 32-byte key.", nameof( key ) );

		// "expand 32-byte k"
		_state[0] = 0x61707865;
		_state[5] = 0x3320646E;
		_state[10] = 0x79622D32;
		_state[15] = 0x6B206574;

		_state[1] = BinaryPrimitives.ReadUInt32LittleEndian( key[0..] );
		_state[2] = BinaryPrimitives.ReadUInt32LittleEndian( key[4..] );
		_state[3] = BinaryPrimitives.ReadUInt32LittleEndian( key[8..] );
		_state[4] = BinaryPrimitives.ReadUInt32LittleEndian( key[12..] );
		_state[11] = BinaryPrimitives.ReadUInt32LittleEndian( key[16..] );
		_state[12] = BinaryPrimitives.ReadUInt32LittleEndian( key[20..] );
		_state[13] = BinaryPrimitives.ReadUInt32LittleEndian( key[24..] );
		_state[14] = BinaryPrimitives.ReadUInt32LittleEndian( key[28..] );
	}

	public void SetIv( ReadOnlySpan<byte> iv )
	{
		if ( iv.Length < 8 )
			throw new ArgumentException( "Salsa20 requires an 8-byte IV.", nameof( iv ) );

		_state[6] = BinaryPrimitives.ReadUInt32LittleEndian( iv[0..] );
		_state[7] = BinaryPrimitives.ReadUInt32LittleEndian( iv[4..] );
		_state[8] = 0;
		_state[9] = 0;
		_keystreamPos = 64;
	}

	public void Process( ReadOnlySpan<byte> input, Span<byte> output )
	{
		if ( output.Length < input.Length )
			throw new ArgumentException( "Output buffer is smaller than input.", nameof( output ) );

		for ( int i = 0; i < input.Length; i++ )
		{
			if ( _keystreamPos >= 64 )
			{
				GenerateBlock();
				_keystreamPos = 0;
			}

			output[i] = (byte)(input[i] ^ _keystream[_keystreamPos++]);
		}
	}

	void GenerateBlock()
	{
		Array.Copy( _state, _working, 16 );

		uint x0 = _working[0], x1 = _working[1], x2 = _working[2], x3 = _working[3];
		uint x4 = _working[4], x5 = _working[5], x6 = _working[6], x7 = _working[7];
		uint x8 = _working[8], x9 = _working[9], x10 = _working[10], x11 = _working[11];
		uint x12 = _working[12], x13 = _working[13], x14 = _working[14], x15 = _working[15];

		for ( int round = 0; round < 10; round++ )
		{
			// Column rounds
			x4 ^= Rol( x0 + x12, 7 ); x8 ^= Rol( x4 + x0, 9 ); x12 ^= Rol( x8 + x4, 13 ); x0 ^= Rol( x12 + x8, 18 );
			x9 ^= Rol( x5 + x1, 7 ); x13 ^= Rol( x9 + x5, 9 ); x1 ^= Rol( x13 + x9, 13 ); x5 ^= Rol( x1 + x13, 18 );
			x14 ^= Rol( x10 + x6, 7 ); x2 ^= Rol( x14 + x10, 9 ); x6 ^= Rol( x2 + x14, 13 ); x10 ^= Rol( x6 + x2, 18 );
			x3 ^= Rol( x15 + x11, 7 ); x7 ^= Rol( x3 + x15, 9 ); x11 ^= Rol( x7 + x3, 13 ); x15 ^= Rol( x11 + x7, 18 );

			// Row rounds
			x1 ^= Rol( x0 + x3, 7 ); x2 ^= Rol( x1 + x0, 9 ); x3 ^= Rol( x2 + x1, 13 ); x0 ^= Rol( x3 + x2, 18 );
			x6 ^= Rol( x5 + x4, 7 ); x7 ^= Rol( x6 + x5, 9 ); x4 ^= Rol( x7 + x6, 13 ); x5 ^= Rol( x4 + x7, 18 );
			x11 ^= Rol( x10 + x9, 7 ); x8 ^= Rol( x11 + x10, 9 ); x9 ^= Rol( x8 + x11, 13 ); x10 ^= Rol( x9 + x8, 18 );
			x12 ^= Rol( x15 + x14, 7 ); x13 ^= Rol( x12 + x15, 9 ); x14 ^= Rol( x13 + x12, 13 ); x15 ^= Rol( x14 + x13, 18 );
		}

		BinaryPrimitives.WriteUInt32LittleEndian( _keystream.AsSpan( 0 ), x0 + _state[0] );
		BinaryPrimitives.WriteUInt32LittleEndian( _keystream.AsSpan( 4 ), x1 + _state[1] );
		BinaryPrimitives.WriteUInt32LittleEndian( _keystream.AsSpan( 8 ), x2 + _state[2] );
		BinaryPrimitives.WriteUInt32LittleEndian( _keystream.AsSpan( 12 ), x3 + _state[3] );
		BinaryPrimitives.WriteUInt32LittleEndian( _keystream.AsSpan( 16 ), x4 + _state[4] );
		BinaryPrimitives.WriteUInt32LittleEndian( _keystream.AsSpan( 20 ), x5 + _state[5] );
		BinaryPrimitives.WriteUInt32LittleEndian( _keystream.AsSpan( 24 ), x6 + _state[6] );
		BinaryPrimitives.WriteUInt32LittleEndian( _keystream.AsSpan( 28 ), x7 + _state[7] );
		BinaryPrimitives.WriteUInt32LittleEndian( _keystream.AsSpan( 32 ), x8 + _state[8] );
		BinaryPrimitives.WriteUInt32LittleEndian( _keystream.AsSpan( 36 ), x9 + _state[9] );
		BinaryPrimitives.WriteUInt32LittleEndian( _keystream.AsSpan( 40 ), x10 + _state[10] );
		BinaryPrimitives.WriteUInt32LittleEndian( _keystream.AsSpan( 44 ), x11 + _state[11] );
		BinaryPrimitives.WriteUInt32LittleEndian( _keystream.AsSpan( 48 ), x12 + _state[12] );
		BinaryPrimitives.WriteUInt32LittleEndian( _keystream.AsSpan( 52 ), x13 + _state[13] );
		BinaryPrimitives.WriteUInt32LittleEndian( _keystream.AsSpan( 56 ), x14 + _state[14] );
		BinaryPrimitives.WriteUInt32LittleEndian( _keystream.AsSpan( 60 ), x15 + _state[15] );

		_state[8]++;
		if ( _state[8] == 0 ) _state[9]++;
	}

	static uint Rol( uint v, int bits ) => (v << bits) | (v >> (32 - bits));
}
