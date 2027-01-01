// AI: Break the water color into small drifting foam patches at submerged pier posts.
#ifndef SAINT_AVELINE_PILING_FOAM
#define SAINT_AVELINE_PILING_FOAM

void PilingFoam_float(float3 Water, float3 World, UnityTexture2D Sites, out float3 Result)
{
    Result = Water;
    float2 uv = (World.xz - float2(384, -1140)) / float2(512, 192);
    float range = distance(World, _WorldSpaceCameraPos);
    UNITY_BRANCH
    if (range < 80 && all(uv > 0) && all(uv < 1) && abs(World.y + 5) < 1.6)
    {
        float2 site = SAMPLE_TEXTURE2D_LOD(Sites.tex, Sites.samplerstate, uv, 0).rg;
        UNITY_BRANCH
        if (site.r > 0.03)
        {
            float t = _Time.y * 1.35;
            float2 drift = World.xz * float2(19, 24) + float2(t, -t * 0.73);
            float froth = sin(drift.x + sin(drift.y)) * sin(drift.y + site.g * 5);
            float crest = sin(site.r * 13 - t + site.g * 4);
            float bubbles = smoothstep(0.45, 0.91, site.r + 0.26 * froth + 0.14 * crest);
            float fade = 1 - smoothstep(35, 80, range);
            Result = lerp(Water, float3(0.59, 0.65, 0.61), bubbles * fade * 0.59);
        }
    }
}

void PilingFoam_half(half3 Water, float3 World, UnityTexture2D Sites, out half3 Result)
{
    float3 color;
    PilingFoam_float(Water, World, Sites, color);
    Result = color;
}
#endif
