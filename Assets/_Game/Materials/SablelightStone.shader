Shader "Saint Aveline/Sablelight Stone"
{
    Properties
    {
        [HideInInspector] _Illumination("Illumination", Float) = 1
        [HideInInspector] _Pulse("Pulse rate and start time", Vector) = (0,0,0,0)
        _Rune("Inscription", Float) = 0
        [HDR] _Glow("Inscription light", Color) = (2.1,3.5,3.8,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Illumination;
                float4 _Pulse;
                float _Rune;
                half4 _Glow;
            CBUFFER_END

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 local : TEXCOORD1;
                float3 normal : TEXCOORD2;
                float fog : TEXCOORD3;
            };

            Varyings Vert(float3 pos : POSITION,float3 normal : NORMAL)
            {
                Varyings o;
                o.local = pos;
                o.world = TransformObjectToWorld(pos);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
                q += dot(q,q.yzx + 33.33);
                return frac((q.x+q.y)*q.z);
            }

            float Noise(float2 p)
            {
                float2 a = floor(p);
                float2 f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(Hash(a),Hash(a+float2(1,0)),f.x),lerp(Hash(a+float2(0,1)),Hash(a+1),f.x),f.y);
            }

            float Stroke(float2 p,float2 a,float2 b)
            {
                float2 v = b-a;
                return length(p-a-v*saturate(dot(p-a,v)/dot(v,v)));
            }

            float Glyph(float2 p)
            {
                float2 q = float2(abs(p.x),p.y);
                if (_Rune < .5)
                {
                    float d = Stroke(q,float2(0,.54),float2(.87,.28));
                    d = min(d,Stroke(q,float2(.51,.38),float2(.18,-.53)));
                    d = min(d,Stroke(q,float2(0,-.53),float2(.18,-.53)));
                    return min(d,min(length(q-float2(.18,-.53)),length(q-float2(0,.54)))-.043);
                }
                if (_Rune < 1.5 || (_Rune > 4.5 && _Rune < 5.5))
                {
                    if (_Rune > 4.5)
                    {
                        q.y = -q.y;
                    }
                    float d = Stroke(q,float2(0,.65),float2(.79,-.52));
                    d = min(d,Stroke(q,float2(0,-.52),float2(.79,-.52)));
                    return min(d,Stroke(q,float2(0,-.25),float2(.60,-.25)));
                }
                if (_Rune < 2.5)
                {
                    float d = Stroke(p,float2(-.52,-.30),float2(.32,.54));
                    d = min(d,Stroke(p,float2(-.52,-.30),float2(-.09,-.73)));
                    d = min(d,Stroke(p,float2(-.64,.68),float2(.31,-.27)));
                    return min(d,Stroke(p,float2(.13,.35),float2(.70,-.22)));
                }
                if (_Rune < 3.5)
                {
                    float outer = abs(length(p+float2(.32,0))-.71);
                    float inner = abs(length(p+float2(.78,0))-.846);
                    return max(min(outer,inner),max(-.32-p.x,max(abs(p.y)-.71,p.x-.40)));
                }
                if (_Rune < 4.5)
                {
                    float d = Stroke(p,float2(-.68,-.04),float2(.28,-.65));
                    for (int j=0;j<5;j++)
                    {
                        float2 a = float2(-.68,-.04)+float2(.24,-.1525)*j;
                        d = min(d,Stroke(p,a,a+float2(.35,.82)));
                    }
                    return d;
                }
                float d = Stroke(q,float2(0,-.78),float2(0,.67));
                for (int k=0;k<3;k++)
                {
                    float y = .36-.40*k;
                    d = min(d,Stroke(q,float2(0,y),float2(.52,y+.31)));
                }
                return d;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 p = i.local;
                float2 uv = p.xy + p.z * float2(.63,.21) + _Rune*7.37;
                float grain = Noise(uv*62);
                float veins = Noise(uv*5 + Noise(uv*2)*1.4);
                float edge = smoothstep(.65,.85,abs(p.x)) + smoothstep(6.21,6.49,p.y);
                float wear = smoothstep(.64,.94,veins*.6+grain*.4) * (.24+edge);
                float3 albedo = float3(.009,.011,.013) * (.35+veins+grain*.48) + wear*.065;
                float3 n = normalize(i.normal);
                float3 eye = GetWorldSpaceNormalizeViewDir(i.world);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                float3 light = SampleSH(n) + sun.color * saturate(dot(n,sun.direction)) * sun.shadowAttenuation;
                float3 col = albedo * (light+.13) + pow(1-saturate(dot(n,eye)),4)*.026;
                float2 mark = float2(p.x*sign(p.z),p.y-5.35)/.62;
                float aa = min(.15,max(.002,length(fwidth(mark))*.42));
                if (abs(p.z) > .43 && abs(mark.y)<1.4)
                {
                    float d = Glyph(mark)+.013*(grain-.5);
                    float ink = 1-smoothstep(.033-aa,.033+aa,d);
                    float border = 1 - smoothstep(1.02,1.32,max(abs(mark.x),abs(mark.y)));
                    float phase = frac((_Time.y - _Pulse.y) * _Pulse.x);
                    float brightness = _Illumination * (0.5 + 0.5 * cos(TWO_PI * phase));
                    col += _Glow.rgb * brightness * (ink + .18*exp(-14*d) + .027*exp(-3*d)) * border;
                }
                return half4(MixFog(col,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
