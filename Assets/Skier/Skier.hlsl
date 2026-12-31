#ifndef SKIER_INCLUDED
#define SKIER_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
#if defined(SKIER_FORWARD)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
#elif defined(SKIER_SHADOW)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
#endif

CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
    float _InFront;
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
    float3 positionWS : TEXCOORD0;
    half3 normalWS    : TEXCOORD1;
    float2 uv         : TEXCOORD2;
};

Varyings SkierVertex(Attributes input)
{
    Varyings output;
    output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionCS = TransformWorldToHClip(output.positionWS);
    output.normalWS = half3(TransformObjectToWorldNormal(input.normalOS));
    output.uv = input.uv;

    // Same place on screen, but with the depth of a point a little closer to the camera.
    float3 toCamera = GetCameraPositionWS() - output.positionWS;
    float cameraDistance = length(toCamera);
    float pull = min(_InFront, cameraDistance * 0.25);
    float4 closer = TransformWorldToHClip(output.positionWS + toCamera / max(cameraDistance, 0.001) * pull);
    if (closer.w > 0.01)
        output.positionCS.z = closer.z / closer.w * output.positionCS.w;
    return output;
}

#if defined(SKIER_FORWARD)
half4 SkierFragment(Varyings input) : SV_Target
{
    half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
    half3 normal = normalize(input.normalWS);
    float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS, false);
    Light light = GetMainLight(shadowCoord, true, false);
    half shadow = lerp(light.shadowAttenuation, half(1.0), GetMainLightShadowFade(input.positionWS));
    half lit = saturate(dot(normal, light.direction)) * shadow;
    // Light bounced up from the snow keeps the shaded side readable.
    half3 bounce = light.color * (half(0.10) * saturate(half(0.6) - normal.y * half(0.5)));
    half3 color = albedo * (light.color * lit + SampleSH(normal) + bounce);
    return half4(BlendDistanceFog(color, input.positionCS), 1.0);
}
#endif

#if defined(SKIER_SHADOW)
float3 _LightDirection;
float3 _LightPosition;

float4 ShadowVertex(Attributes input) : SV_POSITION
{
    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
#if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
    float3 lightDirection = normalize(_LightPosition - positionWS);
#else
    float3 lightDirection = _LightDirection;
#endif
    return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirection)));
}

half4 ShadowFragment() : SV_Target
{
    return 0;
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
