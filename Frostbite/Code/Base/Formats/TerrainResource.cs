using System.Buffers.Binary;

namespace Frostbite;

internal sealed class TerrainTileMesh
{
	public FrostbiteVertex[] Vertices;
	public int[] Indices;
	public BBox Bounds;
	public Vector3[] CollisionVertices;
	public int[] CollisionIndices;
}

internal sealed class ParsedTerrain
{
	public List<TerrainTileMesh> Tiles { get; } = [];
	public string AlbedoTexture;
	public string NormalTexture;
}

/// <summary>
/// Decodes Frostbite TerrainStreamingTree (0x22FE8AC8) quadtree AABB nodes and 265x265 16-bit heightfield chunks
/// into seamless, non-overlapping leaf terrain meshes and collision surfaces.
/// </summary>
internal static class TerrainResource
{
	public const uint StreamingTreeResourceType = 0x22FE8AC8;

	const int TileStride = 265;
	const int TileBorder = 4;
	const int TileInnerQuads = 256;
	const int MinHeightfieldBytes = TileStride * TileStride * 2;

	readonly record struct TreeNode( float X0, float Y0, float Z0, float X1, float Y1, float Z1 )
	{
		public float Width => X1 - X0;
		public float CenterX => (X0 + X1) * 0.5f;
		public float CenterZ => (Z0 + Z1) * 0.5f;
	}

