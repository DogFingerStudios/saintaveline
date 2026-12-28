// AI: Retire lethal hits, preserve population totals and time cleanup after a movement-specific body settles.
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;

namespace SaintAveline.Wildlife
{
    // AI: Share directional response across flying and grounded bodies without coupling the weapon to a rig.
    public readonly struct DeathImpact
    {
        public readonly float3 Direction;
        public readonly float Roll;
        public readonly float Pitch;

        public DeathImpact(float3 direction, quaternion rotation, int slot)
        {
            Direction = math.normalizesafe(direction);
            float3 local = math.mul(math.inverse(rotation), Direction);
            Roll = math.abs(local.x) > 0.05f ? -math.sign(local.x) : ((slot & 1) == 0 ? 1 : -1);
            Pitch = local.z;
        }
    }

    public struct PopulationLosses : IComponentData
    {
        public int Deaths;
        public AnimalDamage Damage;

        public static PopulationLosses Read(EntityManager manager, Entity owner)
        {
            return manager.HasComponent<PopulationLosses>(owner)
                ? manager.GetComponentData<PopulationLosses>(owner) : default;
        }
    }

    internal struct AnimalRemains : IComponentData
    {
        public float TimeLeft;
        private float _unsettled;

        public bool Expired(bool settled, float dt)
        {
            if (!settled)
            {
                // AI: Bound falls over open water and rigs that cannot finish a collapse.
                _unsettled += dt;
                return _unsettled >= 20;
            }
            TimeLeft -= dt;
            return TimeLeft <= 0;
        }
    }

    public abstract partial class AnimalDeathSystem : SystemBase
    {
        private EntityQuery _living;
        private EntityQuery _bodies;
        private EntityArchetype _body;

        protected abstract ComponentType LivingType { get; }
        protected abstract ComponentType BodyType { get; }
        protected abstract void BeginDeath(Entity id, in Animal animal, in DeathImpact impact);
        protected abstract bool Settled(Entity id, float dt);
        protected virtual void Recycle(Entity id)
        {
        }

        protected sealed override void OnCreate()
        {
            _living = GetEntityQuery(ComponentType.ReadOnly<AnimalDamage>(), ComponentType.ReadOnly<Animal>(), LivingType);
            _living.SetChangedVersionFilter(ComponentType.ReadOnly<AnimalDamage>());
            _bodies = GetEntityQuery(ComponentType.ReadWrite<AnimalRemains>(), BodyType);
            _body = EntityManager.CreateArchetype(typeof(Animal), typeof(LocalTransform), typeof(AnimalRemains), BodyType);
        }

        protected sealed override void OnUpdate()
        {
            float dt = World.Time.DeltaTime;
            if (dt <= 0)
            {
                return;
            }
            var manager = EntityManager;
            using var bodies = _bodies.ToEntityArray(Allocator.Temp);
            foreach (var id in bodies)
            {
                var remains = manager.GetComponentData<AnimalRemains>(id);
                if (remains.Expired(Settled(id, dt), dt))
                {
                    Recycle(id);
                    manager.DestroyEntity(id);
                    continue;
                }
                manager.SetComponentData(id, remains);
            }

            if (_living.IsEmpty)
            {
                return;
            }
            using var damage = _living.ToComponentDataArray<AnimalDamage>(Allocator.Temp);
            using var ids = _living.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < ids.Length; i++)
            {
                if (damage[i].Lethal)
                {
                    Retire(ids[i], damage[i]);
                }
            }
        }

        private void Retire(Entity id, in AnimalDamage damage)
        {
            var manager = EntityManager;
            var animal = manager.GetComponentData<Animal>(id);
            var owner = animal.Population;
            if (owner != id)
            {
                var losses = PopulationLosses.Read(manager, owner);
                losses.Deaths++;
                losses.Damage.Hits += damage.Hits;
                losses.Damage.Total += damage.Total;
                manager.AddComponentData(owner, losses);
            }
            // AI: Preserve ownership for reset. Strip movement, threats, needs, personal claims and damage together.
            var pose = manager.GetComponentData<LocalTransform>(id);
            BeginDeath(id, animal, new DeathImpact(damage.Direction, pose.Rotation, animal.Slot));
            manager.SetArchetype(id, _body);
            manager.SetComponentData(id, new AnimalRemains { TimeLeft = damage.CleanupSeconds });
        }
    }
}
