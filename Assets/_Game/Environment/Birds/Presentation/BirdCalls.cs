using System.Collections.Generic;
using UnityEngine;
using Random = Unity.Mathematics.Random;

namespace SaintAveline.Birds
{
    // AI: Share one spatial emitter per flock. A call originates at a randomly selected bird.
    internal sealed class BirdCalls
    {
        private Random _random;
        private AudioSource _source;
        private float _delay;

        public void Reset(uint seed)
        {
            _random = new Random(seed);
            _source = null;
            _delay = 0;
        }

        public void Tick(BirdSpecies species, List<BirdVisual> slots, int count, GameObject root, float deltaTime)
        {
            if (count == 0 || !species.HasCalls)
            {
                if (_source && _source.isPlaying)
                {
                    _source.Stop();
                }
                return;
            }

            if (!_source)
            {
                var emitter = new GameObject("Bird calls");
                emitter.transform.SetParent(root.transform, false);
                _source = emitter.AddComponent<AudioSource>();
                _source.playOnAwake = false;
                _source.spatialBlend = 1;
                _source.rolloffMode = AudioRolloffMode.Linear;
                _source.dopplerLevel = 0;
                _delay = _random.NextFloat(1, species.CallInterval.y);
            }

            _source.volume = species.Volume;
            _source.maxDistance = species.AudibleRange;
            _delay -= deltaTime;
            if (_delay > 0 || _source.isPlaying)
            {
                return;
            }

            _delay = _random.NextFloat(species.CallInterval.x, species.CallInterval.y);
            AudioClip call = species.PickCall(ref _random);
            if (call)
            {
                _source.transform.position = slots[_random.NextInt(count)].transform.position;
                _source.clip = call;
                _source.Play();
            }
        }
    }
}
