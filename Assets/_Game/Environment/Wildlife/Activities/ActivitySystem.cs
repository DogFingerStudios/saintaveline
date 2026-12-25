using Unity.Entities;

namespace SaintAveline.Wildlife
{
    public abstract partial class ActivitySystem : SystemBase
    {
        protected void Transition<TFrom, TTo>(Entity entity)
            where TFrom : unmanaged, IComponentData, IEnableableComponent
            where TTo : unmanaged, IComponentData, IEnableableComponent
        {
            EntityManager.SetComponentEnabled<TFrom>(entity, false);
            EntityManager.SetComponentEnabled<TTo>(entity, true);
        }
    }
}
