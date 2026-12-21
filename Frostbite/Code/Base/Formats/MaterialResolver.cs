using System.Buffers.Binary;
using System.Text;

namespace Frostbite;

internal enum FrostbiteTextureRole
{
	Unknown,
	Albedo,
	Normal,
	Mask,
	Opacity,
	Emissive,
	Occlusion,
	Ignore
}

internal sealed class ResolvedMaterialData
{
	public ulong Key;
	public string Name;
	public string AlbedoTexture;
	public string NormalTexture;
	public string MaskTexture;
	public string OpacityTexture;
	public string EmissiveTexture;
	public string OcclusionTexture;
	public Color MainColor = Color.White;
	public float Roughness = 0.5f;
	public float Metalness = 0.0f;
	public bool AlphaTest;
	public bool Translucent;
	public bool TwoSided;
	public Vector2 UvScale = Vector2.One;
}

/// <summary>Parses Frostbite ShaderBlockDepot resources (0x73312045) and resolves material keys to textures and scalars.</summary>
internal sealed class MaterialResolver
{
	public const uint ShaderBlockDepotResourceType = 0x73312045;
	const uint DepotVersion = 0x01190003;

	// Frostbite compiled parameter type hashes across Skate builds
	const uint TextureParameterTypeLegacy = 0x14C5FC30;
	const uint TextureParameterTypeCurrent = 0x884EB7E9;

	const uint FloatParameterTypeLegacy = 0x2BB65C2D;
	const uint FloatParameterTypeCurrent = 0x226C07BA;
	const uint Vector2ParameterType = 0x2A36E9D5;
	const uint Vector3ParameterType = 0x885EFF59;
	const uint Vector4ParameterType = 0x7F999829;

	const ulong AverageAlbedoHash = 0xFD3D7B2C922F3A8Aul;
	const ulong AverageSmoothnessHash = 0xC12DD8BE6B17463Aul;
	const ulong AverageMetalnessHash = 0xF6B3B4A0183ED809ul;

	readonly FrostbiteData data;
	readonly string mountIdent;
	readonly Dictionary<Guid, string> guidToEbxName = [];
	readonly Dictionary<int, List<NativeAsset>> bundleDepots = [];
	readonly Dictionary<ulong, ResolvedMaterialData> materialCache = [];
	readonly HashSet<int> parsedDepots = [];
	readonly Dictionary<ulong, (Guid[] TexturePartitions, Vector3? AvgAlbedo, float? AvgSmoothness, float? AvgMetalness, Vector2? UvScale)> rawBlocks = [];
	bool builtEbxGuidIndex;

	public MaterialResolver( FrostbiteData data, string mountIdent )
	{
		this.data = data;
		this.mountIdent = mountIdent;
		foreach ( var depot in data.AllResourcesOfType( ShaderBlockDepotResourceType ) )
		{
			foreach ( int bundleIdx in depot.Bundles )
			{
				if ( !bundleDepots.TryGetValue( bundleIdx, out var list ) )
					bundleDepots[bundleIdx] = list = [];
				list.Add( depot );
			}
		}
	}

	public void RegisterEbxGuid( Guid fileGuid, string ebxName )
	{
		if ( fileGuid != Guid.Empty && !string.IsNullOrEmpty( ebxName ) )
			guidToEbxName[fileGuid] = ebxName;
	}

	public string ResolveTextureNameByGuid( Guid fileGuid )
	{
		if ( fileGuid == Guid.Empty ) return null;
		EnsureTextureGuidIndex();
		return guidToEbxName.GetValueOrDefault( fileGuid );
	}

