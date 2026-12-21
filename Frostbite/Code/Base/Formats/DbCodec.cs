namespace Frostbite;

/// <summary>Parser for Frostbite binary DB objects (used in layout.toc and chunk metadata).</summary>
internal sealed class DbObject
{
	public List<(string Name, object Value)> Fields { get; } = [];

	public object Find( string name )
	{
		foreach ( var (fieldName, value) in Fields )
			if ( fieldName.Equals( name, StringComparison.OrdinalIgnoreCase ) )
				return value;
		return null;
	}

	public string GetString( string name, string fallback = null ) => Find( name ) as string ?? fallback;
	public bool GetBool( string name, bool fallback = false ) => Find( name ) is bool b ? b : fallback;
	public uint GetUInt32( string name, uint fallback = 0 ) => Find( name ) switch
	{
		int i => (uint)i,
		long l => (uint)l,
		uint u => u,
		_ => fallback
	};
	public Guid GetGuid( string name ) => Find( name ) is Guid g ? g : Guid.Empty;
	public DbObject GetObject( string name ) => Find( name ) as DbObject;
	public List<object> GetList( string name ) => Find( name ) as List<object>;
}

internal static class DbCodec
{
	enum DbType : byte
	{
		Invalid = 0,
		List = 1,
		Object = 2,
		Boolean = 6,
		String = 7,
		Integer = 8,
		LongInteger = 9,
		Single = 11,
		Double = 12,
		Guid = 15,
		Sha1 = 16,
		Bytes = 19
	}

	public static DbObject Read( ReadOnlySpan<byte> data )
	{
		if ( data.Length >= 0x22C )
		{
			var header = new BinaryReaderEx( data );
			uint magic = header.U32();
			if ( magic is 0x01CED100 or 0x03CED100 )
				data = data[0x22C..];
		}

		var reader = new BinaryReaderEx( data );
		return ReadValue( ref reader, out _ ) as DbObject;
	}

	static object ReadValue( ref BinaryReaderEx reader, out string name )
	{
		name = string.Empty;
		byte flags = reader.U8();
		var type = (DbType)(flags & 0x1F);
		if ( type == DbType.Invalid ) return null;
		if ( (flags & 0x80) == 0 ) name = reader.CString();

		switch ( type )
		{
			case DbType.List:
			case DbType.Object:
			{
				int length = (int)reader.VarU64();
				int end = reader.Position + length;
				if ( end > reader.Length )
					throw new InvalidDataException( "DB container exceeds input." );

				if ( type == DbType.List )
				{
					var list = new List<object>();
					while ( reader.Position < end )
					{
						var child = ReadValue( ref reader, out _ );
						if ( child is null ) break;
						list.Add( child );
					}
					reader.Seek( end );
					return list;
				}
				else
				{
					var obj = new DbObject();
					while ( reader.Position < end )
					{
						var child = ReadValue( ref reader, out var childName );
						if ( child is null ) break;
						obj.Fields.Add( (childName, child) );
					}
					reader.Seek( end );
					return obj;
				}
			}
			case DbType.Boolean: return reader.U8() == 1;
			case DbType.String: return reader.SizedString();
			case DbType.Integer: return reader.I32();
			case DbType.LongInteger: return reader.I64();
			case DbType.Single: return reader.F32();
			case DbType.Double: return reader.F64();
			case DbType.Guid: return reader.ReadGuid();
			case DbType.Sha1: return reader.ReadSha1();
			case DbType.Bytes: return reader.Bytes( (int)reader.VarU64() );
			default:
				throw new NotSupportedException( $"Unsupported Frostbite DB type {(byte)type}." );
		}
	}
}
