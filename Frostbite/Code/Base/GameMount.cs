namespace Frostbite;

public abstract class GameMount : BaseGameMount
{
	BaseFileSystem files;
	internal FrostbiteData Data { get; private set; }
	internal MaterialResolver Materials { get; private set; }
	internal LevelCrawler Levels { get; private set; }
	internal AnimationLibrary Animations { get; private set; }

	readonly Dictionary<string, TextureLoader> texturesByName = new( StringComparer.OrdinalIgnoreCase );
	readonly Dictionary<ulong, TextureLoader> texturesByResourceId = [];
	readonly Dictionary<string, ModelLoader> modelsByName = new( StringComparer.OrdinalIgnoreCase );
	readonly Dictionary<ulong, ModelLoader> modelsByResourceId = [];
	readonly Dictionary<string, Material> materialInstanceCache = new( StringComparer.OrdinalIgnoreCase );
	readonly Dictionary<string, SkeletonResource> skeletonCache = new( StringComparer.OrdinalIgnoreCase );
	readonly Dictionary<Guid, string> ebxGuidToName = [];
	bool builtSkeletonGuidCache;

	protected override void Initialize( InitializeContext context )
	{
		files = SteamAppId is long id ? context.GetFileSystem( id ) : null;
		IsInstalled = files?.FileExists( "Data/layout.toc" ) == true;
	}

	protected override void Shutdown()
	{
		Data?.Dispose();
		Data = null;
		Materials = null;
		Levels = null;
		Animations = null;
		texturesByName.Clear();
		texturesByResourceId.Clear();
		modelsByName.Clear();
		modelsByResourceId.Clear();
		materialInstanceCache.Clear();
		skeletonCache.Clear();
		ebxGuidToName.Clear();
		builtSkeletonGuidCache = false;
	}

	protected override Task Mount( MountContext context )
	{
		Data = new FrostbiteData( files, Ident );
		Materials = new MaterialResolver( Data, Ident );
		Levels = new LevelCrawler( Data, Ident );
		Animations = new AnimationLibrary( Data );
		var usedPaths = new HashSet<string>( StringComparer.OrdinalIgnoreCase );

		// 1. Register Textures (0x6BDE20BA)
		foreach ( var asset in Data.AllResourcesOfType( TextureResource.ResourceTypeHash ) )
		{
			var path = MakeUniquePath( usedPaths, "textures", asset.Name );
			var loader = new TextureLoader( asset );
			context.Add( ResourceType.Texture, path, loader );
			texturesByName[asset.Name] = loader;
			if ( asset.ResourceId != 0 ) texturesByResourceId[asset.ResourceId] = loader;
		}

		// Build stem -> PhysicsResource map so props automatically inherit native collision meshes
		var physicsByStem = new Dictionary<string, NativeAsset>( StringComparer.OrdinalIgnoreCase );
		foreach ( var phys in Data.AllResourcesOfType( PhysicsResource.ResourceTypeHash ) )
		{
			var stem = PhysicsStem( phys.Name );
			physicsByStem.TryAdd( stem, phys );
		}

		// 2. Register Models & Characters (MeshSet 0x49B156D4)
		foreach ( var meshRes in Data.AllResourcesOfType( MeshSetResource.ResourceTypeHash ) )
		{
			if ( !IncludeModel( meshRes.Name ) ) continue;
			var ebx = Data.FindEbx( meshRes.Name );
			var stem = MeshStem( meshRes.Name );
			physicsByStem.TryGetValue( stem, out var physRes );

			var folder = IsCharacterModel( meshRes.Name ) ? "characters" : "models";
			var path = MakeUniquePath( usedPaths, folder, meshRes.Name );
			var loader = new ModelLoader( meshRes, ebx, physRes );
			context.Add( ResourceType.Model, path, loader );
			modelsByName[meshRes.Name] = loader;
			if ( meshRes.ResourceId != 0 ) modelsByResourceId[meshRes.ResourceId] = loader;
		}

		// 2b. Register standalone world PBR Materials (world/materials/*_c + _ny + _msk)
		RegisterWorldMaterials( context, usedPaths );

		// 2c. Register NewWave Audio Banks (0xB2C465F6)
		foreach ( var bankRes in Data.AllResourcesOfType( AudioResource.NewWaveBankResourceTypeHash ) )
		{
			var rawName = bankRes.Name.StartsWith( "audio/", StringComparison.OrdinalIgnoreCase )
				? bankRes.Name["audio/".Length..]
				: bankRes.Name;
			var path = MakeUniquePath( usedPaths, "sounds", rawName );
			context.Add( ResourceType.Sound, path, new SoundLoader( bankRes ) );
		}

		// 3. Game-specific extra resources (maps, prefabs)
		OnMountExtras( context, usedPaths );

		IsMounted = true;
		return Task.CompletedTask;
	}

