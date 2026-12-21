using System.Numerics;
using System.Text;

namespace Frostbite;

internal readonly record struct LevelMeshPlacement( string MeshName, Matrix4x4 WorldMatrix, bool CastShadows = true );
internal readonly record struct LevelLightData( Vector3 Position, Color Color, float Radius, float Intensity );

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
	// Verified Skate Frostbite TypeGuids
	static readonly Guid TypeSubWorldRef = new( "53a303b0-6696-5565-b274-3a25591f19b5" );
	static readonly Guid TypeLayerOrObjRef1 = new( "6d5d7882-eae8-e376-8c51-b80ca952f61d" );
	static readonly Guid TypeLayerOrObjRef2 = new( "bcd73e17-e986-6503-1977-705246a347c3" );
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
				n.Contains( "meshvariation" ) || n.Contains( "staticmodelgroup.physics" ) || n.Contains( "lighting_" ) ||
				n.Contains( "_tod_" ) || n.Contains( "tod_" ) )
				continue;
			if ( sublevelFilter is not null && !sublevelFilter( n ) ) continue;

			// Prioritize root, wp_*, and *_sublevel files (the actual world-partition geometry cells)
			if ( n.EndsWith( "_sublevel" ) || n.Contains( "/wp_" ) || n.Count( c => c == '/' ) == 3 )
				levelEbxNames.Add( n );
		}

		// Crawl every matching sublevel & recursively follow subworld/blueprint references
		foreach ( var name in levelEbxNames )
		{
			CrawlDocument( name, Matrix4x4.Identity, result, visitedEbx, seenPhysics, depth: 0 );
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
		return result;
	}

	void CrawlDocument( string ebxName, Matrix4x4 parentMatrix, ParsedLevel result,
		HashSet<string> visited, HashSet<string> seenPhysics, int depth )
	{
		if ( depth > 6 ) return;
		var visitKey = depth == 0 ? ebxName : $"{ebxName}@{parentMatrix.M41:F1},{parentMatrix.M42:F1},{parentMatrix.M43:F1}";
		if ( !visited.Add( visitKey ) ) return;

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
				if ( doc.TryReadImport( memberOff + 0x28, out var meshImp ) &&
					ebxGuidToName.TryGetValue( meshImp.FileGuid, out var mName ) )
				{
					meshName = mName;
				}
				else if ( doc.TryReadImport( memberOff + 0x50, out var bpImp ) &&
					ebxGuidToName.TryGetValue( bpImp.FileGuid, out var bpName ) )
				{
					meshName = ResolveBlueprintToMesh( bpName );
				}

				if ( string.IsNullOrEmpty( meshName ) || data.FindResource( meshName ) is null ) continue;

				// Read InstanceTransforms array at +0x80 (64-byte Frostbite LinearTransform entries)
				if ( doc.TryReadArray( memberOff + 0x80, out var tfArr ) && tfArr.Count > 0 && tfArr.ElementTypeGuid == TypeLinearTransform )
				{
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
		}

		// B. Walk instances inside this document
		foreach ( var inst in doc.Instances )
		{
			if ( inst.TypeGuid == TypeSubWorldRef )
			{
				var bundleName = doc.TryReadString( inst.Offset + 0xC8 )?.ToLowerInvariant();
				if ( string.IsNullOrEmpty( bundleName ) || bundleName.Contains( "_debug_" ) || bundleName.Contains( "autotest" ) ||
					bundleName.Contains( "lighting_" ) || bundleName.Contains( "activitypresentation" ) )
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
				if ( doc.TryReadImport( inst.Offset + 0xD8, out var meshImp ) &&
					ebxGuidToName.TryGetValue( meshImp.FileGuid, out var meshName ) &&
					data.FindResource( meshName ) is not null )
				{
					var local = doc.ReadLinearTransformSbox( inst.Offset + 0x20 );
					var world = parentMatrix == Matrix4x4.Identity ? local : local * parentMatrix;
					result.Placements.Add( new LevelMeshPlacement( meshName, world ) );
				}
			}
			else if ( inst.TypeGuid == TypeLayerOrObjRef1 || inst.TypeGuid == TypeLayerOrObjRef2 )
			{
				if ( !doc.TryReadImport( inst.Offset + 0x70, out var bpImp ) ) continue;
				if ( !ebxGuidToName.TryGetValue( bpImp.FileGuid, out var bpName ) ) continue;
				if ( bpName.Contains( "_debug_" ) || bpName.Contains( "autotest" ) || bpName.Contains( "lighting_" ) )
					continue;

				var local = doc.ReadLinearTransformSbox( inst.Offset + 0x20 );
				var world = parentMatrix == Matrix4x4.Identity ? local : local * parentMatrix;

				var directMesh = ResolveBlueprintToMesh( bpName );
				if ( !string.IsNullOrEmpty( directMesh ) )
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

	string ResolveBlueprintToMesh( string bpName )
	{
		if ( string.IsNullOrEmpty( bpName ) ) return null;
		if ( blueprintToMesh.TryGetValue( bpName, out var cached ) ) return cached;

		// Fast path: if "<bpName>_mesh" already exists as a MeshSet resource, return it directly!
		var guess = bpName + "_mesh";
		if ( data.FindResource( guess ) is { ResourceType: MeshSetResource.ResourceTypeHash } )
			return blueprintToMesh[bpName] = guess;

		// Otherwise inspect the ObjectBlueprint EBX for a StaticModelEntityData's Mesh import at +0xD8
		var doc = LoadDoc( bpName );
		if ( doc is not null )
		{
			foreach ( var inst in doc.Instances )
			{
				if ( inst.TypeGuid == TypeStaticModelEntity &&
					doc.TryReadImport( inst.Offset + 0xD8, out var meshImp ) &&
					ebxGuidToName.TryGetValue( meshImp.FileGuid, out var meshName ) &&
					data.FindResource( meshName ) is { ResourceType: MeshSetResource.ResourceTypeHash } )
				{
					return blueprintToMesh[bpName] = meshName;
				}
			}
		}

		return blueprintToMesh[bpName] = null;
	}
}
