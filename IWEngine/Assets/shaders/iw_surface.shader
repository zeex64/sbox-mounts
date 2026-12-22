// Call of Duty (IW Engine / T6) world and model PBR surface shader.
// Supports T6 color maps, BC5/DXT5-AG normal maps, spec/gloss maps, detail maps, baked world lightmaps,
// emissive/unlit optics & screens, alpha-test foliage/fences, alpha-blended glass/decals, and additive FX.
import sbox.surface.v1;
#include "iw_common.slangh"

SamplerState g_sIwWrap < Filter( ANISOTROPIC ); MaxAniso( 8 ); AddressU( WRAP ); AddressV( WRAP ); >;
SamplerState g_sIwClamp < Filter( BILINEAR ); AddressU( CLAMP ); AddressV( CLAMP ); >;

public struct IwSurfaceVaryings
{
	public float4 Color : COLOR0;
}

[VertexLayout( VertexLayout.Common ), Stream( Stream.Color ), Stream( Stream.SecondaryUv )]
public struct IwSurface : ISurface
{
	typealias Varyings = IwSurfaceVaryings;

	[Feature, AlphaTest] bool AlphaTest;
	[Feature, Blend( BlendMode.Alpha )] bool Translucent;
	[Feature, Blend( BlendMode.Additive )] bool AdditiveBlend;
	[Feature, TwoSided] bool TwoSided;

	[Srgb, Opacity] Texture2D ColorMap;
	Texture2D NormalMap;
	Texture2D SpecularMap;
	[Srgb] Texture2D DetailMap;
	Texture2D LightmapPrimary;
	Texture2D LightmapSecondary;

	float HasNormal = 0;
	float NormalDxt5Swizzle = 0;
	float NormalStrength = 1.0;
	float HasSpecular = 0;
	float HasDetail = 0;
	float2 DetailScale = float2( 4.0, 4.0 );
	float HasLightmap = 0;
	float UseVertexColor = 0;
	float Unlit = 0;
	float EmissiveStrength = 0;
	float3 ColorTint = float3( 1, 1, 1 );
	float OpacityScale = 1.0;
	float AlphaTestReference = 0.5;
	float LightmapBoost = 1.25;

	public void Evaluate( SurfaceInput<Varyings> i, inout SurfaceOutput o )
	{
		float4 colorSample = i.Sample( ColorMap, i.Uv, g_sIwWrap );
		float3 albedo = colorSample.rgb * ColorTint * i.VertexTint.rgb;

		if ( HasDetail > 0.5 )
		{
			float3 detail = i.Sample( DetailMap, i.Uv * DetailScale, g_sIwWrap ).rgb;
			albedo = saturate( albedo * ( detail * 2.0 ) );
		}

		if ( UseVertexColor > 0.5 )
		{
			albedo *= SrgbGammaToLinear( i.Varyings.Color.rgb );
		}

		float3 normalWs = i.Normal;
		if ( HasNormal > 0.5 )
		{
			float4 nSample = i.Sample( NormalMap, i.Uv, g_sIwWrap );
			float3 normalTs = IwUnpackNormal( nSample, NormalDxt5Swizzle, NormalStrength );
			normalWs = i.ToWorld( normalTs );
		}
		if ( TwoSided && !i.FrontFace )
		{
			normalWs = -normalWs;
		}

		float4 specSample = HasSpecular > 0.5 ? i.Sample( SpecularMap, i.Uv, g_sIwWrap ) : float4( 0, 0, 0, 0.25 );
		float roughness;
		float metalness;
		IwSpecGlossToPbr( specSample, HasSpecular, albedo, roughness, metalness );

		o.Albedo = albedo;
		o.Normal = normalWs;
		o.Roughness = roughness;
		o.Metalness = metalness;
		o.AmbientOcclusion = 1.0;
		o.Transmission = 0.0;
		o.Opacity = saturate( colorSample.a * OpacityScale * i.VertexTint.a * ( UseVertexColor > 0.5 ? i.Varyings.Color.a : 1.0 ) );
		o.AlphaTestReference = AlphaTestReference;
		o.Emission = float3( 0, 0, 0 );
		o.Unlit = Unlit > 0.5;
		o.Additive = AdditiveBlend;

		if ( Unlit > 0.5 )
		{
			o.Emission = albedo * max( 1.0, EmissiveStrength );
			o.Albedo = float3( 0, 0, 0 );
		}
		else if ( EmissiveStrength > 0.001 )
		{
			o.Emission = albedo * EmissiveStrength;
		}
	}

	public float4 Shade<L : ISurfaceLighting>( SurfaceInput<Varyings> i, L lighting, inout SurfaceOutput o )
	{
		Evaluate( i, o );

		if ( Unlit > 0.5 )
		{
			float3 c = o.Emission;
			if ( o.Fog && lighting.FogEnabled() )
				c = lighting.Fog( c );
			return float4( c, o.Opacity );
		}

		o = lighting.ApplyDecals( o );

		if ( HasLightmap > 0.5 )
		{
			float3 lmPrimary = SrgbGammaToLinear( i.Sample( LightmapPrimary, i.Uv2, g_sIwClamp ).rgb );
			SurfaceLight dyn = lighting.LightMaterial( o );
			float3 baked = o.Albedo * lmPrimary * LightmapBoost;
			float3 lit = baked + dyn.Diffuse * dyn.DiffuseColor * 0.45 + dyn.Specular * 0.85 + dyn.IndirectSpecular * 0.5 + o.Emission;
			if ( o.Fog && lighting.FogEnabled() )
				lit = lighting.Fog( lit );
			return float4( lit, o.Opacity );
		}

		SurfaceLight light = lighting.LightMaterial( o );
		float3 color = light.Color( o );
		if ( o.Fog && lighting.FogEnabled() )
			color = lighting.Fog( color );
		return float4( color, o.Opacity );
	}
}
