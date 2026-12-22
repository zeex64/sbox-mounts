using IWEngine.Formats;
using IWEngine.T6;
using IWEngine.Zone;
using Sandbox.Rendering;

namespace IWEngine.T6.Loaders;

/// <summary>
/// Loads Treyarch T6 (Black Ops II) maps (<c>GfxWorld</c>, <c>clipMap_t</c>, <c>ComWorld</c>, <c>MapEnts</c>)
/// directly into an s&amp;box <see cref="Scene"/> with world meshes, lightmaps, skybox, static models,
/// dynamic sun/fog/lights, physics collision, and player spawn points.
/// </summary>
internal sealed class T6MapLoader
{
	const int GfxWorldVertex0Stride = 36;
	const int MaxVertsPerBatch = 56000;

	public struct IwWorldVertex
	{
		[VertexLayout.Position] public Vector3 Position;
		[VertexLayout.Normal] public Vector3 Normal;
		[VertexLayout.Tangent] public Vector4 Tangent;
		[VertexLayout.TexCoord] public Vector2 TexCoord;
		[VertexLayout.TexCoord( 1 )] public Vector2 LightmapCoord;
		[VertexLayout.Color] public Color32 Color;
	}

	public sealed class ParsedEntity
	{
		public Dictionary<string, string> Properties { get; } = new( StringComparer.OrdinalIgnoreCase );
		public string ClassName => Properties.GetValueOrDefault( "classname", "" );

		public bool TryGetVector3( string key, out Vector3 value )
		{
			value = Vector3.Zero;
			if ( !Properties.TryGetValue( key, out var raw ) || string.IsNullOrWhiteSpace( raw ) )
				return false;
			var parts = raw.Split( ' ', StringSplitOptions.RemoveEmptyEntries );
			if ( parts.Length < 3 ) return false;
			if ( float.TryParse( parts[0], System.Globalization.CultureInfo.InvariantCulture, out float x )
				&& float.TryParse( parts[1], System.Globalization.CultureInfo.InvariantCulture, out float y )
				&& float.TryParse( parts[2], System.Globalization.CultureInfo.InvariantCulture, out float z ) )
			{
				value = new Vector3( x, y, z );
				return true;
			}
			return false;
		}
	}

	readonly T6TextureLoader _textures;
	readonly T6MaterialLoader _materials;
	readonly T6ModelLoader _models;

	public T6MapLoader( T6TextureLoader textures, T6MaterialLoader materials, T6ModelLoader models )
	{
		_textures = textures;
		_materials = materials;
		_models = models;
	}

	public void PopulateScene( ZoneMemory mem, IReadOnlyList<IPakArchive> ipaks, string mapName )
	{
		var root = new GameObject( true, $"BO2_Map_{mapName}" ) { IsStatic = true };

		var worldAsset = mem.Assets.FirstOrDefault( a => a.AssetType == T6AssetType.GfxWorld );
		var clipAsset = mem.Assets.FirstOrDefault( a => a.AssetType == T6AssetType.ClipMapPvs || a.AssetType == T6AssetType.ClipMap );
		var comWorldAsset = mem.Assets.FirstOrDefault( a => a.AssetType == T6AssetType.ComWorld );

		if ( !worldAsset.Ptr.IsNull )
		{
			BuildLightingAndAtmosphere( root, mem, worldAsset.Ptr, comWorldAsset.Ptr );
			BuildSkybox( root, mem, worldAsset.Ptr, ipaks );
			BuildWorldSurfaces( root, mem, worldAsset.Ptr, ipaks );
			BuildStaticModels( root, mem, worldAsset.Ptr, ipaks );
		}

		if ( !clipAsset.Ptr.IsNull )
		{
			BuildClipCollision( root, mem, clipAsset.Ptr );
			BuildMapEntities( root, mem, clipAsset.Ptr );
		}
		else
		{
			EnsureSpawnPoint( root, new Vector3( 0, 0, 96 ), Rotation.Identity );
		}
	}

