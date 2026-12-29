// AI: Apply shared precipitation and report exposed road puddles for reflections.
#include "GroundWeather.hlsl"

half ApplyRoadWeather(inout InputData inputData, inout SurfaceData surfaceData, half normalY)
{
    half puddle = ApplyGroundRain(inputData.positionWS, inputData.normalWS, surfaceData.albedo,
        surfaceData.smoothness, _StAvRoadPuddles, smoothstep(.88, .97, normalY));
    half snow = SnowCoverAmount(inputData.positionWS, normalY);
    surfaceData.albedo = lerp(surfaceData.albedo, half3(.86, .91, .95), snow);
    surfaceData.smoothness = lerp(surfaceData.smoothness, .24, snow);
    surfaceData.metallic = lerp(surfaceData.metallic, 0.0, snow);
    puddle *= 1.0 - snow;

    return puddle;
}
