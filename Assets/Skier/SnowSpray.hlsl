#ifndef SNOW_SPRAY_INCLUDED
#define SNOW_SPRAY_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
#include "SnowLighting.hlsl"

CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
    half _Grain;
    half _Brightness;
    half _SkyLight;
    float _NearFade;
CBUFFER_END

TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

struct Attributes
{
    float4 positionOS : POSITION;
    half4 color       : COLOR;
#if defined(_GRAIN)
    float2 uv         : TEXCOORD0;
#else
    float4 uv         : TEXCOORD0; // xy this frame, zw next frame
    float blend       : TEXCOORD1;
#endif
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    half4 color       : TEXCOORD0;
    half3 sky         : TEXCOORD1;
#if defined(_GRAIN)
    float2 uv         : TEXCOORD2;
#else
    float4 uv         : TEXCOORD2;
    half4 sun         : TEXCOORD3; // xyz sun in view, w frame blend
#endif
};

Varyings SprayVertex(Attributes input)
{
    Varyings output = (Varyings)0;
    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionCS = TransformWorldToHClip(positionWS);
    output.uv = input.uv;
    output.color = input.color * _BaseColor;
    output.color.a *= half(saturate((distance(positionWS, GetCameraPositionWS()) - 0.7) / _NearFade));
    output.sky = SampleSH(half3(0.0, 1.0, 0.0)) * _SkyLight;
#if !defined(_GRAIN)
    output.sun = half4(SunInView(_MainLightPosition.xyz), input.blend);
#endif
    return output;
}

half4 SprayFragment(Varyings input) : SV_Target
{
    half3 sunColor = _MainLightColor.rgb * _Brightness;
#if defined(_GRAIN)
    // A small round ball of snow, brighter on top.
    half2 p = half2(input.uv * 2.0 - 1.0);
    half alpha = saturate((half(1.0) - dot(p, p)) * half(1.8)) * input.color.a;
    half3 color = input.color.rgb * (sunColor * (half(0.85) + half(0.15) * p.y) + input.sky);
#else
    half4 puff = lerp(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv.xy),
                      SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv.zw), input.sun.w);
    half alpha = puff.a * input.color.a;
    half3 color = LightFlyingSnow(puff.rgb, puff.a, sunColor, input.sky, input.sun.xyz, input.color.rgb);
#endif
    return half4(BlendDistanceFog(color, input.positionCS), alpha);
}
#endif
