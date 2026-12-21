using System.Buffers.Binary;
using System.Numerics;

namespace Frostbite;

internal sealed class PhysicsMeshPart
{
	public Vector3[] Vertices;
	public int[] Indices;
	public Transform Transform;
}

/// <summary>Reads Frostbite PhysicsResource (0x41759364, magic 0x69AF7015) collision meshes into s&amp;box space.</summary>
internal sealed class PhysicsResource
{
	public const uint ResourceTypeHash = 0x41759364;
	const uint Magic = 0x69AF7015;
	const int TableOffsets = 0x24;
	const int GeometryStride = 84;
	const int PartStride = 72;
	const int SlotField = 36;

	public bool IsDynamic { get; init; }
	public List<PhysicsMeshPart> Parts { get; } = [];

	public static PhysicsResource TryRead( ReadOnlySpan<byte> data )
	{
		if ( data.Length < 0x38 ) return null;
		uint version = BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( 0x00, 4 ) );
		uint magic = BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( 0x04, 4 ) );
		if ( magic != Magic || version > 4 ) return null;

		bool dynamic = BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( 0x08, 4 ) ) != 0;
		int partCount = (int)BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( 0x0C, 4 ) );
		int geomCount = (int)BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( 0x18, 4 ) );
		if ( partCount <= 0 || geomCount <= 0 || partCount > 100_000 || geomCount > 100_000 ) return null;

		int geomTable = ResolveSelfRelative( data, TableOffsets + 4 );
		int partTable = ResolveSelfRelative( data, TableOffsets + 12 );
		if ( geomTable < 0 || partTable < 0 ) return null;
		if ( geomTable + geomCount * GeometryStride > data.Length ) return null;
		if ( partTable + partCount * PartStride > data.Length ) return null;

		var geoms = new (Vector3[] Verts, int[] Tris)?[geomCount];
		for ( int g = 0; g < geomCount; g++ )
		{
			int rec = geomTable + g * GeometryStride;
			int vertCount = BinaryPrimitives.ReadUInt16LittleEndian( data.Slice( rec + 24, 2 ) );
			int edgeCount = BinaryPrimitives.ReadUInt16LittleEndian( data.Slice( rec + 26, 2 ) );
			uint faceWord = BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( rec + 28, 4 ) );
			int faceCount = (int)(faceWord & 0xFFFFu);
			if ( vertCount < 3 || edgeCount < 3 || faceCount <= 0 ) continue;

			int posOff = ResolveSelfRelative( data, rec + SlotField + 0 * 4 );
			int edgeVertOff = ResolveSelfRelative( data, rec + SlotField + 3 * 4 );
			int faceStartOff = ResolveSelfRelative( data, rec + SlotField + 7 * 4 );
			if ( posOff < 0 || edgeVertOff < 0 || faceStartOff < 0 ) continue;
			if ( posOff + vertCount * 12 > data.Length ) continue;
			if ( edgeVertOff + edgeCount * 2 > data.Length ) continue;
			if ( faceStartOff + (faceCount + 1) * 2 > data.Length ) continue;

			var verts = new Vector3[vertCount];
			for ( int v = 0; v < vertCount; v++ )
			{
				int at = posOff + v * 12;
				float x = BinaryPrimitives.ReadSingleLittleEndian( data.Slice( at, 4 ) );
				float y = BinaryPrimitives.ReadSingleLittleEndian( data.Slice( at + 4, 4 ) );
				float z = BinaryPrimitives.ReadSingleLittleEndian( data.Slice( at + 8, 4 ) );
				verts[v] = Space.Position( x, y, z );
			}

			var tris = new List<int>( faceCount * 3 );
			for ( int f = 0; f < faceCount; f++ )
			{
				int s0 = BinaryPrimitives.ReadUInt16LittleEndian( data.Slice( faceStartOff + f * 2, 2 ) );
				int s1 = BinaryPrimitives.ReadUInt16LittleEndian( data.Slice( faceStartOff + (f + 1) * 2, 2 ) );
				int n = s1 - s0;
				if ( n < 3 || s1 > edgeCount ) continue;

				int v0 = BinaryPrimitives.ReadUInt16LittleEndian( data.Slice( edgeVertOff + s0 * 2, 2 ) );
				for ( int k = 1; k + 1 < n; k++ )
				{
					int v1 = BinaryPrimitives.ReadUInt16LittleEndian( data.Slice( edgeVertOff + (s0 + k) * 2, 2 ) );
					int v2 = BinaryPrimitives.ReadUInt16LittleEndian( data.Slice( edgeVertOff + (s0 + k + 1) * 2, 2 ) );
					if ( v0 < vertCount && v1 < vertCount && v2 < vertCount )
					{
						tris.Add( v0 );
						tris.Add( v1 );
						tris.Add( v2 );
					}
				}
			}

			if ( tris.Count >= 3 )
				geoms[g] = (verts, tris.ToArray());
		}

		var result = new PhysicsResource { IsDynamic = dynamic };
		for ( int p = 0; p < partCount; p++ )
		{
			int rec = partTable + p * PartStride;
			int geomIdx = (int)BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( rec + 0x38, 4 ) );
			if ( (uint)geomIdx >= (uint)geomCount || geoms[geomIdx] is not { } geom ) continue;

			float qx = BinaryPrimitives.ReadSingleLittleEndian( data.Slice( rec + 0, 4 ) );
			float qy = BinaryPrimitives.ReadSingleLittleEndian( data.Slice( rec + 4, 4 ) );
			float qz = BinaryPrimitives.ReadSingleLittleEndian( data.Slice( rec + 8, 4 ) );
			float qw = BinaryPrimitives.ReadSingleLittleEndian( data.Slice( rec + 12, 4 ) );
			float tx = BinaryPrimitives.ReadSingleLittleEndian( data.Slice( rec + 0x10, 4 ) );
			float ty = BinaryPrimitives.ReadSingleLittleEndian( data.Slice( rec + 0x14, 4 ) );
			float tz = BinaryPrimitives.ReadSingleLittleEndian( data.Slice( rec + 0x18, 4 ) );

			var q = new Quaternion( qx, qy, qz, qw );
			if ( q.LengthSquared() < 1e-6f ) q = Quaternion.Identity;
			else q = Quaternion.Normalize( q );

			var tf = new Transform( Space.Position( tx, ty, tz ), Space.Rotate( q ), Vector3.One );
			result.Parts.Add( new PhysicsMeshPart
			{
				Vertices = geom.Verts,
				Indices = geom.Tris,
				Transform = tf
			} );
		}

		return result.Parts.Count > 0 ? result : null;
	}

	static int ResolveSelfRelative( ReadOnlySpan<byte> data, int fieldOffset )
	{
		if ( fieldOffset + 4 > data.Length ) return -1;
		uint rel = BinaryPrimitives.ReadUInt32LittleEndian( data.Slice( fieldOffset, 4 ) );
		if ( rel == 0 ) return -1;
		long target = (long)fieldOffset + rel;
		return target >= 0 && target < data.Length ? (int)target : -1;
	}
}