	void BuildLightingAndAtmosphere( GameObject root, ZoneMemory mem, ZonePtr wp, ZonePtr comWorldPtr )
	{
		// Read SunLightParseParams.initWorldSun[0] (offset 64 inside sunParse)
		int sunOff = T6Offsets.GfxWorld.sunParse + T6Offsets.SunLightParseParams.initWorldSun;
		float pitch = mem.ReadSingle( wp, sunOff + 4 );
		float yaw = mem.ReadSingle( wp, sunOff + 8 );
		float ambR = mem.ReadSingle( wp, sunOff + 16 );
		float ambG = mem.ReadSingle( wp, sunOff + 20 );
		float ambB = mem.ReadSingle( wp, sunOff + 24 );
		float sunR = mem.ReadSingle( wp, sunOff + 32 );
		float sunG = mem.ReadSingle( wp, sunOff + 36 );
		float sunB = mem.ReadSingle( wp, sunOff + 40 );
		float skyR = mem.ReadSingle( wp, sunOff + 64 );
		float skyG = mem.ReadSingle( wp, sunOff + 68 );
		float skyB = mem.ReadSingle( wp, sunOff + 72 );

		// Validate sun values (some night/Zombies maps have low/zero sun)
		if ( !float.IsFinite( pitch ) || !float.IsFinite( yaw ) || (MathF.Abs( pitch ) < 0.01f && MathF.Abs( yaw ) < 0.01f) )
		{
			pitch = 45f;
			yaw = 135f;
		}

		var sunColor = (sunR > 0.02f || sunG > 0.02f || sunB > 0.02f)
			? NormalizeHdrColor( sunR, sunG, sunB, 1.8f )
			: new Color( 0.95f, 0.90f, 0.80f );

		var skyColor = (skyR > 0.02f || skyG > 0.02f || skyB > 0.02f)
			? NormalizeHdrColor( skyR, skyG, skyB, 0.65f )
			: new Color( 0.35f, 0.45f, 0.60f );

		var sunGo = new GameObject( root, true, "BO2_Sun" );
		sunGo.WorldRotation = Rotation.From( Math.Clamp( MathF.Abs( pitch ), 12f, 82f ), yaw + 180f, 0f );
		var sun = sunGo.AddComponent<DirectionalLight>();
		sun.LightColor = sunColor;
		sun.SkyColor = skyColor;
		sun.Shadows = true;

		// Ambient fill so shadows aren't crushed pitch-black
		var ambGo = new GameObject( root, true, "BO2_Ambient" );
		var amb = ambGo.AddComponent<AmbientLight>();
		var ambCol = (ambR > 0.01f || ambG > 0.01f || ambB > 0.01f)
			? NormalizeHdrColor( ambR, ambG, ambB, 0.45f )
			: new Color( 0.28f, 0.32f, 0.38f );
		amb.Color = ambCol;

		// Environment probe for PBR metallic reflections
		var envGo = new GameObject( root, true, "BO2_EnvmapProbe" );
		var probe = envGo.AddComponent<EnvmapProbe>();
		probe.Bounds = new BBox( new Vector3( -32768 ), new Vector3( 32768 ) );
		probe.Mode = EnvmapProbe.EnvmapProbeMode.Baked;

		// Read initWorldFog
		int fogOff = T6Offsets.GfxWorld.sunParse + T6Offsets.SunLightParseParams.initWorldFog;
		float fogStart = mem.ReadSingle( wp, fogOff + 0 );
		float fogHalf = mem.ReadSingle( wp, fogOff + 4 );
		float fogR = mem.ReadSingle( wp, fogOff + 32 );
		float fogG = mem.ReadSingle( wp, fogOff + 36 );
		float fogB = mem.ReadSingle( wp, fogOff + 40 );
		float fogOpacity = mem.ReadSingle( wp, fogOff + 44 );

		if ( float.IsFinite( fogOpacity ) && fogOpacity > 0.05f && float.IsFinite( fogHalf ) && fogHalf > 50f )
		{
			var fogGo = new GameObject( root, true, "BO2_Fog" );
			var fog = fogGo.AddComponent<Fog>();
			fog.FogEnabled = true;
			fog.Mode = FogMode.Distance;
			float startD = Math.Clamp( fogStart, 64f, 16000f );
			float endD = Math.Clamp( fogStart + fogHalf * 4f, startD + 512f, 48000f );
			fog.DistanceRange = new Vector2( startD, endD );
			fog.MaximumOpacity = Math.Clamp( fogOpacity, 0.05f, 0.80f );
			fog.ColorSource = FogColorSource.Constant;
			fog.Color = new Color( Math.Clamp( fogR, 0f, 1f ), Math.Clamp( fogG, 0f, 1f ), Math.Clamp( fogB, 0f, 1f ) );
		}

		// Spawn key ComWorld primary lights (interior point/spot lights)
		if ( !comWorldPtr.IsNull )
		{
			int lightCount = mem.ReadInt32( comWorldPtr, T6Offsets.ComWorld.primaryLightCount );
			var lightsPtr = mem.ReadPtr( comWorldPtr, T6Offsets.ComWorld.primaryLights );
			int spawned = 0;

			for ( int i = 0; i < lightCount && !lightsPtr.IsNull && spawned < 48; i++ )
			{
				var lp = lightsPtr.Add( i * T6Offsets.ComPrimaryLight.Size );
				byte type = mem.ReadByte( lp, T6Offsets.ComPrimaryLight.type );
				if ( type != 2 && type != 3 ) continue;

				float radius = mem.ReadSingle( lp, T6Offsets.ComPrimaryLight.radius );
				if ( !float.IsFinite( radius ) || radius < 40f || radius > 4000f ) continue;

				float lr = mem.ReadSingle( lp, T6Offsets.ComPrimaryLight.color + 0 );
				float lg = mem.ReadSingle( lp, T6Offsets.ComPrimaryLight.color + 4 );
				float lb = mem.ReadSingle( lp, T6Offsets.ComPrimaryLight.color + 8 );
				float maxC = MathF.Max( lr, MathF.Max( lg, lb ) );
				if ( !float.IsFinite( maxC ) || maxC < 0.08f ) continue;

				var origin = new Vector3(
					mem.ReadSingle( lp, T6Offsets.ComPrimaryLight.origin + 0 ),
					mem.ReadSingle( lp, T6Offsets.ComPrimaryLight.origin + 4 ),
					mem.ReadSingle( lp, T6Offsets.ComPrimaryLight.origin + 8 ) );

				var lGo = new GameObject( root, true, $"BO2_Light_{i}" );
				lGo.WorldPosition = origin;
				var pt = lGo.AddComponent<PointLight>();
				pt.Radius = Math.Clamp( radius * 1.1f, 64f, 1200f );
				pt.LightColor = NormalizeHdrColor( lr, lg, lb, 1.35f );
				pt.Shadows = false;
				spawned++;
			}
		}
	}

