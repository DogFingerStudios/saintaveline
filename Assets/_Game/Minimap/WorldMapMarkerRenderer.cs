// AI: Project shared markers onto the Codex chart and retain visible hit targets in draw order.
using Unity.Profiling;
using System.Collections.Generic;
using UnityEngine;
using Category = MapMarker.MarkerCategory;

internal sealed class WorldMapMarkerRenderer : MapMarkerRenderer
{
    private static readonly ProfilerMarker _profile = new("Map.WorldMapMarkerRenderer");
    internal readonly struct Target
    {
        public readonly MapMarker Marker;
        public readonly Vector2 Position;
        public readonly float Radius;
        public readonly int Count;

        public Target(MapMarker marker, Vector2 position, float size, int count = 1)
        {
            Marker = marker;
            Position = position;
            Count = count;
            Radius = size * .5f;
        }
    }

    internal sealed class Clusters
    {
        private readonly Dictionary<(Category, int, int, int), int> _cells = new();

        public void Clear() => _cells.Clear();

        public int Index(Category category, int priority, Vector3 world, float pixels, int next)
        {
            var key = (category, priority, Mathf.FloorToInt(world.x * pixels / 36f),
                Mathf.FloorToInt(world.z * pixels / 36f));
            return _cells.TryAdd(key, next) ? next : _cells[key];
        }
    }

    private Rect _bounds;
    private readonly Clusters _clusters = new();
    private readonly List<Target> _targets = new();
    private readonly Dictionary<Category, Sprite> _legend = new();
    private readonly HashSet<Category> _hidden = new();
    private readonly RectTransform _layer;
    private Vector2 _centre;
    private float _pixels;
    private float _zoom;

    public IReadOnlyList<Target> Targets => _targets;
    public IReadOnlyDictionary<Category, Sprite> Legend => _legend;

    public WorldMapMarkerRenderer(RectTransform layer, IReadOnlyList<MapMarker> source = null) : base(layer, source)
    {
        _layer = layer;
    }

    public bool IsShown(Category category) => !_hidden.Contains(category);

    public void Toggle(Category category)
    {
        if (!_hidden.Remove(category))
        {
            _hidden.Add(category);
        }
    }

    public void Render(Vector3 player, Vector2 centre, float pixels, float zoom)
    {
        using var sample = _profile.Auto();
        _centre = centre;
        _pixels = pixels;
        _zoom = zoom;
        _clusters.Clear();
        _bounds = _layer.rect;
        _targets.Clear();
        _legend.Clear();
        Draw(player);
    }

    protected override Sprite IconFor(MapMarker marker) => marker.WorldMapIcon;

    protected override bool TryProject(MapMarker marker, out Vector2 position, out float rotation, out float size)
    {
        position = default;
        rotation = size = 0f;
        if (!marker.ShowOnWorldMap || !marker.WorldMapIcon)
        {
            return false;
        }

        // AI: Keep off-screen and filtered categories available for navigation.
        _legend.TryAdd(marker.Category, marker.WorldMapIcon);
        if (!IsShown(marker.Category))
        {
            return false;
        }

        Pose pose = PoseFor(marker);
        size = Mathf.Clamp(marker.SizeAt(_zoom), 12f, 96f);
        if (!Project(pose.position, _centre, _pixels, _bounds, size, out position))
        {
            return false;
        }

        if (_zoom <= 3f && marker.CanCluster)
        {
            int index = _clusters.Index(marker.Category, marker.Priority, pose.position, _pixels, _targets.Count);
            if (index < _targets.Count)
            {
                Target first = _targets[index];
                _targets[index] = new Target(first.Marker, first.Position, first.Radius * 2, first.Count + 1);
                return false;
            }
        }

        rotation = marker.RotationOffset - (marker.ShowOrientation ? pose.rotation.eulerAngles.y : 0f);
        _targets.Add(new Target(marker, position, size));
        return true;
    }

    internal static bool Project(Vector3 world, Vector2 centre, float pixels, Rect view, float size, out Vector2 point)
    {
        point = (new Vector2(world.x, world.z) - centre) * pixels;
        return view.Overlaps(new Rect(point - Vector2.one * (size * .5f), Vector2.one * size));
    }

    internal static Vector2 Unproject(Vector2 point, Vector2 centre, float pixels) => centre + point / pixels;

    public Target HitTest(Vector2 point, MapMarker.MarkerCategory? category = null)
    {
        for (int i = _targets.Count - 1; i >= 0; i--)
        {
            Target target = _targets[i];
            if (!target.Marker || (category.HasValue && target.Marker.Category != category.Value))
            {
                continue;
            }
            float radius = Mathf.Max(12f, target.Radius);
            if ((target.Position - point).sqrMagnitude <= radius * radius)
            {
                return target;
            }
        }
        return default;
    }
}
