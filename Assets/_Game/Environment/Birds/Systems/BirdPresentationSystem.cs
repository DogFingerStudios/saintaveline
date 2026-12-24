using Unity.Entities;
using Unity.Transforms;
using UnityEngine;

namespace SaintAveline.Birds
{
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    public partial class BirdPresentationSystem : SystemBase
    {
        private readonly BirdVisualPool _pool = new BirdVisualPool();
        private int _reportedCount = -1;

        protected override void OnUpdate()
        {
            if (!SystemAPI.TryGetSingleton<BirdSpawner>(out var settings))
            {
                _pool.Clear();
                _reportedCount = -1;
                return;
            }

            GameObject prefab = settings.Visual.Value;
            if (!prefab)
            {
                _pool.Clear();
                if (_reportedCount != -2)
                {
                    Debug.LogError("[Birds] Spawner loaded without a visual prefab. Check the Birds SubScene.");
                    _reportedCount = -2;
                }
                return;
            }

            _pool.Resize(prefab, settings.Count);
            int count = 0;
            foreach (var (bird, pose) in SystemAPI.Query<RefRO<Bird>, RefRO<LocalTransform>>())
            {
                _pool[bird.ValueRO.Slot].SetPositionAndRotation(pose.ValueRO.Position, pose.ValueRO.Rotation);
                count++;
            }

            ReportPopulation(settings, count, prefab);
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private void ReportPopulation(BirdSpawner settings, int count, GameObject prefab)
        {
            if (_reportedCount == count)
            {
                return;
            }

            _reportedCount = count;
            int active = 0;
            for (int i = 0; i < settings.Count; i++)
            {
                var renderer = _pool[i].GetComponentInChildren<SkinnedMeshRenderer>();
                if (renderer && renderer.enabled && renderer.sharedMesh && renderer.sharedMaterial)
                {
                    active++;
                }
            }

            string report = $"[Birds] {count}/{settings.Count} entities, {active} active renderers at {settings.Center}.";
            if (active != settings.Count || count != settings.Count)
            {
                Debug.LogWarning(report, prefab);
            }
            else
            {
                Debug.Log(report, settings.Count > 0 ? _pool[0].parent.gameObject : prefab);
            }

        }

        protected override void OnDestroy()
        {
            _pool.Clear();
        }
    }
}
