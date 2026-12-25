using System.Collections.Generic;
using Unity.Transforms;
using UnityEngine;

namespace SaintAveline.Birds
{
    // AI: Each flock owns its slots, even when several flocks share one species profile.
    internal sealed class BirdVisualPool
    {
        private readonly List<BirdVisual> _slots = new List<BirdVisual>();
        private readonly BirdCalls _calls = new BirdCalls();
        private GameObject _root;
        private BirdSpecies _species;
        private BirdVisual _prefab;
        private int _active;
        private int _placed;
        private int _reportedCount = -1;
        private bool _prepared;
        private float _animationSpeed;

        public void Prepare(in BirdSpawner settings)
        {
            BirdSpecies species = settings.Species.Value;
            if (!species || !species.VisualPrefab)
            {
                return;
            }

            if (!_root || species != _species || species.VisualPrefab != _prefab)
            {
                Clear();
                _species = species;
                _prefab = species.VisualPrefab;
                _root = new GameObject($"{species.name} flock");
                _calls.Reset(settings.Seed);
            }

            if (_root.transform.position != (Vector3)settings.Center)
            {
                _root.transform.position = settings.Center;
            }
            _prepared = true;
            _placed = 0;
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

        public void Apply(int slot, in LocalTransform pose, in BirdVelocity flight, BirdPose activity, float deltaTime)
        {
            if (_prepared && slot < _active)
            {
                _slots[slot].transform.SetPositionAndRotation(pose.Position, pose.Rotation);
                _slots[slot].Apply(activity, flight, deltaTime);
                _placed++;
            }
        }

        public bool Present(float deltaTime)
        {
            if (!_prepared)
            {
                return false;
            }

            _prepared = false;
            _calls.Tick(_species, _slots, _placed, _root, deltaTime);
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
                foreach (var renderer in _slots[i].GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (renderer.enabled && renderer.sharedMesh && renderer.sharedMaterial)
                    {
                        active++;
                        break;
                    }
                }
            }
            string report = $"[Birds] {_species.name} {_placed}/{_active} entities, {active} active renderers.";
            if (active != _active || _placed != _active)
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
            _active = 0;
            _reportedCount = -1;
            _root = null;
            _prefab = null;
            _species = null;
        }
    }
}
