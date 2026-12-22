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
	const uint Ebx1Magic = 0x0FB2D1CE;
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
		if ( bytes.Length >= 0x40 && System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( 0, 4 ) ) == Ebx1Magic )
			return ReadRootIdentityEbx1( bytes );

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
		if ( bytes.Length >= 0x40 && System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( 0, 4 ) ) == Ebx1Magic )
			return ReadHeaderSummaryEbx1( bytes );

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
		if ( bytes.Length >= 0x40 && System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian( bytes.Slice( 0, 4 ) ) == Ebx1Magic )
			return ReadEbx1( bytes );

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

	// =========================================================================
	// Classic Frostbite 3 EBX1 (0x0FB2D1CE — Mirror's Edge Catalyst, SWBF, BF1)
	// =========================================================================

	static uint Djb2Hash( string text )
	{
		uint h = 5381;
		for ( int i = 0; i < text.Length; i++ )
			h = (h * 33u) ^ text[i];
		return h;
	}

	static EbxImportRef ReadRootIdentityEbx1( ReadOnlySpan<byte> bytes )
	{
		var reader = new BinaryReaderEx( bytes );
		reader.Seek( 0x04 );
		int stringsOff = (int)reader.U32();
		reader.Seek( 0x12 );
		ushort exportedRepCount = reader.U16();
		reader.Seek( 0x1C );
		int stringsLen = (int)reader.U32();
		reader.Seek( 0x28 );
		var fileGuid = reader.ReadGuid();

		int dataStart = stringsOff + stringsLen;
		if ( exportedRepCount > 0 && dataStart + 16 <= bytes.Length )
		{
			reader.Seek( dataStart );
			return new EbxImportRef( fileGuid, reader.ReadGuid() );
		}
		return new EbxImportRef( fileGuid, Guid.Empty );
	}

	static (Guid FileGuid, string RootType) ReadHeaderSummaryEbx1( ReadOnlySpan<byte> bytes )
	{
		var reader = new BinaryReaderEx( bytes );
		reader.Seek( 0x0C );
		int extCount = (int)reader.U32();
		reader.Seek( 0x10 );
		ushort repCount = reader.U16();
		reader.Skip( 4 ); // exportedRepCount + uniqueClassCount
		ushort typeCount = reader.U16();
		ushort fieldCount = reader.U16();
		ushort typeNamesLen = reader.U16();
		reader.Seek( 0x28 );
		var fileGuid = reader.ReadGuid();

		if ( repCount == 0 || typeCount == 0 ) return (fileGuid, string.Empty);

		int tnStart = 0x40 + extCount * 32;
		if ( tnStart + typeNamesLen > bytes.Length ) return (fileGuid, string.Empty);

		var hashToName = BuildEbx1TypeNameMap( bytes.Slice( tnStart, typeNamesLen ) );
		int typesPos = tnStart + typeNamesLen + fieldCount * 16;
		int repPos = typesPos + typeCount * 16;
		if ( repPos + 2 > bytes.Length ) return (fileGuid, string.Empty);

		reader.Seek( repPos );
		ushort rootTypeIdx = reader.U16();
		if ( rootTypeIdx >= typeCount ) return (fileGuid, string.Empty);

		reader.Seek( typesPos + rootTypeIdx * 16 );
		uint rootHash = reader.U32();
		return (fileGuid, hashToName.GetValueOrDefault( rootHash, string.Empty ));
	}

	static Dictionary<uint, string> BuildEbx1TypeNameMap( ReadOnlySpan<byte> span )
	{
		var map = new Dictionary<uint, string>();
		int pos = 0;
		while ( pos < span.Length )
		{
			int zero = span[pos..].IndexOf( (byte)0 );
			if ( zero < 0 ) break;
			if ( zero > 0 )
			{
				var s = Encoding.ASCII.GetString( span.Slice( pos, zero ) );
				map.TryAdd( Djb2Hash( s ), s );
			}
			pos += zero + 1;
		}
		return map;
	}

	readonly record struct Ebx1ArrayInfo( uint Offset, uint Count, uint ComplexIndex );

	static EbxDocument ReadEbx1( ReadOnlySpan<byte> bytes )
	{
		var reader = new BinaryReaderEx( bytes );
		reader.Skip( 4 ); // magic 0x0FB2D1CE
		int stringsOff = (int)reader.U32();
		reader.U32(); // stringsAndDataLen
		int extCount = (int)reader.U32();
		ushort repeaterCount = reader.U16();
		ushort exportedRepeaterCount = reader.U16();
		reader.U16(); // uniqueClassCount
		ushort typeCount = reader.U16();
		ushort fieldCount = reader.U16();
		ushort typeNamesLen = reader.U16();
		int stringsLen = (int)reader.U32();
		int arrayCount = (int)reader.U32();
		int dataLen = (int)reader.U32();

		var doc = new EbxDocument { FileGuid = reader.ReadGuid() };
		reader.Skip( 8 ); // boxedValuesCount + boxedValuesOffset

		// 1. External GUID imports
		doc.Imports.Capacity = extCount;
		for ( int i = 0; i < extCount; i++ )
			doc.Imports.Add( new EbxImportRef( reader.ReadGuid(), reader.ReadGuid() ) );

		// 2. Type/Field ASCII names indexed by DJB2 hash
		int tnStart = reader.Position;
		var hashToName = BuildEbx1TypeNameMap( bytes.Slice( tnStart, typeNamesLen ) );
		reader.Seek( tnStart + typeNamesLen );

		// 3. Field descriptors (16B each)
		doc.Fields.Capacity = fieldCount;
		for ( int i = 0; i < fieldCount; i++ )
		{
			uint nameHash = reader.U32();
			ushort rawType = reader.U16();
			ushort classRef = reader.U16();
			uint dataOffset = reader.U32();
			reader.U32(); // secondaryOffset
			doc.Fields.Add( new EbxFieldDescriptor
			{
				NameHash = nameHash,
				Name = hashToName.GetValueOrDefault( nameHash, string.Empty ),
				EncodedType = rawType,
				ClassRef = classRef,
				DataOffset = dataOffset
			} );
		}

		// 4. Type descriptors (16B each)
		doc.Types.Capacity = typeCount;
		for ( int i = 0; i < typeCount; i++ )
		{
			uint nameHash = reader.U32();
			int fieldStart = reader.I32();
			byte fCount = reader.U8();
			byte alignment = reader.U8();
			ushort rawType = reader.U16();
			ushort size = reader.U16();
			reader.U16(); // secondarySize
			doc.Types.Add( new EbxTypeDescriptor
			{
				NameHash = nameHash,
				Name = hashToName.GetValueOrDefault( nameHash, string.Empty ),
				FieldIndex = fieldStart,
				FieldCount = fCount,
				Alignment = alignment,
				EncodedType = rawType,
				Size = size
			} );
		}

		// 5. Instance repeaters (4B each)
		var repeaters = new (ushort ComplexIndex, ushort Count)[repeaterCount];
		int totalInstances = 0;
		for ( int i = 0; i < repeaterCount; i++ )
		{
			ushort cIdx = reader.U16();
			ushort rCnt = reader.U16();
			repeaters[i] = (cIdx, rCnt);
			totalInstances += rCnt;
		}

		reader.Align( 16 );

		// 6. Array repeaters (12B each)
		var arrays = new Ebx1ArrayInfo[arrayCount];
		for ( int i = 0; i < arrayCount; i++ )
			arrays[i] = new Ebx1ArrayInfo( reader.U32(), reader.U32(), reader.U32() );

		int stringsEnd = Math.Min( bytes.Length, stringsOff + stringsLen );
		int dataStart = stringsEnd;
		int arrayDataStart = dataStart + dataLen;

		// 7. Decode all instances sequentially
		int cur = dataStart;
		doc.Instances.Capacity = totalInstances;
		for ( int repIdx = 0; repIdx < repeaters.Length; repIdx++ )
		{
			var (complexIdx, repCount) = repeaters[repIdx];
			if ( complexIdx >= doc.Types.Count ) break;
			var type = doc.Types[complexIdx];
			int align = Math.Max( 1, (int)type.Alignment );
			bool isExported = repIdx < exportedRepeaterCount;

			for ( int r = 0; r < repCount; r++ )
			{
				cur = dataStart + AlignUp( cur - dataStart, align );
				Guid instGuid = Guid.Empty;
				if ( isExported )
				{
					if ( cur + 16 > bytes.Length ) break;
					instGuid = new Guid( bytes.Slice( cur, 16 ) );
					cur += 16;
				}

				int instBase;
				int advance;
				if ( align != 4 )
				{
					instBase = cur;
					advance = type.Size;
				}
				else
				{
					instBase = cur - 8;
					advance = Math.Max( 0, type.Size - 8 );
				}

				var inst = new EbxInstance
				{
					Descriptor = complexIdx,
					DataOffset = (uint)Math.Max( 0, instBase - dataStart ),
					Exported = isExported,
					InstanceGuid = instGuid,
					TypeName = type.Name
				};

				if ( cur + advance <= bytes.Length )
					inst.Object = ReadEbx1Object( bytes, doc, arrays, stringsOff, stringsEnd, arrayDataStart, complexIdx, instBase, depth: 0 );

				doc.Instances.Add( inst );
				cur += advance;
			}
		}

		if ( doc.Instances.Count > 0 )
			doc.RootType = doc.Instances[0].TypeName ?? string.Empty;

		return doc;
	}

	static EbxObject ReadEbx1Object( ReadOnlySpan<byte> bytes, EbxDocument doc, Ebx1ArrayInfo[] arrays,
		int stringsOff, int stringsEnd, int arrayDataStart, int descriptor, int basePos, int depth )
	{
		if ( depth > 16 || (uint)descriptor >= (uint)doc.Types.Count ) return null;
		var type = doc.Types[descriptor];
		var obj = new EbxObject { Descriptor = descriptor, TypeName = type.Name };
		ReadEbx1Fields( bytes, doc, arrays, stringsOff, stringsEnd, arrayDataStart, obj, descriptor, type, basePos, depth );
		return obj;
	}

	static void ReadEbx1Fields( ReadOnlySpan<byte> bytes, EbxDocument doc, Ebx1ArrayInfo[] arrays,
		int stringsOff, int stringsEnd, int arrayDataStart, EbxObject output, int descriptor, EbxTypeDescriptor type, int basePos, int depth )
	{
		if ( depth > 16 ) return;
		for ( int i = 0; i < type.FieldCount; i++ )
		{
			int fIdx = type.FieldIndex + i;
			if ( (uint)fIdx >= (uint)doc.Fields.Count ) break;
			var field = doc.Fields[fIdx];
			var fType = (EbxFieldType)((field.EncodedType >> 4) & 0x1F);

			if ( field.Name == "$" )
			{
				if ( field.ClassRef < doc.Types.Count && field.ClassRef != descriptor )
				{
					int inheritBase = field.DataOffset is 0 or 8 ? basePos : basePos + (int)field.DataOffset - 8;
					ReadEbx1Fields( bytes, doc, arrays, stringsOff, stringsEnd, arrayDataStart, output, field.ClassRef, doc.Types[field.ClassRef], inheritBase, depth + 1 );
				}
				continue;
			}
			if ( fType == EbxFieldType.Inherited ) continue;

			int pos = basePos + (int)field.DataOffset;
			if ( pos < 0 || pos >= bytes.Length ) continue;
			var val = ReadEbx1Value( bytes, doc, arrays, stringsOff, stringsEnd, arrayDataStart, fType, field.ClassRef, pos, depth + 1 );
			output.Fields.Add( (field.Name ?? string.Empty, val) );
		}
	}

	static int Ebx1ElementSize( EbxDocument doc, EbxFieldType ft, ushort classRef ) => ft switch
	{
		EbxFieldType.Boolean or EbxFieldType.Int8 or EbxFieldType.UInt8 => 1,
		EbxFieldType.Int16 or EbxFieldType.UInt16 => 2,
		EbxFieldType.Int32 or EbxFieldType.UInt32 or EbxFieldType.Float32 or EbxFieldType.Enumeration
			or EbxFieldType.Pointer or EbxFieldType.CString or EbxFieldType.Array => 4,
		EbxFieldType.Int64 or EbxFieldType.UInt64 or EbxFieldType.Float64 or EbxFieldType.ResourceRef
			or EbxFieldType.FileRef or EbxFieldType.TypeRef or EbxFieldType.Delegate => 8,
		EbxFieldType.Guid => 16,
		EbxFieldType.Sha1 => 20,
		EbxFieldType.String => 32,
		EbxFieldType.Structure => classRef < doc.Types.Count ? doc.Types[classRef].Size : 4,
		_ => 4
	};

	static object ReadEbx1Value( ReadOnlySpan<byte> bytes, EbxDocument doc, Ebx1ArrayInfo[] arrays,
		int stringsOff, int stringsEnd, int arrayDataStart, EbxFieldType ft, ushort classRef, int pos, int depth )
	{
		if ( depth > 16 ) return null;
		var reader = new BinaryReaderEx( bytes );
		reader.Seek( pos );

		switch ( ft )
		{
			case EbxFieldType.Boolean: return reader.Remaining >= 1 && reader.U8() != 0;
			case EbxFieldType.Int8: return reader.Remaining >= 1 ? (long)reader.I8() : 0L;
			case EbxFieldType.UInt8: return reader.Remaining >= 1 ? (ulong)reader.U8() : 0UL;
			case EbxFieldType.Int16: return reader.Remaining >= 2 ? (long)reader.I16() : 0L;
			case EbxFieldType.UInt16: return reader.Remaining >= 2 ? (ulong)reader.U16() : 0UL;
			case EbxFieldType.Int32:
			case EbxFieldType.Enumeration: return reader.Remaining >= 4 ? (long)reader.I32() : 0L;
			case EbxFieldType.UInt32: return reader.Remaining >= 4 ? (ulong)reader.U32() : 0UL;
			case EbxFieldType.Int64: return reader.Remaining >= 8 ? reader.I64() : 0L;
			case EbxFieldType.UInt64: return reader.Remaining >= 8 ? reader.U64() : 0UL;
			case EbxFieldType.Float32: return reader.Remaining >= 4 ? reader.F32() : 0f;
			case EbxFieldType.Float64: return reader.Remaining >= 8 ? reader.F64() : 0d;
			case EbxFieldType.Guid: return reader.Remaining >= 16 ? reader.ReadGuid() : Guid.Empty;
			case EbxFieldType.Sha1: return reader.Remaining >= 20 ? reader.ReadSha1() : Array.Empty<byte>();
			case EbxFieldType.ResourceRef: return reader.Remaining >= 8 ? new EbxResourceRef( reader.U64() ) : new EbxResourceRef( 0 );
			case EbxFieldType.String: return reader.Remaining >= 32 ? reader.FixedString( 32 ) : string.Empty;
			case EbxFieldType.CString:
			{
				if ( reader.Remaining < 4 ) return string.Empty;
				uint off = reader.U32();
				if ( off == uint.MaxValue ) return string.Empty;
				return ReadStringAt( bytes, stringsOff + (int)off, stringsEnd );
			}
			case EbxFieldType.FileRef:
			{
				if ( reader.Remaining < 8 ) return string.Empty;
				uint off = reader.U32();
				if ( off == uint.MaxValue ) return string.Empty;
				return ReadStringAt( bytes, stringsOff + (int)off, stringsEnd );
			}
			case EbxFieldType.Pointer:
			{
				if ( reader.Remaining < 4 ) return new EbxPointerRef( true, false, -1 );
				uint raw = reader.U32();
				if ( raw == 0 ) return new EbxPointerRef( true, false, -1 );
				if ( (raw & 0x80000000u) != 0 )
				{
					int impIdx = (int)(raw & 0x7FFFFFFFu);
					return (uint)impIdx < (uint)doc.Imports.Count
						? new EbxPointerRef( false, true, impIdx )
						: new EbxPointerRef( true, false, -1 );
				}
				int instIndex = (int)raw - 1;
				return instIndex >= 0
					? new EbxPointerRef( false, false, instIndex )
					: new EbxPointerRef( true, false, -1 );
			}
			case EbxFieldType.Array:
			{
				if ( reader.Remaining < 4 ) return new List<object>();
				uint arrIdx = reader.U32();
				if ( arrIdx == 0 || arrIdx >= (uint)arrays.Length ) return new List<object>();
				var info = arrays[arrIdx];
				if ( info.Count == 0 || info.ComplexIndex >= (uint)doc.Types.Count )
					return new List<object>();
				var arrType = doc.Types[(int)info.ComplexIndex];
				if ( arrType.FieldCount == 0 || (uint)arrType.FieldIndex >= (uint)doc.Fields.Count )
					return new List<object>();

				var elemField = doc.Fields[arrType.FieldIndex];
				var elemType = (EbxFieldType)((elemField.EncodedType >> 4) & 0x1F);
				int elemSize = Math.Max( 1, Ebx1ElementSize( doc, elemType, elemField.ClassRef ) );
				int startPos = arrayDataStart + (int)info.Offset;
				if ( startPos < arrayDataStart || startPos >= bytes.Length ) return new List<object>();
				int maxFit = (bytes.Length - startPos) / elemSize;
				int count = (int)Math.Min( info.Count, (uint)Math.Min( maxFit, 262144 ) );
				var list = new List<object>( count );
				for ( int k = 0; k < count; k++ )
				{
					int ePos = startPos + k * elemSize;
					list.Add( ReadEbx1Value( bytes, doc, arrays, stringsOff, stringsEnd, arrayDataStart, elemType, elemField.ClassRef, ePos, depth + 1 ) );
				}
				return list;
			}
			case EbxFieldType.Structure:
				return ReadEbx1Object( bytes, doc, arrays, stringsOff, stringsEnd, arrayDataStart, classRef, pos, depth + 1 );
			default:
				return null;
		}
	}
}
