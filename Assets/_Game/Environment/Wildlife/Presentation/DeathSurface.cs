// AI: Fit a resting plane to nearby solid contacts. Ignore triggers, wildlife, water and unsupported edges.
using UnityEngine;

namespace SaintAveline.Wildlife
{
    public static class DeathSurface
    {
        public const int Solids = Physics.DefaultRaycastLayers & ~WeaponTrace.WildlifeMask & ~(1 << 4);

        public static bool Sample(PhysicsScene scene, Vector3 origin, Vector3 heading, float length,
            float width, float reach, int mask, out Vector3 center, out Vector3 normal)
        {
            mask &= Solids;
            center = origin;
            normal = Vector3.up;
            if (!Probe(scene, origin, reach, mask, out var hit))
            {
                return false;
            }
            center = hit.point;
            Vector3 forward = Vector3.ProjectOnPlane(heading, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            float front = Height(scene, center, forward * length, reach, mask, hit.normal);
            float rear = Height(scene, center, -forward * length, reach, mask, hit.normal);
            float left = Height(scene, center, -right * width, reach, mask, hit.normal);
            float side = Height(scene, center, right * width, reach, mask, hit.normal);
            Vector3 gradient = forward * ((front - rear) / (2 * length)) + right * ((side - left) / (2 * width));
            normal = (Vector3.up - Vector3.ClampMagnitude(gradient, 1)).normalized;
            // AI: Raise the plane over a step when opposite contacts straddle a riser.
            center.y += Mathf.Max(0, Mathf.Max(front + rear, side + left) * 0.5f);
            return true;
        }

        private static bool Probe(PhysicsScene scene, Vector3 point, float reach, int mask, out RaycastHit hit)
        {
            return scene.Raycast(point + Vector3.up * reach, Vector3.down, out hit, reach * 2, mask,
                QueryTriggerInteraction.Ignore) && hit.normal.y >= 0.6f;
        }

        private static float Height(PhysicsScene scene, Vector3 center, Vector3 offset, float reach, int mask, Vector3 normal)
        {
            float expected = -Vector3.Dot(normal, offset) / normal.y;
            if (Probe(scene, center + offset, reach, mask, out var hit))
            {
                float delta = hit.point.y - center.y;
                if (Mathf.Abs(delta - expected) <= Mathf.Min(reach, offset.magnitude))
                {
                    return delta;
                }
            }
            return expected;
        }
    }
}
