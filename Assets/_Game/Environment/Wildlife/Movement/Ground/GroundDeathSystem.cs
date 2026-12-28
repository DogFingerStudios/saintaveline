// AI: Stop each struck ground animal and let its posture solver roll and settle the body before reuse.
using Unity.Entities;

#if UNITY_EDITOR
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("EditorTests")]
#endif

namespace SaintAveline.Wildlife
{
    internal struct GroundBody : IComponentData
    {
        public UnityObjectRef<GroundAnimal> Visual;
    }

    [UpdateBefore(typeof(WildlifeThreatSystem))]
    public partial class GroundDeathSystem : AnimalDeathSystem
    {
        protected override ComponentType LivingType => ComponentType.ReadOnly<GroundBody>();
        protected override ComponentType BodyType => ComponentType.ReadWrite<GroundBody>();

        private GroundAnimal Visual(Entity id) => EntityManager.GetComponentData<GroundBody>(id).Visual.Value;

        protected override void BeginDeath(Entity id, in Animal animal, in DeathImpact impact)
        {
            Visual(id).Retire(impact);
        }

        protected override bool Settled(Entity id, float dt)
        {
            var visual = Visual(id);
            return !visual || visual.Collapse(dt);
        }

        protected override void Recycle(Entity id)
        {
            var visual = Visual(id);
            if (visual)
            {
                visual.Recycle();
            }
        }
    }
}
