using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace SaintAveline.Birds
{
    [DisallowMultipleComponent]
    public sealed class BirdSpawnerAuthoring : MonoBehaviour
    {
        [SerializeField] private BirdAuthoring _entityPrefab;
        [SerializeField] private BirdVisual _visualPrefab;
        [SerializeField, Min(0)] private int _count = 100;
        [SerializeField, Min(1)] private float _radius = 50;
        [SerializeField, Tooltip("Minimum and maximum height above the spawner in metres.")]
        private Vector2 _altitude = new Vector2(9, 22);
        [SerializeField, Tooltip("Minimum and maximum horizontal speed in metres per second.")]
        private Vector2 _speed = new Vector2(6, 11);

        private sealed class SpawnerBaker : Baker<BirdSpawnerAuthoring>
        {
            public override void Bake(BirdSpawnerAuthoring authoring)
            {
                if (!authoring._entityPrefab || !authoring._visualPrefab)
                {
                    Debug.LogError("Assign both bird prefabs.", authoring);
                    return;
                }

                float low = authoring._altitude.x;
                float slow = math.max(0.1f, authoring._speed.x);
                AddComponent(GetEntity(TransformUsageFlags.None), new BirdSpawner
                {
                    Prefab = GetEntity(authoring._entityPrefab.gameObject, TransformUsageFlags.Dynamic),
                    Visual = authoring._visualPrefab.gameObject,
                    Count = math.max(0, authoring._count),
                    Center = GetComponent<Transform>().position,
                    Radius = math.max(1, authoring._radius),
                    Altitude = new float2(low, math.max(low, authoring._altitude.y)),
                    Speed = new float2(slow, math.max(slow, authoring._speed.y))
                });
            }
        }
    }
}
