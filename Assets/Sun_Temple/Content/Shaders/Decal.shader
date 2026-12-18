Shader "Sun_Temple/Decal" {
    Properties {
    	 _Color ("Color Tint (RGB), Fade (A)", Color) = (0.5, 0.5, 0.5, 0)
        _MainTex ("Albedo (RGB), Alpha (A)", 2D) = "white" {}
        _Cutoff("Alpha Cutoff", range(0, 1)) = 0.7
        [NoScaleOffset] _DetailAlbedo ("DETAIL_Albedo", 2D) = "grey" {}
        _DetailTiling("DETAIL_Tiling", float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue" = "AlphaTest" "RenderType" = "TransparentCutout"  "ForceNoShadowCasting" = "True" }
        Offset -1, -1
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #define TEMPLE_DECAL 1
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST, _BumpMap_ST;
            half4 _Color;
            half _Cutoff, _DetailTiling ;
        CBUFFER_END
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        TEXTURE2D(_DetailAlbedo); SAMPLER(sampler_DetailAlbedo);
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
            #if defined(UNITY_COLORSPACE_GAMMA)
                const half detailScale = 2.0h;
            #else
                const half detailScale = 4.59479h;
            #endif
            half4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv_MainTex);
            half3 detailAlbedo = SAMPLE_TEXTURE2D(_DetailAlbedo, sampler_DetailAlbedo, IN.uv_MainTex * _DetailTiling).r * detailScale;
            albedo.rgb = albedo.rgb * _Color.rgb * detailAlbedo;
            half alphaMask = albedo.a * detailAlbedo.r * _Color.a;
            clip(alphaMask - _Cutoff);
            o.Albedo = lerp(_Color.rgb, albedo.rgb, alphaMask);
            o.Alpha = alphaMask;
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
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "TemplePass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex TempleVertex
            #pragma fragment TempleFragment
            #pragma multi_compile_instancing
            #define TEMPLE_DEPTH 1
            #include "TemplePass.hlsl"
            ENDHLSL
        }
    }
}
