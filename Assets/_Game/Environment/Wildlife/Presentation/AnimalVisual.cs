// AI: Manage living and retired placements of a pooled visual.
using Unity.Entities;

namespace SaintAveline.Wildlife
{
    public abstract class AnimalVisual : AnimalBody
    {
        private uint _placement;
        internal bool Living { get; private set; } = true;
        protected abstract AnimalHitbox CreateHitbox();

        internal void Bind(World world, Entity entity, uint placement)
        {
            _placement = placement;
            if (!Living)
            {
                // AI: Restart animation even when reset interrupts the fall before cleanup.
                gameObject.SetActive(false);
                gameObject.SetActive(true);
                Living = true;
            }
            BindHitboxes(world, entity);
        }

        protected sealed override AnimalHitbox[] CreateHitboxes()
        {
            return new[] { CreateHitbox() };
        }

        internal void Retire(uint placement)
        {
            _placement = placement;
            if (Living)
            {
                Living = false;
                ReleaseHitboxes();
            }
        }

        internal void ReleaseIfMissing(uint placement)
        {
            if (_placement != placement && gameObject.activeSelf)
            {
                Living = false;
                gameObject.SetActive(false);
            }
        }

        public virtual bool Silent => false;
        public abstract void SetAnimationSpeed(float speed);
    }
}