	void EnsureTextureGuidIndex()
	{
		if ( builtEbxGuidIndex ) return;
		builtEbxGuidIndex = true;

		var cacheKey = $"frostbite:{mountIdent}:texguids:v1:head={data.Layout.Head}";
		try
		{
			if ( FileSystem.Cache.TryGet( cacheKey, out var cachedBytes ) )
			{
				using var ms = new MemoryStream( cachedBytes, writable: false );
				using var reader = new BinaryReader( ms, Encoding.UTF8 );
				int count = reader.ReadInt32();
				if ( count > 0 )
				{
					guidToEbxName.EnsureCapacity( count );
					for ( int i = 0; i < count; i++ )
					{
						var g = new Guid( reader.ReadBytes( 16 ) );
						var n = reader.ReadString();
						guidToEbxName[g] = n;
					}
					return;
				}
			}
		}
		catch { }

		foreach ( var texRes in data.AllResourcesOfType( TextureResource.ResourceTypeHash ) )
		{
			var ebx = data.FindEbx( texRes.Name );
			if ( ebx is null ) continue;
			try
			{
				var bytes = data.ReadAsset( ebx );
				var id = EbxDocument.ReadRootIdentity( bytes );
				if ( id.FileGuid != Guid.Empty )
					guidToEbxName[id.FileGuid] = texRes.Name;
			}
			catch { }
		}

		try
		{
			using var ms = new MemoryStream( guidToEbxName.Count * 64 );
			using var writer = new BinaryWriter( ms, Encoding.UTF8 );
			writer.Write( guidToEbxName.Count );
			foreach ( var (g, n) in guidToEbxName )
			{
				writer.Write( g.ToByteArray() );
				writer.Write( n );
			}
			FileSystem.Cache.Set( cacheKey, ms.ToArray() );
		}
		catch { }
	}

