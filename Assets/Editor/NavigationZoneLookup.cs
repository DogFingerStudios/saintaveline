// AI: NavigationZoneLookup matches named gameplay triggers to the selected agent surfaces.
using System;
using System.Collections.Generic;
using System.Linq;
using SaintAveline.Wildlife;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

internal sealed class NavigationZoneLookup
{
    private readonly Dictionary<string, BoxCollider[]> _triggers;
    public string[] Options { get; }

    public NavigationZoneLookup(Scene scene)
    {
        _triggers = UnityEngine.Object.FindObjectsByType<Zone>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(zone => zone.gameObject.scene == scene)
            .GroupBy(DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.SelectMany(zone => zone.GetComponents<BoxCollider>())
                .Where(box => box.isTrigger).ToArray());
        Options = _triggers.Keys.OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .Prepend("Manual selection").ToArray();
    }

    private static string DisplayName(Zone zone)
    {
        if (!zone.Data || string.IsNullOrWhiteSpace(zone.Data.Name))
        {
            return ObjectNames.NicifyVariableName(zone.name);
        }
        string name = zone.Data.Name.Trim();
        string alias = ObjectNames.NicifyVariableName(zone.Data.name);
        return string.Equals(name, alias, StringComparison.OrdinalIgnoreCase) ? name : $"{name} ({alias})";
    }

    public IEnumerable<NavigationZone> Cells(string name, NavigationZone[] cells, HashSet<GroundProfile> profiles)
    {
        var boxes = _triggers[name];
        return cells.Where(cell => cell.GetComponentsInChildren<GroundNavigationSurface>()
            .Any(surface => profiles.Contains(surface.Profile) &&
                boxes.Any(box => box && Overlaps(box, surface.WorldBounds))));
    }

    private static bool Overlaps(BoxCollider box, Bounds cell)
    {
        var t = box.transform;
        var half = box.size * 0.5f;
        return Overlaps(t.TransformPoint(box.center) - cell.center, cell.extents,
            t.TransformVector(Vector3.right * half.x), t.TransformVector(Vector3.up * half.y),
            t.TransformVector(Vector3.forward * half.z));
    }

    // AI: Test the separating axes in XZ so rotated triggers exclude empty corners of their bounding boxes.
    internal static bool Overlaps(Vector3 delta, Vector3 extent, Vector3 x, Vector3 y, Vector3 z)
    {
        bool Intersects(float a, float b)
        {
            if (a == 0 && b == 0)
            {
                return true;
            }
            float Radius(Vector3 v) => Mathf.Abs(a * v.x + b * v.z);
            return Radius(delta) < Mathf.Abs(a) * extent.x + Mathf.Abs(b) * extent.z +
                Radius(x) + Radius(y) + Radius(z);
        }

        return Intersects(1, 0) && Intersects(0, 1) &&
            Intersects(x.z, -x.x) && Intersects(y.z, -y.x) && Intersects(z.z, -z.x);
    }
}
