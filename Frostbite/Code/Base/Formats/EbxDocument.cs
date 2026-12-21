using System.Text;

namespace Frostbite;

internal enum EbxFieldType : byte
{
	Inherited = 0x00,
	DbObject = 0x01,
	Structure = 0x02,
	Pointer = 0x03,
	Array = 0x04,
	FixedArray = 0x05,
	String = 0x06,
	CString = 0x07,
	Enumeration = 0x08,
	FileRef = 0x09,
	Boolean = 0x0A,
	Int8 = 0x0B,
	UInt8 = 0x0C,
	Int16 = 0x0D,
	UInt16 = 0x0E,
	Int32 = 0x0F,
	UInt32 = 0x10,
	UInt64 = 0x11,
	Int64 = 0x12,
	Float32 = 0x13,
	Float64 = 0x14,
	Guid = 0x15,
	Sha1 = 0x16,
	ResourceRef = 0x17,
	Function = 0x18,
	TypeRef = 0x19,
	BoxedValueRef = 0x1A,
	InterfaceType = 0x1B,
	Delegate = 0x1C
}

internal enum EbxFieldCategory : byte
{
	None = 0,
	Pointer = 1,
	Structure = 2,
	Primitive = 3,
	Array = 4,
	Enumeration = 5,
	Function = 6,
	InterfaceType = 7,
	Delegate = 8
}

internal readonly record struct EbxImportRef( Guid FileGuid, Guid ClassGuid );
internal readonly record struct EbxResourceRef( ulong Id );
internal readonly record struct EbxPointerRef( bool IsNull, bool IsExternal, int Index );
internal readonly record struct EbxBoxedRef( uint EncodedType, long DataOffset );

internal sealed class EbxFieldDescriptor
{
	public string Name;
	public uint NameHash;
	public ushort EncodedType;
	public ushort ClassRef;
	public uint DataOffset;
	public EbxFieldType Type => (EbxFieldType)((EncodedType >> 4) & 0x1F);
	public EbxFieldCategory Category => (EbxFieldCategory)(EncodedType & 0x0F);
}

internal sealed class EbxTypeDescriptor
{
	public string Name;
	public uint NameHash;
	public int FieldIndex;
	public ushort FieldCount;
	public ushort EncodedType;
	public ushort Size;
	public ushort Alignment;
	public Guid Guid;
	public uint Signature;
	public EbxFieldType Type => (EbxFieldType)((EncodedType >> 4) & 0x1F);
	public EbxFieldCategory Category => (EbxFieldCategory)(EncodedType & 0x0F);
}

internal sealed class EbxObject
{
	public int Descriptor = -1;
	public string TypeName;
	public List<(string Name, object Value)> Fields { get; } = [];

	public object Find( string name )
	{
		foreach ( var (fieldName, value) in Fields )
			if ( fieldName.Equals( name, StringComparison.OrdinalIgnoreCase ) )
				return value;
		return null;
	}

	public string GetString( string name ) => Find( name ) as string;
	public bool GetBool( string name, bool fallback = false ) => Find( name ) is bool b ? b : fallback;
	public float GetFloat( string name, float fallback = 0f ) => Find( name ) switch
	{
		float f => f,
		double d => (float)d,
		int i => i,
		long l => l,
		ulong u => u,
		_ => fallback
	};
	public long GetInt( string name, long fallback = 0 ) => Find( name ) switch
	{
		long l => l,
		ulong u => (long)u,
		int i => i,
		uint ui => ui,
		double d => (long)d,
		_ => fallback
	};
	public Guid GetGuid( string name ) => Find( name ) is Guid g ? g : Guid.Empty;
	public ulong GetResourceRef( string name ) => Find( name ) is EbxResourceRef r ? r.Id : 0;
	public EbxObject GetObject( string name ) => Find( name ) as EbxObject;
	public List<object> GetArray( string name ) => Find( name ) as List<object>;
	public EbxPointerRef? GetPointer( string name ) => Find( name ) is EbxPointerRef p ? p : null;

