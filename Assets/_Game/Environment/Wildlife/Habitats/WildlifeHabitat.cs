// AI: Define habitat activities and site preferences, territory membership, species permissions and reservation data.
using System;
using Unity.Entities;
using Unity.Mathematics;

namespace SaintAveline.Wildlife
{
    public enum HabitatKind
    {
        Any, Waterfront, Garden, Downtown, Residential, Staging, Roost
    }

    [Flags]
    public enum HabitatUse
    {
        None = 0,
        Perch = 1,
        Hop = 2,
        Feed = 4,
        Groom = 8,
        Rest = 16,
        Sleep = 32,
        Drink = 64,
        Bathe = 128
    }

    public struct WildlifeHabitat : IComponentData
    {
        public int Territory;
        public float3 Center;
        public float Radius;
        public int Capacity;
        public float Shelter;
        public HabitatUse Activities;
        public HabitatKind Kind;
        public bool AllSpecies;

        public bool Contains(float3 position)
        {
            return math.distancesq(position.xz, Center.xz) <= Radius * Radius;
        }
    }

    public struct HabitatSpecies : IBufferElementData
    {
        public UnityObjectRef<AnimalSpecies> Species;
    }

    // AI: Put a reservation on a population or on a single traveler. Slots include animals en route.
    public struct HabitatReservation : IComponentData
    {
        public Entity Site;
        public WildlifeHabitat Area;
        public int Slots;
        public bool Managed;
        public bool Open;

        public bool Contains(float3 position)
        {
            return !Managed || (Site != Entity.Null && Area.Contains(position));
        }
    }
}
