Shader "Sun_Temple/Clouds" {
	Properties {
		_Color ("Main Color", Color) = (1,1,1,1)
		_MainTex ("Base (RGB) Gloss (A)", 2D) = "white" {}
		_DistortionTexture("Distortion Texture", 2D) = "black" {}
		_DistortionIntensity("Distortion Intensity", range(0, 1)) = 0.5
		_ScrollSpeed("Scroll Speed", float)	= 0.5
	}
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Overlay" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend OneMinusDstColor One
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #define TEMPLE_CLOUDS 1
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST, _BumpMap_ST;
            half _ScrollSpeed, _DistortionIntensity;
            half4 _Color;
        CBUFFER_END
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        TEXTURE2D(_DistortionTexture); SAMPLER(sampler_DistortionTexture);
        struct Input
        {
            float2 uv_MainTex, uv_BumpMap;
            half4 color;
            half3 viewDir, worldRefl;
        };
        struct TempleSurface
        {
            half3 Albedo, Normal, Emission;
            half Alpha, Metallic, Smoothness;
        };
        void surf(Input IN, inout TempleSurface o)
        {
            half scrollX = _ScrollSpeed * _Time.x;
            half2 uv_scrolled = IN.uv_MainTex + half2(scrollX, 0);
            half distortion = SAMPLE_TEXTURE2D(_DistortionTexture, sampler_DistortionTexture, uv_scrolled).r;
            half uv_distorted_x = (distortion * _DistortionIntensity * 0.1) - 0.05;
            half2 uv_distorted_xy = IN.uv_MainTex + half2(uv_distorted_x, 0);
            half3 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv_distorted_xy).rgb;
            half3 finalAlbedo =  col * _Color.rgb;
            o.Albedo = saturate(finalAlbedo);
        }
        ENDHLSL
        Pass
        {
            Name "UniversalForwardOnly"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex TempleVertex
            #pragma fragment TempleFragment
            #pragma multi_compile_instancing
            #include "TemplePass.hlsl"
            ENDHLSL
        }
    }
}