	public Vector3 GetVec3( string name, Vector3 fallback = default )
	{
		if ( GetObject( name ) is not { } obj ) return fallback;
		return new Vector3( obj.GetFloat( "x" ), obj.GetFloat( "y" ), obj.GetFloat( "z" ) );
	}

	public Vector4 GetVec4( string name, Vector4 fallback = default )
	{
		if ( GetObject( name ) is not { } obj ) return fallback;
		return new Vector4( obj.GetFloat( "x" ), obj.GetFloat( "y" ), obj.GetFloat( "z" ), obj.GetFloat( "w" ) );
	}

	public System.Numerics.Matrix4x4 GetLinearTransform( string name )
	{
		if ( GetObject( name ) is not { } obj ) return System.Numerics.Matrix4x4.Identity;
		var right = obj.GetVec3( "right", new Vector3( 1, 0, 0 ) );
		var up = obj.GetVec3( "up", new Vector3( 0, 1, 0 ) );
		var forward = obj.GetVec3( "forward", new Vector3( 0, 0, 1 ) );
		var trans = obj.GetVec3( "trans", Vector3.Zero );
		return Space.FromLinearTransform( right, up, forward, trans );
	}

	public System.Numerics.Matrix4x4 GetLinearTransformFrostbite( string name )
	{
		if ( GetObject( name ) is not { } obj ) return System.Numerics.Matrix4x4.Identity;
		var r = obj.GetVec3( "right", new Vector3( 1, 0, 0 ) );
		var u = obj.GetVec3( "up", new Vector3( 0, 1, 0 ) );
		var f = obj.GetVec3( "forward", new Vector3( 0, 0, 1 ) );
		var t = obj.GetVec3( "trans", Vector3.Zero );
		return new System.Numerics.Matrix4x4(
			r.x, r.y, r.z, 0,
			u.x, u.y, u.z, 0,
			f.x, f.y, f.z, 0,
			t.x, t.y, t.z, 1 );
	}
}

internal sealed class EbxInstance
{
	public ushort FixupType;
	public int Descriptor = -1;
	public uint DataOffset;
	public bool Exported;
	public Guid InstanceGuid;
	public EbxObject Object;
	public string TypeName;
}

/// <summary>Parser for Frostbite RIFF EBX/EBXS reflection-based binary documents.</summary>
internal sealed class EbxDocument
{
	const uint Riff = 0x46464952;
	const uint EbxForm = 0x45425800;
	const uint EbxsForm = 0x45425853;
	const uint Ebxd = 0x45425844;
	const uint Efix = 0x45464958;
	const uint Ebxx = 0x45425858;
	const uint Refl = 0x5245464C;
	const uint Rfl2 = 0x52464C32;

	public Guid FileGuid { get; private set; }
	public string RootType { get; private set; } = string.Empty;
	public List<EbxTypeDescriptor> Types { get; } = [];
	public List<EbxFieldDescriptor> Fields { get; } = [];
	public List<EbxImportRef> Imports { get; } = [];
	public List<EbxInstance> Instances { get; } = [];

	public EbxInstance Root => Instances.Count > 0 ? Instances[0] : null;

	public EbxInstance ResolveInternal( EbxPointerRef ptr )
	{
		if ( ptr.IsNull || ptr.IsExternal || (uint)ptr.Index >= (uint)Instances.Count ) return null;
		return Instances[ptr.Index];
	}

	public EbxImportRef? ResolveImport( EbxPointerRef ptr )
	{
		if ( ptr.IsNull || !ptr.IsExternal || (uint)ptr.Index >= (uint)Imports.Count ) return null;
		return Imports[ptr.Index];
	}

	public EbxInstance FindExported( Guid instanceGuid )
	{
		foreach ( var inst in Instances )
			if ( inst.Exported && inst.InstanceGuid == instanceGuid )
				return inst;
		return null;
	}

	readonly record struct RiffChunk( uint Id, int Begin, int End );

	static int AlignUp( int value, int align ) => (value + align - 1) & ~(align - 1);

