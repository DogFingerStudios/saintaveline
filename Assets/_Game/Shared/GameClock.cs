// AI: GameClock tracks a calendar and playback rate. Only an explicitly registered clock supplies shared game time.
using System;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("GameCore")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("EditorTests")]

namespace SaintAveline.Shared
{
    // AI: The clock stores a single date counter and a fractional minute within the day.
    public sealed class GameClock
    {
        private static GameClock _current;
        private double _daySeconds;
        private double _nightSeconds;
        private double _scale;

        public static GameClock Current
        {
            get => _current;
            internal set
            {
                if (_current != value)
                {
                    _current = value;
                    CurrentRevision++;
                }
            }
        }

        // AI: Invalidate cached plans on a time jump or rate change, including a seek within the same minute.
        public static uint CurrentRevision { get; private set; }

        private void Invalidate()
        {
            if (Current == this)
            {
                CurrentRevision++;
            }
        }

        public void SetRate(double daySeconds, double nightSeconds, double scale)
        {
            if (!(daySeconds > 0 && nightSeconds > 0 && scale >= 0))
            {
                throw new ArgumentOutOfRangeException(nameof(scale));
            }
            if (_daySeconds != daySeconds || _nightSeconds != nightSeconds || _scale != scale)
            {
                _daySeconds = daySeconds;
                _nightSeconds = nightSeconds;
                _scale = scale;
                Invalidate();
            }
        }

        public float SecondsUntil(int minutes)
        {
            if (_scale == 0)
            {
                return float.PositiveInfinity;
            }
            double end = Math.Floor(MinuteOfDay) + minutes;
            return (float)(Duration(MinuteOfDay, end, _daySeconds, _nightSeconds) / _scale);
        }

        public void Tick(double seconds)
        {
            if (_scale > 0)
            {
                Tick(seconds * _scale, _daySeconds, _nightSeconds);
            }
        }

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
            Invalidate();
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
            Invalidate();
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
