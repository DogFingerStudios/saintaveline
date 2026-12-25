using Unity.Entities;
using Unity.Mathematics;

namespace SaintAveline.Birds
{
    public struct BirdSpawner : IComponentData
    {
        public Entity Prefab;
        public UnityObjectRef<BirdSpecies> Species;
        public int Count;
        public float3 Center;
        public float Radius;
        public float2 Altitude;
        public float2 Speed;
        public BirdFlightSettings Flight;
        public BirdVisitSettings Visits;
        public BirdFlockingSettings Flocking;
        public bool SpawnFlockMembers;
        public int Obstacles;
        public uint Seed;

        public bool Matches(in BirdSpawner other)
        {
            return Prefab == other.Prefab && Species.Equals(other.Species) &&
                SpawnFlockMembers == other.SpawnFlockMembers && Visits.Equals(other.Visits) &&
                Count == other.Count && Seed == other.Seed && Radius == other.Radius &&
                Flight.Equals(other.Flight) && Flocking.Equals(other.Flocking) && Obstacles == other.Obstacles &&
                Center.Equals(other.Center) && Altitude.Equals(other.Altitude) && Speed.Equals(other.Speed);
        }
    }
}
