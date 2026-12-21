using System.Buffers.Binary;
using System.Numerics;
using System.Text;

namespace Frostbite;

internal readonly record struct RawEbxInstance( int Index, uint Offset, uint Size, Guid TypeGuid, bool Exported, Guid InstanceGuid );
internal readonly record struct RawEbxArray( uint Offset, int Count, uint Hash, ushort EncodedType, ushort ClassRef, Guid ElementTypeGuid );

/// <summary>
/// Fast, reflection-free parser for stripped-REFL Frostbite EBX documents (EBXD + EFIX + EBXX).
/// Uses EFIX relocation tables and EBXX array metadata to read transforms, strings, imports,
/// resource refs, and typed arrays directly by known TypeGuid and byte offset.
/// </summary>
internal sealed class EbxRawDocument
{
	const uint Riff = 0x46464952;

	public Guid FileGuid { get; private set; }
	public byte[] Bytes { get; private set; }
	public int EbxdStart { get; private set; }
	public int EbxdEnd { get; private set; }
	public uint ArraysOffset { get; private set; }
	public uint BoxedValuesOffset { get; private set; }
	public uint StringsOffset { get; private set; }

	public Guid[] TypeGuids { get; private set; } = [];
	public RawEbxInstance[] Instances { get; private set; } = [];
	public EbxImportRef[] Imports { get; private set; } = [];
	public HashSet<uint> PointerOffsets { get; private set; } = [];
	public HashSet<uint> ResourceRefOffsets { get; private set; } = [];
	public HashSet<uint> ImportOffsets { get; private set; } = [];
	public RawEbxArray[] Arrays { get; private set; } = [];
	public Dictionary<uint, RawEbxArray> ArraysByOffset { get; private set; } = [];

