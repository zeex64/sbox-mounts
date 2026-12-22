using System.Numerics;
using System.Text;

namespace Frostbite;

internal readonly record struct LevelMeshPlacement( string MeshName, Matrix4x4 WorldMatrix, bool CastShadows = true );
internal readonly record struct LevelLightData(
	Vector3 Position,
	Vector3 Forward,
	Color Color,
	float Radius,
	float Intensity,
	bool IsSpot = false,
	float ConeInner = 25f,
	float ConeOuter = 48f );

internal sealed class ParsedLevel
{
	public string Name { get; init; }
	public List<LevelMeshPlacement> Placements { get; } = [];
	public List<NativeAsset> PhysicsResources { get; } = [];
	public List<Vector3> SpawnPoints { get; } = [];
	public List<LevelLightData> Lights { get; } = [];
}

/// <summary>
/// Crawls Frostbite LevelData, SubWorldData, WorldPartition quadrants (*_sublevel),
/// StaticModelGroupEntityData (MemberDatas + InstanceTransforms), ReferenceObjectData,
/// and StaticModelEntityData to collect all placed meshes, physics colliders, and spawns.
/// </summary>
internal sealed class LevelCrawler
{
	// Verified Skate & Battlefield 6 Frostbite TypeGuids
	static readonly Guid TypeSubWorldRef = new( "53a303b0-6696-5565-b274-3a25591f19b5" );
	static readonly Guid TypeLayerOrObjRef1 = new( "6d5d7882-eae8-e376-8c51-b80ca952f61d" );
	static readonly Guid TypeLayerOrObjRef2 = new( "bcd73e17-e986-6503-1977-705246a347c3" );
	static readonly Guid TypeObjRefBf6 = new( "6e747c11-2b0f-f724-9084-6b609eb8dd3e" );
	static readonly Guid TypePrefabRefBf6 = new( "ada6a6a9-730d-98a8-e77c-534f52b03d78" );
	static readonly Guid TypeWorldLayerRefBf6 = new( "3df930ad-14d3-3e01-ddab-1a00db057512" );
	static readonly Guid TypeObjectBlueprint = new( "bf455610-dd1f-3727-3f17-52f05b965a84" );
	static readonly Guid TypeStaticModelEntity = new( "cf76c8a3-917e-d0af-d672-c107f29e9340" );
	static readonly Guid TypeStaticModelGroup = new( "8c00e8a2-9ffd-fe81-d4b3-afe0abb2ee8e" );
	static readonly Guid TypeSmgMemberData = new( "4e0613ad-c892-5919-14bc-2c0dee33e139" );
	static readonly Guid TypeLinearTransform = new( "06ce1d10-9a4e-fc64-2a9f-a9d482576ffa" );

	const int SmgMemberStride = 0xE0; // 224 bytes

	readonly FrostbiteData data;
	readonly string mountIdent;
	readonly Dictionary<Guid, string> ebxGuidToName = [];
	readonly Dictionary<string, string> blueprintToMesh = new( StringComparer.OrdinalIgnoreCase );
	readonly Dictionary<string, EbxRawDocument> docCache = new( StringComparer.OrdinalIgnoreCase );
	readonly Dictionary<string, EbxDocument> classicDocCache = new( StringComparer.OrdinalIgnoreCase );
	bool builtWorldGuidIndex;

	public LevelCrawler( FrostbiteData data, string mountIdent )
	{
		this.data = data;
		this.mountIdent = mountIdent;
	}

	void EnsureWorldGuidIndex()
	{
		if ( builtWorldGuidIndex ) return;
		builtWorldGuidIndex = true;

		var cacheKey = $"frostbite:{mountIdent}:worldguids:v1:head={data.Layout.Head}";
		try
		{
			if ( FileSystem.Cache.TryGet( cacheKey, out var cachedBytes ) )
			{
				using var ms = new MemoryStream( cachedBytes, writable: false );
				using var reader = new BinaryReader( ms, Encoding.UTF8 );
				int count = reader.ReadInt32();
				if ( count > 0 )
				{
					ebxGuidToName.EnsureCapacity( count );
					for ( int i = 0; i < count; i++ )
					{
						var g = new Guid( reader.ReadBytes( 16 ) );
						var n = reader.ReadString();
						ebxGuidToName[g] = n;
					}
					return;
				}
			}
		}
		catch { }

		// Index FileGuid -> EBX Name for all world meshes, blueprints, objects, and levels
		foreach ( var ebx in data.AllEbx() )
		{
			var n = ebx.Name;
			if ( n.StartsWith( "audio/" ) || n.StartsWith( "ui/" ) || n.StartsWith( "animation/" ) ||
				n.StartsWith( "expressionshader/" ) || n.StartsWith( "shaders/" ) || n.Contains( "meshvariation" ) ||
				n.EndsWith( "_schematic" ) || n.Contains( "networkregistry" ) || n.Contains( "templatedescriptor" ) )
				continue;

			try
			{
				var bytes = data.ReadAsset( ebx );
				var id = EbxDocument.ReadRootIdentity( bytes );
				if ( id.FileGuid != Guid.Empty )
					ebxGuidToName[id.FileGuid] = n;
			}
			catch { }
		}

		try
		{
			using var ms = new MemoryStream( ebxGuidToName.Count * 64 );
			using var writer = new BinaryWriter( ms, Encoding.UTF8 );
			writer.Write( ebxGuidToName.Count );
			foreach ( var (g, n) in ebxGuidToName )
			{
				writer.Write( g.ToByteArray() );
				writer.Write( n );
			}
			FileSystem.Cache.Set( cacheKey, ms.ToArray() );
		}
		catch { }
	}

