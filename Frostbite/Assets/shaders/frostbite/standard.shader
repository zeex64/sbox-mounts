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

	float4 TexCoordTransform = float4( 1, 1, 0, 0 );
	float4 MainColor = 1;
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
		float4 color = i.Sample( Color, uv ) * MainColor;
		if ( UseVertexColor )
			color *= i.Varyings.Color;

		if ( UseNormalMap && NormalStrength != 0 )
		{
			float3 n = SampleNormal( i, uv ) * float3( NormalStrength, NormalStrength, 1 );
			o.Normal = i.ToWorld( n );
		}

		float alpha = UseOpacityMap ? i.Sample( OpacityMap, uv ).r : color.a;
		o.Albedo = color.rgb * i.VertexTint.rgb;
		o.Opacity = i.VertexTint.a * (AlphaTest || Translucent || Additive ? alpha : 1);
		o.AlphaTestReference = AlphaTestReference;

		float metal = Metalness;
		float rough = Roughness;
		float ao = 1.0;

		if ( UseMaskMap )
		{
			// Frostbite Skate _msk channel layout: R=Metalness, G=Smoothness (1-Roughness), B=AO
			float4 mask = i.Sample( MaskMap, uv );
			metal = saturate( mask.r );
			rough = saturate( 1.0 - mask.g );
			ao = saturate( mask.b );
		}

		if ( UseOcclusionMap && OcclusionStrength != 0 )
		{
			ao = lerp( 1.0, i.Sample( OcclusionMap, uv ).r, OcclusionStrength );
		}

		o.Metalness = Unlit ? 0 : metal;
		o.Roughness = rough;
		o.AmbientOcclusion = ao;

		if ( UseEmissionMap )
			o.Emission = i.Sample( Emission, uv ).rgb * EmissionColor;
		else
			o.Emission = EmissionColor;

		o.Unlit = Unlit;
		o.Additive = Additive;
	}
}
