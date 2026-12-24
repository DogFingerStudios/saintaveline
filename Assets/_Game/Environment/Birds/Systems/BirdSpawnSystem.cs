using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SaintAveline.Birds
{
    [UpdateBefore(typeof(BirdMovementSystem))]
    public partial struct BirdSpawnSystem : ISystem
    {
        private EntityQuery _birds;
        private Entity _source;
        private BirdSpawner _settings;

        public void OnCreate(ref SystemState state)
        {
            _birds = state.GetEntityQuery(ComponentType.ReadOnly<Bird>());
        }

        public void OnUpdate(ref SystemState state)
        {
            if (!SystemAPI.TryGetSingletonEntity<BirdSpawner>(out Entity source))
            {
                if (_source != Entity.Null)
                {
                    state.EntityManager.DestroyEntity(_birds);
                    _source = Entity.Null;
                }
                return;
            }

            BirdSpawner settings = SystemAPI.GetComponent<BirdSpawner>(source);
            if (source == _source && settings.Prefab == _settings.Prefab &&
                settings.Count == _settings.Count && settings.Radius == _settings.Radius &&
                settings.Center.Equals(_settings.Center) && settings.Altitude.Equals(_settings.Altitude) &&
                settings.Speed.Equals(_settings.Speed))
            {
                return;
            }

            _source = source;
            _settings = settings;
            EntityManager manager = state.EntityManager;
            manager.DestroyEntity(_birds);
            using var birds = new NativeArray<Entity>(settings.Count, Allocator.Temp);
            manager.Instantiate(settings.Prefab, birds);
            var random = new Random(7319);
            for (int i = 0; i < birds.Length; i++)
            {
                float radius = settings.Radius * random.NextFloat(0.23f, 0.85f);
                float2 offset = random.NextFloat2Direction() *
                    (settings.Radius - radius) * math.sqrt(random.NextFloat());
                float height = random.NextFloat(settings.Altitude.x, settings.Altitude.y);
                float clearance = math.min(height - settings.Altitude.x, settings.Altitude.y - height);
                float speed = random.NextFloat(settings.Speed.x, settings.Speed.y);
                manager.SetComponentData(birds[i], new Bird { Slot = i });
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
