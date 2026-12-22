namespace IWEngine.Crypto;

/// <summary>
/// Pure managed LZO1X decompressor for Black Ops II (.ipak) streamed texture blocks.
/// </summary>
internal static class Lzo1x
{
	public static int Decompress( ReadOnlySpan<byte> input, Span<byte> output )
	{
		int ip = 0;
		int op = 0;
		int ipEnd = input.Length;
		if ( ipEnd == 0 ) return 0;

		uint t = input[ip];
		int state = 0; // 0 = literal loop, 1 = first_literal_run, 2 = match, 3 = match_done, 4 = match_next

		if ( t > 17 )
		{
			ip++;
			t -= 17;
			if ( t < 4 )
			{
				state = 4; // match_next
			}
			else
			{
				CopyLiterals( input, ref ip, output, ref op, (int)t );
				state = 1; // first_literal_run
			}
		}

		while ( true )
		{
			if ( state == 0 )
			{
				if ( ip >= ipEnd ) throw new InvalidDataException( "LZO1X input truncated." );
				t = input[ip++];
				if ( t >= 16 )
				{
					state = 2;
					continue;
				}

				if ( t == 0 )
				{
					while ( ip < ipEnd && input[ip] == 0 ) { t += 255; ip++; }
					if ( ip >= ipEnd ) throw new InvalidDataException( "LZO1X literal length truncated." );
					t += 15u + input[ip++];
				}

				CopyLiterals( input, ref ip, output, ref op, (int)(t + 3) );
				state = 1;
				continue;
			}

			if ( state == 1 )
			{
				if ( ip >= ipEnd ) throw new InvalidDataException( "LZO1X truncated after literal run." );
				t = input[ip++];
				if ( t >= 16 )
				{
					state = 2;
					continue;
				}

				int mPos = op - 1 - 0x0800 - (int)(t >> 2) - (input[ip++] << 2);
				CopyMatch( output, ref op, mPos, 3 );
				state = 3;
				continue;
			}

			if ( state == 2 )
			{
				int matchPos;
				int matchLen;

				if ( t >= 64 )
				{
					matchPos = op - 1 - (int)((t >> 2) & 7) - (input[ip++] << 3);
					matchLen = (int)(t >> 5) - 1 + 2;
				}
				else if ( t >= 32 )
				{
					t &= 31;
					if ( t == 0 )
					{
						while ( ip < ipEnd && input[ip] == 0 ) { t += 255; ip++; }
						if ( ip >= ipEnd ) throw new InvalidDataException( "LZO1X M3 length truncated." );
						t += 31u + input[ip++];
					}

					uint pair = (uint)(input[ip] | (input[ip + 1] << 8));
					ip += 2;
					matchPos = op - 1 - (int)(pair >> 2);
					matchLen = (int)(t + 2);
				}
				else if ( t >= 16 )
				{
					matchPos = op - (int)((t & 8) << 11);
					t &= 7;
					if ( t == 0 )
					{
						while ( ip < ipEnd && input[ip] == 0 ) { t += 255; ip++; }
						if ( ip >= ipEnd ) throw new InvalidDataException( "LZO1X M4 length truncated." );
						t += 7u + input[ip++];
					}

					uint pair = (uint)(input[ip] | (input[ip + 1] << 8));
					ip += 2;
					matchPos -= (int)(pair >> 2);
					if ( matchPos == op )
						return op;

					matchPos -= 0x4000;
					matchLen = (int)(t + 2);
				}
				else
				{
					matchPos = op - 1 - (int)(t >> 2) - (input[ip++] << 2);
					matchLen = 2;
				}

				CopyMatch( output, ref op, matchPos, matchLen );
				state = 3;
				continue;
			}

			if ( state == 3 )
			{
				t = (uint)(input[ip - 2] & 3);
				if ( t == 0 )
				{
					state = 0;
					continue;
				}

				state = 4;
				continue;
			}

			// state == 4 (match_next)
			CopyLiterals( input, ref ip, output, ref op, (int)t );
			if ( ip >= ipEnd ) throw new InvalidDataException( "LZO1X truncated at match_next." );
			t = input[ip++];
			state = 2;
		}
	}

	static void CopyLiterals( ReadOnlySpan<byte> src, ref int ip, Span<byte> dst, ref int op, int count )
	{
		if ( ip + count > src.Length || op + count > dst.Length )
			throw new InvalidDataException( "LZO1X literal copy out of bounds." );

		src.Slice( ip, count ).CopyTo( dst.Slice( op, count ) );
		ip += count;
		op += count;
	}

	static void CopyMatch( Span<byte> dst, ref int op, int mPos, int count )
	{
		if ( mPos < 0 || mPos >= op || op + count > dst.Length )
			throw new InvalidDataException( $"LZO1X match copy out of bounds (mPos={mPos}, op={op}, count={count}, dst={dst.Length})." );

		for ( int i = 0; i < count; i++ )
			dst[op++] = dst[mPos++];
	}
}
