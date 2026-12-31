#ifndef SKI_TRAIL_INCLUDED
#define SKI_TRAIL_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

CBUFFER_START(UnityPerMaterial)
    half4 _GrooveColor;
    half _Strength;
    half _RimStrength;
    float _FadeDistance;
CBUFFER_END

struct Attributes
{
    float4 positionOS : POSITION;
    float2 uv         : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    half2 uv          : TEXCOORD0; // y: strength including distance fade
    UNITY_VERTEX_OUTPUT_STEREO
};

Varyings TrailVertex(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionCS = TransformWorldToHClip(positionWS);
    float fade = saturate(2.0 - 2.0 * distance(positionWS, GetCameraPositionWS()) / _FadeDistance);
    output.uv = half2(input.uv.x, input.uv.y * fade * _Strength);
    return output;
}

half4 TrailFragment(Varyings input) : SV_Target
{
    half across = abs(input.uv.x * half(2.0) - half(1.0));
    half groove = half(1.0) - smoothstep(half(0.35), half(0.7), across);
    half rim = smoothstep(half(0.55), half(0.78), across) * (half(1.0) - smoothstep(half(0.8), half(1.0), across));
    half3 tint = lerp(half3(1.0, 1.0, 1.0), _GrooveColor.rgb, groove) + rim * _RimStrength;
    return half4(lerp(half3(1.0, 1.0, 1.0), tint, input.uv.y) * half(0.5), 1.0);
}
#endif
