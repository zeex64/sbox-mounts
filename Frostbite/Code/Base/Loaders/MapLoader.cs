namespace Frostbite;

internal sealed class MapLoader( string levelPrefix, string title, Func<string, bool> sublevelFilter = null, Vector3? defaultSpawn = null, BBox? spatialBounds = null ) : SceneLoader<GameMount>
{
	public override string Title => title;

	static int buildGeneration;
	List<Model> models = [];
	List<PhysicsGroupDescription> physicsGroups = [];
	static readonly Dictionary<string, Material> skyMaterials = new( StringComparer.OrdinalIgnoreCase );

	protected override void BuildScene()
	{
		Host.Materials.PreloadLevelDepots( levelPrefix );
		var mapToken = levelPrefix.TrimEnd( '/' );
		int tokenSlash = mapToken.LastIndexOf( '/' );
		if ( tokenSlash >= 0 ) mapToken = mapToken[(tokenSlash + 1)..];
		var (biomeAlbedo, biomeNormal) = TerrainResource.FindTerrainMaterialTextures( Host.Data, mapToken );
		Host.Materials.SetLevelTerrainFallback( biomeAlbedo, biomeNormal );

		var level = Host.Levels.Crawl( levelPrefix, title, sublevelFilter );
		var geometry = new StaticGeometry();

		// Cache decoded MeshSet -> per-section StaticGeometry.Part + Material
		var meshPartsCache = new Dictionary<string, List<(StaticGeometry.Part Part, Material Material, bool CastShadows)>>( StringComparer.OrdinalIgnoreCase );

		List<(StaticGeometry.Part Part, Material Material, bool CastShadows)> GetMeshParts( string meshName )
		{
			if ( meshPartsCache.TryGetValue( meshName, out var cached ) ) return cached;

			var list = new List<(StaticGeometry.Part, Material, bool)>();
			var meshRes = Host.Data.FindResource( meshName );
			if ( meshRes is { ResourceType: MeshSetResource.ResourceTypeHash } )
			{
				try
				{
					var meshSet = MeshSetResource.Read( Host.Data.ReadAsset( meshRes ), ( guid, _ ) =>
					{
						var chunk = Host.Data.FindChunk( guid );
						return chunk is null ? null : Host.Data.ReadAsset( chunk );
					}, resourceMeta: meshRes.ResourceMeta );

					EbxDocument meshEbxDoc = null;
					if ( Host.Data.Layout.HasClassicCatalogs )
					{
						var meshEbx = Host.Data.FindEbx( meshName );
						if ( meshEbx is not null )
						{
							try { meshEbxDoc = EbxDocument.Read( Host.Data.ReadAsset( meshEbx ) ); } catch { }
						}
					}

					foreach ( var section in meshSet.Sections )
					{
						if ( section.DepthOnly || section.ShadowOnly || section.Indices.Length < 3 ) continue;
						var verts = Geometry.BuildRigidVertices( section );
						var bounds = Geometry.ComputeBounds( verts );
						var part = new StaticGeometry.Part( verts, section.Indices, bounds );
						var matData = Host.Materials.Resolve( meshRes, section.MaterialKey, section.Name, meshEbxDoc, section.MaterialIndex );
						if ( matData.IsInvisible ) continue;
						var mat = Host.GetOrCreateMaterial( matData );
						list.Add( (part, mat, !matData.Translucent) );
					}
				}
				catch { }
			}

			meshPartsCache[meshName] = list;
			return list;
		}

		var placementXs = new List<float>( level.Placements.Count );
		var placementYs = new List<float>( level.Placements.Count );
		var placementZs = new List<float>( level.Placements.Count );

		// 1. Add all placed static world meshes
		foreach ( var placement in level.Placements )
		{
			if ( !placement.WorldMatrix.TryDecompose( out var tf ) ) continue;
			if ( !float.IsFinite( tf.Position.x ) || !float.IsFinite( tf.Position.y ) || !float.IsFinite( tf.Position.z ) ) continue;
			if ( tf.Position.Length > 2_000_000f || tf.Scale.Length > 500f ) continue;
			if ( spatialBounds.HasValue && !spatialBounds.Value.Contains( tf.Position ) ) continue;
			var parts = GetMeshParts( placement.MeshName );
			if ( parts.Count == 0 ) continue;

			foreach ( var (part, mat, shadows) in parts )
			{
				geometry.Add( part, tf, mat, shadows && placement.CastShadows );
			}

			if ( tf.Position.Length > 1f && tf.Position.Length < 400_000f )
			{
				placementXs.Add( tf.Position.x );
				placementYs.Add( tf.Position.y );
				placementZs.Add( tf.Position.z );
			}
		}

		// 1b. Add native Frostbite heightfield terrain (e.g. Battlefield 6 TerrainStreamingTree 0x22FE8AC8)
		int terrainTilesAdded = 0;
		var terrain = TerrainResource.TryReadForLevel( Host.Data, levelPrefix );
		if ( terrain is not null && terrain.Tiles.Count > 0 )
		{
			var terrainMatData = new ResolvedMaterialData
			{
				Key = 0x5445525241494E00ul ^ (ulong)levelPrefix.GetHashCode(),
				Name = $"{title}_terrain",
				AlbedoTexture = terrain.AlbedoTexture,
				NormalTexture = terrain.NormalTexture,
				MainColor = terrain.AlbedoTexture is not null ? Color.White : new Color( 0.54f, 0.48f, 0.39f, 1f ),
				Roughness = 0.88f,
				Metalness = 0.0f
			};
			var terrainMat = Host.GetOrCreateMaterial( terrainMatData );
			foreach ( var tile in terrain.Tiles )
			{
				var part = new StaticGeometry.Part( tile.Vertices, tile.Indices, tile.Bounds );
				geometry.Add( part, Transform.Zero, terrainMat, false );
				geometry.AddCollisionMesh( tile.CollisionVertices, tile.CollisionIndices, Transform.Zero );
				terrainTilesAdded++;
			}
		}

		// 2. Add pre-baked Frostbite staticmodelgroup.physics collision meshes
		int physPartsAdded = 0;
		foreach ( var physRes in level.PhysicsResources )
		{
			try
			{
				var phys = PhysicsResource.TryRead( Host.Data.ReadAsset( physRes ) );
				if ( phys is null ) continue;
				foreach ( var part in phys.Parts )
				{
					geometry.AddCollisionMesh( part.Vertices, part.Indices, part.Transform );
					physPartsAdded++;
				}
			}
			catch { }
		}

		// Fallback collision from visible mesh geometry if no native staticmodelgroup.physics was found
		if ( physPartsAdded == 0 )
		{
			foreach ( var placement in level.Placements )
			{
				if ( !placement.WorldMatrix.TryDecompose( out var tf ) ) continue;
				if ( spatialBounds.HasValue && !spatialBounds.Value.Contains( tf.Position ) ) continue;
				var parts = GetMeshParts( placement.MeshName );
				if ( parts.Count == 0 ) continue;
				foreach ( var (part, _, _) in parts )
				{
					if ( part.Indices.Length > 12000 ) continue;
					var pts = new Vector3[part.Vertices.Length];
					for ( int i = 0; i < pts.Length; i++ ) pts[i] = part.Vertices[i].Position;
					geometry.AddCollisionMesh( pts, part.Indices, tf );
				}
			}
		}

		// 3. Build batched world GameObject + chunked static PhysicsColliders
		var world = new GameObject( true, "World" );
		// Disable automatic NavMesh generation on large open-world Frostbite maps to prevent tile-limit stalls
		if ( world.Scene?.NavMesh is { } nav )
			nav.IsEnabled = false;

		var gen = System.Threading.Interlocked.Increment( ref buildGeneration );
		var procPrefix = $"frostbite/{Host.Ident}/maps/{levelPrefix.Replace( '/', '_' )}_{gen}";
		models = geometry.Build( world, procPrefix );
		physicsGroups = geometry.CreatePhysics( world, procPrefix );

		// 4. Environment: sunny coastal daylight + Skate panorama skybox
		BuildEnvironment();

		// 5. Player spawn point (use explicit spawn or median of placed geometry, raised safely above ground)
		Vector3 spawnPos;
		if ( defaultSpawn.HasValue )
		{
			spawnPos = defaultSpawn.Value;
		}
		else if ( placementXs.Count > 0 )
		{
			placementXs.Sort();
			placementYs.Sort();
			placementZs.Sort();
			spawnPos = new Vector3(
				placementXs[placementXs.Count / 2],
				placementYs[placementYs.Count / 2],
				placementZs[Math.Min( placementZs.Count - 1, (int)(placementZs.Count * 0.65) )] + 160f );
		}
		else
		{
			spawnPos = new Vector3( 0, 0, 128 );
		}

		var spawnGo = new GameObject( true, "SpawnPoint" ) { WorldPosition = spawnPos };
		spawnGo.AddComponent<SpawnPoint>();

		Log.Info( $"Frostbite MapLoader '{title}': {level.Placements.Count} placements ({meshPartsCache.Count} unique meshes), {geometry.FragmentCount} fragments, {models.Count} batches, {physPartsAdded} physics parts." );
	}