	void RegisterWorldMaterials( MountContext context, HashSet<string> usedPaths )
	{
		foreach ( var texName in texturesByName.Keys )
		{
			string stem;
			string relative;
			if ( texName.StartsWith( "world/materials/", StringComparison.OrdinalIgnoreCase ) &&
				texName.EndsWith( "_c", StringComparison.OrdinalIgnoreCase ) )
			{
				stem = texName[..^2];
				relative = stem["world/materials/".Length..];
			}
			else if ( texName.StartsWith( "common/environment/textures/", StringComparison.OrdinalIgnoreCase ) &&
				texName.EndsWith( "_cs", StringComparison.OrdinalIgnoreCase ) &&
				!texName.Contains( "array", StringComparison.OrdinalIgnoreCase ) )
			{
				stem = texName[..^3];
				relative = stem["common/environment/textures/".Length..];
			}
			else if ( texName.StartsWith( "textures/", StringComparison.OrdinalIgnoreCase ) &&
				(texName.EndsWith( "_d", StringComparison.OrdinalIgnoreCase ) || texName.EndsWith( "_dao", StringComparison.OrdinalIgnoreCase )) &&
				!texName.Contains( "array", StringComparison.OrdinalIgnoreCase ) )
			{
				stem = texName.EndsWith( "_dao", StringComparison.OrdinalIgnoreCase ) ? texName[..^4] : texName[..^2];
				relative = stem["textures/".Length..];
			}
			else
			{
				continue;
			}

			var normal = texturesByName.ContainsKey( stem + "_ny" ) ? stem + "_ny"
				: texturesByName.ContainsKey( stem + "_nmt" ) ? stem + "_nmt"
				: texturesByName.ContainsKey( stem + "_nsm" ) ? stem + "_nsm"
				: texturesByName.ContainsKey( stem + "_nm" ) ? stem + "_nm"
				: texturesByName.ContainsKey( stem + "_nrs" ) ? stem + "_nrs"
				: texturesByName.ContainsKey( stem + "_n" ) ? stem + "_n" : null;
			var mask = texturesByName.ContainsKey( stem + "_msk" ) ? stem + "_msk"
				: texturesByName.ContainsKey( stem + "_rsm" ) ? stem + "_rsm" : null;
			var opacity = texturesByName.ContainsKey( stem + "_osk" ) ? stem + "_osk" : null;

			var data = new ResolvedMaterialData
			{
				Name = Path.GetFileName( stem ),
				AlbedoTexture = texName,
				NormalTexture = normal,
				MaskTexture = mask,
				OpacityTexture = opacity,
				AlphaTest = opacity is not null,
				TwoSided = opacity is not null
			};

			var matPath = MakeUniquePath( usedPaths, "materials", relative );
			context.Add( ResourceType.Material, matPath, new MaterialLoader( data ) );
		}
	}

	internal virtual bool IncludeModel( string name )
	{
		if ( string.IsNullOrEmpty( name ) ) return false;
		if ( name.EndsWith( "_occludermesh", StringComparison.OrdinalIgnoreCase ) ) return false;
		if ( name.Contains( "gpudeformbasemeshasset", StringComparison.OrdinalIgnoreCase ) ) return false;
		return true;
	}

	internal virtual bool IsCharacterModel( string name ) =>
		name.StartsWith( "characters/", StringComparison.OrdinalIgnoreCase );

	internal virtual void OnMountExtras( MountContext context, HashSet<string> usedPaths ) { }

	internal virtual string DefaultSkeletonOwnerForMesh( string meshName ) => null;

	internal virtual void AttachAnimations( ModelBuilder builder, string meshName, SkeletonResource skeleton, Dictionary<ushort, byte> boneRemap, int finalBoneCount ) { }

	internal virtual Material CreateMaterial( string path, ResolvedMaterialData data ) =>
		StandardMaterial.Create( this, path, data );

