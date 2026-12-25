using Unity.Entities;
using UnityEngine;

namespace SaintAveline.Birds
{
    public sealed class BirdAuthoring : MonoBehaviour
    {
        private sealed class BirdBaker : Baker<BirdAuthoring>
        {
            public override void Bake(BirdAuthoring authoring)
            {
                Entity bird = GetEntity(TransformUsageFlags.Dynamic);
                AddComponent<Bird>(bird);
                AddComponent<BirdVelocity>(bird);
                AddComponent<BirdSteering>(bird);
            }
        }
    }
}
