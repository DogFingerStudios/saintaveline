// AI: Project world XZ positions into the rotating baked HUD map and constrain edge markers.
using Unity.Profiling;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class MinimapMarkerRenderer : MapMarkerRenderer
{
    private static readonly ProfilerMarker _profile = new("Map.MinimapMarkerRenderer");
    private readonly RectTransform _terrain;
    private readonly List<TMP_Text> _distances = new();
    private readonly List<int> _lastMetres = new();
    private int _used;
    private Vector2 _centre;
    private float _heading;
    private float _radius;
    private float _pixelsPerMetre;
    private float _zoom;

    public MinimapMarkerRenderer(RectTransform terrain, IReadOnlyList<MapMarker> source = null) : base(terrain, source)
    {
        _terrain = terrain;
    }

    public void Render(Vector3 player, float heading, float diameter, float span, float zoom)
    {
        using var sample = _profile.Auto();
        _centre = new Vector2(player.x, player.z);
        _heading = heading;
        _radius = diameter * .5f;
        _pixelsPerMetre = diameter / span;
        _zoom = zoom;
        _used = 0;
        Draw(player);
        HideUnused();
    }

    private void HideUnused()
    {
        for (int i = _used; i < _distances.Count; i++)
        {
            _distances[i].enabled = false;
        }
    }

    public override void Hide()
    {
        base.Hide();
        _used = 0;
        HideUnused();
    }

    public override void Dispose()
    {
        base.Dispose();
        foreach (var label in _distances)
        {
            if (label)
            {
                Object.Destroy(label.gameObject);
            }
        }
        _distances.Clear();
        _lastMetres.Clear();
    }

    private void DrawDistance(Vector2 point, float distance)
    {
        if (_used == _distances.Count)
        {
            var obj = new GameObject("Waypoint distance", typeof(RectTransform), typeof(TextMeshProUGUI));
            obj.layer = _terrain.gameObject.layer;
            obj.transform.SetParent(_terrain, false);
            var text = obj.GetComponent<TextMeshProUGUI>();
            text.raycastTarget = false;
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 15;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(78, 20);
            obj.AddComponent<Shadow>().effectColor = Color.black;
            _distances.Add(text);
            _lastMetres.Add(-1);
        }
        int index = _used++;
        var label = _distances[index];
        label.enabled = true;
        label.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -_heading);
        Vector2 down = (Vector2)(label.rectTransform.localRotation * Vector3.down);
        Vector2 offset = point.sqrMagnitude > 3600f ? -point.normalized * 28f : down * 21f;
        label.rectTransform.anchoredPosition = Vector2.ClampMagnitude(point + offset, Mathf.Max(0, _radius - 38));
        int metres = Mathf.RoundToInt(distance);
        if (_lastMetres[index] == metres)
        {
            return;
        }
        _lastMetres[index] = metres;
        if (metres >= 1000)
        {
            label.SetText("{0:1} km", metres / 1000f);
        }
        else
        {
            label.SetText("{0} m", metres);
        }
    }

    protected override bool TryProject(MapMarker marker, out Vector2 position, out float rotation, out float size)
    {
        position = default;
        rotation = size = 0f;
        if (!marker.ShowOnMinimap || !marker.MinimapIcon)
        {
            return false;
        }

        Pose pose = PoseFor(marker);
        Vector2 delta = new Vector2(pose.position.x, pose.position.z) - _centre;
        if (!marker.InRange(delta.sqrMagnitude))
        {
            return false;
        }

        size = Mathf.Min(marker.SizeAt(_zoom), _radius);
        if (!Project(delta, _pixelsPerMetre, _radius, size, marker.ClampToEdge, out position))
        {
            return false;
        }

        if (marker.ShowDistance)
        {
            DrawDistance(position, delta.magnitude);
        }

        // AI: The terrain already rotates with the map. Counter-rotate upright symbols.
        rotation = marker.RotationOffset - (marker.ShowOrientation ? pose.rotation.eulerAngles.y : _heading);
        return true;
    }

    internal static bool Project(Vector2 delta, float pixelsPerMetre, float radius, float size,
        bool clamp, out Vector2 position)
    {
        position = delta * pixelsPerMetre;
        if (clamp)
        {
            position = Vector2.ClampMagnitude(position, Mathf.Max(0f, radius - size * .5f));
            return true;
        }
        return position.sqrMagnitude <= radius * radius;
    }
}
