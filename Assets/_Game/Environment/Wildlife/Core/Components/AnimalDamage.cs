// AI: Retain hits on the animal entity across visual reuse.
using Unity.Entities;

namespace SaintAveline.Wildlife
{
    public struct AnimalDamage : IComponentData
    {
        public int Hits;
        public float Total;
    }
}
