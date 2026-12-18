Shader "Sun_Temple/Decal_Puddle" {
    Properties {
    	 _Color ("Color", Color) = (0.5, 0.5, 0.5, 0)
         _Mask("Mask (R)", 2D) = "black" {}
         _MaskFade("Mask Fade", range(0, 1)) = 0
        _BumpMap("Normal (RGB)", 2D) = "bump"{}
        _Roughness("Roughness", range(0, 1)) = 0
        _ScrollSpeed("ScrollSpeed", range(0, 4)) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Offset -1, -1
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #define TEMPLE_DECAL_PUDDLE 1
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST, _BumpMap_ST;
            half4 _Color;
            half _MaskFade, _Roughness, _ScrollSpeed ;
        CBUFFER_END
        TEXTURE2D(_Mask); SAMPLER(sampler_Mask);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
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
            half scrollY = _ScrollSpeed * _Time.x;
            half2 uv1 = IN.uv_BumpMap + half2(scrollX, scrollY);
            half2 uv2 = IN.uv_BumpMap - half2(scrollX, scrollY);
            half3 albedo = _Color.rgb;
            half3 normal_a = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv1));
            half3 normal_b = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv2));
            half3 normalCombined = normal_a + normal_b;
            half alpha = SAMPLE_TEXTURE2D(_Mask, sampler_Mask, IN.uv_MainTex).r;
            o.Albedo = albedo.rgb;
            o.Metallic = _Color.a;
            o.Normal = normalCombined;
            o.Smoothness = saturate(1 - _Roughness);
            o.Alpha = lerp(alpha, 0, _MaskFade);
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
    }
}
