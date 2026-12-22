namespace Frostbite;

internal sealed record MapLightingProfile(
	Angles SunAngles,
	Color SunColor,
	Color SkyBounceColor,
	Color AmbientColor,
	Color ZenithColor,
	Color HorizonColor,
	Color GroundColor,
	Color CloudColor,
	float CloudOpacity,
	float SkyExposure,
	string CloudTexture,
	Color FogColor,
	float FogStartDistance,
	float FogEndDistance,
	float FogHeight,
	float FogFalloff = 1.6f,
	int MaxLocalLights = 80 );

internal sealed class MapLoader(
	string levelPrefix,
	string title,
	Func<string, bool> sublevelFilter = null,
	Vector3? defaultSpawn = null,
	BBox? spatialBounds = null,
	MapLightingProfile lighting = null ) : SceneLoader<GameMount>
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

		// 4. Environment: sun, skybox, atmospheric fog, and native Frostbite PBR interior/plaza lights
		BuildEnvironment( level );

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

	void BuildEnvironment( ParsedLevel level )
	{
		var env = new GameObject( true, "Environment" );

		if ( lighting is not null )
		{
			// Authentic per-map lighting profile (e.g. Mirror's Edge Catalyst VisualEnvironment TOD)
			var sunRot = lighting.SunAngles.ToRotation();
			var sunGo = new GameObject( true, "Sun" )
			{
				Parent = env,
				WorldRotation = sunRot
			};
			var sun = sunGo.AddComponent<DirectionalLight>();
			sun.LightColor = lighting.SunColor;
			sun.SkyColor = lighting.SkyBounceColor;
			sun.Shadows = true;
			sun.ShadowCascadeCount = 4;
			sun.ContactShadows = true;

			var skyGo = new GameObject( true, "Sky" ) { Parent = env };
			var sky = skyGo.AddComponent<SkyBox2D>();
			sky.SkyIndirectLighting = true;
			var skyMat = GetOrCreateProceduralSkyMaterial( lighting, -sunRot.Forward );
			if ( skyMat is not null )
				sky.SkyMaterial = skyMat;

			var ambient = skyGo.AddComponent<AmbientLight>();
			ambient.Color = lighting.AmbientColor;

			if ( lighting.FogEndDistance > lighting.FogStartDistance )
			{
#pragma warning disable CS0618
				var fog = skyGo.AddComponent<GradientFog>();
				fog.Color = lighting.FogColor;
				fog.StartDistance = lighting.FogStartDistance;
				fog.EndDistance = lighting.FogEndDistance;
				fog.Height = lighting.FogHeight;
				fog.FalloffExponent = lighting.FogFalloff;
				fog.VerticalFalloffExponent = 1.8f;
#pragma warning restore CS0618
			}

			if ( lighting.MaxLocalLights > 0 && level.Lights.Count > 0 )
				SpawnLocalLights( env, level.Lights, lighting.MaxLocalLights );

			return;
		}

		// Default BF6 / Skate daylight + native panoramic skybox
		var defSunGo = new GameObject( true, "Sun" )
		{
			Parent = env,
			WorldRotation = new Angles( 48, 135, 0 ).ToRotation()
		};
		var defSun = defSunGo.AddComponent<DirectionalLight>();
		defSun.LightColor = new Color( 1.0f, 0.94f, 0.84f ) * 1.15f;
		defSun.SkyColor = new Color( 0.42f, 0.58f, 0.82f ) * 0.45f;
		defSun.Shadows = true;

		var defSkyGo = new GameObject( true, "Sky" ) { Parent = env };
		var defSky = defSkyGo.AddComponent<SkyBox2D>();
		defSky.SkyIndirectLighting = true;
		var skyTexName = FindLevelSkyTexture() ?? "common/textures/panoramas/dingopano_bamday";
		var defSkyMat = GetOrCreateSkyMaterial( skyTexName );
		if ( defSkyMat is not null )
		{
			defSky.SkyMaterial = defSkyMat;
		}

		var defAmbient = defSkyGo.AddComponent<AmbientLight>();
		defAmbient.Color = new Color( 0.14f, 0.16f, 0.20f );
	}

	void SpawnLocalLights( GameObject env, List<LevelLightData> lights, int maxLights )
	{
		var candidates = new List<LevelLightData>( lights.Count );
		foreach ( var l in lights )
		{
			if ( spatialBounds.HasValue && !spatialBounds.Value.Contains( l.Position ) ) continue;
			candidates.Add( l );
		}
		if ( candidates.Count == 0 ) return;

		// Prioritize brightest, widest architectural lights and deduplicate lights clustered within 112u
		candidates.Sort( ( a, b ) => (b.Intensity * b.Radius).CompareTo( a.Intensity * a.Radius ) );
		var placed = new List<Vector3>( Math.Min( maxLights, candidates.Count ) );
		var lightsParent = new GameObject( true, "NativeLights" ) { Parent = env, IsStatic = true };

		foreach ( var l in candidates )
		{
			if ( placed.Count >= maxLights ) break;
			bool tooClose = false;
			for ( int i = 0; i < placed.Count; i++ )
			{
				if ( placed[i].DistanceSquared( l.Position ) < 112f * 112f ) { tooClose = true; break; }
			}
			if ( tooClose ) continue;

			placed.Add( l.Position );
			var lgo = new GameObject( true, $"Light_{placed.Count}" )
			{
				Parent = lightsParent,
				IsStatic = true,
				WorldPosition = l.Position
			};
			if ( l.IsSpot )
			{
				lgo.WorldRotation = Rotation.LookAt( l.Forward.LengthSquared > 0.001f ? l.Forward : Vector3.Down, Vector3.Up );
				var spot = lgo.AddComponent<SpotLight>();
				spot.LightColor = l.Color * l.Intensity;
				spot.Radius = l.Radius;
				spot.ConeInner = l.ConeInner;
				spot.ConeOuter = l.ConeOuter;
				spot.Attenuation = 1.6f;
				spot.Shadows = false;
			}
			else
			{
				var pt = lgo.AddComponent<PointLight>();
				pt.LightColor = l.Color * l.Intensity;
				pt.Radius = l.Radius;
				pt.Attenuation = 1.6f;
				pt.Shadows = false;
			}
		}
	}

	Material GetOrCreateProceduralSkyMaterial( MapLightingProfile profile, Vector3 sunDir )
	{
		var cacheKey = $"procsky2:{Host.Ident}:{title}:{profile.ZenithColor}:{profile.HorizonColor}:{profile.SkyExposure:F2}";
		if ( skyMaterials.TryGetValue( cacheKey, out var cached ) ) return cached;

		// Bake a real 512x256 equirectangular atmospheric sky panorama so BOTH SkyBox2D AND
		// Source 2's SkyIndirectLighting IBL reflection cubemap receive authentic sky/sun/cloud lighting!
		const int w = 512, h = 256;
		var pixels = new byte[w * h * 4];
		var sDir = sunDir.Normal;
		var sunNorm = new Vector3(
			Math.Clamp( profile.SunColor.r, 0f, 1.5f ),
			Math.Clamp( profile.SunColor.g, 0f, 1.5f ),
			Math.Clamp( profile.SunColor.b, 0f, 1.5f ) );
		float sunMax = MathF.Max( 1f, MathF.Max( sunNorm.x, MathF.Max( sunNorm.y, sunNorm.z ) ) );
		sunNorm /= sunMax;

		static float Hash2( int ix, int iy )
		{
			uint n = (uint)(ix * 374761393 + iy * 668265263);
			n = (n ^ (n >> 13)) * 1274126177u;
			return (n ^ (n >> 16)) * (1f / 4294967296f);
		}
		static float ValueNoise( float x, float y )
		{
			int ix = (int)MathF.Floor( x );
			int iy = (int)MathF.Floor( y );
			float fx = x - ix, fy = y - iy;
			float ux = fx * fx * (3f - 2f * fx);
			float uy = fy * fy * (3f - 2f * fy);
			float a = Hash2( ix, iy ), b = Hash2( ix + 1, iy );
			float c = Hash2( ix, iy + 1 ), d = Hash2( ix + 1, iy + 1 );
			return a + (b - a) * ux + (c - a) * uy + (a - b - c + d) * ux * uy;
		}
		static float Fbm( float x, float y )
		{
			float v = 0f, amp = 0.5f;
			for ( int o = 0; o < 4; o++ )
			{
				v += ValueNoise( x, y ) * amp;
				x = x * 2.07f + 13.7f;
				y = y * 2.03f - 7.3f;
				amp *= 0.5f;
			}
			return v;
		}

		for ( int y = 0; y < h; y++ )
		{
			float vf = (y + 0.5f) / h;
			float theta = vf * MathF.PI;
			float sinT = MathF.Sin( theta );
			float dz = MathF.Cos( theta );

			for ( int x = 0; x < w; x++ )
			{
				float uf = (x + 0.5f) / w;
				float phi = (uf - 0.5f) * (2f * MathF.PI);
				float dx = sinT * MathF.Cos( phi );
				float dy = sinT * MathF.Sin( phi );

				float r, g, b;
				if ( dz >= 0f )
				{
					float t = MathF.Pow( Math.Clamp( dz, 0f, 1f ), 0.52f );
					r = profile.HorizonColor.r + (profile.ZenithColor.r - profile.HorizonColor.r) * t;
					g = profile.HorizonColor.g + (profile.ZenithColor.g - profile.HorizonColor.g) * t;
					b = profile.HorizonColor.b + (profile.ZenithColor.b - profile.HorizonColor.b) * t;
				}
				else
				{
					float t = MathF.Pow( Math.Clamp( -dz, 0f, 1f ), 0.45f );
					r = profile.HorizonColor.r + (profile.GroundColor.r - profile.HorizonColor.r) * t;
					g = profile.HorizonColor.g + (profile.GroundColor.g - profile.HorizonColor.g) * t;
					b = profile.HorizonColor.b + (profile.GroundColor.b - profile.HorizonColor.b) * t;
				}

				float sunDot = Math.Clamp( dx * sDir.x + dy * sDir.y + dz * sDir.z, 0f, 1f );
				float aboveHoriz = Math.Clamp( (dz + 0.08f) / 0.14f, 0f, 1f );
				float mie = (MathF.Pow( sunDot, 6f ) * 0.22f + MathF.Pow( sunDot, 72f ) * 0.55f + (sunDot > 0.9985f ? (sunDot - 0.9985f) / 0.0015f * 1.4f : 0f)) * aboveHoriz;
				r += sunNorm.x * mie;
				g += sunNorm.y * mie;
				b += sunNorm.z * mie;

				if ( profile.CloudOpacity > 0.01f && dz > 0.02f )
				{
					float cx = dx / (dz + 0.30f) * 1.6f;
					float cy = dy / (dz + 0.30f) * 1.6f;
					float n = Fbm( cx + 3.1f, cy - 1.7f );
					float mask = Math.Clamp( (n - 0.48f) * 2.6f, 0f, 1f );
					float hFade = Math.Clamp( (dz - 0.02f) / 0.22f, 0f, 1f );
					float cBlend = mask * hFade * profile.CloudOpacity;
					float sunBoost = 0.92f + MathF.Pow( sunDot, 5f ) * 0.25f;
					r = r * (1f - cBlend) + profile.CloudColor.r * sunBoost * cBlend;
					g = g * (1f - cBlend) + profile.CloudColor.g * sunBoost * cBlend;
					b = b * (1f - cBlend) + profile.CloudColor.b * sunBoost * cBlend;
				}

				int o = (y * w + x) * 4;
				pixels[o] = (byte)Math.Clamp( (int)(r * 255f + 0.5f), 0, 255 );
				pixels[o + 1] = (byte)Math.Clamp( (int)(g * 255f + 0.5f), 0, 255 );
				pixels[o + 2] = (byte)Math.Clamp( (int)(b * 255f + 0.5f), 0, 255 );
				pixels[o + 3] = 255;
			}
		}

		var safe = title.ToLowerInvariant().Replace( ' ', '_' ).Replace( '(', '_' ).Replace( ')', '_' ).Replace( '&', '_' );
		var panoTex = Texture.Create( w, h, ImageFormat.RGBA8888 )
			.WithName( $"frostbite_procsky_{safe}" )
			.WithData( pixels )
			.Finish();

		var skyMat = Material.Create( $"frostbitesky/proc_{safe}.vmat", "shaders/frostbite/sky.shader", false );
		if ( skyMat is null ) return null;

		skyMat.Set( "g_tSkyTexture", panoTex );
		skyMat.Set( "SkyTexture", panoTex );
		skyMat.Set( "g_flExposure", profile.SkyExposure );

		skyMaterials[cacheKey] = skyMat;
		return skyMat;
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