	public static ParsedTerrain TryReadForLevel( FrostbiteData data, string levelPrefix )
	{
		if ( string.IsNullOrEmpty( levelPrefix ) ) return null;
		var mapToken = levelPrefix.TrimEnd( '/' );
		int lastSlash = mapToken.LastIndexOf( '/' );
		if ( lastSlash >= 0 ) mapToken = mapToken[(lastSlash + 1)..];
		if ( string.IsNullOrEmpty( mapToken ) ) return null;

		NativeAsset treeRes = null;
		foreach ( var res in data.AllResourcesOfType( StreamingTreeResourceType ) )
		{
			if ( res.Name.Contains( mapToken, StringComparison.OrdinalIgnoreCase ) )
			{
				treeRes = res;
				break;
			}
		}
		if ( treeRes is null ) return null;

		byte[] bytes;
		try { bytes = data.ReadAsset( treeRes ); }
		catch { return null; }
		if ( bytes is null || bytes.Length < 0x100 ) return null;

		// 1. Locate root AABB + compute exact uint16 -> meters heightScale
		int rootAabbOff = FindRootAabbOffset( bytes );
		if ( rootAabbOff < 0 || rootAabbOff + 37 > bytes.Length ) return null;

		float rootMaxY = BinaryPrimitives.ReadSingleLittleEndian( bytes.AsSpan( rootAabbOff + 16, 4 ) );
		ushort l0MaxH = BinaryPrimitives.ReadUInt16LittleEndian( bytes.AsSpan( rootAabbOff + 35, 2 ) );
		if ( l0MaxH == 0 || !float.IsFinite( rootMaxY ) || rootMaxY <= 0f ) return null;
		float heightScale = rootMaxY * 65535f / l0MaxH;
		if ( !float.IsFinite( heightScale ) || heightScale <= 0f || heightScale > 16384f ) return null;

		// 2. Collect all non-pyramid (L2+) quadtree AABB nodes
		var nodes = new List<TreeNode>( 256 );
		int maxNodeScan = Math.Min( bytes.Length - 33, 0x40000 );
		for ( int o = rootAabbOff; o <= maxNodeScan; o++ )
		{
			bool isPyr = bytes[o + 28] == 0x00 && bytes[o + 29] == 0x01 && bytes[o + 30] == 0x00 && bytes[o + 31] == 0x00 && bytes[o + 32] == 0x00;
			bool isPlain = bytes[o + 28] == 0x00 && bytes[o + 29] == 0x00 && bytes[o + 30] == 0x01 && bytes[o + 31] == 0x00 && bytes[o + 32] == 0x00;
			if ( !isPyr && !isPlain ) continue;

			float x0 = BinaryPrimitives.ReadSingleLittleEndian( bytes.AsSpan( o, 4 ) );
			float y0 = BinaryPrimitives.ReadSingleLittleEndian( bytes.AsSpan( o + 4, 4 ) );
			float z0 = BinaryPrimitives.ReadSingleLittleEndian( bytes.AsSpan( o + 8, 4 ) );
			float x1 = BinaryPrimitives.ReadSingleLittleEndian( bytes.AsSpan( o + 12, 4 ) );
			float y1 = BinaryPrimitives.ReadSingleLittleEndian( bytes.AsSpan( o + 16, 4 ) );
			float z1 = BinaryPrimitives.ReadSingleLittleEndian( bytes.AsSpan( o + 20, 4 ) );
			float w = x1 - x0;
			if ( float.IsFinite( w ) && w >= 4f && w <= 32768f && MathF.Abs( w - (z1 - z0) ) < 0.05f &&
				y1 >= y0 && y0 > -2000f && y1 < 10000f )
			{
				if ( isPlain )
					nodes.Add( new TreeNode( x0, y0, z0, x1, y1, z1 ) );
				o += isPyr ? 1390 : 32;
			}
		}
		if ( nodes.Count == 0 ) return null;

		// 3. Collect all heightfield chunk GUIDs from the StreamingTree tail
		// Each tail entry stores uint32 decompressedLen immediately preceding the 16-byte chunk GUID;
		// heightfield chunks have odd byte length >= 265*265*2, while mask/color chunks are even.
		int tailWindow = Math.Min( bytes.Length, Math.Max( 32768, nodes.Count * 96 ) );
		int tailStart = Math.Max( 4, bytes.Length - tailWindow );
		var hfChunks = new List<NativeAsset>( nodes.Count );
		var seenGuids = new HashSet<Guid>();
		for ( int o = tailStart; o + 16 <= bytes.Length; o++ )
		{
			var g = new Guid( bytes.AsSpan( o, 16 ) );
			if ( g == Guid.Empty || !seenGuids.Add( g ) ) continue;
			var ch = data.FindChunk( g );
			if ( ch is null ) continue;

			uint chunkLen = BinaryPrimitives.ReadUInt32LittleEndian( bytes.AsSpan( o - 4, 4 ) );
			if ( chunkLen >= MinHeightfieldBytes && (chunkLen & 1) == 1 )
			{
				hfChunks.Add( ch );
			}
			o += 15;
		}

		if ( hfChunks.Count == 0 ) return null;

		// If more odd chunks were caught than nodes, keep the trailing nodes.Count entries (exact 1-to-1 order)
		int pairCount = Math.Min( nodes.Count, hfChunks.Count );
		int chunkOffset = hfChunks.Count > nodes.Count ? hfChunks.Count - nodes.Count : 0;

		// 4. Identify leaf tiles (nodes that have no strictly smaller child node inside their footprint)
		var isLeaf = new bool[pairCount];
		for ( int i = 0; i < pairCount; i++ )
		{
			var a = nodes[i];
			bool hasChild = false;
			for ( int j = 0; j < pairCount; j++ )
			{
				if ( i == j ) continue;
				var b = nodes[j];
				if ( b.Width < a.Width * 0.75f &&
					b.CenterX >= a.X0 && b.CenterX <= a.X1 &&
					b.CenterZ >= a.Z0 && b.CenterZ <= a.Z1 )
				{
					hasChild = true;
					break;
				}
			}
			isLeaf[i] = !hasChild;
		}

		// 5. Build seamless vertex+index+collision buffers for every leaf tile
		var result = new ParsedTerrain();
		(result.AlbedoTexture, result.NormalTexture) = FindTerrainMaterialTextures( data, mapToken );

		for ( int i = 0; i < pairCount; i++ )
		{
			if ( !isLeaf[i] ) continue;
			var node = nodes[i];
			byte[] cb;
			try { cb = data.ReadAsset( hfChunks[chunkOffset + i] ); }
			catch { continue; }
			if ( cb is null || cb.Length < MinHeightfieldBytes ) continue;

			// Verify Y-range sanity against the node AABB so we never mispair a non-heightfield chunk
			if ( !VerifyTileHeightRange( cb, node, heightScale ) ) continue;

			// High-resolution tessellation for inner playable tiles (<= 256m -> 64x64 quads = 4m/vert), coarser for distant mountains
			int visualSubdivs = node.Width <= 300f ? 64 : (node.Width <= 600f ? 32 : 16);
			int colSubdivs = node.Width <= 300f ? 32 : 8;

			var tileMesh = BuildTileMesh( cb, node, heightScale, visualSubdivs, colSubdivs );
			if ( tileMesh is not null )
				result.Tiles.Add( tileMesh );
		}

		return result.Tiles.Count > 0 ? result : null;
	}

