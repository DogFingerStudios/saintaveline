// AI: Retire lethal hits before wildlife decisions and simulate only gravity, contact and cleanup on the remaining body.
using System.Collections.Generic;
using SaintAveline.Wildlife;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

#if UNITY_EDITOR
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("EditorTests")]
#endif

namespace SaintAveline.Birds
{
    internal struct BirdFall : IComponentData
    {
        public float3 Velocity;
        public float TimeLeft;
        public bool Settled;
        private float _airTime;
        private const float _radius = 0.055f;

        public void Land(ref LocalTransform pose, float3 point, float3 normal)
        {
            var forward = math.forward(pose.Rotation);
            var tangent = math.normalizesafe(forward - normal * math.dot(forward, normal), math.forward());
            pose.Position = point + normal * _radius;
            pose.Rotation = math.mul(quaternion.LookRotationSafe(tangent, normal), quaternion.RotateZ(math.PIHALF));
            Velocity = default;
            Settled = true;
        }

        public bool Expired(ref LocalTransform pose, float dt)
        {
            if (Settled)
            {
                TimeLeft -= dt;
                return TimeLeft <= 0;
            }

            // AI: Bound missed terrain or open water and sweep every segment to prevent tunneling.
            _airTime += dt;
            if (_airTime >= 20)
            {
                return true;
            }
            float3 gravity = Physics.gravity;
            float3 delta = (Velocity + gravity * (0.5f * dt)) * dt;
            Velocity += gravity * dt;
            float distance = math.length(delta);
            if (distance > 0 && Physics.SphereCast(pose.Position + math.up() * _radius, _radius,
                delta / distance, out var hit, distance, Physics.DefaultRaycastLayers & ~WeaponTrace.WildlifeMask,
                QueryTriggerInteraction.Ignore))
            {
                if (hit.normal.y > 0.25f)
                {
                    Land(ref pose, hit.point, hit.normal);
                }
                else
                {
                    pose.Position = (float3)hit.point + (float3)hit.normal * (_radius + 0.002f) - math.up() * _radius;
                    Velocity = Vector3.ProjectOnPlane(Velocity, hit.normal) * 0.5f;
                }
                return false;
            }
            pose.Position += delta;
            pose.Rotation = math.mul(pose.Rotation, quaternion.RotateZ(4 * dt));
            return false;
        }
    }

    [UpdateAfter(typeof(BirdSpawnSystem))]
    [UpdateBefore(typeof(WildlifeThreatSystem))]
    [UpdateBefore(typeof(BirdVisitSystem))]
    public partial class BirdDeathSystem : SystemBase
    {
        private readonly List<Entity> _pending = new List<Entity>();
        private EntityArchetype _body;

        protected override void OnCreate()
        {
            _body = EntityManager.CreateArchetype(typeof(Animal), typeof(LocalTransform), typeof(BirdFall));
        }

        protected override void OnUpdate()
        {
            float dt = SystemAPI.Time.DeltaTime;
            if (dt <= 0)
            {
                return;
            }
            _pending.Clear();
            foreach (var (fall, pose, id) in SystemAPI.Query<RefRW<BirdFall>, RefRW<LocalTransform>>().WithEntityAccess())
            {
                if (fall.ValueRW.Expired(ref pose.ValueRW, dt))
                {
                    _pending.Add(id);
                }
            }
            foreach (var id in _pending)
            {
                EntityManager.DestroyEntity(id);
            }
            _pending.Clear();
            foreach (var (damage, id) in SystemAPI.Query<RefRO<AnimalDamage>>().WithAll<BirdVelocity>()
                .WithChangeFilter<AnimalDamage>().WithEntityAccess())
            {
                if (damage.ValueRO.Lethal)
                {
                    _pending.Add(id);
                }
            }
            foreach (var id in _pending)
            {
                Retire(id);
            }
        }

        private void Retire(Entity id)
        {
            var manager = EntityManager;
            var animal = manager.GetComponentData<Animal>(id);
            var damage = manager.GetComponentData<AnimalDamage>(id);
            var owner = manager.GetComponentData<FlockRoute>(animal.Population);
            owner.Deaths++;
            owner.LostDamage.Hits += damage.Hits;
            owner.LostDamage.Total += damage.Total;
            manager.SetComponentData(animal.Population, owner);

            // AI: The habitat registry rebuilds its occupancy from the adjusted claims after this system.
            var route = manager.GetComponentData<FlockRoute>(animal.Group);
            route.Count--;
            manager.SetComponentData(animal.Group, route);
            var claim = manager.GetComponentData<HabitatReservation>(animal.Group);
            claim.Slots = math.max(0, claim.Slots - 1);
            if (route.Count == 0)
            {
                claim = new HabitatReservation { Managed = claim.Managed };
            }
            manager.SetComponentData(animal.Group, claim);

            var pose = manager.GetComponentData<LocalTransform>(id);
            var species = manager.GetComponentData<BirdSpawner>(animal.Population).Species.Value;
            var fall = new BirdFall { TimeLeft = species.CleanupSeconds };
            var visit = manager.GetComponentData<BirdVisit>(id);
            if (manager.IsComponentEnabled<BirdPerched>(id) ||
                (manager.IsComponentEnabled<BirdHopping>(id) && visit.Pose != BirdPose.Hop))
            {
                fall.Land(ref pose, pose.Position, math.up());
            }
            else
            {
                fall.Velocity = manager.IsComponentEnabled<BirdSteering>(id)
                    ? manager.GetComponentData<BirdVelocity>(id).Velocity
                    : visit.TravelVelocity;
            }

            // AI: Keep ownership and slot for population reset. Remove all living behavior in one change.
            manager.SetArchetype(id, _body);
            manager.SetComponentData(id, pose);
            manager.SetComponentData(id, fall);
        }
    }
}
