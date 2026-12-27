// AI: GameClock restores dates silently, calculates travel time and exposes the island calendar and daylight times to wildlife and gameplay systems.
using System;

namespace SaintAveline
{
    // AI: The clock stores a single date counter and a fractional minute within the day.
    public sealed class GameClock : Wildlife.IAnimalClock
    {
        public int MinutesPerDay { get; private set; }
        public int Sunrise { get; private set; }
        public int Sunset { get; private set; }
        public int DaysPerWeek { get; private set; }
        public int TotalDaysElapsed { get; private set; }
        public int CurrentDay => TotalDaysElapsed % DaysPerWeek + 1;
        public int CurrentWeek => TotalDaysElapsed / DaysPerWeek + 1;
        public double MinuteOfDay { get; private set; }
        public bool IsDaytime => MinuteOfDay >= Sunrise && MinuteOfDay < Sunset;
        public double DayProgress => (MinuteOfDay - Sunrise) / (Sunset - Sunrise);
        public double NightProgress => (MinuteOfDay - Sunset + MinutesPerDay) % MinutesPerDay
            / (MinutesPerDay - Sunset + Sunrise);

        public float PhaseProgress => (float)(IsDaytime ? DayProgress : NightProgress);

        // AI: Anchor gradient keys at sunrise (.25), solar noon (.5) and sunset (.75).
        public float SolarTime => ((IsDaytime ? .25f : .75f) + .5f * PhaseProgress) % 1f;

        public event Action MinutePassed;

        public GameClock(int hours, int days, int sunrise, int sunset, int elapsedDays, int minute)
        {
            Configure(hours, days, sunrise, sunset);
            TotalDaysElapsed = Math.Max(0, elapsedDays);
            SetMinute(minute);
        }

        public void Configure(int hours, int days, int sunrise, int sunset)
        {
            if (hours < 1 || days < 1 || sunrise < 0 || sunset <= sunrise || sunset >= hours * 60)
            {
                throw new ArgumentOutOfRangeException(nameof(sunset), "Expected sunrise before sunset within the day.");
            }

            MinutesPerDay = hours * 60;
            DaysPerWeek = days;
            Sunrise = sunrise;
            Sunset = sunset;
            MinuteOfDay %= MinutesPerDay;
        }

        public void SetMinute(int minute) => Restore(TotalDaysElapsed, minute);

        // AI: Loading and seeking must not dispatch events for intermediate minutes.
        public void Restore(int elapsedDays, double minute)
        {
            if (elapsedDays < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(elapsedDays));
            }
            if (!(minute >= 0 && minute < MinutesPerDay))
            {
                throw new ArgumentOutOfRangeException(nameof(minute));
            }
            TotalDaysElapsed = elapsedDays;
            MinuteOfDay = minute;
        }

        // AI: Split a schedule window at sunrise, sunset and midnight without advancing the clock.
        public double Duration(double start, double end, double daySeconds, double nightSeconds)
        {
            int daylight = Sunset - Sunrise;
            double DayMinutes(double minute)
            {
                return Math.Floor(minute / MinutesPerDay) * daylight +
                    Math.Min(daylight, Math.Max(0, minute % MinutesPerDay - Sunrise));
            }
            double light = DayMinutes(end) - DayMinutes(start);
            return light * daySeconds / daylight + (end - start - light) * nightSeconds / (MinutesPerDay - daylight);
        }

        // AI: Recalculate the rate at each crossed minute, including sunrise and sunset.
        public void Tick(double seconds, double daySeconds, double nightSeconds)
        {
            if (!(daySeconds > 0 && nightSeconds > 0) || double.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            while (seconds > 0)
            {
                int daylight = Sunset - Sunrise;
                double rate = IsDaytime ? daylight / daySeconds : (MinutesPerDay - daylight) / nightSeconds;
                double remaining = Math.Floor(MinuteOfDay) + 1 - MinuteOfDay;
                if (seconds * rate < remaining - 1e-9)
                {
                    MinuteOfDay += seconds * rate;
                    return;
                }

                seconds -= remaining / rate;
                NextMinute();
            }
        }

        public void AdvanceMinutes(int minutes)
        {
            if (minutes < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(minutes));
            }

            double fraction = MinuteOfDay - Math.Floor(MinuteOfDay);
            for (int i = 0; i < minutes; i++)
            {
                NextMinute();
            }
            MinuteOfDay = Math.Floor(MinuteOfDay) + fraction;
        }

        private void NextMinute()
        {
            MinuteOfDay = Math.Floor(MinuteOfDay) + 1;
            if (MinuteOfDay >= MinutesPerDay)
            {
                MinuteOfDay = 0;
                TotalDaysElapsed++;
            }
            MinutePassed?.Invoke();
        }
    }
}
