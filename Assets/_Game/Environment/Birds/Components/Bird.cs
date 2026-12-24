using Unity.Entities;

namespace SaintAveline.Birds
{
    public struct Bird : IComponentData
    {
        public Entity Flock;
        public int Slot;
    }
}
