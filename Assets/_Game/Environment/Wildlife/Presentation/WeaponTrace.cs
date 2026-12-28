// AI: Limit wildlife hitboxes to the equipped weapon and resolve the first body or solid surface.
using UnityEngine;

namespace SaintAveline.Wildlife
{
    public static class WeaponTrace
    {
        public const int WildlifeLayer = 11;
        public const int WildlifeMask = 1 << WildlifeLayer;
        private static Transform _muzzle;
        private static float _range;

        public static void Equip(Transform muzzle, float range)
        {
            _muzzle = muzzle;
            _range = range;
        }

        public static void Unequip(Transform muzzle)
        {
            if (_muzzle == muzzle)
            {
                _muzzle = null;
                _range = 0;
            }
        }

        public static bool InRange(Vector3 position)
        {
            return _muzzle && _muzzle.gameObject.activeInHierarchy &&
                (position - _muzzle.position).sqrMagnitude <= _range * _range;
        }

        public static bool Linecast(Vector3 from, Vector3 to, out RaycastHit hit, int solids)
        {
            Vector3 delta = to - from;
            return Raycast(new Ray(from, delta), out hit, delta.magnitude, solids);
        }

        public static bool Raycast(Ray ray, out RaycastHit hit, float range, int solids)
        {
            bool blocked = Physics.Raycast(ray, out hit, range, solids & ~WildlifeMask, QueryTriggerInteraction.Ignore);
            float limit = blocked ? hit.distance : range;
            // AI: Include triggers only on the dedicated layer. Solid cover wins an exact tie.
            if (Physics.Raycast(ray, out var body, limit, WildlifeMask, QueryTriggerInteraction.Collide) &&
                (!blocked || body.distance < limit))
            {
                hit = body;
                return true;
            }
            return blocked;
        }
    }
}
