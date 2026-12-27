// AI: AnimalGroupAuthoring resolves species needs, schedules and population settings for baked flocks and scene herds.
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace SaintAveline.Wildlife
{
    public abstract class AnimalGroupAuthoring<TSpecies> : MonoBehaviour where TSpecies : AnimalSpecies
    {
        [SerializeField] protected TSpecies _species;
        [SerializeField, Min(0)] protected int _count = 100;
        [SerializeField, Min(1)] protected float _radius = 50;
        [SerializeField, Min(1)] protected int _seed = 7319;
        [SerializeField] private bool _overrideSchedule;
        [SerializeField] private AnimalSchedule _schedule;
        protected abstract bool Scheduled { get; }
        protected AnimalSchedule Schedule => _overrideSchedule ? _schedule : _species.DefaultSchedule;
        [SerializeField] private bool _overrideGroupSettings;
        [SerializeField] private GroupSettings _groupSettings = GroupSettings.Default;

        protected abstract GroupSettings SpeciesSettings { get; }
        protected abstract ActivityDecision Decision { get; }
        protected abstract float StaySeconds { get; }

        protected AnimalGroup BuildGroup(float3 center, Entity prefab = default, Entity home = default)
        {
            return new AnimalGroup
            {
                Population = new AnimalPopulation
                {
                    Prefab = prefab,
                    Center = center,
                    Count = math.max(0, _count),
                    Seed = (uint)math.max(1, _seed)
                },
                Species = _species,
                Settings = _overrideGroupSettings ? _groupSettings : SpeciesSettings,
                Needs = _species.Needs,
                Decision = Decision,
                Plan = new SchedulePlan
                {
                    Asset = Schedule,
                    Enabled = Scheduled
                },
                StaySeconds = StaySeconds,
                Home = home
            };
        }
    }
}