	void BuildEnvironment()
	{
		var env = new GameObject( true, "Environment" );

		// Sun directional light
		var sunGo = new GameObject( true, "Sun" )
		{
			Parent = env,
			WorldRotation = new Angles( 48, 135, 0 ).ToRotation()
		};
		var sun = sunGo.AddComponent<DirectionalLight>();
		sun.LightColor = new Color( 1.0f, 0.94f, 0.84f ) * 1.15f;
		sun.SkyColor = new Color( 0.42f, 0.58f, 0.82f ) * 0.45f;
		sun.Shadows = true;

		// Skybox using the level's native panoramic skybox (BF6 *panoramicsky*) or Skate's daylight panorama
		var skyGo = new GameObject( true, "Sky" ) { Parent = env };
		var sky = skyGo.AddComponent<SkyBox2D>();
		sky.SkyIndirectLighting = true;
		var skyTexName = FindLevelSkyTexture() ?? "common/textures/panoramas/dingopano_bamday";
		var skyMat = GetOrCreateSkyMaterial( skyTexName );
		if ( skyMat is not null )
		{
			sky.SkyMaterial = skyMat;
		}

		// Subtle ambient fill light (sky IBL carries primary indirect reflections for BF6 PBR metals)
		var ambient = skyGo.AddComponent<AmbientLight>();
		ambient.Color = new Color( 0.14f, 0.16f, 0.20f );
	}

