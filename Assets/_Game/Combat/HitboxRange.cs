// AI: Keep damage colliders available within reach of any active weapon, independently of its owner.
using System.Collections.Generic;
using UnityEngine;

namespace SaintAveline.Combat
{
    public static class HitboxRange
    {
        private static readonly Dictionary<Transform, float> _ranges = new Dictionary<Transform, float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            _ranges.Clear();
        }

        public static void Register(Transform muzzle, float range)
        {
            _ranges[muzzle] = range * range;
        }

        public static void Unregister(Transform muzzle)
        {
            _ranges.Remove(muzzle);
        }

        public static bool Contains(Vector3 position)
        {
            foreach (var pair in _ranges)
            {
                var muzzle = pair.Key;
                if (muzzle && muzzle.gameObject.activeInHierarchy && (position - muzzle.position).sqrMagnitude <= pair.Value)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
