// HEADER: Description = "Frostbite equirectangular panorama sky";

#include "sbox/pass.slangh"
Mode( Forward );

#include "sbox/system.slangh"
#include "sbox/shading.slangh"
#include "sbox/math.slangh"
#include "sbox/sky.slangh"

struct VertexInput
{
	float4 vPositionOs : POSITION < Semantic( PosXyz ); >;
};

struct PixelInput
{
	float3 vDirection : TEXCOORD0;
	float4 vPositionPs : SV_Position;
};

[shader( "vertex" )] PixelInput MainVs( const VertexInput i )
{
	PixelInput o;
	o.vDirection = ComputeSkyLookupInterpolant( i.vPositionOs.xyz, false );
	o.vPositionPs = Position3WsToPs( g_vCameraPositionWs + i.vPositionOs.xyz * (g_flNearPlane + g_flFarPlane) );
	return o;
}

BoolAttribute( sky, true );
CreateInputTexture2D( SkyTexture, Srgb, 8, "", "", "Texture", Default3( 0.5, 0.7, 0.95 ) );
CreateTexture2D( g_tSkyTexture ) < Channel( RGB, Box( SkyTexture ), Srgb ); OutputFormat( BC7 ); SrgbRead( true ); >;
float3 g_vTint < Attribute( "SkyTint" ); Default3( 1, 1, 1 ); >;
float g_flExposure < Default( 1.0 ); Range( 0.1, 4.0 ); >;

RenderState( CullMode, NONE );
RenderState( DepthWriteEnable, false );
RenderState( DepthEnable, true );
RenderState( DepthFunc, GREATER_EQUAL );

[shader( "pixel" )] float4 MainPs( PixelInput i ) : SV_Target0
{
	float3 d = normalize( i.vDirection );
	const float PI = 3.14159265359;
	float u = atan2( d.y, d.x ) / ( 2.0 * PI ) + 0.5;
	float v = acos( clamp( d.z, -1.0, 1.0 ) ) / PI;
	float3 col = g_tSkyTexture.SampleLevel( g_sAniso, float2( u, v ), 0 ).rgb;
	return float4( col * g_flExposure * g_vTint, 1 );
}