	static int FindRootAabbOffset( byte[] b )
	{
		int limit = Math.Min( 0xC0, b.Length - 36 );
		for ( int o = 0x50; o <= limit; o++ )
		{
			float x0 = BinaryPrimitives.ReadSingleLittleEndian( b.AsSpan( o, 4 ) );
			float y0 = BinaryPrimitives.ReadSingleLittleEndian( b.AsSpan( o + 4, 4 ) );
			float z0 = BinaryPrimitives.ReadSingleLittleEndian( b.AsSpan( o + 8, 4 ) );
			float x1 = BinaryPrimitives.ReadSingleLittleEndian( b.AsSpan( o + 12, 4 ) );
			float y1 = BinaryPrimitives.ReadSingleLittleEndian( b.AsSpan( o + 16, 4 ) );
			float z1 = BinaryPrimitives.ReadSingleLittleEndian( b.AsSpan( o + 20, 4 ) );
			if ( x0 < -100f && MathF.Abs( x0 - z0 ) < 0.1f && MathF.Abs( x1 + x0 ) < 0.1f &&
				MathF.Abs( z1 - x1 ) < 0.1f && y1 > y0 && y0 > -2000f && y1 < 10000f )
			{
				return o;
			}
		}
		return -1;
	}

	static bool VerifyTileHeightRange( byte[] cb, TreeNode node, float heightScale )
	{
		ushort mn = ushort.MaxValue, mx = 0;
		for ( int z = TileBorder; z <= TileBorder + TileInnerQuads; z += 16 )
		{
			int row = z * TileStride;
			for ( int x = TileBorder; x <= TileBorder + TileInnerQuads; x += 16 )
			{
				ushort v = BinaryPrimitives.ReadUInt16LittleEndian( cb.AsSpan( (row + x) * 2, 2 ) );
				if ( v < mn ) mn = v;
				if ( v > mx ) mx = v;
			}
		}
		float hMin = mn / 65535f * heightScale;
		float hMax = mx / 65535f * heightScale;
		// Allow small subsampling margin against the exact AABB
		return hMax >= node.Y0 - 15f && hMin <= node.Y1 + 15f;
	}