	EbxRawDocument LoadDoc( string ebxName )
	{
		if ( string.IsNullOrEmpty( ebxName ) ) return null;
		if ( docCache.TryGetValue( ebxName, out var cached ) ) return cached;
		var asset = data.FindEbx( ebxName );
		if ( asset is null ) return docCache[ebxName] = null;
		try
		{
			return docCache[ebxName] = EbxRawDocument.TryParse( data.ReadAsset( asset ) );
		}
		catch
		{
			return docCache[ebxName] = null;
		}
	}

	EbxDocument LoadClassicDoc( string ebxName )
	{
		if ( string.IsNullOrEmpty( ebxName ) ) return null;
		if ( classicDocCache.TryGetValue( ebxName, out var cached ) ) return cached;
		var asset = data.FindEbx( ebxName );
		if ( asset is null ) return classicDocCache[ebxName] = null;
		try
		{
			return classicDocCache[ebxName] = EbxDocument.Read( data.ReadAsset( asset ) );
		}
		catch
		{
			return classicDocCache[ebxName] = null;
		}
	}

	public ParsedLevel Crawl( string levelPrefix, string title, Func<string, bool> sublevelFilter = null )
	{
		EnsureWorldGuidIndex();
		var result = new ParsedLevel { Name = title };
		var visitedEbx = new HashSet<string>( StringComparer.OrdinalIgnoreCase );
		var seenPhysics = new HashSet<string>( StringComparer.OrdinalIgnoreCase );
		var prefix = levelPrefix.TrimEnd( '/' ).ToLowerInvariant() + "/";

		// 1. Collect all EBX sublevels, world-partition cells, and staticmodelgroup physics under this level folder
		var levelEbxNames = new List<string>();
		foreach ( var ebx in data.AllEbx() )
		{
			var n = ebx.Name;
			if ( !n.StartsWith( prefix, StringComparison.OrdinalIgnoreCase ) ) continue;
			if ( n.Contains( "_debug_" ) || n.Contains( "autotest" ) || n.Contains( "activitypresentation" ) ||
				n.EndsWith( "_schematic" ) || n.Contains( "networkregistry" ) || n.Contains( "templatedescriptor" ) ||
				n.Contains( "meshvariation" ) || n.Contains( "staticmodelgroup.physics" ) || n.Contains( "lighting" ) ||
				n.Contains( "_tod_" ) || n.Contains( "tod_" ) || n.Contains( "shaderstate" ) ||
				n.Contains( "_predestruction" ) || n.Contains( "/occ_" ) || n.Contains( "/occluder" ) ||
				n.Contains( "/pathfinding" ) || n.Contains( "/collision" ) || n.Contains( "/sound" ) ||
				n.Contains( "/ui" ) || n.Contains( "/fx_" ) ||
				(!data.Layout.HasClassicCatalogs && (n.Contains( "/backdrop" ) || n.Contains( "_backdrop" ) || n.Contains( "/bd_" ))) ||
				n.Contains( "/winter_" ) || n.EndsWith( "_winter" ) || n.Contains( "_oob" ) ||
				n.Contains( "visualenvironments" ) || n.Contains( "_logic" ) || n.Contains( "_flow" ) ||
				n.Contains( "_sound" ) || n.Contains( "_audio" ) || n.Contains( "_objectives" ) ||
				n.Contains( "_collectibles" ) || n.Contains( "_ambient" ) || n.Contains( "_fx" ) )
				continue;
			if ( sublevelFilter is not null && !sublevelFilter( n ) ) continue;

			// Prioritize root, wp_*, *_sublevel, BF6 _layers_world/*, and Classic FB3 (MEC) subworld/zone documents
			int slashCount = n.Count( c => c == '/' );
			int prefixSlashes = prefix.Count( c => c == '/' );
			bool isBf6WorldLayer = n.Contains( "/_layers_world/" ) && !n.EndsWith( "_subworld" );
			bool isBf6ContentLayer = n.EndsWith( "/_layers_content/content" ) ||
				n.EndsWith( "/_layers_gameplay/gamemodes_small_art" ) ||
				n.EndsWith( "/_layers_gameplay/destruction_gms" );
			bool isClassicSubworld = data.Layout.HasClassicCatalogs &&
				!n.Contains( "_radiosity" ) && !n.Contains( "_extrusion" ) && !n.Contains( "/crowds/" ) && !n.Contains( "/vistameshes/" ) &&
				(slashCount <= prefixSlashes + 1 || n.Contains( "_zs" ) || n.Contains( "_props" ) || n.Contains( "_art" ) || n.Contains( "_buildings" ));

			if ( n.EndsWith( "_sublevel" ) || n.EndsWith( "_sublvl" ) || n.Contains( "/wp_" ) || slashCount == prefixSlashes ||
				isBf6WorldLayer || isBf6ContentLayer || isClassicSubworld || n.EndsWith( "/default_event" ) ||
				n.Contains( "_architecture" ) || n.Contains( "_props" ) ||
				n.Contains( "_vegetation" ) || n.Contains( "_terrain" ) )
				levelEbxNames.Add( n );
		}

		// Crawl every matching sublevel & recursively follow subworld/blueprint references
		foreach ( var name in levelEbxNames )
		{
			CrawlDocument( name, Matrix4x4.Identity, result, visitedEbx, seenPhysics, depth: 0 );
		}

		// Classic Frostbite 3 (Mirror's Edge Catalyst): extract native PBR sphere/spot/rect lights from lighting layers
		if ( data.Layout.HasClassicCatalogs )
		{
			CollectClassicLights( prefix, sublevelFilter, result );
		}

		// Also collect any staticmodelgroup.physics resources directly under matching sublevels
		foreach ( var phys in data.AllResourcesOfType( PhysicsResource.ResourceTypeHash ) )
		{
			var n = phys.Name;
			if ( !n.StartsWith( prefix, StringComparison.OrdinalIgnoreCase ) ) continue;
			if ( !n.Contains( "staticmodelgroup.physics", StringComparison.OrdinalIgnoreCase ) ) continue;
			if ( sublevelFilter is not null && !sublevelFilter( n ) ) continue;
			if ( seenPhysics.Add( n ) )
				result.PhysicsResources.Add( phys );
		}

		docCache.Clear();
		classicDocCache.Clear();
		return result;
	}