	public ResolvedMaterialData Resolve( NativeAsset meshResource, ulong materialKey, string sectionName, EbxDocument meshEbx = null )
	{
		if ( materialKey != 0 && materialCache.TryGetValue( materialKey, out var cached ) )
			return cached;

		// 1. Parse ShaderBlockDepots in the mesh's containing bundles
		if ( materialKey != 0 && !rawBlocks.ContainsKey( materialKey ) && meshResource is not null )
		{
			foreach ( int bundleIdx in meshResource.Bundles )
			{
				if ( !bundleDepots.TryGetValue( bundleIdx, out var depots ) ) continue;
				foreach ( var depot in depots )
				{
					int depotId = depot.GetHashCode();
					if ( !parsedDepots.Add( depotId ) ) continue;
					try { ParseDepot( depot ); } catch { }
				}
				if ( rawBlocks.ContainsKey( materialKey ) ) break;
			}
		}

		var resolved = new ResolvedMaterialData
		{
			Key = materialKey,
			Name = !string.IsNullOrEmpty( sectionName ) ? sectionName : $"mat_{materialKey:X16}"
		};

		var hint = (meshResource?.Name ?? "") + " " + (sectionName ?? "");

		// 2. Apply compiled shader depot bindings if found
		if ( materialKey != 0 && rawBlocks.TryGetValue( materialKey, out var block ) )
		{
			if ( block.TexturePartitions.Length > 0 )
			{
				EnsureTextureGuidIndex();
				var resolvedNames = new List<string>( block.TexturePartitions.Length );
				foreach ( var partitionGuid in block.TexturePartitions )
				{
					if ( guidToEbxName.TryGetValue( partitionGuid, out var texName ) )
						resolvedNames.Add( texName );
				}
				AssignBestTextures( resolved, resolvedNames, hint );
			}

			if ( block.AvgAlbedo is { } alb && resolved.AlbedoTexture is null )
			{
				resolved.MainColor = new Color( Math.Clamp( alb.x, 0f, 1f ), Math.Clamp( alb.y, 0f, 1f ), Math.Clamp( alb.z, 0f, 1f ), 1f );
			}
			if ( block.AvgSmoothness is { } smooth )
				resolved.Roughness = Math.Clamp( 1f - smooth, 0.04f, 1f );
			if ( block.AvgMetalness is { } metal )
				resolved.Metalness = Math.Clamp( metal, 0f, 1f );
			if ( block.UvScale is { } uv )
				resolved.UvScale = uv;
		}

		// 3. Fallback: inspect MeshAsset EBX Materials array if still missing albedo
		if ( resolved.AlbedoTexture is null && meshEbx is not null )
		{
			TryResolveFromMeshEbx( resolved, meshEbx, sectionName );
		}

		// 4. Heuristic flags & fallback surfaces for procedural/virtual-texture/water shaders
		var matLower = (resolved.Name + " " + (resolved.AlbedoTexture ?? "")).ToLowerInvariant();
		bool isWater = matLower.Contains( "water" ) || matLower.Contains( "ocean" ) || matLower.Contains( "river" ) ||
			matLower.Contains( "lake" ) || matLower.Contains( "poolwater" );

		if ( isWater && resolved.AlbedoTexture is null )
		{
			resolved.MainColor = new Color( 0.08f, 0.28f, 0.39f, 1.0f );
			resolved.Roughness = 0.08f;
			resolved.Metalness = 0.05f;
		}
		else if ( resolved.AlbedoTexture is null && matLower.Contains( "terrainmesh_fetchvirtualtexture" ) )
		{
			TryAssignVirtualTerrainFallback( resolved, matLower );
		}
		else if ( resolved.AlbedoTexture is null && resolved.MainColor == Color.White && matLower.Contains( "vista" ) )
		{
			resolved.MainColor = new Color( 0.62f, 0.65f, 0.68f, 1.0f );
			resolved.Roughness = 0.85f;
		}
		else if ( resolved.AlbedoTexture is null && resolved.MainColor == Color.White && matLower.Contains( "hair" ) )
		{
			resolved.MainColor = new Color( 0.16f, 0.11f, 0.08f, 1.0f );
			resolved.Roughness = 0.65f;
		}

		// Discard placeholder/overlay opacity masks (e.g. neutral_noopacity_osk, deck_gen_graphic_default_osk)
		// that are all-black and would wrongly alpha-discard solid clothing, shoes, trucks, and decks!
		if ( resolved.OpacityTexture is not null )
		{
			var opLower = resolved.OpacityTexture.ToLowerInvariant();
			if ( opLower.Contains( "noopacity" ) || opLower.Contains( "neutral_" ) || opLower.Contains( "default_" ) ||
				opLower.Contains( "grip" ) || opLower.Contains( "graphic" ) || opLower.Contains( "wear" ) ||
				opLower.Contains( "dirt" ) || opLower.Contains( "grime" ) )
			{
				resolved.OpacityTexture = null;
			}
		}

		// Only enable AlphaTest when an opacity texture exists or the albedo texture itself carries alpha (_ca/_co)
		// or it is a true cutout material (foliage/chainlink/hair — never solid terrain ground/bark/wood).
		var albName = Path.GetFileName( resolved.AlbedoTexture ?? "" ).ToLowerInvariant();
		bool albedoHasAlpha = albName.EndsWith( "_ca" ) || albName.EndsWith( "_co" ) || albName.EndsWith( "_alpha" );
		bool isSolidSurface = matLower.Contains( "terrain_" ) || matLower.Contains( "terrainmesh" ) ||
			matLower.Contains( "bark" ) || matLower.Contains( "trunk" ) || matLower.Contains( "rock" ) ||
			matLower.Contains( "snow" ) || matLower.Contains( "asphalt" ) || matLower.Contains( "concrete" ) ||
			matLower.Contains( "wood" ) || matLower.Contains( "ramp" );

		if ( !isSolidSurface && (resolved.OpacityTexture is not null || albedoHasAlpha ||
			matLower.Contains( "foliage" ) || matLower.Contains( "leaf" ) || matLower.Contains( "leaves" ) ||
			matLower.Contains( "chainlink" ) || matLower.Contains( "hair" ) || matLower.Contains( "cutout" )) )
		{
			resolved.AlphaTest = true;
			resolved.TwoSided = true;
		}
		if ( !isWater && (matLower.Contains( "glass" ) || matLower.Contains( "transparent" )) )
		{
			resolved.Translucent = true;
		}

		if ( materialKey != 0 )
			materialCache[materialKey] = resolved;
		return resolved;
	}

