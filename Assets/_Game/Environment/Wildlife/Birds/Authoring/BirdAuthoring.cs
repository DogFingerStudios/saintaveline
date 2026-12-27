// AI: BirdAuthoring bakes bird needs, flight and visit components onto the entity prefab.
using SaintAveline.Wildlife;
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
                AddComponent<Animal>(bird);
                AddComponent<AnimalNeeds>(bird);
                AddComponent<BirdVelocity>(bird);
                AddComponent<BirdSteering>(bird);
                AddComponent<BirdIntent>(bird);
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
