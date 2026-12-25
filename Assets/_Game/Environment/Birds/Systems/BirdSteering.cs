using Unity.Entities;
using Unity.Mathematics;

namespace SaintAveline.Birds
{
    internal struct BirdSteering : IComponentData, IEnableableComponent
    {
        public float2 Route;
        public float CruiseSpeed;
        public float Climb;
        public float Influence;
        public float Response;
        public float3 Social;
        public float3 Separation;
        public float3 Avoidance;
        public float Urgency;
        private float3 _surface;
        private float _remaining;
        private float _floorDistance;
        private bool _aboveSurface;

        public void Avoid(float3 normal, float distance, float range, float3 forward, float side)
        {
            Urgency = math.saturate(1f - distance / range);
            float3 tangent = forward - normal * math.dot(normal, forward);
            if (math.lengthsq(tangent) < 0.04f)
            {
                tangent = math.cross(math.up(), normal) * side;
            }
            Avoidance = math.normalizesafe(tangent) + normal * (0.5f + Urgency);
            _surface = normal;
            _remaining = math.max(0, distance * -math.dot(normal, forward) - 0.02f);
        }

        public bool Blocks(float3 destination)
        {
            return Urgency > 0.4f && math.lengthsq(_surface.xz) > 0.25f &&
                -math.dot(destination, _surface) > _remaining;
        }

        public void Rise(float distance, float clearance)
        {
            _aboveSurface = true;
            _floorDistance = distance;
            float lift = math.saturate(1f - distance / clearance);
            Avoidance.y = math.max(Avoidance.y, lift);
            Urgency = math.max(Urgency, lift);
        }

        // AI: Consume the distance to the probe's contact plane across all substeps of this frame.
        public float3 LimitStep(float3 step)
        {
            float approach = -math.dot(step, _surface);
            float excess = math.max(0, approach - _remaining);
            _remaining = math.max(0, _remaining - approach);
            step += _surface * excess;
            if (_aboveSurface)
            {
                step.y = math.max(step.y, -_floorDistance);
                _floorDistance += step.y;
            }
            return step;
        }
    }
}
