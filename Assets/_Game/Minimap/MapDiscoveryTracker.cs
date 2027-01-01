// AI: Index the current player's discovery triggers once, including dialogue links on inactive objects.
using Unity.Profiling;
using System.Collections.Generic;
using UnityEngine;

internal sealed class MapDiscoveryTracker
{
    private static readonly ProfilerMarker _profile = new("Map.MapDiscoveryTracker");
    private readonly List<MapDiscovery> _nearby = new();
    private readonly Dictionary<DialogNodeSO, List<MapDiscovery>> _dialogue = new();

    internal void Register(MapDiscovery discovery, float radius, DialogNodeSO[] nodes)
    {
        if (radius > 0f)
        {
            _nearby.Add(discovery);
        }
        foreach (var node in nodes)
        {
            if (!node)
            {
                continue;
            }
            if (!_dialogue.TryGetValue(node, out var markers))
            {
                markers = new List<MapDiscovery>();
                _dialogue.Add(node, markers);
            }
            markers.Add(discovery);
        }
    }

    internal void Visit(Vector3 player)
    {
        using var sample = _profile.Auto();
        for (int i = _nearby.Count - 1; i >= 0; i--)
        {
            var discovery = _nearby[i];
            if (discovery && !discovery.IsDiscovered)
            {
                discovery.CheckProximity(player);
            }
        }
    }

    internal void EnterDialogue(DialogNodeSO node)
    {
        if (!_dialogue.TryGetValue(node, out var markers))
        {
            return;
        }
        foreach (var marker in markers)
        {
            if (marker)
            {
                marker.Discover();
            }
        }
    }
}
