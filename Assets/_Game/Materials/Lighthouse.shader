Shader "Saint Aveline/Coastal Lighthouse"
{
    Properties
    {
        _BaseMap("Weathering", 2D) = "white" {}
        _BaseColor("Limewash", Color) = (0.92,0.90,0.83,1)
        _Stripe("Signal red", Color) = (0.72,0.13,0.08,1)
        [HideInInspector] _BeaconDirection("Beacon direction", Vector) = (0,0,0,0)
        _Cull("Cull", Float) = 2
        _Cutoff("Cutoff", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        Pass
        {
            Name "Lighthouse"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _Stripe;
                float4 _BeaconDirection;
            CBUFFER_END

            struct Varyings
            {
                float4 clipPosition : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 local : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half3 localNormal : TEXCOORD3;
                half fog : TEXCOORD4;
                half3 vertexLighting : TEXCOORD5;
            };

            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL)
            {
                Varyings o;
                o.local = position;
                o.localNormal = normal;
                o.world = TransformObjectToWorld(position);
                o.clipPosition = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                o.fog = ComputeFogFactor(o.clipPosition.z);
                o.vertexLighting = VertexLighting(o.world, o.normal);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // AI: The source OBJ is Z-up and its original UVs collapse at the lantern.
                float3 p = i.local;
                float h = p.z;
                float2 radial = p.xy - float2(-2.524,-4.094);
                float radius = length(radial);
                float2 direction = radial / max(radius,0.001);
                half3 weights = pow(abs(i.localNormal),4.0);
                weights /= max(dot(weights,half3(1,1,1)),0.001);
                float3 uv = p / float3(6,6,3);
                half grain = dot(weights,half3(
                    SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv.yz).r,
                    SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv.xz).r,
                    SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv.xy).r));
                half iron = 0;
                half glass = 0;
                half3 paint = _BaseColor.rgb;
                if ((h > 11 && h < 17) || (h > 26 && h < 32) || (h > 48.3 && h < 53.6))
                {
                    paint = _Stripe.rgb;
                }
                if (h < 3.9 || (h > 41.9 && h < 48.3) || h >= 53.6)
                {
                    iron = 1;
                }
                // AI: Glazed lantern panes between the gallery and the roof.
                if (h > 43.25 && h < 48.05 && radius < 4.32)
                {
                    float sector = atan2(radial.y,radial.x)*2.546479;
                    glass = step(0.065,abs(frac(sector+0.5)-0.5));
                }
                float lateral = min(abs(radial.x),abs(radial.y));
                if ((h > 9.4 && h < 16.2 && radial.y < -5.9 && abs(radial.x)<1.82)
                    || (h > 23.95 && h < 30.75 && radial.x > 5.6 && abs(radial.y)<1.82)
                    || (h > 36.7 && h < 41.85 && lateral < 1.05 && radius > 4.22))
                {
                    iron = 1;
                    glass = step(0.91,abs(dot(direction,i.localNormal.xy)));
                }
                if (h < 9.16 && radial.x < -6.6 && abs(radial.y)<3.36)
                {
                    iron = 0;
                    paint = half3(.115,.055,.027);
                }
                paint = lerp(paint,half3(.044,.057,.062),iron);
                paint = lerp(paint,half3(.052,.14,.19),glass);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = paint * lerp(clamp(.43+grain*1.48,.46,1.16),1,glass);
                if (h > 43.25 && h < 48.05 && radius < 4.32)
                {
                    float3 outward = TransformObjectToWorldDir(float3(direction,0));
                    float alignment = saturate(dot(outward,_BeaconDirection.xyz));
                    float flash = saturate(dot(GetWorldSpaceNormalizeViewDir(i.world),_BeaconDirection.xyz));
                    surface.emission = half3(1,.81,.52) * glass * pow(alignment,6.0) * (2.5 + 16.0 * pow(flash,110.0));
                }
                surface.metallic = iron * .46;
                surface.smoothness = lerp(.23+.2*iron,.89,glass);
                surface.occlusion = 1;
                surface.alpha = 1;
                surface.normalTS = half3(0,0,1);
                InputData lighting = (InputData)0;
                lighting.positionWS = i.world;
                lighting.positionCS = i.clipPosition;
                lighting.normalWS = NormalizeNormalPerPixel(i.normal);
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.world);
                lighting.shadowCoord = TransformWorldToShadowCoord(i.world);
                lighting.bakedGI = SampleSH(lighting.normalWS);
                lighting.vertexLighting = i.vertexLighting;
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clipPosition);
                lighting.shadowMask = half4(1,1,1,1);
                half4 color = UniversalFragmentPBR(lighting,surface);
                half3 mist = MixFog(color.rgb,i.fog);
                // AI: Keep a faint coastal silhouette in heavy fog and let the optic shine through.
                float active = saturate(dot(_BeaconDirection.xyz,_BeaconDirection.xyz));
                float visibility = active * (1.0 - smoothstep(3200,5000,distance(i.world,GetCameraPositionWS())));
                color.rgb = lerp(mist,color.rgb,visibility * 0.44) + surface.emission * visibility * 0.35;
                return color;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
