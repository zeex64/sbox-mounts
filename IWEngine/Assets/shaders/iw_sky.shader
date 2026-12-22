// Call of Duty (IW Engine / T6) unlit skybox dome surface shader.
import sbox.surface.v1;

SamplerState g_sIwSkyWrap < Filter( ANISOTROPIC ); MaxAniso( 8 ); AddressU( WRAP ); AddressV( WRAP ); >;

[VertexLayout( VertexLayout.Common )]
public struct IwSky : ISurface
{
	[Srgb] Texture2D ColorMap;
	float3 ColorTint = float3( 1, 1, 1 );
	float Exposure = 1.15;

	public void Evaluate( SurfaceInput<NoVaryings> i, inout SurfaceOutput o )
	{
		float3 c = i.Sample( ColorMap, i.Uv, g_sIwSkyWrap ).rgb * ColorTint * Exposure;
		o.Albedo = float3( 0, 0, 0 );
		o.Emission = c;
		o.Normal = i.Normal;
		o.Roughness = 1.0;
		o.Metalness = 0.0;
		o.AmbientOcclusion = 1.0;
		o.Transmission = 0.0;
		o.Opacity = 1.0;
		o.Unlit = true;
		o.Fog = false;
	}
}
