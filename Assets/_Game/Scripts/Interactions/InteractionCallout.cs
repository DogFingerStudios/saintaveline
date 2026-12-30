// AI: Position prompts and command lists beside a projected target with a shared marker and leader line.
using UnityEngine;

internal sealed class InteractionCallout
{
    private const float _gap = 54f;
    private readonly RectTransform _panel;
    private readonly RectTransform _parent;
    private readonly RectTransform _diamond;
    private readonly RectTransform _line;
    private readonly RectTransform _map;
    private Vector2? _screenPoint;

    public InteractionCallout(RectTransform panel)
    {
        _panel = panel;
        _parent = (RectTransform)panel.parent;
        _map = GameObject.Find("MiniMapMask")?.GetComponent<RectTransform>();
        _diamond = HudPanelStyle.Image("Focus diamond", panel, HudPanelStyle.Mint).rectTransform;
        _diamond.sizeDelta = Vector2.one * 13f;
        _diamond.localRotation = Quaternion.Euler(0f, 0f, 45f);
        _line = HudPanelStyle.Image("Focus line", panel, HudPanelStyle.Mint).rectTransform;
        _line.pivot = new Vector2(0f, .5f);
        _diamond.gameObject.SetActive(false);
        _line.gameObject.SetActive(false);
    }

    public void SetPoint(Vector2? screenPoint)
    {
        // AI: Store a normalized screen position so the frozen menu can survive a window resize.
        _screenPoint = screenPoint.HasValue
            ? new Vector2(screenPoint.Value.x / Screen.width, screenPoint.Value.y / Screen.height)
            : (Vector2?)null;
        _diamond.gameObject.SetActive(screenPoint.HasValue);
        _line.gameObject.SetActive(screenPoint.HasValue);
    }

    private Rect MapBounds()
    {
        if (!_map || !_map.gameObject.activeInHierarchy)
        {
            return default;
        }

        var min = _parent.InverseTransformPoint(_map.TransformPoint(_map.rect.min));
        var max = _parent.InverseTransformPoint(_map.TransformPoint(_map.rect.max));
        return Rect.MinMaxRect(min.x - 24f, min.y - 24f, max.x + 24f, max.y + 24f);
    }

    internal static Rect PanelBounds(Rect safe)
    {
        // AI: Leave the top HUD strip clear even when the command list needs scrolling.
        safe.yMax -= Mathf.Min(56f, safe.height * .2f);
        return safe;
    }

    public Vector2 Available(RectTransform panel)
    {
        var safe = HudPanelStyle.SafeBounds(_parent);
        if (!_screenPoint.HasValue)
        {
            return safe.size;
        }

        var point = LocalPoint(safe);
        float room = Mathf.Max(safe.xMax - point.x, point.x - safe.xMin) - _gap;
        return new Vector2(Mathf.Min(safe.width, Mathf.Max(190f, room)), PanelBounds(safe).height);
    }

    private Vector2 LocalPoint(Rect safe)
    {
        var pixel = Vector2.Scale(_screenPoint.Value, new Vector2(Screen.width, Screen.height));
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_parent, pixel, null, out var point);
        return new Vector2(Mathf.Clamp(point.x, safe.xMin, safe.xMax), Mathf.Clamp(point.y, safe.yMin, safe.yMax));
    }

    internal static Rect Position(Rect safe, Rect map, Vector2 point, Vector2 size)
    {
        float right = point.x + _gap;
        float left = point.x - _gap - size.x;
        float y = Mathf.Clamp(point.y - size.y * .5f, safe.yMin, safe.yMax - size.y);
        var box = new Rect(right, y, size.x, size.y);
        bool blocked = map.width > 0f && box.Overlaps(map);
        if (left >= safe.xMin && (box.xMax > safe.xMax || blocked))
        {
            box.x = left;
        }

        box.x = Mathf.Clamp(box.x, safe.xMin, safe.xMax - size.x);
        // AI: A target over the minimap can overlap it on either side.
        if (map.width > 0f && box.Overlaps(map))
        {
            if (map.yMax + size.y <= safe.yMax)
            {
                box.y = map.yMax;
            }
            else if (map.xMin - size.x >= safe.xMin)
            {
                box.x = map.xMin - size.x;
            }
        }
        return box;
    }

    public void Place()
    {
        if (!_screenPoint.HasValue)
        {
            HudPanelStyle.Place(_panel, new Vector2(.5f, 0f));
            return;
        }

        var safe = HudPanelStyle.SafeBounds(_parent);
        var point = LocalPoint(safe);
        var box = Position(PanelBounds(safe), MapBounds(), point, _panel.rect.size);
        _panel.anchorMin = _panel.anchorMax = _panel.pivot = new Vector2(.5f, .5f);
        _panel.anchoredPosition = box.center - _parent.rect.center;
        var end = new Vector2(box.center.x > point.x ? box.xMin : box.xMax,
            Mathf.Clamp(point.y, box.yMin + 10f, box.yMax - 10f));
        var delta = end - point;
        _diamond.anchoredPosition = point - box.center;
        _line.anchoredPosition = _diamond.anchoredPosition;
        _line.sizeDelta = new Vector2(Mathf.Max(0f, delta.magnitude - 5f), 3f);
        _line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
    }
}