	internal Material GetOrCreateMaterial( ResolvedMaterialData data )
	{
		// Deduplicate materials by their actual texture bindings, tints, UVs, and flags so AggregateRenderer
		// batches all instances sharing identical appearance into a single draw call!
		var cacheKey = $"{data.AlbedoTexture}|{data.NormalTexture}|{data.MaskTexture}|{data.WoTexture}|{data.OpacityTexture}|{data.OcclusionTexture}|{data.EmissiveTexture}|{(data.AlphaTest ? 1 : 0)}|{(data.Translucent ? 1 : 0)}|{(data.TwoSided ? 1 : 0)}|{(data.UseFresnelGlass ? 1 : 0)}|{(data.IsFoliage ? 1 : 0)}|{data.MainColor.r:F2},{data.MainColor.g:F2},{data.MainColor.b:F2},{data.MainColor.a:F2}|{data.TintColor.x:F2},{data.TintColor.y:F2},{data.TintColor.z:F2}|{data.EmissiveColor.x:F2},{data.EmissiveColor.y:F2},{data.EmissiveColor.z:F2}|{data.UvScale.x:F2},{data.UvScale.y:F2}|{data.Roughness:F2}|{data.Metalness:F2}";
		if ( materialInstanceCache.TryGetValue( cacheKey, out var cached ) )
			return cached;

		var keyTag = data.Key != 0 ? $"{data.Key:x}" : $"{(uint)cacheKey.GetHashCode():x8}";
		var matPath = $"mount://{Ident}/materials/{SanitizePath( data.Name )}_{keyTag}.vmat";
		var mat = CreateMaterial( matPath, data );
		materialInstanceCache[cacheKey] = mat;
		return mat;
	}

	internal Texture LoadTextureByName( string name )
	{
		if ( string.IsNullOrEmpty( name ) ) return null;
		var key = name.ToLowerInvariant();
		if ( texturesByName.TryGetValue( key, out var loader ) )
			return Texture.Load( loader.Path );
		return null;
	}

	internal Texture LoadTextureByResourceId( ulong resourceId )
	{
		if ( resourceId != 0 && texturesByResourceId.TryGetValue( resourceId, out var loader ) )
			return Texture.Load( loader.Path );
		return null;
	}

	internal Model LoadModelByName( string name )
	{
		if ( string.IsNullOrEmpty( name ) ) return null;
		if ( modelsByName.TryGetValue( name, out var loader ) )
			return Model.Load( loader.Path );
		return null;
	}

	internal Model LoadModelByResourceId( ulong resourceId )
	{
		if ( resourceId != 0 && modelsByResourceId.TryGetValue( resourceId, out var loader ) )
			return Model.Load( loader.Path );
		return null;
	}

	internal string ModelPathByName( string name ) =>
		!string.IsNullOrEmpty( name ) && modelsByName.TryGetValue( name, out var loader ) ? loader.Path : null;

	internal SkeletonResource ResolveSkeletonForMesh( string meshName, EbxDocument meshEbx )
	{
		// 1. Try direct SkeletonAsset pointer inside the mesh EBX
		if ( meshEbx is not null )
		{
			var skel = FindSkeletonInDocument( meshEbx );
			if ( skel is not null ) return skel;
		}

		// 2. Fallback to game-specific default skeleton asset (supports stripped-REFL SkeletonAsset directly!)
		var ownerPath = DefaultSkeletonOwnerForMesh( meshName );
		if ( !string.IsNullOrEmpty( ownerPath ) )
		{
			if ( skeletonCache.TryGetValue( ownerPath, out var cached ) )
				return cached;

			var directSkel = SkeletonResource.TryRead( Data, ownerPath );
			if ( directSkel is not null )
			{
				skeletonCache[ownerPath] = directSkel;
				return directSkel;
			}

			var ownerAsset = Data.FindEbx( ownerPath );
			if ( ownerAsset is not null )
			{
				try
				{
					var ownerDoc = EbxDocument.Read( Data.ReadAsset( ownerAsset ) );
					var skel = FindSkeletonInDocument( ownerDoc );
					if ( skel is not null )
					{
						skeletonCache[ownerPath] = skel;
						return skel;
					}
				}
				catch { }
			}
		}

		return null;
	}