	static Color NormalizeHdrColor( float r, float g, float b, float maxIntensity )
	{
		r = Math.Max( 0f, float.IsFinite( r ) ? r : 0f );
		g = Math.Max( 0f, float.IsFinite( g ) ? g : 0f );
		b = Math.Max( 0f, float.IsFinite( b ) ? b : 0f );
		float peak = MathF.Max( r, MathF.Max( g, b ) );
		if ( peak > maxIntensity )
		{
			float s = maxIntensity / peak;
			r *= s; g *= s; b *= s;
		}
		return new Color( r, g, b );
	}

	void BuildSkybox( GameObject root, ZoneMemory mem, ZonePtr wp, IReadOnlyList<IPakArchive> ipaks )
	{
		string skyModelName = mem.ReadStringField( wp, T6Offsets.GfxWorld.skyBoxModel );
		if ( string.IsNullOrEmpty( skyModelName ) )
			return;

		if ( !mem.TryGetAsset( T6AssetType.XModel, skyModelName, out var skyModelPtr ) )
		{
			// Try stripping/adding leading comma
			if ( !mem.TryGetAsset( T6AssetType.XModel, "," + skyModelName, out skyModelPtr ) )
				return;
		}

		var skyModel = _models.LoadModel( mem, skyModelPtr, ipaks, withCollision: false, forceSkinned: false );
		if ( skyModel == null )
			return;

		var skyGo = new GameObject( root, true, $"BO2_Skybox_{skyModelName}" );
		skyGo.WorldPosition = Vector3.Zero;
		float radius = skyModel.Bounds.Size.Length * 0.5f;
		if ( radius > 1f && radius < 4000f )
			skyGo.WorldScale = new Vector3( 16000f / radius );

		var renderer = skyGo.AddComponent<ModelRenderer>();
		renderer.Model = skyModel;
		renderer.RenderType = ModelRenderer.ShadowRenderType.Off;
	}

