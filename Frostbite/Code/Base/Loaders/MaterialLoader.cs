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
		material.Set( "g_vTexCoordTransform", new Vector4( data.UvScale.x, data.UvScale.y, 0, 0 ) );
		material.Set( "g_flAlphaTestReference", 0.45f );
		material.Set( "g_flRoughness", data.Roughness );
		material.Set( "g_flMetalness", data.Metalness );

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
			material.Set( "g_vEmissionColor", Vector3.One );
		}
		else
		{
			material.Set( "g_bUseEmissionMap", false );
			material.Set( "g_vEmissionColor", Vector3.Zero );
		}

		return material;
	}
}
