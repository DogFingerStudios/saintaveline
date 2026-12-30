// AI: StartupProfile aggregates main-thread initialization costs and optional row and column breakdowns for one scene switch.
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
            public Breakdown Details;

            public void Add(double seconds)
            {
                Calls++;
                Total += seconds;
                Peak = Math.Max(Peak, seconds);
            }
        }

        // AI: These are alternate views of the same self time. Only the parent sample contributes to accounting.
        private sealed class Breakdown
        {
            private readonly Dictionary<(string Row, string Column), Sample> _cells = new();

            public void Add(string row, string column, double seconds)
            {
                if (!_cells.TryGetValue((row, column), out var cell))
                {
                    cell = new Sample();
                    _cells.Add((row, column), cell);
                }
                cell.Add(seconds);
            }

            public void AppendTo(StringBuilder text, string name)
            {
                var columns = _cells.GroupBy(pair => pair.Key.Column)
                    .OrderByDescending(group => group.Sum(pair => pair.Value.Total))
                    .ThenBy(group => group.Key, StringComparer.Ordinal).ToArray();
                text.AppendLine().Append($"[Loading] {name} breakdown (ms self)");
                foreach (var column in columns)
                {
                    int calls = column.Sum(pair => pair.Value.Calls);
                    double total = column.Sum(pair => pair.Value.Total) * 1000;
                    double peak = column.Max(pair => pair.Value.Peak) * 1000;
                    text.AppendLine().Append($"{column.Key}: {total:F2} total, {calls} calls, {total / calls:F2} mean, {peak:F2} peak");
                }

                text.AppendLine().Append("Slowest calls (ms self)");
                foreach (var pair in _cells.OrderByDescending(pair => pair.Value.Peak).Take(5))
                {
                    text.AppendLine().Append($"{pair.Key.Row} / {pair.Key.Column}: {pair.Value.Peak * 1000:F2}");
                }

                text.AppendLine().Append("Group | Total");
                foreach (var column in columns)
                {
                    text.Append(" | ").Append(column.Key);
                }
                var rows = _cells.GroupBy(pair => pair.Key.Row)
                    .Select(group => (Name: group.Key, Total: group.Sum(pair => pair.Value.Total)))
                    .OrderByDescending(row => row.Total).ThenBy(row => row.Name, StringComparer.Ordinal);
                foreach (var row in rows)
                {
                    text.AppendLine().Append($"{row.Name} | {row.Total * 1000:F2}");
                    foreach (var column in columns)
                    {
                        text.Append(_cells.TryGetValue((row.Name, column.Key), out var cell)
                            ? $" | {cell.Total * 1000:F2}" : " | -");
                    }
                }
            }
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

        public static Scope Measure(string name, string row = null, string column = null)
            => new(_current, name, row, column);

        public readonly struct Scope : IDisposable
        {
            private readonly StartupProfile _owner;
            private readonly string _name;
            private readonly string _row;
            private readonly string _column;
            private readonly double _start;
            private readonly double _previous;

            internal Scope(StartupProfile owner, string name, string row, string column)
            {
                _owner = owner;
                _name = name;
                _row = row;
                _column = column;
                _previous = owner?._accounted ?? 0;
                _start = owner?._clock() ?? 0;
            }

            public void Dispose()
            {
                if (_owner != null)
                {
                    // AI: Subtract nested scopes so a child is counted only once.
                    double nested = _owner._accounted - _previous;
                    _owner.Record(_name, _row, _column, Math.Max(0, _owner._clock() - _start - nested));
                }
            }
        }

        private void Record(string name, string row, string column, double seconds)
        {
            if (!_samples.TryGetValue(name, out var sample))
            {
                sample = new Sample();
                _samples.Add(name, sample);
            }
            sample.Add(seconds);
            if (row != null && column != null)
            {
                sample.Details ??= new Breakdown();
                sample.Details.Add(row, column, seconds);
            }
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
            foreach (var pair in _samples)
            {
                pair.Value.Details?.AppendTo(text, pair.Key);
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
