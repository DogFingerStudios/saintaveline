// AI: GrazingCycle spaces short feeding steps over time and biases them toward the herd and away from nearby animals.
using Unity.Mathematics;

namespace SaintAveline.Wildlife
{
    [System.Serializable]
    internal struct GrazingSettings
    {
        [UnityEngine.Min(0)] public float StepSpeed;
        [UnityEngine.Min(0)] public float StepDistance;
        [UnityEngine.Min(0.5f)] public float BiteSeconds;
    }

    internal struct GrazingCycle
    {
        private readonly GrazingSettings _settings;
        private Random _random;
        private float _remaining;

        public GrazingCycle(GrazingSettings settings, Random random)
        {
            _settings = settings;
            _random = random;
            _remaining = 0;
        }

        public void Pause()
        {
            if (_settings.StepSpeed <= 0)
            {
                return;
            }
            _remaining = math.max(0.5f, _settings.BiteSeconds) * _random.NextFloat(0.7f, 1.3f);
        }

        public bool TryStep(IGroundRoute route, in WildlifeHabitat patch, in GroupSteering steering, float dt)
        {
            if (_settings.StepSpeed <= 0 || _settings.StepDistance <= 0)
            {
                return false;
            }
            _remaining -= dt;
            if (_remaining > 0)
            {
                return false;
            }
            Pause();
            float2 offset = route.Position.xz - patch.Center.xz;
            float2 bias = steering.Social.xz + steering.Separation.xz;
            float radius = patch.Radius * 0.8f;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                float2 direction = math.normalizesafe(_random.NextFloat2Direction() + bias);
                float2 point = offset + direction * _settings.StepDistance;
                point = math.normalizesafe(point) * math.min(radius, math.length(point));
                float2 delta = point - offset;
                if (math.dot(delta, steering.Separation.xz) < 0)
                {
                    continue;
                }
                float3 target = route.Position + new float3(delta.x, 0, delta.y);
                if (route.TryStep(patch, target, _settings.StepSpeed))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
