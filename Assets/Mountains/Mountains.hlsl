#ifndef MOUNTAINS_INCLUDED
#define MOUNTAINS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
#if defined(MOUNTAIN_FORWARD)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
#endif

CBUFFER_START(UnityPerMaterial)
    half4 _Tint;
    half4 _ShadeColor;
    half4 _HazeColor;
    half4 _SunTint;
    half _SkyStrength;
    half _SunStrength;
    half _Wrap;
    float _HazeStart;
    float _HazeDistance;
CBUFFER_END

TEXTURE2D(_ColorMap);  SAMPLER(sampler_ColorMap);
TEXTURE2D(_ReliefMap); SAMPLER(sampler_ReliefMap);

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float2 uv         : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 uv         : TEXCOORD0;
    half3 normalWS    : TEXCOORD1;
    half haze         : TEXCOORD2;
    UNITY_VERTEX_OUTPUT_STEREO
};

Varyings MountainVertex(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionCS = TransformWorldToHClip(positionWS);
    output.normalWS = half3(TransformObjectToWorldNormal(input.normalOS));
    output.uv = input.uv;
    float range = max(distance(positionWS, GetCameraPositionWS()) - _HazeStart, 0.0);
    output.haze = half(1.0 - exp(-range / _HazeDistance));
    return output;
}

#if defined(MOUNTAIN_FORWARD)
half4 MountainFragment(Varyings input) : SV_Target
{
    half3 albedo = SAMPLE_TEXTURE2D(_ColorMap, sampler_ColorMap, input.uv).rgb * _Tint.rgb;
    half3 relief = SAMPLE_TEXTURE2D(_ReliefMap, sampler_ReliefMap, input.uv).rgb;

    // The map holds world-space normals, so the model should not be rotated.
    half3 normal;
    normal.xz = relief.rg * half(2.0) - half(1.0);
    normal.y = sqrt(saturate(half(1.0) - dot(normal.xz, normal.xz)));

    Light light = GetMainLight();
    half lit = saturate((dot(normal, light.direction) + _Wrap) / (half(1.0) + _Wrap));
    half3 color = light.color * _SunTint.rgb * (_SunStrength * lit * lerp(half(1.0), relief.b, half(0.5)))
        + SampleSH(normal) * (relief.b * _SkyStrength) * lerp(_ShadeColor.rgb, half3(1.0, 1.0, 1.0), lit);
    color = lerp(color * albedo, _HazeColor.rgb, input.haze);
    return half4(BlendDistanceFog(color, input.positionCS), 1.0);
}
#endif

half DepthFragment(Varyings input) : SV_Target
{
    return input.positionCS.z;
}

half4 DepthNormalsFragment(Varyings input) : SV_Target
{
    return half4(PackNormalWSToTexture(normalize(input.normalWS)), 0.0);
}
#endif
