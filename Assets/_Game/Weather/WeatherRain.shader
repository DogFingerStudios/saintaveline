Shader "Saint Aveline/Weather Rain"
{
    Properties
    {
        [HideInInspector] _SplashMode("Splash Mode", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _SplashMode;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 cameraOffset : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 worldPosition = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(worldPosition);
                output.cameraOffset = worldPosition - GetCameraPositionWS();
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float radius = length(input.uv * 2.0 - 1.0);
                float distanceToCamera = length(input.cameraOffset);
                half alpha;
                if (_SplashMode > .5)
                {
                    alpha = 1.0 - smoothstep(.035, .22, abs(radius - .68));
                    alpha *= smoothstep(.55, 1.4, distanceToCamera);
                }
                else
                {
                    // AI: Fade the entire perimeter so stretched quads have soft, tapered ends.
                    alpha = 1.0 - smoothstep(.15, 1.0, radius);
                    alpha *= smoothstep(.85, 2.5, distanceToCamera);
                    alpha *= 1.0 - smoothstep(16.0, 26.0, distanceToCamera);
                }

                return half4(input.color.rgb, input.color.a * alpha);
            }
            ENDHLSL
        }
    }
}
