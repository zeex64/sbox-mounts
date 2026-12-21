using System.Buffers.Binary;
using System.Text;

namespace Frostbite;

/// <summary>Binary reader supporting both little-endian and big-endian Frostbite structures.</summary>
internal ref struct BinaryReaderEx
{
	readonly ReadOnlySpan<byte> data;
	int position;

	public BinaryReaderEx( ReadOnlySpan<byte> data )
	{
		this.data = data;
		position = 0;
	}

	public int Position => position;
	public int Length => data.Length;
	public int Remaining => data.Length - position;

	public void Seek( int offset )
	{
		if ( (uint)offset > (uint)data.Length )
			throw new ArgumentOutOfRangeException( nameof( offset ), $"Seek {offset} exceeds buffer length {data.Length}." );
		position = offset;
	}

	public void Skip( int count ) => Seek( position + count );

	public void Align( int alignment )
	{
		if ( alignment <= 1 ) return;
		int rem = position % alignment;
		if ( rem != 0 ) Seek( position + alignment - rem );
	}

	public ReadOnlySpan<byte> Slice( int count )
	{
		if ( count < 0 || count > Remaining )
			throw new EndOfStreamException( $"Requested {count} bytes at offset {position}, only {Remaining} remaining." );
		var span = data.Slice( position, count );
		position += count;
		return span;
	}

	public byte[] Bytes( int count ) => Slice( count ).ToArray();

	public byte U8() => Slice( 1 )[0];
	public sbyte I8() => (sbyte)Slice( 1 )[0];

	public ushort U16( bool bigEndian = false )
	{
		var s = Slice( 2 );
		return bigEndian ? BinaryPrimitives.ReadUInt16BigEndian( s ) : BinaryPrimitives.ReadUInt16LittleEndian( s );
	}

	public short I16( bool bigEndian = false )
	{
		var s = Slice( 2 );
		return bigEndian ? BinaryPrimitives.ReadInt16BigEndian( s ) : BinaryPrimitives.ReadInt16LittleEndian( s );
	}

	public uint U32( bool bigEndian = false )
	{
		var s = Slice( 4 );
		return bigEndian ? BinaryPrimitives.ReadUInt32BigEndian( s ) : BinaryPrimitives.ReadUInt32LittleEndian( s );
	}

	public int I32( bool bigEndian = false )
	{
		var s = Slice( 4 );
		return bigEndian ? BinaryPrimitives.ReadInt32BigEndian( s ) : BinaryPrimitives.ReadInt32LittleEndian( s );
	}

	public ulong U64( bool bigEndian = false )
	{
		var s = Slice( 8 );
		return bigEndian ? BinaryPrimitives.ReadUInt64BigEndian( s ) : BinaryPrimitives.ReadUInt64LittleEndian( s );
	}

	public long I64( bool bigEndian = false )
	{
		var s = Slice( 8 );
		return bigEndian ? BinaryPrimitives.ReadInt64BigEndian( s ) : BinaryPrimitives.ReadInt64LittleEndian( s );
	}

	public float F32( bool bigEndian = false ) => BitConverter.Int32BitsToSingle( I32( bigEndian ) );
	public double F64( bool bigEndian = false ) => BitConverter.Int64BitsToDouble( I64( bigEndian ) );

	public float F16( bool bigEndian = false ) => (float)BitConverter.UInt16BitsToHalf( U16( bigEndian ) );

	public ulong VarU64()
	{
		ulong result = 0;
		for ( int shift = 0; shift < 64; shift += 7 )
		{
			byte b = U8();
			result |= (ulong)(b & 0x7F) << shift;
			if ( (b & 0x80) == 0 ) return result;
		}
		throw new InvalidDataException( "Invalid 7-bit encoded integer." );
	}

	public string CString()
	{
		int start = position;
		while ( position < data.Length && data[position] != 0 ) position++;
		if ( position >= data.Length )
			throw new EndOfStreamException( "Unterminated C string." );
		var str = Encoding.UTF8.GetString( data.Slice( start, position - start ) );
		position++;
		return str;
	}

	public string FixedString( int length )
	{
		var span = Slice( length );
		int zero = span.IndexOf( (byte)0 );
		if ( zero >= 0 ) span = span[..zero];
		return Encoding.UTF8.GetString( span );
	}

	public string SizedString() => FixedString( (int)VarU64() );

	/// <summary>Reads a 16-byte Frostbite GUID (standard mixed-endian when little-endian, or big-endian fields when bigEndian=true).</summary>
	public Guid ReadGuid( bool bigEndian = false )
	{
		var s = Slice( 16 );
		return new Guid( s, bigEndian );
	}

	/// <summary>Reads a TOC chunk GUID whose 16 bytes are stored in fully reversed order.</summary>
	public Guid ReadReversedGuid()
	{
		var s = Slice( 16 );
		Span<byte> rev = stackalloc byte[16];
		for ( int i = 0; i < 16; i++ ) rev[i] = s[15 - i];
		return new Guid( rev );
	}

	public byte[] ReadSha1() => Bytes( 20 );

	public static string ReadCStringAt( ReadOnlySpan<byte> buffer, int offset )
	{
		if ( (uint)offset >= (uint)buffer.Length )
			throw new ArgumentOutOfRangeException( nameof( offset ) );
		var slice = buffer[offset..];
		int zero = slice.IndexOf( (byte)0 );
		if ( zero < 0 ) throw new EndOfStreamException( "Unterminated string in table." );
		return Encoding.UTF8.GetString( slice[..zero] );
	}
}