	void BuildWorldSurfaces( GameObject root, ZoneMemory mem, ZonePtr wp, IReadOnlyList<IPakArchive> ipaks )
	{
		var drawBase = wp.Add( T6Offsets.GfxWorld.draw );
		var dpvsBase = wp.Add( T6Offsets.GfxWorld.dpvs );

		int lmCount = mem.ReadInt32( drawBase, T6Offsets.GfxWorldDraw.lightmapCount );
		var lmArrPtr = mem.ReadPtr( drawBase, T6Offsets.GfxWorldDraw.lightmaps );
		uint vd0Size = mem.ReadUInt32( drawBase, T6Offsets.GfxWorldDraw.vertexDataSize0 );
		var vd0Ptr = mem.ReadPtr( drawBase, T6Offsets.GfxWorldDraw.vd0 );
		int indexCount = mem.ReadInt32( drawBase, T6Offsets.GfxWorldDraw.indexCount );
		var indicesPtr = mem.ReadPtr( drawBase, T6Offsets.GfxWorldDraw.indices );

		uint staticSurfCount = mem.ReadUInt32( dpvsBase, T6Offsets.GfxWorldDpvsStatic.staticSurfaceCount );
		var surfsPtr = mem.ReadPtr( dpvsBase, T6Offsets.GfxWorldDpvsStatic.surfaces );

		if ( vd0Ptr.IsNull || indicesPtr.IsNull || surfsPtr.IsNull || staticSurfCount == 0 )
			return;

		// Load primary RGB lightmaps only when explicitly named *lightmap*_primary (never bind secondary SH/RNM normal maps or non-lightmap images)
		var lmPrimary = new Texture[Math.Max( 0, lmCount )];
		var lmSecondary = new Texture[Math.Max( 0, lmCount )];
		for ( int l = 0; l < lmCount && !lmArrPtr.IsNull; l++ )
		{
			var lp = mem.ReadPtr( lmArrPtr, l * T6Offsets.GfxLightmapArray.Size + T6Offsets.GfxLightmapArray.primary );
			if ( !lp.IsNull )
			{
				string lpName = mem.ReadStringField( lp, T6Offsets.GfxImage.name ) ?? "";
				if ( lpName.Contains( "lightmap", StringComparison.OrdinalIgnoreCase )
					&& lpName.Contains( "primary", StringComparison.OrdinalIgnoreCase ) )
				{
					var ep = _textures.LoadTexture( mem, lp, ipaks, isSrgb: true, isNormalMap: false );
					lmPrimary[l] = ep?.Texture;
				}
			}
		}

		var vd0Span = mem.GetSpan( vd0Ptr, (int)vd0Size );
		var idxSpan = mem.GetSpan( indicesPtr, indexCount * 2 );

		// Batch world surfaces by (materialPtr, lightmapIndex)
		var batches = new Dictionary<(ZonePtr Mat, int Lm), List<(List<IwWorldVertex> Verts, List<int> Indices, BBox Bounds)>>();

		for ( int s = 0; s < (int)staticSurfCount; s++ )
		{
			var sp = surfsPtr.Add( s * T6Offsets.GfxSurface.Size );
			uint off0 = mem.ReadUInt32( sp, T6Offsets.srfTriangles_t.vertexDataOffset0 );
			ushort triCount = mem.ReadUInt16( sp, T6Offsets.srfTriangles_t.triCount );
			uint baseIndex = mem.ReadUInt32( sp, T6Offsets.srfTriangles_t.baseIndex );
			var matPtr = mem.ReadPtr( sp, T6Offsets.GfxSurface.material );
			byte lmIdxByte = mem.ReadByte( sp, T6Offsets.GfxSurface.lightmapIndex );

			if ( triCount == 0 || matPtr.IsNull ) continue;
			if ( (long)(baseIndex + triCount * 3u) > indexCount ) continue;

			var parsedMat = T6MaterialLoader.ParseMaterial( mem, matPtr );
			if ( parsedMat == null || parsedMat.IsToolOrClip ) continue;

			int lmIdx = lmIdxByte < lmCount ? lmIdxByte : -1;

			// Discover max vertex index referenced by this surface (handles T6 surfaces with vertexCount == 0)
			int maxLocalVert = -1;
			for ( int k = 0; k < triCount * 3; k++ )
			{
				int idx = BinaryPrimitives.ReadUInt16LittleEndian( idxSpan.Slice( (int)((baseIndex + (uint)k) * 2u), 2 ) );
				if ( idx > maxLocalVert ) maxLocalVert = idx;
			}
			if ( maxLocalVert < 0 ) continue;

			int localVertCount = maxLocalVert + 1;
			if ( (long)off0 + (long)localVertCount * GfxWorldVertex0Stride > vd0Span.Length )
				continue;

			var key = (matPtr, lmIdx);
			if ( !batches.TryGetValue( key, out var chunkList ) )
				batches[key] = chunkList = [];

			if ( chunkList.Count == 0 || chunkList[^1].Verts.Count + localVertCount > MaxVertsPerBatch )
				chunkList.Add( (new List<IwWorldVertex>( Math.Max( localVertCount, 256 ) ), new List<int>( triCount * 3 ), new BBox( new Vector3( float.MaxValue ), new Vector3( float.MinValue ) )) );

			var chunk = chunkList[^1];
			int baseV = chunk.Verts.Count;
			Vector3 bMin = chunk.Bounds.Mins;
			Vector3 bMax = chunk.Bounds.Maxs;

			for ( int v = 0; v < localVertCount; v++ )
			{
				int o = (int)off0 + v * GfxWorldVertex0Stride;
				var pos = new Vector3(
					BinaryPrimitives.ReadSingleLittleEndian( vd0Span.Slice( o + 0, 4 ) ),
					BinaryPrimitives.ReadSingleLittleEndian( vd0Span.Slice( o + 4, 4 ) ),
					BinaryPrimitives.ReadSingleLittleEndian( vd0Span.Slice( o + 8, 4 ) ) );
				float binormalSign = BinaryPrimitives.ReadSingleLittleEndian( vd0Span.Slice( o + 12, 4 ) );
				uint colorPacked = BinaryPrimitives.ReadUInt32LittleEndian( vd0Span.Slice( o + 16, 4 ) );
				uint uvPacked = BinaryPrimitives.ReadUInt32LittleEndian( vd0Span.Slice( o + 20, 4 ) );
				uint normPacked = BinaryPrimitives.ReadUInt32LittleEndian( vd0Span.Slice( o + 24, 4 ) );
				uint tangPacked = BinaryPrimitives.ReadUInt32LittleEndian( vd0Span.Slice( o + 28, 4 ) );
				ushort lmU = BinaryPrimitives.ReadUInt16LittleEndian( vd0Span.Slice( o + 32, 2 ) );
				ushort lmV = BinaryPrimitives.ReadUInt16LittleEndian( vd0Span.Slice( o + 34, 2 ) );

				var normal = T6Packing.UnpackUnitVec( normPacked );
				var tangent = T6Packing.UnpackUnitVec( tangPacked );
				var uv = T6Packing.UnpackTexCoords( uvPacked );
				var color = T6Packing.UnpackGfxColor( colorPacked );

				bMin = Vector3.Min( bMin, pos );
				bMax = Vector3.Max( bMax, pos );

				chunk.Verts.Add( new IwWorldVertex
				{
					Position = pos,
					Normal = normal,
					Tangent = new Vector4( tangent.x, tangent.y, tangent.z, binormalSign >= 0f ? 1f : -1f ),
					TexCoord = uv,
					LightmapCoord = new Vector2( lmU / 65535f, lmV / 65535f ),
					Color = color,
				} );
			}

			for ( int t = 0; t < triCount; t++ )
			{
				int i0 = BinaryPrimitives.ReadUInt16LittleEndian( idxSpan.Slice( (int)((baseIndex + (uint)(t * 3 + 0)) * 2u), 2 ) );
				int i1 = BinaryPrimitives.ReadUInt16LittleEndian( idxSpan.Slice( (int)((baseIndex + (uint)(t * 3 + 1)) * 2u), 2 ) );
				int i2 = BinaryPrimitives.ReadUInt16LittleEndian( idxSpan.Slice( (int)((baseIndex + (uint)(t * 3 + 2)) * 2u), 2 ) );
				chunk.Indices.Add( baseV + i0 );
				chunk.Indices.Add( baseV + i2 );
				chunk.Indices.Add( baseV + i1 );
			}

			chunkList[^1] = (chunk.Verts, chunk.Indices, new BBox( bMin, bMax ));
		}

		// Build merged world model(s)
		var worldBuilder = Model.Builder.WithName( "bo2_world_geometry" );
		int totalMeshes = 0;

		foreach ( var (key, chunkList) in batches )
		{
			Texture lmp = key.Lm >= 0 && key.Lm < lmPrimary.Length ? lmPrimary[key.Lm] : null;
			Texture lms = key.Lm >= 0 && key.Lm < lmSecondary.Length ? lmSecondary[key.Lm] : null;
			var mat = _materials.LoadMaterial( mem, key.Mat, ipaks, lmp, lms, key.Lm );

			foreach ( var chunk in chunkList )
			{
				if ( chunk.Verts.Count < 3 || chunk.Indices.Count < 3 ) continue;
				var mesh = new Mesh( mat );
				mesh.CreateVertexBuffer<IwWorldVertex>( chunk.Verts.Count, chunk.Verts );
				mesh.CreateIndexBuffer( chunk.Indices.Count, chunk.Indices );
				mesh.Bounds = chunk.Bounds;
				worldBuilder.AddMesh( mesh );
				totalMeshes++;
			}
		}

		if ( totalMeshes > 0 )
		{
			var worldModel = worldBuilder.Create();
			var worldGo = new GameObject( root, true, "BO2_WorldGeometry" ) { IsStatic = true };
			var mr = worldGo.AddComponent<ModelRenderer>();
			mr.Model = worldModel;
		}
	}

