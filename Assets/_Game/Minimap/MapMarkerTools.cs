// AI: Preview discovery radii and validate markers on selected scene objects and prefab assets.
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

internal static class MapMarkerTools
{
    private const string _menu = "Tools/Saint Aveline/Map Markers/";

    [DrawGizmo(GizmoType.Selected | GizmoType.InSelectionHierarchy)]
    private static void DrawRadius(MapDiscovery discovery, GizmoType type)
    {
        var marker = discovery.GetComponent<MapMarker>();
        float radius = discovery.Radius;
        if (marker && radius > 0)
        {
            using var scope = new Handles.DrawingScope(Color.cyan);
            Handles.DrawWireDisc(Application.isPlaying ? marker.WorldPose.position : marker.ReadPose().position,
                Vector3.up, radius);
        }
    }

    [MenuItem(_menu + "Validate Selection")]
    private static void Validate()
    {
        var seen = new HashSet<MapMarker>();
        var ids = new HashSet<string>();
        int warnings = 0;
        foreach (GameObject root in Selection.gameObjects)
        {
            foreach (var marker in root.GetComponentsInChildren<MapMarker>(true))
            {
                if (!seen.Add(marker))
                {
                    continue;
                }
                foreach (string issue in Issues(marker, ids))
                {
                    Debug.LogWarning($"Map marker {marker.name} — {issue}", marker);
                    warnings++;
                }
            }
        }
        Debug.Log($"Checked {seen.Count} selected markers including inactive children. {warnings} warnings.");
    }

    private static IEnumerable<string> Issues(MapMarker marker, HashSet<string> ids)
    {
        using var data = new SerializedObject(marker);
        var icon = data.FindProperty("_minimapIcon").objectReferenceValue;
        if (marker.ShowOnMinimap && !icon)
        {
            yield return "Assign a minimap sprite.";
        }
        if (marker.ShowOnWorldMap && !icon && !data.FindProperty("_worldMapIcon").objectReferenceValue)
        {
            yield return "Assign a world map sprite or minimap fallback.";
        }
        float max = data.FindProperty("_maximumDistance").floatValue;
        if (max > 0 && max < data.FindProperty("_minimumDistance").floatValue)
        {
            yield return "Maximum distance is below minimum distance.";
        }
        if (marker is VehicleMapMarker && !marker.GetComponentInParent<PoweredVehicle>(true))
        {
            yield return "Missing powered vehicle parent.";
        }
        if (marker is CharacterMapMarker && !marker.GetComponentInParent<CharacterEntity>(true))
        {
            yield return "Missing character parent.";
        }
        if (marker.TryGetComponent(out MapDiscovery discovery))
        {
            if (marker.GetComponents<MapMarker>().Length != 1)
            {
                yield return "Use one marker per discovery object.";
            }
            if (!EditorUtility.IsPersistent(marker) &&
                (string.IsNullOrWhiteSpace(discovery.WorldId) || !ids.Add(discovery.WorldId)))
            {
                yield return "Missing or repeated discovery ID. Assign world object IDs.";
            }
        }
    }
}
#endif