	SkeletonResource FindSkeletonInDocument( EbxDocument doc )
	{
		if ( doc.RootType.Equals( "SkeletonAsset", StringComparison.OrdinalIgnoreCase ) )
			return SkeletonResource.TryRead( doc.FileGuid.ToString( "D" ), doc );

		foreach ( var inst in doc.Instances )
		{
			if ( inst.Object is null ) continue;
			var ptr = FindSkeletonPointer( inst.Object );
			if ( ptr is null || ptr.Value.IsNull ) continue;

			if ( !ptr.Value.IsExternal )
			{
				var target = doc.ResolveInternal( ptr.Value );
				if ( target?.TypeName?.Equals( "SkeletonAsset", StringComparison.OrdinalIgnoreCase ) == true )
					return SkeletonResource.TryRead( doc.FileGuid.ToString( "D" ), doc );
			}
			else if ( doc.ResolveImport( ptr.Value ) is { } importRef )
			{
				var skel = ResolveSkeletonByPartitionGuid( importRef.FileGuid );
				if ( skel is not null ) return skel;
			}
		}
		return null;
	}

	static EbxPointerRef? FindSkeletonPointer( EbxObject obj )
	{
		foreach ( var (name, val) in obj.Fields )
		{
			if ( name is "SkeletonOverride" or "Skeleton" or "SkeletonAsset" or "RenderSkeleton" )
			{
				if ( val is EbxPointerRef p && !p.IsNull ) return p;
				if ( val is EbxObject nested && nested.GetPointer( "AssetRef" ) is { IsNull: false } p2 ) return p2;
			}
			if ( val is EbxObject sub )
			{
				var found = FindSkeletonPointer( sub );
				if ( found is not null ) return found;
			}
			else if ( val is List<object> list )
			{
				foreach ( var item in list.OfType<EbxObject>() )
				{
					var found = FindSkeletonPointer( item );
					if ( found is not null ) return found;
				}
			}
		}
		return null;
	}

	internal SkeletonResource ResolveSkeletonByPartitionGuid( Guid fileGuid )
	{
		if ( fileGuid == Guid.Empty ) return null;
		EnsureSkeletonGuidCache();
		if ( !ebxGuidToName.TryGetValue( fileGuid, out var name ) ) return null;
		if ( skeletonCache.TryGetValue( name, out var cached ) ) return cached;
		var skel = SkeletonResource.TryRead( Data, name );
		if ( skel is not null ) skeletonCache[name] = skel;
		return skel;
	}

	void EnsureSkeletonGuidCache()
	{
		if ( builtSkeletonGuidCache ) return;
		builtSkeletonGuidCache = true;
		foreach ( var ebx in Data.AllEbx() )
		{
			if ( !ebx.Name.Contains( "skeleton", StringComparison.OrdinalIgnoreCase ) &&
				!ebx.Name.Contains( "rig", StringComparison.OrdinalIgnoreCase ) )
				continue;
			try
			{
				var id = EbxDocument.ReadRootIdentity( Data.ReadAsset( ebx ) );
				if ( id.FileGuid != Guid.Empty )
					ebxGuidToName[id.FileGuid] = ebx.Name;
			}
			catch { }
		}
	}

	static string MeshStem( string name )
	{
		if ( name.EndsWith( "_mesh", StringComparison.OrdinalIgnoreCase ) )
			return name[..^5];
		return name;
	}

	static string PhysicsStem( string name )
	{
		int dot = name.IndexOf( '.' );
		return dot > 0 ? name[..dot] : name;
	}

	internal static string MakeUniquePath( HashSet<string> used, string folder, string rawName )
	{
		var clean = SanitizePath( rawName );
		var path = $"{folder}/{clean}";
		if ( used.Add( path ) ) return path;
		for ( int i = 2; ; i++ )
		{
			var candidate = $"{path}_{i}";
			if ( used.Add( candidate ) ) return candidate;
		}
	}

	internal static string SanitizePath( string name )
	{
		if ( string.IsNullOrWhiteSpace( name ) ) return "unnamed";
		var parts = name.Replace( '\\', '/' ).Split( '/', StringSplitOptions.RemoveEmptyEntries );
		for ( int p = 0; p < parts.Length; p++ )
		{
			var seg = parts[p].Trim();
			char[] chars = null;
			for ( int i = 0; i < seg.Length; i++ )
			{
				if ( !char.IsLetterOrDigit( seg[i] ) && !" _-.()+".Contains( seg[i] ) )
					(chars ??= seg.ToCharArray())[i] = '_';
			}
			parts[p] = chars is null ? seg : new string( chars );
		}
		return string.Join( '/', parts );
	}
}
