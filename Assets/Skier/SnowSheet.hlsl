#ifndef SNOW_SHEET_INCLUDED
#define SNOW_SHEET_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#if defined(SHEET_SHADOW)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
#else
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
#endif
#include "SnowLighting.hlsl"

CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
    half _Brightness;
    half _SkyLight;
    half _Softness;
    half _Opacity;
    float _NearFade;
    half _ShadowAmount;
CBUFFER_END

TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

struct Attributes
{
    float4 positionOS : POSITION;
    float4 uv         : TEXCOORD0; // xy texture, z opacity, w how far it is torn (0..1)
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float4 uv         : TEXCOORD0;
    half3 sky         : TEXCOORD1;
    half3 sun         : TEXCOORD2;
};

half SheetDensity(half3 map, half torn)
{
    // The higher the value in G, the longer the snow there holds together.
    return smoothstep(torn, torn + _Softness, map.g + half(0.10) * map.b);
}

Varyings SheetVertex(Attributes input)
{
    Varyings output;
    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionCS = TransformWorldToHClip(positionWS);
    output.uv = input.uv;
    output.uv.z *= saturate((distance(positionWS, GetCameraPositionWS()) - 0.5) / _NearFade);
    output.sky = SampleSH(half3(0.0, 1.0, 0.0)) * _SkyLight;
    output.sun = SunInView(_MainLightPosition.xyz);
    return output;
}

#if !defined(SHEET_SHADOW)
half4 SheetFragment(Varyings input) : SV_Target
{
    half3 map = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv.xy).rgb;
    half density = SheetDensity(map, half(input.uv.w));
    half light = saturate(map.r + map.b * half(0.15));
    half3 color = LightFlyingSnow(half3(light, light, light), density, _MainLightColor.rgb * _Brightness, input.sky, input.sun, _BaseColor.rgb);
    return half4(BlendDistanceFog(color, input.positionCS), density * half(input.uv.z) * _Opacity);
}
#else
float3 _LightDirection;

Varyings SheetShadowVertex(Attributes input)
{
    Varyings output = (Varyings)0;
    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, _LightDirection, _LightDirection)));
    output.uv = input.uv;
    return output;
}

half4 SheetShadowFragment(Varyings input) : SV_Target
{
    half3 map = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv.xy).rgb;
    clip(SheetDensity(map, half(input.uv.w)) * half(input.uv.z) - (half(1.05) - _ShadowAmount));
    return 0;
}
#endif
#endif