	void BuildStaticModels( GameObject root, ZoneMemory mem, ZonePtr wp, IReadOnlyList<IPakArchive> ipaks )
	{
		var dpvsBase = wp.Add( T6Offsets.GfxWorld.dpvs );
		uint smodelCount = mem.ReadUInt32( dpvsBase, T6Offsets.GfxWorldDpvsStatic.smodelCount );
		var smDrawPtr = mem.ReadPtr( dpvsBase, T6Offsets.GfxWorldDpvsStatic.smodelDrawInsts );
		if ( smDrawPtr.IsNull || smodelCount == 0 )
			return;

		var smRoot = new GameObject( root, true, "BO2_StaticModels" ) { IsStatic = true };

		for ( int i = 0; i < (int)smodelCount; i++ )
		{
			var smp = smDrawPtr.Add( i * T6Offsets.GfxStaticModelDrawInst.Size );
			var modelPtr = mem.ReadPtr( smp, T6Offsets.GfxStaticModelDrawInst.model );
			if ( modelPtr.IsNull ) continue;

			int pl = T6Offsets.GfxStaticModelDrawInst.placement;
			var origin = new Vector3(
				mem.ReadSingle( smp, pl + 0 ),
				mem.ReadSingle( smp, pl + 4 ),
				mem.ReadSingle( smp, pl + 8 ) );

			// 3x3 axis (3 basis vectors: forward = row0, left = row1, up = row2)
			var ax0 = new Vector3( mem.ReadSingle( smp, pl + 12 ), mem.ReadSingle( smp, pl + 16 ), mem.ReadSingle( smp, pl + 20 ) );
			var ax1 = new Vector3( mem.ReadSingle( smp, pl + 24 ), mem.ReadSingle( smp, pl + 28 ), mem.ReadSingle( smp, pl + 32 ) );
			var ax2 = new Vector3( mem.ReadSingle( smp, pl + 36 ), mem.ReadSingle( smp, pl + 40 ), mem.ReadSingle( smp, pl + 44 ) );
			float scale = mem.ReadSingle( smp, pl + T6Offsets.GfxPackedPlacement.scale );
			if ( !float.IsFinite( scale ) || scale <= 0.001f ) scale = 1f;

			// Load model (only build collision on sizable props to keep 10k-prop Zombies maps fast!)
			var model = _models.LoadModel( mem, modelPtr, ipaks, withCollision: false, forceSkinned: false );
			if ( model == null ) continue;

			var go = new GameObject( smRoot, true, model.Name ) { IsStatic = true };
			go.WorldPosition = origin;
			go.WorldRotation = BasisToRotation( ax0, ax1, ax2 );
			go.WorldScale = new Vector3( scale );

			var mr = go.AddComponent<ModelRenderer>();
			mr.Model = model;

			var size = model.Bounds.Size * scale;
			string lowerName = model.Name.ToLowerInvariant();
			if ( size.Length > 28f
				&& !lowerName.Contains( "foliage" ) && !lowerName.Contains( "grass" ) && !lowerName.Contains( "bush" )
				&& !lowerName.Contains( "weed" ) && !lowerName.Contains( "leaf" ) && !lowerName.Contains( "sky" )
				&& !lowerName.Contains( "wire" ) && !lowerName.Contains( "decal" ) )
			{
				var collModel = _models.LoadModel( mem, modelPtr, ipaks, withCollision: true, forceSkinned: false );
				if ( collModel != null )
				{
					var mc = go.AddComponent<ModelCollider>();
					mc.Model = collModel;
					mc.Static = true;
				}
			}
		}
	}