	static TerrainTileMesh BuildTileMesh( byte[] cb, TreeNode node, float heightScale, int subdivs, int colSubdivs )
	{
		int step = TileInnerQuads / subdivs;
		int grid = subdivs + 1;
		float w = node.Width;
		float cellMeters = w / subdivs;
		const float uvScaleMeters = 18f; // crisp ground texture tiling

		float SampleHeightMeters( int gx, int gz )
		{
			int cx = Math.Clamp( gx, 0, TileStride - 1 );
			int cz = Math.Clamp( gz, 0, TileStride - 1 );
			ushort raw = BinaryPrimitives.ReadUInt16LittleEndian( cb.AsSpan( (cz * TileStride + cx) * 2, 2 ) );
			return raw / 65535f * heightScale;
		}

		var verts = new FrostbiteVertex[grid * grid];
		var minB = new Vector3( float.MaxValue );
		var maxB = new Vector3( float.MinValue );

		for ( int iz = 0; iz < grid; iz++ )
		{
			int gz = TileBorder + iz * step;
			float fz = node.Z0 + (iz / (float)subdivs) * w;

			for ( int ix = 0; ix < grid; ix++ )
			{
				int gx = TileBorder + ix * step;
				float fx = node.X0 + (ix / (float)subdivs) * w;
				float hMeters = SampleHeightMeters( gx, gz );

				// Smooth normal using central differences in the 265x265 heightfield (including border samples for zero seam!)
				float hL = SampleHeightMeters( gx - step, gz );
				float hR = SampleHeightMeters( gx + step, gz );
				float hD = SampleHeightMeters( gx, gz - step );
				float hU = SampleHeightMeters( gx, gz + step );
				float dHdx = (hR - hL) / (2f * cellMeters);
				float dHdz = (hU - hD) / (2f * cellMeters);
				var normal = Space.Direction( -dHdx, 1f, -dHdz ).Normal;
				var tangent = Space.Direction( 1f, dHdx, 0f ).Normal;

				var pos = Space.Position( fx, hMeters, fz );
				minB = Vector3.Min( minB, pos );
				maxB = Vector3.Max( maxB, pos );

				verts[iz * grid + ix] = new FrostbiteVertex
				{
					Position = pos,
					Normal = normal,
					Tangent = new Vector4( tangent.x, tangent.y, tangent.z, 1f ),
					TexCoord = new Vector2( fx / uvScaleMeters, fz / uvScaleMeters ),
					Color = Color32.White
				};
			}
		}

		// Two triangles per quad, oriented upward (+Z) in s&box right-handed coordinates
		var indices = new int[subdivs * subdivs * 6];
		int idx = 0;
		for ( int iz = 0; iz < subdivs; iz++ )
		{
			for ( int ix = 0; ix < subdivs; ix++ )
			{
				int v00 = iz * grid + ix;
				int v10 = v00 + 1;
				int v01 = (iz + 1) * grid + ix;
				int v11 = v01 + 1;

				// (v01 - v00) x (v10 - v00) = (-dz, 0, 0) x (0, -dx, 0) = (0, 0, +dx*dz) -> faces +Z upward!
				indices[idx++] = v00;
				indices[idx++] = v01;
				indices[idx++] = v10;

				indices[idx++] = v10;
				indices[idx++] = v01;
				indices[idx++] = v11;
			}
		}

		// Coarser collision grid for fast physics
		int cStep = TileInnerQuads / colSubdivs;
		int cGrid = colSubdivs + 1;
		var colVerts = new Vector3[cGrid * cGrid];
		for ( int iz = 0; iz < cGrid; iz++ )
		{
			int gz = TileBorder + iz * cStep;
			float fz = node.Z0 + (iz / (float)colSubdivs) * w;
			for ( int ix = 0; ix < cGrid; ix++ )
			{
				int gx = TileBorder + ix * cStep;
				float fx = node.X0 + (ix / (float)colSubdivs) * w;
				colVerts[iz * cGrid + ix] = Space.Position( fx, SampleHeightMeters( gx, gz ), fz );
			}
		}
		var colIndices = new int[colSubdivs * colSubdivs * 6];
		int ci = 0;
		for ( int iz = 0; iz < colSubdivs; iz++ )
		{
			for ( int ix = 0; ix < colSubdivs; ix++ )
			{
				int v00 = iz * cGrid + ix;
				int v10 = v00 + 1;
				int v01 = (iz + 1) * cGrid + ix;
				int v11 = v01 + 1;
				colIndices[ci++] = v00; colIndices[ci++] = v01; colIndices[ci++] = v10;
				colIndices[ci++] = v10; colIndices[ci++] = v01; colIndices[ci++] = v11;
			}
		}

		return new TerrainTileMesh
		{
			Vertices = verts,
			Indices = indices,
			Bounds = new BBox( minB, maxB ),
			CollisionVertices = colVerts,
			CollisionIndices = colIndices
		};
	}

