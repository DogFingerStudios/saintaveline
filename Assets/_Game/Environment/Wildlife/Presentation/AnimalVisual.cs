// AI: Manage a pooled visual's damage binding independently of species animation.
using Unity.Entities;

namespace SaintAveline.Wildlife
{
    public abstract class AnimalVisual : AnimalBody
    {
        private uint _placement;
        protected abstract AnimalHitbox CreateHitbox();

        internal void Bind(World world, Entity entity, uint placement)
        {
            _placement = placement;
            BindHitboxes(world, entity);
        }

        protected sealed override AnimalHitbox[] CreateHitboxes()
        {
            return new[] { CreateHitbox() };
        }

        internal void ReleaseIfMissing(uint placement)
        {
            if (_placement != placement)
            {
                ReleaseHitboxes();
            }
        }

        public virtual bool Silent => false;
        public abstract void SetAnimationSpeed(float speed);
    }
}
