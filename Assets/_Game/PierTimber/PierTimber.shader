// AI: Shade the main pier decks and stairs with worn board edges, salt deposits and tidal staining.
Shader "Saint Aveline/Pier Timber"
{
    Properties
    {
        [MainTexture] _BaseMap("Timber", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (0.91,0.91,0.91,1)
        _BumpScale("Grain strength", Range(0,2)) = 0.86
        _Smoothness("Dry smoothness", Range(0,1)) = 0.15
        [Toggle(_PIER_STAIRS)] _Stairs("Stair treads", Float) = 0
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _Surface("Surface", Float) = 0
        [HideInInspector] _ZWrite("Depth", Float) = 1
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"
        }
        Pass
        {
            Name "PierForward"
            Tags
            {
                "LightMode"="UniversalForwardOnly"
            }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitPassVertex
            #pragma fragment PierFragment
            #pragma shader_feature_local_fragment _PIER_STAIRS
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            // AI: Return interpolated noise and its slope across the grain for bump lighting.
            float2 TimberNoise(float2 coord)
            {
                float2 cell = floor(coord);
                float2 f = frac(coord);
                float2 t = f*f*(3.0-2.0*f);
                uint2 id = asuint(int2(cell));
                uint4 bits = (id.x + uint4(0,1,0,1))*1597334677u ^
                             (id.y + uint4(0,0,1,1))*3812015801u;
                bits = (bits ^ (bits >> 16)) * 2246822519u;
                float4 h = float4(bits >> 8) * (1.0/16777216.0);
                float2 row = lerp(h.xy,h.zw,t.y);
                return float2(lerp(row.x,row.y,t.x),6.0*f.x*(1.0-f.x)*(row.y-row.x));
            }

            half4 PierFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 p = GetAbsolutePositionWS(input.positionWS);
                float3 n = normalize(input.normalWS);
                // AI: Both static piers run north-south. The stair modules turn 90 degrees.
                float3 x = float3(1,0,0);
                float3 y = float3(0,1,0);
                float3 z = float3(0,0,1);
                #ifdef _PIER_STAIRS
                    float3 across = x;
                    float3 along = z;
                #else
                    float3 across = z;
                    float3 along = x;
                #endif
                bool top = abs(n.y) > max(abs(n.x),abs(n.z));
                float3 u = top ? across : (abs(n.x) > abs(n.z) ? z : x);
                float3 v = top ? along : y;
                float2 metres = float2(dot(p,u), dot(p,v));
                float2 footprint = fwidth(metres);
                float2 grainPos = metres;
                float seam = 0;
                float lip = 0;
                float tone = 1;
                #ifndef _PIER_STAIRS
                    // AI: Break the broad solid decking into courses without changing collision.
                    float board = metres.x / 0.26;
                    float width = max(fwidth(board),0.0001);
                    float seed = frac(sin(floor(board+0.5) * 17.13) * 437.2);
                    float fade = 1 - smoothstep(0.18,0.85,width);
                    seam = top ? (1 - smoothstep(0.006,0.016 + width,abs(frac(board)-0.5))) * fade : 0;
                    // AI: Abrade only the thin timber edges bordering the dark board gaps.
                    lip = top ? (1 - smoothstep(0.016, 0.085, abs(frac(board) - 0.5))) * fade : 0;
                    tone = top ? 1 + (seed-0.5)*0.32*fade : 1;
                    grainPos.y += top ? seed * 3.7 : 0;
                #endif
                // AI: Keep the imported atlas UVs separate from the world-space weathering.
                half3 source = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,input.uv).rgb;
                half luma = dot(source,half3(0.2126,0.7152,0.0722));
                half3 wood = lerp(luma.xxx,source,0.12) * 0.68 + 0.066;

                // AI: Warp the fibres with broad stains and fade fine detail below pixel size.
                float patchiness = TimberNoise(metres*float2(2.7,1.6)).x;
                grainPos.x += (patchiness-0.5)*0.045;
                float2 coarse = TimberNoise(grainPos*float2(37,2.8));
                float2 fine = TimberNoise(grainPos*float2(175,9.5));
                float2 fadeGrain = 1-smoothstep(0.28,1.0,footprint.x*float2(37,175));
                float2 variation = (float2(coarse.x,fine.x)-0.5)*fadeGrain;
                half stain = smoothstep(0.33,0.85,patchiness + variation.x*0.22);
                half split = smoothstep(0.22,0.45,-variation.y-0.3*variation.x);
                wood *= (1 + dot(variation,float2(0.42,0.52)) - 0.36*split) * (1-0.30*stain);
                half value = wood.g;
                float slope = dot(float2(coarse.y,fine.y)*fadeGrain,float2(0.10,0.23));
                // AI: BaseWaterTable in Game.unity is at world Y -5 metres.
                float height = p.y + 5.0 + (value-0.18)*0.85 + 0.07*sin(p.x*7+p.z*5);
                half damp = 1 - smoothstep(0.1,1.55,height);
                half algae = (1 - smoothstep(0.07,0.59,height)) * saturate(0.9-wood.r);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = wood * _BaseColor.rgb * tone * (1-0.53*damp);
                surface.albedo *= lerp(half3(1,1,1),half3(0.42,0.84,0.38),algae);
                surface.smoothness = saturate(_Smoothness + 0.36*damp + (value-0.2)*0.3 - stain*0.04 - seam*0.12);
                surface.occlusion = 1-0.65*seam;
                surface.albedo *= 1-0.68*seam;
                // AI: Dry salt collects above the wet band and worn grain catches light on treads.
                half salt = saturate(1.0 - abs(height - 0.88) * 3.2) * stain;
                half rubbed = saturate(lip + 0.48 * split) * (1.0 - seam) * (1.0 - damp);
                surface.albedo = lerp(surface.albedo, half3(0.38, 0.31, 0.23), rubbed * patchiness * 0.52);
                surface.albedo += half3(0.057, 0.054, 0.047) * salt;
                surface.smoothness = saturate(surface.smoothness + 0.10 * rubbed - 0.08 * salt);
                surface.alpha = 1;
                surface.normalTS = half3(0,0,1);
                InputData lighting;
                InitializeInputData(input,surface.normalTS,lighting);
                lighting.normalWS = normalize(n - slope*_BumpScale*u);
                InitializeBakedGIData(input,lighting);
                half4 color = UniversalFragmentPBR(lighting,surface);
                return half4(MixFog(color.rgb,lighting.fogCoord),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
        UsePass "Universal Render Pipeline/Lit/Meta"
        UsePass "Universal Render Pipeline/Lit/MotionVectors"
    }
}
