namespace Frostbite;

internal sealed class MapLoader( string levelPrefix, string title, Func<string, bool> sublevelFilter = null, Vector3? defaultSpawn = null ) : SceneLoader<GameMount>
{
	public override string Title => title;

	static int buildGeneration;
	List<Model> models = [];
	List<PhysicsGroupDescription> physicsGroups = [];
	static readonly Dictionary<string, Material> skyMaterials = new( StringComparer.OrdinalIgnoreCase );

	protected override void BuildScene()
	{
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
					} );

					foreach ( var section in meshSet.Sections )
					{
						if ( section.DepthOnly || section.ShadowOnly || section.Indices.Length < 3 ) continue;
						var verts = Geometry.BuildRigidVertices( section );
						var bounds = Geometry.ComputeBounds( verts );
						var part = new StaticGeometry.Part( verts, section.Indices, bounds );
						var matData = Host.Materials.Resolve( meshRes, section.MaterialKey, section.Name );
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
			var parts = GetMeshParts( placement.MeshName );
			if ( parts.Count == 0 ) continue;
			if ( !placement.WorldMatrix.TryDecompose( out var tf ) ) continue;
			if ( !float.IsFinite( tf.Position.x ) || !float.IsFinite( tf.Position.y ) || !float.IsFinite( tf.Position.z ) ) continue;
			if ( tf.Position.Length > 2_000_000f || tf.Scale.Length > 500f ) continue;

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
				var parts = GetMeshParts( placement.MeshName );
				if ( parts.Count == 0 || !placement.WorldMatrix.TryDecompose( out var tf ) ) continue;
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

		// Sun directional light (bright golden-hour California skate light)
		var sunGo = new GameObject( true, "Sun" )
		{
			Parent = env,
			WorldRotation = new Angles( 52, 135, 0 ).ToRotation()
		};
		var sun = sunGo.AddComponent<DirectionalLight>();
		sun.LightColor = new Color( 1.0f, 0.96f, 0.88f );
		sun.SkyColor = new Color( 0.45f, 0.65f, 0.92f ) * 0.65f;
		sun.Shadows = true;

		// Skybox using Skate's daylight panorama
		var skyGo = new GameObject( true, "Sky" ) { Parent = env };
		var sky = skyGo.AddComponent<SkyBox2D>();
		sky.SkyIndirectLighting = false;
		var skyMat = GetOrCreateSkyMaterial( "common/textures/panoramas/dingopano_bamday" );
		if ( skyMat is not null )
		{
			sky.SkyMaterial = skyMat;
		}

		// Warm sunlit ambient fill light
		var ambient = skyGo.AddComponent<AmbientLight>();
		ambient.Color = new Color( 0.42f, 0.50f, 0.62f );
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
