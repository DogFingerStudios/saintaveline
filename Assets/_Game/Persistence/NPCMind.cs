// AI: Store current NPC emotions and only the profile settings changed since scene initialization.
using System;
using System.Collections.Generic;
using System.IO;

namespace SaintAveline.Persistence
{
    [Serializable]
    internal sealed class NPCMind
    {
        [Serializable]
        internal struct Change
        {
            public string Key;
            public float Value;
        }

        public float Comfort;
        public float Calmness;
        public float Composure;
        public Change[] Overrides;

        private sealed class Setting
        {
            public readonly Func<EntityProfile, float> Read;
            public readonly Action<EntityProfile, float> Write;
            public readonly float Minimum;

            public Setting(Func<EntityProfile, float> read, Action<EntityProfile, float> write, float minimum = -1f)
            {
                Read = read;
                Write = write;
                Minimum = minimum;
            }
        }

        private static readonly Dictionary<string, Setting> _settings = new()
        {
            ["Trusting"] = new(p => p.Personality.Trusting, (p, v) => p.Personality.Trusting = v),
            ["Empathy"] = new(p => p.Personality.Empathy, (p, v) => p.Personality.Empathy = v),
            ["Courage"] = new(p => p.Personality.Courage, (p, v) => p.Personality.Courage = v),
            ["Dutifulness"] = new(p => p.Personality.Dutifulness, (p, v) => p.Personality.Dutifulness = v),
            ["BaseComfortRate"] = new(p => p.MentalState.BaseComfortRate, (p, v) => p.MentalState.BaseComfortRate = v, 0),
            ["BaseCalmRate"] = new(p => p.MentalState.BaseCalmRate, (p, v) => p.MentalState.BaseCalmRate = v, 0),
            ["ReturnToBaseComposureRate"] = new(p => p.MentalState.ReturnToBaseComposureRate,
                (p, v) => p.MentalState.ReturnToBaseComposureRate = v, 0)
        };

        internal sealed class Baseline
        {
            private readonly Dictionary<string, float> _values = new();

            public Baseline(EntityProfile profile)
            {
                foreach (var pair in _settings)
                {
                    _values.Add(pair.Key, pair.Value.Read(profile));
                }
            }

            public NPCMind Capture(EntityProfile profile)
            {
                var changes = new List<Change>();
                foreach (var pair in _settings)
                {
                    float current = pair.Value.Read(profile);
                    if (current != _values[pair.Key])
                    {
                        changes.Add(new Change { Key = pair.Key, Value = current });
                    }
                }
                var state = profile.MentalState;
                return new NPCMind
                {
                    Comfort = state.Comfort,
                    Calmness = state.Calmness,
                    Composure = state.Composure,
                    Overrides = changes.ToArray()
                };
            }
        }

        public void Validate()
        {
            if (!(Math.Abs(Comfort) <= 1 && Math.Abs(Calmness) <= 1 && Math.Abs(Composure) <= 1)
                || Overrides == null || Overrides.Length > _settings.Count)
            {
                throw new InvalidDataException("Invalid NPC mental state.");
            }
            var seen = new HashSet<string>();
            foreach (var change in Overrides)
            {
                if (change.Key == null || !_settings.TryGetValue(change.Key, out var setting)
                    || !seen.Add(change.Key) || !(change.Value >= setting.Minimum && change.Value <= 1))
                {
                    throw new InvalidDataException("Invalid NPC personality or recovery override.");
                }
            }
        }

        public void Apply(EntityProfile profile)
        {
            foreach (var change in Overrides)
            {
                _settings[change.Key].Write(profile, change.Value);
            }
            profile.MentalState.Restore(Comfort, Calmness, Composure);
        }
    }
}
