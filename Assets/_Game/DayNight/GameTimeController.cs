// AI: GameTimeController owns the shared clock, advances game time, raises calendar events and saves routine checkpoints.
using SaintAveline.Shared;
using System;
using UnityEngine;

namespace SaintAveline
{
    [DefaultExecutionOrder(-200)]
    [DisallowMultipleComponent]
    public sealed class GameTimeController : MonoBehaviour
    {
        [Header("Calendar")]
        [SerializeField, Range(1, 100)] private int _hoursPerDay = 24;
        [SerializeField, Min(1)] private int _daysPerWeek = 7;
        [SerializeField, Min(1)] private int _startingDay = 1;
        [SerializeField, Min(0)] private int _startingHour = 12;
        [SerializeField, Range(0, 59)] private int _startingMinute;

        [Header("Daylight")]
        [SerializeField, Min(0)] private int _sunriseHour = 6;
        [SerializeField, Range(0, 59)] private int _sunriseMinute;
        [SerializeField, Min(0)] private int _sunsetHour = 18;
        [SerializeField, Range(0, 59)] private int _sunsetMinute;
        [SerializeField, Min(1)] private int _twilightMinutes = 60;
        [SerializeField, Min(1)] private float _dayDurationInSeconds = 1200;
        [SerializeField, Min(1)] private float _nightDurationInSeconds = 600;
        [SerializeField, Min(0)] private float _timeScale = 1;
        [SerializeField] private bool _timeRunning = true;

        [Serializable]
        private sealed class RoutineSave
        {
            public int Version;
            public int ElapsedDays;
            public int DayLength;
            public double Minute;
            public bool Running;
            public Wildlife.RoutineCheckpoint Wildlife;
        }

        private GameClock _clock;
        public static GameTimeController Instance { get; private set; }
        public int CurrentHour => (int)_clock.MinuteOfDay / 60;
        public int CurrentMinute => (int)_clock.MinuteOfDay % 60;
        public int TotalDaysElapsed => _clock.TotalDaysElapsed;
        public int CurrentDay => _clock.CurrentDay;
        public int CurrentWeek => _clock.CurrentWeek;
        public int MinutesPerDay => _clock.MinutesPerDay;
        public int Sunrise => _clock.Sunrise;
        public int Sunset => _clock.Sunset;
        public float NormalizedTime => (float)(_clock.MinuteOfDay / MinutesPerDay);
        public bool IsDaytime => _clock.IsDaytime;
        public bool IsNighttime => !IsDaytime;
        public bool IsRunning => _timeRunning;
        private int Twilight => Mathf.Min(_twilightMinutes, (MinutesPerDay - Sunset + Sunrise) / 2);
        public bool IsDawn => IsNighttime && (Sunrise - _clock.MinuteOfDay + MinutesPerDay) % MinutesPerDay <= Twilight;
        public bool IsDusk => IsNighttime && (_clock.MinuteOfDay - Sunset + MinutesPerDay) % MinutesPerDay < Twilight;
        internal GameClock Clock => _clock;
        public float PhaseProgress => _clock.PhaseProgress;
        public float SolarTime => _clock.SolarTime;

        public event Action OnMinutePassed;
        public event Action OnHourPassed;
        public event Action OnDayPassed;
        public event Action OnWeekPassed;
        public event Action OnSunrise;
        public event Action OnSunset;
        public event Action OnDawn;
        public event Action OnDusk;

        private void OnValidate()
        {
            _startingHour = Mathf.Clamp(_startingHour, 0, _hoursPerDay - 1);
            int last = _hoursPerDay * 60 - 1;
            int rise = Mathf.Clamp(_sunriseHour * 60 + _sunriseMinute, 0, last - 1);
            int set = Mathf.Clamp(_sunsetHour * 60 + _sunsetMinute, rise + 1, last);
            _sunriseHour = rise / 60;
            _sunriseMinute = rise % 60;
            _sunsetHour = set / 60;
            _sunsetMinute = set % 60;
        }

