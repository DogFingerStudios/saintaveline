// AI: Show places according to the island clock, including businesses open overnight.
using SaintAveline;
using UnityEngine;

public sealed class LandmarkMapMarker : MapMarker
{
    [SerializeField, Min(0)] private int _openingHour;
    [SerializeField, Min(0), Tooltip("Equal hours mean always open.")] private int _closingHour;
    [SerializeField] private bool _hideWhenClosed = true;

    protected override MarkerCategory DefaultCategory => MarkerCategory.Landmark;
    private bool Open => !GameTimeController.Instance ||
        IsOpen(GameTimeController.Instance.CurrentHour, _openingHour, _closingHour);
    public override bool IsVisible => base.IsVisible && (!_hideWhenClosed || Open);
    protected override bool IsAlert => base.IsAlert || !Open;

    internal static bool IsOpen(int hour, int start, int end)
    {
        return start == end || (start < end ? hour >= start && hour < end : hour >= start || hour < end);
    }
}
