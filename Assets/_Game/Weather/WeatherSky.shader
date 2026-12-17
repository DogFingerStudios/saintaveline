Shader "Saint Aveline/Weather Sky"
{
    Properties
    {
        _CloudCover("Cloud cover", Range(0, 1)) = 0.94
        _CloudOffset("Cloud offset", Vector) = (0, 0, 0, 0)
        _HorizonColor("Horizon color", Color) = (0.36, 0.43, 0.49, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _CloudCover;
                float4 _CloudOffset;
                half4 _HorizonColor;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float4 vertex : POSITION)
            {
                Varyings output;
                output.position = TransformObjectToHClip(vertex.xyz);
                output.direction = vertex.xyz;
                return output;
            }

            float Hash(float2 cell)
            {
                float3 p = frac(float3(cell.xyx) * .1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise(float2 samplePosition)
            {
                float2 cell = floor(samplePosition);
                float2 blend = frac(samplePosition);
                blend = blend * blend * (3.0 - 2.0 * blend);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), blend.x),
                    lerp(Hash(cell + float2(0, 1)), Hash(cell + 1.0), blend.x), blend.y);
            }

            float CloudNoise(float2 samplePosition)
            {
                return Noise(samplePosition) * .57 + Noise(samplePosition * 2.04 + 9.0) * .29 +
                    Noise(samplePosition * 4.21 + 22.0) * .14;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float height = saturate(direction.y);
                float2 plane = direction.xz / (height + .22);
                float low = CloudNoise(plane * 2.0 - _CloudOffset.xy);
                float high = Noise(plane * 3.7 - _CloudOffset.xy * .55 + 28.0);
                float threshold = lerp(.79, .29, _CloudCover);
                float cloud = max(smoothstep(threshold - .09, threshold + .10, low),
                    smoothstep(threshold + .08, threshold + .27, high) * .48);
                half3 blue = lerp(half3(.17, .37, .65), half3(.23, .29, .37), _CloudCover);
                half3 cloudColor = lerp(half3(.88, .91, .94), half3(.34, .40, .47), _CloudCover);
                cloudColor *= lerp(.70, 1.15, low);
                half3 sky = lerp(blue, cloudColor, cloud);
                return half4(lerp(_HorizonColor.rgb, sky, smoothstep(0.0, .32, height)), 1);
            }
            ENDHLSL
        }
    }
}
