// AI: FlockGuide creates the shared aerial path and guides birds through turns.
using SaintAveline.Wildlife;
using Unity.Entities;
using Unity.Mathematics;

namespace SaintAveline.Birds
{
    // AI: One invisible flight path per active group. No individual bird is required to lead the flock.
    public struct FlockGuide : IComponentData
    {
        private BirdVelocity _flight;
        private bool _initialized;

        public void Advance(BirdSpawner area, float dt)
        {
            if (area.Count < 2 || area.Flocking.SolitaryChance >= 1)
            {
                _initialized = false;
                return;
            }

            // AI: Keep headroom for the outside of a turn and speed in reserve for birds catching up.
            area.Radius *= 0.82f;
            area.Speed = math.lerp(area.Speed.xx, area.Speed.yy, new float2(0.3f, 0.6f));
            area.Altitude = math.lerp(area.Altitude.xx, area.Altitude.yy, new float2(0.24f, 0.76f));
            area.Flight.TurnRate *= 0.62f;
            area.Flight.GlidesPerMinute = 0;
            if (!_initialized)
            {
                _flight = BirdVelocity.Create(area, area.Seed);
                _initialized = true;
            }
            _flight.Advance(area, dt, default);
        }

        internal void Guide(in GroupMember bird, float3 offset, in GroupSettings settings, ref BirdSteering steering)
        {
            if (!_initialized || bird.Sample.Solitary)
            {
                return;
            }

            float3 gap = _flight.Offset + bird.RouteOffset - offset;
            float3 velocity = _flight.Velocity;
            float speed = math.length(velocity.xz);
            float2 heading = math.normalizesafe(velocity.xz);
            float spacing = math.max(1, settings.NeighborRadius * 0.65f);
            float catchUp = math.dot(gap.xz, heading) / spacing;
            steering.Route = heading * settings.Alignment +
                gap.xz * (settings.Cohesion / math.max(spacing, math.length(gap.xz) * 0.5f));
            // AI: Birds farther back react later, letting a turn travel through the flock.
            float behind = math.dot(_flight.Offset.xz - offset.xz, heading) / spacing;
            steering.Response = math.lerp(7f, 1.8f, math.saturate(0.5f + behind * 0.4f));
            steering.CruiseSpeed = speed * (1 + 0.55f * catchUp);
            steering.Climb = velocity.y + gap.y * 0.6f;
            steering.Influence = math.saturate((settings.Alignment + settings.Cohesion) * 0.5f);
        }
    }
}
