using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace SaintAveline.Birds
{
    [UpdateBefore(typeof(BirdMovementSystem))]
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
            var random = new Random(settings.Seed);
            for (int i = 0; i < birds.Length; i++)
            {
                float radius = settings.Radius * random.NextFloat(0.23f, 0.85f);
                float2 offset = random.NextFloat2Direction() *
                    (settings.Radius - radius) * math.sqrt(random.NextFloat());
                float height = random.NextFloat(settings.Altitude.x, settings.Altitude.y);
                float clearance = math.min(height - settings.Altitude.x, settings.Altitude.y - height);
                float speed = random.NextFloat(settings.Speed.x, settings.Speed.y);
                manager.SetComponentData(birds[i], new Bird { Flock = owner, Slot = i });
                manager.SetComponentData(birds[i], new BirdVelocity
                {
                    Center = settings.Center + new float3(offset.x, height, offset.y),
                    Radius = radius,
                    AngularSpeed = (random.NextBool() ? speed : -speed) / radius,
                    Phase = random.NextFloat(0, 2 * math.PI),
                    ClimbAmplitude = math.min(clearance, math.min(1.5f, radius * 0.08f))
                });
            }
        }
    }
}
