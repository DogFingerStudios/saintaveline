// AI: Pool spatial voices for animal calls and alarms.
using System.Collections.Generic;
using UnityEngine;
using Random = Unity.Mathematics.Random;

namespace SaintAveline.Wildlife
{
    internal sealed class AnimalCalls
    {
        internal sealed class Voice
        {
            public readonly AudioSource Source;
            public int Slot;
            public float Gain;

            public Voice(Transform root)
            {
                var emitter = new GameObject("Animal calls");
                emitter.transform.SetParent(root, false);
                Source = emitter.AddComponent<AudioSource>();
                Source.playOnAwake = false;
                Source.spatialBlend = 1;
                Source.rolloffMode = AudioRolloffMode.Linear;
                Source.dopplerLevel = 0;
            }

            public void Follow(AnimalSpecies species, IReadOnlyList<AnimalVisual> slots)
            {
                Source.transform.position = slots[Slot].transform.position;
                Source.volume = species.Volume * Gain;
                Source.maxDistance = species.AudibleRange;
            }
        }

        // AI: Interpolate between tuning points, saturating at the largest group.
        private static readonly (int Count, int Voices, float Min, float Max)[] _levels =
        {
            (1, 1, 10, 25),
            (10, 3, 3, 8),
            (50, 5, 1, 4),
            (100, 8, 0.5f, 2),
            (500, 16, 0.1f, 0.8f)
        };

        private readonly List<Voice> _voices = new List<Voice>();
        private Random _random;
        private float _delay;
        private int _remaining;
        private int _lastSlot;
        private int _count;
        private int _limit;
        private Vector2 _intervalScale;

        public void Reset(uint seed)
        {
            _random = new Random(seed);
            _voices.Clear();
            _count = 0;
        }

        private void Configure(int count)
        {
            _count = count;
            _lastSlot = -1;
            _remaining = 0;
            for (int i = 1; i < _levels.Length; i++)
            {
                var low = _levels[i - 1];
                var high = _levels[i];
                if (count > high.Count && i < _levels.Length - 1)
                {
                    continue;
                }
                float t = Mathf.InverseLerp(low.Count, high.Count, count);
                _limit = Mathf.RoundToInt(Mathf.Lerp(low.Voices, high.Voices, t));
                _intervalScale = new Vector2(Mathf.Lerp(low.Min, high.Min, t) / _levels[0].Min,
                    Mathf.Lerp(low.Max, high.Max, t) / _levels[0].Max);
                break;
            }
            foreach (Voice voice in _voices)
            {
                voice.Source.Stop();
            }
        }

        public void Tick(AnimalSpecies species, IReadOnlyList<AnimalVisual> slots, int count, GameObject root, float deltaTime)
        {
            if (!species.HasCalls)
            {
                count = 0;
            }
            if (_count != count)
            {
                Configure(count);
                _delay = _random.NextFloat(0.1f, species.CallInterval.y * _intervalScale.y);
            }
            if (count == 0 || deltaTime <= 0 || AudioListener.pause)
            {
                return;
            }

            Voice free = null;
            int active = 0;
            foreach (Voice voice in _voices)
            {
                if (voice.Source.isPlaying && slots[voice.Slot].Silent)
                {
                    voice.Source.Stop();
                }
                if (!voice.Source.isPlaying)
                {
                    free = voice;
                    continue;
                }
                active++;
                voice.Follow(species, slots);
            }

            _delay -= deltaTime;
            if (_delay > 0 || active >= _limit || active >= count)
            {
                return;
            }

            Vector2 interval = Vector2.Scale(species.CallInterval, _intervalScale);
            _delay = _random.NextFloat(interval.x, interval.y);
            AudioClip call = species.PickCall(ref _random);
            if (!call)
            {
                return;
            }

            int slot = ChooseCaller(slots, count);
            if (slot < 0)
            {
                return;
            }
            if (free == null)
            {
                free = new Voice(root.transform);
                _voices.Add(free);
            }
            free.Slot = slot;
            free.Gain = _random.NextFloat(0.8f, 1f);
            free.Follow(species, slots);
            free.Source.pitch = _random.NextFloat(0.92f, 1.08f);
            free.Source.clip = call;
            free.Source.Play();
            _lastSlot = slot;

            if (count > 1)
            {
                ScheduleResponse(species.ReplyChance, interval.x);
            }
        }

        private void ScheduleResponse(float replyChance, float minimumDelay)
        {
            if (_remaining == 0)
            {
                _remaining = _random.NextInt(3, 8);
            }
            if (--_remaining == 0)
            {
                _delay += _random.NextFloat(1.5f, 4f);
            }
            else if (_random.NextFloat() < replyChance)
            {
                // AI: An answering animal starts near the short end of the active interval.
                _delay = Mathf.Lerp(minimumDelay, _delay, 0.2f);
            }
        }

        private int ChooseCaller(IReadOnlyList<AnimalVisual> slots, int count)
        {
            int start = _random.NextInt(count);
            for (int i = 0; i < count; i++)
            {
                int slot = (start + i) % count;
                if (slot != _lastSlot && !slots[slot].Silent && !IsCalling(slot))
                {
                    return slot;
                }
            }
            return _lastSlot >= 0 && !slots[_lastSlot].Silent && !IsCalling(_lastSlot) ? _lastSlot : -1;
        }

        private bool IsCalling(int slot)
        {
            foreach (Voice voice in _voices)
            {
                if (voice.Slot == slot && voice.Source.isPlaying)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
