// AI: Decorate a named player destination with its shared chart and HUD marker.
using UnityEngine;

public readonly struct WaypointOptions
{
    public int Icon { get; }
    public bool RemoveOnArrival { get; }

    public WaypointOptions(int icon, bool removeOnArrival)
    {
        Icon = icon;
        RemoveOnArrival = removeOnArrival;
    }
}

public sealed class WaypointMapMarker : MapMarker
{
    public override bool ShowDistance => true;

    protected override void Awake()
    {
        base.Awake();
        ConfigurePoint(MarkerCategory.Waypoint, 70, 22f, new Color32(118, 255, 223, 255));
    }

    internal void Place(string title, Vector3 position, Sprite sprite, bool temporary)
    {
        transform.position = position;
        SetIcon(sprite);
        SetDetails(title, temporary ? "Clears on arrival" : "Saved waypoint");
        RefreshPose();
    }
}
