using System.Numerics;
using System.Runtime.InteropServices;

namespace Frostbite;

[StructLayout( LayoutKind.Sequential )]
internal struct FrostbiteVertex
{
	[VertexLayout.Position] public Vector3 Position;
	[VertexLayout.Normal] public Vector3 Normal;
	[VertexLayout.Tangent] public Vector4 Tangent;
	[VertexLayout.TexCoord] public Vector2 TexCoord;
	[VertexLayout.Color] public Color32 Color;
}

[StructLayout( LayoutKind.Sequential )]
internal struct FrostbiteSkinnedVertex
{
	[VertexLayout.Position] public Vector3 Position;
	[VertexLayout.Normal] public Vector3 Normal;
	[VertexLayout.Tangent] public Vector4 Tangent;
	[VertexLayout.TexCoord] public Vector2 TexCoord;
	[VertexLayout.Color] public Color32 Color;
	[VertexLayout.BlendIndices] public Color32 BlendIndices;
	[VertexLayout.BlendWeight] public Color32 BlendWeights;
}

internal static class Geometry
{
	public static FrostbiteVertex[] BuildRigidVertices( MeshSectionData section )
	{
		int count = section.Positions.Length;
		var vertices = new FrostbiteVertex[count];
		var normals = section.Normals;
		var tangents = section.Tangents;
		var uvs = section.UVs;
		var colors = section.Colors;

		for ( int i = 0; i < count; i++ )
		{
			var pos = Space.Position( section.Positions[i] );
			var nrm = normals is not null ? Space.Direction( normals[i] ).Normal : Vector3.Up;
			Vector4 t;
			if ( tangents is not null )
			{
				var td = Space.Direction( tangents[i].x, tangents[i].y, tangents[i].z ).Normal;
				t = new Vector4( td.x, td.y, td.z, tangents[i].w );
			}
			else
			{
				t = new Vector4( 1, 0, 0, 1 );
			}

			var uv = uvs is not null ? uvs[i] : Vector2.Zero;
			var col = colors is not null ? colors[i] : Color32.White;

			vertices[i] = new FrostbiteVertex
			{
				Position = pos,
				Normal = nrm,
				Tangent = t,
				TexCoord = uv,
				Color = col
			};
		}
		return vertices;
	}

	public static FrostbiteSkinnedVertex[] BuildSkinnedVertices( MeshSectionData section, int boneCount, Dictionary<ushort, byte> boneRemap )
	{
		int count = section.Positions.Length;
		var vertices = new FrostbiteSkinnedVertex[count];
		var normals = section.Normals;
		var tangents = section.Tangents;
		var uvs = section.UVs;
		var colors = section.Colors;
		var bi = section.BoneIndices;
		var bw = section.BoneWeights;

		byte Remap( ushort raw )
		{
			if ( boneRemap is not null && boneRemap.TryGetValue( raw, out byte mapped ) ) return mapped;
			return (byte)Math.Clamp( (int)raw, 0, Math.Max( 0, Math.Min( 255, boneCount - 1 ) ) );
		}

		for ( int i = 0; i < count; i++ )
		{
			var pos = Space.Position( section.Positions[i] );
			var nrm = normals is not null ? Space.Direction( normals[i] ).Normal : Vector3.Up;
			Vector4 t;
			if ( tangents is not null )
			{
				var td = Space.Direction( tangents[i].x, tangents[i].y, tangents[i].z ).Normal;
				t = new Vector4( td.x, td.y, td.z, tangents[i].w );
			}
			else
			{
				t = new Vector4( 1, 0, 0, 1 );
			}

			var uv = uvs is not null ? uvs[i] : Vector2.Zero;
			var col = colors is not null ? colors[i] : Color32.White;

			Color32 indices = new( 0, 0, 0, 0 );
			Color32 weights = new( 255, 0, 0, 0 );
			if ( bi is not null && bw is not null )
			{
				int o = i * 4;
				indices = new Color32( Remap( bi[o] ), Remap( bi[o + 1] ), Remap( bi[o + 2] ), Remap( bi[o + 3] ) );
				weights = new Color32( bw[o], bw[o + 1], bw[o + 2], bw[o + 3] );
			}

			vertices[i] = new FrostbiteSkinnedVertex
			{
				Position = pos,
				Normal = nrm,
				Tangent = t,
				TexCoord = uv,
				Color = col,
				BlendIndices = indices,
				BlendWeights = weights
			};
		}
		return vertices;
	}

	public static void FlipWinding( Span<int> indices )
	{
		for ( int i = 0; i + 2 < indices.Length; i += 3 )
			(indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);
	}

	public static BBox ComputeBounds( ReadOnlySpan<FrostbiteVertex> vertices )
	{
		if ( vertices.Length == 0 ) return new BBox( Vector3.Zero, Vector3.Zero );
		var min = vertices[0].Position;
		var max = vertices[0].Position;
		for ( int i = 1; i < vertices.Length; i++ )
		{
			min = Vector3.Min( min, vertices[i].Position );
			max = Vector3.Max( max, vertices[i].Position );
		}
		return new BBox( min, max );
	}

	public static BBox ComputeBounds( ReadOnlySpan<FrostbiteSkinnedVertex> vertices )
	{
		if ( vertices.Length == 0 ) return new BBox( Vector3.Zero, Vector3.Zero );
		var min = vertices[0].Position;
		var max = vertices[0].Position;
		for ( int i = 1; i < vertices.Length; i++ )
		{
			min = Vector3.Min( min, vertices[i].Position );
			max = Vector3.Max( max, vertices[i].Position );
		}
		return new BBox( min, max );
	}
}
