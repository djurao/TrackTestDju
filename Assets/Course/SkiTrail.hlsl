#ifndef SKI_TRAIL_INCLUDED
#define SKI_TRAIL_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

CBUFFER_START(UnityPerMaterial)
    half4 _TrackColor;
    half _Strength;
    half _Relief;
    half _Contrast;
    float _FadeDistance;
CBUFFER_END

TEXTURE2D(_ReliefMap); SAMPLER(sampler_ReliefMap);

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float4 tangentOS  : TANGENT;
    float2 uv         : TEXCOORD0;
    float2 strength   : TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 uv         : TEXCOORD0;
    half3 light       : TEXCOORD1; // x: sun along the trail, y: sun across it, z: strength
    UNITY_VERTEX_OUTPUT_STEREO
};

Varyings TrailVertex(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionCS = TransformWorldToHClip(positionWS);
    output.uv = input.uv;

    float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
    float3 along = TransformObjectToWorldDir(input.tangentOS.xyz);
    float3 outward = -cross(normalWS, along) * (input.tangentOS.w * GetOddNegativeScale());
    float3 sun = _MainLightPosition.xyz;
    float fade = saturate(2.0 - 2.0 * distance(positionWS, GetCameraPositionWS()) / _FadeDistance);
    output.light = half3(dot(along, sun), dot(outward, sun), input.strength.x * fade * _Strength);
    return output;
}

half4 TrailFragment(Varyings input) : SV_Target
{
    half3 map = SAMPLE_TEXTURE2D(_ReliefMap, sampler_ReliefMap, input.uv).rgb * half(2.0) - half(1.0);
    // Slopes facing the sun get brighter, slopes facing away darker.
    half lit = half(1.0) - dot(map.rg, input.light.xy) * _Relief + map.b * _Contrast;
    // Cuts pick up a cold tint, piled-up snow stays white.
    half3 tint = lerp(half3(1.0, 1.0, 1.0), _TrackColor.rgb, saturate(map.b * half(-4.0)));
    return half4(lerp(half3(1.0, 1.0, 1.0), saturate(lit * half(0.5)) * half(2.0) * tint, input.light.z) * half(0.5), 1.0);
}
#endif
