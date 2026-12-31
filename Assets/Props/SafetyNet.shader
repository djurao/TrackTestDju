// Orange safety net (URP, mobile): one texture read, see-through between the cords.
// The net mesh has a front and a back, so only one side is drawn at a time.
Shader "Skiing/Safety Net (Mobile)"
{
    Properties
    {
        [NoScaleOffset] _BaseMap ("Net (A = cord)", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Glow ("Light Through Cord", Range(0, 1)) = 0.45
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Name "SafetyNet"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex NetVertex
            #pragma fragment NetFragment
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "SafetyNet.hlsl"
            ENDHLSL
        }
    }
}
