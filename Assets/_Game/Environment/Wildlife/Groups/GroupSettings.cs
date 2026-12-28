// AI: GroupSettings defines neighbor and spacing weights plus flight probe settings.
using System;
using UnityEngine;

namespace SaintAveline.Wildlife
{
    [Serializable]
    public struct GroupSettings : IEquatable<GroupSettings>
    {
        [Range(1, 16), Tooltip("Distance in metres for alignment and cohesion.")]
        public float NeighborRadius;
        [Range(0.25f, 4), Tooltip("Minimum preferred spacing from any animal in metres.")]
        public float PersonalSpace;
        [Range(0, 5)] public float Separation;
        [Range(0, 5)] public float Alignment;
        [Range(0, 5)] public float Cohesion;
        [Min(1), InspectorName("Preferred Group Size"), Tooltip("Preferred local group size including this animal.")]
        public int PreferredFlockSize;
        [Range(0, 1), Tooltip("Fraction of animals that travel independently.")]
        public float SolitaryChance;
        [Range(-2, 2), Tooltip("Negative avoids other species. Positive attracts. Zero ignores them outside personal space.")]
        public float OtherSpeciesAffinity;
        [Range(0.1f, 2), Tooltip("Flight only. Radius of the obstacle probe in metres.")]
        public float Clearance;
        [Range(0.25f, 3), Tooltip("Flight only. Seconds to check ahead for solid colliders.")]
        public float LookAhead;

        public static GroupSettings Default => new GroupSettings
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

        public bool Equals(GroupSettings other)
        {
            return NeighborRadius == other.NeighborRadius && PersonalSpace == other.PersonalSpace &&
                Separation == other.Separation && Alignment == other.Alignment && Cohesion == other.Cohesion &&
                PreferredFlockSize == other.PreferredFlockSize && SolitaryChance == other.SolitaryChance &&
                OtherSpeciesAffinity == other.OtherSpeciesAffinity && Clearance == other.Clearance &&
                LookAhead == other.LookAhead;
        }
    }
}
