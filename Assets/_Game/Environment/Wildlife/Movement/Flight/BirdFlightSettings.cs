using System;
using UnityEngine;

namespace SaintAveline.Birds
{
    [Serializable]
    public struct BirdFlightSettings : IEquatable<BirdFlightSettings>
    {
        [Min(0.1f), Tooltip("Speed gained per second in m/s².")]
        public float Acceleration;
        [Min(0.1f), Tooltip("Speed lost per second in m/s².")]
        public float Deceleration;
        [Range(10, 240), Tooltip("Maximum heading change in degrees per second during normal flight.")]
        public float TurnRate;
        [Range(0, 75), Tooltip("Maximum roll into a turn in degrees.")]
        public float BankAngle;
        [Min(0.1f)] public float ClimbSpeed;
        [Min(0.1f)] public float DescentSpeed;
        [Range(0, 30), Tooltip("Average glide attempts per minute of powered flight. Zero disables gliding.")]
        public float GlidesPerMinute;
        [Tooltip("Minimum and maximum seconds in a glide.")]
        public Vector2 GlideDuration;

        public static BirdFlightSettings Default => new BirdFlightSettings
        {
            Acceleration = 3,
            Deceleration = 4,
            TurnRate = 110,
            BankAngle = 40,
            ClimbSpeed = 2,
            DescentSpeed = 2.5f,
            GlidesPerMinute = 6,
            GlideDuration = new Vector2(0.7f, 1.5f)
        };

        public bool Equals(BirdFlightSettings other)
        {
            return Acceleration == other.Acceleration && Deceleration == other.Deceleration &&
                TurnRate == other.TurnRate && BankAngle == other.BankAngle &&
                ClimbSpeed == other.ClimbSpeed && DescentSpeed == other.DescentSpeed &&
                GlidesPerMinute == other.GlidesPerMinute && GlideDuration.Equals(other.GlideDuration);
        }
    }
}
