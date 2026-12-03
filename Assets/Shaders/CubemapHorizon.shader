Shader "Custom/CubemapHorizon"
{
    Properties
    {
        _Tex ("Cubemap", Cube) = "" {}
        _YawSpan ("Yaw Span", Float) = 2.6
        _LatMin ("Lat Min", Float) = -0.02
        _LatMax ("Lat Max", Float) = 1.05
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "PreviewType" = "Skybox"
        }

        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Name "Universal2D"
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CubemapHorizon.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "SRPDefaultUnlit"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CubemapHorizon.hlsl"
            ENDHLSL
        }
    }
}