	static List<RiffChunk> ReadChunks( ref BinaryReaderEx reader )
	{
		if ( reader.U32() != Riff ) throw new InvalidDataException( "EBX is not a RIFF document." );
		int riffEnd = (int)reader.U32() + 8;
		if ( riffEnd > reader.Length ) riffEnd = reader.Length;
		uint form = reader.U32( bigEndian: true );
		if ( form is not (EbxForm or EbxsForm) )
			throw new InvalidDataException( $"RIFF document is not EBX/EBXS (0x{form:X8})." );

		var chunks = new List<RiffChunk>( 6 );
		while ( reader.Position + 8 <= riffEnd )
		{
			uint id = reader.U32( bigEndian: true );
			int size = (int)reader.U32();
			int begin = reader.Position;
			int end = begin + size;
			if ( end > riffEnd ) break;
			chunks.Add( new RiffChunk( id, begin, end ) );
			int next = end + (size & 1);
			if ( next > riffEnd ) break;
			reader.Seek( next );
		}
		return chunks;
	}

	static RiffChunk? FindChunk( List<RiffChunk> chunks, uint id )
	{
		foreach ( var c in chunks )
			if ( c.Id == id ) return c;
		return null;
	}

	static string ReadStringAt( ReadOnlySpan<byte> bytes, int offset, int end )
	{
		if ( offset < 0 || offset >= end ) return string.Empty;
		var slice = bytes.Slice( offset, end - offset );
		int zero = slice.IndexOf( (byte)0 );
		if ( zero < 0 ) return Encoding.UTF8.GetString( slice );
		return Encoding.UTF8.GetString( slice[..zero] );
	}

	public static EbxImportRef ReadRootIdentity( byte[] bytes ) => ReadRootIdentity( bytes.AsSpan() );
	public static (Guid FileGuid, string RootType) ReadHeaderSummary( byte[] bytes ) => ReadHeaderSummary( bytes.AsSpan() );
	public static EbxDocument Read( byte[] bytes ) => Read( bytes.AsSpan() );

	/// <summary>Fast header-only extraction of FileGuid and root instance ClassGuid (no full EBX parse).</summary>
	public static EbxImportRef ReadRootIdentity( ReadOnlySpan<byte> bytes )
	{
		var reader = new BinaryReaderEx( bytes );
		var chunks = ReadChunks( ref reader );
		var data = FindChunk( chunks, Ebxd ) ?? throw new InvalidDataException( "Missing EBXD." );
		var fixup = FindChunk( chunks, Efix ) ?? throw new InvalidDataException( "Missing EFIX." );

		reader.Seek( fixup.Begin );
		var fileGuid = reader.ReadGuid();
		int typeCount = reader.I32();
		reader.Skip( typeCount * 16 );
		int sigCount = reader.I32();
		reader.Skip( sigCount * 4 );
		int exported = reader.I32();
		int instCount = reader.I32();
		if ( instCount <= 0 ) return new EbxImportRef( fileGuid, Guid.Empty );
		uint offset = reader.U32();
		int dataStart = AlignUp( data.Begin, 16 );
		if ( exported > 0 && offset >= 16 )
		{
			reader.Seek( dataStart + (int)offset - 16 );
			return new EbxImportRef( fileGuid, reader.ReadGuid() );
		}
		return new EbxImportRef( fileGuid, Guid.Empty );
	}

