// Flying snow puffs (URP, mobile). Plays two simulated snow bursts of 8 frames, blended for smooth motion,
// and lights them from the real sun direction. With "Single Grain" it draws round grains without a texture.
Shader "Skiing/Snow Spray (Mobile)"
{
    Properties
    {
        [NoScaleOffset] _BaseMap ("Burst frames (RGB light, A density)", 2D) = "white" {}
        [Toggle(_GRAIN)] _Grain ("Single Grain", Float) = 0
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Brightness ("Sun Brightness", Range(0, 2)) = 0.48
        _SkyLight ("Sky Brightness", Range(0, 2)) = 1
        _NearFade ("Fade Near Camera (m)", Range(0.1, 6)) = 2
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" "IgnoreProjector" = "True" }

        Pass
        {
            Name "SnowSpray"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex SprayVertex
            #pragma fragment SprayFragment
            #pragma shader_feature_local _GRAIN
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "SnowSpray.hlsl"
            ENDHLSL
        }
    }
}
