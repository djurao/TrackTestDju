#ifndef SNOW_SPRAY_INCLUDED
#define SNOW_SPRAY_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"

CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
    half4 _ShadeColor;
    half _Brightness;
    float _NearFade;
CBUFFER_END

TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

struct Attributes
{
    float4 positionOS : POSITION;
    half4 color       : COLOR;
    float2 uv         : TEXCOORD0;
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 uv         : TEXCOORD0;
    half4 color       : TEXCOORD1;
    half height       : TEXCOORD2; // -1 bottom .. 1 top of the puff on screen
};

Varyings SprayVertex(Attributes input)
{
    Varyings output;
    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionCS = TransformWorldToHClip(positionWS);
    output.uv = input.uv;
    output.color = input.color;
    float cameraDistance = distance(positionWS, GetCameraPositionWS());
    output.color.a *= half(saturate((cameraDistance - 0.7) / _NearFade));
    output.height = half(input.uv.y * 2.0 - 1.0);
    return output;
}

half4 SprayFragment(Varyings input) : SV_Target
{
    half4 puff = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
    Light light = GetMainLight();
    // Dense parts near the lit side are bright, thin and low parts pick up sky blue.
    half lit = saturate(puff.r * half(1.25) - half(0.12) + input.height * half(0.18));
    half3 color = lerp(_ShadeColor.rgb, _BaseColor.rgb, lit) * input.color.rgb;
    color *= light.color * _Brightness + SampleSH(half3(0.0, 1.0, 0.0)) * half(0.8);
    return half4(BlendDistanceFog(color, input.positionCS), puff.a * input.color.a);
}
#endif