	void TryResolveFromMeshEbx( ResolvedMaterialData resolved, EbxDocument meshEbx, string sectionName )
	{
		var root = meshEbx.Root?.Object;
		if ( root?.GetArray( "Materials" ) is not { } materials ) return;

		foreach ( var matPtrObj in materials )
		{
			if ( matPtrObj is not EbxPointerRef ptr ) continue;
			var matInst = meshEbx.ResolveInternal( ptr );
			var matObj = matInst?.Object;
			if ( matObj is null ) continue;

			var matName = matObj.GetString( "Name" );
			if ( !string.IsNullOrEmpty( sectionName ) && !string.IsNullOrEmpty( matName ) &&
				!matName.Equals( sectionName, StringComparison.OrdinalIgnoreCase ) && materials.Count > 1 )
				continue;

			var shader = matObj.GetObject( "Shader" );
			var texParams = shader?.GetArray( "TextureParameters" );
			if ( texParams is null ) continue;

			EnsureTextureGuidIndex();
			foreach ( var tpObj in texParams.OfType<EbxObject>() )
			{
				var paramName = tpObj.GetString( "ParameterName" ) ?? "";
				var valPtr = tpObj.GetPointer( "Value" );
				if ( valPtr is not { IsExternal: true } ext ) continue;
				if ( meshEbx.ResolveImport( ext ) is not { } importRef ) continue;
				if ( !guidToEbxName.TryGetValue( importRef.FileGuid, out var texName ) ) continue;

				var role = ClassifyTextureRole( texName, paramName );
				AssignSingleTexture( resolved, role, texName );
			}
			if ( resolved.AlbedoTexture is not null ) break;
		}
	}

	void ParseDepot( NativeAsset depot )
	{
		if ( depot.ResourceMeta is null || depot.ResourceMeta.Length < 16 ) return;
		var meta = depot.ResourceMeta.AsSpan();
		uint payloadSize = BinaryPrimitives.ReadUInt32LittleEndian( meta.Slice( 0, 4 ) );
		uint version = BinaryPrimitives.ReadUInt32LittleEndian( meta.Slice( 8, 4 ) );
		uint rowCount = BinaryPrimitives.ReadUInt32LittleEndian( meta.Slice( 12, 4 ) );
		if ( version != DepotVersion || rowCount == 0 || rowCount > 16384 ) return;

		var bytes = data.ReadAsset( depot );
		if ( bytes.Length < payloadSize || payloadSize < 16 + rowCount * 16 ) return;

		var span = bytes.AsSpan( 0, (int)payloadSize );
		var parsedBlocks = new Dictionary<int, (Guid[], Vector3?, float?, float?, Vector2?)>();

		for ( uint row = 0; row < rowCount; row++ )
		{
			int table = 16 + (int)row * 16;
			ulong key = BinaryPrimitives.ReadUInt64LittleEndian( span.Slice( table, 8 ) );
			ulong headU64 = BinaryPrimitives.ReadUInt64LittleEndian( span.Slice( table + 8, 8 ) );
			if ( key == 0 || headU64 + 24 > payloadSize ) continue;

			int head = (int)headU64;
			if ( !parsedBlocks.TryGetValue( head, out var parsed ) )
			{
				ulong startU64 = BinaryPrimitives.ReadUInt64LittleEndian( span.Slice( head, 8 ) );
				ulong sizeU64 = BinaryPrimitives.ReadUInt64LittleEndian( span.Slice( head + 16, 8 ) );
				if ( startU64 + sizeU64 > (ulong)head || sizeU64 < 4 ) continue;
				parsed = ParseParameterBlock( span.Slice( (int)startU64, (int)sizeU64 ) );
				parsedBlocks[head] = parsed;
			}
			rawBlocks.TryAdd( key, parsed );
		}
	}

