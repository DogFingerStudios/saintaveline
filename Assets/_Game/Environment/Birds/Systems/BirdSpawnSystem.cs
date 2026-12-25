using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SaintAveline.Birds
{
    [UpdateBefore(typeof(BirdVisitSystem))]
    public partial class BirdSpawnSystem : SystemBase
    {
        private readonly Dictionary<Entity, BirdSpawner> _populations = new Dictionary<Entity, BirdSpawner>();
        private readonly List<Entity> _removed = new List<Entity>();
        private readonly List<Entity> _changed = new List<Entity>();

        protected override void OnUpdate()
        {
            _removed.Clear();
            _changed.Clear();
            foreach (Entity owner in _populations.Keys)
            {
                if (!EntityManager.HasComponent<BirdSpawner>(owner) || EntityManager.HasComponent<Disabled>(owner))
                {
                    _removed.Add(owner);
                }
            }

            foreach (Entity owner in _removed)
            {
                _populations.Remove(owner);
            }

            foreach (var (settings, owner) in SystemAPI.Query<RefRO<BirdSpawner>>().WithEntityAccess())
            {
                if (!_populations.TryGetValue(owner, out var previous) || !previous.Matches(settings.ValueRO))
                {
                    _populations[owner] = settings.ValueRO;
                    _changed.Add(owner);
                }
            }

            if (_removed.Count == 0 && _changed.Count == 0)
            {
                return;
            }

            // AI: Finish the query before making structural changes. Other flocks keep their flight phases.
            using var commands = new EntityCommandBuffer(Allocator.Temp);
            foreach (var (bird, entity) in SystemAPI.Query<RefRO<Bird>>().WithEntityAccess())
            {
                Entity owner = bird.ValueRO.Flock;
                if (!_populations.ContainsKey(owner) || _changed.Contains(owner))
                {
                    commands.DestroyEntity(entity);
                }
            }
            commands.Playback(EntityManager);

            foreach (Entity owner in _changed)
            {
                Spawn(owner, _populations[owner]);
            }
        }

        private void Spawn(Entity owner, BirdSpawner settings)
        {
            if (settings.Count == 0)
            {
                return;
            }

            EntityManager manager = EntityManager;
            using var birds = new NativeArray<Entity>(settings.Count, Allocator.Temp);
            manager.Instantiate(settings.Prefab, birds);
            if (settings.Obstacles != 0)
            {
                manager.AddComponent<BirdProbe>(birds);
            }
            var random = new Random(settings.Seed);
            int obstructed = 0;
            for (int i = 0; i < birds.Length; i++)
            {
                manager.SetComponentData(birds[i], new Bird { Flock = owner, Slot = i });
                var flight = BirdVelocity.Create(settings, random.NextUInt(1, uint.MaxValue));
                // AI: A sphere cast cannot report a surface that already overlaps its origin.
                int retries = 12;
                while (settings.Obstacles != 0 && UnityEngine.Physics.CheckSphere(settings.Center + flight.Offset, settings.Flocking.Clearance,
                    settings.Obstacles, UnityEngine.QueryTriggerInteraction.Ignore))
                {
                    if (retries-- == 0)
                    {
                        obstructed++;
                        break;
                    }
                    flight = BirdVelocity.Create(settings, random.NextUInt(1, uint.MaxValue));
                }
                manager.SetComponentData(birds[i], flight);
                manager.SetComponentData(birds[i], LocalTransform.FromPositionRotation(settings.Center + flight.Offset, flight.Rotation));
                manager.SetComponentData(birds[i], BirdVisit.Create(settings, i));
            }

            if (settings.SpawnFlockMembers)
            {
                // AI: Keep formation choices independent of flight destinations and spawn retries.
                var formation = Random.CreateFromIndex(settings.Seed);
                manager.AddComponent<FlockMember>(birds);
                foreach (Entity bird in birds)
                {
                    manager.SetComponentData(bird, FlockMember.Create(settings, owner, bird, ref formation));
                }
            }
            if (obstructed > 0)
            {
                UnityEngine.Debug.LogWarning($"[Birds] No clear spawn found for {obstructed} birds near {settings.Center}. Adjust the spawner or altitude range.");
            }
        }
    }
}
