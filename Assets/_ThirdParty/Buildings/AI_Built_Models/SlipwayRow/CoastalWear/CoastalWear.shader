// AI: Apply waterfront exposure, hull stains and worn edges to the original URP surfaces.
Shader "Saint Aveline/Coastal Wear"
{
    Properties
    {
        [KeywordEnum(Baked, Prop, Hull, Marine)] _Weather("Weather mapping", Float) = 0
        [MainTexture] _BaseMap("Base map", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [Normal] [NoScaleOffset] _BumpMap("Surface grain", 2D) = "bump" {}
        _BumpScale("Relief", Range(0,1)) = 0.4
        [NoScaleOffset] _WearMap("Exposure / abrasion / oxide / smoothness", 2D) = "gray" {}
        _Metallic("Bare metal", Range(0,1)) = 0
        _Smoothness("Unworn smoothness", Range(0,1)) = 0.2
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _Surface("Surface", Float) = 0
        [HideInInspector] _Cutoff("Cutoff", Float) = 0.5
        [HideInInspector] _ZWrite("Depth write", Float) = 1
        [HideInInspector] _AlphaToMask("Alpha to coverage", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "CoastalLit"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex CoastalVertex
            #pragma fragment CoastalFragment
            #pragma shader_feature_local _ _WEATHER_BAKED _WEATHER_PROP _WEATHER_HULL _WEATHER_MARINE
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #define _NORMALMAP 1
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            TEXTURE2D(_WearMap);
            SAMPLER(sampler_WearMap);

            // AI: UV4 stores atlas coordinates and the far corner of the face in original UV units.
            Varyings CoastalVertex(Attributes input, float4 wearUV : TEXCOORD3, out float4 face : TEXCOORD11)
            {
                #if defined(_WEATHER_PROP) || defined(_WEATHER_HULL) || defined(_WEATHER_MARINE)
                    face = input.positionOS;
                #else
                    face = wearUV;
                #endif
                return LitPassVertex(input);
            }

            half4 CoastalFragment(Varyings input, float4 face : TEXCOORD11) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                #ifdef LOD_FADE_CROSSFADE
                    LODFadeCrossFade(input.positionCS);
                #endif

                SurfaceData surface;
                InitializeStandardLitSurfaceData(input.uv, surface);

                #if defined(_WEATHER_PROP) || defined(_WEATHER_HULL) || defined(_WEATHER_MARINE)
                    // AI: Project the existing coastal noise in model space so stains stay attached on ramps.
                    float3 p = face.xyz;
                    float2 projection = float2(p.x + p.y * 0.61, p.z - p.y * 0.43);
                    half salt = SAMPLE_TEXTURE2D(_WearMap, sampler_WearMap, projection * 0.72).r;
                    half scuff = SAMPLE_TEXTURE2D(_WearMap, sampler_WearMap, projection * 3.8).b;
                    half edge = saturate(length(surface.normalTS.xy) * 2.8);
                    half influence = 1.0;
                    half4 wear = half4(0.32 + 0.26 * salt, saturate(scuff - 0.49 + edge * 0.32), 0, 0.12 + 0.17 * scuff);
                    #if defined(_WEATHER_MARINE)
                        // AI: Keep marine enamel scuffs and corrosion fixed to the moving boat and fittings.
                        half recess = 1.0 - smoothstep(0.02, 0.24, dot(surface.albedo, half3(0.21, 0.72, 0.07)));
                        wear.g = 0.0;
                        wear.b = saturate(2.4 * scuff + salt + 0.35 * recess - 2.02) * 0.46;
                        wear.a = saturate(0.22 + salt * 0.24 - wear.b * 0.44);
                        wear.r = 0.39 + salt * 0.16 - recess * 0.04;
                    #elif defined(_WEATHER_HULL)
                        // AI: The dory's local Z points up. Follow the rise of the bow at the gunwale.
                        half height = p.z + (scuff - 0.5) * 0.055;
                        half wet = 1.0 - smoothstep(0.19, 0.31, height);
                        half rim = smoothstep(0.49, 0.58, height - 0.17 * smoothstep(2.05, 3.68, -p.y));
                        surface.albedo *= lerp(half3(0.88, 0.94, 0.94), half3(0.36, 0.45, 0.37), wet);
                        wear.g = saturate(wear.g + rim * scuff * 0.64);
                        wear.a += wet * 0.26 + rim * 0.08;
                        edge = max(edge, rim);
                    #endif
                #else
                    // AI: Limit filtering to padded chart borders and fade out before the distant shell.
                    float2 footprint = fwidth(face.xy) * 4096.0;
                    float span = max(footprint.x, footprint.y);
                    float mip = log2(clamp(span, 1.0, 2.0));
                    half4 wear = SAMPLE_TEXTURE2D_LOD(_WearMap, sampler_WearMap, face.xy, mip);
                    half influence = step(0.00001, face.x) * (1.0 - smoothstep(1.5, 5.0, span));
                    float2 border = min(input.uv, face.zw - input.uv) * 2.6;
                    // AI: Offset pub UVs use only baked edge wear, marked by a negative extent.
                    half edge = face.z < 0.0 ? 0.0 : 1.0 - smoothstep(0.0, 0.026, min(border.x, border.y));
                #endif
                half grain = dot(surface.normalTS.xy, half2(0.74, -0.68));
                half abrasion = saturate(wear.g * (0.62 + edge + grain * 2.0)) * influence;
                half rust = saturate(wear.b * (0.84 + edge * 0.3 + grain)) * influence;

                half3 timber = half3(0.32, 0.225, 0.145) * (0.74 + grain + wear.r);
                half3 oxide = lerp(half3(0.074, 0.032, 0.016), half3(0.24, 0.085, 0.032), wear.r);
                surface.albedo = lerp(surface.albedo, timber, abrasion);
                surface.albedo = lerp(surface.albedo, oxide, rust);
                surface.albedo *= lerp(1.0, 2.0 * wear.r, influence);
                surface.metallic *= 1.0 - rust;
                surface.smoothness = lerp(surface.smoothness, saturate(wear.a + grain * 0.14), influence);

                InputData lighting;
                InitializeInputData(input, surface.normalTS, lighting);
                InitializeBakedGIData(input, lighting);
                half4 color = UniversalFragmentPBR(lighting, surface);
                return half4(MixFog(color.rgb, lighting.fogCoord), 1.0);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
        UsePass "Universal Render Pipeline/Lit/Meta"
        UsePass "Universal Render Pipeline/Lit/MotionVectors"
    }
    FallBack Off
}
