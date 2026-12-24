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

                AddComponent(GetEntity(TransformUsageFlags.None), new BirdSpawner
                {
                    Prefab = GetEntity(authoring._entityPrefab.gameObject, TransformUsageFlags.Dynamic),
                    Species = species,
                    Count = math.max(0, authoring._count),
                    Center = GetComponent<Transform>().position,
                    Radius = math.max(1, authoring._radius),
                    Altitude = species.Altitude,
                    Flight = species.Flight,
                    Speed = species.Speed,
                    Seed = (uint)math.max(1, authoring._seed)
                });
            }
        }
    }
}
