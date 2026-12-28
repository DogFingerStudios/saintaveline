// AI: AnimalNeeds tracks individual deficits and selects a permitted response using species thresholds.
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace SaintAveline.Wildlife
{
    [System.Serializable]
    public struct NeedSettings
    {
        [Range(0, 1)] public float HungerPerMinute;
        [Range(0, 1)] public float ThirstPerMinute;
        [Range(0, 1)] public float FatiguePerMinute;
        [Range(0, 3)] public float Exertion;
        [Range(0.05f, 1)] public float Critical;
        [Range(0, 1)] public float Satisfied;
        [Min(1)] public float RecoverySeconds;

        public static NeedSettings Default => new NeedSettings
        {
            HungerPerMinute = 0.09f,
            ThirstPerMinute = 0.12f,
            FatiguePerMinute = 0.07f,
            Exertion = 1,
            Critical = 0.8f,
            Satisfied = 0.25f,
            RecoverySeconds = 15
        };
    }

    public enum DecisionReason
    {
        Automatic, Scheduled, Manual, Hunger, Thirst, Fatigue
    }

    public struct AnimalNeeds : IComponentData
    {
        public float Hunger;
        public float Thirst;
        public float Fatigue;
        public HabitatUse Request;
        public DecisionReason Reason;
        private float _metabolism;

        public static AnimalNeeds Create(uint seed, int slot)
        {
            var random = Unity.Mathematics.Random.CreateFromIndex(math.hash(new uint3(seed, (uint)slot, 72u)) % uint.MaxValue);
            return new AnimalNeeds
            {
                Hunger = random.NextFloat(0.1f, 0.45f),
                Thirst = random.NextFloat(0.1f, 0.45f),
                Fatigue = random.NextFloat(0.1f, 0.45f),
                _metabolism = random.NextFloat(0.85f, 1.15f)
            };
        }

        public void Advance(in NeedSettings settings, HabitatUse activity, float effort, float dt)
        {
            float minutes = dt * _metabolism * (1 + math.saturate(effort) * settings.Exertion) / 60;
            float recovery = dt / math.max(1, settings.RecoverySeconds);
            Hunger = math.saturate(Hunger + (activity == HabitatUse.Feed ? -recovery : minutes * settings.HungerPerMinute));
            Thirst = math.saturate(Thirst + (activity == HabitatUse.Drink ? -recovery : minutes * settings.ThirstPerMinute));
            Fatigue = math.saturate(Fatigue + (activity switch
            {
                HabitatUse.Rest => -recovery,
                HabitatUse.Sleep => -2 * recovery,
                _ => minutes * settings.FatiguePerMinute
            }));
        }

        public float Urgency => Request switch
        {
            HabitatUse.Feed => Hunger,
            HabitatUse.Drink => Thirst,
            HabitatUse.Rest or HabitatUse.Sleep => Fatigue,
            _ => 0
        };

        public void Decide(in AnimalGroup group, bool manual)
        {
            var policy = group.Decision;
            Reason = group.Plan.Enabled ? DecisionReason.Scheduled : DecisionReason.Automatic;
            if (manual || (!group.Plan.Enabled && !policy.Automatic))
            {
                Request = HabitatUse.None;
                Reason = DecisionReason.Manual;
                return;
            }

            if (group.Plan.Enabled && group.Plan.Window.Current == HabitatUse.None)
            {
                Request = HabitatUse.None;
                return;
            }

            // AI: Keep a chosen response until recovery. Avoid switching targets at the critical threshold.
            var allowed = policy.Allowed;
            var settings = group.Needs;
            float critical = math.max(0.05f, settings.Critical);
            float satisfied = math.min(settings.Satisfied, critical - 0.01f);
            if ((allowed & Request) == 0 || Urgency <= satisfied)
            {
                Request = HabitatUse.None;
                float highest = critical;
                bool sleep = policy.Command == HabitatUse.Sleep || (allowed & HabitatUse.Rest) == 0;
                var rest = sleep ? HabitatUse.Sleep : HabitatUse.Rest;
                Consider(rest, Fatigue, allowed, ref highest);
                Consider(HabitatUse.Feed, Hunger, allowed, ref highest);
                Consider(HabitatUse.Drink, Thirst, allowed, ref highest);
            }
            Reason = Request switch
            {
                HabitatUse.Feed => DecisionReason.Hunger,
                HabitatUse.Drink => DecisionReason.Thirst,
                HabitatUse.Rest or HabitatUse.Sleep => DecisionReason.Fatigue,
                _ => Reason
            };
        }

        private void Consider(HabitatUse use, float value, HabitatUse allowed, ref float highest)
        {
            if ((allowed & use) != 0 && value >= highest)
            {
                Request = use;
                highest = value;
            }
        }
    }
}
