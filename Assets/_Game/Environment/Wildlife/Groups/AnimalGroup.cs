// AI: AnimalGroup supplies membership, steering and destination rules for all movement types.
using Unity.Entities;
using Unity.Mathematics;

namespace SaintAveline.Wildlife
{
    public struct AnimalGroup : IComponentData
    {
        public AnimalPopulation Population;
        public UnityObjectRef<AnimalSpecies> Species;
        public GroupSettings Settings;
        public ActivityDecision Decision;
        public HabitatUse Uses => Decision.Choices;
        public Entity Home;
        public float StaySeconds;

        public HabitatSearch Search(float3 origin, int slots, HabitatUse? requested = null)
        {
            return new HabitatSearch
            {
                Species = Species,
                Origin = origin,
                Slots = slots,
                Home = Home,
                Uses = Decision.Resolve(requested)
            };
        }

        public GroupMember Member(Entity owner, Entity id, float3 position, float chance)
        {
            return new GroupMember
            {
                Sample = new AnimalSample
                {
                    Id = id,
                    Population = owner,
                    Position = position,
                    Species = Species,
                    Solitary = chance < Settings.SolitaryChance
                }
            };
        }
    }

    public struct GroupMember : IComponentData, IEnableableComponent
    {
        public AnimalSample Sample;
        public GroupSteering Steering;
        public float3 RouteOffset;
    }
}