	public static EbxRawDocument TryParse( byte[] bytes )
	{
		if ( bytes is null || bytes.Length < 48 ) return null;
		if ( BinaryPrimitives.ReadUInt32LittleEndian( bytes.AsSpan( 0, 4 ) ) != Riff ) return null;

		int ebxdStart = -1, ebxdEnd = -1, efixStart = -1, efixEnd = -1, ebxxStart = -1, ebxxEnd = -1;
		int pos = 12;
		while ( pos + 8 <= bytes.Length )
		{
			uint id = BinaryPrimitives.ReadUInt32BigEndian( bytes.AsSpan( pos, 4 ) );
			int sz = (int)BinaryPrimitives.ReadUInt32LittleEndian( bytes.AsSpan( pos + 4, 4 ) );
			int begin = pos + 8;
			int end = begin + sz;
			if ( sz < 0 || end > bytes.Length ) break;

			switch ( id )
			{
				case 0x45425844: // EBXD
					ebxdStart = (begin + 15) & ~15;
					ebxdEnd = end;
					break;
				case 0x45464958: // EFIX
					efixStart = begin;
					efixEnd = end;
					break;
				case 0x45425858: // EBXX
					ebxxStart = begin;
					ebxxEnd = end;
					break;
			}

			pos = end + (sz & 1);
		}

		if ( ebxdStart < 0 || efixStart < 0 || ebxdStart > ebxdEnd ) return null;

		var doc = new EbxRawDocument
		{
			Bytes = bytes,
			EbxdStart = ebxdStart,
			EbxdEnd = ebxdEnd
		};

		var span = bytes.AsSpan();
		int p = efixStart;
		if ( p + 20 > efixEnd ) return null;

		doc.FileGuid = new Guid( span.Slice( p, 16 ) ); p += 16;
		int typeCount = BinaryPrimitives.ReadInt32LittleEndian( span.Slice( p, 4 ) ); p += 4;
		if ( typeCount < 0 || p + typeCount * 16 > efixEnd ) return null;

		var typeGuids = new Guid[typeCount];
		for ( int i = 0; i < typeCount; i++ )
		{
			typeGuids[i] = new Guid( span.Slice( p, 16 ) );
			p += 16;
		}
		doc.TypeGuids = typeGuids;

		int sigCount = BinaryPrimitives.ReadInt32LittleEndian( span.Slice( p, 4 ) ); p += 4;
		if ( sigCount < 0 || p + sigCount * 4 > efixEnd ) return null;
		p += sigCount * 4;

		int exportedCount = BinaryPrimitives.ReadInt32LittleEndian( span.Slice( p, 4 ) ); p += 4;
		int instCount = BinaryPrimitives.ReadInt32LittleEndian( span.Slice( p, 4 ) ); p += 4;
		if ( instCount < 0 || p + instCount * 4 > efixEnd ) return null;

		var instOffsets = new uint[instCount];
		for ( int i = 0; i < instCount; i++ )
		{
			instOffsets[i] = BinaryPrimitives.ReadUInt32LittleEndian( span.Slice( p, 4 ) );
			p += 4;
		}

		int ptrCount = BinaryPrimitives.ReadInt32LittleEndian( span.Slice( p, 4 ) ); p += 4;
		if ( ptrCount < 0 || p + ptrCount * 4 > efixEnd ) return null;
		var ptrOffsets = new HashSet<uint>( ptrCount );
		for ( int i = 0; i < ptrCount; i++ )
		{
			ptrOffsets.Add( BinaryPrimitives.ReadUInt32LittleEndian( span.Slice( p, 4 ) ) );
			p += 4;
		}
		doc.PointerOffsets = ptrOffsets;

		int resCount = BinaryPrimitives.ReadInt32LittleEndian( span.Slice( p, 4 ) ); p += 4;
		if ( resCount < 0 || p + resCount * 4 > efixEnd ) return null;
		var resOffsets = new HashSet<uint>( resCount );
		for ( int i = 0; i < resCount; i++ )
		{
			resOffsets.Add( BinaryPrimitives.ReadUInt32LittleEndian( span.Slice( p, 4 ) ) );
			p += 4;
		}
		doc.ResourceRefOffsets = resOffsets;

		int impCount = BinaryPrimitives.ReadInt32LittleEndian( span.Slice( p, 4 ) ); p += 4;
		if ( impCount < 0 || p + impCount * 32 > efixEnd ) return null;
		var imports = new EbxImportRef[impCount];
		for ( int i = 0; i < impCount; i++ )
		{
			imports[i] = new EbxImportRef( new Guid( span.Slice( p, 16 ) ), new Guid( span.Slice( p + 16, 16 ) ) );
			p += 32;
		}
		doc.Imports = imports;

		int impOffCount = BinaryPrimitives.ReadInt32LittleEndian( span.Slice( p, 4 ) ); p += 4;
		if ( impOffCount < 0 || p + impOffCount * 4 > efixEnd ) return null;
		var impOffsets = new HashSet<uint>( impOffCount );
		for ( int i = 0; i < impOffCount; i++ )
		{
			impOffsets.Add( BinaryPrimitives.ReadUInt32LittleEndian( span.Slice( p, 4 ) ) );
			p += 4;
		}
		doc.ImportOffsets = impOffsets;

		int tiCount = BinaryPrimitives.ReadInt32LittleEndian( span.Slice( p, 4 ) ); p += 4;
		if ( tiCount < 0 || p + tiCount * 4 > efixEnd ) return null;
		p += tiCount * 4;

		if ( p + 12 <= efixEnd )
		{
			doc.ArraysOffset = BinaryPrimitives.ReadUInt32LittleEndian( span.Slice( p, 4 ) );
			doc.BoxedValuesOffset = BinaryPrimitives.ReadUInt32LittleEndian( span.Slice( p + 4, 4 ) );
			doc.StringsOffset = BinaryPrimitives.ReadUInt32LittleEndian( span.Slice( p + 8, 4 ) );
		}

		// Build instance records
		var instances = new RawEbxInstance[instCount];
		for ( int i = 0; i < instCount; i++ )
		{
			uint off = instOffsets[i];
			uint end = i + 1 < instCount ? instOffsets[i + 1] : doc.ArraysOffset;
			int abs = ebxdStart + (int)off;
			ushort cref = abs + 2 <= ebxdEnd ? BinaryPrimitives.ReadUInt16LittleEndian( span.Slice( abs, 2 ) ) : (ushort)0;
			Guid tGuid = cref < typeGuids.Length ? typeGuids[cref] : Guid.Empty;
			Guid instGuid = (i < exportedCount && off >= 16 && abs - 16 >= ebxdStart)
				? new Guid( span.Slice( abs - 16, 16 ) )
				: Guid.Empty;
			instances[i] = new RawEbxInstance( i, off, end > off ? end - off : 0, tGuid, i < exportedCount, instGuid );
		}
		doc.Instances = instances;

		// Parse EBXX arrays
		if ( ebxxStart >= 0 && ebxxStart + 8 <= ebxxEnd )
		{
			int ep = ebxxStart;
			int arrCount = BinaryPrimitives.ReadInt32LittleEndian( span.Slice( ep, 4 ) );
			ep += 8; // skip boxedCount
			if ( arrCount > 0 && ep + arrCount * 16 <= ebxxEnd )
			{
				var arrays = new RawEbxArray[arrCount];
				var byOff = new Dictionary<uint, RawEbxArray>( arrCount );
				for ( int i = 0; i < arrCount; i++ )
				{
					uint aOff = BinaryPrimitives.ReadUInt32LittleEndian( span.Slice( ep, 4 ) );
					int aCnt = BinaryPrimitives.ReadInt32LittleEndian( span.Slice( ep + 4, 4 ) );
					uint aHash = BinaryPrimitives.ReadUInt32LittleEndian( span.Slice( ep + 8, 4 ) );
					ushort aEnc = BinaryPrimitives.ReadUInt16LittleEndian( span.Slice( ep + 12, 2 ) );
					ushort aCref = BinaryPrimitives.ReadUInt16LittleEndian( span.Slice( ep + 14, 2 ) );
					ep += 16;
					var elemType = aCref < typeGuids.Length ? typeGuids[aCref] : Guid.Empty;
					var rec = new RawEbxArray( aOff, aCnt, aHash, aEnc, aCref, elemType );
					arrays[i] = rec;
					byOff[aOff] = rec;
				}
				doc.Arrays = arrays;
				doc.ArraysByOffset = byOff;
			}
		}

		return doc;
	}