	void CrawlDocument( string ebxName, Matrix4x4 parentMatrix, ParsedLevel result,
		HashSet<string> visited, HashSet<string> seenPhysics, int depth )
	{
		if ( depth > 8 ) return;
		var visitKey = parentMatrix == Matrix4x4.Identity
			? ebxName
			: $"{ebxName}@{parentMatrix.M41:F1},{parentMatrix.M42:F1},{parentMatrix.M43:F1}";
		if ( !visited.Add( visitKey ) ) return;

		if ( data.Layout.HasClassicCatalogs )
		{
			CrawlClassicDocument( ebxName, parentMatrix, result, visited, seenPhysics, depth );
			return;
		}

		var doc = LoadDoc( ebxName );
		if ( doc is null ) return;

		// A. Direct StaticModelGroupMemberData arrays (the primary instanced geometry store in Frostbite!)
		foreach ( var arr in doc.Arrays )
		{
			if ( arr.ElementTypeGuid != TypeSmgMemberData || arr.Count <= 0 ) continue;
			for ( int m = 0; m < arr.Count; m++ )
			{
				uint memberOff = arr.Offset + (uint)(m * SmgMemberStride);
				if ( doc.EbxdStart + memberOff + SmgMemberStride > doc.EbxdEnd ) break;

				string meshName = null;
				RawEbxArray tfArr = default;
				bool hasTransforms = false;

				// Layout A (Skate): Mesh IMP @+0x28, MemberType IMP @+0x50, InstanceTransforms[] PTR @+0x80
				if ( doc.TryReadArray( memberOff + 0x80, out var skateTf ) && skateTf.Count > 0 && skateTf.ElementTypeGuid == TypeLinearTransform )
				{
					tfArr = skateTf;
					hasTransforms = true;
					if ( doc.TryReadImport( memberOff + 0x28, out var meshImp ) &&
						ebxGuidToName.TryGetValue( meshImp.FileGuid, out var mName ) )
						meshName = mName;
					else if ( doc.TryReadImport( memberOff + 0x50, out var bpImp ) &&
						ebxGuidToName.TryGetValue( bpImp.FileGuid, out var bpName ) )
						meshName = ResolveBlueprintToMesh( bpName );
				}
				// Layout B (Battlefield 6): InstanceTransforms[] PTR @+0x58, MemberType IMP @+0x70, Mesh IMP @+0xA0
				else if ( doc.TryReadArray( memberOff + 0x58, out var bf6Tf ) && bf6Tf.Count > 0 && bf6Tf.ElementTypeGuid == TypeLinearTransform )
				{
					tfArr = bf6Tf;
					hasTransforms = true;
					if ( doc.TryReadImport( memberOff + 0xA0, out var meshImp ) &&
						ebxGuidToName.TryGetValue( meshImp.FileGuid, out var mName ) )
						meshName = mName;
					else if ( doc.TryReadImport( memberOff + 0x70, out var bpImp ) &&
						ebxGuidToName.TryGetValue( bpImp.FileGuid, out var bpName ) )
						meshName = ResolveBlueprintToMesh( bpName );
				}

				if ( !hasTransforms || string.IsNullOrEmpty( meshName ) || IsIgnoredBlueprint( meshName ) || data.FindResource( meshName ) is null ) continue;

				for ( int t = 0; t < tfArr.Count; t++ )
				{
					uint tfOff = tfArr.Offset + (uint)(t * 64);
					if ( doc.EbxdStart + tfOff + 64 > doc.EbxdEnd ) break;
					var local = doc.ReadLinearTransformSbox( tfOff );
					var world = parentMatrix == Matrix4x4.Identity ? local : local * parentMatrix;
					result.Placements.Add( new LevelMeshPlacement( meshName, world ) );
				}
			}
		}

		// B. Walk instances inside this document
		foreach ( var inst in doc.Instances )
		{
			if ( inst.TypeGuid == TypeSubWorldRef )
			{
				var bundleName = doc.TryReadString( inst.Offset + 0xC8 )?.ToLowerInvariant();
				if ( string.IsNullOrEmpty( bundleName ) || IsIgnoredBlueprint( bundleName ) ||
					bundleName.Contains( "lighting_" ) || bundleName.Contains( "activitypresentation" ) ||
					bundleName.Contains( "/winter_" ) || bundleName.EndsWith( "_winter" ) )
					continue;
				var local = doc.ReadLinearTransformSbox( inst.Offset + 0x20 );
				var world = parentMatrix == Matrix4x4.Identity ? local : local * parentMatrix;
				CrawlDocument( bundleName, world, result, visited, seenPhysics, depth + 1 );
			}
			else if ( inst.TypeGuid == TypeStaticModelGroup )
			{
				if ( doc.TryReadImport( inst.Offset + 0x78, out var physImp ) &&
					ebxGuidToName.TryGetValue( physImp.FileGuid, out var physEbxName ) )
				{
					if ( data.FindResource( physEbxName ) is { ResourceType: PhysicsResource.ResourceTypeHash } physRes &&
						seenPhysics.Add( physRes.Name ) )
					{
						result.PhysicsResources.Add( physRes );
					}
				}
			}
			else if ( inst.TypeGuid == TypeStaticModelEntity )
			{
				// BF6 stores Mesh import at +0xC0; Skate stores Mesh import at +0xD8
				string meshName = null;
				foreach ( uint off in new uint[] { 0xC0u, 0xD8u } )
				{
					if ( doc.TryReadImport( inst.Offset + off, out var meshImp ) &&
						ebxGuidToName.TryGetValue( meshImp.FileGuid, out var candidate ) &&
						data.FindResource( candidate ) is { ResourceType: MeshSetResource.ResourceTypeHash } )
					{
						meshName = candidate;
						break;
					}
				}
				if ( meshName is not null && !IsIgnoredBlueprint( meshName ) )
				{
					var local = doc.ReadLinearTransformSbox( inst.Offset + 0x20 );
					var world = parentMatrix == Matrix4x4.Identity ? local : local * parentMatrix;
					result.Placements.Add( new LevelMeshPlacement( meshName, world ) );
				}
			}
			else if ( inst.TypeGuid == TypeLayerOrObjRef1 || inst.TypeGuid == TypeLayerOrObjRef2 ||
				inst.TypeGuid == TypeObjRefBf6 || inst.TypeGuid == TypePrefabRefBf6 || inst.TypeGuid == TypeWorldLayerRefBf6 )
			{
				if ( !doc.TryReadImport( inst.Offset + 0x70, out var bpImp ) ) continue;
				if ( !ebxGuidToName.TryGetValue( bpImp.FileGuid, out var bpName ) ) continue;
				if ( IsIgnoredBlueprint( bpName ) ) continue;

				var local = doc.ReadLinearTransformSbox( inst.Offset + 0x20 );
				var world = parentMatrix == Matrix4x4.Identity ? local : local * parentMatrix;

				var directMesh = ResolveBlueprintToMesh( bpName );
				if ( !string.IsNullOrEmpty( directMesh ) && !IsIgnoredBlueprint( directMesh ) )
				{
					result.Placements.Add( new LevelMeshPlacement( directMesh, world ) );
				}
				else
				{
					CrawlDocument( bpName, world, result, visited, seenPhysics, depth + 1 );
				}
			}
		}
	}

