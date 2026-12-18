Shader "Sun_Temple/VertexBlend" {
    Properties {
        _Color("BASE Tint (RGB), Tint Fade (A)", Color) = (0.5, 0.5, 0.5, 0)
        _MainTex ("BASE Albedo (RGB) Tint Mask (A)", 2D) = "white" {}
        [Normal]_BumpMap ("BASE Normal (RGB)", 2D) = "bump" {}
        _Roughness("BASE Roughness", range(0,1)) = 1
        [NoScaleOffset] _layer1Tex ("LAYER_B Albedo (RGB)", 2D) = "white" {}
        [Normal][NoScaleOffset] _layer1Norm("LAYER_B Normal (RGB)", 2D) = "bump" {}
        _layer1Tiling("LAYER_B Tiling", float) = 1
        _layer1Rough("LAYER_B Roughness", range(0, 1)) = 1
        [NoScaleOffset] _BlendMask("BLEND_Mask (R)", 2D) = "white" {}
        _BlendTile("BLEND_Tiling", float) = 1
        _Choke ("BLEND_Choke", Range(0, 60) ) = 15
        _Crisp ("BLEND_Crispyness", range(1, 20)) = 5
        [NoScaleOffset] _DetailAlbedo ("DETAIL_Albedo (R)", 2D) = "grey" {}
        [Normal][NoScaleOffset] _DetailNormal ("DETAIL_Normal (RGB)", 2D) = "bump" {}
        _DetailNormalStrength ("DETAIL_Normal Strength", Range(0,1)) = 0.4
        _DetailTiling("DETAIL_Tiling", float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #define TEMPLE_VERTEXBLEND 1
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST, _BumpMap_ST;
            half4 _Color, _layer1Color, _SelfIlum;
            half _Choke, _Crisp, _BlendInvert, _BlendTile, _DetailNormalStrength, _DetailTiling, _layer1Tiling, _Roughness, _layer1Rough;
        CBUFFER_END
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_DetailAlbedo); SAMPLER(sampler_DetailAlbedo);
        TEXTURE2D(_DetailNormal); SAMPLER(sampler_DetailNormal);
        TEXTURE2D(_layer1Tex); SAMPLER(sampler_layer1Tex);
        TEXTURE2D(_layer1Norm); SAMPLER(sampler_layer1Norm);
        TEXTURE2D(_BlendMask); SAMPLER(sampler_BlendMask);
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
            half4 main = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv_MainTex);
            main = lerp(main, _Color, main.a * _Color.a);
            half3 normal = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv_BumpMap));
            half3 layer1Albedo = SAMPLE_TEXTURE2D(_layer1Tex, sampler_layer1Tex, IN.uv_MainTex * _layer1Tiling).rgb;
            half3 layer1Normal = UnpackNormal(SAMPLE_TEXTURE2D(_layer1Norm, sampler_layer1Norm, IN.uv_MainTex * _layer1Tiling));
            half blendMask = SAMPLE_TEXTURE2D(_BlendMask, sampler_BlendMask, IN.uv_MainTex * _BlendTile).r;
            blendMask = clamp(blendMask, .2, .9);
            half detailAlbedo = SAMPLE_TEXTURE2D(_DetailAlbedo, sampler_DetailAlbedo, IN.uv_MainTex * _DetailTiling).r;
            half3 detailNormal = UnpackNormal(SAMPLE_TEXTURE2D(_DetailNormal, sampler_DetailNormal, IN.uv_MainTex * _DetailTiling));
            half blend = (IN.color.r * blendMask) * _Choke;
            blend = pow(abs(blend), _Crisp);
            blend = saturate(blend);
            half3 blendedAlbedo = lerp(layer1Albedo, main.rgb, blend);
            blendedAlbedo = blendedAlbedo * (detailAlbedo * detailScale);
            half3 blendedNormal = lerp(layer1Normal, normal, blend);
            blendedNormal = blendedNormal + (detailNormal * half3(_DetailNormalStrength, _DetailNormalStrength, 0));
            half blendedSmoothness = lerp(_layer1Rough, _Roughness, blend);
            o.Albedo = blendedAlbedo;
            o.Smoothness = saturate(1 - blendedSmoothness);
            o.Metallic = 0;
            o.Normal = blendedNormal.rgb;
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