	static (Guid[], Vector3?, float?, float?, Vector2?) ParseParameterBlock( ReadOnlySpan<byte> block )
	{
		uint count = BinaryPrimitives.ReadUInt32LittleEndian( block.Slice( 0, 4 ) );
		if ( count > 2048 ) return ([], null, null, null, null);

		var textures = new List<Guid>();
		Vector3? avgAlbedo = null;
		float? avgSmoothness = null;
		float? avgMetalness = null;
		Vector2? uvScale = null;

		int cursor = 4;
		for ( uint i = 0; i < count && cursor + 16 <= block.Length; i++ )
		{
			ulong hash = BinaryPrimitives.ReadUInt64LittleEndian( block.Slice( cursor, 8 ) );
			uint type = BinaryPrimitives.ReadUInt32LittleEndian( block.Slice( cursor + 8, 4 ) );
			ushort flags = BinaryPrimitives.ReadUInt16LittleEndian( block.Slice( cursor + 12, 2 ) );
			cursor += 16;

			if ( type is (TextureParameterTypeLegacy or TextureParameterTypeCurrent) )
			{
				if ( cursor + 33 > block.Length ) break;
				if ( block[cursor] == 1 )
				{
					var fileGuid = new Guid( block.Slice( cursor + 17, 16 ) );
					if ( fileGuid != Guid.Empty ) textures.Add( fileGuid );
				}
				cursor += 33;
				continue;
			}

			int width = type switch
			{
				0x566E2DD0 => 1,
				FloatParameterTypeLegacy or FloatParameterTypeCurrent or 0xA5EB701D or 0x36ED3444 or 0x8E4A817E or 0x7826E998 or 0x57F970CA => 4,
				Vector2ParameterType => 8,
				Vector3ParameterType => 12,
				Vector4ParameterType => 16,
				_ => 0
			};
			if ( width == 0 || cursor + 4 > block.Length ) break;

			uint elements = BinaryPrimitives.ReadUInt32LittleEndian( block.Slice( cursor, 4 ) );
			cursor += 4;
			int byteLen = (int)elements * width;
			if ( elements > 0x7FFF || cursor + byteLen > block.Length ) break;

			if ( elements == 1 )
			{
				if ( hash == AverageAlbedoHash && type is (Vector3ParameterType or Vector4ParameterType) )
				{
					avgAlbedo = new Vector3(
						BinaryPrimitives.ReadSingleLittleEndian( block.Slice( cursor, 4 ) ),
						BinaryPrimitives.ReadSingleLittleEndian( block.Slice( cursor + 4, 4 ) ),
						BinaryPrimitives.ReadSingleLittleEndian( block.Slice( cursor + 8, 4 ) ) );
				}
				else if ( hash == AverageSmoothnessHash && type is (FloatParameterTypeLegacy or FloatParameterTypeCurrent) )
				{
					avgSmoothness = BinaryPrimitives.ReadSingleLittleEndian( block.Slice( cursor, 4 ) );
				}
				else if ( hash == AverageMetalnessHash && type is (FloatParameterTypeLegacy or FloatParameterTypeCurrent) )
				{
					avgMetalness = BinaryPrimitives.ReadSingleLittleEndian( block.Slice( cursor, 4 ) );
				}
			}

			cursor += byteLen;
		}

		return (textures.ToArray(), avgAlbedo, avgSmoothness, avgMetalness, uvScale);
	}

	static void AssignBestTextures( ResolvedMaterialData mat, List<string> textures, string hint )
	{
		var hintTokens = hint.ToLowerInvariant().Split( ['/', '_', '-', ' ', '.'], StringSplitOptions.RemoveEmptyEntries )
			.Where( t => t.Length >= 3 && t is not ("world" or "mesh" or "models" or "props" or "common" or "generic" or "textures" or "materials") )
			.ToHashSet();

		int Score( string tex )
		{
			var l = tex.ToLowerInvariant();
			int score = 0;
			// Penalize generic / placeholder / overlay / detail / noise / LUT textures
			if ( l.Contains( "default" ) || l.Contains( "blank" ) || l.Contains( "dummy" ) || l.Contains( "placeholder" ) ) score -= 100;
			if ( l.Contains( "white" ) || l.Contains( "black" ) || l.Contains( "grey" ) || l.Contains( "gray" ) || l.Contains( "flat" ) ) score -= 60;
			if ( l.Contains( "noise" ) || l.Contains( "grunge" ) || l.Contains( "dirt" ) || l.Contains( "wear" ) || l.Contains( "scuff" ) || l.Contains( "stain" ) || l.Contains( "detail" ) || l.Contains( "lut" ) || l.Contains( "overlay" ) || l.Contains( "weathering" ) || l.Contains( "macro" ) || l.Contains( "micro" ) ) score -= 40;
			if ( l.Contains( "common/textures/" ) || l.Contains( "_systems/" ) ) score -= 30;

			// Reward matching tokens from the mesh/section name
			foreach ( var tok in hintTokens )
				if ( l.Contains( tok ) ) score += 25;

			return score;
		}

		var byRole = new Dictionary<FrostbiteTextureRole, List<(string Tex, int Score)>>();
		foreach ( var tex in textures )
		{
			var role = ClassifyTextureRole( tex, string.Empty );
			if ( !byRole.TryGetValue( role, out var list ) )
				byRole[role] = list = [];
			list.Add( (tex, Score( tex )) );
		}

		string Best( FrostbiteTextureRole role ) =>
			byRole.TryGetValue( role, out var list ) && list.Count > 0
				? list.OrderByDescending( x => x.Score ).First().Tex
				: null;

		mat.AlbedoTexture ??= Best( FrostbiteTextureRole.Albedo );
		mat.NormalTexture ??= Best( FrostbiteTextureRole.Normal );
		mat.MaskTexture ??= Best( FrostbiteTextureRole.Mask );
		mat.OpacityTexture ??= Best( FrostbiteTextureRole.Opacity );
		mat.EmissiveTexture ??= Best( FrostbiteTextureRole.Emissive );
		mat.OcclusionTexture ??= Best( FrostbiteTextureRole.Occlusion );

		// Fallback if no explicit albedo suffix matched (never pick normal/flow/mask/utility textures)
		if ( mat.AlbedoTexture is null && byRole.TryGetValue( FrostbiteTextureRole.Unknown, out var unknowns ) )
		{
			var candidate = unknowns.Where( x => x.Score > -20 ).OrderByDescending( x => x.Score ).FirstOrDefault();
			if ( candidate.Tex is not null ) mat.AlbedoTexture = candidate.Tex;
		}
	}

