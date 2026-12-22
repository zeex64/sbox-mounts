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
	public string WoTexture;
	public string OpacityTexture;
	public string EmissiveTexture;
	public string OcclusionTexture;
	public Color MainColor = Color.White;
	public Vector3 TintColor = Vector3.One;
	public Vector3 EmissiveColor = Vector3.Zero;
	public float Roughness = 0.5f;
	public float Metalness = 0.0f;
	public bool AlphaTest;
	public bool Translucent;
	public bool TwoSided;
	public bool UseFresnelGlass;
	public bool IsFoliage;
	public bool IsTerrainBlend;
	public bool IsInvisible;
	public Vector2 UvScale = Vector2.One;
}

/// <summary>Parses Frostbite ShaderBlockDepot resources (0x73312045) and resolves material keys to textures and scalars.</summary>
internal sealed class MaterialResolver
{
	public const uint ShaderBlockDepotResourceType = 0x73312045;
	const uint DepotVersion = 0x01190003;

	// Frostbite compiled parameter type hashes across Skate & Battlefield 6 builds
	const uint TextureParameterTypeLegacy = 0x14C5FC30;
	const uint TextureParameterTypeCurrent = 0x884EB7E9;
	const uint TextureParameterTypeBf6 = 0xCC84D53D;

	const uint FloatParameterTypeLegacy = 0x2BB65C2D;
	const uint FloatParameterTypeCurrent = 0x226C07BA;
	const uint FloatParameterTypeBf6 = 0x14A0B1C1;
	const uint Vector2ParameterType = 0x2A36E9D5;
	const uint Vector2ParameterTypeSkate = 0x84C0205C;
	const uint Vector2ParameterTypeBf6 = 0x39AB6941;
	const uint Vector3ParameterType = 0x885EFF59;
	const uint Vector3ParameterTypeSkate = 0x2B919982;
	const uint Vector3ParameterTypeBf6 = 0x25F81AF1;
	const uint Vector4ParameterType = 0x7F999829;
	const uint Vector4ParameterTypeSkate = 0x199603A5;
	const uint Vector4ParameterTypeBf6 = 0xDEF2E1A5;

	const ulong AverageAlbedoHash = 0xFD3D7B2C922F3A8Aul;
	const ulong AverageSmoothnessHash = 0xC12DD8BE6B17463Aul;
	const ulong AverageMetalnessHash = 0xF6B3B4A0183ED809ul;

	// Verified Battlefield 6 primary shader slot parameter hashes
	const ulong Bf6PrimaryAlbedoHash = 0xCD30EC9BBA036B02ul;
	const ulong Bf6FoliageAlbedoHash = 0xCD3659329C23DD3Eul;
	const ulong Bf6VistaAlbedoHash = 0xCD2264D63F021496ul;
	const ulong Bf6ArchOverlayAlbedoHash = 0xF4E184358556B8E4ul;
	const ulong Bf6ArchTrimAlbedoHash = 0x6FC7E0EC96518995ul;
	const ulong Bf6ArchWornAlbedoHash = 0x505999615CDF7F63ul;

	const ulong Bf6PrimaryNormalHash1 = 0xA757456D633FAD26ul;
	const ulong Bf6PrimaryNormalHash2 = 0xA9E2853EE0D6C19Aul;
	const ulong Bf6PrimaryNormalHash3 = 0xA742E97B10FEBCF1ul; // _nma fracture/wood normals
	const ulong Bf6FoliageNormalHash = 0xAA6949B8657F14E8ul;  // _nts foliage normals
	const ulong Bf6VistaNormalHash = 0xAA105388D2CD621Bul;    // _nsm vista normals
	const ulong Bf6ArchTrimNormalHash = 0x74354A627FC22BCBul;
	const ulong Bf6ArchWornNormalHash = 0x47EBB9133F030F9Bul;

	const ulong Bf6PrimaryWoHash = 0x9A3C1F19B0E74691ul;
	const ulong Bf6PrimaryAlphaHash = 0xB0E1DE2E7CEDCB76ul;

	// Verified Battlefield 6 0.5-centered base color tint & UV tiling hashes
	const ulong Bf6PropTintHash = 0x107268F51DF5DD0Dul;
	const ulong Bf6ArchBaseTintHash = 0x4328A39D730B7C42ul;
	const ulong Bf6SecondaryTintHash = 0x3CC86AFB49F1C033ul;
	const ulong Bf6GlassTintHash = 0x269E89CE1E6AEC7Bul;
	const ulong Bf6UvScaleHash1 = 0x72E1ED972A88F42Bul;
	const ulong Bf6UvScaleHash2 = 0x9C1B583541BD556Ful;

	// Verified Skate primary shader slot parameter hashes (world props, buildkit, & clothing Texture2DArray)
	const ulong SkatePrimaryAlbedoHash = 0x79A3CBE271E7D310ul;
	const ulong SkatePrimaryNormalHash = 0xAF177B44A5C7B585ul;
	const ulong SkatePrimaryMaskHash = 0x96950E46C7B32030ul;
	const ulong SkateProxyAlbedoHash = 0x0D29A7A8F0821879ul;
	const ulong SkateProxyMaskHash = 0x009F2EFAE680CD58ul;
	const ulong SkateBuildkitAlbedoHash = 0x6F795E616EE8D998ul;
	const ulong SkateBuildkitNormalHash = 0x5D8D707F82DE2BE7ul;
	const ulong SkateBuildkitMaskHash = 0x22CF651E4D82CE3Ful;
	const ulong SkateClothingAlbedoTaHash = 0xAEC98D37B5A8393Aul; // *_c_ta
	const ulong SkateClothingNormalTaHash = 0xA23DF65CFA17C374ul; // *_ny_ta
	const ulong SkateClothingMaskTaHash = 0x72FF6EC6E03A0108ul;   // *_msk_ta

	// Verified Skate 0.5-centered base color tint & procedural color hashes
	const ulong SkatePropTintHash = 0x67979FFDDF390013ul;
	const ulong SkateBuildkitTintHash = 0x7DC12464DE32CD16ul;
	const ulong SkateSecondaryTintHash = 0xB596E732A33E0C28ul;
	const ulong SkateGlassColorHash = 0xE27D9C00AA6E9642ul;
	const ulong SkateEmissiveColorHash1 = 0x34809F78AC060B1Bul;
	const ulong SkateEmissiveColorHash2 = 0xDAA1AFE877856E4Eul;

	// Utility / weathering / overlay / decal / logo / TextureArray slot hashes that should never override base material textures
	static readonly HashSet<ulong> IgnoredTexParamHashes =
	[
		// BF6 weathering / utility / overlays
		0xFC7BC3B275505A74ul, // t_snowsparke_rgb
		0xBBD8068146DBE3A7ul, // t_rainweathering_nm
		0xFE5AF6AC109EF8D6ul, // t_weatheringnoisemask
		0xC1DBF477E8AE94F3ul, // t_white
		0xC50E6776ACEC2C1Ful, // t_snowwindswept_cn
		0x0E237C5C4E9021DAul, // t_grid
		0x18EE3008C18D6A6Aul, // t_noise3d_rgba
		0x8ADDF22A35982BBBul, // t_eas_mossdetail_01_cs (moss weathering overlay)
		0x466B23743E06108Aul, // t_sanddune_csn (sand weathering)
		0x8AA66AC906392B05ul, // t_sandweatheringmask / t_veh_tilingdust_a
		0xAEDA9D0661F7ACDDul, // t_eas_mossdetail_01_nov
		0xDA74BF3C37106938ul, // t_black
		0xE78CE348CCF550BBul, // t_blackbodyramps_01_m
		0x64631D0DBC18EF33ul, // t_blackbodyramps_01_m
		0xC81BD3E269C0A5E9ul, // t_gradation_r
		0x071F6E1CC0EB3E71ul, // t_base_cs placeholder
		0x27429766643B6BB4ul, // t_ruinmask_r
		0xD7630D16B9B819DFul, // ta_destructionvolume_cs (Texture2DArray)
		0xF2B1C43AD2FBD7F7ul, // ta_destructionvolume_nma (Texture2DArray)
		0xD5791A2600EF6E73ul, // ta_propdetailarray (Texture2DArray)
		0x140E0C047DBF66B4ul, // t_generic_overlay_tilebreaker_01_cs / dirt overlay
		0x7E841506CC89D186ul, // container logo overlay
		0x9C727FB98C163593ul, // decal overlay
		0x0B384A7E1E7299CDul, // vehicle/warehouse decal overlay
		0x6A49317B45301CD1ul, // vehicle decal exterior overlay
		0x981F65E0FD541254ul, // vehicle exterior mask rgba
		0x78440E5B26C5628Bul, // t_tilingnoise_01_rgbm
		0xE1C5155DB1AF8762ul, // t_tilingcurlnoise3d_01_d
		0x6B3688A8BBEEFAD6ul, // t_tilingnoises_simplex_01_d
		0xDD4D065D8C5BF308ul, // emittergraphdefaulttexture
		0xA2382FA6102E917Ful, // t_vehiclerain_drops_1k_nm
		0xF4F218AB86C3DB63ul, // t_vehiclerain_streaks
		0x48F5804C40680BC7ul, // t_black
		0xAE933FF44119BF20ul, // t_veh_tilingdust_a

		// Skate clothing brand logo overlays, breakup masks, & FX/UI noises
		0xB1BAFC963046FFB1ul, // logo_*_c overlay (would tile tiny Nike/Vans logo across entire jacket!)
		0xE8CE28F51E52951Ful, // logo_*_osk overlay (would alpha-cutout solid clothing!)
		0xE8EE36D88DDDF7B1ul, // logo_*_ny overlay
		0xFFD4C859179CF082ul, // characterdetail_nk_ta
		0x5E8130F959448D5Eul, // clothing_breakup_rgb_ta
		0x16CE155A3572E945ul, // *_rgb_ta clothing mask
		0x1D347701DFE3CBFFul, // *_void_rgb
		0xC82DF7D5D0747438ul, // texeldetail_worldobject_nk_ta
		0x19BC9B99FCF5FBB6ul, // grime_envelope_03_rgb
		0x93691D00A48537C8ul, // t_fx_angular_noise_soft
		0xA61285BC3B694D03ul, // t_fx_polar_cord_masks_a
		0xDA7A5AD871AF43CCul, // t_fx_vhs_elements
		0x1319DB293BE28F86ul, // t_fx_noise_retrolines
	];

