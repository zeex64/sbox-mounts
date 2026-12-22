import sbox.surface.v1;

public struct MecVaryings
{
	public float4 Color : COLOR0;
}

[Stream( Stream.Color )]
public struct MecStandard : ISurface
{
	typealias Varyings = MecVaryings;

	[Feature, AlphaTest] bool AlphaTest;
	[Feature, Blend( BlendMode.Alpha )] bool Translucent;
	[Feature, TwoSided] bool RenderBackfaces;

	[Srgb, TextureAttribute( "RepresentativeTexture" )] Texture2D Color;
	Texture2D Normal;
	Texture2D RsmMap;
	Texture2D OpacityMap;
	Texture2D OcclusionMap;
	[Srgb] Texture2D Emission;

	// AlbedoMode: 0 = RGB plain (_d), 1 = RGB + AO in A (_dao), 2 = RGB + Alpha in A (_da)
	float AlbedoMode = 0.0;
	// NormalMode: 0 = RG normal (_n), 1 = RG normal + Smoothness/Roughness in B (_nrs)
	float NormalMode = 0.0;

	bool UseNormalMap;
	bool UseRsmMap;
	bool UseOpacityMap;
	bool UseOcclusionMap;
	bool UseEmissionMap;
	bool UseFresnelGlass;
	bool IsFoliage;

	float4 TexCoordTransform = float4( 1, 1, 0, 0 );
	float4 MainColor = 1;
	float3 TintColor = float3( 1, 1, 1 );
	float3 EmissionColor;
	float NormalStrength = 1.0;
	float Metalness = 0.0;
	float Roughness = 0.45;
	float OcclusionStrength = 0.85;
	float AlphaTestReference = 0.45;

	public void Evaluate( SurfaceInput<Varyings> i, inout SurfaceOutput o )
	{
		float2 uv = i.Uv * TexCoordTransform.xy + TexCoordTransform.zw;
		float4 colSample = i.Sample( Color, uv );

		float3 albedo = saturate( colSample.rgb * TintColor ) * MainColor.rgb * i.VertexTint.rgb;
		float rough = Roughness;
		float metal = Metalness;
		float ao = 1.0;
		float alpha = MainColor.a * i.VertexTint.a;

		if ( AlbedoMode > 0.5 && AlbedoMode < 1.5 )
		{
			// _dao: Alpha holds baked Ambient Occlusion
			ao = min( ao, lerp( 1.0, saturate( colSample.a ), OcclusionStrength ) );
		}
		else if ( AlbedoMode > 1.5 )
		{
			// _da: Alpha holds cutout opacity
			alpha *= colSample.a;
		}

		float3 worldN = i.Normal;
		if ( UseNormalMap && NormalStrength != 0 )
		{
			float4 nSample = i.Sample( Normal, uv );
			float3 n = ComputeNormalFromRGTexture( nSample.rg ) * float3( NormalStrength, NormalStrength, 1.0 );
			worldN = i.ToWorld( n );
			o.Normal = worldN;

			if ( NormalMode > 0.5 )
			{
				// _nrs: B channel stores Smoothness (convert to Roughness)
				rough = clamp( 1.0 - nSample.b * 0.88, 0.10, 0.95 );
			}
		}

		if ( UseRsmMap )
		{
			// Mirror's Edge Catalyst _rsm PBR mask: R = Smoothness/Roughness, G = Specular/Reflectance (or AO), B = Metalness
			// In MEC Frostbite 3 PBR, _rsm packs: R = Reflectance/AO, G = Smoothness, B = Metalness
			float4 rsm = i.Sample( RsmMap, uv );
			rough = clamp( 1.0 - rsm.g * 0.90, 0.08, 0.95 );
			metal = saturate( rsm.b );
			ao = min( ao, lerp( 1.0, clamp( rsm.r * 1.15, 0.25, 1.0 ), OcclusionStrength * 0.65 ) );
		}

		if ( UseOcclusionMap && OcclusionStrength != 0 )
		{
			ao = min( ao, lerp( 1.0, saturate( i.Sample( OcclusionMap, uv ).r ), OcclusionStrength ) );
		}

		if ( UseOpacityMap )
		{
			alpha = i.Sample( OpacityMap, uv ).r * i.VertexTint.a;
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
			alpha = saturate( lerp( alpha, 0.90, fresnel * 0.85 ) );
			rough = min( rough, 0.08 );
		}

		o.Albedo = albedo;
		o.Roughness = clamp( rough, 0.06, 0.96 );
		o.Metalness = saturate( metal );
		o.AmbientOcclusion = clamp( ao, 0.22, 1.0 );
		o.Opacity = (AlphaTest || Translucent) ? saturate( alpha ) : 1.0;
		o.AlphaTestReference = AlphaTestReference;

		if ( UseEmissionMap )
			o.Emission = i.Sample( Emission, uv ).rgb * EmissionColor;
		else
			o.Emission = EmissionColor;
	}
}
