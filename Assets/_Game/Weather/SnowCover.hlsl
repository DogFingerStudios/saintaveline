#ifndef STAV_SNOW_COVER_INCLUDED
#define STAV_SNOW_COVER_INCLUDED

float _StAvSnowCoverage;
float4 _StAvSnowTrackArea;
TEXTURE2D(_StAvSnowTracks);
SAMPLER(sampler_StAvSnowTracks);

half SnowCoverAmount(float3 positionWS, half normalY)
{
    if (_StAvSnowCoverage <= 0.0)
    {
        return 0.0;
    }

    half cover = _StAvSnowCoverage * smoothstep(.60, .91, normalY);
    float2 uv = (positionWS.xz - _StAvSnowTrackArea.xy) * _StAvSnowTrackArea.z;
    if (_StAvSnowTrackArea.z > 0.0 && all(uv > 0.0) && all(uv < 1.0))
    {
        half impression = SAMPLE_TEXTURE2D(_StAvSnowTracks, sampler_StAvSnowTracks, uv).r;
        half fade = smoothstep(0.0, .09, min(min(uv.x, uv.y), min(1.0 - uv.x, 1.0 - uv.y)));
        cover *= 1.0 - impression * fade * .90;
    }

    return cover;
}
#endif
