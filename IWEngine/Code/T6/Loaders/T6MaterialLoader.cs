using IWEngine.Formats;
using IWEngine.T6;
using IWEngine.Zone;

namespace IWEngine.T6.Loaders;

/// <summary>
/// Parses Treyarch T6 <c>Material</c> assets from zone memory and builds s&amp;box <see cref="Material"/> instances
/// using <c>shaders/iw_surface.shader</c> (world/model PBR + lightmaps) and <c>shaders/iw_sky.shader</c> (skybox).
/// </summary>
internal sealed class T6MaterialLoader
{
	const byte TsColorMap = 0x02;
	const byte TsNormalMap = 0x05;
	const byte TsSpecularMap = 0x08;
	const byte TsColor0Map = 0x0C;

	const uint HashColorMap = 0xA0AB1041;
	const uint HashNormalMap = 0x59D30D0F;
	const uint HashSpecularMap = 0x34ECCCB3;
	const uint HashDetailMap = 0xEB529B4D;

	public sealed class ParsedMaterial
	{
		public string Name { get; init; }
		public string TechSetName { get; init; }
		public ZonePtr ColorImagePtr { get; set; } = ZonePtr.Null;
		public ZonePtr NormalImagePtr { get; set; } = ZonePtr.Null;
		public ZonePtr SpecularImagePtr { get; set; } = ZonePtr.Null;
		public ZonePtr DetailImagePtr { get; set; } = ZonePtr.Null;
		public string ColorImageName { get; set; }
		public string NormalImageName { get; set; }
		public string SpecularImageName { get; set; }
		public string DetailImageName { get; set; }
		public bool IsSky { get; set; }
		public bool IsAlphaTest { get; set; }
		public bool IsTranslucent { get; set; }
		public bool IsAdditive { get; set; }
		public bool IsTwoSided { get; set; }
		public bool IsUnlit { get; set; }
		public bool IsToolOrClip { get; set; }
		public bool UseVertexColor { get; set; }
		public float EmissiveStrength { get; set; }
		public Vector3 ColorTint { get; set; } = Vector3.One;
		public Vector2 DetailScale { get; set; } = new( 4f, 4f );
		public float AlphaTestRef { get; set; } = 0.5f;
	}

	readonly T6TextureLoader _textures;
	readonly Dictionary<string, Material> _materialCache = new( StringComparer.OrdinalIgnoreCase );
	readonly object _lock = new();

	Shader _surfaceShader;
	Shader _skyShader;

	public T6MaterialLoader( T6TextureLoader textures )
	{
		_textures = textures;
	}