	bool IsIgnoredBlueprint( string bpName )
	{
		if ( string.IsNullOrEmpty( bpName ) ) return true;
		bool isClassic = data.Layout.HasClassicCatalogs;
		return bpName.Contains( "_debug_" ) || bpName.Contains( "autotest" ) || bpName.Contains( "lighting" ) ||
			bpName.Contains( "/fx/" ) || bpName.StartsWith( "fx/" ) || bpName.Contains( "/fx_" ) ||
			bpName.Contains( "sound/" ) || bpName.Contains( "audio/" ) || bpName.Contains( "logicprefabs/" ) ||
			bpName.Contains( "editormarker" ) || bpName.Contains( "decalvol_" ) || bpName.Contains( "occluder" ) ||
			bpName.Contains( "capturepoint" ) || bpName.Contains( "telemetry" ) || bpName.Contains( "_predestruction" ) ||
			bpName.Contains( "destructionvolume" ) || bpName.Contains( "affector_" ) ||
			(!isClassic && (bpName.Contains( "/backdrop" ) || bpName.Contains( "_backdrop" ) ||
				bpName.Contains( "/bd_" ) || bpName.Contains( "_bd_" ))) ||
			bpName.Contains( "_oob" ) ||
			bpName.Contains( "smokeplume" ) || bpName.Contains( "ob_fx_" ) || bpName.Contains( "ambwar" ) ||
			bpName.Contains( "skydome" ) || bpName.Contains( "cloudplane" ) || bpName.Contains( "fogvolume" ) ||
			bpName.Contains( "releaseclouds" ) || bpName.Contains( "fx_cityfog" ) || bpName.Contains( "cityfog" ) ||
			bpName.Contains( "godray" ) || bpName.Contains( "lightshaft" ) || bpName.Contains( "lensflare" ) ||
			bpName.Contains( "backdropsemissive" ) || bpName.Contains( "cloudcard" ) || bpName.Contains( "skycard" ) ||
			bpName.Contains( "soundshapes" ) || bpName.StartsWith( "gameplay/rvo/" ) || bpName.StartsWith( "gameplay/logic/" ) ||
			bpName.Contains( "colordecal" ) || bpName.Contains( "surgedecal" ) ||
			bpName.Contains( "decal_waterpuddle" ) || bpName.Contains( "decal_dirt" ) ||
			bpName.Contains( "decal_leak" ) || bpName.Contains( "decal_leaves" ) ||
			bpName.Contains( "ground_lights" ) || bpName.Contains( "_collider" );
	}

