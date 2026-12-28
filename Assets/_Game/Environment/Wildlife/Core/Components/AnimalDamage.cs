// AI: Track the latest impact and optional health and retain hits on the animal entity across visual reuse.
using Unity.Entities;

namespace SaintAveline.Wildlife
{
    public struct AnimalDamage : IComponentData
    {
        public float MaxHealth;
        public float CleanupSeconds;
        public Unity.Mathematics.float3 Direction;
        public int Hits;
        public float Remaining => MaxHealth > 0 ? System.Math.Max(0, MaxHealth - Total) : float.NaN;
        public bool Lethal => Remaining == 0;
        public float Total;
    }
}
