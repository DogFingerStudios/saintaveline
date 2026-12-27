// AI: Animal keeps permanent ownership and a visual slot while its active group can change.
using Unity.Entities;
using Unity.Mathematics;

namespace SaintAveline.Wildlife
{
    // AI: Population ownership remains stable when an animal leaves its group.
    public struct Animal : IComponentData
    {
        public Entity Population;
        public int Slot;
        public Entity TemporaryGroup;
        public Entity Group => TemporaryGroup == Entity.Null ? Population : TemporaryGroup;
    }

    public struct AnimalPopulation
    {
        public Entity Prefab;
        public int Count;
        public float3 Center;
        public uint Seed;

        public bool Matches(in AnimalPopulation other)
        {
            return Prefab == other.Prefab && Count == other.Count && Seed == other.Seed && Center.Equals(other.Center);
        }
    }

    public interface IPopulationSettings<T> where T : unmanaged
    {
        AnimalPopulation Population { get; }
        bool Matches(in T other);
    }
}
