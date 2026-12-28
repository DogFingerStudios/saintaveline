// AI: Resolve hitscan shots against cover and damageable bodies, ignoring the shooter and unrelated triggers.
using System;
using SaintAveline.Shared;
using UnityEngine;

namespace SaintAveline.Combat
{
    public static class Ballistics
    {
        private static readonly int _solids = LayerMask.GetMask("Default", "Player", "FriendlyNPC", "EnemyNPC", "NavFloor");
        private static readonly int _bodies = LayerMask.GetMask("Wildlife");
        private static RaycastHit[] _hits = new RaycastHit[16];

        public static Vector3 CrosshairTarget(Camera camera, Vector3 muzzle, float range, Transform shooter)
        {
            Ray ray = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            float distance = range + Vector3.Distance(ray.origin, muzzle);
            return Trace(ray, distance, shooter, _bodies, out var hit) ? hit.point : ray.GetPoint(distance);
        }

        public static bool MuzzleBlocked(Vector3 origin, Vector3 muzzle, Transform shooter)
        {
            return Trace(new Ray(origin, muzzle - origin), Vector3.Distance(origin, muzzle), shooter, 0, out _);
        }

        public static bool Linecast(Vector3 from, Vector3 to, out RaycastHit hit, Transform shooter = null)
        {
            return Trace(new Ray(from, to - from), Vector3.Distance(from, to), shooter, _bodies, out hit);
        }

        private static bool Trace(Ray ray, float range, Transform shooter, int bodies, out RaycastHit hit)
        {
            hit = default;
            if (range <= 0 || ray.direction == Vector3.zero)
            {
                return false;
            }

            // AI: A full nonallocating query can omit the closest surface. Retry with a larger reusable buffer.
            int count;
            while ((count = Physics.RaycastNonAlloc(ray, _hits, range, _solids | bodies, QueryTriggerInteraction.Collide)) == _hits.Length)
            {
                Array.Resize(ref _hits, _hits.Length * 2);
            }
            for (int i = 0; i < count; i++)
            {
                var candidate = _hits[i];
                var collider = candidate.collider;
                if ((shooter && collider.transform.IsChildOf(shooter)) ||
                    (collider.isTrigger && (bodies & (1 << collider.gameObject.layer)) == 0))
                {
                    continue;
                }
                if (!hit.collider || candidate.distance < hit.distance ||
                    (candidate.distance == hit.distance && hit.collider.isTrigger && !collider.isTrigger))
                {
                    hit = candidate;
                }
            }
            return hit.collider != null;
        }

        public static Vector3 Fire(IAimProvider provider, Vector3 muzzle, float range, float damage)
        {
            if (provider == null || range <= 0)
            {
                return muzzle;
            }
            Physics.SyncTransforms();
            var aim = provider.Aim(muzzle, range);
            if (aim.Forward == Vector3.zero)
            {
                return muzzle;
            }
            var shooter = provider.Shooter;
            Vector3 start = aim.Origin;
            Vector3 direction = (aim.Target - muzzle).normalized;
            if (!Linecast(start, muzzle, out var hit, shooter))
            {
                // AI: A point-blank crosshair hit may lie between the eye and muzzle. Never fire backwards.
                if (Vector3.Dot(direction, aim.Forward) <= 0)
                {
                    Vector3 offset = aim.Target - start;
                    if (Vector3.Dot(offset, aim.Forward) <= 0 ||
                        !Linecast(start, aim.Target + offset.normalized * 0.01f, out hit, shooter))
                    {
                        return muzzle;
                    }
                }
                else
                {
                    start = muzzle;
                    if (!Trace(new Ray(muzzle, direction), range, shooter, _bodies, out hit))
                    {
                        return muzzle + direction * range;
                    }
                }
            }

            var receiver = hit.collider.GetComponentInParent<IDamageable>();
            Vector3 impact = (hit.point - start).normalized;
            receiver?.TakeDamage(damage, new ShotDirection(impact.x, impact.y, impact.z));
            return hit.point;
        }
    }
}
