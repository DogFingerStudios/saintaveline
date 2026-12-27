// AI: NavigationZone defines one geographic bake selection shared by every ground profile.
using UnityEngine;

namespace SaintAveline.Wildlife
{
    [DisallowMultipleComponent]
    public sealed class NavigationZone : MonoBehaviour
    {
        public Bounds WorldBounds => new Bounds(transform.position + Vector3.up * 225, new Vector3(1000, 460, 1000));

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            var previous = Gizmos.color;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(WorldBounds.center, WorldBounds.size);
            Gizmos.color = previous;
        }
#endif
    }
}