        public GameClock CreateClock()
        {
            return new GameClock(_hoursPerDay, _daysPerWeek, _sunriseHour * 60 + _sunriseMinute,
                    _sunsetHour * 60 + _sunsetMinute, _startingDay - 1, _startingHour * 60 + _startingMinute);
        }

        private void OnEnable()
        {
            if (Instance && Instance != this)
            {
                Debug.LogError("Another game clock is active.", this);
                enabled = false;
                return;
            }

            Instance = this;
            if (_clock == null)
            {
                _clock = CreateClock();
                _clock.MinutePassed += NotifyMinute;
            }
            ApplyRate();
            GameClock.Current = _clock;
        }

        private void OnDisable()
        {
            if (Instance == this)
            {
                if (GameClock.Current == _clock)
                {
                    GameClock.Current = null;
                }
                Instance = null;
            }
        }

        private void ApplyRate()
        {
            _clock.SetRate(_dayDurationInSeconds, _nightDurationInSeconds, _timeRunning ? _timeScale : 0);
        }

        private void Update()
        {
            _clock.Configure(_hoursPerDay, _daysPerWeek, _sunriseHour * 60 + _sunriseMinute,
                _sunsetHour * 60 + _sunsetMinute);
            ApplyRate();
            _clock.Tick(Time.deltaTime);
        }

        private void NotifyMinute()
        {
            int now = (int)_clock.MinuteOfDay;
            OnMinutePassed?.Invoke();
            if (CurrentMinute == 0)
            {
                OnHourPassed?.Invoke();
            }
            if (now == 0)
            {
                OnDayPassed?.Invoke();
                if (CurrentDay == 1)
                {
                    OnWeekPassed?.Invoke();
                }
            }
            if (now == Sunrise)
            {
                OnSunrise?.Invoke();
            }
            if (now == Sunset)
            {
                OnSunset?.Invoke();
                OnDusk?.Invoke();
            }
            if (Twilight > 0 && now == (Sunrise - Twilight + MinutesPerDay) % MinutesPerDay)
            {
                OnDawn?.Invoke();
            }
        }

        // AI: Seeking is silent. Advancing dispatches every crossed gameplay event.
        public void SetTime(int hour, int minute)
        {
            if (hour < 0 || hour >= _hoursPerDay || minute < 0 || minute >= 60)
            {
                throw new ArgumentOutOfRangeException(nameof(hour));
            }
            _clock.SetMinute(hour * 60 + minute);
        }

        public string CaptureRoutineCheckpoint()
        {
            return JsonUtility.ToJson(new RoutineSave
            {
                Version = 1,
                ElapsedDays = _clock.TotalDaysElapsed,
                DayLength = _clock.MinutesPerDay,
                Minute = _clock.MinuteOfDay,
                Running = _timeRunning,
                Wildlife = Wildlife.RoutineCheckpoint.Capture()
            });
        }

        public void RestoreRoutineCheckpoint(string json)
        {
            var save = JsonUtility.FromJson<RoutineSave>(json);
            if (save == null || save.Version != 1 || save.Wildlife == null || save.DayLength != MinutesPerDay ||
                save.ElapsedDays < 0 || !(save.Minute >= 0 && save.Minute < MinutesPerDay))
            {
                throw new System.IO.InvalidDataException("Invalid wildlife checkpoint or incompatible day length.");
            }
            save.Wildlife.Restore();
            _clock.Restore(save.ElapsedDays, save.Minute);
            _timeRunning = save.Running;
            ApplyRate();
        }

        public void AdvanceMinutes(int minutes)
        {
            _clock.AdvanceMinutes(minutes);
        }
        public void AdvanceHours(int hours) => AdvanceMinutes(checked(hours * 60));
        public void PauseTime() => SetRunning(false);
        public void ResumeTime() => SetRunning(true);

        private void SetRunning(bool running)
        {
            if (running != _timeRunning)
            {
                _timeRunning = running;
                ApplyRate();
            }
        }
    }
}
