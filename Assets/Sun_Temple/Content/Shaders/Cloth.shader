Shader "Sun_Temple/Cloth" {
    Properties {
        _MainTex ("Layer_A Albedo (RGB)", 2D) = "white" {}
        _SelfIllum("Self Illumination", range(0, 1)) = 0
        [NoScaleOffset] _DetailAlbedo ("DETAIL_Albedo", 2D) = "grey" {}
        _DetailTiling("DETAIL_Tiling", float) = 2
        _WaveFreq("Wave Frequency", float) = 20
        _WaveHeight("Wave Height", float) = 0.1
        _WaveScale("Wave Scale", float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #define TEMPLE_CLOTH 1
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST, _BumpMap_ST;
            half _DetailTiling;
            half _SelfIllum;
            half _WaveFreq, _WaveHeight, _WaveScale;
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
            half4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv_MainTex );
            half3 detailAlbedo = SAMPLE_TEXTURE2D(_DetailAlbedo, sampler_DetailAlbedo, IN.uv_MainTex * _DetailTiling).r * detailScale;
            albedo.rgb = albedo.rgb * detailAlbedo;
            o.Albedo = albedo.rgb;
            o.Emission = albedo.rgb * _SelfIllum;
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
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex TempleVertex
            #pragma fragment TempleFragment
            #pragma multi_compile_instancing
            #define TEMPLE_SHADOW 1
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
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
