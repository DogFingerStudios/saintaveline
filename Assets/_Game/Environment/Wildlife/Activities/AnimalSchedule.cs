// AI: AnimalSchedule resolves daily goals, preferred sites and call rates against the island clock without changing habitats or routes.
using System;
using UnityEngine;

namespace SaintAveline.Wildlife
{
    public interface IAnimalClock
    {
        double MinuteOfDay { get; }
        int MinutesPerDay { get; }
        int Sunrise { get; }
        int Sunset { get; }
    }

    public enum ScheduleTime
    {
        Fixed, Sunrise, Sunset, Daylight
    }

    public enum ScheduleActivity
    {
        Feed = HabitatUse.Feed,
        Drink = HabitatUse.Drink,
        Rest = HabitatUse.Rest,
        Sleep = HabitatUse.Sleep,
        Perch = HabitatUse.Perch,
        Hop = HabitatUse.Hop,
        Preen = HabitatUse.Groom,
        Bathe = HabitatUse.Bathe
    }

    [Serializable]
    public struct ScheduleEntry
    {
        public ScheduleTime Reference;
        [Range(0, 99)] public int Hour;
        [Range(0, 59)] public int Minute;
        [Range(0, 100)] public int DaylightPercent;
        public int OffsetMinutes;
        public ScheduleActivity Activity;
        public HabitatKind PreferredHabitat;
        [Range(0, 3), Tooltip("Call frequency multiplier. Zero uses normal timing.")]
        public float CallRate;
        [Range(-1, 1), Tooltip("Positive favors shelter. Negative favors exposed sites. Zero keeps normal ranking.")]
        public float ShelterPreference;
        [Min(0)] public float MinimumStaySeconds;

        internal int Start(IAnimalClock clock)
        {
            int anchor = Reference switch
            {
                ScheduleTime.Sunrise => clock.Sunrise,
                ScheduleTime.Sunset => clock.Sunset,
                ScheduleTime.Daylight => clock.Sunrise + (clock.Sunset - clock.Sunrise) * DaylightPercent / 100,
                _ => Hour * 60 + Minute
            };
            return anchor + OffsetMinutes;
        }
    }

    public struct ScheduleWindow
    {
        public HabitatUse Current;
        public HabitatUse Next;
        public HabitatKind PreferredHabitat;
        public HabitatKind NextHabitat;
        public float CallRate;
        public int MinutesElapsed;
        public float NextShelterPreference;
        public int MinutesLeft;
        public float ShelterPreference;
        public float MinimumStaySeconds;
    }

    [CreateAssetMenu(menuName = "Wildlife/Animal Schedule")]
    public sealed class AnimalSchedule : ScriptableObject
    {
        [SerializeField, Range(0, 60)] private int _groupVariation = 15;
        [SerializeField, Range(0, 30)] private int _individualVariation;
        [SerializeField] private ScheduleEntry[] _entries = Array.Empty<ScheduleEntry>();

        private static int Variation(uint seed, int range)
        {
            return (int)(Unity.Mathematics.math.hash(new Unity.Mathematics.uint2(seed, 7319)) %
                (uint)(2 * range + 1)) - range;
        }

        internal int MemberOffset(uint seed, int slot)
        {
            return _individualVariation == 0 ? 0 : Variation(seed ^ ((uint)slot + 1) * 2654435761u, _individualVariation);
        }

        internal ScheduleWindow Resolve(IAnimalClock clock, HabitatUse allowed, uint seed, int memberOffset)
        {
            int day = clock.MinutesPerDay;
            int now = (int)clock.MinuteOfDay;
            // AI: Shift the entire routine together so nearby windows cannot exchange order.
            int shift = Variation(seed, _groupVariation) + memberOffset;
            int bestAge = day;
            var window = new ScheduleWindow();
            foreach (var entry in _entries)
            {
                var use = (HabitatUse)entry.Activity;
                if ((use & allowed) == 0)
                {
                    continue;
                }
                int age = ((now - entry.Start(clock) - shift) % day + day) % day;
                if (age <= bestAge)
                {
                    bestAge = age;
                    window.Current = use;
                    window.MinutesElapsed = age;
                    window.PreferredHabitat = entry.PreferredHabitat;
                    window.CallRate = entry.CallRate > 0 ? entry.CallRate : 1;
                    window.ShelterPreference = entry.ShelterPreference;
                    window.MinimumStaySeconds = entry.MinimumStaySeconds;
                }
                int remaining = day - age;
                if (window.MinutesLeft == 0 || remaining <= window.MinutesLeft)
                {
                    window.Next = use;
                    window.NextHabitat = entry.PreferredHabitat;
                    window.NextShelterPreference = entry.ShelterPreference;
                    window.MinutesLeft = remaining;
                }
            }
            return window;
        }
    }
}
