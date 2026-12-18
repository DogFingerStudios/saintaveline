Shader "Sun_Temple/WindowGlass" {
    Properties {
        _MainTex ("Albedo (RGB) Glass Mask(A)", 2D) = "white" {}
        [NoScaleOffset]_RoughnessTexture ("Roughness (R)", 2D) = "white" {}
        [Normal][NoScaleOffset]_BumpMap ("Normal", 2D) = "bump" {}
        [NoScaleOffset]_Emission("Emission(RGB)", 2d) = "black" {}
        _EmissionIntensity("Emission Intensity", range(0, 8)) = 0
        _EmissionVertexMask("Emission Vertex Mask", range(0, 1)) = 0
        _Reflection("Reflection (CUBE)", CUBE) = ""{}
        _SkyColor("Sky Color (RGB)", color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue" = "Geometry" "ForceNoShadowCasting" = "True" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #define TEMPLE_WINDOWGLASS 1
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST, _BumpMap_ST;
            half _EmissionIntensity, _EmissionVertexMask;
            half3 _SkyColor;
        CBUFFER_END
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_Emission); SAMPLER(sampler_Emission);
        TEXTURE2D(_RoughnessTexture); SAMPLER(sampler_RoughnessTexture);
        TEXTURECUBE(_Reflection); SAMPLER(sampler_Reflection);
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
            half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv_MainTex);
            half3 normal = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv_MainTex));
            half roughness = SAMPLE_TEXTURE2D(_RoughnessTexture, sampler_RoughnessTexture, IN.uv_MainTex).r;
            half emissionMask = lerp(0, 1, pow(IN.color.r, 4));
            half3 emission = SAMPLE_TEXTURE2D(_Emission, sampler_Emission, IN.uv_MainTex).rgb * emissionMask * _EmissionIntensity * _SkyColor;
            half fresnel = 1.0 - saturate(dot (normalize(IN.viewDir), normal));
            o.Normal = normal;
            half3 reflection = SAMPLE_TEXTURECUBE(_Reflection, sampler_Reflection, IN.worldRefl).rgb;
            reflection = reflection * (1 - roughness * 2) * pow(fresnel, 2);
            o.Albedo = color.rgb;
            o.Emission = emission.rgb + saturate(reflection);
            o.Metallic = 0;
            o.Smoothness = roughness;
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
