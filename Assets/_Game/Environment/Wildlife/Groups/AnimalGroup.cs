// AI: AnimalGroup supplies need settings, schedule, territory, membership, steering and destination rules for all movement types.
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
        public SchedulePlan Plan;
        public NeedSettings Needs;
        public HabitatUse Uses => Decision.Choices;
        public int Territory;
        public Entity Home;
        public float StaySeconds;

        public HabitatSearch Search(float3 origin, int slots, HabitatUse? requested = null)
        {
            return new HabitatSearch
            {
                ShelterPreference = requested.HasValue ? 0 : Plan.Window.ShelterPreference,
                Species = Species,
                Territory = Territory,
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