	readonly record struct ParsedBlock(
		(ulong Hash, Guid Partition)[] TextureBindings,
		Vector3? AvgAlbedo,
		float? AvgSmoothness,
		float? AvgMetalness,
		Vector3? BaseTint,
		Vector3? GlassTint,
		Vector3? EmissiveTint,
		Vector2? UvScale );

	readonly record struct ClassicPreset(
		string Name,
		List<(string ParamName, Guid TexGuid)> TexParams,
		List<(string ParamName, Vector4 Value)> VecParams );

	readonly FrostbiteData data;
	readonly string mountIdent;
	readonly bool isBf6;
	readonly List<NativeAsset> allDepots = [];
	readonly Dictionary<Guid, string> guidToEbxName = [];
	readonly Dictionary<int, List<NativeAsset>> bundleDepots = [];
	readonly Dictionary<ulong, ResolvedMaterialData> materialCache = [];
	readonly HashSet<int> parsedDepots = [];
	readonly Dictionary<ulong, ParsedBlock> rawBlocks = [];
	readonly Dictionary<ulong, int> globalKeyToDepotIdx = [];
	readonly Dictionary<string, ResolvedMaterialData> classicMatCache = new( StringComparer.OrdinalIgnoreCase );
	readonly Dictionary<Guid, List<List<(string ParamName, Guid TexGuid)>>> classicMvdByMesh = [];
	readonly Dictionary<Guid, ClassicPreset> classicPresetsByGuid = [];
	bool builtEbxGuidIndex;
	bool builtGlobalDepotIndex;
	bool builtClassicMvdIndex;
	bool builtClassicPresetIndex;
	string levelTerrainAlbedo;
	string levelTerrainNormal;

