// AI: Apply occupancy and fuel rules to powered vehicles in both map views.
using UnityEngine;

public sealed class VehicleMapMarker : EntityMapMarker<PoweredVehicle>
{
    [SerializeField] private bool _hideWhenOccupied = true;
    [SerializeField] private bool _hideWhenEmpty;
    [SerializeField, Range(0f, 100f)] private float _lowFuelPercent = 15f;

    protected override MarkerCategory DefaultCategory => MarkerCategory.Vehicle;
    public override bool IsVisible => base.IsVisible && Entity.isActiveAndEnabled &&
        (!_hideWhenOccupied || !Entity.IsOccupied) && (!_hideWhenEmpty || Entity.FuelPercent > 0);
    protected override bool IsAlert => base.IsAlert ||
        (Entity && _lowFuelPercent > 0 && Entity.FuelPercent <= _lowFuelPercent);
}
