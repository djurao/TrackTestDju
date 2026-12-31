// Mobile snow for ski pistes (URP).
// UV0 must run across the piste in U (0..1) and down the piste in V, as on GOS_Track.
// Lighting: main directional light + shadows + ambient probe + fog. No additional lights or lightmaps.
Shader "Skiing/Snow Track (Mobile)"
{
    Properties
    {
        [Header(Maps)]
        [NoScaleOffset] _DetailMap ("Powder (RG slope, B glints, A height)", 2D) = "gray" {}
        [NoScaleOffset] _GroomMap ("Groomed (RG slope, B height)", 2D) = "gray" {}
        [NoScaleOffset] _MaskMap ("Mask (R ice, G powder, B tint)", 2D) = "gray" {}

        [Header(Colors)]
        _SnowColor ("Snow", Color) = (0.93, 0.95, 0.98, 1)
        _ShadeColor ("Shade Tint", Color) = (0.80, 0.89, 1.0, 1)
        _IceColor ("Ice", Color) = (0.83, 0.90, 0.95, 1)

        [Header(Powder)]
        _DetailSize ("Tile Size (m)", Range(0.5, 10)) = 3
        _DetailStrength ("Bump Strength", Range(0, 2)) = 0.7
        _PowderAmount ("Loose Powder On Piste", Range(0, 1)) = 0.35
        _EdgePowder ("Powder At Edges", Range(0, 1)) = 0.8

        [Header(Groomed Lines)]
        _GroomAcross ("Tiles Across Piste", Float) = 48
        _GroomAlong ("Tiles Per V Unit", Float) = 26
        _GroomStrength ("Line Strength", Range(0, 2)) = 0.8

        [Header(Ice)]
        _MaskSize ("Patch Tile Size (m)", Range(20, 400)) = 130
        _IceAmount ("Ice Amount", Range(0, 1)) = 0.3
        _IceSteep ("Extra Ice On Steeps", Range(0, 1)) = 0.3
        _IceGloss ("Ice Gloss", Range(0, 2)) = 0.8

        [Header(Light)]
        _Wrap ("Light Softness", Range(0, 1)) = 0.3
        [Toggle(_SPARKLE)] _Sparkle ("Sparkle", Float) = 1
        _SparkleStrength ("Sparkle Strength", Range(0, 8)) = 3
        _SparkleDistance ("Sparkle Distance (m)", Range(2, 80)) = 25
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex SnowVertex
            #pragma fragment SnowFragment

            #pragma shader_feature_local_fragment _SPARKLE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing

            #define SNOW_FORWARD
            #include "SnowTrack.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            #define SNOW_SHADOW
            #include "SnowTrack.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing

            #define SNOW_DEPTH
            #include "SnowTrack.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing

            #define SNOW_DEPTH
            #include "SnowTrack.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