	public static ParsedMaterial ParseMaterial( ZoneMemory mem, ZonePtr matPtr )
	{
		if ( matPtr.IsNull )
			return null;

		string name = mem.ReadStringField( matPtr, T6Offsets.Material.info + T6Offsets.MaterialInfo.name ) ?? $"mat_{matPtr.Block}_{matPtr.Offset:x}";
		string techSetName = "";
		var techPtr = mem.ReadPtr( matPtr, T6Offsets.Material.techniqueSet );
		if ( !techPtr.IsNull )
			techSetName = mem.ReadStringField( techPtr, T6Offsets.MaterialTechniqueSet.name ) ?? "";

		int texCount = mem.ReadByte( matPtr, T6Offsets.Material.textureCount );
		int constCount = mem.ReadByte( matPtr, T6Offsets.Material.constantCount );
		int stateBitsCount = mem.ReadByte( matPtr, T6Offsets.Material.stateBitsCount );
		byte cameraRegion = mem.ReadByte( matPtr, T6Offsets.Material.cameraRegion );

		var texTablePtr = mem.ReadPtr( matPtr, T6Offsets.Material.textureTable );
		var constTablePtr = mem.ReadPtr( matPtr, T6Offsets.Material.constantTable );
		var stateBitsPtr = mem.ReadPtr( matPtr, T6Offsets.Material.stateBitsTable );

		var parsed = new ParsedMaterial
		{
			Name = name,
			TechSetName = techSetName,
		};

		string lowerName = name.ToLowerInvariant();
		string lowerTech = techSetName.ToLowerInvariant();

		if ( (lowerName.Contains( "clip" ) && !lowerName.Contains( "ammo" ) && !lowerName.Contains( "mag" ) && !lowerName.Contains( "paper" ) && !lowerName.Contains( "board" ))
			|| lowerName.StartsWith( "mc/clip" )
			|| lowerName.Contains( "nodraw" )
			|| lowerName.Contains( "caulk" )
			|| lowerName.Contains( "portal_" )
			|| lowerName.Contains( "shadowcaster" )
			|| (lowerName.Contains( "hint" ) && lowerName.Contains( "tool" ))
			|| (lowerName.Contains( "trigger" ) && lowerName.Contains( "tool" ))
			|| lowerTech.Contains( "nodraw" ) )
		{
			parsed.IsToolOrClip = true;
		}

		if ( lowerTech.Contains( "sky" ) || lowerName.StartsWith( "mc/sky" ) || lowerName.Contains( "skybox" ) )
		{
			parsed.IsSky = true;
			parsed.IsUnlit = true;
		}

		int colorPriority = -1;
		for ( int i = 0; i < texCount && !texTablePtr.IsNull; i++ )
		{
			var entryPtr = texTablePtr.Add( i * T6Offsets.MaterialTextureDef.Size );
			uint nameHash = mem.ReadUInt32( entryPtr, T6Offsets.MaterialTextureDef.nameHash );
			byte nameStart = mem.ReadByte( entryPtr, T6Offsets.MaterialTextureDef.nameStart );
			byte nameEnd = mem.ReadByte( entryPtr, T6Offsets.MaterialTextureDef.nameEnd );
			byte semantic = mem.ReadByte( entryPtr, T6Offsets.MaterialTextureDef.semantic );
			var imgPtr = mem.ReadPtr( entryPtr, T6Offsets.MaterialTextureDef.image );
			if ( imgPtr.IsNull ) continue;

			string imgName = (mem.ReadStringField( imgPtr, T6Offsets.GfxImage.name ) ?? "").TrimStart( ',', '*' );
			string lowerImg = imgName.ToLowerInvariant();
			bool isNonDiffuseName = lowerImg.Contains( "normal" ) || lowerImg.Contains( "_nml" ) || lowerImg.EndsWith( "_n" )
				|| lowerImg.Contains( "spec" ) || lowerImg.EndsWith( "_s" ) || lowerImg.EndsWith( "_g" )
				|| lowerImg.Contains( "reveal" ) || lowerImg.Contains( "mask" ) || lowerImg.Contains( "env" )
				|| lowerImg.Contains( "lut" ) || lowerImg.Contains( "occlusion" ) || lowerImg.Contains( "ao" );

			if ( nameHash == HashColorMap || (nameStart == 'c' && nameEnd == 'p') )
			{
				int prio = isNonDiffuseName ? 2 : 5;
				if ( prio > colorPriority )
				{
					colorPriority = prio;
					parsed.ColorImagePtr = imgPtr;
					parsed.ColorImageName = imgName;
				}
			}
			else if ( semantic == TsColorMap || (semantic >= TsColor0Map && semantic <= 0x1B) )
			{
				int prio = isNonDiffuseName ? 0 : (lowerImg.EndsWith( "_c" ) || lowerImg.Contains( "_col" ) ? 4 : 3);
				if ( prio > colorPriority )
				{
					colorPriority = prio;
					parsed.ColorImagePtr = imgPtr;
					parsed.ColorImageName = imgName;
				}
			}
			else if ( semantic == TsNormalMap || nameHash == HashNormalMap || (nameStart == 'n' && nameEnd == 'p') )
			{
				if ( parsed.NormalImagePtr.IsNull || (nameStart == 'n' && nameEnd == 'p') )
				{
					parsed.NormalImagePtr = imgPtr;
					parsed.NormalImageName = imgName;
				}
			}
			else if ( semantic == TsSpecularMap || nameHash == HashSpecularMap || (nameStart == 's' && nameEnd == 'p') )
			{
				if ( parsed.SpecularImagePtr.IsNull || (nameStart == 's' && nameEnd == 'p') )
				{
					parsed.SpecularImagePtr = imgPtr;
					parsed.SpecularImageName = imgName;
				}
			}
			else if ( nameHash == HashDetailMap || (nameStart == 'd' && nameEnd == 'p') || lowerImg.Contains( "detail" ) )
			{
				if ( parsed.DetailImagePtr.IsNull )
				{
					parsed.DetailImagePtr = imgPtr;
					parsed.DetailImageName = imgName;
				}
			}
			else if ( colorPriority < 1 && !isNonDiffuseName )
			{
				colorPriority = 1;
				parsed.ColorImagePtr = imgPtr;
				parsed.ColorImageName = imgName;
			}
		}

		for ( int i = 0; i < constCount && !constTablePtr.IsNull; i++ )
		{
			var cPtr = constTablePtr.Add( i * T6Offsets.MaterialConstantDef.Size );
			var rawName = mem.GetSpan( cPtr.Add( T6Offsets.MaterialConstantDef.name ), 12 );
			int nullIdx = rawName.IndexOf( (byte)0 );
			string cName = Encoding.ASCII.GetString( nullIdx >= 0 ? rawName[..nullIdx] : rawName ).ToLowerInvariant();
			float x = mem.ReadSingle( cPtr, T6Offsets.MaterialConstantDef.literal + 0 );
			float y = mem.ReadSingle( cPtr, T6Offsets.MaterialConstantDef.literal + 4 );
			float z = mem.ReadSingle( cPtr, T6Offsets.MaterialConstantDef.literal + 8 );

			if ( cName.StartsWith( "colortint" ) )
			{
				if ( x > 0.01f || y > 0.01f || z > 0.01f )
					parsed.ColorTint = new Vector3( Math.Clamp( x, 0f, 4f ), Math.Clamp( y, 0f, 4f ), Math.Clamp( z, 0f, 4f ) );
			}
			else if ( cName.StartsWith( "detailscale" ) )
			{
				if ( x > 0.01f && y > 0.01f )
					parsed.DetailScale = new Vector2( x, y );
			}
			else if ( cName.Contains( "emissive" ) || cName.Contains( "glow" ) )
			{
				float strength = Math.Max( x, Math.Max( y, z ) );
				if ( strength > 0.05f )
					parsed.EmissiveStrength = Math.Clamp( strength, 0f, 5f );
			}
		}

		if ( stateBitsCount > 0 && !stateBitsPtr.IsNull )
		{
			int entryIdx = mem.ReadByte( matPtr, T6Offsets.Material.stateBitsEntry + 4 );
			if ( entryIdx >= stateBitsCount || entryIdx == 0xFF )
				entryIdx = 0;

			var sbPtr = stateBitsPtr.Add( entryIdx * 20 );
			uint load0 = mem.ReadUInt32( sbPtr, 0 );
			bool alphaTestDisabled = ((load0 >> 11) & 1u) != 0;
			uint cullFace = (load0 >> 14) & 0x3u;

			if ( !alphaTestDisabled )
				parsed.IsAlphaTest = true;

			if ( cullFace == 0 )
				parsed.IsTwoSided = true;
		}

		if ( lowerTech.Contains( "unlit" ) || lowerTech.Contains( "emissive" ) || lowerTech.Contains( "glow" )
			|| lowerName.Contains( "reticle" ) || lowerName.Contains( "reflex" ) || lowerName.Contains( "reddot" )
			|| lowerName.Contains( "holo" ) || lowerName.Contains( "acog" ) )
		{
			parsed.IsUnlit = true;
			if ( parsed.EmissiveStrength < 0.01f )
				parsed.EmissiveStrength = 1.2f;
		}

		bool isCompositeWorld = name.StartsWith( '*' );
		if ( lowerTech.Contains( "_add" ) || lowerName.Contains( "reticle" ) || lowerName.Contains( "laser" ) )
		{
			parsed.IsAdditive = true;
			parsed.IsTranslucent = false;
		}
		else if ( !isCompositeWorld && (cameraRegion == 1 || lowerTech.Contains( "trans" ) || lowerTech.Contains( "glass" )
			|| lowerName.Contains( "glass" ) || lowerName.Contains( "window" ) || lowerName.Contains( "decal" )) )
		{
			if ( !parsed.IsAlphaTest && !parsed.IsAdditive )
				parsed.IsTranslucent = true;
		}

		// Also avoid alpha-test cutout on solid opaque composite world surfaces or solid vending machines/props
		if ( isCompositeWorld && !lowerName.Contains( "foliage" ) && !lowerName.Contains( "fence" ) && !lowerName.Contains( "grate" ) )
			parsed.IsAlphaTest = false;

		if ( lowerTech.Contains( "atest" ) || lowerTech.Contains( "alphatest" ) || lowerTech.Contains( "foliage" )
			|| lowerName.Contains( "foliage" ) || lowerName.Contains( "leaf" ) || lowerName.Contains( "leaves" )
			|| lowerName.Contains( "branch" ) || lowerName.Contains( "hedge" ) || lowerName.Contains( "bush" )
			|| lowerName.Contains( "chainlink" ) || lowerName.Contains( "fence" ) || lowerName.Contains( "wire" )
			|| lowerName.Contains( "grate" ) || lowerName.Contains( "ivy" ) )
		{
			parsed.IsAlphaTest = true;
			parsed.IsTranslucent = false;
			parsed.IsTwoSided = true;
		}

		if ( lowerTech.Contains( "twosided" ) || lowerTech.Contains( "2sided" ) || lowerTech.Contains( "nocull" ) )
			parsed.IsTwoSided = true;

		if ( lowerTech.Contains( "vc" ) || lowerTech.Contains( "vertcol" ) )
			parsed.UseVertexColor = true;

		// Water materials in BO2 often store wave normal maps instead of diffuse color maps
		if ( lowerName.Contains( "water" ) && (parsed.ColorImageName?.Contains( "wave", StringComparison.OrdinalIgnoreCase ) == true
			|| parsed.ColorImageName?.Contains( "normal", StringComparison.OrdinalIgnoreCase ) == true
			|| parsed.ColorImagePtr.IsNull) )
		{
			if ( parsed.NormalImagePtr.IsNull && !parsed.ColorImagePtr.IsNull )
			{
				parsed.NormalImagePtr = parsed.ColorImagePtr;
				parsed.NormalImageName = parsed.ColorImageName;
			}
			parsed.ColorImagePtr = ZonePtr.Null;
			parsed.ColorTint = new Vector3( 0.08f, 0.24f, 0.42f );
		}

		return parsed;
	}

