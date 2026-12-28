// AI: DailyDispersal divides stable population slots into balanced groups by daylight and scheduled destinations.
using SaintAveline.Shared;
using Unity.Mathematics;
using UnityEngine;

namespace SaintAveline.Wildlife
{
    [System.Serializable]
    public struct DailyDispersal
    {
        [Min(0), Tooltip("Maximum members per daytime group. Zero keeps the population together.")]
        public int GroupSize;
        [Min(0)] public int MinutesAfterSunrise;
        [Min(0)] public int MinutesBeforeSunset;

        public int GroupCount(int count)
        {
            return GroupSize <= 0 || count <= GroupSize ? 1 : 1 + (count - 1) / GroupSize;
        }

        public static int Members(int count, int groups, int index)
        {
            return index >= groups ? 0 : count / groups + (index < count % groups ? 1 : 0);
        }

        public DispersalPhase Phase(GameClock clock, in ActivityDecision policy, bool scheduled, HabitatKind target = HabitatKind.Any)
        {
            if (clock == null || (!scheduled && !policy.Automatic) ||
                (scheduled && (policy.Choices == HabitatUse.None || policy.Command == HabitatUse.Sleep)))
            {
                return DispersalPhase.Together;
            }
            if (scheduled && target == HabitatKind.Roost)
            {
                return DispersalPhase.Together;
            }
            if (scheduled && target == HabitatKind.Staging)
            {
                return DispersalPhase.Gathering;
            }
            int start = clock.Sunrise + math.max(0, MinutesAfterSunrise);
            int end = clock.Sunset - math.max(0, MinutesBeforeSunset);
            if (start >= end || clock.MinuteOfDay < start || clock.MinuteOfDay >= clock.Sunset)
            {
                return DispersalPhase.Together;
            }
            return clock.MinuteOfDay < end ? DispersalPhase.Dispersed : DispersalPhase.Gathering;
        }
    }

    public enum DispersalPhase
    {
        Together, Dispersed, Gathering
    }
}