	public MaterialResolver( FrostbiteData data, string mountIdent )
	{
		this.data = data;
		this.mountIdent = mountIdent;
		isBf6 = mountIdent.Equals( "bf6", StringComparison.OrdinalIgnoreCase );

		foreach ( var depot in data.AllResourcesOfType( ShaderBlockDepotResourceType ) )
		{
			allDepots.Add( depot );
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

	/// <summary>Sets the active level's biome terrain textures so BF6 M_TerrainBlend (t_ter_defaulttexture_cv) meshes match the ground.</summary>
	public void SetLevelTerrainFallback( string albedoTexture, string normalTexture )
	{
		if ( string.Equals( levelTerrainAlbedo, albedoTexture, StringComparison.OrdinalIgnoreCase ) &&
			string.Equals( levelTerrainNormal, normalTexture, StringComparison.OrdinalIgnoreCase ) )
			return;

		levelTerrainAlbedo = albedoTexture;
		levelTerrainNormal = normalTexture;

		// Evict previously cached TerrainBlend materials so the newly loaded map uses its own biome textures
		var toRemove = materialCache.Where( kv => kv.Value.IsTerrainBlend ).Select( kv => kv.Key ).ToList();
		foreach ( var key in toRemove )
			materialCache.Remove( key );
	}

	/// <summary>Pre-parses all ShaderBlockDepot resources belonging to a level/map so placed world props inherit level shader overrides.</summary>
	public void PreloadLevelDepots( string levelPrefix )
	{
		if ( string.IsNullOrEmpty( levelPrefix ) ) return;
		var mapToken = levelPrefix.TrimEnd( '/' );
		int lastSlash = mapToken.LastIndexOf( '/' );
		if ( lastSlash >= 0 ) mapToken = mapToken[(lastSlash + 1)..];
		if ( string.IsNullOrEmpty( mapToken ) ) return;

		foreach ( var depot in allDepots )
		{
			if ( !depot.Name.Contains( mapToken, StringComparison.OrdinalIgnoreCase ) ) continue;
			if ( depot.Name.Contains( "_autotests", StringComparison.OrdinalIgnoreCase ) ) continue;
			int depotId = depot.GetHashCode();
			if ( !parsedDepots.Add( depotId ) ) continue;
			try { ParseDepot( depot ); } catch { }
		}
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

	/// <summary>
	/// Lazily indexes (MaterialKey -> DepotIndex) across all ShaderBlockDepots and caches it to disk.
	/// Guarantees standalone vehicles, weapons, characters, and car doors always find their depot even
	/// when the depot lives in a shared gameplay/level bundle outside the mesh's own Bundles list.
	/// </summary>
	void EnsureGlobalDepotKeyIndex()
	{
		if ( builtGlobalDepotIndex ) return;
		builtGlobalDepotIndex = true;

		var cacheKey = $"frostbite:{mountIdent}:depotkeys:v1:head={data.Layout.Head}:d={allDepots.Count}";
		try
		{
			if ( FileSystem.Cache.TryGet( cacheKey, out var cachedBytes ) && cachedBytes.Length >= 4 )
			{
				using var ms = new MemoryStream( cachedBytes, writable: false );
				using var reader = new BinaryReader( ms );
				int count = reader.ReadInt32();
				if ( count > 0 && cachedBytes.Length >= 4 + count * 12 )
				{
					globalKeyToDepotIdx.EnsureCapacity( count );
					for ( int i = 0; i < count; i++ )
					{
						ulong k = reader.ReadUInt64();
						int idx = reader.ReadInt32();
						if ( (uint)idx < (uint)allDepots.Count )
							globalKeyToDepotIdx[k] = idx;
					}
					return;
				}
			}
		}
		catch { }

		for ( int dIdx = 0; dIdx < allDepots.Count; dIdx++ )
		{
			var depot = allDepots[dIdx];
			if ( depot.ResourceMeta is null || depot.ResourceMeta.Length < 16 ) continue;
			var meta = depot.ResourceMeta.AsSpan();
			uint payloadSize = BinaryPrimitives.ReadUInt32LittleEndian( meta.Slice( 0, 4 ) );
			uint version = BinaryPrimitives.ReadUInt32LittleEndian( meta.Slice( 8, 4 ) );
			uint rowCount = BinaryPrimitives.ReadUInt32LittleEndian( meta.Slice( 12, 4 ) );
			if ( version != DepotVersion || rowCount == 0 || rowCount > 262144 ) continue;

			byte[] bytes;
			try { bytes = data.ReadAsset( depot ); } catch { continue; }
			if ( bytes.Length < payloadSize || payloadSize < 16 + rowCount * 16 ) continue;

			var span = bytes.AsSpan( 0, (int)payloadSize );
			for ( uint row = 0; row < rowCount; row++ )
			{
				ulong key = BinaryPrimitives.ReadUInt64LittleEndian( span.Slice( 16 + (int)row * 16, 8 ) );
				if ( key != 0 ) globalKeyToDepotIdx.TryAdd( key, dIdx );
			}
		}

		try
		{
			using var ms = new MemoryStream( 4 + globalKeyToDepotIdx.Count * 12 );
			using var writer = new BinaryWriter( ms );
			writer.Write( globalKeyToDepotIdx.Count );
			foreach ( var (k, idx) in globalKeyToDepotIdx )
			{
				writer.Write( k );
				writer.Write( idx );
			}
			FileSystem.Cache.Set( cacheKey, ms.ToArray() );
		}
		catch { }
	}

	void EnsureClassicMvdIndex()
	{
		if ( builtClassicMvdIndex ) return;
		builtClassicMvdIndex = true;
		if ( !data.Layout.HasClassicCatalogs ) return;

		var cacheKey = $"frostbite:{mountIdent}:mvd:v1:head={data.Layout.Head}";
		try
		{
			if ( FileSystem.Cache.TryGet( cacheKey, out var cachedBytes ) && cachedBytes.Length >= 4 )
			{
				using var ms = new MemoryStream( cachedBytes, writable: false );
				using var reader = new BinaryReader( ms, Encoding.UTF8 );
				int meshCount = reader.ReadInt32();
				if ( meshCount > 0 )
				{
					classicMvdByMesh.EnsureCapacity( meshCount );
					for ( int i = 0; i < meshCount; i++ )
					{
						var meshGuid = new Guid( reader.ReadBytes( 16 ) );
						int matCount = reader.ReadInt32();
						var mats = new List<List<(string, Guid)>>( matCount );
						for ( int m = 0; m < matCount; m++ )
						{
							int pCount = reader.ReadInt32();
							var ps = new List<(string, Guid)>( pCount );
							for ( int p = 0; p < pCount; p++ )
								ps.Add( (reader.ReadString(), new Guid( reader.ReadBytes( 16 ) )) );
							mats.Add( ps );
						}
						classicMvdByMesh[meshGuid] = mats;
					}
					return;
				}
			}
		}
		catch { }

		foreach ( var ebx in data.AllEbx() )
		{
			if ( !ebx.Name.Contains( "meshvariationdb", StringComparison.OrdinalIgnoreCase ) ) continue;
			EbxDocument doc;
			try { doc = EbxDocument.Read( data.ReadAsset( ebx ) ); } catch { continue; }
			var entries = doc.Root?.Object?.GetArray( "Entries" );
			if ( entries is null ) continue;

			foreach ( var entryObj in entries.OfType<EbxObject>() )
			{
				// Prefer default variation (VariationAssetNameHash == 0) over overrides when both exist
				uint varHash = (uint)entryObj.GetInt( "VariationAssetNameHash" );
				var meshPtr = entryObj.GetPointer( "Mesh" );
				if ( meshPtr is not { IsExternal: true } mp ) continue;
				if ( doc.ResolveImport( mp ) is not { } meshImp || meshImp.FileGuid == Guid.Empty ) continue;
				if ( varHash != 0 && classicMvdByMesh.ContainsKey( meshImp.FileGuid ) ) continue;

				var matsArr = entryObj.GetArray( "Materials" );
				if ( matsArr is null || matsArr.Count == 0 ) continue;

				var matList = new List<List<(string, Guid)>>( matsArr.Count );
				bool anyTex = false;
				foreach ( var mObj in matsArr.OfType<EbxObject>() )
				{
					var tpList = new List<(string, Guid)>();
					if ( mObj.GetArray( "TextureParameters" ) is { } tps )
					{
						foreach ( var tp in tps.OfType<EbxObject>() )
						{
							var pn = tp.GetString( "ParameterName" ) ?? string.Empty;
							var vp = tp.GetPointer( "Value" );
							if ( vp is { IsExternal: true } ext && doc.ResolveImport( ext ) is { } texImp && texImp.FileGuid != Guid.Empty )
							{
								tpList.Add( (pn, texImp.FileGuid) );
								anyTex = true;
							}
						}
					}
					matList.Add( tpList );
				}

				if ( anyTex )
					classicMvdByMesh[meshImp.FileGuid] = matList;
			}
		}

		try
		{
			using var ms = new MemoryStream( Math.Max( 4096, classicMvdByMesh.Count * 128 ) );
			using var writer = new BinaryWriter( ms, Encoding.UTF8 );
			writer.Write( classicMvdByMesh.Count );
			foreach ( var (meshGuid, mats) in classicMvdByMesh )
			{
				writer.Write( meshGuid.ToByteArray() );
				writer.Write( mats.Count );
				foreach ( var ps in mats )
				{
					writer.Write( ps.Count );
					foreach ( var (pn, tg) in ps )
					{
						writer.Write( pn );
						writer.Write( tg.ToByteArray() );
					}
				}
			}
			FileSystem.Cache.Set( cacheKey, ms.ToArray() );
		}
		catch { }
	}

	void EnsureClassicPresetIndex()
	{
		if ( builtClassicPresetIndex ) return;
		builtClassicPresetIndex = true;
		if ( !data.Layout.HasClassicCatalogs ) return;

		var cacheKey = $"frostbite:{mountIdent}:presets:v1:head={data.Layout.Head}";
		try
		{
			if ( FileSystem.Cache.TryGet( cacheKey, out var cachedBytes ) && cachedBytes.Length >= 4 )
			{
				using var ms = new MemoryStream( cachedBytes, writable: false );
				using var reader = new BinaryReader( ms, Encoding.UTF8 );
				int count = reader.ReadInt32();
				if ( count > 0 )
				{
					classicPresetsByGuid.EnsureCapacity( count );
					for ( int i = 0; i < count; i++ )
					{
						var g = new Guid( reader.ReadBytes( 16 ) );
						var name = reader.ReadString();
						int tc = reader.ReadInt32();
						var tps = new List<(string, Guid)>( tc );
						for ( int t = 0; t < tc; t++ )
						{
							var pn = reader.ReadString();
							var tg = new Guid( reader.ReadBytes( 16 ) );
							tps.Add( (pn, tg) );
						}
						int vc = reader.ReadInt32();
						var vps = new List<(string, Vector4)>( vc );
						for ( int v = 0; v < vc; v++ )
						{
							var pn = reader.ReadString();
							float x = reader.ReadSingle(), y = reader.ReadSingle(), z = reader.ReadSingle(), w = reader.ReadSingle();
							vps.Add( (pn, new Vector4( x, y, z, w )) );
						}
						classicPresetsByGuid[g] = new ClassicPreset( name, tps, vps );
					}
					return;
				}
			}
		}
		catch { }

		foreach ( var ebx in data.AllEbx() )
		{
			var n = ebx.Name;
			if ( n.StartsWith( "levels/", StringComparison.OrdinalIgnoreCase ) ||
				n.StartsWith( "sound/", StringComparison.OrdinalIgnoreCase ) ||
				n.StartsWith( "audio/", StringComparison.OrdinalIgnoreCase ) ||
				n.StartsWith( "animations/", StringComparison.OrdinalIgnoreCase ) ||
				n.StartsWith( "ui/", StringComparison.OrdinalIgnoreCase ) ||
				n.StartsWith( "movies/", StringComparison.OrdinalIgnoreCase ) )
				continue;

			// Skip meshes and textures (they share names with Resource entries)
			if ( data.FindResource( n ) is not null ) continue;

			var nl = n.ToLowerInvariant();
			if ( !(nl.Contains( "shader" ) || nl.Contains( "preset" ) || nl.Contains( "/sp_" ) || nl.Contains( "/ssp_" ) ||
				nl.Contains( "/ss_" ) || nl.Contains( "invisible" ) || nl.Contains( "dummy" ) || nl.Contains( "whitebox" ) ||
				nl.Contains( "plastic" ) || nl.Contains( "glass" ) || nl.Contains( "metal" ) || nl.Contains( "decal" ) ||
				nl.Contains( "material" ) || nl.Contains( "emissive" )) )
				continue;

			try
			{
				var doc = EbxDocument.Read( data.ReadAsset( ebx ) );
				if ( doc.FileGuid == Guid.Empty || doc.Root is null ) continue;
				var rootType = doc.Root.TypeName ?? "";
				if ( rootType != "SurfaceShaderPreset" && rootType != "ShaderGraph" ) continue;

				var tps = new List<(string, Guid)>();
				var vps = new List<(string, Vector4)>();

				if ( rootType == "SurfaceShaderPreset" && doc.Root.Object?.GetObject( "ShaderPreset" ) is { } sp )
				{
					if ( sp.GetArray( "TextureParameters" ) is { } texParams )
					{
						foreach ( var tpObj in texParams.OfType<EbxObject>() )
						{
							var pn = tpObj.GetString( "ParameterName" ) ?? "";
							var valPtr = tpObj.GetPointer( "Value" );
							if ( valPtr is not { IsExternal: true } ext ) continue;
							if ( doc.ResolveImport( ext ) is { } imp && imp.FileGuid != Guid.Empty )
								tps.Add( (pn, imp.FileGuid) );
						}
					}
					if ( sp.GetArray( "VectorParameters" ) is { } vecParams )
					{
						foreach ( var vpObj in vecParams.OfType<EbxObject>() )
						{
							var pn = vpObj.GetString( "ParameterName" ) ?? "";
							var v = vpObj.GetVec4( "Value" );
							vps.Add( (pn, v) );
						}
					}
				}

				classicPresetsByGuid[doc.FileGuid] = new ClassicPreset( n, tps, vps );
			}
			catch { }
		}

		try
		{
			using var ms = new MemoryStream( classicPresetsByGuid.Count * 96 );
			using var writer = new BinaryWriter( ms, Encoding.UTF8 );
			writer.Write( classicPresetsByGuid.Count );
			foreach ( var (g, p) in classicPresetsByGuid )
			{
				writer.Write( g.ToByteArray() );
				writer.Write( p.Name ?? "" );
				writer.Write( p.TexParams.Count );
				foreach ( var (pn, tg) in p.TexParams )
				{
					writer.Write( pn );
					writer.Write( tg.ToByteArray() );
				}
				writer.Write( p.VecParams.Count );
				foreach ( var (pn, v) in p.VecParams )
				{
					writer.Write( pn );
					writer.Write( v.x ); writer.Write( v.y ); writer.Write( v.z ); writer.Write( v.w );
				}
			}
			FileSystem.Cache.Set( cacheKey, ms.ToArray() );
		}
		catch { }
	}

	public ResolvedMaterialData Resolve( NativeAsset meshResource, ulong materialKey, string sectionName, EbxDocument meshEbx = null, int materialIndex = -1 )
	{
		if ( materialKey != 0 && materialCache.TryGetValue( materialKey, out var cached ) )
			return cached;

		string classicKey = materialKey == 0 && meshResource is not null
			? $"{meshResource.Name}|{materialIndex}|{sectionName}"
			: null;
		if ( classicKey is not null && classicMatCache.TryGetValue( classicKey, out var cachedClassic ) )
			return cachedClassic;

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

		// 1b. Cross-depot O(1) lookup for standalone models (vehicles, weapons, characters, car doors)
		if ( materialKey != 0 && !rawBlocks.ContainsKey( materialKey ) )
		{
			EnsureGlobalDepotKeyIndex();
			if ( globalKeyToDepotIdx.TryGetValue( materialKey, out int depotIdx ) )
			{
				var depot = allDepots[depotIdx];
				if ( parsedDepots.Add( depot.GetHashCode() ) )
				{
					try { ParseDepot( depot ); } catch { }
				}
			}
		}

		var resolved = new ResolvedMaterialData
		{
			Key = materialKey,
			Name = !string.IsNullOrEmpty( sectionName ) ? sectionName : $"mat_{materialKey:X16}"
		};

		var hint = (meshResource?.Name ?? "") + " " + (sectionName ?? "");
		bool sawTerrainDefaultTex = false;

		// 2. Apply compiled shader depot bindings if found
		if ( materialKey != 0 && rawBlocks.TryGetValue( materialKey, out var block ) )
		{
			if ( block.TextureBindings.Length > 0 )
			{
				EnsureTextureGuidIndex();
				var resolvedBindings = new List<(ulong Hash, string TexName)>( block.TextureBindings.Length );
				foreach ( var (paramHash, partitionGuid) in block.TextureBindings )
				{
					if ( guidToEbxName.TryGetValue( partitionGuid, out var texName ) )
					{
						if ( texName.Contains( "t_ter_defaulttexture", StringComparison.OrdinalIgnoreCase ) )
							sawTerrainDefaultTex = true;
						resolvedBindings.Add( (paramHash, texName) );
					}
				}
				AssignBestTextures( resolved, resolvedBindings, hint );
			}

			// Apply verified Frostbite 0.5-centered TintColor multiplier (0.5 == 1.0x identity)
			if ( block.BaseTint is { } tint )
			{
				resolved.TintColor = new Vector3(
					Math.Clamp( tint.x * 2f, 0.05f, 1.75f ),
					Math.Clamp( tint.y * 2f, 0.05f, 1.75f ),
					Math.Clamp( tint.z * 2f, 0.05f, 1.75f ) );
			}

			if ( block.AvgAlbedo is { } alb && resolved.AlbedoTexture is null )
			{
				resolved.MainColor = new Color( Math.Clamp( alb.x, 0f, 1f ), Math.Clamp( alb.y, 0f, 1f ), Math.Clamp( alb.z, 0f, 1f ), 1f );
			}
			if ( block.AvgSmoothness is { } smooth )
				resolved.Roughness = Math.Clamp( 1f - smooth, 0.06f, 0.96f );
			if ( block.AvgMetalness is { } metal )
				resolved.Metalness = Math.Clamp( metal, 0f, 1f );
			if ( block.UvScale is { } uv )
				resolved.UvScale = uv;

			// Untextured glass / brake-light / indicator colors from depot
			var secLower = (sectionName ?? "").ToLowerInvariant();
			if ( resolved.AlbedoTexture is null && block.GlassTint is { } gt &&
				(secLower.Contains( "glass" ) || secLower.Contains( "lens" ) || secLower.Contains( "window" ) || secLower.Contains( "canopy" )) )
			{
				resolved.MainColor = new Color(
					Math.Clamp( gt.x, 0.04f, 0.9f ),
					Math.Clamp( gt.y, 0.04f, 0.9f ),
					Math.Clamp( gt.z, 0.04f, 0.9f ),
					0.36f );
			}
			if ( resolved.AlbedoTexture is null && block.EmissiveTint is { } et &&
				(secLower.Contains( "light" ) || secLower.Contains( "lamp" ) || secLower.Contains( "emissive" ) ||
				 secLower.Contains( "glow" ) || secLower.Contains( "neon" ) || secLower.Contains( "led" ) || secLower.Contains( "beacon" )) )
			{
				resolved.MainColor = new Color( Math.Clamp( et.x, 0.05f, 1f ), Math.Clamp( et.y, 0.05f, 1f ), Math.Clamp( et.z, 0.05f, 1f ), 1f );
				resolved.EmissiveColor = new Vector3( Math.Clamp( et.x, 0f, 1f ), Math.Clamp( et.y, 0f, 1f ), Math.Clamp( et.z, 0f, 1f ) ) * 1.6f;
			}
		}

		// 2b. BF6 leaves_a-only foliage fallback: resolve sibling <stem>_cu / _cs / _c albedo & _nts / _nmt normal
		if ( resolved.AlbedoTexture is null && resolved.OpacityTexture is not null &&
			resolved.OpacityTexture.EndsWith( "_a", StringComparison.OrdinalIgnoreCase ) )
		{
			var stem = resolved.OpacityTexture[..^2];
			foreach ( var suf in new[] { "_cu", "_cs", "_c", "_ca" } )
			{
				if ( data.FindResource( stem + suf ) is not null )
				{
					resolved.AlbedoTexture = stem + suf;
					break;
				}
			}
			if ( resolved.NormalTexture is null )
			{
				foreach ( var suf in new[] { "_nts", "_nmt", "_nm", "_n" } )
				{
					if ( data.FindResource( stem + suf ) is not null )
					{
						resolved.NormalTexture = stem + suf;
						break;
					}
				}
			}
		}

		// 2c. BF6 TerrainBlend fallback (seu_floorplate_01_256_mesh, curbs, rock skirts using t_ter_defaulttexture_cv)
		var matLowerPre = (resolved.Name + " " + (meshResource?.Name ?? "")).ToLowerInvariant();
		if ( resolved.AlbedoTexture is null && (sawTerrainDefaultTex || matLowerPre.Contains( "terrainblend" )) )
		{
			resolved.IsTerrainBlend = true;
			if ( !string.IsNullOrEmpty( levelTerrainAlbedo ) )
			{
				resolved.AlbedoTexture = levelTerrainAlbedo;
				resolved.NormalTexture ??= levelTerrainNormal;
				resolved.Roughness = 0.88f;
			}
			else if ( isBf6 )
			{
				var (fbAlb, fbNrm) = TerrainResource.FindTerrainMaterialTextures( data, "default" );
				resolved.AlbedoTexture = fbAlb;
				resolved.NormalTexture ??= fbNrm;
				resolved.Roughness = 0.88f;
			}
		}

		// 3. Fallback / Primary path for Classic Frostbite 3 (Mirror's Edge Catalyst):
		// Inspect MeshAsset EBX Materials[materialIndex] + MeshVariationDatabase inherited TextureParameters
		if ( resolved.AlbedoTexture is null )
		{
			if ( meshEbx is null && materialKey == 0 && meshResource is not null && data.Layout.HasClassicCatalogs )
			{
				var ebxAsset = data.FindEbx( meshResource.Name );
				if ( ebxAsset is null )
				{
					// Destruction / banger variants inherit materials from their base *_mesh EBX
					var n = meshResource.Name;
					foreach ( var suf in new[] { "_destruction_cutout_mesh", "_destruction_mesh", "_banger_mesh" } )
					{
						if ( n.EndsWith( suf, StringComparison.OrdinalIgnoreCase ) )
						{
							ebxAsset = data.FindEbx( n[..^suf.Length] + "_mesh" );
							if ( ebxAsset is not null ) break;
						}
					}
				}
				if ( ebxAsset is not null )
				{
					try { meshEbx = EbxDocument.Read( data.ReadAsset( ebxAsset ) ); } catch { }
				}
			}
			if ( meshEbx is not null )
				TryResolveFromMeshEbx( resolved, meshEbx, sectionName, materialIndex );
		}

		// 3b. Auto-discover sibling normal/RSM/emissive maps when Albedo is known (classic FB3 / MEC)
		if ( resolved.AlbedoTexture is not null && data.Layout.HasClassicCatalogs )
		{
			string stem = resolved.AlbedoTexture;
			if ( stem.EndsWith( "_dao", StringComparison.OrdinalIgnoreCase ) ) stem = stem[..^4];
			else if ( stem.EndsWith( "_da", StringComparison.OrdinalIgnoreCase ) ) stem = stem[..^3];
			else if ( stem.EndsWith( "_d", StringComparison.OrdinalIgnoreCase ) ) stem = stem[..^2];
			else stem = null;

			if ( stem is not null )
			{
				if ( resolved.NormalTexture is null )
				{
					if ( data.FindResource( stem + "_n" ) is not null ) resolved.NormalTexture = stem + "_n";
					else if ( data.FindResource( stem + "_nrs" ) is not null ) resolved.NormalTexture = stem + "_nrs";
				}
				if ( resolved.MaskTexture is null && data.FindResource( stem + "_rsm" ) is not null )
					resolved.MaskTexture = stem + "_rsm";
				if ( resolved.EmissiveTexture is null && data.FindResource( stem + "_e" ) is not null )
					resolved.EmissiveTexture = stem + "_e";
			}
		}

		// 4. Heuristic flags & fallback surfaces for procedural/virtual-texture/water/glass/character shaders
		var matLower = (resolved.Name + " " + (resolved.AlbedoTexture ?? "")).ToLowerInvariant();
		bool isWater = matLower.Contains( "water" ) || matLower.Contains( "ocean" ) || matLower.Contains( "river" ) ||
			matLower.Contains( "lake" ) || matLower.Contains( "poolwater" );
		bool isEyeWet = matLower.Contains( "eyemeniscus" ) || matLower.Contains( "eye_meniscus" ) ||
			matLower.Contains( "tearline" ) || matLower.Contains( "cornea" ) ||
			matLower.Contains( "eyeocclusion" ) || matLower.Contains( "eyeshell" );
		bool isNormalOnlyDecal = resolved.AlbedoTexture is null && resolved.NormalTexture is not null &&
			(resolved.NormalTexture.Contains( "/decal/", StringComparison.OrdinalIgnoreCase ) ||
			 matLower.Contains( "decaltrim" ) || matLower.Contains( "trim_edges" ));
		bool isGlass = !isWater && !isEyeWet && !isNormalOnlyDecal && !matLower.Contains( "opaque" ) &&
			(matLower.Contains( "glass" ) || matLower.Contains( "transparent" ) || matLower.Contains( "windshield" ) ||
			 matLower.Contains( "windowpane" ) || matLower.Contains( "canopy" ) || matLower.Contains( "visor" ));

		if ( isNormalOnlyDecal )
		{
			// Skate deferred normal-only trim/edge decal strips (QD_Trim_Edges_M, DecalTrim01):
			// render nearly invisible in forward pass so opaque grey strips never cover ramp edges.
			resolved.Translucent = true;
			resolved.MainColor = new Color( 0.15f, 0.15f, 0.15f, 0.0f );
		}
		else if ( isEyeWet )
		{
			resolved.Translucent = true;
			resolved.UseFresnelGlass = true;
			resolved.Roughness = 0.06f;
			resolved.MainColor = new Color( 0.85f, 0.88f, 0.90f, 0.14f );
		}
		else if ( isWater && resolved.AlbedoTexture is null )
		{
			resolved.MainColor = new Color( 0.08f, 0.28f, 0.39f, 0.82f );
			resolved.Roughness = 0.07f;
			resolved.Metalness = 0.05f;
			resolved.Translucent = true;
			resolved.UseFresnelGlass = true;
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
		else if ( resolved.AlbedoTexture is null && resolved.MainColor == Color.White && matLower.Contains( "carpaint" ) )
		{
			// BF6 procedural automotive paint (t_base_cs + t_carpaintflakes_n) -> realistic clearcoat metallic tones
			Color[] palette =
			[
				new( 0.56f, 0.14f, 0.12f, 1f ), // crimson
				new( 0.16f, 0.24f, 0.36f, 1f ), // navy
				new( 0.68f, 0.69f, 0.70f, 1f ), // silver
				new( 0.22f, 0.23f, 0.24f, 1f ), // charcoal
				new( 0.74f, 0.58f, 0.16f, 1f ), // taxi ochre
				new( 0.76f, 0.75f, 0.72f, 1f ), // pearl white
			];
			resolved.MainColor = palette[(int)(materialKey % (ulong)palette.Length)];
			resolved.Roughness = 0.22f;
			resolved.Metalness = 0.58f;
		}
		else if ( resolved.AlbedoTexture is null && resolved.MainColor == Color.White && matLower.Contains( "hair" ) )
		{
			resolved.MainColor = new Color( 0.16f, 0.11f, 0.08f, 1.0f );
			resolved.Roughness = 0.65f;
		}
		else if ( resolved.AlbedoTexture is null && resolved.MainColor == Color.White &&
			(matLower.Contains( "chrome" ) || matLower.Contains( "mirror" ) || matLower.Contains( "steel" ) || matLower.Contains( "metal" )) )
		{
			resolved.MainColor = new Color( 0.58f, 0.60f, 0.62f, 1.0f );
			resolved.Roughness = matLower.Contains( "chrome" ) || matLower.Contains( "mirror" ) ? 0.12f : 0.38f;
			resolved.Metalness = 0.82f;
		}
		else if ( resolved.AlbedoTexture is null && resolved.MainColor == Color.White &&
			(matLower.Contains( "rubber" ) || matLower.Contains( "tire" ) || matLower.Contains( "plastic" )) )
		{
			resolved.MainColor = new Color( 0.14f, 0.14f, 0.15f, 1.0f );
			resolved.Roughness = matLower.Contains( "plastic" ) ? 0.42f : 0.78f;
		}
		else if ( resolved.AlbedoTexture is null && resolved.MainColor == Color.White &&
			(matLower.Contains( "white" ) && !matLower.Contains( "black" )) )
		{
			resolved.MainColor = new Color( 0.92f, 0.93f, 0.94f, 1.0f );
			resolved.Roughness = 0.28f;
		}
		else if ( resolved.AlbedoTexture is null && resolved.MainColor == Color.White && matLower.Contains( "black" ) )
		{
			resolved.MainColor = new Color( 0.06f, 0.06f, 0.07f, 1.0f );
			resolved.Roughness = 0.28f;
		}
		else if ( resolved.AlbedoTexture is null && resolved.MainColor == Color.White )
		{
			resolved.MainColor = new Color( 0.46f, 0.46f, 0.44f, 1.0f );
			resolved.Roughness = 0.78f;
		}

		// Discard placeholder/overlay opacity masks (e.g. neutral_noopacity_osk, deck_gen_graphic_default_osk)
		if ( resolved.OpacityTexture is not null )
		{
			var opLower = resolved.OpacityTexture.ToLowerInvariant();
			if ( opLower.Contains( "noopacity" ) || opLower.Contains( "neutral_" ) || opLower.Contains( "default_" ) ||
				opLower.Contains( "grip" ) || opLower.Contains( "graphic" ) || opLower.Contains( "wear" ) ||
				opLower.Contains( "dirt" ) || opLower.Contains( "grime" ) || opLower.Contains( "/logo/" ) )
			{
				resolved.OpacityTexture = null;
			}
		}

		// Only enable AlphaTest when an opacity texture exists or the albedo texture itself carries alpha (_ca/_co)
		// or it is a true cutout material (foliage/chainlink/hair — never solid buildings, vehicles, terrain, or wood).
		var albName = Path.GetFileName( resolved.AlbedoTexture ?? "" ).ToLowerInvariant();
		bool albedoHasAlpha = albName.EndsWith( "_ca" ) || albName.EndsWith( "_co" ) || albName.EndsWith( "_da" ) || albName.EndsWith( "_alpha" );
		bool isFoliage = matLower.Contains( "foliage" ) || matLower.Contains( "leaf" ) || matLower.Contains( "leaves" ) ||
			matLower.Contains( "bush" ) || matLower.Contains( "shrub" ) || matLower.Contains( "grass" ) ||
			matLower.Contains( "fern" ) || matLower.Contains( "ivy" ) || matLower.Contains( "frond" ) ||
			matLower.Contains( "weed" ) || matLower.Contains( "sapling" ) || matLower.Contains( "canopy_leaf" );
		bool isSolidSurface = matLower.Contains( "terrain_" ) || matLower.Contains( "terrainmesh" ) ||
			matLower.Contains( "terrainblend" ) || matLower.Contains( "bark" ) || matLower.Contains( "trunk" ) ||
			matLower.Contains( "rock" ) || matLower.Contains( "snow" ) || matLower.Contains( "asphalt" ) ||
			matLower.Contains( "concrete" ) || matLower.Contains( "wood" ) || matLower.Contains( "ramp" ) ||
			matLower.Contains( "brick" ) || matLower.Contains( "wall" ) || matLower.Contains( "roof" ) ||
			matLower.Contains( "facade" ) || matLower.Contains( "building" ) || matLower.Contains( "warehouse" ) ||
			matLower.Contains( "vehicle" ) || matLower.Contains( "exterior" ) || matLower.Contains( "interior" ) ||
			matLower.Contains( "car" );

		if ( isFoliage )
			resolved.IsFoliage = true;

		if ( !isSolidSurface && (resolved.OpacityTexture is not null || albedoHasAlpha || isFoliage ||
			matLower.Contains( "chainlink" ) || matLower.Contains( "hair" ) || matLower.Contains( "cutout" ) ||
			matLower.Contains( "eyelash" )) )
		{
			resolved.AlphaTest = true;
			resolved.TwoSided = true;
		}
		if ( isGlass )
		{
			resolved.Translucent = true;
			resolved.UseFresnelGlass = true;
			resolved.Roughness = Math.Min( resolved.Roughness, 0.08f );
			if ( resolved.AlbedoTexture is null && resolved.MainColor.a > 0.9f )
				resolved.MainColor = new Color( 0.32f, 0.42f, 0.48f, 0.34f );
		}

		if ( materialKey != 0 )
			materialCache[materialKey] = resolved;
		else if ( classicKey is not null )
			classicMatCache[classicKey] = resolved;
		return resolved;
	}

	void TryResolveFromMeshEbx( ResolvedMaterialData resolved, EbxDocument meshEbx, string sectionName, int materialIndex )
	{
		EnsureTextureGuidIndex();

		var classicBindings = new List<(string ParamName, string TexName)>();

		// 1. Classic Frostbite 3 (Mirror's Edge Catalyst) MeshVariationDatabase lookup by Mesh FileGuid + MaterialIndex
		if ( data.Layout.HasClassicCatalogs && meshEbx.FileGuid != Guid.Empty )
		{
			EnsureClassicMvdIndex();
			if ( classicMvdByMesh.TryGetValue( meshEbx.FileGuid, out var mvdMats ) && mvdMats.Count > 0 )
			{
				int idx = materialIndex >= 0 && materialIndex < mvdMats.Count ? materialIndex : 0;
				foreach ( var (paramName, texGuid) in mvdMats[idx] )
				{
					if ( guidToEbxName.TryGetValue( texGuid, out var texName ) )
						classicBindings.Add( (paramName, texName) );
				}
			}
		}

		// 2. MeshAsset EBX Materials[materialIndex].Shader (TextureParameters + VectorParameters for DiffuseColor / Tiling / Emissive)
		var root = meshEbx.Root?.Object;
		var materials = root?.GetArray( "Materials" );
		EbxObject matchedShader = null;
		ClassicPreset? matchedPreset = null;
		if ( materials is not null && materials.Count > 0 )
		{
			int targetIdx = materialIndex >= 0 && materialIndex < materials.Count ? materialIndex : -1;
			for ( int i = 0; i < materials.Count; i++ )
			{
				if ( targetIdx >= 0 && i != targetIdx ) continue;
				if ( materials[i] is not EbxPointerRef ptr ) continue;
				var matInst = meshEbx.ResolveInternal( ptr );
				var matObj = matInst?.Object;
				if ( matObj is null ) continue;

				if ( targetIdx < 0 && materials.Count > 1 )
				{
					var matName = matObj.GetString( "Name" );
					if ( !string.IsNullOrEmpty( sectionName ) && !string.IsNullOrEmpty( matName ) &&
						!matName.Equals( sectionName, StringComparison.OrdinalIgnoreCase ) )
						continue;
				}

				var shader = matObj.GetObject( "Shader" );
				if ( shader is null ) continue;
				matchedShader = shader;

				if ( shader.GetArray( "TextureParameters" ) is { } texParams )
				{
					foreach ( var tpObj in texParams.OfType<EbxObject>() )
					{
						var paramName = tpObj.GetString( "ParameterName" ) ?? "";
						var valPtr = tpObj.GetPointer( "Value" );
						if ( valPtr is not { IsExternal: true } ext ) continue;
						if ( meshEbx.ResolveImport( ext ) is not { } importRef ) continue;
						if ( guidToEbxName.TryGetValue( importRef.FileGuid, out var texName ) )
							classicBindings.Add( (paramName, texName) );
					}
				}

				// 2b. Inherit SurfaceShaderPreset / ShaderGraph reference (e.g. anc_white_plastic, anc_black_plastic, ss_invisible_01)
				if ( data.Layout.HasClassicCatalogs && shader.GetPointer( "Shader" ) is { IsExternal: true } shExt &&
					meshEbx.ResolveImport( shExt ) is { } shImp )
				{
					EnsureClassicPresetIndex();
					if ( classicPresetsByGuid.TryGetValue( shImp.FileGuid, out var preset ) )
					{
						matchedPreset = preset;
						var sn = (preset.Name ?? "").ToLowerInvariant();
						if ( sn.Contains( "invisible" ) || sn.Contains( "rvodummy" ) || sn.Contains( "whitebox" ) ||
							sn.Contains( "occluder" ) || sn.Contains( "editor_material" ) )
						{
							resolved.IsInvisible = true;
							return;
						}
						foreach ( var (pName, texGuid) in preset.TexParams )
						{
							if ( guidToEbxName.TryGetValue( texGuid, out var texName ) )
								classicBindings.Add( (pName, texName) );
						}
					}
				}
				if ( targetIdx >= 0 ) break;
			}
		}

		// Score and pick the highest-priority primary textures so Diffuse/Diffuse_AO/Normal/NormalRS/RSM
		// always win over detail overlays (NormalDetail, DirtTexture, Material01Diffuse, Opacity_SSS_Metal_Trans).
		bool usedLayer01Albedo = false;
		if ( classicBindings.Count > 0 )
		{
			string bestAlb = null, bestNrm = null, bestMsk = null, bestOp = null, bestEm = null;
			int bestAlbScore = int.MinValue, bestNrmScore = int.MinValue, bestMskScore = int.MinValue, bestOpScore = int.MinValue, bestEmScore = int.MinValue;
			bool bestAlbIsLayer01 = false;

			foreach ( var (paramName, texName) in classicBindings )
			{
				var p = (paramName ?? "").ToLowerInvariant();
				var tl = texName.ToLowerInvariant();
				var fn = Path.GetFileName( tl );

				// Explicitly skip auxiliary / detail / breakup / SSS-packing textures that are never primary diffuse/opacity
				if ( p.Contains( "detail" ) || p.Contains( "dirt" ) || p.Contains( "materialmask" ) ||
					p.Contains( "opacity_sss" ) || p.Contains( "sss_" ) || p.Contains( "grime" ) ||
					p.Contains( "scratch" ) || p.Contains( "weathering" ) || p.Contains( "breakup" ) ||
					fn.EndsWith( "_ex" ) || fn.EndsWith( "_m" ) )
					continue;

				if ( IsPlaceholderTex( texName ) ) continue;
				var role = ClassifyTextureRole( texName, paramName );
				if ( role == FrostbiteTextureRole.Ignore ) continue;

				int score = 0;
				bool isPrimaryBase = p is "diffuse" or "diffuse_ao" or "albedo" or "basecolor" or "normal" or "normalrs" or "rsm" or "emissive" or "emissivemap";
				bool isLayer01 = p.StartsWith( "material01" ) || p.StartsWith( "layer01" ) || p.StartsWith( "mat01" );
				bool isSecondaryLayer = p.StartsWith( "material02" ) || p.StartsWith( "material03" ) || p.StartsWith( "material04" ) ||
					p.StartsWith( "layer02" ) || p.StartsWith( "layer03" );
				if ( isPrimaryBase ) score += 100;
				else if ( isLayer01 ) score += 20;
				else if ( isSecondaryLayer ) score -= 40;
				else score += 50; // Named primary slots like DiffuseWalkway, NormalWalkway, RSMWalkway

				if ( fn.EndsWith( "_dao" ) || fn.EndsWith( "_d" ) || fn.EndsWith( "_da" ) ) score += 20;
				if ( fn.EndsWith( "_nrs" ) || fn.EndsWith( "_n" ) ) score += 20;
				if ( fn.EndsWith( "_rsm" ) ) score += 20;
				if ( IsPlaceholderTex( texName ) ) score -= 200;

				switch ( role )
				{
					case FrostbiteTextureRole.Albedo:
						if ( score > bestAlbScore ) { bestAlbScore = score; bestAlb = texName; bestAlbIsLayer01 = isLayer01; }
						break;
					case FrostbiteTextureRole.Normal:
						if ( score > bestNrmScore ) { bestNrmScore = score; bestNrm = texName; }
						break;
					case FrostbiteTextureRole.Mask:
						if ( score > bestMskScore ) { bestMskScore = score; bestMsk = texName; }
						break;
					case FrostbiteTextureRole.Opacity:
						if ( score > bestOpScore ) { bestOpScore = score; bestOp = texName; }
						break;
					case FrostbiteTextureRole.Emissive:
						if ( score > bestEmScore ) { bestEmScore = score; bestEm = texName; }
						break;
				}
			}

			resolved.AlbedoTexture ??= bestAlb;
			resolved.NormalTexture ??= bestNrm;
			resolved.MaskTexture ??= bestMsk;
			resolved.OpacityTexture ??= bestOp;
			resolved.EmissiveTexture ??= bestEm;
			usedLayer01Albedo = bestAlbIsLayer01;
		}

		// Apply VectorParameters (Preset defaults first, then mesh overrides)
		var allVecParams = new List<(string Name, Vector4 Value)>();
		if ( matchedPreset is { VecParams.Count: > 0 } mp )
		{
			foreach ( var (pn, v) in mp.VecParams )
				allVecParams.Add( ((pn ?? "").ToLowerInvariant(), v) );
		}
		if ( matchedShader?.GetArray( "VectorParameters" ) is { } vecParams )
		{
			foreach ( var vpObj in vecParams.OfType<EbxObject>() )
			{
				var pn = (vpObj.GetString( "ParameterName" ) ?? "").ToLowerInvariant();
				allVecParams.Add( (pn, vpObj.GetVec4( "Value" )) );
			}
		}

		foreach ( var (pn, v) in allVecParams )
		{
			if ( !float.IsFinite( v.x ) || !float.IsFinite( v.y ) || !float.IsFinite( v.z ) ) continue;

			if ( (pn == "diffusecolor" || pn == "color" || pn == "albedocolor" || pn == "tintcolor" || pn == "basecolor" ||
				(usedLayer01Albedo && pn == "material01diffusecolor")) &&
				v.x >= 0f && v.y >= 0f && v.z >= 0f && v.x <= 2f && v.y <= 2f && v.z <= 2f )
			{
				if ( resolved.AlbedoTexture is not null )
				{
					if ( MathF.Max( v.x, MathF.Max( v.y, v.z ) ) > 0.02f )
						resolved.TintColor = new Vector3( Math.Clamp( v.x, 0.05f, 1.5f ), Math.Clamp( v.y, 0.05f, 1.5f ), Math.Clamp( v.z, 0.05f, 1.5f ) );
				}
				else
				{
					resolved.MainColor = new Color( Math.Clamp( v.x, 0.025f, 0.98f ), Math.Clamp( v.y, 0.025f, 0.98f ), Math.Clamp( v.z, 0.025f, 0.98f ), 1f );
				}
			}
			else if ( (pn == "emissivecolor" || pn == "emissioncolor") && MathF.Max( v.x, MathF.Max( v.y, v.z ) ) > 0.05f )
			{
				resolved.EmissiveColor = new Vector3( Math.Clamp( v.x, 0f, 3f ), Math.Clamp( v.y, 0f, 3f ), Math.Clamp( v.z, 0f, 3f ) );
			}
			else if ( pn == "smoothness" && v.x >= 0f && v.x <= 1f )
			{
				resolved.Roughness = Math.Clamp( 1f - v.x, 0.05f, 0.96f );
			}
			else if ( pn == "roughness" && v.x >= 0f && v.x <= 1f )
			{
				resolved.Roughness = Math.Clamp( v.x, 0.05f, 0.96f );
			}
			else if ( (pn == "metalness" || pn == "metallic") && v.x >= 0f && v.x <= 1f )
			{
				resolved.Metalness = Math.Clamp( v.x, 0f, 1f );
			}
			else if ( (pn == "tiling" || pn == "uvscale" || (usedLayer01Albedo && pn == "material01tiling")) &&
				v.x >= 0.1f && v.x <= 32f && v.y >= 0.1f && v.y <= 32f )
			{
				resolved.UvScale = new Vector2( v.x, v.y );
			}
		}

		// Classic shader-name fallbacks for untextured deferred decals, glass, plastic, and emissive fixtures
		if ( matchedPreset is { Name: { Length: > 0 } presetName } )
		{
			var sn = presetName.ToLowerInvariant();
			if ( sn.Contains( "decal" ) && resolved.AlbedoTexture is null && resolved.OpacityTexture is null )
			{
				resolved.IsInvisible = true;
			}
			else if ( sn.Contains( "glass" ) && !sn.Contains( "opaque" ) && !sn.Contains( "edge" ) )
			{
				resolved.Translucent = true;
				resolved.UseFresnelGlass = true;
				if ( sn.Contains( "dark_glass" ) && resolved.AlbedoTexture is null )
					resolved.MainColor = new Color( 0.14f, 0.19f, 0.24f, 0.55f );
			}
			else if ( sn.Contains( "emissive" ) && resolved.EmissiveColor == Vector3.Zero &&
				resolved.AlbedoTexture is null && resolved.EmissiveTexture is null )
			{
				resolved.EmissiveColor = new Vector3( 0.85f, 0.90f, 0.95f );
			}
			else if ( resolved.AlbedoTexture is null && resolved.MainColor == Color.White )
			{
				if ( sn.Contains( "white_plastic" ) ) { resolved.MainColor = new Color( 0.92f, 0.93f, 0.94f, 1f ); resolved.Roughness = 0.22f; }
				else if ( sn.Contains( "black_plastic" ) ) { resolved.MainColor = new Color( 0.05f, 0.05f, 0.06f, 1f ); resolved.Roughness = 0.22f; }
			}
		}
	}

	void ParseDepot( NativeAsset depot )
	{
		if ( depot.ResourceMeta is null || depot.ResourceMeta.Length < 16 ) return;
		var meta = depot.ResourceMeta.AsSpan();
		uint payloadSize = BinaryPrimitives.ReadUInt32LittleEndian( meta.Slice( 0, 4 ) );
		uint version = BinaryPrimitives.ReadUInt32LittleEndian( meta.Slice( 8, 4 ) );
		uint rowCount = BinaryPrimitives.ReadUInt32LittleEndian( meta.Slice( 12, 4 ) );
		if ( version != DepotVersion || rowCount == 0 || rowCount > 262144 ) return;

		var bytes = data.ReadAsset( depot );
		if ( bytes.Length < payloadSize || payloadSize < 16 + rowCount * 16 ) return;

		var span = bytes.AsSpan( 0, (int)payloadSize );
		var parsedBlocks = new Dictionary<int, ParsedBlock>();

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
				parsed = ParseParameterBlock( span.Slice( (int)startU64, (int)sizeU64 ), isBf6 );
				parsedBlocks[head] = parsed;
			}
			rawBlocks.TryAdd( key, parsed );
		}
	}

	static bool IsNonNeutralTint( Vector3 v )
	{
		if ( !float.IsFinite( v.x ) || !float.IsFinite( v.y ) || !float.IsFinite( v.z ) ) return false;
		if ( v.x < 0f || v.y < 0f || v.z < 0f || v.x > 2.5f || v.y > 2.5f || v.z > 2.5f ) return false;
		if ( MathF.Max( v.x, MathF.Max( v.y, v.z ) ) < 0.005f ) return false;
		return MathF.Abs( v.x - 0.5f ) + MathF.Abs( v.y - 0.5f ) + MathF.Abs( v.z - 0.5f ) > 0.03f;
	}

	static ParsedBlock ParseParameterBlock( ReadOnlySpan<byte> block, bool hlslArrayPadding )
	{
		uint count = BinaryPrimitives.ReadUInt32LittleEndian( block.Slice( 0, 4 ) );
		if ( count > 2048 ) return new ParsedBlock( [], null, null, null, null, null, null, null );

		var textures = new List<(ulong, Guid)>();
		Vector3? avgAlbedo = null;
		float? avgSmoothness = null;
		float? avgMetalness = null;
		Vector3? primaryTint = null;
		bool sawPrimaryTintParam = false;
		Vector3? secondaryTint = null;
		Vector3? glassTint = null;
		Vector3? emissiveTint = null;
		Vector2? uvScale = null;

		int cursor = 4;
		for ( uint i = 0; i < count && cursor + 16 <= block.Length; i++ )
		{
			ulong hash = BinaryPrimitives.ReadUInt64LittleEndian( block.Slice( cursor, 8 ) );
			uint type = BinaryPrimitives.ReadUInt32LittleEndian( block.Slice( cursor + 8, 4 ) );
			cursor += 16;

			if ( type is (TextureParameterTypeLegacy or TextureParameterTypeCurrent or TextureParameterTypeBf6) )
			{
				if ( cursor + 33 > block.Length ) break;
				if ( block[cursor] == 1 )
				{
					var fileGuid = new Guid( block.Slice( cursor + 17, 16 ) );
					if ( fileGuid != Guid.Empty ) textures.Add( (hash, fileGuid) );
				}
				cursor += 33;
				continue;
			}

			int width = type switch
			{
				0x566E2DD0 or 0x5286215A => 1,
				FloatParameterTypeLegacy or FloatParameterTypeCurrent or FloatParameterTypeBf6
					or 0xA5EB701D or 0x36ED3444 or 0x8E4A817E or 0x7826E998 or 0x57F970CA
					or 0x34791132 or 0xA1C34F4A or 0x80F40524 or 0xBB4B3D1C or 0x56B8D054 or 0xF682B971
					or 0x6AC79C5A or 0x02B9FFD2 or 0x58BB018C => 4,
				Vector2ParameterType or Vector2ParameterTypeSkate or Vector2ParameterTypeBf6 => 8,
				Vector3ParameterType or Vector3ParameterTypeSkate or Vector3ParameterTypeBf6 => 12,
				Vector4ParameterType or Vector4ParameterTypeSkate or Vector4ParameterTypeBf6 => 16,
				_ => 0
			};
			if ( width == 0 || cursor + 4 > block.Length ) break;

			uint elements = BinaryPrimitives.ReadUInt32LittleEndian( block.Slice( cursor, 4 ) );
			cursor += 4;
			// BF6 HLSL constant-buffer array packing pads elements > 1 to 16-byte register boundaries; Skate tightly packs elements * width.
			int byteLen = elements == 0 ? 0
				: (elements == 1 || !hlslArrayPadding ? (int)elements * width : ((int)elements - 1) * 16 + width);
			if ( elements > 0x7FFF || cursor + byteLen > block.Length ) break;

			if ( elements == 1 )
			{
				if ( width >= 12 )
				{
					var v3 = new Vector3(
						BinaryPrimitives.ReadSingleLittleEndian( block.Slice( cursor, 4 ) ),
						BinaryPrimitives.ReadSingleLittleEndian( block.Slice( cursor + 4, 4 ) ),
						BinaryPrimitives.ReadSingleLittleEndian( block.Slice( cursor + 8, 4 ) ) );

					if ( hash == AverageAlbedoHash )
						avgAlbedo = v3;
					else if ( hash is (Bf6PropTintHash or Bf6ArchBaseTintHash or SkatePropTintHash or SkateBuildkitTintHash) )
					{
						sawPrimaryTintParam = true;
						if ( IsNonNeutralTint( v3 ) ) primaryTint ??= v3;
					}
					else if ( hash is (Bf6SecondaryTintHash or SkateSecondaryTintHash) )
					{
						if ( IsNonNeutralTint( v3 ) ) secondaryTint ??= v3;
					}
					else if ( hash is (Bf6GlassTintHash or SkateGlassColorHash) )
					{
						if ( float.IsFinite( v3.x ) && float.IsFinite( v3.y ) && float.IsFinite( v3.z ) )
							glassTint ??= v3;
					}
					else if ( hash is (SkateEmissiveColorHash1 or SkateEmissiveColorHash2) )
					{
						if ( float.IsFinite( v3.x ) && MathF.Max( v3.x, MathF.Max( v3.y, v3.z ) ) > 0.05f )
							emissiveTint ??= v3;
					}
				}
				else if ( width == 8 && hash is (Bf6UvScaleHash1 or Bf6UvScaleHash2) )
				{
					float ux = BinaryPrimitives.ReadSingleLittleEndian( block.Slice( cursor, 4 ) );
					float uy = BinaryPrimitives.ReadSingleLittleEndian( block.Slice( cursor + 4, 4 ) );
					if ( float.IsFinite( ux ) && float.IsFinite( uy ) &&
						ux >= 0.1f && ux <= 32f && uy >= 0.1f && uy <= 32f &&
						(MathF.Abs( ux - 1f ) > 0.02f || MathF.Abs( uy - 1f ) > 0.02f) )
					{
						uvScale ??= new Vector2( ux, uy );
					}
				}
				else if ( hash == AverageSmoothnessHash && type is (FloatParameterTypeLegacy or FloatParameterTypeCurrent or FloatParameterTypeBf6) )
				{
					avgSmoothness = BinaryPrimitives.ReadSingleLittleEndian( block.Slice( cursor, 4 ) );
				}
				else if ( hash == AverageMetalnessHash && type is (FloatParameterTypeLegacy or FloatParameterTypeCurrent or FloatParameterTypeBf6) )
				{
					avgMetalness = BinaryPrimitives.ReadSingleLittleEndian( block.Slice( cursor, 4 ) );
				}
			}

			cursor += byteLen;
		}

		return new ParsedBlock( textures.ToArray(), avgAlbedo, avgSmoothness, avgMetalness,
			sawPrimaryTintParam ? primaryTint : secondaryTint, glassTint, emissiveTint, uvScale );
	}

	static bool IsPlaceholderTex( string tex )
	{
		var fn = Path.GetFileName( tex ).ToLowerInvariant();
		return fn is "t_white" or "t_black" or "t_black_rgba" or "t_null" or "t_grid"
			or "t_base_cs" or "t_base_wo" or "t_defaultnormalmap" or "t_debug_r" or "common_white"
			or "neutral_c" or "neutral_ny" or "neutral_msk" or "neutral_co" or "neutral_n"
			or "neutral_white" or "neutral_black" or "neutral_packed" or "neutral_rgb" or "neutral_noopacity_osk";
	}

	static void AssignBestTextures( ResolvedMaterialData mat, List<(ulong Hash, string TexName)> bindings, string hint )
	{
		var hintTokens = hint.ToLowerInvariant().Split( ['/', '_', '-', ' ', '.'], StringSplitOptions.RemoveEmptyEntries )
			.Where( t => t.Length >= 3 && t is not ("world" or "mesh" or "models" or "props" or "common" or "generic" or "textures" or "materials") )
			.ToHashSet();

		// Pass 1: Direct high-confidence primary slot hashes (BF6 + Skate)
		foreach ( var (hash, tex) in bindings )
		{
			if ( IsPlaceholderTex( tex ) ) continue;
			var role = ClassifyTextureRole( tex, string.Empty );

			if ( hash is (Bf6PrimaryAlbedoHash or Bf6FoliageAlbedoHash or Bf6VistaAlbedoHash
				or SkatePrimaryAlbedoHash or SkateProxyAlbedoHash or SkateBuildkitAlbedoHash or SkateClothingAlbedoTaHash)
				&& role == FrostbiteTextureRole.Albedo )
			{
				mat.AlbedoTexture ??= tex;
			}
			else if ( hash is (Bf6PrimaryNormalHash1 or Bf6PrimaryNormalHash2 or Bf6PrimaryNormalHash3
				or Bf6FoliageNormalHash or Bf6VistaNormalHash
				or SkatePrimaryNormalHash or SkateBuildkitNormalHash or SkateClothingNormalTaHash)
				&& role == FrostbiteTextureRole.Normal )
			{
				mat.NormalTexture ??= tex;
			}
			else if ( hash is (SkatePrimaryMaskHash or SkateProxyMaskHash or SkateBuildkitMaskHash or SkateClothingMaskTaHash)
				&& role == FrostbiteTextureRole.Mask )
			{
				mat.MaskTexture ??= tex;
			}
			else if ( hash == Bf6PrimaryWoHash && tex.EndsWith( "_wo", StringComparison.OrdinalIgnoreCase ) )
			{
				mat.WoTexture ??= tex;
			}
			else if ( hash == Bf6PrimaryAlphaHash && role == FrostbiteTextureRole.Opacity )
			{
				mat.OpacityTexture ??= tex;
			}
		}

		int Score( ulong hash, string tex )
		{
			var l = tex.ToLowerInvariant();
			int score = 0;
			if ( hash is (Bf6PrimaryAlbedoHash or Bf6FoliageAlbedoHash or Bf6VistaAlbedoHash
				or Bf6PrimaryNormalHash1 or Bf6PrimaryNormalHash2 or Bf6PrimaryNormalHash3
				or SkatePrimaryAlbedoHash or SkatePrimaryNormalHash or SkatePrimaryMaskHash
				or SkateClothingAlbedoTaHash or SkateClothingNormalTaHash or SkateClothingMaskTaHash) )
				score += 120;
			else if ( hash is (Bf6ArchOverlayAlbedoHash or Bf6ArchTrimAlbedoHash or Bf6ArchWornAlbedoHash
				or Bf6ArchTrimNormalHash or Bf6ArchWornNormalHash) )
				score += 40;

			if ( IsPlaceholderTex( tex ) ) score -= 200;
			// Prefer non-array 2D textures slightly over _ta when both exist and neither is a primary slot
			if ( l.EndsWith( "_ta" ) ) score -= 10;
			// Penalize generic / placeholder / overlay / detail / noise / LUT textures
			if ( l.Contains( "default" ) || l.Contains( "blank" ) || l.Contains( "dummy" ) || l.Contains( "placeholder" ) || l.Contains( "neutral_" ) ) score -= 100;
			if ( l.Contains( "white" ) || l.Contains( "black" ) || l.Contains( "grey" ) || l.Contains( "gray" ) || l.Contains( "flat" ) ) score -= 60;
			if ( l.Contains( "noise" ) || l.Contains( "grunge" ) || l.Contains( "dirt" ) || l.Contains( "wear" ) || l.Contains( "scuff" ) || l.Contains( "stain" ) || l.Contains( "detail" ) || l.Contains( "lut" ) || l.Contains( "overlay" ) || l.Contains( "weathering" ) || l.Contains( "macro" ) || l.Contains( "micro" ) || l.Contains( "tilebreaker" ) || l.Contains( "/logo/" ) ) score -= 45;
			if ( l.Contains( "decal" ) && !hint.Contains( "decal", StringComparison.OrdinalIgnoreCase ) ) score -= 35;
			if ( l.Contains( "common/textures/" ) || l.Contains( "_systems/" ) ) score -= 30;

			// Reward matching tokens from the mesh/section name
			foreach ( var tok in hintTokens )
				if ( l.Contains( tok ) ) score += 25;

			return score;
		}

		var byRole = new Dictionary<FrostbiteTextureRole, List<(string Tex, int Score)>>();
		foreach ( var (hash, tex) in bindings )
		{
			if ( IgnoredTexParamHashes.Contains( hash ) ) continue;
			if ( IsPlaceholderTex( tex ) ) continue;
			if ( tex.EndsWith( "_wo", StringComparison.OrdinalIgnoreCase ) )
				mat.WoTexture ??= tex;

			var role = ClassifyTextureRole( tex, string.Empty );
			if ( !byRole.TryGetValue( role, out var list ) )
				byRole[role] = list = [];
			list.Add( (tex, Score( hash, tex )) );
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
		var pathLower = texPath.ToLowerInvariant();
		var name = Path.GetFileName( pathLower );

		// Explicit classic/modern texture suffixes take precedence over loose parameter names (e.g. *_e emissive never steals albedo)
		if ( name.EndsWith( "_e" ) || name.EndsWith( "_em" ) || name.EndsWith( "_emissive" ) )
			return FrostbiteTextureRole.Emissive;
		if ( name.EndsWith( "_rsm" ) || name.EndsWith( "_msk" ) || name.EndsWith( "_orm" ) || name.EndsWith( "_arm" ) )
			return FrostbiteTextureRole.Mask;
		if ( name.EndsWith( "_nrs" ) || name.EndsWith( "_n" ) || name.EndsWith( "_ny" ) || name.EndsWith( "_nrm" ) )
			return FrostbiteTextureRole.Normal;

		var p = paramName.ToLowerInvariant();
		if ( p.Contains( "normal" ) || p.Contains( "bump" ) ) return FrostbiteTextureRole.Normal;
		if ( p.Contains( "albedo" ) || p.Contains( "diffuse" ) || p.Contains( "basecolor" ) || p.Contains( "color" ) ) return FrostbiteTextureRole.Albedo;
		if ( p.Contains( "emissive" ) || p.Contains( "emission" ) ) return FrostbiteTextureRole.Emissive;
		if ( p.Contains( "opacity" ) || p.Contains( "alpha" ) ) return FrostbiteTextureRole.Opacity;
		if ( p.Contains( "mask" ) || p.Contains( "smooth" ) || p.Contains( "rough" ) || p.Contains( "metal" ) ) return FrostbiteTextureRole.Mask;
		if ( p.Contains( "occlusion" ) || p.Contains( "_ao" ) ) return FrostbiteTextureRole.Occlusion;

		if ( pathLower.Contains( "common/shaders/textures/" ) || pathLower.Contains( "/debug/" ) ||
			pathLower.Contains( "/weathering/" ) || pathLower.Contains( "snowspark" ) ||
			pathLower.Contains( "destructionvolume" ) || pathLower.Contains( "propdetailarray" ) ||
			pathLower.Contains( "characterdetail_" ) || pathLower.Contains( "texeldetail_" ) ||
			pathLower.Contains( "colorbreakup/" ) )
			return FrostbiteTextureRole.Ignore;

		// Support Skate clothing/character Texture2DArray primary maps (*_c_ta, *_ny_ta, *_msk_ta) & MEC *_d_array
		if ( name.EndsWith( "_c_ta" ) || name.EndsWith( "_d_array" ) ) return FrostbiteTextureRole.Albedo;
		if ( name.EndsWith( "_ny_ta" ) ) return FrostbiteTextureRole.Normal;
		if ( name.EndsWith( "_msk_ta" ) ) return FrostbiteTextureRole.Mask;

		if ( name.StartsWith( "t_fx_flm" ) || name.Contains( "flowmap" ) || name.Contains( "_flm_" ) ||
			name.StartsWith( "mask_" ) || name.EndsWith( "_ta" ) || name.EndsWith( "_vm" ) ||
			name.EndsWith( "_f" ) || name.EndsWith( "_id" ) || name.EndsWith( "_wo" ) ||
			name.EndsWith( "_rgb" ) || name.EndsWith( "_rgba" ) || name.EndsWith( "_rgbm" ) ||
			name.EndsWith( "_icon" ) || name.EndsWith( "_small" ) || name.EndsWith( "_lg" ) ||
			name.EndsWith( "_cropped" ) || name.Contains( "noopacity" ) || name.Contains( "splat" ) ||
			name.Contains( "weight" ) || name.Contains( "height" ) || name.Contains( "lut_" ) ||
			name.EndsWith( "_lut" ) || name.Contains( "foam_tile" ) || name.Contains( "weathering" ) ||
			name.Contains( "tilingnoise" ) || name.Contains( "tilingcurlnoise" ) || name.EndsWith( "_nk" ) ||
			name.Contains( "brokenglass" ) || name.Contains( "windowwarp" ) || name.Contains( "glassmask" ) ||
			name.Contains( "_mask_" ) || name.EndsWith( "_btd" ) || name.Contains( "skyvisibility" ) ||
			name.EndsWith( "_mask_array" ) )
			return FrostbiteTextureRole.Ignore;

		if ( name.EndsWith( "_ny" ) || name.EndsWith( "_n" ) || name.EndsWith( "_nrm" ) || name.EndsWith( "_normal" ) ||
			name.EndsWith( "_nm" ) || name.EndsWith( "_ns" ) || name.EndsWith( "_nmt" ) || name.EndsWith( "_nsm" ) ||
			name.EndsWith( "_nma" ) || name.EndsWith( "_nxt" ) || name.EndsWith( "_nv" ) || name.EndsWith( "_nta" ) ||
			name.EndsWith( "_not" ) || name.EndsWith( "_nx" ) || name.EndsWith( "_na" ) || name.EndsWith( "_nts" ) ||
			name.EndsWith( "_nhs" ) || name.EndsWith( "_nov" ) || name.EndsWith( "_nvt" ) || name.EndsWith( "_nmh" ) ||
			name.EndsWith( "_nh" ) || name.EndsWith( "_nrs" ) || name.Contains( "normal" ) || name.Contains( "_ny_" ) || name.Contains( "_nrm_" ) )
			return FrostbiteTextureRole.Normal;

		if ( name.EndsWith( "_c" ) || name.EndsWith( "_cs" ) || name.EndsWith( "_ca" ) || name.EndsWith( "_cm" ) ||
			name.EndsWith( "_cu" ) || name.EndsWith( "_cv" ) || name.EndsWith( "_co" ) || name.EndsWith( "_d" ) ||
			name.EndsWith( "_dao" ) || name.EndsWith( "_da" ) || name.EndsWith( "_bc" ) || name.EndsWith( "_alb" ) ||
			name.EndsWith( "_albedo" ) || name.EndsWith( "_diffuse" ) || name.EndsWith( "_color" ) || name.EndsWith( "_basecolor" ) )
			return FrostbiteTextureRole.Albedo;

		// Only bind true 3-channel PBR mask textures (Skate _msk = R:Metal, G:Smoothness, B:AO; MEC _rsm = R:Refl/AO, G:Smooth, B:Metal).
		if ( name.EndsWith( "_msk" ) || name.EndsWith( "_orm" ) || name.EndsWith( "_arm" ) || name.EndsWith( "_rsm" ) )
			return FrostbiteTextureRole.Mask;
		if ( name.EndsWith( "_m" ) || name.EndsWith( "_s" ) || name.EndsWith( "_r" ) ||
			name.EndsWith( "_sm" ) || name.EndsWith( "_ms" ) || name.EndsWith( "_mask" ) )
			return FrostbiteTextureRole.Ignore;
		if ( name.EndsWith( "_o" ) || name.EndsWith( "_op" ) || name.EndsWith( "_osk" ) || name.EndsWith( "_opacity" ) )
			return FrostbiteTextureRole.Opacity;

		// In BF6, _a textures on vegetation/fences/hair/cutouts are alpha masks, while on solid buildings/vehicles they are AO/auxiliary atlases.
		if ( name.EndsWith( "_a" ) )
		{
			bool isCutoutPath = pathLower.Contains( "vegetation" ) || pathLower.Contains( "foliage" ) ||
				pathLower.Contains( "leaf" ) || pathLower.Contains( "leaves" ) || pathLower.Contains( "tree" ) ||
				pathLower.Contains( "bush" ) || pathLower.Contains( "grass" ) || pathLower.Contains( "ivy" ) ||
				pathLower.Contains( "fence" ) || pathLower.Contains( "chainlink" ) || pathLower.Contains( "grate" ) ||
				pathLower.Contains( "net" ) || pathLower.Contains( "wire" ) || pathLower.Contains( "hair" ) ||
				pathLower.Contains( "eyelash" ) || pathLower.Contains( "cutout" ) || pathLower.Contains( "decal" ) ||
				pathLower.Contains( "flag" ) || pathLower.Contains( "cloth" );
			return isCutoutPath ? FrostbiteTextureRole.Opacity : FrostbiteTextureRole.Ignore;
		}
		if ( name.EndsWith( "_e" ) || name.EndsWith( "_em" ) || name.EndsWith( "_emissive" ) )
			return FrostbiteTextureRole.Emissive;
		if ( name.EndsWith( "_ao" ) || name.EndsWith( "_occ" ) )
			return FrostbiteTextureRole.Occlusion;

		return FrostbiteTextureRole.Unknown;
	}
}
