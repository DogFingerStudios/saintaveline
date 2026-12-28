// AI: Register each equipped firearm independently and resolve its owner's aim through shared ballistics.
#nullable enable
using SaintAveline.Combat;
using UnityEngine;

public abstract class GunEntity : ItemEntity
{
    protected abstract Transform FirePoint { get; }
    protected abstract float Range { get; }
    private IAimProvider? _aim;

    public override void OnEquipped()
    {
        base.OnEquipped();
        _aim = OwnerEntity ? OwnerEntity!.GetComponent<IAimProvider>() : null;
        if (_aim == null)
        {
            Debug.LogError($"Cannot aim {name}. The weapon requires an owner with an aim provider.", this);
            return;
        }
        HitboxRange.Register(FirePoint, Range);
    }

    public override void OnUnEquipped(bool resetOwner)
    {
        HitboxRange.Unregister(FirePoint);
        _aim = null;
        base.OnUnEquipped(resetOwner);
    }

    protected virtual void OnEnable()
    {
        if (_aim != null)
        {
            HitboxRange.Register(FirePoint, Range);
        }
    }

    protected virtual void OnDisable()
    {
        if (FirePoint)
        {
            HitboxRange.Unregister(FirePoint);
        }
    }

    protected Vector3 Fire(float damage)
    {
        return Ballistics.Fire(_aim, FirePoint.position, Range, damage);
    }

    public bool MuzzleBlocked(Vector3 origin)
    {
        return Ballistics.MuzzleBlocked(origin, FirePoint.position, _aim?.Shooter);
    }

    public Vector3 CrosshairTarget(Camera camera)
    {
        return Ballistics.CrosshairTarget(camera, FirePoint.position, Range, _aim?.Shooter);
    }
}