	/// <summary>Fast header-only extraction of FileGuid and root type name (for rapid indexing).</summary>
	public static (Guid FileGuid, string RootType) ReadHeaderSummary( ReadOnlySpan<byte> bytes )
	{
		var reader = new BinaryReaderEx( bytes );
		var chunks = ReadChunks( ref reader );
		var data = FindChunk( chunks, Ebxd ) ?? throw new InvalidDataException( "Missing EBXD." );
		var fixup = FindChunk( chunks, Efix ) ?? throw new InvalidDataException( "Missing EFIX." );
		var refl = FindChunk( chunks, Refl );
		var rfl2 = FindChunk( chunks, Rfl2 );
		var namesChunk = rfl2 ?? refl ?? throw new InvalidDataException( "Missing REFL/RFL2." );

		reader.Seek( fixup.Begin );
		var fileGuid = reader.ReadGuid();
		int typeCount = reader.I32();
		int typesPos = reader.Position;
		reader.Skip( typeCount * 16 );
		int sigCount = reader.I32();
		int sigsPos = reader.Position;
		reader.Skip( sigCount * 4 );
		reader.I32(); // exported
		int instCount = reader.I32();
		if ( instCount <= 0 ) return (fileGuid, string.Empty);

		uint offset = reader.U32();
		int dataStart = AlignUp( data.Begin, 16 );
		reader.Seek( dataStart + (int)offset );
		ushort classRef = reader.U16();
		if ( classRef >= typeCount || classRef >= sigCount ) return (fileGuid, string.Empty);

		reader.Seek( typesPos + classRef * 16 );
		var targetGuid = reader.ReadGuid();
		reader.Seek( sigsPos + classRef * 4 );
		uint targetSig = reader.U32();

		reader.Seek( namesChunk.Begin );
		int idCount = reader.I32();
		int descriptor = -1;
		for ( int i = 0; i < idCount; i++ )
		{
			var g = reader.ReadGuid();
			uint s = reader.U32();
			if ( descriptor < 0 && g == targetGuid && s == targetSig ) descriptor = i;
		}

		int reflectedCount = reader.I32();
		if ( descriptor < 0 || descriptor >= reflectedCount ) return (fileGuid, string.Empty);
		int recordsPos = reader.Position;
		reader.Seek( recordsPos + descriptor * 16 );
		uint nameKey = reader.U32();
		reader.Seek( recordsPos + reflectedCount * 16 );

		// Skip fields (12), groups (12), mappings (8)
		int fCount = reader.I32(); reader.Skip( fCount * 12 );
		int gCount = reader.I32(); reader.Skip( gCount * 12 );
		int mCount = reader.I32(); reader.Skip( mCount * 8 );

		if ( rfl2 is null )
			return (fileGuid, ReadStringAt( bytes, reader.Position + (int)nameKey, namesChunk.End ));

		int nameCount = reader.I32();
		int stringsPos = reader.Position + nameCount * 8;
		for ( int i = 0; i < nameCount; i++ )
		{
			uint hash = reader.U32();
			uint pos = reader.U32();
			if ( hash == nameKey )
				return (fileGuid, ReadStringAt( bytes, stringsPos + (int)pos, namesChunk.End ));
		}
		return (fileGuid, string.Empty);
	}