	string ResolveBlueprintToMesh( string bpName )
	{
		if ( string.IsNullOrEmpty( bpName ) ) return null;
		if ( blueprintToMesh.TryGetValue( bpName, out var cached ) ) return cached;

		// Fast path 1: "<bpName>_mesh" exists directly as a MeshSet resource
		var guess = bpName + "_mesh";
		if ( data.FindResource( guess ) is { ResourceType: MeshSetResource.ResourceTypeHash } )
			return blueprintToMesh[bpName] = guess;

		// Fast path 2: BF6 dynamic destruction prefabs (*_ddpf_nongroupable_autogen, *_ddpf) map to <stem>_mesh
		var stem = bpName;
		if ( stem.EndsWith( "_ddpf_nongroupable_autogen", StringComparison.OrdinalIgnoreCase ) )
			stem = stem[..^"_ddpf_nongroupable_autogen".Length];
		else if ( stem.EndsWith( "_ddpf", StringComparison.OrdinalIgnoreCase ) )
			stem = stem[..^"_ddpf".Length];
		if ( !ReferenceEquals( stem, bpName ) &&
			data.FindResource( stem + "_mesh" ) is { ResourceType: MeshSetResource.ResourceTypeHash } )
			return blueprintToMesh[bpName] = stem + "_mesh";

		// Fast path 3: inspect ObjectBlueprint EBX for a direct StaticModelEntityData's Mesh import
		if ( data.Layout.HasClassicCatalogs )
		{
			var cdoc = LoadClassicDoc( bpName );
			if ( cdoc is not null )
			{
				foreach ( var inst in cdoc.Instances )
				{
					if ( inst.Object is null ) continue;
					if ( inst.TypeName?.Contains( "StaticModelEntityData", StringComparison.OrdinalIgnoreCase ) == true ||
						inst.TypeName?.Contains( "MeshProxyEntityData", StringComparison.OrdinalIgnoreCase ) == true )
					{
						if ( inst.Object.GetPointer( "Mesh" ) is { IsExternal: true } mp &&
							cdoc.ResolveImport( mp ) is { } imp &&
							ebxGuidToName.TryGetValue( imp.FileGuid, out var meshName ) &&
							data.FindResource( meshName ) is { ResourceType: MeshSetResource.ResourceTypeHash } )
						{
							return blueprintToMesh[bpName] = meshName;
						}
					}
				}
			}
			return blueprintToMesh[bpName] = null;
		}

		var doc = LoadDoc( bpName );
		if ( doc is not null && doc.Instances.Length > 0 && doc.Instances[0].TypeGuid == TypeObjectBlueprint )
		{
			foreach ( var inst in doc.Instances )
			{
				if ( inst.TypeGuid != TypeStaticModelEntity ) continue;
				foreach ( uint off in new uint[] { 0xC0u, 0xD8u } )
				{
					if ( doc.TryReadImport( inst.Offset + off, out var meshImp ) &&
						ebxGuidToName.TryGetValue( meshImp.FileGuid, out var meshName ) &&
						data.FindResource( meshName ) is { ResourceType: MeshSetResource.ResourceTypeHash } )
					{
						return blueprintToMesh[bpName] = meshName;
					}
				}
			}
		}

		return blueprintToMesh[bpName] = null;
	}

