// AI: Build the chart legend, pooled labels and hover or pinned marker details using Codex styling.
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Category = MapMarker.MarkerCategory;

public partial class CodexOverlayController
{
    private static readonly Unity.Profiling.ProfilerMarker _markerUI = new("Map.ChartUI");
    private readonly Dictionary<int, string> _counts = new();

    private string Caption(WorldMapMarkerRenderer.Target target)
    {
        if (target.Count <= 1)
        {
            return target.Marker.DisplayName;
        }
        if (!_counts.TryGetValue(target.Count, out var caption))
        {
            caption = "×" + target.Count;
            _counts.Add(target.Count, caption);
        }
        return caption;
    }

    private sealed class FilterRow
    {
        public int Index = -1;
        public Category Category;
        public RectTransform Root;
        public Image Icon;
        public TMP_Text Caption;
    }

    private readonly List<FilterRow> _filters = new();
    private readonly List<TMP_Text> _labels = new();
    private WorldMapMarkerRenderer _markers;
    private RectTransform _labelLayer, _tooltip, _selection;
    private TMP_Text _title, _description;
    private MapMarker _selected;
    private bool _pressed, _click;

    private void ResetPointer()
    {
        _pressed = _click = _dragging = false;
        _selected = null;
    }

    private bool OverControls(Vector2 mouse)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(_navigation, mouse)
            || RectTransformUtility.RectangleContainsScreenPoint(_tools, mouse)
            || RectTransformUtility.RectangleContainsScreenPoint(_close, mouse)
            || (_legend.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(_legend, mouse));
    }

    private RectTransform MarkerLayer(string caption)
    {
        var obj = new GameObject(caption, typeof(RectTransform));
        obj.layer = _view.gameObject.layer;
        var rect = (RectTransform)obj.transform;
        rect.SetParent(_view, false);
        Stretch(rect, 0, 0, 0, 0);
        return rect;
    }

    private void BuildMarkerLayers()
    {
        _labelLayer = MarkerLayer("Labels");
        _markers = new WorldMapMarkerRenderer(MarkerLayer("Markers"));
        _selection = Symbol(_view, ChartMark.Shape.Diamond, _amber);
        _tooltip = Rounded(_view, "Marker details");
        _title = Label(_tooltip, "", 21);
        _title.richText = false;
        _title.color = _mint;
        _title.alignment = TextAlignmentOptions.Left;
        _title.overflowMode = TextOverflowModes.Ellipsis;
        Place(_title.rectTransform, .5f, 1, 0, -23, 270, 30);
        _description = Label(_tooltip, "", 17);
        _description.alignment = TextAlignmentOptions.TopLeft;
        _description.textWrappingMode = TextWrappingModes.Normal;
        _description.overflowMode = TextOverflowModes.Ellipsis;
        Stretch(_description.rectTransform, 15, 10, 15, 43);
    }

    private void BuildCategoryFilters()
    {
        _legend.pivot = Vector2.zero;
        _legend.anchorMin = _legend.anchorMax = Vector2.zero;
        _legend.anchoredPosition = new Vector2(42, 105);
        foreach (Category category in System.Enum.GetValues(typeof(Category)))
        {
            var row = Box(_legend, category.ToString(), Color.clear);
            var icon = GraphicFor<Image>(row, "Symbol");
            icon.preserveAspect = true;
            Place(icon.rectTransform, 0, .5f, 27, 0, 26, 26);
            var caption = Label(row, category.ToString(), 20);
            caption.alignment = TextAlignmentOptions.Left;
            Place(caption.rectTransform, 0, .5f, 122, 0, 142, 30);
            Bind(row, () => _markers.Toggle(category));
            _filters.Add(new FilterRow { Category = category, Root = row, Icon = icon, Caption = caption });
        }
    }

    private void RefreshFilters()
    {
        int count = 0;
        foreach (var row in _filters)
        {
            bool present = _markers.Legend.TryGetValue(row.Category, out var sprite);
            row.Root.gameObject.SetActive(present);
            if (!present)
            {
                continue;
            }

            if (row.Index != count)
            {
                row.Index = count;
                Place(row.Root, .5f, 1, 0, -28 - 38 * count, 200, 38);
            }
            count++;
            row.Icon.sprite = sprite;
            row.Caption.color = row.Icon.color = _markers.IsShown(row.Category)
                ? _ivory : new Color32(154, 173, 171, 140);
        }
        var size = new Vector2(216, 18 + count * 38);
        if (_legend.sizeDelta != size)
        {
            _legend.sizeDelta = size;
        }
        _legend.gameObject.SetActive(count > 0);
    }

    private void RefreshMarkerUI()
    {
        using var sample = _markerUI.Auto();
        RefreshFilters();
        Vector2 mouse = Input.mousePosition;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_view, mouse, null, out var point);
        var hover = !EditingWaypoint && !_dragging && _view.rect.Contains(point) && !OverControls(mouse)
            ? _markers.HitTest(point) : default;
        if (_click)
        {
            if (hover.Count > 1)
            {
                _centre = WorldMapMarkerRenderer.Unproject(hover.Position, _centre, ViewLength / _span);
                _span = Mathf.Max(250, _atlas.world.size * .69f / 4);
                _selected = null;
            }
            else
            {
                _selected = hover.Marker == _selected ? null : hover.Marker;
            }
            _click = false;
        }

        int count = 0;
        WorldMapMarkerRenderer.Target pinned = default;
        var targets = _markers.Targets;
        for (int i = 0; i < targets.Count; i++)
        {
            var target = targets[i];
            if (target.Count == 1 && target.Marker == _selected)
            {
                pinned = target;
            }
            if (target.Count > 1 || target.Marker.ShowLabel)
            {
                DrawLabel(count++, target);
            }
        }
        for (int i = count; i < _labels.Count; i++)
        {
            _labels[i].enabled = false;
        }

        _selected = pinned.Marker;
        _selection.gameObject.SetActive(_selected != null);
        if (_selected)
        {
            _selection.anchoredPosition = pinned.Position;
            _selection.sizeDelta = Vector2.one * (pinned.Radius * 2 + 20);
        }
        ShowDetails(hover.Marker ? hover : pinned);
    }

    private void DrawLabel(int index, WorldMapMarkerRenderer.Target target)
    {
        if (index == _labels.Count)
        {
            var label = Label(_labelLayer, "", 17);
            label.richText = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.rectTransform.sizeDelta = new Vector2(190, 26);
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = _ink;
            _labels.Add(label);
        }
        TMP_Text text = _labels[index];
        text.enabled = true;
        text.text = Caption(target);
        var point = target.Position + Vector2.down * (target.Radius + 14);
        if (text.rectTransform.anchoredPosition != point)
        {
            text.rectTransform.anchoredPosition = point;
        }
    }

    private void ShowDetails(WorldMapMarkerRenderer.Target target)
    {
        _tooltip.gameObject.SetActive(target.Marker != null);
        if (!target.Marker)
        {
            return;
        }

        _title.text = Caption(target);
        _description.text = target.Count > 1 ? "Click to zoom in" : target.Marker.Description ?? string.Empty;
        bool hasDescription = !string.IsNullOrWhiteSpace(_description.text);
        _description.enabled = hasDescription;
        float height = hasDescription ? Mathf.Min(210, 54 + _description.preferredHeight) : 48;
        _tooltip.sizeDelta = new Vector2(300, height);
        Rect bounds = _view.rect;
        float offset = target.Radius + 166;
        float x = target.Position.x + offset;
        if (x + 150 > bounds.xMax)
        {
            x = target.Position.x - offset;
        }
        _tooltip.anchoredPosition = new Vector2(Mathf.Clamp(x, bounds.xMin + 154, bounds.xMax - 154),
            Mathf.Clamp(target.Position.y, bounds.yMin + height / 2 + 4, bounds.yMax - height / 2 - 4));
    }
}