	void TryAssignVirtualTerrainFallback( ResolvedMaterialData resolved, string lowerName )
	{
		string keyword = null;
		if ( lowerName.Contains( "asphalt" ) || lowerName.Contains( "road" ) ) keyword = "asphalt";
		else if ( lowerName.Contains( "concrete" ) || lowerName.Contains( "sidewalk" ) ) keyword = "concrete";
		else if ( lowerName.Contains( "grass" ) || lowerName.Contains( "turf" ) ) keyword = "terrain_grass_01_2x2m";
		else if ( lowerName.Contains( "dirt" ) || lowerName.Contains( "mud" ) || lowerName.Contains( "soil" ) ) keyword = "terrain_dirt_01_01_2x2m";
		else if ( lowerName.Contains( "sand" ) || lowerName.Contains( "beach" ) ) keyword = "terrain_sand";
		else if ( lowerName.Contains( "snow" ) || lowerName.Contains( "ice" ) ) keyword = "terrain_snow_02_2x2m";
		else if ( lowerName.Contains( "rock" ) || lowerName.Contains( "stone" ) || lowerName.Contains( "cliff" ) ) keyword = "terrain_rock_02_2x2m";
		else if ( lowerName.Contains( "gravel" ) || lowerName.Contains( "pebble" ) ) keyword = "terrain_pebbles_01_2x2m";
		else keyword = "terrain_duff_02_2x2m";

		foreach ( var tex in data.AllResourcesOfType( TextureResource.ResourceTypeHash ) )
		{
			if ( tex.Name.Contains( keyword, StringComparison.OrdinalIgnoreCase ) &&
				tex.Name.EndsWith( "_c", StringComparison.OrdinalIgnoreCase ) &&
				!tex.Name.Contains( "array_", StringComparison.OrdinalIgnoreCase ) )
			{
				resolved.AlbedoTexture = tex.Name;
				var stem = tex.Name[..^2];
				if ( data.FindResource( stem + "_ny" ) is not null ) resolved.NormalTexture ??= stem + "_ny";
				if ( data.FindResource( stem + "_msk" ) is not null ) resolved.MaskTexture ??= stem + "_msk";
				resolved.UvScale = new Vector2( 8f, 8f );
				return;
			}
		}

		// Color fallback if no matching texture found
		resolved.MainColor = keyword switch
		{
			"asphalt" => new Color( 0.24f, 0.25f, 0.27f, 1f ),
			"concrete" => new Color( 0.62f, 0.61f, 0.59f, 1f ),
			_ => new Color( 0.34f, 0.42f, 0.24f, 1f )
		};
	}

