import sbox.surface.v1;

public struct StandardVaryings
{
	public float4 Color : COLOR0;
}

[Stream( Stream.Color )]
public struct Standard : ISurface
{
	typealias Varyings = StandardVaryings;

	[Feature, AlphaTest] bool AlphaTest;
	[Feature, Blend( BlendMode.Alpha )] bool Translucent;
	[Feature, Blend( BlendMode.Additive )] bool Additive;
	[Feature, TwoSided] bool RenderBackfaces;
	bool Unlit;

	[Srgb, TextureAttribute( "RepresentativeTexture" )] Texture2D Color;
	Texture2D Normal;
	Texture2D MaskMap;
	Texture2D OpacityMap;
	Texture2D OcclusionMap;
	[Srgb] Texture2D Emission;

	bool UseNormalMap;
	bool UseMaskMap;
	bool UseOpacityMap;
	bool UseOcclusionMap;
	bool UseEmissionMap;
	bool UseVertexColor;
	bool UseFresnelGlass;
	bool IsFoliage;

	float4 TexCoordTransform = float4( 1, 1, 0, 0 );
	float4 MainColor = 1;
	float3 TintColor = float3( 1, 1, 1 );
	float3 EmissionColor;
	float NormalStrength = 1.0;
	float Metalness = 0.0;
	float Roughness = 0.5;
	float OcclusionStrength = 1.0;
	float AlphaTestReference = 0.5;

	float3 SampleNormal( SurfaceInput<Varyings> i, float2 uv )
	{
		float4 packed = i.Sample( Normal, uv );
		// Frostbite normal maps are typically BC5 (RG) or RGBA where RG holds XY normal.
		return ComputeNormalFromRGTexture( packed.rg );
	}

	public void Evaluate( SurfaceInput<Varyings> i, inout SurfaceOutput o )
	{
		float2 uv = i.Uv * TexCoordTransform.xy + TexCoordTransform.zw;
		float4 texSample = i.Sample( Color, uv );
		float4 color = float4( saturate( texSample.rgb * TintColor ), texSample.a ) * MainColor;
		if ( UseVertexColor )
			color *= i.Varyings.Color;

		float3 worldN = i.Normal;
		if ( UseNormalMap && NormalStrength != 0 )
		{
			float3 n = SampleNormal( i, uv ) * float3( NormalStrength, NormalStrength, 1 );
			worldN = i.ToWorld( n );
			o.Normal = worldN;
		}

		float alpha = UseOpacityMap ? i.Sample( OpacityMap, uv ).r : color.a;
		float metal = Metalness;
		float rough = Roughness;
		float ao = 1.0;

		if ( UseMaskMap )
		{
			// Frostbite Skate _msk / _msk_ta channel layout: R=Metalness, G=Smoothness (1-Roughness), B=AO
			float4 mask = i.Sample( MaskMap, uv );
			metal = saturate( mask.r );
			rough = saturate( 1.0 - mask.g );
			ao = saturate( mask.b );
		}

		if ( UseOcclusionMap && OcclusionStrength != 0 )
		{
			ao = min( ao, lerp( 1.0, i.Sample( OcclusionMap, uv ).r, OcclusionStrength ) );
		}

		if ( IsFoliage )
		{
			rough = max( rough, 0.56 );
			metal = 0.0;
		}

		if ( UseFresnelGlass && Translucent )
		{
			float ndotv = saturate( abs( dot( normalize( worldN ), i.View ) ) );
			float fresnel = pow( 1.0 - ndotv, 4.0 );
			alpha = saturate( lerp( alpha, 0.90, fresnel * 0.82 ) );
			rough = min( rough, 0.10 );
		}

		o.Albedo = color.rgb * i.VertexTint.rgb;
		o.Opacity = i.VertexTint.a * (AlphaTest || Translucent || Additive ? saturate( alpha ) : 1);
		o.AlphaTestReference = AlphaTestReference;
		o.Metalness = Unlit ? 0 : saturate( metal );
		o.Roughness = clamp( rough, 0.06, 0.96 );
		o.AmbientOcclusion = clamp( ao, 0.18, 1.0 );

		if ( UseEmissionMap )
			o.Emission = i.Sample( Emission, uv ).rgb * EmissionColor;
		else
			o.Emission = EmissionColor;

		o.Unlit = Unlit;
		o.Additive = Additive;
	}
}