	public static EbxDocument Read( ReadOnlySpan<byte> bytes )
	{
		var reader = new BinaryReaderEx( bytes );
		var chunks = ReadChunks( ref reader );
		var dataChunk = FindChunk( chunks, Ebxd ) ?? throw new InvalidDataException( "Missing EBXD chunk." );
		var fixupChunk = FindChunk( chunks, Efix ) ?? throw new InvalidDataException( "Missing EFIX chunk." );
		var reflChunk = FindChunk( chunks, Refl );
		var rfl2Chunk = FindChunk( chunks, Rfl2 );
		var namesChunk = rfl2Chunk ?? reflChunk ?? throw new InvalidDataException( "Missing REFL/RFL2 chunk." );
		bool hashedNames = rfl2Chunk is not null;

		var doc = new EbxDocument();
		int dataStart = AlignUp( dataChunk.Begin, 16 );
		int dataEnd = dataChunk.End;

		// Read EFIX
		reader.Seek( fixupChunk.Begin );
		doc.FileGuid = reader.ReadGuid();
		int typeCount = reader.I32();
		var fixupGuids = new Guid[typeCount];
		for ( int i = 0; i < typeCount; i++ ) fixupGuids[i] = reader.ReadGuid();
		int sigCount = reader.I32();
		var fixupSigs = new uint[sigCount];
		for ( int i = 0; i < sigCount; i++ ) fixupSigs[i] = reader.U32();

		int exportedCount = reader.I32();
		int instanceCount = reader.I32();
		doc.Instances.Capacity = instanceCount;
		var offsetToInstance = new Dictionary<uint, int>( instanceCount );
		for ( int i = 0; i < instanceCount; i++ )
		{
			uint offset = reader.U32();
			int saved = reader.Position;
			reader.Seek( dataStart + (int)offset );
			ushort classRef = reader.U16();
			reader.Seek( saved );
			var inst = new EbxInstance
			{
				FixupType = classRef,
				DataOffset = offset,
				Exported = i < exportedCount
			};
			if ( inst.Exported && offset >= 16 )
			{
				int saved2 = reader.Position;
				reader.Seek( dataStart + (int)offset - 16 );
				inst.InstanceGuid = reader.ReadGuid();
				reader.Seek( saved2 );
			}
			offsetToInstance[offset] = i;
			doc.Instances.Add( inst );
		}

		int ptrCount = reader.I32(); reader.Skip( ptrCount * 4 );
		int resRefCount = reader.I32(); reader.Skip( resRefCount * 4 );

		int importCount = reader.I32();
		doc.Imports.Capacity = importCount;
		for ( int i = 0; i < importCount; i++ )
			doc.Imports.Add( new EbxImportRef( reader.ReadGuid(), reader.ReadGuid() ) );

		// Read REFL / RFL2
		reader.Seek( namesChunk.Begin );
		int reflIdCount = reader.I32();
		var reflGuids = new Guid[reflIdCount];
		var reflSigs = new uint[reflIdCount];
		for ( int i = 0; i < reflIdCount; i++ )
		{
			reflGuids[i] = reader.ReadGuid();
			reflSigs[i] = reader.U32();
		}

		int reflTypeCount = reader.I32();
		doc.Types.Capacity = reflTypeCount;
		var typeNameKeys = new uint[reflTypeCount];
		for ( int i = 0; i < reflTypeCount; i++ )
		{
			uint nameHash = reader.U32();
			int fieldIndex = reader.I32();
			ushort fieldCount = reader.U16();
			ushort encodedType = (ushort)(reader.U16() >> 1);
			ushort size = reader.U16();
			ushort alignment = reader.U16();
			typeNameKeys[i] = nameHash;
			doc.Types.Add( new EbxTypeDescriptor
			{
				NameHash = nameHash,
				FieldIndex = fieldIndex,
				FieldCount = fieldCount,
				EncodedType = encodedType,
				Size = size,
				Alignment = alignment,
				Guid = i < reflIdCount ? reflGuids[i] : Guid.Empty,
				Signature = i < reflIdCount ? reflSigs[i] : 0
			} );
		}

		int reflFieldCount = reader.I32();
		doc.Fields.Capacity = reflFieldCount;
		var fieldNameKeys = new uint[reflFieldCount];
		for ( int i = 0; i < reflFieldCount; i++ )
		{
			uint nameHash = reader.U32();
			uint dataOffset = reader.U32();
			ushort encodedType = (ushort)(reader.U16() >> 1);
			ushort classRef = reader.U16();
			fieldNameKeys[i] = nameHash;
			doc.Fields.Add( new EbxFieldDescriptor
			{
				NameHash = nameHash,
				DataOffset = dataOffset,
				EncodedType = encodedType,
				ClassRef = classRef
			} );
		}

		int groupCount = reader.I32(); reader.Skip( groupCount * 12 );
		int mappingCount = reader.I32(); reader.Skip( mappingCount * 8 );

		if ( hashedNames )
		{
			int nameCount = reader.I32();
			var nameOffsets = new Dictionary<uint, uint>( nameCount );
			for ( int i = 0; i < nameCount; i++ )
			{
				uint hash = reader.U32();
				uint off = reader.U32();
				nameOffsets[hash] = off;
			}
			int stringsPos = reader.Position;
			for ( int i = 0; i < reflTypeCount; i++ )
				if ( nameOffsets.TryGetValue( typeNameKeys[i], out uint off ) )
					doc.Types[i].Name = ReadStringAt( bytes, stringsPos + (int)off, namesChunk.End );
			for ( int i = 0; i < reflFieldCount; i++ )
				if ( nameOffsets.TryGetValue( fieldNameKeys[i], out uint off ) )
					doc.Fields[i].Name = ReadStringAt( bytes, stringsPos + (int)off, namesChunk.End );
		}
		else
		{
			int stringsPos = reader.Position;
			for ( int i = 0; i < reflTypeCount; i++ )
				doc.Types[i].Name = ReadStringAt( bytes, stringsPos + (int)typeNameKeys[i], namesChunk.End );
			for ( int i = 0; i < reflFieldCount; i++ )
				doc.Fields[i].Name = ReadStringAt( bytes, stringsPos + (int)fieldNameKeys[i], namesChunk.End );
		}

		// Map fixup types -> reflection descriptors
		var typeLookup = new Dictionary<(Guid, uint), int>( reflIdCount );
		for ( int i = 0; i < reflIdCount; i++ )
			typeLookup.TryAdd( (reflGuids[i], reflSigs[i]), i );

		foreach ( var inst in doc.Instances )
		{
			if ( inst.FixupType < fixupGuids.Length && inst.FixupType < fixupSigs.Length &&
				typeLookup.TryGetValue( (fixupGuids[inst.FixupType], fixupSigs[inst.FixupType]), out int desc ) )
			{
				inst.Descriptor = desc;
				inst.TypeName = doc.Types[desc].Name;
			}
		}

		if ( doc.Instances.Count > 0 && doc.Instances[0].Descriptor >= 0 )
			doc.RootType = doc.Instances[0].TypeName ?? string.Empty;

		// Decode all instances
		foreach ( var inst in doc.Instances )
		{
			if ( inst.Descriptor < 0 || inst.Descriptor >= doc.Types.Count ) continue;
			inst.Object = ReadObject( bytes, doc, dataStart, dataEnd, offsetToInstance, inst.Descriptor, dataStart + (int)inst.DataOffset );
		}

		return doc;
	}

