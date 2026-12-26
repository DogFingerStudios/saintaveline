// AI: GroundNavigationSurface builds a local walking surface before herds start if no saved bake exists.
using Unity.AI.Navigation;
using UnityEngine;

namespace SaintAveline.Wildlife
{
    [DefaultExecutionOrder(-90), DisallowMultipleComponent, RequireComponent(typeof(NavMeshSurface))]
    public sealed class GroundNavigationSurface : MonoBehaviour
    {
        private void Awake()
        {
            var surface = GetComponent<NavMeshSurface>();
            if (surface.navMeshData || !surface.enabled)
            {
                return;
            }
            if (surface.collectObjects != CollectObjects.Volume)
            {
                Debug.LogError("Set the ground navigation surface to Volume before building at runtime.", this);
                return;
            }

            surface.BuildNavMesh();
            if (!surface.navMeshData)
            {
                Debug.LogError("Could not build the ground navigation surface. Check the volume and colliders.", this);
            }
        }
    }
}
