// AI: AnimalVisualPool scales call timing and reuses population visuals and groups them under the scene wildlife root when present.
using System.Collections.Generic;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace SaintAveline.Wildlife
{
    // AI: Each population owns its slots, even when several populations share one species profile.
    public sealed class AnimalVisualPool<T> where T : AnimalVisual
    {
        private readonly List<T> _slots = new List<T>();
        private readonly List<T> _callers = new List<T>();
        private readonly AnimalCalls _calls = new AnimalCalls();
        private GameObject _root;
        private AnimalSpecies _species;
        private T _prefab;
        private int _active;
        private int _placed;
        private uint _placement;
        private int _reportedCount = -1;
        private bool _prepared;
        private float _animationSpeed;

        public void Prepare(in AnimalPopulation settings, AnimalSpecies species, T prefab, string groupName)
        {
            if (!species || !prefab)
            {
                return;
            }

            if (!_root || species != _species || prefab != _prefab)
            {
                Clear();
                _species = species;
                _prefab = prefab;
                _root = new GameObject($"{species.name} {groupName}");
                var wildlife = GameObject.Find("/== WILDLIFE ==");
                if (wildlife)
                {
                    _root.transform.SetParent(wildlife.transform, false);
                }

                _calls.Reset(settings.Seed);
            }

            if (_root.transform.position != (Vector3)settings.Center)
            {
                _root.transform.position = settings.Center;
            }
            _prepared = true;
            _placed = 0;
            _placement++;
            while (_active > settings.Count)
            {
                _slots[--_active].gameObject.SetActive(false);
            }
            if (_animationSpeed != species.AnimationSpeed)
            {
                _animationSpeed = species.AnimationSpeed;
                for (int i = 0; i < _active; i++)
                {
                    _slots[i].SetAnimationSpeed(_animationSpeed);
                }
            }
            while (_active < settings.Count)
            {
                if (_active == _slots.Count)
                {
                    _slots.Add(Object.Instantiate(_prefab, _root.transform));
                }
                else
                {
                    _slots[_active].gameObject.SetActive(true);
                }
                _slots[_active].SetAnimationSpeed(species.AnimationSpeed);
                _active++;
            }
        }

        private bool TryPosition(int slot, in LocalTransform pose, out T visual)
        {
            visual = null;
            if (!_prepared || slot < 0 || slot >= _active)
            {
                return false;
            }
            visual = _slots[slot];
            visual.transform.SetPositionAndRotation(pose.Position, pose.Rotation);
            return true;
        }

        public bool TryPlace(World world, Entity entity, int slot, in LocalTransform pose, out T visual)
        {
            if (!TryPosition(slot, pose, out visual))
            {
                return false;
            }
            visual.Bind(world, entity, _placement);
            _placed++;
            return true;
        }

        public bool TryPlaceBody(int slot, in LocalTransform pose, out T visual)
        {
            if (!TryPosition(slot, pose, out visual))
            {
                return false;
            }
            visual.Retire(_placement);
            return true;
        }

        public bool Present(float deltaTime, float callRate = 1)
        {
            if (!_prepared)
            {
                return false;
            }

            _prepared = false;
            var callers = _slots;
            if (_placed != _active)
            {
                _callers.Clear();
                callers = _callers;
                for (int i = 0; i < _active; i++)
                {
                    _slots[i].ReleaseIfMissing(_placement);
                    if (_slots[i].Living)
                    {
                        callers.Add(_slots[i]);
                    }
                }
            }
            _calls.Tick(_species, callers, _placed, _root, deltaTime * callRate);
            ReportPopulation();
            return true;
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private void ReportPopulation()
        {
            if (_reportedCount == _placed)
            {
                return;
            }

            _reportedCount = _placed;
            int active = 0;
            for (int i = 0; i < _active; i++)
            {
                if (!_slots[i].Living)
                {
                    continue;
                }
                foreach (var renderer in _slots[i].GetComponentsInChildren<Renderer>())
                {
                    if (renderer.enabled && renderer.sharedMaterial)
                    {
                        active++;
                        break;
                    }
                }
            }
            string report = $"[Wildlife] {_species.name} {_placed}/{_active} entities, {active} active renderers.";
            if (active != _placed)
            {
                Debug.LogWarning(report, _root);
            }
            else
            {
                Debug.Log(report, _root);
            }
        }

        public void Clear()
        {
            if (_root)
            {
                _root.SetActive(false);
                Object.Destroy(_root);
            }
            _slots.Clear();
            _callers.Clear();
            _active = 0;
            _reportedCount = -1;
            _root = null;
            _prefab = null;
            _species = null;
        }
    }
}