	public bool TryReadImport( uint ebxdOffset, out EbxImportRef importRef )
	{
		importRef = default;
		if ( !ImportOffsets.Contains( ebxdOffset ) ) return false;
		int abs = EbxdStart + (int)ebxdOffset;
		if ( abs + 4 > EbxdEnd ) return false;
		int encoded = BinaryPrimitives.ReadInt32LittleEndian( Bytes.AsSpan( abs, 4 ) );
		if ( (encoded & 1) == 0 ) return false;
		int idx = encoded >> 1;
		if ( (uint)idx >= (uint)Imports.Length ) return false;
		importRef = Imports[idx];
		return true;
	}

	public bool TryReadResourceRef( uint ebxdOffset, out ulong resourceId )
	{
		resourceId = 0;
		if ( !ResourceRefOffsets.Contains( ebxdOffset ) ) return false;
		int abs = EbxdStart + (int)ebxdOffset;
		if ( abs + 8 > EbxdEnd ) return false;
		resourceId = BinaryPrimitives.ReadUInt64LittleEndian( Bytes.AsSpan( abs, 8 ) );
		return resourceId != 0;
	}

	public bool TryReadPointerTarget( uint ebxdOffset, out uint targetOffset )
	{
		targetOffset = 0;
		if ( !PointerOffsets.Contains( ebxdOffset ) ) return false;
		int abs = EbxdStart + (int)ebxdOffset;
		if ( abs + 4 > EbxdEnd ) return false;
		int disp = BinaryPrimitives.ReadInt32LittleEndian( Bytes.AsSpan( abs, 4 ) );
		long target = (long)ebxdOffset + disp;
		if ( target < 0 || EbxdStart + target > EbxdEnd ) return false;
		targetOffset = (uint)target;
		return true;
	}

	public bool TryReadArray( uint ebxdOffset, out RawEbxArray array )
	{
		array = default;
		return TryReadPointerTarget( ebxdOffset, out uint target ) && ArraysByOffset.TryGetValue( target, out array );
	}

	public string TryReadString( uint ebxdOffset )
	{
		if ( !TryReadPointerTarget( ebxdOffset, out uint target ) ) return null;
		int abs = EbxdStart + (int)target;
		if ( abs < EbxdStart || abs >= EbxdEnd ) return null;
		int end = abs;
		while ( end < EbxdEnd && Bytes[end] != 0 ) end++;
		return Encoding.UTF8.GetString( Bytes, abs, end - abs );
	}

	/// <summary>Reads a 64-byte Frostbite LinearTransform (4x Vec3 padded to 16 bytes) and converts to s&amp;box Matrix4x4 (inches).</summary>
	public Matrix4x4 ReadLinearTransformSbox( uint ebxdOffset )
	{
		int abs = EbxdStart + (int)ebxdOffset;
		if ( abs + 64 > EbxdEnd ) return Matrix4x4.Identity;
		var s = Bytes.AsSpan( abs, 64 );
		var right = new Vector3(
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 0, 4 ) ),
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 4, 4 ) ),
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 8, 4 ) ) );
		var up = new Vector3(
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 16, 4 ) ),
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 20, 4 ) ),
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 24, 4 ) ) );
		var forward = new Vector3(
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 32, 4 ) ),
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 36, 4 ) ),
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 40, 4 ) ) );
		var trans = new Vector3(
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 48, 4 ) ),
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 52, 4 ) ),
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 56, 4 ) ) );
		return Space.FromLinearTransform( right, up, forward, trans );
	}

	/// <summary>Reads a 64-byte Frostbite LinearTransform in native Frostbite metres (without basis change).</summary>
	public Matrix4x4 ReadLinearTransformNative( uint ebxdOffset )
	{
		int abs = EbxdStart + (int)ebxdOffset;
		if ( abs + 64 > EbxdEnd ) return Matrix4x4.Identity;
		var s = Bytes.AsSpan( abs, 64 );
		return new Matrix4x4(
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 0, 4 ) ),
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 4, 4 ) ),
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 8, 4 ) ), 0,
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 16, 4 ) ),
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 20, 4 ) ),
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 24, 4 ) ), 0,
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 32, 4 ) ),
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 36, 4 ) ),
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 40, 4 ) ), 0,
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 48, 4 ) ),
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 52, 4 ) ),
			BinaryPrimitives.ReadSingleLittleEndian( s.Slice( 56, 4 ) ), 1 );
	}
}
