// AI: Share ordered marker rendering and reuse UI images across frames and map views.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

internal abstract class MapMarkerRenderer
{
    private readonly List<Image> _pool = new();
    private readonly RectTransform _parent;
    private int _visibleCount;

    protected MapMarkerRenderer(RectTransform parent)
    {
        _parent = parent;
    }

    protected abstract bool TryProject(MapMarker marker, out Vector2 position, out float rotation, out float size);

    protected virtual Sprite IconFor(MapMarker marker) => marker.MinimapIcon;

    protected void Draw(Vector3 player)
    {
        int count = 0;
        var markers = MapMarkerRegistry.Markers;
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
                _pool.Add(icon);
            }

            Image image = _pool[count++];
            image.sprite = IconFor(marker);
            image.color = marker.ColorAt(Time.time);
            var rect = image.rectTransform;
            rect.sizeDelta = Vector2.one * size;
            rect.anchoredPosition = position;
            rect.localRotation = Quaternion.Euler(0f, 0f, rotation);
            image.enabled = true;
        }
        HideFrom(count);
    }

    private void HideFrom(int count)
    {
        for (int i = count; i < _visibleCount; i++)
        {
            _pool[i].enabled = false;
        }
        _visibleCount = count;
    }

    public virtual void Hide() => HideFrom(0);

    public virtual void Dispose()
    {
        foreach (var image in _pool)
        {
            if (image)
            {
                Object.Destroy(image.gameObject);
            }
        }
        _pool.Clear();
        _visibleCount = 0;
    }
}