	static Rotation BasisToRotation( Vector3 forward, Vector3 left, Vector3 up )
	{
		if ( forward.LengthSquared < 1e-6f || up.LengthSquared < 1e-6f )
			return Rotation.Identity;
		return Rotation.LookAt( forward.Normal, up.Normal );
	}

	void BuildClipCollision( GameObject root, ZoneMemory mem, ZonePtr cp )
	{
		int vertCount = mem.ReadInt32( cp, T6Offsets.clipMap_t.vertCount );
		var vertsPtr = mem.ReadPtr( cp, T6Offsets.clipMap_t.verts );
		int triCount = mem.ReadInt32( cp, T6Offsets.clipMap_t.triCount );
		var triIdxPtr = mem.ReadPtr( cp, T6Offsets.clipMap_t.triIndices );

		var collBuilder = Model.Builder.WithName( "bo2_clipmap_collision" );
		bool addedAny = false;

		// 1. Exact ClipMap collision triangle mesh (terrain, floors, angled walls, stairs, ramps)
		if ( vertCount >= 3 && triCount >= 1 && !vertsPtr.IsNull && !triIdxPtr.IsNull )
		{
			var vSpan = mem.GetSpan( vertsPtr, vertCount * 12 );
			var tSpan = mem.GetSpan( triIdxPtr, triCount * 6 );

			var verts = new Vector3[vertCount];
			for ( int i = 0; i < vertCount; i++ )
			{
				verts[i] = new Vector3(
					BinaryPrimitives.ReadSingleLittleEndian( vSpan.Slice( i * 12 + 0, 4 ) ),
					BinaryPrimitives.ReadSingleLittleEndian( vSpan.Slice( i * 12 + 4, 4 ) ),
					BinaryPrimitives.ReadSingleLittleEndian( vSpan.Slice( i * 12 + 8, 4 ) ) );
			}

			var indices = new int[triCount * 3];
			for ( int t = 0; t < triCount; t++ )
			{
				int i0 = BinaryPrimitives.ReadUInt16LittleEndian( tSpan.Slice( t * 6 + 0, 2 ) );
				int i1 = BinaryPrimitives.ReadUInt16LittleEndian( tSpan.Slice( t * 6 + 2, 2 ) );
				int i2 = BinaryPrimitives.ReadUInt16LittleEndian( tSpan.Slice( t * 6 + 4, 2 ) );
				if ( i0 >= vertCount || i1 >= vertCount || i2 >= vertCount )
					i0 = i1 = i2 = 0;
				indices[t * 3 + 0] = i0;
				indices[t * 3 + 1] = i2;
				indices[t * 3 + 2] = i1;
			}

			collBuilder.AddCollisionMesh( verts, indices );
			addedAny = true;
		}

		// 2. ClipInfo solid axis-aligned & beveled brushes (floors, walls, buildings, ceilings!)
		var info = cp.Add( T6Offsets.clipMap_t.info );
		int numBrushes = mem.ReadInt32( info, T6Offsets.ClipInfo.numBrushes );
		var brushesPtr = mem.ReadPtr( info, T6Offsets.ClipInfo.brushes );
		var brushBoundsPtr = mem.ReadPtr( info, T6Offsets.ClipInfo.brushBounds );
		var brushContentsPtr = mem.ReadPtr( info, T6Offsets.ClipInfo.brushContents );

		if ( numBrushes > 0 && !brushBoundsPtr.IsNull )
		{
			// Build a single merged box-triangle mesh for solid brushes (fast & avoids 10k individual convex hulls)
			var bVerts = new List<Vector3>( Math.Min( numBrushes, 12000 ) * 8 );
			var bIndices = new List<int>( Math.Min( numBrushes, 12000 ) * 36 );
			const int ContentsSolid = 0x00000001;
			const int ContentsPlayerClip = 0x00010000;
			const int ContentsMonsterClip = 0x00020000;

			for ( int b = 0; b < numBrushes; b++ )
			{
				int contents = !brushContentsPtr.IsNull ? mem.ReadInt32( brushContentsPtr, b * 4 ) : ContentsSolid;
				// Only include actual solid world brushes (skip pure sky/clip-only/trigger/water volumes that block movement weirdly)
				if ( (contents & ContentsSolid) == 0 ) continue;
				if ( (contents & (ContentsPlayerClip | ContentsMonsterClip)) != 0 && (contents & ContentsSolid) == 0 ) continue;

				// Bounds struct: vec3 midPoint + vec3 halfSize (24 bytes)
				var bbPtr = brushBoundsPtr.Add( b * 24 );
				var mid = new Vector3( mem.ReadSingle( bbPtr, 0 ), mem.ReadSingle( bbPtr, 4 ), mem.ReadSingle( bbPtr, 8 ) );
				var half = new Vector3( mem.ReadSingle( bbPtr, 12 ), mem.ReadSingle( bbPtr, 16 ), mem.ReadSingle( bbPtr, 20 ) );

				if ( half.x < 0.5f || half.y < 0.5f || half.z < 0.5f ) continue;
				if ( half.x > 16384f || half.y > 16384f || half.z > 16384f ) continue;

				// Only add pure AABB brushes (numsides == 0) via exact box; beveled brushes are also covered by ClipMap tris + bevel planes
				bool isPureBox = true;
				if ( !brushesPtr.IsNull )
				{
					ushort numSides = mem.ReadUInt16( brushesPtr, b * 20 ); // cbrush_t.numsides
					isPureBox = numSides == 0;
				}
				if ( !isPureBox ) continue;

				AppendBoxMesh( bVerts, bIndices, mid - half, mid + half );
				if ( bVerts.Count > 160000 ) break;
			}

			if ( bVerts.Count >= 8 && bIndices.Count >= 36 )
			{
				collBuilder.AddCollisionMesh( bVerts.ToArray(), bIndices.ToArray() );
				addedAny = true;
			}
		}

		if ( addedAny )
		{
			var collGo = new GameObject( root, true, "BO2_WorldCollision" ) { IsStatic = true };
			var mc = collGo.AddComponent<ModelCollider>();
			mc.Model = collBuilder.Create();
			mc.Static = true;
		}
	}

