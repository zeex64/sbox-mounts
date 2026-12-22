namespace Frostbite;

internal sealed class MaterialLoader( ResolvedMaterialData data ) : ResourceLoader<GameMount>
{
	protected override object Load() => Host.CreateMaterial( Path, data );
}

internal static class StandardMaterial
{
	public static Material Create( GameMount mount, string path, ResolvedMaterialData data )
	{
		var material = Material.Create( path, "shaders/frostbite/standard.shader" );

		material.SetFeature( "F_ALPHA_TEST", data.AlphaTest && !data.Translucent ? 1 : 0 );
		material.SetFeature( "F_TRANSLUCENT", data.Translucent ? 1 : 0 );
		material.SetFeature( "F_ADDITIVE", 0 );
		material.SetFeature( "F_RENDER_BACKFACES", data.TwoSided ? 1 : 0 );

		var albedo = mount.LoadTextureByName( data.AlbedoTexture );
		material.Set( "g_tColor", albedo ?? Texture.White );
		material.Set( "g_vMainColor", new Vector4( data.MainColor.r, data.MainColor.g, data.MainColor.b, data.MainColor.a ) );
		material.Set( "g_vTintColor", data.TintColor );
		material.Set( "g_vTexCoordTransform", new Vector4( data.UvScale.x, data.UvScale.y, 0, 0 ) );
		material.Set( "g_flAlphaTestReference", 0.45f );
		material.Set( "g_flRoughness", data.Roughness );
		material.Set( "g_flMetalness", data.Metalness );
		material.Set( "g_bUseFresnelGlass", data.UseFresnelGlass );
		material.Set( "g_bIsFoliage", data.IsFoliage );

		if ( mount.LoadTextureByName( data.NormalTexture ) is { } normal )
		{
			material.Set( "g_tNormal", normal );
			material.Set( "g_bUseNormalMap", true );
			material.Set( "g_flNormalStrength", 1.0f );
		}
		else
		{
			material.Set( "g_bUseNormalMap", false );
		}

		if ( mount.LoadTextureByName( data.MaskTexture ) is { } mask )
		{
			material.Set( "g_tMaskMap", mask );
			material.Set( "g_bUseMaskMap", true );
		}
		else
		{
			material.Set( "g_bUseMaskMap", false );
		}

		if ( mount.LoadTextureByName( data.OpacityTexture ) is { } opacity )
		{
			material.Set( "g_tOpacityMap", opacity );
			material.Set( "g_bUseOpacityMap", true );
		}
		else
		{
			material.Set( "g_bUseOpacityMap", false );
		}

		if ( mount.LoadTextureByName( data.OcclusionTexture ) is { } occ )
		{
			material.Set( "g_tOcclusionMap", occ );
			material.Set( "g_bUseOcclusionMap", true );
			material.Set( "g_flOcclusionStrength", 1.0f );
		}
		else
		{
			material.Set( "g_bUseOcclusionMap", false );
		}

		if ( mount.LoadTextureByName( data.EmissiveTexture ) is { } em )
		{
			material.Set( "g_tEmission", em );
			material.Set( "g_bUseEmissionMap", true );
			material.Set( "g_vEmissionColor", data.EmissiveColor.LengthSquared > 0.001f ? data.EmissiveColor : Vector3.One );
		}
		else
		{
			material.Set( "g_bUseEmissionMap", false );
			material.Set( "g_vEmissionColor", data.EmissiveColor );
		}

		return material;
	}
}

