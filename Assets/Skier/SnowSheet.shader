// The sheet of snow that peels off a ski edge (URP, mobile). Starts closed at the ski and tears into
// streaks and grains as it ages. Casts a shadow on the piste.
Shader "Skiing/Snow Sheet (Mobile)"
{
    Properties
    {
        [NoScaleOffset] _BaseMap ("Sheet (R light, G holds together, B grains)", 2D) = "gray" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Brightness ("Sun Brightness", Range(0, 2)) = 0.48
        _SkyLight ("Sky Brightness", Range(0, 2)) = 1
        _Softness ("Tear Softness", Range(0.02, 0.6)) = 0.26
        _Opacity ("Opacity", Range(0, 1)) = 0.9
        _NearFade ("Fade Near Camera (m)", Range(0.1, 6)) = 1.5
        _ShadowAmount ("Shadow Amount", Range(0, 1)) = 0.55
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+9" "IgnoreProjector" = "True" }

        Pass
        {
            Name "SnowSheet"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex SheetVertex
            #pragma fragment SheetFragment
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "SnowSheet.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex SheetShadowVertex
            #pragma fragment SheetShadowFragment
            #define SHEET_SHADOW
            #include "SnowSheet.hlsl"
            ENDHLSL
        }
    }
}
