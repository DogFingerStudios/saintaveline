// AI: Manage per-weapon ammunition, equipment and shared ballistics for each shooter.
#nullable enable
using SaintAveline.Combat;
using UnityEngine;

public abstract class GunEntity : ItemEntity
{
    [System.Serializable]
    private sealed class AmmunitionState
    {
        public int Version;
        public int Loaded;
        public int Reserve;
    }

    [SerializeField, Min(1)] private int _magazineCapacity = 12;
    [SerializeField, Min(0)] private int _startingReserve = 36;
    private LimitedAmmunition? _storedRounds;
    private LimitedAmmunition Magazine => _storedRounds ??= new LimitedAmmunition(
        _magazineCapacity, _magazineCapacity, _startingReserve);

    public IAmmunition Ammunition => OwnerEntity?.AmmunitionFor(Magazine) ?? UnlimitedAmmunition.Instance;
    public int LoadedRounds => Magazine.Loaded;
    public int SpareRounds => Magazine.Reserve;
    public override string InventoryLabel => Ammunition.InventoryLabel(base.InventoryLabel);

    // AI: Keep the Phase 5.2 save format independent of the current shooter's strategy.
    internal override string CaptureProperties() => JsonUtility.ToJson(new AmmunitionState
    {
        Version = 1,
        Loaded = LoadedRounds,
        Reserve = SpareRounds
    });

    private LimitedAmmunition ReadMagazine(string properties)
    {
        var state = string.IsNullOrEmpty(properties) ? null : JsonUtility.FromJson<AmmunitionState>(properties);
        if (state == null || state.Version != 1)
        {
            throw new System.IO.InvalidDataException("Invalid firearm ammunition.");
        }
        try
        {
            return new LimitedAmmunition(_magazineCapacity, state.Loaded, state.Reserve);
        }
        catch (System.ArgumentException error)
        {
            throw new System.IO.InvalidDataException("Invalid firearm ammunition.", error);
        }
    }

    internal override void ValidateProperties(string properties) => ReadMagazine(properties);
    internal override void RestoreProperties(string properties) => _storedRounds = ReadMagazine(properties);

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
        RegisterRange();
    }

    public override void OnUnEquipped(bool resetOwner)
    {
        UnregisterRange();
        _aim = null;
        base.OnUnEquipped(resetOwner);
    }

    protected virtual void OnEnable() => RegisterRange();
    protected virtual void OnDisable() => UnregisterRange();

    private void RegisterRange()
    {
        // AI: A dormant owner's weapon can be equipped before the muzzle is ready.
        if (_aim != null && isActiveAndEnabled && FirePoint)
        {
            HitboxRange.Register(FirePoint, Range);
        }
    }

    private void UnregisterRange()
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
