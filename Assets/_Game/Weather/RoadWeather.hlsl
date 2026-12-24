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

// AI: Keep the map-space footprint in sync with WeatherController.IsInRoadPuddle.
float RoadPuddleMask(float2 mapPosition)
{
    float2 grid = mapPosition / 6.0;
    uint hash = HashMapCell(floor(grid));
    float threshold = lerp(.08, .57, float((hash >> 16) & 255u) / 255.0);
    float fill = saturate((_StAvRoadPuddles - threshold) / (1.0 - threshold));
    float2 center = .35 + .30 * float2(hash & 255u, (hash >> 8) & 255u) / 255.0;
    float2 offset = (frac(grid) - center) * 6.0;
    offset.x += ((hash & 0x01000000u) == 0u ? -.25 : .25) * offset.y;
    offset /= float2(1.65, 1.15);
    float radius = sqrt(fill);
    return smoothstep(0.0, .09, radius - length(offset));
}

half ApplyRoadWeather(inout InputData inputData, inout SurfaceData surfaceData, half normalY)
{
    float2 location = inputData.positionWS.xz;
    float grain = RouteNoise(location * 5.0);
    half damp = saturate(_StAvRoadWetness) * lerp(.55, 1.0, grain);
    surfaceData.albedo *= lerp(1.0, .63, damp);
    surfaceData.smoothness = lerp(surfaceData.smoothness, max(surfaceData.smoothness, .62), damp);

    half puddle = 0.0;
    if (_StAvRoadPuddles > .08)
    {
        puddle = RoadPuddleMask(location) * smoothstep(.88, .97, normalY);
        surfaceData.albedo *= lerp(1.0, .54, puddle);
        surfaceData.smoothness = lerp(surfaceData.smoothness, .94, puddle);
        float2 ripple = sin(location * float2(5.0, 4.0) + _Time.y * float2(4.0, -3.0));
        half3 waterNormal = normalize(half3(ripple.x * .025, 1.0, ripple.y * .025));
        inputData.normalWS = normalize(lerp(inputData.normalWS, waterNormal, puddle));
    }

    half snow = SnowCoverAmount(inputData.positionWS, normalY);
    surfaceData.albedo = lerp(surfaceData.albedo, half3(.86, .91, .95), snow);
    surfaceData.smoothness = lerp(surfaceData.smoothness, .24, snow);
    surfaceData.metallic = lerp(surfaceData.metallic, 0.0, snow);
    puddle *= 1.0 - snow;

    return puddle;
}