/// <summary>Dedicated Battlefield 6 PBR material factory supporting _cs, _cm, _ca, _nmt, _nsm, _nm, _ns, _nts, _nma, and _wo channel packing.</summary>
internal static class Bf6Material
{
	public static Material Create( GameMount mount, string path, ResolvedMaterialData data )
	{
		var material = Material.Create( path, "shaders/frostbite/bf6.shader" );

		material.SetFeature( "F_ALPHA_TEST", data.AlphaTest && !data.Translucent ? 1 : 0 );
		material.SetFeature( "F_TRANSLUCENT", data.Translucent ? 1 : 0 );
		material.SetFeature( "F_RENDER_BACKFACES", data.TwoSided ? 1 : 0 );

		var albedo = mount.LoadTextureByName( data.AlbedoTexture );
		material.Set( "g_tColor", albedo ?? Texture.White );
		material.Set( "g_vMainColor", new Vector4( data.MainColor.r, data.MainColor.g, data.MainColor.b, data.MainColor.a ) );
		material.Set( "g_vTintColor", data.TintColor );
		material.Set( "g_vTexCoordTransform", new Vector4( data.UvScale.x, data.UvScale.y, 0, 0 ) );
		material.Set( "g_flAlphaTestReference", 0.45f );
		material.Set( "g_flRoughness", data.Roughness );
		material.Set( "g_flMetalness", data.Metalness );
		material.Set( "g_bUseFresnelGlass", data.UseFresnelGlass );
		material.Set( "g_bIsFoliage", data.IsFoliage );

		// Select exact BF6 Albedo alpha channel unpacking mode
		float albedoMode = 0f;
		if ( albedo is not null && !string.IsNullOrEmpty( data.AlbedoTexture ) )
		{
			var an = data.AlbedoTexture.ToLowerInvariant();
			if ( an.EndsWith( "_cs" ) ) albedoMode = 1f;
			else if ( an.EndsWith( "_ca" ) || an.EndsWith( "_co" ) ) albedoMode = 2f;
			else if ( an.EndsWith( "_cm" ) ) albedoMode = 3f;
		}
		material.Set( "g_flAlbedoMode", albedoMode );

		// Select exact BF6 Normal + packed PBR channel unpacking mode
		if ( mount.LoadTextureByName( data.NormalTexture ) is { } normal )
		{
			float normalMode = 0f;
			var nn = data.NormalTexture.ToLowerInvariant();
			if ( nn.EndsWith( "_nmt" ) || nn.EndsWith( "_nm" ) ) normalMode = 1f;
			else if ( nn.EndsWith( "_nsm" ) ) normalMode = 2f;
			else if ( nn.EndsWith( "_ns" ) || nn.EndsWith( "_nts" ) ) normalMode = 3f;
			else if ( nn.EndsWith( "_nma" ) ) normalMode = 4f;

			material.Set( "g_tNormal", normal );
			material.Set( "g_flNormalMode", normalMode );
			material.Set( "g_bUseNormalMap", true );
			material.Set( "g_flNormalStrength", 1.0f );
		}
		else
		{
			material.Set( "g_flNormalMode", 0f );
			material.Set( "g_bUseNormalMap", false );
		}

		if ( mount.LoadTextureByName( data.WoTexture ) is { } wo )
		{
			material.Set( "g_tWoMap", wo );
			material.Set( "g_bUseWoOcclusion", true );
			material.Set( "g_flOcclusionStrength", 0.85f );
		}
		else
		{
			material.Set( "g_bUseWoOcclusion", false );
		}

		if ( mount.LoadTextureByName( data.OpacityTexture ) is { } opacity )
		{
			material.Set( "g_tOpacityMap", opacity );
			material.Set( "g_bUseOpacityMap", true );
		}
		else
		{
			material.Set( "g_bUseOpacityMap", false );
		}

		if ( mount.LoadTextureByName( data.OcclusionTexture ) is { } occ )
		{
			material.Set( "g_tOcclusionMap", occ );
			material.Set( "g_bUseOcclusionMap", true );
			material.Set( "g_flOcclusionStrength", 0.85f );
		}
		else
		{
			material.Set( "g_bUseOcclusionMap", false );
		}

		if ( mount.LoadTextureByName( data.EmissiveTexture ) is { } em )
		{
			material.Set( "g_tEmission", em );
			material.Set( "g_bUseEmissionMap", true );
			material.Set( "g_vEmissionColor", data.EmissiveColor.LengthSquared > 0.001f ? data.EmissiveColor : Vector3.One );
		}
		else
		{
			material.Set( "g_bUseEmissionMap", false );
			material.Set( "g_vEmissionColor", data.EmissiveColor );
		}

		return material;
	}
}

