// Ski trails, drawn as ribbons just above the snow (URP, mobile).
// UV0: relief atlas. UV1.x: strength, 0 at faded ends. Mesh V falls towards the outside of the turn.
// 2x multiply blend: 0.5 leaves the snow unchanged, so snow color and shadows show through.
Shader "Skiing/Ski Trail (Mobile)"
{
    Properties
    {
        [NoScaleOffset] _ReliefMap ("Relief (R along, G across, B brightness)", 2D) = "gray" {}
        _TrackColor ("Cut Snow Tint", Color) = (0.86, 0.94, 1.0, 1)
        _Strength ("Strength", Range(0, 1)) = 1
        _Relief ("Relief", Range(0, 2)) = 0.8
        _Contrast ("Brightness Contrast", Range(0, 2)) = 1
        _FadeDistance ("Fade Distance (m)", Range(10, 400)) = 220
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
