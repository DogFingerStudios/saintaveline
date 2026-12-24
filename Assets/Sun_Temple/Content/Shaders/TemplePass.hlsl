struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float4 tangentOS : TANGENT;
    float2 uv : TEXCOORD0;
    half4 color : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    float3 normalWS : TEXCOORD1;
    float4 tangentWS : TEXCOORD2;
    float2 uv : TEXCOORD3;
    half4 color : COLOR;
    half fog : TEXCOORD4;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

float3 _LightDirection;
float3 _LightPosition;

Varyings TempleVertex(Attributes v)
{
    UNITY_SETUP_INSTANCE_ID(v);
    Varyings o = (Varyings)0;
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    #if defined(TEMPLE_FOLIAGE) || defined(TEMPLE_CLOTH)
        float3 p = v.positionOS.xyz;
        float time = _Time.x * _WaveFreq;
        float phase = (p.x + p.z * _WaveScale) * _WaveScale;
        float wave = 4 * sin(time + phase);
        #ifdef TEMPLE_FOLIAGE
            wave += sin(time * 3 + (p.x + p.z * _WaveScale * 3) * _WaveScale * 3);
            wave += 0.5 * sin(time * 5 + (p.x + p.z * _WaveScale * 5) * _WaveScale * 5);
            v.positionOS.xyz += TransformWorldToObjectDir(float3(1,0.2,1), false) * wave * _WaveHeight * 0.1 * v.color.r;
            v.normalOS.y += 2 * _NormalModification;
        #else
            wave += sin(time * 4 + (p.x + p.z * _WaveScale * 2) * _WaveScale * 2);
            v.positionOS.xyz += float3(1,2,1) * wave * _WaveHeight * 0.1 * v.color.r * v.color.r;
        #endif
    #endif
    o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
    o.normalWS = TransformObjectToWorldNormal(v.normalOS);
    o.tangentWS = float4(TransformObjectToWorldDir(v.tangentOS.xyz, false), v.tangentOS.w * GetOddNegativeScale());
    o.positionCS = TransformWorldToHClip(o.positionWS);
    #ifdef TEMPLE_SHADOW
        float3 lightDir = _LightDirection;
        #ifdef _CASTING_PUNCTUAL_LIGHT_SHADOW
            lightDir = normalize(_LightPosition - o.positionWS);
        #endif
        o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.positionWS, o.normalWS, lightDir)));
    #endif
    o.uv = v.uv;
    o.color = v.color;
    o.fog = ComputeFogFactor(o.positionCS.z);
    return o;
}

// AI: Grade the material before lighting so lamps and shadows retain their own color.
half3 TempleAlbedo(half3 color)
{
    half luminance = dot(color, half3(0.2126h, 0.7152h, 0.0722h));
    half3 muted = lerp(luminance.xxx, color, 0.65h);
    return muted * (0.82h / (1.0h + 0.44h * luminance));
}

half4 TempleFragment(Varyings i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    Input IN = (Input)0;
    IN.uv_MainTex = TRANSFORM_TEX(i.uv, _MainTex);
    IN.uv_BumpMap = TRANSFORM_TEX(i.uv, _BumpMap);
    IN.color = i.color;
    float3 n = SafeNormalize(i.normalWS);
    float3 t = SafeNormalize(i.tangentWS.xyz);
    float3 b = cross(n, t) * i.tangentWS.w;
    float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
    IN.viewDir = float3(dot(view,t),dot(view,b),dot(view,n));
    IN.worldRefl = reflect(-view,n);
    TempleSurface s = (TempleSurface)0;
    s.Normal = half3(0,0,1);
    s.Alpha = 1;
    surf(IN, s);
    #ifdef TEMPLE_FOLIAGE
        clip(s.Alpha - _Cutoff);
    #endif
    #if defined(TEMPLE_SHADOW) || defined(TEMPLE_DEPTH)
        return 0;
    #elif defined(TEMPLE_CLOUDS)
        return half4(lerp(Luminance(s.Albedo).xxx, s.Albedo, 0.75h),1);
    #else
        InputData data = (InputData)0;
        data.positionWS = i.positionWS;
        data.positionCS = i.positionCS;
        data.normalWS = SafeNormalize(t*s.Normal.x + b*s.Normal.y + n*s.Normal.z);
        data.viewDirectionWS = view;
        data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
        #if defined(_MAIN_LIGHT_SHADOWS_SCREEN) && !defined(TEMPLE_DECAL_PUDDLE)
            data.shadowCoord = ComputeScreenPos(TransformWorldToHClip(i.positionWS));
        #else
            data.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
        #endif
        data.shadowMask = 1;
        data.bakedGI = SampleSH(data.normalWS);
        SurfaceData surface = (SurfaceData)0;
        surface.albedo = TempleAlbedo(s.Albedo);
        surface.alpha = s.Alpha;
        surface.normalTS = s.Normal;
        surface.emission = s.Emission;
        surface.smoothness = saturate(s.Smoothness);
        surface.metallic = s.Metallic;
        surface.occlusion = 1;
        half4 col = UniversalFragmentPBR(data, surface);
        col.rgb = MixFog(col.rgb, i.fog);
        return col;
    #endif
}
