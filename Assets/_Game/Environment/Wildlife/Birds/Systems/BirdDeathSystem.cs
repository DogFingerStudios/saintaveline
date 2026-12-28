// AI: Retire lethal hits before wildlife decisions and use directional momentum, gravity and a short roll onto the support plane on the remaining body.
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
        public float Roll;
        public bool Contact;
        public bool Settled;
        private float _elapsed;
        private quaternion _start;
        private quaternion _target;
        private const float _radius = 0.055f;

        public void Land(ref LocalTransform pose, float3 point, float3 normal)
        {
            float3 forward = math.forward(pose.Rotation);
            float3 tangent = math.normalizesafe(forward - normal * math.dot(forward, normal),
                math.normalizesafe(math.cross(math.right(), normal), math.forward()));
            pose.Position = point + normal * _radius;
            _start = pose.Rotation;
            _target = math.mul(quaternion.LookRotationSafe(tangent, normal), quaternion.RotateZ(Roll * math.PIHALF));
            Velocity = default;
            Contact = true;
        }

        public bool FindSupport(ref LocalTransform pose, float3 point)
        {
            if (!DeathSurface.Sample(Physics.defaultPhysicsScene, point, math.forward(pose.Rotation),
                0.085f, 0.05f, 0.12f, DeathSurface.Solids, out var center, out var normal))
            {
                return false;
            }
            Land(ref pose, center, normal);
            return true;
        }

        public bool Advance(ref LocalTransform pose, float dt)
        {
            if (Contact)
            {
                _elapsed += dt;
                float blend = math.smoothstep(0, 0.22f, _elapsed);
                pose.Rotation = math.slerp(_start, _target, blend);
                Settled = _elapsed >= 0.22f;
                return Settled;
            }

            // AI: Sweep each flight segment to prevent tunneling through terrain.
            float3 gravity = Physics.gravity;
            float3 delta = (Velocity + gravity * (0.5f * dt)) * dt;
            Velocity += gravity * dt;
            float distance = math.length(delta);
            if (distance > 0 && Physics.SphereCast(pose.Position + math.up() * _radius, _radius,
                delta / distance, out var hit, distance, DeathSurface.Solids,
                QueryTriggerInteraction.Ignore))
            {
                if (hit.normal.y > 0.25f)
                {
                    if (!FindSupport(ref pose, hit.point))
                    {
                        Land(ref pose, hit.point, hit.normal);
                    }
                }
                else
                {
                    pose.Position = (float3)hit.point + (float3)hit.normal * (_radius + 0.002f) - math.up() * _radius;
                    Velocity = Vector3.ProjectOnPlane(Velocity, hit.normal) * 0.5f;
                }
                return false;
            }
            pose.Position += delta;
            pose.Rotation = math.mul(pose.Rotation, quaternion.RotateZ(Roll * 4 * dt));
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

        protected override void BeginDeath(Entity id, in Animal animal, in DeathImpact impact)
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
            var fall = new BirdFall { Roll = impact.Roll, Velocity = impact.Direction * 1.35f };
            var visit = manager.GetComponentData<BirdVisit>(id);
            if (manager.IsComponentEnabled<BirdPerched>(id) ||
                (manager.IsComponentEnabled<BirdHopping>(id) && visit.Pose != BirdPose.Hop))
            {
                fall.FindSupport(ref pose, pose.Position);
            }
            else
            {
                fall.Velocity += manager.IsComponentEnabled<BirdSteering>(id)
                    ? manager.GetComponentData<BirdVelocity>(id).Velocity
                    : visit.TravelVelocity;
            }

            manager.SetComponentData(id, pose);
            manager.AddComponentData(id, fall);
        }
    }
}
