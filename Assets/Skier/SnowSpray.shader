// Flying snow (URP, mobile): one texture read. Lit from the sun side, blue on the shaded side,
// so white spray still shows up against white snow. Fades out right in front of the camera.
Shader "Skiing/Snow Spray (Mobile)"
{
    Properties
    {
        [NoScaleOffset] _BaseMap ("Puffs (2 x 2, R light, A density)", 2D) = "white" {}
        _BaseColor ("Lit Snow", Color) = (1, 1, 1, 1)
        _ShadeColor ("Shaded Snow", Color) = (0.30, 0.43, 0.64, 1)
        _Brightness ("Brightness", Range(0, 2)) = 0.55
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
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "SnowSpray.hlsl"
            ENDHLSL
        }
    }
}
