// AI: Blend traffic, moss, roof runoff and windblown sand into the harbor ground.
Shader "Saint Aveline/Harbor/Shore Blend"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Shingle", 2D) = "white" {}
        [NoScaleOffset] _GrassMap("Grass", 2D) = "white" {}
        [NoScaleOffset] _Coverage("Ground weights", 2D) = "black" {}
        [NoScaleOffset] _Variation("Coastal variation", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitPassVertex
            #pragma fragment MarginFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #define _SURFACE_TYPE_TRANSPARENT 1
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            TEXTURE2D(_Coverage);
            SAMPLER(sampler_Coverage);
            TEXTURE2D(_GrassMap);
            SAMPLER(sampler_GrassMap);
            TEXTURE2D(_Variation);
            SAMPLER(sampler_Variation);

            half4 MarginFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 metres = input.uv * float2(320, 60);
                half4 weights = SAMPLE_TEXTURE2D(_Coverage, sampler_Coverage, input.uv);
                half grain = SAMPLE_TEXTURE2D(_Variation, sampler_Variation, metres * 0.29).r;
                half3 gravel = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, metres * 0.51).rgb;
                half3 moss = SAMPLE_TEXTURE2D(_GrassMap, sampler_GrassMap, metres * 0.72).rgb;
                half3 sand = (gravel * 0.64h + 0.19h) * half3(1, 0.78h, 0.52h);
                half3 soil = lerp(gravel * half3(0.68h, 0.61h, 0.53h), sand, weights.a);
                soil = lerp(soil, moss * half3(0.39h, 0.43h, 0.28h), weights.g);
                half opacity = saturate(dot(weights, half4(0.76h, 0.85h, 0.78h, 0.7h)) * (0.65h + grain));
                opacity *= 1 - smoothstep(54, 94, distance(GetCameraPositionWS(), input.positionWS));

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = soil * (1 - 0.82h * weights.b);
                surface.occlusion = 1;
                surface.normalTS = half3(0, 0, 1);
                surface.alpha = 1;
                surface.smoothness = 0.1h + 0.37h * weights.b;
                InputData lighting;
                InitializeInputData(input, surface.normalTS, lighting);
                InitializeBakedGIData(input, lighting);
                half4 color = UniversalFragmentPBR(lighting, surface);
                return half4(MixFog(color.rgb, lighting.fogCoord), opacity);
            }
            ENDHLSL
        }
    }
}
