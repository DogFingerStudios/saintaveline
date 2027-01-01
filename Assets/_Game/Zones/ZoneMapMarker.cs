// AI: Represent a discovered location as a stationary landmark in the shared map registry.
using UnityEngine;

public sealed class ZoneMapMarker : MapMarker
{
    internal static ZoneMapMarker Create(Transform parent, Zone zone)
    {
        var data = zone.Data;
        var obj = new GameObject(data.Name + " (zone marker)");
        // AI: Configure the marker before OnEnable registers it in draw order.
        obj.SetActive(false);
        obj.transform.SetParent(parent, false);
        var centre = zone.TryGetComponent<BoxCollider>(out var box)
            ? box.transform.TransformPoint(box.center)
            : zone.transform.position;
        obj.transform.position = centre + data.MarkerOffset;
        var marker = obj.AddComponent<ZoneMapMarker>();
        marker.ConfigurePoint(MarkerCategory.Landmark, 0, 24f, HudPanelStyle.Mint);
        marker.ConfigureViews(data.ShowOnMinimap, data.ShowOnWorldMap, clampToEdge: false);
        marker.SetIcon(data.MarkerIcon);
        marker.SetDetails(data.Name, data.Description);
        marker.RefreshPose();
        return marker;
    }
}
