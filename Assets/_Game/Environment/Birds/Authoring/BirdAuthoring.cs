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
                AddComponent<BirdVisit>(bird);
                AddComponent<BirdApproach>(bird);
                AddComponent<BirdPerched>(bird);
                AddComponent<BirdHopping>(bird);
                AddComponent<BirdDeparture>(bird);
                SetComponentEnabled<BirdApproach>(bird, false);
                SetComponentEnabled<BirdPerched>(bird, false);
                SetComponentEnabled<BirdHopping>(bird, false);
                SetComponentEnabled<BirdDeparture>(bird, false);
            }
        }
    }
}
