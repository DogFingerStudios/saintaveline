using SaintAveline.Wildlife;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace SaintAveline.Birds
{
    [DisallowMultipleComponent]
    public sealed class BirdSpawnerAuthoring : MonoBehaviour
    {
        [SerializeField] private BirdAuthoring _entityPrefab;
        [SerializeField] private BirdSpecies _species;
        [SerializeField, Min(0)] private int _count = 100;
        [SerializeField, Min(1)] private float _radius = 50;
        [SerializeField, Min(1)] private int _seed = 7319;

        [SerializeField] private BirdVisitSettings _visits = BirdVisitSettings.Default;

        [SerializeField] private bool _useHabitats;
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

                var visits = authoring._visits;
                visits.FlightSeconds.x = math.max(1, visits.FlightSeconds.x);
                visits.FlightSeconds.y = math.max(visits.FlightSeconds.x, visits.FlightSeconds.y);
                visits.StaySeconds.x = math.max(2, visits.StaySeconds.x);
                visits.StaySeconds.y = math.max(visits.StaySeconds.x, visits.StaySeconds.y);
                Entity owner = GetEntity(TransformUsageFlags.None);
                AddComponent(owner, new HabitatReservation { Managed = authoring._useHabitats });
                if (authoring._useHabitats)
                {
                    AddComponent(owner, new BirdHabitatPlan
                    {
                        Home = authoring._homeRoost
                            ? GetEntity(authoring._homeRoost.gameObject, TransformUsageFlags.None) : Entity.Null,
                        StaySeconds = math.max(1, authoring._habitatSeconds)
                    });
                }
                bool flocking = species.MovementMode == BirdMovementMode.Flocking;
                if (flocking)
                {
                    AddComponent<FlockGuide>(owner);
                }
                AddComponent(owner, new BirdSpawner
                {
                    Population = new AnimalPopulation
                    {
                        Prefab = GetEntity(authoring._entityPrefab.gameObject, TransformUsageFlags.Dynamic),
                        Count = math.max(0, authoring._count),
                        Center = GetComponent<Transform>().position,
                        Seed = (uint)math.max(1, authoring._seed)
                    },
                    Species = species,
                    Radius = math.max(1, authoring._radius),
                    Altitude = species.Altitude,
                    Flight = species.Flight,
                    Visits = visits,
                    Flocking = species.Flocking,
                    SpawnFlockMembers = flocking,
                    Obstacles = species.ObstacleAvoidance ? authoring._obstacles.value : 0,
                    Speed = species.Speed
                });
            }
        }
    }
}