	static void AppendBoxMesh( List<Vector3> verts, List<int> indices, Vector3 min, Vector3 max )
	{
		int v = verts.Count;
		verts.Add( new Vector3( min.x, min.y, min.z ) ); // 0
		verts.Add( new Vector3( max.x, min.y, min.z ) ); // 1
		verts.Add( new Vector3( max.x, max.y, min.z ) ); // 2
		verts.Add( new Vector3( min.x, max.y, min.z ) ); // 3
		verts.Add( new Vector3( min.x, min.y, max.z ) ); // 4
		verts.Add( new Vector3( max.x, min.y, max.z ) ); // 5
		verts.Add( new Vector3( max.x, max.y, max.z ) ); // 6
		verts.Add( new Vector3( min.x, max.y, max.z ) ); // 7

		int[] tris =
		[
			0, 2, 1, 0, 3, 2, // -Z
			4, 5, 6, 4, 6, 7, // +Z
			0, 1, 5, 0, 5, 4, // -Y
			2, 3, 7, 2, 7, 6, // +Y
			0, 4, 7, 0, 7, 3, // -X
			1, 2, 6, 1, 6, 5, // +X
		];
		for ( int i = 0; i < tris.Length; i++ )
			indices.Add( v + tris[i] );
	}

	void BuildMapEntities( GameObject root, ZoneMemory mem, ZonePtr cp )
	{
		var mePtr = mem.ReadPtr( cp, T6Offsets.clipMap_t.mapEnts );
		if ( mePtr.IsNull )
		{
			EnsureSpawnPoint( root, new Vector3( 0, 0, 96 ), Rotation.Identity );
			return;
		}

		string entStr = mem.ReadStringField( mePtr, T6Offsets.MapEnts.entityString );
		var entities = ParseEntityString( entStr );
		int spawnCount = 0;

		foreach ( var ent in entities )
		{
			string cls = ent.ClassName.ToLowerInvariant();
			if ( cls is "mp_tdm_spawn" or "mp_dm_spawn" or "mp_tdm_spawn_axis_start" or "mp_tdm_spawn_allies_start"
				or "info_player_start" or "info_player_initial" or "mp_global_intermission" )
			{
				if ( ent.TryGetVector3( "origin", out var pos ) )
				{
					var rot = Rotation.Identity;
					if ( ent.TryGetVector3( "angles", out var ang ) )
						rot = Rotation.From( 0f, ang.y, 0f );

					EnsureSpawnPoint( root, pos + new Vector3( 0, 0, 12f ), rot );
					spawnCount++;
					if ( spawnCount >= 24 ) break;
				}
			}
		}

		if ( spawnCount == 0 )
		{
			// Fallback to any player/spawn/start entity
			foreach ( var ent in entities )
			{
				if ( (ent.ClassName.Contains( "spawn", StringComparison.OrdinalIgnoreCase )
					|| ent.ClassName.Contains( "player", StringComparison.OrdinalIgnoreCase ))
					&& ent.TryGetVector3( "origin", out var pos ) )
				{
					EnsureSpawnPoint( root, pos + new Vector3( 0, 0, 16f ), Rotation.Identity );
					spawnCount++;
					if ( spawnCount >= 8 ) break;
				}
			}
		}

		if ( spawnCount == 0 )
			EnsureSpawnPoint( root, new Vector3( 0, 0, 96 ), Rotation.Identity );
	}

