// Carved ski trail, drawn as a thin ribbon just above the snow (URP, mobile).
// UV.x runs across the ribbon, UV.y holds the strength (0 at faded ends).
// 2x multiply blend: 0.5 leaves the snow unchanged, so sun and shadows still come from the snow below.
Shader "Skiing/Ski Trail (Mobile)"
{
    Properties
    {
        _GrooveColor ("Groove", Color) = (0.55, 0.66, 0.80, 1)
        _Strength ("Strength", Range(0, 1)) = 0.75
        _RimStrength ("Bright Rim", Range(0, 0.5)) = 0.12
        _FadeDistance ("Fade Distance (m)", Range(10, 400)) = 160
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-100" }

        Pass
        {
            Name "SkiTrail"
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor SrcColor, Zero One
            ZWrite Off
            Cull Off
            Offset -1, -2

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex TrailVertex
            #pragma fragment TrailFragment
            #pragma multi_compile_instancing
            #include "SkiTrail.hlsl"
            ENDHLSL
        }
    }
}
