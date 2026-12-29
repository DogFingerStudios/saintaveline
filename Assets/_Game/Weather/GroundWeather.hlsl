// AI: Share wetness, puddle footprints and ripples across road and terrain passes.
#include "SnowCover.hlsl"
float _StAvRoadWetness;
float _StAvRoadPuddles;

uint HashMapCell(float2 cell)
{
    // AI: Mix the integer map cell so noise stays stable at large eastings and northings.
    uint2 index = asuint(int2(cell));
    uint hash = (index.x * 1664525u) ^ (index.y * 1013904223u);
    hash ^= hash >> 16;
    hash *= 0x7feb352du;
    hash ^= hash >> 15;
    return hash;
}

float HashCell(float2 cell)
{
    return float(HashMapCell(cell) & 0xffffu) / 65535.0;
}

float RouteNoise(float2 samplePosition)
{
    float2 cell = floor(samplePosition);
    float2 t = frac(samplePosition);
    t = t * t * (3.0 - 2.0 * t);
    return lerp(lerp(HashCell(cell), HashCell(cell + float2(1, 0)), t.x),
                lerp(HashCell(cell + float2(0, 1)), HashCell(cell + 1.0), t.x), t.y);
}

// AI: Keep the map-space footprint in sync with WeatherController.IsInPuddle.
float GroundPuddleMask(float2 mapPosition, float level)
{
    float2 grid = mapPosition / 6.0;
    uint hash = HashMapCell(floor(grid));
    float threshold = lerp(.08, .57, float((hash >> 16) & 255u) / 255.0);
    float fill = saturate((level - threshold) / (1.0 - threshold));
    float2 center = .35 + .30 * float2(hash & 255u, (hash >> 8) & 255u) / 255.0;
    float2 offset = (frac(grid) - center) * 6.0;
    offset.x += ((hash & 0x01000000u) == 0u ? -.25 : .25) * offset.y;
    offset /= float2(1.65, 1.15);
    float radius = sqrt(fill);
    return smoothstep(0.0, .09, radius - length(offset));
}

half ApplyGroundRain(float3 positionWS, inout float3 normalWS, inout half3 albedo,
    inout half smoothness, float level, half slopeMask)
{
    if (_StAvRoadWetness <= 0.0 && level <= .08)
    {
        return 0.0;
    }

    float2 location = positionWS.xz;
    float grain = RouteNoise(location * 5.0);
    half damp = saturate(_StAvRoadWetness) * lerp(.55, 1.0, grain);
    albedo *= lerp(1.0, .63, damp);
    smoothness = lerp(smoothness, max(smoothness, .62), damp);

    half puddle = 0.0;
    if (level > .08 && slopeMask > 0.0)
    {
        puddle = GroundPuddleMask(location, level) * slopeMask;
        albedo *= lerp(1.0, .54, puddle);
        smoothness = lerp(smoothness, .94, puddle);
        float2 ripple = sin(location * float2(5.0, 4.0) + _Time.y * float2(4.0, -3.0));
        half3 waterNormal = normalize(half3(ripple.x * .025, 1.0, ripple.y * .025));
        normalWS = normalize(lerp(normalWS, waterNormal, puddle));
    }

    return puddle;
}
