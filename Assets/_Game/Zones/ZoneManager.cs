// AI: Select nested zones and dispatch confirmed visits independently of discovery and HUD cooldowns.
using System;
using System.Collections.Generic;
using UnityEngine;

public class ZoneManager : MonoBehaviour
{
    private readonly List<(Collider Trigger, Zone Zone)> _activeZones = new();
    private readonly Dictionary<string, double> _visits = new(StringComparer.Ordinal);
    private ZoneData _location;
    private ZoneData _confirmed;
    private double _due = double.PositiveInfinity;

    public Zone CurrentZone { get; private set; }
    public event Action<ZoneData> LocationChanged;
    public event Action<ZoneData> LocationEntered;
    public event Action<ZoneData> LocationExited;
    public event Action<ZoneData> LocationDiscovered;
    public event Action<ZoneData, bool, float> NotificationRequested;

    internal event Action DiscoveriesRestored;
    internal bool HasDiscovered(string locationId) => _visits.ContainsKey(locationId);

    internal string[] CaptureDiscoveries()
    {
        var ids = new string[_visits.Count];
        _visits.Keys.CopyTo(ids, 0);
        Array.Sort(ids, StringComparer.Ordinal);
        return ids;
    }

    internal void RestoreDiscoveries(string[] ids)
    {
        // AI: Discard triggers from the old pose. Enter and stay callbacks rebuild membership.
        _activeZones.Clear();
        // AI: Replacing a save is not a gameplay exit from the previous location.
        _confirmed = null;
        Select(null, 0);
        _visits.Clear();
        foreach (string id in ids)
        {
            _visits.Add(id, double.NegativeInfinity);
        }
        DiscoveriesRestored?.Invoke();
    }

    internal void OnTriggerEnter(Collider other)
    {
        if (isActiveAndEnabled && other.TryGetComponent(out Zone zone) && !_activeZones.Contains((other, zone)))
        {
            _activeZones.Add((other, zone));
        }
    }

    private void OnTriggerStay(Collider other)
    {
        // AI: Restore membership after the player component is enabled inside a trigger.
        OnTriggerEnter(other);
    }

    internal void OnTriggerExit(Collider other)
    {
        for (int i = _activeZones.Count - 1; i >= 0; i--)
        {
            if (_activeZones[i].Trigger == other)
            {
                _activeZones.RemoveAt(i);
            }
        }
    }

    private void OnDisable()
    {
        _activeZones.Clear();
        Select(null, 0);
    }

    private void LateUpdate()
    {
        // AI: Resolve all physics callbacks together before announcing any location.
        if (!SceneLoader.IsLoading)
        {
            Evaluate(Time.timeAsDouble);
        }
    }

    internal void Evaluate(double now)
    {
        Zone best = null;
        for (int i = _activeZones.Count - 1; i >= 0; i--)
        {
            var (trigger, zone) = _activeZones[i];
            if (!trigger || !trigger.enabled || !trigger.gameObject.activeInHierarchy || !zone)
            {
                _activeZones.RemoveAt(i);
                continue;
            }

            if (zone.isActiveAndEnabled && zone.Data && Outranks(zone, best))
            {
                best = zone;
            }
        }

        Select(best, now);
        if (!_location || now < _due)
        {
            return;
        }

        _due = double.PositiveInfinity;
        var location = _location;
        bool first = !_visits.TryGetValue(location.LocationId, out double last);
        float duration = location.Duration(first, out bool heading);
        bool announce = duration > 0 && (first || now - last >= location.RevisitCooldown);
        if (first || announce)
        {
            _visits[location.LocationId] = announce ? now : double.NegativeInfinity;
        }
        _confirmed = location;
        LocationEntered?.Invoke(location);
        if (first)
        {
            LocationDiscovered?.Invoke(location);
        }
        if (announce && _location == location)
        {
            NotificationRequested?.Invoke(location, heading, duration);
        }
    }

    private void Select(Zone winner, double now)
    {
        CurrentZone = winner;
        var next = winner ? winner.Data : null;
        if (ReferenceEquals(next, _location))
        {
            return;
        }

        // AI: A pending entry that never reached its delay has no matching exit.
        var previous = _confirmed;
        _confirmed = null;
        _location = next;
        _due = next ? now + next.EntryDelay : double.PositiveInfinity;
        LocationChanged?.Invoke(next);
        if (previous)
        {
            LocationExited?.Invoke(previous);
        }
    }

    private bool Outranks(Zone candidate, Zone best)
    {
        if (!best || candidate.Priority != best.Priority)
        {
            return !best || candidate.Priority > best.Priority;
        }
        if (candidate == CurrentZone || best == CurrentZone)
        {
            return candidate == CurrentZone;
        }

        return EarlierInHierarchy(candidate.transform, best.transform);
    }

    private static bool EarlierInHierarchy(Transform left, Transform right)
    {
        if (left.gameObject.scene != right.gameObject.scene)
        {
            return string.CompareOrdinal(left.gameObject.scene.path, right.gameObject.scene.path) < 0;
        }

        // AI: Compare siblings at the first branch where the paths differ.
        if (left == right || right.IsChildOf(left))
        {
            return left != right;
        }
        if (left.IsChildOf(right))
        {
            return false;
        }
        while (left.parent && !right.IsChildOf(left.parent))
        {
            left = left.parent;
        }
        while (right.parent != left.parent)
        {
            right = right.parent;
        }
        return left.GetSiblingIndex() < right.GetSiblingIndex();
    }
}
