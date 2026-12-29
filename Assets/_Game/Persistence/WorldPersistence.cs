// AI: WorldPersistence validates world sections without a scene and resolves the destination controllers only on capture or restore.
using System;
using KeepDriving;

namespace SaintAveline.Persistence
{
    internal static class WorldPersistence
    {
        private sealed class ClockSection : JsonPersistent<GameTimeController.ClockState>
        {
            public override string PersistenceId => "world.clock";
            protected override GameTimeController.ClockState Capture() =>
                GameTimeController.Instance.CaptureClock(new GameTimeController.ClockState());
            protected override void Validate(GameTimeController.ClockState state) => state.Validate();
            protected override void Restore(GameTimeController.ClockState state) => GameTimeController.Instance.RestoreClock(state);
        }

        private sealed class WeatherSection : JsonPersistent<WeatherController.WeatherState>
        {
            public override string PersistenceId => "world.weather";
            protected override WeatherController.WeatherState Capture() => WeatherController.Instance.CaptureWeather();
            protected override void Validate(WeatherController.WeatherState state) => state.Validate();
            protected override void Restore(WeatherController.WeatherState state) => WeatherController.Instance.RestoreWeather(state);
        }

        private static readonly ClockSection _clock = new();
        private static readonly WeatherSection _weather = new();

        public static void Register(SaveManager manager)
        {
            manager.Register(_clock);
            manager.Register(_weather);
        }

        public static void RequireControllers()
        {
            if (!GameTimeController.Instance || !WeatherController.Instance)
            {
                throw new InvalidOperationException("The gameplay scene needs active clock and weather controllers.");
            }
        }

        public static string Describe(SaveData data)
        {
            var time = _clock.ReadState(data.SectionJson(_clock.PersistenceId));
            var weather = _weather.ReadState(data.SectionJson(_weather.PersistenceId));
            int minute = (int)time.Minute;
            return $"Day {time.ElapsedDays + 1}   {minute / 60:00}:{minute % 60:00}   ·   {weather.Preset}";
        }
    }
}
