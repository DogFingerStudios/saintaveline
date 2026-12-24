Shader "Saint Aveline/Lighthouse Beam"
{
    Properties
    {
        [HDR] _Tint("Beam colour", Color) = (1,0.81,0.52,1)
        _Brightness("Brightness", Range(0,3)) = 0.65
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Blend One One
            ColorMask RGB
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Brightness;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 local : TEXCOORD0;
                float3 radial : TEXCOORD1;
                float distance01 : TEXCOORD2;
                float3 halo : TEXCOORD3;
            };

            Varyings Vert(float3 vertex : POSITION, float3 normal : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToHClip(vertex);
                o.local = vertex;
                o.radial = normal;
                o.distance01 = uv.x;
                o.halo = 0;
                if (uv.y > 1)
                {
                    float3 lens = TransformObjectToWorld(float3(0,0,0));
                    float3 delta = GetCameraPositionWS() - lens;
                    float d = max(length(delta),0.001);
                    float3 toward = delta / d;
                    float facing = saturate(dot(toward,TransformObjectToWorldDir(float3(0,0,1))));
                    float2 corner = uv - float2(0,3);
                    float3 centerVS = TransformWorldToView(lens + toward * min(6.0,d * 0.25));
                    centerVS.xy += corner * clamp(d * 0.017,4.0,72.0);
                    o.position = mul(UNITY_MATRIX_P,float4(centerVS,1));
                    o.halo = float3(corner,0.02 * smoothstep(200,900,d) + 2.4 * pow(facing,160));
                    o.distance01 = -1;
                }
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                if (i.distance01 < 0)
                {
                    float r2 = dot(i.halo.xy,i.halo.xy);
                    float glow = 5 * exp2(-120*r2) + 0.55 * exp2(-10*r2);
                    return half4(_Tint.rgb * _Brightness * i.halo.z * glow,0);
                }
                // AI: Soften the silhouette independently of scene fog and exposure to other lights.
                float3 view = TransformWorldToObject(GetCameraPositionWS()) - i.local;
                float2 eye = view.xy * rsqrt(max(dot(view.xy, view.xy), 0.0001));
                float chord = abs(dot(normalize(i.radial.xy), eye));
                float core = chord * chord;
                float profile = core * (0.32 + 0.68 * core * core);
                float fade = 1.0 - smoothstep(0.45, 1.0, i.distance01);
                float strength = fade * (0.12 + 0.88 / (1.0 + 13.0 * i.distance01));
                return half4(_Tint.rgb * (_Brightness * profile * strength), 0);
            }
            ENDHLSL
        }
    }
}
