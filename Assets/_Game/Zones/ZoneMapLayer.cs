// AI: Keep one landmark per configured location and update both maps on discovery or restore.
using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ZoneMapLayer : MonoBehaviour
{
    [SerializeField] private ZoneManager _manager;
    private readonly Dictionary<string, ZoneMapMarker> _markers = new(StringComparer.Ordinal);

    private void Awake()
    {
        Build(GetComponentsInChildren<Zone>(true));
    }

    internal void Build(IEnumerable<Zone> volumes)
    {
        // AI: Hierarchy order gives shared volumes a fixed anchor independent of entry order.
        foreach (var zone in volumes)
        {
            var data = zone.Data;
            if (data && data.HasMarker && !_markers.ContainsKey(data.LocationId))
            {
                _markers.Add(data.LocationId, ZoneMapMarker.Create(transform, zone));
            }
        }
    }

    internal void OnEnable()
    {
        if (!_manager)
        {
            Debug.LogWarning("ZoneMapLayer requires the player ZoneManager.", this);
            enabled = false;
            return;
        }
        _manager.LocationDiscovered += Reveal;
        _manager.DiscoveriesRestored += Sync;
        Sync();
    }

    internal void OnDisable()
    {
        if (_manager)
        {
            _manager.LocationDiscovered -= Reveal;
            _manager.DiscoveriesRestored -= Sync;
        }
        foreach (var marker in _markers.Values)
        {
            if (marker)
            {
                marker.gameObject.SetActive(false);
            }
        }
    }

    private void Sync()
    {
        foreach (var pair in _markers)
        {
            pair.Value.gameObject.SetActive(_manager.HasDiscovered(pair.Key));
        }
    }

    private void Reveal(ZoneData data)
    {
        if (_markers.TryGetValue(data.LocationId, out var marker))
        {
            marker.gameObject.SetActive(true);
        }
    }
}
