// AI: StartupProfile aggregates main-thread initialization costs across game assemblies for one scene switch.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace SaintAveline.Shared
{
    public sealed class StartupProfile : IDisposable
    {
        private static StartupProfile _current;
        private readonly Func<double> _clock;
        private readonly Dictionary<string, Sample> _samples = new();
        private readonly double _start;
        private double? _loaded;
        private double _accounted;

        private sealed class Sample
        {
            public int Calls;
            public double Total;
            public double Peak;
        }

        public StartupProfile(Func<double> clock = null)
        {
            _clock = clock ?? Seconds;
            _start = _clock();
            _current = this;
        }

        private static double Seconds() => (double)Stopwatch.GetTimestamp() / Stopwatch.Frequency;

        public void SceneLoaded()
        {
            _loaded ??= _clock();
        }

        public static Scope Measure(string name) => new(_current, name);

        public readonly struct Scope : IDisposable
        {
            private readonly StartupProfile _owner;
            private readonly string _name;
            private readonly double _start;
            private readonly double _previous;

            internal Scope(StartupProfile owner, string name)
            {
                _owner = owner;
                _name = name;
                _previous = owner?._accounted ?? 0;
                _start = owner?._clock() ?? 0;
            }

            public void Dispose()
            {
                if (_owner != null)
                {
                    // AI: Subtract nested scopes so a child is counted only once.
                    double nested = _owner._accounted - _previous;
                    _owner.Record(_name, Math.Max(0, _owner._clock() - _start - nested));
                }
            }
        }

        private void Record(string name, double seconds)
        {
            if (!_samples.TryGetValue(name, out var sample))
            {
                sample = new Sample();
                _samples.Add(name, sample);
            }
            sample.Calls++;
            sample.Total += seconds;
            sample.Peak = Math.Max(sample.Peak, seconds);
            _accounted += seconds;
        }

        public string Report()
        {
            double end = _clock();
            var text = new StringBuilder("[Loading] Scene activation through gameplay readiness");
            if (_loaded.HasValue)
            {
                text.AppendLine().Append($"Release to sceneLoaded {(_loaded.Value - _start) * 1000:F1} ms, " +
                    $"sceneLoaded to ready {(end - _loaded.Value) * 1000:F1} ms.");
            }
            text.AppendLine().Append($"Outside measured scopes {Math.Max(0, end - _start - _accounted) * 1000:F1} ms.");
            foreach (var pair in _samples.OrderByDescending(entry => entry.Value.Total))
            {
                var sample = pair.Value;
                text.AppendLine().Append($"{pair.Key}: {sample.Total * 1000:F2} ms self, " +
                    $"{sample.Calls} calls, {sample.Peak * 1000:F2} ms peak self.");
            }
            return text.ToString();
        }

        public void Dispose()
        {
            if (_current == this)
            {
                _current = null;
            }
        }
    }
}