	void CrawlClassicDocument( string ebxName, Matrix4x4 parentMatrix, ParsedLevel result,
		HashSet<string> visited, HashSet<string> seenPhysics, int depth )
	{
		var doc = LoadClassicDoc( ebxName );
		if ( doc is null ) return;

		string ResolvePtrToEbxName( EbxPointerRef? ptr )
		{
			if ( ptr is not { IsExternal: true } ext ) return null;
			if ( doc.ResolveImport( ext ) is not { } imp ) return null;
			return ebxGuidToName.GetValueOrDefault( imp.FileGuid );
		}

		// Lazily decode Havok StaticModelGroup transforms (staticmodelgroup_physics_win32) if referenced by GroupHavokAsset
		Matrix4x4?[] havokTransforms = null;
		bool loadedHavok = false;
		Matrix4x4?[] GetHavokTransforms()
		{
			if ( loadedHavok ) return havokTransforms;
			loadedHavok = true;
			foreach ( var hInst in doc.Instances )
			{
				if ( !string.Equals( hInst.TypeName, "GroupHavokAsset", StringComparison.OrdinalIgnoreCase ) ) continue;
				ulong rid = hInst.Object?.GetResourceRef( "Resource" ) ?? 0;
				var physRes = rid != 0 ? data.FindResource( rid ) : null;
				if ( physRes is null ) continue;
				try
				{
					var pBytes = data.ReadAsset( physRes );
					havokTransforms = ReadClassicHavokTransforms( pBytes );
					if ( havokTransforms is { Length: > 0 } ) break;
				}
				catch { }
			}
			return havokTransforms;
		}

		foreach ( var inst in doc.Instances )
		{
			var obj = inst.Object;
			var tn = inst.TypeName ?? string.Empty;
			if ( obj is null ) continue;

			if ( tn.Equals( "StaticModelGroupEntityData", StringComparison.OrdinalIgnoreCase ) )
			{
				var members = obj.GetArray( "MemberDatas" );
				var groupTransforms = obj.GetArray( "InstanceTransforms" );
				int groupTfCursor = 0;

				if ( members is not null )
				{
					foreach ( var mObj in members.OfType<EbxObject>() )
					{
						var memberName = ResolvePtrToEbxName( mObj.GetPointer( "MeshAsset" ) )
							?? ResolvePtrToEbxName( mObj.GetPointer( "MemberType" ) )
							?? ResolvePtrToEbxName( mObj.GetPointer( "Mesh" ) );
						var meshName = !string.IsNullOrEmpty( memberName )
							? (data.FindResource( memberName ) is { ResourceType: MeshSetResource.ResourceTypeHash }
								? memberName
								: ResolveBlueprintToMesh( memberName ))
							: null;

						var localTfs = mObj.GetArray( "InstanceTransforms" );
						int instCount = (int)mObj.GetInt( "InstanceCount" );

						if ( localTfs is not null && localTfs.Count > 0 )
						{
							if ( !string.IsNullOrEmpty( meshName ) && !IsIgnoredBlueprint( meshName ) )
							{
								foreach ( var tfObj in localTfs.OfType<EbxObject>() )
								{
									var local = ReadClassicLinearTransform( tfObj );
									var world = parentMatrix == Matrix4x4.Identity ? local : local * parentMatrix;
									result.Placements.Add( new LevelMeshPlacement( meshName, world ) );
								}
							}
						}
						else if ( groupTransforms is not null && instCount > 0 )
						{
							int take = Math.Min( instCount, groupTransforms.Count - groupTfCursor );
							if ( !string.IsNullOrEmpty( meshName ) && !IsIgnoredBlueprint( meshName ) )
							{
								for ( int k = 0; k < take; k++ )
								{
									if ( groupTransforms[groupTfCursor + k] is not EbxObject tfObj ) continue;
									var local = ReadClassicLinearTransform( tfObj );
									var world = parentMatrix == Matrix4x4.Identity ? local : local * parentMatrix;
									result.Placements.Add( new LevelMeshPlacement( meshName, world ) );
								}
							}
							groupTfCursor += Math.Max( 0, instCount );
						}
						else if ( instCount > 0 && !string.IsNullOrEmpty( meshName ) && !IsIgnoredBlueprint( meshName ) )
						{
							// Classic Frostbite 3 (Mirror's Edge Catalyst): Havok-backed static models store their world transforms
							// in GroupHavokAsset (staticmodelgroup_physics_win32) indexed by PhysicsPartRange.First..Last.
							var hkTfs = GetHavokTransforms();
							var rangeObj = mObj.GetObject( "PhysicsPartRange" );
							if ( hkTfs is { Length: > 0 } && rangeObj is not null )
							{
								int first = (int)rangeObj.GetInt( "First" );
								int last = (int)rangeObj.GetInt( "Last" );
								int step = Math.Max( 1, (int)mObj.GetInt( "PhysicsPartCountPerInstance", 1 ) );
								for ( int idx = first, taken = 0; idx <= last && idx < hkTfs.Length && taken < instCount; idx += step, taken++ )
								{
									if ( idx < 0 || hkTfs[idx] is not { } local ) continue;
									var world = parentMatrix == Matrix4x4.Identity ? local : local * parentMatrix;
									result.Placements.Add( new LevelMeshPlacement( meshName, world ) );
								}
							}
						}
					}
				}
			}
			else if ( tn.Equals( "StaticModelEntityData", StringComparison.OrdinalIgnoreCase ) ||
				tn.Equals( "MeshProxyEntityData", StringComparison.OrdinalIgnoreCase ) )
			{
				var meshName = ResolvePtrToEbxName( obj.GetPointer( "Mesh" ) );
				if ( !string.IsNullOrEmpty( meshName ) && !IsIgnoredBlueprint( meshName ) &&
					data.FindResource( meshName ) is { ResourceType: MeshSetResource.ResourceTypeHash } )
				{
					var local = obj.GetLinearTransform( "Transform" );
					var world = parentMatrix == Matrix4x4.Identity ? local : local * parentMatrix;
					result.Placements.Add( new LevelMeshPlacement( meshName, world ) );
				}
			}
			else if ( tn.Equals( "SubWorldReferenceObjectData", StringComparison.OrdinalIgnoreCase ) )
			{
				var bundle = obj.GetString( "BundleName" )?.ToLowerInvariant();
				if ( string.IsNullOrEmpty( bundle ) ) continue;
				if ( bundle.StartsWith( "win32/" ) ) bundle = bundle["win32/".Length..];
				if ( IsIgnoredBlueprint( bundle ) ) continue;
				var local = obj.GetLinearTransform( "BlueprintTransform" );
				var world = parentMatrix == Matrix4x4.Identity ? local : local * parentMatrix;
				CrawlDocument( bundle, world, result, visited, seenPhysics, depth + 1 );
			}
			else if ( tn.EndsWith( "ReferenceObjectData", StringComparison.OrdinalIgnoreCase ) )
			{
				if ( tn.Contains( "CharacterSpawn", StringComparison.OrdinalIgnoreCase ) ||
					tn.Contains( "VisualEnvironment", StringComparison.OrdinalIgnoreCase ) ||
					tn.Contains( "Effect", StringComparison.OrdinalIgnoreCase ) )
					continue;

				var bpName = ResolvePtrToEbxName( obj.GetPointer( "Blueprint" ) );
				if ( string.IsNullOrEmpty( bpName ) || IsIgnoredBlueprint( bpName ) ) continue;
				var local = obj.GetLinearTransform( "BlueprintTransform" );
				var world = parentMatrix == Matrix4x4.Identity ? local : local * parentMatrix;

				var directMesh = ResolveBlueprintToMesh( bpName );
				if ( !string.IsNullOrEmpty( directMesh ) && !IsIgnoredBlueprint( directMesh ) )
				{
					result.Placements.Add( new LevelMeshPlacement( directMesh, world ) );
				}
				else
				{
					CrawlDocument( bpName, world, result, visited, seenPhysics, depth + 1 );
				}
			}
		}
	}

