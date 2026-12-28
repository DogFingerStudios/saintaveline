// AI: Accumulate individual awareness from sight and hearing and interrupt an animal's routine until it is safe to return.
using SaintAveline.Shared;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace SaintAveline.Wildlife
{
    [System.Serializable]
    public struct ThreatSettings
    {
        [Min(0)] public float PlayerRadius;
        [Min(0)] public float SightMultiplier;
        [Range(1, 360)] public float FieldOfView;
        [Min(0)] public float EyeHeight;
        [Min(0)] public float HearingMultiplier;
        [Min(0.01f)] public float ConfirmSeconds;
        [Min(0.01f)] public float ForgetSeconds;
        [Min(0)] public float StartleSeconds;
        [Min(1)] public float EscapeDistance;
        [Range(0, 85)] public float SpreadDegrees;
        [Min(0.1f)] public float EscapeSeconds;
        [Min(0)] public float RecoverySeconds;
        [Min(0)] public float AlarmRadius;

        public static ThreatSettings Default => new ThreatSettings
        {
            ConfirmSeconds = 1.5f, ForgetSeconds = 3,
            FieldOfView = 270, EyeHeight = 0.2f, PlayerRadius = 7, SightMultiplier = 1, HearingMultiplier = 1, EscapeDistance = 22,
            SpreadDegrees = 45, EscapeSeconds = 4, RecoverySeconds = 4, AlarmRadius = 24
        };
    }

    public struct AnimalThreat : IComponentData
    {
        public ThreatSettings Settings;
        public float3 Refuge;
        public uint Sequence;
        private float _remaining;

        internal float Exposure;
        public float Awareness { get; private set; }
        public float3 Focus { get; private set; }
        public bool Alert => !Active && Awareness >= 0.4f;
        public bool Active => _remaining > 0;
        public bool Startled => _remaining > Settings.EscapeSeconds + Settings.RecoverySeconds;
        public bool Escaping => _remaining > Settings.RecoverySeconds;
        public string Status => Active ? (Startled ? "Startled" : Escaping ? "Fleeing" : "Regrouping")
            : Alert ? "Alert" : Awareness > 0 ? "Suspicious" : "Calm";

        public bool Observe(float3 source, float distanceSquared, float radius, float dt)
        {
            if (radius <= 0 || distanceSquared > radius * radius)
            {
                Awareness = math.max(0, Awareness - dt / math.max(0.01f, Settings.ForgetSeconds));
                return false;
            }
            Focus = source;
            // AI: Close approaches confirm immediately. At the range limit use the full confirmation time.
            float fraction = math.sqrt(distanceSquared) / radius;
            float duration = Settings.ConfirmSeconds * math.saturate((fraction - 0.25f) / 0.75f);
            Awareness = duration <= 0 ? 1 : math.saturate(Awareness + dt / duration);
            return Awareness >= 1;
        }

        public void Calm()
        {
            _remaining = 0;
            Awareness = 0;
            Exposure = 0;
            Focus = default;
        }

        public float2 DetectionRanges(in DetectionSignature signature)
        {
            return new float2(Settings.PlayerRadius * Settings.SightMultiplier * signature.Visibility,
                Settings.PlayerRadius * signature.Noise * Settings.HearingMultiplier);
        }

        public bool Faces(float3 forward, float3 offset)
        {
            float lengths = math.lengthsq(forward.xz) * math.lengthsq(offset.xz);
            return lengths < 1e-10f || Settings.FieldOfView >= 360 ||
                math.dot(forward.xz, offset.xz) >= math.sqrt(lengths) *
                math.cos(math.radians(Settings.FieldOfView * 0.5f)) - 1e-6f;
        }

        public bool Detects(float distanceSquared, in DetectionSignature signature)
        {
            float radius = math.cmax(DetectionRanges(signature));
            return radius > 0 && distanceSquared <= radius * radius;
        }

        public bool Hears(float distanceSquared, float range)
        {
            float radius = range * Settings.HearingMultiplier;
            return radius > 0 && distanceSquared <= radius * radius;
        }

        public bool RespondsToAlarm(float3 position, float3 caller, float radius)
        {
            return !Escaping && radius > 0 && math.distancesq(position, caller) <= radius * radius;
        }

        public void HoldForTakeoff()
        {
            if (Escaping)
            {
                _remaining = math.max(_remaining, Settings.EscapeSeconds + Settings.RecoverySeconds);
            }
        }

        public void Advance(float dt)
        {
            _remaining = math.max(0, _remaining - dt);
        }

        public void Interrupt(float3 position, float3 source, int slot)
        {
            // AI: Renew danger immediately without repeatedly freezing an animal already in motion.
            float delay = Active ? 0 : Settings.StartleSeconds;
            _remaining = delay + Settings.EscapeSeconds + Settings.RecoverySeconds;
            Awareness = 0;
            Exposure = 0;
            Sequence++;
            float angle = math.radians(Settings.SpreadDegrees) * (2 * math.frac((slot + 1) * 0.618034f) - 1);
            float2 away = math.normalizesafe(position.xz - source.xz, new float2(0, 1));
            Refuge = position;
            Refuge.xz += math.mul(float2x2.Rotate(angle), away) * Settings.EscapeDistance;
        }
    }
}
