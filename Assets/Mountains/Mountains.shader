// Distant mountains (URP, mobile): two texture reads, sun and sky light, distance haze. No shadows.
Shader "Skiing/Mountains (Mobile)"
{
    Properties
    {
        [NoScaleOffset] _ColorMap ("Color", 2D) = "white" {}
        [NoScaleOffset] _ReliefMap ("Relief (RG normal XZ, B occlusion)", 2D) = "gray" {}
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _ShadeColor ("Shade Tint", Color) = (0.80, 0.89, 1.0, 1)
        _SunStrength ("Sun Strength", Range(0, 3)) = 1.2
        _SunTint ("Sun Tint", Color) = (1, 1, 1, 1)
        _SkyStrength ("Sky Light In Shade", Range(0, 4)) = 1.5
        _Wrap ("Light Softness", Range(0, 1)) = 0.12
        _HazeColor ("Haze", Color) = (0.72, 0.81, 0.92, 1)
        _HazeStart ("Haze Start (m)", Range(0, 2000)) = 250
        _HazeDistance ("Haze Distance (m)", Range(500, 20000)) = 5500
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex MountainVertex
            #pragma fragment MountainFragment
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            #define MOUNTAIN_FORWARD
            #include "Mountains.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex MountainVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing
            #include "Mountains.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex MountainVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing
            #include "Mountains.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
