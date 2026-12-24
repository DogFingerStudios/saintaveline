Shader "Saint Aveline/Weather Sky"
{
    Properties
    {
        _CloudCover("Cloud cover", Range(0, 1)) = 0.94
        _CloudOffset("Cloud offset", Vector) = (0, 0, 0, 0)
        _HorizonColor("Horizon color", Color) = (0.36, 0.43, 0.49, 1)
        _SkyColor("Sky", Color) = (.17, .37, .65, 1)
        _GroundColor("Ground", Color) = (.18, .15, .12, 1)
        _CloudColor("Cloud", Color) = (.88, .91, .94, 1)
        _CloudShadowColor("Cloud shadow", Color) = (.34, .40, .47, 1)
        _SkyBrightness("Sky brightness", Float) = 1
        _SunDirection("Sun direction", Vector) = (0, 1, 0, 0)
        [HDR] _DiscColor("Sun", Color) = (1, 1, 1, 1)
        [HDR] _GlowColor("Glow", Color) = (1, .85, .6, 1)
        _DiscRadius("Disc radius", Float) = .01
        _GlowRadius("Glow radius", Float) = .12
        _Overcast("Overcast", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _CloudCover;
                float4 _CloudOffset;
                float4 _SunDirection;
                half4 _HorizonColor, _SkyColor, _GroundColor, _CloudColor, _CloudShadowColor;
                half4 _DiscColor, _GlowColor;
                float _DiscRadius, _GlowRadius, _SkyBrightness, _Overcast;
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
                // AI: Match CloudField.Hash for the directional light.
                uint2 index = asuint(int2(cell));
                uint h = index.x * 1664525u ^ index.y * 1013904223u;
                h ^= h >> 16;
                h *= 0x7feb352du;
                h ^= h >> 15;
                return float(h & 65535u) / 65535.0;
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
                half3 cloudColor = lerp(_CloudShadowColor.rgb, _CloudColor.rgb, low * (1 - .7 * _Overcast));
                half3 blue = lerp(_SkyColor.rgb, _CloudShadowColor.rgb, _Overcast);
                half3 sky = lerp(_HorizonColor.rgb, lerp(blue, cloudColor, cloud), smoothstep(0, .32, height));
                sky = lerp(sky, _GroundColor.rgb, smoothstep(0, .18, -direction.y));

                // AI: Chord length keeps small discs stable near the center of the sun.
                float distanceToSun = length(direction - _SunDirection.xyz);
                float radius = 2 * sin(.5 * _DiscRadius);
                float edge = max(.00001, fwidth(distanceToSun) * .5);
                float disc = 1 - smoothstep(radius - edge, radius + edge, distanceToSun);
                float glow = exp(-3 * distanceToSun * distanceToSun / max(.000001, _GlowRadius * _GlowRadius));
                float visibility = (1 - cloud) * (1 - _Overcast) * smoothstep(-.001, .001, direction.y);
                glow *= smoothstep(-_GlowRadius, 0, _SunDirection.y);
                half3 sunlight = _DiscColor.rgb * disc + _GlowColor.rgb * glow;
                return half4(sky * _SkyBrightness + sunlight * visibility, 1);
            }
            ENDHLSL
        }
    }
}
