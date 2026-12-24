using System;
using UnityEngine;

namespace SaintAveline.Birds
{
    [Serializable]
    public struct BirdFlockingSettings : IEquatable<BirdFlockingSettings>
    {
        [Range(1, 16), Tooltip("Distance in metres for alignment and cohesion.")]
        public float NeighborRadius;
        [Range(0.25f, 4), Tooltip("Minimum preferred spacing from any bird in metres.")]
        public float PersonalSpace;
        [Range(0, 5)] public float Separation;
        [Range(0, 5)] public float Alignment;
        [Range(0, 5)] public float Cohesion;
        [Min(1), Tooltip("Preferred local group size including this bird.")]
        public int PreferredFlockSize;
        [Range(0, 1), Tooltip("Fraction of birds that travel independently.")]
        public float SolitaryChance;
        [Range(-2, 2), Tooltip("Negative avoids other species. Positive attracts. Zero ignores them outside personal space.")]
        public float OtherSpeciesAffinity;
        [Range(0.1f, 2), Tooltip("Radius of the obstacle probe in metres.")]
        public float Clearance;
        [Range(0.25f, 3), Tooltip("Seconds of flight to check ahead for solid colliders.")]
        public float LookAhead;

        public static BirdFlockingSettings Default => new BirdFlockingSettings
        {
            NeighborRadius = 8,
            PersonalSpace = 1,
            Separation = 3,
            Alignment = 1.2f,
            Cohesion = 1,
            PreferredFlockSize = 16,
            SolitaryChance = 0.1f,
            OtherSpeciesAffinity = -0.25f,
            Clearance = 0.4f,
            LookAhead = 1.4f
        };

        public bool Equals(BirdFlockingSettings other)
        {
            return NeighborRadius == other.NeighborRadius && PersonalSpace == other.PersonalSpace &&
                Separation == other.Separation && Alignment == other.Alignment && Cohesion == other.Cohesion &&
                PreferredFlockSize == other.PreferredFlockSize && SolitaryChance == other.SolitaryChance &&
                OtherSpeciesAffinity == other.OtherSpeciesAffinity && Clearance == other.Clearance &&
                LookAhead == other.LookAhead;
        }
    }
}
