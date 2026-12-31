// AI: Hide a parked vehicle symbol while the player is controlling that vehicle.
using UnityEngine;

public sealed class VehicleMapMarker : MapMarker
{
    [SerializeField] private bool _hideWhenOccupied = true;
    private PoweredVehicle _vehicle;

    public override bool IsVisible => base.IsVisible && _vehicle && _vehicle.isActiveAndEnabled &&
        (!_hideWhenOccupied || !_vehicle.IsOccupied);

    protected override void OnEnable()
    {
        _vehicle = GetComponentInParent<PoweredVehicle>();
        base.OnEnable();
    }
}