	static void AssignSingleTexture( ResolvedMaterialData mat, FrostbiteTextureRole role, string texName )
	{
		switch ( role )
		{
			case FrostbiteTextureRole.Albedo: mat.AlbedoTexture ??= texName; break;
			case FrostbiteTextureRole.Normal: mat.NormalTexture ??= texName; break;
			case FrostbiteTextureRole.Mask: mat.MaskTexture ??= texName; break;
			case FrostbiteTextureRole.Opacity: mat.OpacityTexture ??= texName; break;
			case FrostbiteTextureRole.Emissive: mat.EmissiveTexture ??= texName; break;
			case FrostbiteTextureRole.Occlusion: mat.OcclusionTexture ??= texName; break;
		}
	}

	public static FrostbiteTextureRole ClassifyTextureRole( string texPath, string paramName )
	{
		var p = paramName.ToLowerInvariant();
		if ( p.Contains( "normal" ) || p.Contains( "bump" ) ) return FrostbiteTextureRole.Normal;
		if ( p.Contains( "albedo" ) || p.Contains( "diffuse" ) || p.Contains( "basecolor" ) || p.Contains( "color" ) ) return FrostbiteTextureRole.Albedo;
		if ( p.Contains( "emissive" ) || p.Contains( "emission" ) ) return FrostbiteTextureRole.Emissive;
		if ( p.Contains( "opacity" ) || p.Contains( "alpha" ) ) return FrostbiteTextureRole.Opacity;
		if ( p.Contains( "mask" ) || p.Contains( "smooth" ) || p.Contains( "rough" ) || p.Contains( "metal" ) ) return FrostbiteTextureRole.Mask;
		if ( p.Contains( "occlusion" ) || p.Contains( "_ao" ) ) return FrostbiteTextureRole.Occlusion;

		var name = Path.GetFileName( texPath ).ToLowerInvariant();
		if ( name.StartsWith( "t_fx_flm" ) || name.Contains( "flowmap" ) || name.Contains( "_flm_" ) ||
			name.StartsWith( "mask_" ) || name.EndsWith( "_ta" ) || name.EndsWith( "_vm" ) ||
			name.EndsWith( "_f" ) || name.Contains( "noopacity" ) ||
			name.Contains( "splat" ) || name.Contains( "weight" ) || name.Contains( "height" ) ||
			name.Contains( "lut_" ) || name.EndsWith( "_lut" ) || name.Contains( "foam_tile" ) )
			return FrostbiteTextureRole.Ignore;
		if ( name.EndsWith( "_ny" ) || name.EndsWith( "_n" ) || name.EndsWith( "_nrm" ) || name.EndsWith( "_normal" ) ||
			name.EndsWith( "_nm" ) || name.Contains( "normal" ) || name.Contains( "_ny_" ) || name.Contains( "_nrm_" ) )
			return FrostbiteTextureRole.Normal;
		if ( name.EndsWith( "_c" ) || name.EndsWith( "_cs" ) || name.EndsWith( "_ca" ) || name.EndsWith( "_d" ) ||
			name.EndsWith( "_bc" ) || name.EndsWith( "_alb" ) || name.EndsWith( "_albedo" ) ||
			name.EndsWith( "_diffuse" ) || name.EndsWith( "_color" ) || name.EndsWith( "_basecolor" ) )
			return FrostbiteTextureRole.Albedo;
		if ( name.EndsWith( "_msk" ) || name.EndsWith( "_m" ) || name.EndsWith( "_orm" ) || name.EndsWith( "_arm" ) ||
			name.EndsWith( "_s" ) || name.EndsWith( "_r" ) || name.EndsWith( "_sm" ) || name.EndsWith( "_ms" ) || name.EndsWith( "_mask" ) )
			return FrostbiteTextureRole.Mask;
		if ( name.EndsWith( "_o" ) || name.EndsWith( "_op" ) || name.EndsWith( "_osk" ) || name.EndsWith( "_opacity" ) || name.EndsWith( "_a" ) )
			return FrostbiteTextureRole.Opacity;
		if ( name.EndsWith( "_e" ) || name.EndsWith( "_em" ) || name.EndsWith( "_emissive" ) )
			return FrostbiteTextureRole.Emissive;
		if ( name.EndsWith( "_ao" ) || name.EndsWith( "_occ" ) )
			return FrostbiteTextureRole.Occlusion;

		return FrostbiteTextureRole.Unknown;
	}
}
