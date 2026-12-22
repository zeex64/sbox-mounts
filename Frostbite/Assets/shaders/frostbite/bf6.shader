import sbox.surface.v1;

public struct Bf6Varyings
{
	public float4 Color : COLOR0;
}

[Stream( Stream.Color )]
public struct Bf6Standard : ISurface
{
	typealias Varyings = Bf6Varyings;

	[Feature, AlphaTest] bool AlphaTest;
	[Feature, Blend( BlendMode.Alpha )] bool Translucent;
	[Feature, TwoSided] bool RenderBackfaces;

	[Srgb, TextureAttribute( "RepresentativeTexture" )] Texture2D Color;
	Texture2D Normal;
	Texture2D WoMap;
	Texture2D OpacityMap;
	Texture2D OcclusionMap;
	[Srgb] Texture2D Emission;

	// AlbedoMode: 0 = RGB plain (_c/_cu), 1 = RGB + Smoothness in A (_cs), 2 = RGB + Alpha in A (_ca/_co), 3 = RGB + Metalness in A (_cm)
	float AlbedoMode = 0.0;
	// NormalMode: 0 = RG normal (_n/_nx/_nvt/_nov/_nxt/_nv), 1 = RG normal + Metalness in B (_nmt/_nm),
	// 2 = RG normal + Smoothness in B + Metalness in A (_nsm), 3 = RG normal + Smoothness in B (_ns/_nts),
	// 4 = RG normal + Metalness in B + AO in A (_nma)
	float NormalMode = 0.0;

	bool UseNormalMap;
	bool UseWoOcclusion;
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
	float Roughness = 0.55;
	float OcclusionStrength = 0.85;
	float AlphaTestReference = 0.45;

	public void Evaluate( SurfaceInput<Varyings> i, inout SurfaceOutput o )
	{
		float2 uv = i.Uv * TexCoordTransform.xy + TexCoordTransform.zw;
		float4 colSample = i.Sample( Color, uv );

		// Apply Frostbite 0.5-centered TintColor multiplier (TintColor == (1,1,1) for neutral/untinted surfaces)
		float3 albedo = saturate( colSample.rgb * TintColor ) * MainColor.rgb * i.VertexTint.rgb;
		float rough = Roughness;
		float metal = Metalness;
		float ao = 1.0;
		float alpha = MainColor.a * i.VertexTint.a;

		// Unpack BF6 Albedo alpha channel based on texture suffix convention
		if ( AlbedoMode > 0.5 && AlbedoMode < 1.5 )
		{
			// _cs: Alpha stores Frostbite Smoothness (remapped slightly so matte concrete/plaster never looks wet)
			rough = clamp( 1.0 - colSample.a * 0.82, 0.14, 0.96 );
		}
		else if ( AlbedoMode > 1.5 && AlbedoMode < 2.5 )
		{
			// _ca / _co: Alpha stores opacity cutout
			alpha *= colSample.a;
		}
		else if ( AlbedoMode > 2.5 )
		{
			// _cm: Alpha stores per-pixel metalness
			metal = saturate( colSample.a );
		}

		// Unpack BF6 Normal + packed PBR channels (_nmt / _nsm / _nm / _ns / _nts / _nma / _n)
		float3 worldN = i.Normal;
		if ( UseNormalMap && NormalStrength != 0 )
		{
			float4 nSample = i.Sample( Normal, uv );
			float3 n = ComputeNormalFromRGTexture( nSample.rg ) * float3( NormalStrength, NormalStrength, 1.0 );
			worldN = i.ToWorld( n );
			o.Normal = worldN;

			if ( NormalMode > 0.5 && NormalMode < 1.5 )
			{
				// _nmt / _nm: B channel carries per-pixel metalness
				metal = saturate( nSample.b );
			}
			else if ( NormalMode > 1.5 && NormalMode < 2.5 )
			{
				// _nsm: B = Smoothness, A = Metalness
				rough = clamp( 1.0 - nSample.b * 0.82, 0.14, 0.96 );
				metal = saturate( nSample.a );
			}
			else if ( NormalMode > 2.5 && NormalMode < 3.5 )
			{
				// _ns / _nts: B = Smoothness
				rough = clamp( 1.0 - nSample.b * 0.82, 0.14, 0.96 );
			}
			else if ( NormalMode > 3.5 )
			{
				// _nma: B = Metalness, A = Ambient Occlusion
				metal = saturate( nSample.b );
				ao = min( ao, lerp( 1.0, saturate( nSample.a ), OcclusionStrength ) );
			}
		}

		// BF6 _wo (Wear + Occlusion): Alpha channel holds baked Ambient Occlusion
		if ( UseWoOcclusion && OcclusionStrength != 0 )
		{
			float woAo = i.Sample( WoMap, uv ).a;
			ao = min( ao, lerp( 1.0, saturate( woAo ), OcclusionStrength ) );
		}

		if ( UseOcclusionMap && OcclusionStrength != 0 )
		{
			float occ = i.Sample( OcclusionMap, uv ).r;
			ao = min( ao, lerp( 1.0, saturate( occ ), OcclusionStrength ) );
		}

		if ( UseOpacityMap )
		{
			alpha = i.Sample( OpacityMap, uv ).r * i.VertexTint.a;
		}

		// Foliage matte roughness floor so vegetation never looks like glossy plastic
		if ( IsFoliage )
		{
			rough = max( rough, 0.56 );
			metal = 0.0;
		}

		// Physically based Schlick Fresnel grazing boost for glass, canopies, windshields, & water
		if ( UseFresnelGlass && Translucent )
		{
			float ndotv = saturate( abs( dot( normalize( worldN ), i.View ) ) );
			float fresnel = pow( 1.0 - ndotv, 4.0 );
			alpha = saturate( lerp( alpha, 0.90, fresnel * 0.82 ) );
			rough = min( rough, 0.10 );
		}

		o.Albedo = albedo;
		o.Roughness = clamp( rough, 0.06, 0.96 );
		o.Metalness = saturate( metal );
		o.AmbientOcclusion = clamp( ao, 0.18, 1.0 );
		o.Opacity = (AlphaTest || Translucent) ? saturate( alpha ) : 1.0;
		o.AlphaTestReference = AlphaTestReference;

		if ( UseEmissionMap )
			o.Emission = i.Sample( Emission, uv ).rgb * EmissionColor;
		else
			o.Emission = EmissionColor;
	}
}
