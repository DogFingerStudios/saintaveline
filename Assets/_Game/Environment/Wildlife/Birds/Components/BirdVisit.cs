// AI: BirdVisit tracks landing and departure. BirdVisitSettings retains the saved activity and timing.
using System;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using Unity.Transforms;

namespace SaintAveline.Birds
{
    [Serializable]
    public struct BirdVisitSettings : IEquatable<BirdVisitSettings>
    {
        [HideInInspector] public BirdActivity Activity;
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
        public BirdPose Pose;
        public float Elapsed;
        public float Duration;
        public float3 Origin;
        public float3 Spot;
        public float3 HopEnd;
        public float3 Exit;
        public quaternion Heading;
        public quaternion InitialRotation;
        public float Spacing;
        public float3 TravelVelocity;

        public void Begin(in LocalTransform pose, float3 direction)
        {
            Origin = pose.Position;
            InitialRotation = pose.Rotation;
            Heading = quaternion.LookRotationSafe(direction, math.up());
            TravelVelocity = default;
            Elapsed = 0;
        }

        private static float TravelTime(float3 from, float3 to, float speed, float verticalSpeed)
        {
            float horizontal = math.distance(from.xz, to.xz) / speed;
            float vertical = math.abs(from.y - to.y) / verticalSpeed;
            return math.max(0.6f, 1.5f * math.max(horizontal, vertical));
        }

        public void StartApproach(in BirdSpawner area)
        {
            Pose = BirdPose.Flap;
            Duration = TravelTime(Origin, Spot, area.Speed.y, area.Flight.DescentSpeed);
        }

        public bool Approach(float dt, ref LocalTransform pose)
        {
            Elapsed += dt;
            float t = math.saturate(Elapsed / Duration);
            TravelVelocity = (Spot - Origin) * (1.5f * (1 - t * t) / Duration);
            pose.Position = math.lerp(Origin, Spot, t * (1.5f - 0.5f * t * t));
            pose.Rotation = math.slerp(InitialRotation, Heading, math.saturate(Elapsed * 3));
            Pose = Duration - Elapsed < 0.35f ? BirdPose.Land : BirdPose.Flap;
            return t >= 1;
        }

        public void Hop(float elapsed, ref LocalTransform pose)
        {
            TravelVelocity = default;
            Pose = BirdPose.Idle;
            // AI: Alternate between two checked footholds. Never walk off a narrow perch.
            bool returning = elapsed % 4 >= 2;
            float phase = elapsed % 2;
            float t = math.saturate((phase - 0.4f) / 0.55f);
            pose.Position = math.lerp(Spot, HopEnd, returning ? 1 - t : t) + math.up() * (0.48f * t * (1 - t));
            quaternion reverse = math.mul(Heading, quaternion.RotateY(math.PI));
            float turn = math.saturate(phase / 0.35f);
            if (elapsed >= 2)
            {
                pose.Rotation = math.slerp(Heading, reverse, returning ? turn : 1 - turn);
            }
            if (t > 0 && t < 1)
            {
                TravelVelocity = ((returning ? Spot - HopEnd : HopEnd - Spot) + math.up() * (0.48f * (1 - 2 * t))) / 0.55f;
                Pose = BirdPose.Hop;
            }
        }

        public void Launch(in BirdSpawner area, in LocalTransform pose)
        {
            Origin = pose.Position;
            InitialRotation = pose.Rotation;
            TravelVelocity = default;
            Elapsed = 0;
            Duration = TravelTime(Origin, Exit, area.Speed.y, area.Flight.ClimbSpeed);
            Pose = BirdPose.Flap;
        }

        public bool Depart(float dt, ref LocalTransform pose)
        {
            Elapsed += dt;
            float t = math.saturate(Elapsed / Duration);
            TravelVelocity = (Exit - Origin) * (1.5f * t * (2 - t) / Duration);
            pose.Position = math.lerp(Origin, Exit, t * t * (1.5f - 0.5f * t));
            pose.Rotation = math.slerp(InitialRotation, Heading, math.saturate(Elapsed * 3));
            return t >= 1;
        }
    }
}
