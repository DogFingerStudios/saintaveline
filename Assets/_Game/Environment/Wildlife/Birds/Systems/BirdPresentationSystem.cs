// AI: BirdPresentationSystem blends contact poses, reuses population visuals and adjusts call frequency for the current routine.
using SaintAveline.Wildlife;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Transforms;

namespace SaintAveline.Birds
{
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    public partial class BirdPresentationSystem : SystemBase
    {
        private readonly Dictionary<Entity, AnimalVisualPool<BirdVisual>> _pools = new Dictionary<Entity, AnimalVisualPool<BirdVisual>>();
        private readonly List<Entity> _removed = new List<Entity>();

        protected override void OnUpdate()
        {
            foreach (var (settings, owner) in SystemAPI.Query<RefRO<BirdSpawner>>().WithEntityAccess())
            {
                if (!_pools.TryGetValue(owner, out var pool))
                {
                    pool = new AnimalVisualPool<BirdVisual>();
                    _pools.Add(owner, pool);
                }
                BirdSpecies species = settings.ValueRO.Species.Value;
                pool.Prepare(settings.ValueRO.Population, species, species ? species.VisualPrefab : null, "flock");
            }

            float deltaTime = SystemAPI.Time.DeltaTime;
            foreach (var (bird, pose, flight, visit, entity) in SystemAPI.Query<RefRO<Animal>, RefRO<LocalTransform>,
                RefRO<BirdVelocity>, RefRO<BirdVisit>>().WithEntityAccess())
            {
                if (_pools.TryGetValue(bird.ValueRO.Population, out var pool) &&
                    pool.TryPlace(World, entity, bird.ValueRO.Slot, pose.ValueRO, out var visual))
                {
                    visual.Apply(visit.ValueRO.Pose, flight.ValueRO, deltaTime);
                }
            }

            foreach (var (bird, pose, fall) in SystemAPI.Query<RefRO<Animal>, RefRO<LocalTransform>, RefRO<BirdFall>>())
            {
                if (_pools.TryGetValue(bird.ValueRO.Population, out var pool) &&
                    pool.TryPlaceBody(bird.ValueRO.Slot, pose.ValueRO, out var visual))
                {
                    visual.ApplyDeath(fall.ValueRO);
                }
            }

            var groups = SystemAPI.GetComponentLookup<AnimalGroup>(true);
            _removed.Clear();
            foreach (var entry in _pools)
            {
                float rate = groups.TryGetComponent(entry.Key, out var group) ? group.Plan.Window.CallRate : 0;
                if (!entry.Value.Present(deltaTime, rate > 0 ? rate : 1))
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
