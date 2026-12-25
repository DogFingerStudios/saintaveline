using Unity.Entities;

namespace SaintAveline.Birds
{
    // AI: Only birds that avoid obstacles need a pair of hits in the physics batch.
    internal struct BirdProbe : IComponentData
    {
        public int HitIndex;
    }

    public struct Bird : IComponentData
    {
        public Entity Flock;
        public int Slot;
    }
}
