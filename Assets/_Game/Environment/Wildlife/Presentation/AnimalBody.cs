// AI: Check all equipped weapons and reusable ECS hitbox bindings across pooled and scene animals.
using SaintAveline.Combat;
using Unity.Entities;
using UnityEngine;

namespace SaintAveline.Wildlife
{
    public abstract class AnimalBody : MonoBehaviour
    {
        private AnimalHitbox[] _hitboxes;
        protected abstract AnimalHitbox[] CreateHitboxes();

        public void BindHitboxes(World world, Entity entity)
        {
            if (entity == Entity.Null || !HitboxRange.Contains(transform.position))
            {
                ReleaseHitboxes();
                return;
            }

            _hitboxes ??= CreateHitboxes();
            foreach (var hitbox in _hitboxes)
            {
                hitbox.Bind(world, entity);
            }
        }

        protected void ReleaseHitboxes()
        {
            if (_hitboxes == null)
            {
                return;
            }
            foreach (var hitbox in _hitboxes)
            {
                if (hitbox)
                {
                    hitbox.Unbind();
                }
            }
        }
    }
}
