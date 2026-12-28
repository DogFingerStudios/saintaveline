// AI: BirdSpawnerAuthoring bakes dispersal routes, a schedule, wildlife group and its flight and visit settings.
using SaintAveline.Wildlife;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace SaintAveline.Birds
{
    [DisallowMultipleComponent]
    public sealed class BirdSpawnerAuthoring : AnimalGroupAuthoring<BirdSpecies>
    {
        [SerializeField] private BirdAuthoring _entityPrefab;
        protected override GroupSettings SpeciesSettings => _species.Flocking;
        protected override float StaySeconds => math.max(1, _habitatSeconds);
        [SerializeField] private HabitatUse _allowedActivities = ActivityDecision.Birds;
        protected override bool Scheduled => _visits.Activity == BirdActivity.Scheduled;
        protected override ActivityDecision Decision => BirdIntent.Policy(_visits.Activity, _allowedActivities);

        [SerializeField, Tooltip("Local flight heights in metres. Leave both at zero to use species settings.")]
        private Vector2 _altitudeOverride;

        private Vector2 Altitude => _altitudeOverride.x > 0 && _altitudeOverride.y > _altitudeOverride.x
            ? _altitudeOverride : _species.Altitude;

        [SerializeField] private BirdVisitSettings _visits = BirdVisitSettings.Default;

        [SerializeField] private bool _useHabitats;
        [SerializeField] private DailyDispersal _dispersal = new DailyDispersal
        {
            MinutesAfterSunrise = 60,
            MinutesBeforeSunset = 90
        };
        [SerializeField] private WildlifeHabitatAuthoring _homeRoost;
        [SerializeField, Min(1), Tooltip("Minimum time at a site before an automatic population searches again.")]
        private float _habitatSeconds = 90;

        // AI: Exclude Water, UI, MinimapLayer and ZoneBoxLayer using the project layer indices.
        [SerializeField, Tooltip("Solid layers checked by flight probes. Triggers are ignored.")]
        private LayerMask _obstacles = Physics.DefaultRaycastLayers & ~((1 << 4) | (1 << 5) | (1 << 9) | (1 << 10));

        private sealed class SpawnerBaker : Baker<BirdSpawnerAuthoring>
        {
            public override void Bake(BirdSpawnerAuthoring authoring)
            {
                BirdSpecies species = authoring._species;
                DependsOn(species);
                if (!authoring._entityPrefab || !species || !species.VisualPrefab)
                {
                    Debug.LogError("Assign a bird entity prefab and a species with a visual prefab.", authoring);
                    return;
                }

                DependsOn(authoring.Schedule);
                var visits = authoring._visits;
                // AI: Only the group owns the live command. Keep the population identity stable.
                visits.Surfaces = visits.Surfaces.value & ~WeaponTrace.WildlifeMask;
                visits.Activity = BirdActivity.Automatic;
                visits.FlightSeconds.x = math.max(1, visits.FlightSeconds.x);
                visits.FlightSeconds.y = math.max(visits.FlightSeconds.x, visits.FlightSeconds.y);
                visits.StaySeconds.x = math.max(2, visits.StaySeconds.x);
                visits.StaySeconds.y = math.max(visits.StaySeconds.x, visits.StaySeconds.y);
                Entity owner = GetEntity(TransformUsageFlags.None);
                var group = authoring.BuildGroup(GetComponent<Transform>().position,
                    GetEntity(authoring._entityPrefab.gameObject, TransformUsageFlags.Dynamic),
                    authoring._useHabitats && authoring._homeRoost
                        ? GetEntity(authoring._homeRoost.gameObject, TransformUsageFlags.None) : Entity.Null);
                AddComponent(owner, group);
                AddComponent(owner, new HabitatReservation { Managed = authoring._useHabitats });
                if (authoring._useHabitats)
                {
                    AddComponent<BirdHabitatPlan>(owner);
                }
                bool flocking = species.MovementMode == BirdMovementMode.Flocking;
                if (flocking)
                {
                    AddComponent<FlockGuide>(owner);
                }
                AddComponent(owner, new FlockRoute { Owner = owner, Count = group.Population.Count });
                int parts = authoring._dispersal.GroupCount(group.Population.Count);
                if (flocking && authoring._useHabitats && parts > 1)
                {
                    AddComponent(owner, new FlockDispersal { Settings = authoring._dispersal });
                    var routes = AddBuffer<FlockPart>(owner);
                    routes.Add(new FlockPart { Route = owner });
                    for (int i = 1; i < parts; i++)
                    {
                        Entity route = CreateAdditionalEntity(TransformUsageFlags.None);
                        routes.Add(new FlockPart { Route = route });
                        AddComponent(route, new FlockRoute { Owner = owner, Index = i });
                        AddComponent<FlockGuide>(route);
                        AddComponent<BirdHabitatPlan>(route);
                        AddComponent(route, new HabitatReservation { Managed = true });
                    }
                }
                AddComponent(owner, new BirdSpawner
                {
                    Population = group.Population,
                    Species = species,
                    Radius = math.max(1, authoring._radius),
                    Altitude = authoring.Altitude,
                    Flight = species.Flight,
                    Visits = visits,
                    Flocking = group.Settings,
                    SpawnFlockMembers = flocking,
                    Obstacles = species.ObstacleAvoidance ? authoring._obstacles.value & ~WeaponTrace.WildlifeMask : 0,
                    Speed = species.Speed
                });
            }
        }
    }
}
