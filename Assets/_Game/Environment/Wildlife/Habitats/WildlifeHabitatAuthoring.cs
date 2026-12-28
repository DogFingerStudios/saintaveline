// AI: Bake the habitat kind, territory, site permissions and a readable destination name for the wildlife Inspector.
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace SaintAveline.Wildlife
{
    public struct HabitatLabel : IComponentData
    {
        public FixedString128Bytes Name;
    }

    [DisallowMultipleComponent]
    public sealed class WildlifeHabitatAuthoring : MonoBehaviour
    {
        [SerializeField, Min(0), Tooltip("Only herds and habitats with matching territory numbers can use each other. Zero is the default.")]
        private int _territory;
        [SerializeField] private HabitatKind _kind;
        [SerializeField, Min(1)] private float _radius = 35;
        [SerializeField, Min(0)] private int _capacity = 100;
        [SerializeField, Range(0, 1)] private float _shelter = 0.5f;
        [SerializeField] private HabitatUse _activities = HabitatUse.Rest | HabitatUse.Sleep;
        [SerializeField, Tooltip("An empty list permits every species.")]
        private AnimalSpecies[] _species;

        private void OnDrawGizmos()
        {
            Color previous = Gizmos.color;
            Gizmos.color = enabled && _capacity > 0 ? new Color(0.3f, 0.9f, 0.6f) : Color.gray;
            Vector3 center = transform.position;
            Vector3 last = center + Vector3.right * _radius;
            for (int i = 1; i <= 64; i++)
            {
                float angle = 2 * Mathf.PI * i / 64;
                Vector3 next = center + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * _radius;
                Gizmos.DrawLine(last, next);
                last = next;
            }
            Gizmos.DrawLine(center, center + Vector3.up * 2);
            Gizmos.color = previous;
        }

        private sealed class HabitatBaker : Baker<WildlifeHabitatAuthoring>
        {
            public override void Bake(WildlifeHabitatAuthoring authoring)
            {
                if (!authoring.enabled)
                {
                    return;
                }

                Entity entity = GetEntity(TransformUsageFlags.None);
                var label = new HabitatLabel();
                label.Name.CopyFromTruncated(authoring.name);
                AddComponent(entity, label);
                bool all = authoring._species == null || authoring._species.Length == 0;
                AddComponent(entity, new WildlifeHabitat
                {
                    Kind = authoring._kind,
                    Territory = authoring._territory,
                    Center = GetComponent<Transform>().position,
                    Radius = math.max(1, authoring._radius),
                    Capacity = math.max(0, authoring._capacity),
                    Shelter = math.saturate(authoring._shelter),
                    Activities = authoring._activities,
                    AllSpecies = all
                });
                var species = AddBuffer<HabitatSpecies>(entity);
                if (!all)
                {
                    foreach (var profile in authoring._species)
                    {
                        DependsOn(profile);
                        if (profile)
                        {
                            species.Add(new HabitatSpecies { Species = profile });
                        }
                    }
                }
            }
        }
    }
}