	/// <summary>
	/// Extracts world transforms from Classic Frostbite 3 GroupHavokAsset (staticmodelgroup_physics_win32)
	/// hkpStaticCompoundShape::m_instances arrays (stride 0x80: right4, up4, forward4, trans4, scale4, partIndex u16 @+0x54).
	/// Supports both single-shape and multi-shape large city blocks where instanceCount &lt;= partCount.
	/// </summary>
	static Matrix4x4?[] ReadClassicHavokTransforms( byte[] bytes )
	{
		if ( bytes is null || bytes.Length < 0x100 ) return null;
		uint partCount = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian( bytes.AsSpan( 0, 4 ) );
		if ( partCount == 0 || partCount > 65536 ) return null;

		var span = bytes.AsSpan();

		// Find the first and second Havok packfile headers (0x57E0E057 = "W\xe0\xe0W"):
		// Packfile 0 holds the collision hkpStaticCompoundShape(s); packfile 1 duplicates for raycast.
		int hkStart = -1;
		int hkEnd = bytes.Length;
		for ( int p = 0x50; p + 8 <= bytes.Length; p += 4 )
		{
			if ( System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian( span.Slice( p, 4 ) ) == 0x57E0E057u )
			{
				if ( hkStart < 0 ) hkStart = p;
				else { hkEnd = p; break; }
			}
		}
		if ( hkStart < 0 ) hkStart = 0x50;

		static bool LooksLikeInstance( ReadOnlySpan<byte> s, int o, uint maxParts )
		{
			if ( o + 0x58 > s.Length ) return false;
			ushort tagHi = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian( s.Slice( o + 0x56, 2 ) );
			ushort partIdx = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian( s.Slice( o + 0x54, 2 ) );
			if ( tagHi != 0xFFFF || partIdx >= maxParts ) return false;

			float r0x = System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( s.Slice( o, 4 ) );
			float r0y = System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( s.Slice( o + 4, 4 ) );
			float r0z = System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( s.Slice( o + 8, 4 ) );
			float r1x = System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( s.Slice( o + 16, 4 ) );
			float r1y = System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( s.Slice( o + 20, 4 ) );
			float r1z = System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( s.Slice( o + 24, 4 ) );
			float r2x = System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( s.Slice( o + 32, 4 ) );
			float r2y = System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( s.Slice( o + 36, 4 ) );
			float r2z = System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( s.Slice( o + 40, 4 ) );
			float tx = System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( s.Slice( o + 48, 4 ) );
			float ty = System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( s.Slice( o + 52, 4 ) );
			float tz = System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( s.Slice( o + 56, 4 ) );

			if ( !float.IsFinite( tx ) || !float.IsFinite( ty ) || !float.IsFinite( tz ) ||
				MathF.Abs( tx ) > 100_000f || MathF.Abs( ty ) > 100_000f || MathF.Abs( tz ) > 100_000f )
				return false;

			float l0 = r0x * r0x + r0y * r0y + r0z * r0z;
			float l1 = r1x * r1x + r1y * r1y + r1z * r1z;
			float l2 = r2x * r2x + r2y * r2y + r2z * r2z;
			if ( !float.IsFinite( l0 ) || !float.IsFinite( l1 ) || !float.IsFinite( l2 ) ||
				l0 < 0.85f || l0 > 1.15f || l1 < 0.85f || l1 > 1.15f || l2 < 0.85f || l2 > 1.15f )
				return false;

			float dot01 = MathF.Abs( r0x * r1x + r0y * r1y + r0z * r1z );
			float dot02 = MathF.Abs( r0x * r2x + r0y * r2y + r0z * r2z );
			return dot01 < 0.08f && dot02 < 0.08f;
		}

		var transforms = new Matrix4x4?[partCount];
		int filled = 0;

		for ( int p = hkStart; p + 8 <= hkEnd; p += 4 )
		{
			uint cnt = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian( span.Slice( p, 4 ) );
			if ( cnt == 0 || cnt > partCount ) continue;
			uint flags = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian( span.Slice( p + 4, 4 ) );
			if ( flags != (0x80000000u | cnt) ) continue;

			int matOff = p + 0x4C;
			if ( matOff + (long)cnt * 0x80 > hkEnd ) continue;
			if ( !LooksLikeInstance( span, matOff, partCount ) ) continue;
			if ( cnt > 1 && !LooksLikeInstance( span, matOff + 0x80, partCount ) ) continue;
			if ( cnt > 2 && !LooksLikeInstance( span, matOff + ((int)cnt - 1) * 0x80, partCount ) ) continue;

			for ( int i = 0; i < (int)cnt; i++ )
			{
				int o = matOff + i * 0x80;
				if ( !LooksLikeInstance( span, o, partCount ) ) continue;
				ushort partIdx = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian( span.Slice( o + 0x54, 2 ) );
				if ( transforms[partIdx].HasValue ) continue;

				var right = new Vector3(
					System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( span.Slice( o, 4 ) ),
					System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( span.Slice( o + 4, 4 ) ),
					System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( span.Slice( o + 8, 4 ) ) );
				var up = new Vector3(
					System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( span.Slice( o + 16, 4 ) ),
					System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( span.Slice( o + 20, 4 ) ),
					System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( span.Slice( o + 24, 4 ) ) );
				var forward = new Vector3(
					System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( span.Slice( o + 32, 4 ) ),
					System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( span.Slice( o + 36, 4 ) ),
					System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( span.Slice( o + 40, 4 ) ) );
				var trans = new Vector3(
					System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( span.Slice( o + 48, 4 ) ),
					System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( span.Slice( o + 52, 4 ) ),
					System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( span.Slice( o + 56, 4 ) ) );
				float sx = System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( span.Slice( o + 64, 4 ) );
				float sy = System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( span.Slice( o + 68, 4 ) );
				float sz = System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian( span.Slice( o + 72, 4 ) );
				if ( float.IsFinite( sx ) && MathF.Abs( sx ) > 0.001f && MathF.Abs( sx ) < 1000f ) right *= sx;
				if ( float.IsFinite( sy ) && MathF.Abs( sy ) > 0.001f && MathF.Abs( sy ) < 1000f ) up *= sy;
				if ( float.IsFinite( sz ) && MathF.Abs( sz ) > 0.001f && MathF.Abs( sz ) < 1000f ) forward *= sz;

				transforms[partIdx] = Space.FromLinearTransform( right, up, forward, trans );
				filled++;
			}

			// Jump past the instance array we just consumed
			p = matOff + (int)cnt * 0x80 - 4;
			if ( filled >= partCount ) break;
		}

		return filled > 0 ? transforms : null;
	}