	static EbxObject ReadObject( ReadOnlySpan<byte> bytes, EbxDocument doc, int dataStart, int dataEnd,
		Dictionary<uint, int> offsetToInstance, int descriptor, int start )
	{
		if ( (uint)descriptor >= (uint)doc.Types.Count ) return null;
		var type = doc.Types[descriptor];
		if ( start < dataStart || start + type.Size > dataEnd ) return null;

		var obj = new EbxObject { Descriptor = descriptor, TypeName = type.Name };
		ReadFields( bytes, doc, dataStart, dataEnd, offsetToInstance, obj, type, start );
		return obj;
	}

	static void ReadFields( ReadOnlySpan<byte> bytes, EbxDocument doc, int dataStart, int dataEnd,
		Dictionary<uint, int> offsetToInstance, EbxObject output, EbxTypeDescriptor type, int start )
	{
		for ( int i = 0; i < type.FieldCount; i++ )
		{
			int fieldIdx = type.FieldIndex + i;
			if ( (uint)fieldIdx >= (uint)doc.Fields.Count ) break;
			var field = doc.Fields[fieldIdx];
			if ( field.Type == EbxFieldType.Inherited )
			{
				if ( field.ClassRef < doc.Types.Count )
					ReadFields( bytes, doc, dataStart, dataEnd, offsetToInstance, output, doc.Types[field.ClassRef], start );
				continue;
			}

			int pos = start + (int)field.DataOffset;
			if ( pos < dataStart || pos > dataEnd ) continue;
			var val = ReadField( bytes, doc, dataStart, dataEnd, offsetToInstance, field, pos );
			output.Fields.Add( (field.Name ?? string.Empty, val) );
		}
	}

	static object ReadField( ReadOnlySpan<byte> bytes, EbxDocument doc, int dataStart, int dataEnd,
		Dictionary<uint, int> offsetToInstance, EbxFieldDescriptor field, int position )
	{
		var reader = new BinaryReaderEx( bytes );
		if ( field.Category == EbxFieldCategory.Array )
		{
			reader.Seek( position );
			int displacement = reader.I32();
			long targetLong = (long)position + displacement;
			if ( targetLong < dataStart + 4 || targetLong > dataEnd ) return new List<object>();
			int target = (int)targetLong;
			reader.Seek( target - 4 );
			int count = reader.I32();
			if ( count <= 0 || count > 2_000_000 ) return new List<object>();

			reader.Seek( target );
			var list = new List<object>( count );
			for ( int i = 0; i < count; i++ )
			{
				int elemStart = reader.Position;
				list.Add( ReadValue( bytes, ref reader, doc, dataStart, dataEnd, offsetToInstance, field.Type, field.ClassRef, elemStart ) );
				if ( field.Type == EbxFieldType.Structure && field.ClassRef < doc.Types.Count )
					reader.Seek( elemStart + doc.Types[field.ClassRef].Size );
				else if ( field.Type is EbxFieldType.Pointer or EbxFieldType.CString )
					reader.Seek( AlignUp( reader.Position, 8 ) );
			}
			return list;
		}

		reader.Seek( position );
		return ReadValue( bytes, ref reader, doc, dataStart, dataEnd, offsetToInstance, field.Type, field.ClassRef, position );
	}

