// AI: Retire lethal hits before wildlife decisions and simulate only gravity, contact and cleanup on the remaining body.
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
        public bool Settled;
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

        public bool Advance(ref LocalTransform pose, float dt)
        {
            if (Settled)
            {
                return true;
            }

            // AI: Sweep each flight segment to prevent tunneling through terrain.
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
    public partial class BirdDeathSystem : AnimalDeathSystem
    {
        protected override ComponentType LivingType => ComponentType.ReadOnly<BirdVelocity>();
        protected override ComponentType BodyType => ComponentType.ReadWrite<BirdFall>();

        protected override bool Settled(Entity id, float dt)
        {
            var fall = EntityManager.GetComponentData<BirdFall>(id);
            if (fall.Settled)
            {
                return true;
            }
            var pose = EntityManager.GetComponentData<LocalTransform>(id);
            bool settled = fall.Advance(ref pose, dt);
            EntityManager.SetComponentData(id, fall);
            EntityManager.SetComponentData(id, pose);
            return settled;
        }

        protected override void BeginDeath(Entity id, in Animal animal)
        {
            var manager = EntityManager;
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
            var fall = new BirdFall();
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

            manager.SetComponentData(id, pose);
            manager.AddComponentData(id, fall);
        }
    }
}
