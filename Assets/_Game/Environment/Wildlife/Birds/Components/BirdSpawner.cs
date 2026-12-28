using SaintAveline.Wildlife;
using Unity.Entities;
using Unity.Mathematics;

namespace SaintAveline.Birds
{
    public struct BirdSpawner : IComponentData, IPopulationSettings<BirdSpawner>
    {
        public AnimalPopulation Population { get; set; }
        public UnityObjectRef<BirdSpecies> Species;
        public int Count => Population.Count;
        public float3 Center => Population.Center;
        public float Radius;
        public float2 Altitude;
        public float2 Speed;
        public BirdFlightSettings Flight;
        public BirdVisitSettings Visits;
        public GroupSettings Flocking;
        public bool SpawnFlockMembers;
        public int Obstacles;
        public uint Seed => Population.Seed;

        // AI: Flight offsets remain relative to the original spawner for the life of the population.
        public float3 RangeOffset { get; private set; }

        public BirdSpawner At(in HabitatReservation claim)
        {
            var area = this;
            if (claim.Site != Entity.Null)
            {
                float3 shift = claim.Area.Center - Center;
                area.RangeOffset = shift;
                area.Radius = claim.Area.Radius;
                area.Altitude += shift.y;
            }
            return area;
        }

        public bool Matches(in BirdSpawner other)
        {
            return Population.Matches(other.Population) && Species.Equals(other.Species) &&
                SpawnFlockMembers == other.SpawnFlockMembers && Visits.Equals(other.Visits) &&
                Radius == other.Radius &&
                Flight.Equals(other.Flight) && Flocking.Equals(other.Flocking) && Obstacles == other.Obstacles &&
                Altitude.Equals(other.Altitude) && Speed.Equals(other.Speed);
        }
    }
}