	static void EnsureSpawnPoint( GameObject root, Vector3 pos, Rotation rot )
	{
		var spGo = new GameObject( root, true, "BO2_SpawnPoint" );
		spGo.WorldPosition = pos;
		spGo.WorldRotation = rot;
		spGo.AddComponent<SpawnPoint>();
	}

	public static List<ParsedEntity> ParseEntityString( string text )
	{
		var result = new List<ParsedEntity>();
		if ( string.IsNullOrEmpty( text ) ) return result;

		int i = 0;
		int len = text.Length;
		while ( i < len )
		{
			while ( i < len && text[i] != '{' ) i++;
			if ( i >= len ) break;
			i++;

			var ent = new ParsedEntity();
			while ( i < len )
			{
				while ( i < len && char.IsWhiteSpace( text[i] ) ) i++;
				if ( i >= len || text[i] == '}' ) { i++; break; }

				string key = ReadQuoted( text, ref i );
				while ( i < len && char.IsWhiteSpace( text[i] ) ) i++;
				string val = ReadQuoted( text, ref i );
				if ( !string.IsNullOrEmpty( key ) )
					ent.Properties[key] = val ?? "";
			}

			if ( ent.Properties.Count > 0 )
				result.Add( ent );
		}

		return result;
	}

	static string ReadQuoted( string text, ref int i )
	{
		int len = text.Length;
		while ( i < len && text[i] != '"' && text[i] != '}' ) i++;
		if ( i >= len || text[i] != '"' ) return null;
		i++;
		int start = i;
		while ( i < len && text[i] != '"' ) i++;
		string s = text[start..i];
		if ( i < len && text[i] == '"' ) i++;
		return s;
	}
}