	public static (string Albedo, string Normal) FindTerrainMaterialTextures( FrostbiteData data, string mapToken )
	{
		// Pick clean, smooth biome-matched BF6 terrainmaterial textures (avoid craggy cliff/rock detail textures)
		var ml = mapToken.ToLowerInvariant();
		string[] exactCandidates = ml switch
		{
			var s when s.Contains( "firestorm" ) || s.Contains( "drylake" ) || s.Contains( "abbasid" ) || s.Contains( "badlands" ) || s.Contains( "outskirts" ) =>
			[
				"common/environment/asia/centralasia/terrainmaterials/dirtgravelsmooth_01/t_cas_dirtgravelsmooth_01_cs",
				"common/environment/asia/centralasia/terrainmaterials/dirtgravelrough_01/t_cas_dirtgravelrough_01_cs",
				"common/environment/northamerica/westusmountain/terrain/terrainmaterials/dirtgravel_01/t_wum_dirtgravel_01_cs"
			],
			var s when s.Contains( "aftermath" ) || s.Contains( "dumbo" ) || s.Contains( "plaza" ) =>
			[
				"common/environment/textures/terraintextures/t_asphalt_cs",
				"common/environment/europe/southerneurope/terrainmaterials/terraintextures/seu_asphaltrough_02/t_seu_asphaltrough_03_cs"
			],
			var s when s.Contains( "golmud" ) || s.Contains( "eastwood" ) || s.Contains( "atoll" ) || s.Contains( "paradise" ) =>
			[
				"common/environment/northamerica/westusmountain/terrain/terrainmaterials/gravelgrass_01_b/t_wum_gravelgrass_01_b_cs",
				"common/environment/asia/centralasia/terrainmaterials/dirtgravelsmooth_01/t_cas_dirtgravelsmooth_01_cs"
			],
			_ =>
			[
				"common/environment/northamerica/westusmountain/terrain/terrainmaterials/dirtgravel_01/t_wum_dirtgravel_01_cs",
				"common/environment/asia/centralasia/terrainmaterials/dirtgravelsmooth_01/t_cas_dirtgravelsmooth_01_cs",
				"common/environment/textures/terraintextures/t_asphalt_cs"
			]
		};

		string bestAlbedo = null;
		foreach ( var cand in exactCandidates )
		{
			if ( data.FindResource( cand ) is not null )
			{
				bestAlbedo = cand;
				break;
			}
		}

		if ( bestAlbedo is null )
		{
			foreach ( var tex in data.AllResourcesOfType( TextureResource.ResourceTypeHash ) )
			{
				var n = tex.Name.ToLowerInvariant();
				if ( !n.EndsWith( "_cs" ) && !n.EndsWith( "_c" ) ) continue;
				if ( !n.Contains( "terrainmaterials/" ) && !n.Contains( "terraintextures/" ) ) continue;
				if ( n.Contains( "cliff" ) || n.Contains( "noise" ) || n.Contains( "tile" ) || n.Contains( "array" ) ) continue;
				bestAlbedo = tex.Name;
				break;
			}
		}

		string bestNormal = null;
		if ( bestAlbedo is not null )
		{
			var stem = bestAlbedo.EndsWith( "_cs", StringComparison.OrdinalIgnoreCase )
				? bestAlbedo[..^3]
				: bestAlbedo[..^2];
			foreach ( var suf in new[] { "_nmt", "_nsm", "_nm", "_ny", "_nx", "_n" } )
			{
				if ( data.FindResource( stem + suf ) is not null )
				{
					bestNormal = stem + suf;
					break;
				}
			}
		}

		return (bestAlbedo, bestNormal);
	}
}
