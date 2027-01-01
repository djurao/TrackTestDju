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

        [NoScaleOffset] _WindMap ("Wind Erosion (RG slope, B height)", 2D) = "gray" {}

        [Header(Colors)]
        _SnowColor ("Deep Snow", Color) = (0.95, 0.96, 0.98, 1)
        _RaceColor ("Race Snow", Color) = (0.85, 0.885, 0.93, 1)
        _ShadeColor ("Shade Tint", Color) = (0.80, 0.89, 1.0, 1)
        _IceColor ("Ice", Color) = (0.75, 0.83, 0.91, 1)

        [Header(Zones)]
        _RaceWidth ("Race Snow Width (without gates)", Range(0, 1)) = 0.6
        _EdgeSoftness ("Border Softness", Range(0.01, 0.3)) = 0.035
        _EdgeWobble ("Border Wobble", Range(0, 0.5)) = 0.06
        _BankStrength ("Snowbank Height", Range(0, 2)) = 0.9

        [Header(Deep Snow)]
        _DriftSize ("Drift Tile Size (m)", Range(5, 80)) = 30
        _DriftStrength ("Drift Strength", Range(0, 2)) = 1.5
        _MacroSize ("Long Drift Size (m)", Range(40, 600)) = 210
        _MacroStrength ("Long Drift Strength", Range(0, 2)) = 0.6
        _DetailSize ("Grain Tile Size (m)", Range(0.5, 10)) = 3
        _DetailStrength ("Grain Strength", Range(0, 2)) = 0.7
        _PowderAmount ("Loose Powder On Race Snow", Range(0, 1)) = 0

        [Header(Wind Erosion On Deep Snow)]
        _WindAmount ("Wind Coverage", Range(0, 1)) = 0.5
        _WindStrength ("Wind Relief", Range(0, 2)) = 0.9
        _WindAngle ("Wind Direction", Range(0, 360)) = 30
        _WindSize ("Wind Tile Size (m)", Range(4, 60)) = 22
        _WindBend ("Pattern Bend (m)", Range(0, 12)) = 1.3
        _WindPatchSoftness ("Patch Softness", Range(0.02, 0.5)) = 0.1
        _WindCrust ("Crust Color And Sheen", Range(0, 1)) = 0.7

        [Header(Race Snow)]
        [Toggle(_GROOMED)] _Groomed ("Groomed Lines", Float) = 1
        _GroomAcross ("Tiles Across Piste", Float) = 48
        _GroomAlong ("Tiles Per V Unit", Float) = 26
        _GroomStrength ("Line Strength", Range(0, 2)) = 0.22
        _RaceGrain ("Race Snow Grain", Range(0, 1)) = 0.06
        _RaceSheen ("Race Snow Sheen", Range(0, 1)) = 0.28

        [Header(Ice)]
        _MaskSize ("Patch Tile Size (m)", Range(20, 400)) = 130
        _IceAmount ("Ice Amount", Range(0, 1)) = 0.32
        _IceSteep ("Extra Ice On Steeps", Range(0, 1)) = 0.3
        _IceGloss ("Ice Gloss", Range(0, 2)) = 0.8

        [Header(Light)]
        _SunStrength ("Sun Strength", Range(0, 3)) = 1.2
        _SunTint ("Sun Tint", Color) = (1, 1, 1, 1)
        _SkyStrength ("Sky Light In Shade", Range(0, 4)) = 1.5
        _Wrap ("Light Softness", Range(0, 1)) = 0.12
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
            #pragma shader_feature_local_fragment _GROOMED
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
