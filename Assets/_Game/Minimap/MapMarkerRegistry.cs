// AI: Keep active markers in drawing order across scene loads and pooled object lifetimes.
using System.Collections.Generic;
using UnityEngine;

internal static class MapMarkerRegistry
{
    private static readonly List<MapMarker> _markers = new();
    internal static IReadOnlyList<MapMarker> Markers => _markers;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        _markers.Clear();
    }

    internal static void Register(MapMarker marker)
    {
        int index = _markers.Count;
        while (index > 0 && _markers[index - 1].Priority > marker.Priority)
        {
            index--;
        }
        _markers.Insert(index, marker);
    }

    internal static void Unregister(MapMarker marker)
    {
        _markers.Remove(marker);
    }
}