	public Material LoadMaterial(
		ZoneMemory mem,
		ZonePtr matPtr,
		IReadOnlyList<IPakArchive> ipaks,
		Texture lightmapPrimary = null,
		Texture lightmapSecondary = null,
		int lightmapVariantId = -1 )
	{
		if ( matPtr.IsNull )
			return Material.Load( "materials/default.vmat" );

		string baseName = mem.ReadStringField( matPtr, T6Offsets.Material.info + T6Offsets.MaterialInfo.name ) ?? $"mat_{matPtr.Block}_{matPtr.Offset:x}";
		string cacheKey = lightmapVariantId >= 0 ? $"{baseName}#lm{lightmapVariantId}" : baseName;

		lock ( _lock )
		{
			if ( _materialCache.TryGetValue( cacheKey, out var cached ) )
				return cached;
		}

		var parsed = ParseMaterial( mem, matPtr );
		if ( parsed == null )
			return Material.Load( "materials/default.vmat" );

		var mat = BuildSboxMaterial( mem, parsed, ipaks, lightmapPrimary, lightmapSecondary );

		lock ( _lock )
			_materialCache[cacheKey] = mat;

		return mat;
	}

	Material BuildSboxMaterial(
		ZoneMemory mem,
		ParsedMaterial parsed,
		IReadOnlyList<IPakArchive> ipaks,
		Texture lightmapPrimary,
		Texture lightmapSecondary )
	{
		if ( parsed.IsSky )
		{
			_skyShader ??= Shader.Load( "shaders/iw_sky.shader" );
			var skyMat = _skyShader != null
				? Material.Create( parsed.Name, _skyShader )
				: Material.Create( parsed.Name, "simple_color" );

			var colorTex = _textures.LoadTexture( mem, parsed.ColorImagePtr, ipaks, isSrgb: true, isNormalMap: false );
			if ( colorTex?.Texture != null )
				skyMat.Set( "ColorMap", colorTex.Texture );
			skyMat.Set( "ColorTint", parsed.ColorTint );
			skyMat.Set( "Exposure", 1.15f );
			return skyMat;
		}

		_surfaceShader ??= Shader.Load( "shaders/iw_surface.shader" );
		if ( _surfaceShader == null )
		{
			var fb = Material.Create( parsed.Name, "simple_color" );
			var colorFb = _textures.LoadTexture( mem, parsed.ColorImagePtr, ipaks, isSrgb: true, isNormalMap: false );
			if ( colorFb?.Texture != null )
				fb.Set( "Color", colorFb.Texture );
			return fb;
		}

		var mat = Material.Create( parsed.Name, _surfaceShader );

		if ( parsed.IsAlphaTest )
		{
			mat.Set( "AlphaTest", 1 );
			mat.Set( "AlphaTestReference", parsed.AlphaTestRef );
		}
		else if ( parsed.IsAdditive )
		{
			mat.Set( "AdditiveBlend", 1 );
		}
		else if ( parsed.IsTranslucent )
		{
			mat.Set( "Translucent", 1 );
		}

		if ( parsed.IsTwoSided )
			mat.Set( "TwoSided", 1 );

		var colorEntry = _textures.LoadTexture( mem, parsed.ColorImagePtr, ipaks, isSrgb: true, isNormalMap: false );
		if ( colorEntry?.Texture != null )
			mat.Set( "ColorMap", colorEntry.Texture );
		else
			mat.Set( "ColorMap", Texture.White );

		if ( !parsed.NormalImagePtr.IsNull )
		{
			var normEntry = _textures.LoadTexture( mem, parsed.NormalImagePtr, ipaks, isSrgb: false, isNormalMap: true );
			if ( normEntry?.Texture != null )
			{
				mat.Set( "NormalMap", normEntry.Texture );
				mat.Set( "HasNormal", 1.0f );
				mat.Set( "NormalDxt5Swizzle", normEntry.IsDxt5NormalSwizzle ? 1.0f : 0.0f );
				mat.Set( "NormalStrength", 1.0f );
			}
		}

		if ( !parsed.SpecularImagePtr.IsNull )
		{
			var specEntry = _textures.LoadTexture( mem, parsed.SpecularImagePtr, ipaks, isSrgb: false, isNormalMap: false );
			if ( specEntry?.Texture != null )
			{
				mat.Set( "SpecularMap", specEntry.Texture );
				mat.Set( "HasSpecular", 1.0f );
			}
		}

		if ( !parsed.DetailImagePtr.IsNull )
		{
			var detEntry = _textures.LoadTexture( mem, parsed.DetailImagePtr, ipaks, isSrgb: true, isNormalMap: false );
			if ( detEntry?.Texture != null )
			{
				mat.Set( "DetailMap", detEntry.Texture );
				mat.Set( "HasDetail", 1.0f );
				mat.Set( "DetailScale", parsed.DetailScale );
			}
		}

		if ( lightmapPrimary != null && !parsed.IsUnlit )
		{
			mat.Set( "LightmapPrimary", lightmapPrimary );
			if ( lightmapSecondary != null )
				mat.Set( "LightmapSecondary", lightmapSecondary );
			mat.Set( "HasLightmap", 1.0f );
			mat.Set( "LightmapBoost", 1.25f );
		}

		mat.Set( "UseVertexColor", parsed.UseVertexColor ? 1.0f : 0.0f );
		mat.Set( "Unlit", parsed.IsUnlit ? 1.0f : 0.0f );
		mat.Set( "EmissiveStrength", parsed.EmissiveStrength );
		mat.Set( "ColorTint", parsed.ColorTint );
		mat.Set( "OpacityScale", 1.0f );

		return mat;
	}

	public void Clear()
	{
		lock ( _lock )
			_materialCache.Clear();
	}
}
