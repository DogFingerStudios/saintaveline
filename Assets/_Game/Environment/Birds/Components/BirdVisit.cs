using System;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using Unity.Transforms;
using Random = Unity.Mathematics.Random;

namespace SaintAveline.Birds
{
    public enum BirdActivity
    {
        Automatic, FlightOnly, Perch, Hop, Feed, Preen, Rest, Sleep
    }

    public static class BirdActivities
    {
        // AI: Queue one visit. An active visit finishes before the next request starts.
        public static void Request(EntityManager manager, Entity bird, BirdActivity activity)
        {
            if (activity < BirdActivity.Perch || activity > BirdActivity.Sleep)
            {
                throw new ArgumentOutOfRangeException(nameof(activity));
            }
            var visit = manager.GetComponentData<BirdVisit>(bird);
            visit.Requested = activity;
            visit.Delay = 0;
            manager.SetComponentData(bird, visit);
        }
    }

    [Serializable]
    public struct BirdVisitSettings : IEquatable<BirdVisitSettings>
    {
        public BirdActivity Activity;
        [Tooltip("Seconds in flight between visits. The first attempt is staggered.")]
        public Vector2 FlightSeconds;
        [Tooltip("Seconds on the surface before takeoff.")]
        public Vector2 StaySeconds;
        [Tooltip("Static surfaces suitable for landing.")]
        public LayerMask Surfaces;
        [Tooltip("Reject surfaces below this world height, for example the seabed.")]
        public float MinimumHeight;

        public static BirdVisitSettings Default => new BirdVisitSettings
        {
            FlightSeconds = new Vector2(30, 75),
            StaySeconds = new Vector2(8, 20),
            Surfaces = (1 << 0) | (1 << 3)
        };

        public bool Equals(BirdVisitSettings other)
        {
            return Activity == other.Activity && FlightSeconds.Equals(other.FlightSeconds) &&
                StaySeconds.Equals(other.StaySeconds) && Surfaces.value == other.Surfaces.value &&
                MinimumHeight == other.MinimumHeight;
        }
    }

    internal struct BirdApproach : IComponentData, IEnableableComponent { }
    internal struct BirdPerched : IComponentData, IEnableableComponent { }
    internal struct BirdHopping : IComponentData, IEnableableComponent { }
    internal struct BirdDeparture : IComponentData, IEnableableComponent { }

    internal enum BirdPose
    {
        Fly, Flap, Land, Idle, Hop, Peck, Preen, Rest, Sleep
    }

    internal struct BirdVisit : IComponentData
    {
        public Random Random;
        public BirdPose Pose;
        public BirdActivity Requested;
        private BirdPose _actionPose;
        private float _activeSeconds;
        public BirdActivity Activity;
        public float Delay;
        public float Elapsed;
        public float Duration;
        public float3 Origin;
        public float3 Spot;
        public float3 HopEnd;
        public float3 Exit;
        public quaternion Heading;
        public quaternion InitialRotation;
        public float Spacing;

        public static BirdVisit Create(in BirdSpawner area, int slot)
        {
            var random = Random.CreateFromIndex(math.hash(new uint2(area.Seed, (uint)slot)) % uint.MaxValue);
            float delay = random.NextFloat(0.5f, math.max(1, area.Visits.FlightSeconds.y));
            return new BirdVisit { Random = random, Delay = delay, Spacing = area.Flocking.PersonalSpace };
        }

        public void Begin(in BirdSpawner area, in LocalTransform pose, float3 direction)
        {
            Origin = pose.Position;
            InitialRotation = pose.Rotation;
            Heading = quaternion.LookRotationSafe(direction, math.up());
            Elapsed = 0;

            Activity = Requested == BirdActivity.Automatic ? area.Visits.Activity : Requested;
            if (Activity == BirdActivity.Automatic)
            {
                Activity = (BirdActivity)Random.NextInt((int)BirdActivity.Perch, (int)BirdActivity.Sleep);
            }
        }

        private static float TravelTime(float3 from, float3 to, float speed, float verticalSpeed)
        {
            float horizontal = math.distance(from.xz, to.xz) / speed;
            float vertical = math.abs(from.y - to.y) / verticalSpeed;
            return math.max(0.6f, 1.5f * math.max(horizontal, vertical));
        }

        public void StartApproach(in BirdSpawner area)
        {
            Requested = BirdActivity.Automatic;
            Pose = BirdPose.Flap;
            Duration = TravelTime(Origin, Spot, area.Speed.y, area.Flight.DescentSpeed);
        }

        public bool Approach(float dt, ref LocalTransform pose)
        {
            Elapsed += dt;
            float t = math.saturate(Elapsed / Duration);
            pose.Position = math.lerp(Origin, Spot, t * (1.5f - 0.5f * t * t));
            pose.Rotation = math.slerp(InitialRotation, Heading, math.saturate(Elapsed * 3));
            Pose = Duration - Elapsed < 0.35f ? BirdPose.Land : BirdPose.Flap;
            return t >= 1;
        }

        public void Settle(in BirdVisitSettings settings)
        {
            Elapsed = 0;
            Duration = Random.NextFloat(settings.StaySeconds.x, settings.StaySeconds.y);
            (_actionPose, _activeSeconds) = Activity switch
            {
                BirdActivity.Feed => (BirdPose.Peck, 1.4f),
                BirdActivity.Preen => (BirdPose.Preen, 2.5f),
                BirdActivity.Rest => (BirdPose.Rest, 4f),
                BirdActivity.Sleep => (BirdPose.Sleep, 4f),
                _ => (BirdPose.Idle, 4f)
            };
            Pose = _actionPose;
        }

        public bool Stay(float dt)
        {
            Elapsed += dt;
            Pose = Elapsed % 4f < _activeSeconds ? _actionPose : BirdPose.Idle;
            return Elapsed >= Duration;
        }

        public bool Hopping(float dt, ref LocalTransform pose)
        {
            Elapsed += dt;
            Pose = BirdPose.Idle;
            Hop(ref pose);
            return Elapsed >= Duration && Pose != BirdPose.Hop;
        }

        private void Hop(ref LocalTransform pose)
        {
            // AI: Alternate between two checked footholds. Never walk off a narrow perch.
            bool returning = Elapsed % 4 >= 2;
            float phase = Elapsed % 2;
            float t = math.saturate((phase - 0.4f) / 0.55f);
            pose.Position = math.lerp(Spot, HopEnd, returning ? 1 - t : t) + math.up() * (0.48f * t * (1 - t));
            quaternion reverse = math.mul(Heading, quaternion.RotateY(math.PI));
            float turn = math.saturate(phase / 0.35f);
            if (Elapsed >= 2)
            {
                pose.Rotation = math.slerp(Heading, reverse, returning ? turn : 1 - turn);
            }
            if (t > 0 && t < 1)
            {
                Pose = BirdPose.Hop;
            }
        }

        public void Launch(in BirdSpawner area, in LocalTransform pose)
        {
            Origin = pose.Position;
            InitialRotation = pose.Rotation;
            Elapsed = 0;
            Duration = TravelTime(Origin, Exit, area.Speed.y, area.Flight.ClimbSpeed);
            Pose = BirdPose.Flap;
        }

        public bool Depart(float dt, ref LocalTransform pose)
        {
            Elapsed += dt;
            float t = math.saturate(Elapsed / Duration);
            pose.Position = math.lerp(Origin, Exit, t * t * (1.5f - 0.5f * t));
            pose.Rotation = math.slerp(InitialRotation, Heading, math.saturate(Elapsed * 3));
            return t >= 1;
        }
    }
}
