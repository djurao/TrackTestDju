#ifndef SAFETY_NET_INCLUDED
#define SAFETY_NET_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"

CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
    half _Glow;
CBUFFER_END

TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float2 uv         : TEXCOORD0;
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 uv         : TEXCOORD0;
    half3 light       : TEXCOORD1;
};

Varyings NetVertex(Attributes input)
{
    Varyings output;
    output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
    output.uv = input.uv;
    half3 normal = half3(TransformObjectToWorldNormal(input.normalOS));
    Light light = GetMainLight();
    half facing = dot(normal, light.direction);
    output.light = light.color * max(saturate(facing), saturate(-facing) * _Glow + _Glow * half(0.4)) + SampleSH(normal);
    return output;
}

half4 NetFragment(Varyings input) : SV_Target
{
    half4 net = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
    return half4(BlendDistanceFog(net.rgb * input.light, input.positionCS), net.a);
}
#endif