	void CollectClassicLights( string prefix, Func<string, bool> sublevelFilter, ParsedLevel result )
	{
		foreach ( var ebx in data.AllEbx() )
		{
			var n = ebx.Name;
			if ( !n.StartsWith( prefix, StringComparison.OrdinalIgnoreCase ) ) continue;
			if ( n.Contains( "networkregistry" ) || n.Contains( "meshvariation" ) || n.Contains( "visualenvironments" ) ||
				n.Contains( "colorcubes" ) || n.Contains( "baubledestruction" ) || n.Contains( "postraid" ) || n.Contains( "cityalert" ) )
				continue;
			if ( !n.Contains( "lighting", StringComparison.OrdinalIgnoreCase ) &&
				!n.Contains( "/trainstation", StringComparison.OrdinalIgnoreCase ) &&
				!n.Contains( "/benefactor", StringComparison.OrdinalIgnoreCase ) )
				continue;
			if ( sublevelFilter is not null && !n.Contains( "/lighting/", StringComparison.OrdinalIgnoreCase ) && !sublevelFilter( n ) )
				continue;

			var doc = LoadClassicDoc( n );
			if ( doc is null ) continue;

			foreach ( var inst in doc.Instances )
			{
				var tn = inst.TypeName;
				if ( tn is null || inst.Object is null ) continue;
				bool isSphere = tn.Equals( "PbrSphereLightEntityData", StringComparison.OrdinalIgnoreCase );
				bool isSpot = tn.Equals( "PbrSpotLightEntityData", StringComparison.OrdinalIgnoreCase );
				bool isRect = tn.Equals( "PbrRectangularLightEntityData", StringComparison.OrdinalIgnoreCase );
				if ( !isSphere && !isSpot && !isRect ) continue;

				var obj = inst.Object;
				if ( !obj.GetBool( "AffectDiffuse", true ) ) continue;
				float rawIntensity = obj.GetFloat( "Intensity", 0f );
				if ( !float.IsFinite( rawIntensity ) || rawIntensity <= 1f ) continue;

				var m = obj.GetLinearTransform( "Transform" );
				if ( !m.TryDecompose( out var tf ) ) continue;
				if ( !float.IsFinite( tf.Position.x ) || !float.IsFinite( tf.Position.y ) || !float.IsFinite( tf.Position.z ) ) continue;
				if ( tf.Position.Length < 1f || tf.Position.Length > 2_000_000f ) continue;

				var colVec = obj.GetVec3( "Color", new Vector3( 1f, 1f, 1f ) );
				float maxC = MathF.Max( colVec.x, MathF.Max( colVec.y, colVec.z ) );
				if ( maxC <= 0.01f ) continue;
				var col = new Color( Math.Clamp( colVec.x / maxC, 0f, 1f ), Math.Clamp( colVec.y / maxC, 0f, 1f ), Math.Clamp( colVec.z / maxC, 0f, 1f ), 1f );

				float attenMeters = obj.GetFloat( "AttenuationRadius", 10f );
				float radius = Math.Clamp( attenMeters * 39.3701f, 120f, 2000f );
				// Convert Frostbite lumens (~1500 lm typical fixture) into calibrated s&box light strength
				float intensity = Math.Clamp( MathF.Sqrt( rawIntensity / 1500f ) * 0.85f, 0.18f, 2.8f );
				var forward = (tf.Rotation.Forward).Normal;
				float coneInner = Math.Clamp( obj.GetFloat( "ConeInnerAngle", 25f ), 5f, 80f );
				float coneOuter = Math.Clamp( obj.GetFloat( "ConeOuterAngle", 48f ), coneInner + 5f, 85f );

				result.Lights.Add( new LevelLightData( tf.Position, forward, col, radius, intensity, isSpot, coneInner, coneOuter ) );
			}
		}
	}

	static Matrix4x4 ReadClassicLinearTransform( EbxObject obj )
	{
		var right = obj.GetVec3( "right", new Vector3( 1, 0, 0 ) );
		var up = obj.GetVec3( "up", new Vector3( 0, 1, 0 ) );
		var forward = obj.GetVec3( "forward", new Vector3( 0, 0, 1 ) );
		var trans = obj.GetVec3( "trans", Vector3.Zero );
		return Space.FromLinearTransform( right, up, forward, trans );
	}
}
