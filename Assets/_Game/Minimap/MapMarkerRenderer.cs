// AI: Share ordered marker rendering and reuse UI images across frames and map views.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

internal abstract class MapMarkerRenderer
{
    private sealed class Slot
    {
        public Image Icon;
        private float _size = -1;
        private Vector2 _position;
        private float _angle;

        public void Place(Vector2 point, float angle, float size)
        {
            var rect = Icon.rectTransform;
            if (_size != size)
            {
                rect.sizeDelta = Vector2.one * size;
                _size = size;
            }
            if (!_position.Equals(point))
            {
                rect.anchoredPosition = point;
                _position = point;
            }
            if (_angle != angle)
            {
                rect.localRotation = Quaternion.Euler(0f, 0f, angle);
                _angle = angle;
            }
        }
    }

    private Vector3 _player;
    private double _now;
    protected Pose PoseFor(MapMarker marker) => marker.DisplayPose(_player, _now);
    private readonly IReadOnlyList<MapMarker> _source;
    private readonly List<Slot> _pool = new();
    private readonly RectTransform _parent;
    private int _visibleCount;

    protected MapMarkerRenderer(RectTransform parent, IReadOnlyList<MapMarker> source)
    {
        _parent = parent;
        _source = source ?? MapMarkerRegistry.Markers;
    }

    protected abstract bool TryProject(MapMarker marker, out Vector2 position, out float rotation, out float size);

    protected virtual Sprite IconFor(MapMarker marker) => marker.MinimapIcon;

    protected void Draw(Vector3 player)
    {
        int count = 0;
        _player = player;
        _now = Time.unscaledTimeAsDouble;
        float time = Time.time;
        var markers = _source;
        for (int i = 0; i < markers.Count; i++)
        {
            MapMarker marker = markers[i];
            if (!marker.IsVisible || !marker.AllowsLocation(player) ||
                !TryProject(marker, out var position, out float rotation, out float size))
            {
                continue;
            }

            if (count == _pool.Count)
            {
                var obj = new GameObject("Map icon", typeof(RectTransform), typeof(Image));
                obj.layer = _parent.gameObject.layer;
                obj.transform.SetParent(_parent, false);
                var icon = obj.GetComponent<Image>();
                icon.raycastTarget = false;
                icon.preserveAspect = true;
                var fresh = new Slot
                {
                    Icon = icon
                };
                _pool.Add(fresh);
            }

            var slot = _pool[count++];
            Image image = slot.Icon;
            image.sprite = IconFor(marker);
            image.color = marker.ColorAt(time);
            slot.Place(position, rotation, size);
            image.enabled = true;
        }
        HideFrom(count);
    }

    private void HideFrom(int count)
    {
        for (int i = count; i < _visibleCount; i++)
        {
            _pool[i].Icon.enabled = false;
        }
        _visibleCount = count;
    }

    public virtual void Hide() => HideFrom(0);

    public virtual void Dispose()
    {
        foreach (var image in _pool)
        {
            if (image.Icon)
            {
                Object.Destroy(image.Icon.gameObject);
            }
        }
        _pool.Clear();
        _visibleCount = 0;
    }
}
