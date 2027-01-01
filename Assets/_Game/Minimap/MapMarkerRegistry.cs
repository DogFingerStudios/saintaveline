// AI: Keep active markers in drawing order across scene loads and pooled object lifetimes.
using System.Collections.Generic;
using UnityEngine;
using KeepDriving;

internal static class MapMarkerRegistry
{
    private static readonly List<MapMarker> _markers = new();
    internal static IReadOnlyList<MapMarker> Markers => _markers;

    private static double _nextCoverCheck;
    private static bool _underCover;

    // AI: Both maps share one lazy probe, even when many markers have indoor rules.
    internal static bool UnderCover(Vector3 player)
    {
        double now = Time.timeAsDouble;
        if (now >= _nextCoverCheck)
        {
            _underCover = WeatherController.HasCover(player + Vector3.up * 1.5f, WeatherController.ShelterLayers);
            _nextCoverCheck = now + .15;
        }
        return _underCover;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        _markers.Clear();
        _nextCoverCheck = 0;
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
