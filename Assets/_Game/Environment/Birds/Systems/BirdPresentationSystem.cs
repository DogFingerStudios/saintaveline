using System.Collections.Generic;
using Unity.Entities;
using Unity.Transforms;

namespace SaintAveline.Birds
{
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    public partial class BirdPresentationSystem : SystemBase
    {
        private readonly Dictionary<Entity, BirdVisualPool> _pools = new Dictionary<Entity, BirdVisualPool>();
        private readonly List<Entity> _removed = new List<Entity>();

        protected override void OnUpdate()
        {
            foreach (var (settings, owner) in SystemAPI.Query<RefRO<BirdSpawner>>().WithEntityAccess())
            {
                if (!_pools.TryGetValue(owner, out var pool))
                {
                    pool = new BirdVisualPool();
                    _pools.Add(owner, pool);
                }
                pool.Prepare(settings.ValueRO);
            }

            foreach (var (bird, pose) in SystemAPI.Query<RefRO<Bird>, RefRO<LocalTransform>>())
            {
                if (_pools.TryGetValue(bird.ValueRO.Flock, out var pool))
                {
                    pool.Apply(bird.ValueRO.Slot, pose.ValueRO);
                }
            }

            _removed.Clear();
            foreach (var entry in _pools)
            {
                if (!entry.Value.Present(SystemAPI.Time.DeltaTime))
                {
                    entry.Value.Clear();
                    _removed.Add(entry.Key);
                }
            }
            foreach (Entity owner in _removed)
            {
                _pools.Remove(owner);
            }
        }

        protected override void OnDestroy()
        {
            foreach (var pool in _pools.Values)
            {
                pool.Clear();
            }
            _pools.Clear();
        }
    }
}
