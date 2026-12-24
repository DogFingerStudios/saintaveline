Shader "Sun_Temple/Mountains" {
    Properties {
        _TerrainNormal ("Terrain Normal map (overall)", 2D) = "bump" {}
        _MainTex ("Layer_A Albedo (RGB)", 2D) = "white" {}
        _BumpMap ("LAYER_A Normal", 2D) = "bump" {}
        _baseTiling("LAYER_A Tiling", float ) = 1
        _layer1Tex ("LAYER_B Albedo (RGB) Smoothness (A)", 2D) = "white" {}
        _layer1Norm("LAYER_B Normal", 2D) = "bump" {}
        _layer1Tiling("LAYER_B Tiling", float) = 1
        _BlendMask("BLEND_Mask", 2D) = "white" {}
    }
    CGINCLUDE
        #define _GLOSSYENV 1
        #define UNITY_SETUP_BRDF_INPUT MetallicSetup
    ENDCG
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #define TEMPLE_MOUNTAINS 1
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST, _BumpMap_ST;
            half _BlendMaskInvert, _layer1Tiling, _baseTiling;
        CBUFFER_END
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_layer1Tex); SAMPLER(sampler_layer1Tex);
        TEXTURE2D(_layer1Norm); SAMPLER(sampler_layer1Norm);
        TEXTURE2D(_BlendMask); SAMPLER(sampler_BlendMask);
        TEXTURE2D(_TerrainNormal); SAMPLER(sampler_TerrainNormal);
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
            half3 layerA_albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv_MainTex * _baseTiling ).rgb;
            half3 layerA_normal = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv_BumpMap * _baseTiling));
            half3 terrainNormal = UnpackNormal(SAMPLE_TEXTURE2D(_TerrainNormal, sampler_TerrainNormal, IN.uv_BumpMap));
            half3 layerB_albedo = SAMPLE_TEXTURE2D(_layer1Tex, sampler_layer1Tex, IN.uv_MainTex * _layer1Tiling).rgb;
            half3 layerB_normal = UnpackNormal(SAMPLE_TEXTURE2D(_layer1Norm, sampler_layer1Norm, IN.uv_MainTex * _layer1Tiling));
            half blendMask = SAMPLE_TEXTURE2D(_BlendMask, sampler_BlendMask, IN.uv_MainTex).r;
            half3 blendedAlbedo = lerp(layerB_albedo, layerA_albedo, blendMask);
            half3 blendedNormal = lerp(layerB_normal, layerA_normal, blendMask);
            half3 finalNormal = terrainNormal + half3(blendedNormal.r, blendedNormal.g, 0);
            o.Albedo = blendedAlbedo;
            o.Normal = finalNormal.rgb;
            o.Metallic = 0;
            o.Smoothness = 0;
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