	static object ReadValue( ReadOnlySpan<byte> bytes, ref BinaryReaderEx reader, EbxDocument doc, int dataStart, int dataEnd,
		Dictionary<uint, int> offsetToInstance, EbxFieldType type, ushort classRef, int position )
	{
		switch ( type )
		{
			case EbxFieldType.Boolean: return reader.U8() != 0;
			case EbxFieldType.Int8: return (long)reader.I8();
			case EbxFieldType.UInt8: return (ulong)reader.U8();
			case EbxFieldType.Int16: return (long)reader.I16();
			case EbxFieldType.UInt16: return (ulong)reader.U16();
			case EbxFieldType.Int32:
			case EbxFieldType.Enumeration: return (long)reader.I32();
			case EbxFieldType.UInt32: return (ulong)reader.U32();
			case EbxFieldType.Int64: return reader.I64();
			case EbxFieldType.UInt64: return reader.U64();
			case EbxFieldType.Float32: return reader.F32();
			case EbxFieldType.Float64: return reader.F64();
			case EbxFieldType.Guid: return reader.ReadGuid();
			case EbxFieldType.Sha1: return reader.ReadSha1();
			case EbxFieldType.ResourceRef: return new EbxResourceRef( reader.U64() );
			case EbxFieldType.String: return reader.FixedString( 32 );
			case EbxFieldType.CString:
			{
				uint disp = reader.U32();
				return RelativeString( bytes, dataStart, dataEnd, position, disp );
			}
			case EbxFieldType.FileRef:
			{
				uint disp = reader.U32();
				reader.Skip( 4 );
				return RelativeString( bytes, dataStart, dataEnd, position, disp );
			}
			case EbxFieldType.Pointer:
			{
				int encoded = reader.I32();
				if ( encoded == 0 ) return new EbxPointerRef( true, false, -1 );
				if ( (encoded & 1) != 0 )
				{
					int importIdx = encoded >> 1;
					if ( (uint)importIdx < (uint)doc.Imports.Count )
						return new EbxPointerRef( false, true, importIdx );
					return new EbxPointerRef( true, false, -1 );
				}
				long target = (long)position + encoded - dataStart;
				if ( target >= 0 && offsetToInstance.TryGetValue( (uint)target, out int instIdx ) )
					return new EbxPointerRef( false, false, instIdx );
				return new EbxPointerRef( true, false, -1 );
			}
			case EbxFieldType.TypeRef:
			case EbxFieldType.Delegate:
			{
				uint encoded = reader.U32();
				reader.Skip( 4 );
				return encoded;
			}
			case EbxFieldType.BoxedValueRef:
			{
				uint encoded = reader.U32();
				reader.Skip( 4 );
				long disp = reader.I64();
				long target = (long)(position + 8) + disp - dataStart;
				return new EbxBoxedRef( encoded, target );
			}
			case EbxFieldType.Structure:
				return ReadObject( bytes, doc, dataStart, dataEnd, offsetToInstance, classRef, position );
			default:
				return null;
		}
	}

	static string RelativeString( ReadOnlySpan<byte> bytes, int dataStart, int dataEnd, int basePos, uint displacement )
	{
		if ( displacement == uint.MaxValue ) return string.Empty;
		long target = (long)basePos + displacement;
		if ( target < dataStart || target >= dataEnd ) return string.Empty;
		return ReadStringAt( bytes, (int)target, dataEnd );
	}
}
