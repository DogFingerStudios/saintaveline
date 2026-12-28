// AI: Manage a pooled visual's damage binding independently of species animation.
using Unity.Entities;
using UnityEngine;

namespace SaintAveline.Wildlife
{
    public abstract class AnimalVisual : MonoBehaviour
    {
        private AnimalHitbox _hitbox;
        private uint _placement;
        protected abstract AnimalHitbox CreateHitbox();

        internal void Bind(World world, Entity entity, uint placement)
        {
            _placement = placement;
            if (!WeaponTrace.InRange(transform.position))
            {
                Release();
                return;
            }
            if (!_hitbox)
            {
                _hitbox = CreateHitbox();
            }
            _hitbox.Bind(world, entity);
        }

        internal void ReleaseIfMissing(uint placement)
        {
            if (_placement != placement)
            {
                Release();
            }
        }

        private void Release()
        {
            if (_hitbox)
            {
                _hitbox.Unbind();
            }
        }

        public virtual bool Silent => false;
        public abstract void SetAnimationSpeed(float speed);
    }
}