	string FindLevelSkyTexture()
	{
		var mapToken = levelPrefix.TrimEnd( '/' );
		int lastSlash = mapToken.LastIndexOf( '/' );
		if ( lastSlash >= 0 ) mapToken = mapToken[(lastSlash + 1)..];
		if ( string.IsNullOrEmpty( mapToken ) ) return null;

		string best = null;
		int bestScore = int.MinValue;
		foreach ( var tex in Host.Data.AllResourcesOfType( TextureResource.ResourceTypeHash ) )
		{
			if ( !tex.Name.Contains( mapToken, StringComparison.OrdinalIgnoreCase ) ) continue;
			var nl = tex.Name.ToLowerInvariant();
			if ( !nl.Contains( "panoramicsky" ) && !nl.Contains( "panorama" ) ) continue;
			int score = nl.Contains( "panoramicsky" ) ? 50 : 10;
			if ( nl.Contains( "winter" ) || nl.Contains( "night" ) ) score -= 25;
			if ( nl.Contains( "day" ) || nl.Contains( "sunset" ) || nl.Contains( "clear" ) || nl.Contains( "srgb" ) ) score += 15;
			if ( score > bestScore ) { bestScore = score; best = tex.Name; }
		}
		return best;
	}

	Material GetOrCreateSkyMaterial( string texName )
	{
		if ( skyMaterials.TryGetValue( texName, out var cached ) ) return cached;
		var panoTex = Host.LoadTextureByName( texName );
		if ( panoTex is null ) return null;

		var safeName = texName.Split( '/' )[^1];
		var skyMat = Material.Create( $"frostbitesky/{safeName}.vmat", "shaders/frostbite/sky.shader", false );
		if ( skyMat is null ) return null;
		skyMat.Set( "g_tSkyTexture", panoTex );
		skyMat.Set( "SkyTexture", panoTex );
		skyMaterials[texName] = skyMat;
		return skyMat;
	}

	protected override void OnSceneUnloaded()
	{
		models = [];
		physicsGroups = [];
	}
}