/// <summary>Dedicated Mirror's Edge Catalyst PBR material factory supporting _d, _dao, _da, _n, _nrs, _rsm, and _e packing.</summary>
internal static class MecMaterial
{
	public static Material Create( GameMount mount, string path, ResolvedMaterialData data )
	{
		var material = Material.Create( path, "shaders/frostbite/mec.shader" );

		material.SetFeature( "F_ALPHA_TEST", data.AlphaTest && !data.Translucent ? 1 : 0 );
		material.SetFeature( "F_TRANSLUCENT", data.Translucent ? 1 : 0 );
		material.SetFeature( "F_RENDER_BACKFACES", data.TwoSided ? 1 : 0 );

		var albedo = mount.LoadTextureByName( data.AlbedoTexture );
		material.Set( "g_tColor", albedo ?? Texture.White );
		material.Set( "g_vMainColor", new Vector4( data.MainColor.r, data.MainColor.g, data.MainColor.b, data.MainColor.a ) );
		material.Set( "g_vTintColor", data.TintColor );
		material.Set( "g_vTexCoordTransform", new Vector4( data.UvScale.x, data.UvScale.y, 0, 0 ) );
		material.Set( "g_flAlphaTestReference", 0.45f );
		material.Set( "g_flRoughness", data.Roughness );
		material.Set( "g_flMetalness", data.Metalness );
		material.Set( "g_bUseFresnelGlass", data.UseFresnelGlass );
		material.Set( "g_bIsFoliage", data.IsFoliage );

		float albedoMode = 0f;
		if ( albedo is not null && !string.IsNullOrEmpty( data.AlbedoTexture ) )
		{
			var an = data.AlbedoTexture.ToLowerInvariant();
			if ( an.EndsWith( "_dao" ) ) albedoMode = 1f;
			else if ( an.EndsWith( "_da" ) || an.EndsWith( "_ca" ) ) albedoMode = 2f;
		}
		material.Set( "g_flAlbedoMode", albedoMode );

		if ( mount.LoadTextureByName( data.NormalTexture ) is { } normal )
		{
			float normalMode = data.NormalTexture.EndsWith( "_nrs", StringComparison.OrdinalIgnoreCase ) ? 1f : 0f;
			material.Set( "g_tNormal", normal );
			material.Set( "g_flNormalMode", normalMode );
			material.Set( "g_bUseNormalMap", true );
			material.Set( "g_flNormalStrength", 1.0f );
		}
		else
		{
			material.Set( "g_flNormalMode", 0f );
			material.Set( "g_bUseNormalMap", false );
		}

		if ( mount.LoadTextureByName( data.MaskTexture ) is { } rsm )
		{
			material.Set( "g_tRsmMap", rsm );
			material.Set( "g_bUseRsmMap", true );
		}
		else
		{
			material.Set( "g_bUseRsmMap", false );
		}

		if ( mount.LoadTextureByName( data.OpacityTexture ) is { } opacity )
		{
			material.Set( "g_tOpacityMap", opacity );
			material.Set( "g_bUseOpacityMap", true );
		}
		else
		{
			material.Set( "g_bUseOpacityMap", false );
		}

		if ( mount.LoadTextureByName( data.OcclusionTexture ) is { } occ )
		{
			material.Set( "g_tOcclusionMap", occ );
			material.Set( "g_bUseOcclusionMap", true );
			material.Set( "g_flOcclusionStrength", 0.85f );
		}
		else
		{
			material.Set( "g_bUseOcclusionMap", false );
		}

		if ( mount.LoadTextureByName( data.EmissiveTexture ) is { } em )
		{
			material.Set( "g_tEmission", em );
			material.Set( "g_bUseEmissionMap", true );
			material.Set( "g_vEmissionColor", data.EmissiveColor.LengthSquared > 0.001f ? data.EmissiveColor : new Vector3( 1.2f, 1.2f, 1.2f ) );
		}
		else
		{
			material.Set( "g_bUseEmissionMap", false );
			material.Set( "g_vEmissionColor", data.EmissiveColor );
		}

		return material;
	}
}
