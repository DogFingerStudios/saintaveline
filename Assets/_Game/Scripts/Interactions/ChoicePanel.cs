// AI: Present pooled HUD choices with a shared highlight, scrolling and one confirmation path.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("PlayModeTests")]

internal sealed class ChoicePanel
{
    private sealed class Row
    {
        public readonly Button Button;
        public readonly TextMeshProUGUI Label;
        public RectTransform Rect => (RectTransform)Button.transform;

        public Row(GameObject prefab, Transform parent, Action click)
        {
            Button = UnityEngine.Object.Instantiate(prefab, parent).GetComponent<Button>();
            Label = Button.GetComponentInChildren<TextMeshProUGUI>();
            HudPanelStyle.Label(Label, 25f, HudPanelStyle.Ivory);
            Label.richText = false;
            Button.onClick.AddListener(click.Invoke);
        }

        public void Paint(bool selected)
        {
            Button.image.color = selected ? HudPanelStyle.Mint : Color.clear;
            Label.color = selected ? HudPanelStyle.Ink :
                Button.interactable ? HudPanelStyle.Ivory : HudPanelStyle.Muted;
        }
    }

    private readonly RectTransform _panel;
    private readonly RectTransform _viewport;
    private readonly RectTransform _content;
    private readonly ScrollRect _scroll;
    private readonly TextMeshProUGUI _title;
    private readonly RectTransform _divider;
    private readonly GameObject _prefab;
    private readonly List<Row> _rows = new();
    private readonly ChoiceSelection _selection = new();
    private readonly Func<RectTransform, Vector2> _place;
    private readonly Action _afterLayout;
    private readonly float _maxWidth;
    private readonly float _minWidth;
    private Vector2 _available;
    private Vector3 _pointer;
    private Func<int, bool> _enabled;
    private int _count;

    public ChoicePanel(GameObject panel, GameObject prefab, Func<RectTransform, Vector2> place, float maxWidth, float minWidth = 300f, Action afterLayout = null)
    {
        _panel = (RectTransform)panel.transform;
        _prefab = prefab;
        _place = place;
        _afterLayout = afterLayout;
        _maxWidth = maxWidth;
        _minWidth = minWidth;
        HudPanelStyle.Decorate(panel.GetComponent<Image>());
        _title = panel.transform.Find("Title")?.GetComponent<TextMeshProUGUI>();
        if (_title != null)
        {
            HudPanelStyle.Label(_title, 29f, HudPanelStyle.Mint);
            _title.richText = false;
            _title.overflowMode = TextOverflowModes.Ellipsis;
            _divider = HudPanelStyle.Image("Divider", _panel, HudPanelStyle.Border).rectTransform;
        }
        var viewport = HudPanelStyle.Image("Choices", _panel, Color.clear);
        viewport.raycastTarget = true;
        _viewport = viewport.rectTransform;
        viewport.gameObject.AddComponent<RectMask2D>();
        _content = new GameObject("Rows", typeof(RectTransform)).GetComponent<RectTransform>();
        _content.SetParent(_viewport, false);
        _content.gameObject.layer = panel.layer;
        _scroll = viewport.gameObject.AddComponent<ScrollRect>();
        _scroll.viewport = _viewport;
        _scroll.content = _content;
        _scroll.horizontal = false;
        _scroll.inertia = false;
        _scroll.movementType = ScrollRect.MovementType.Clamped;
        _scroll.scrollSensitivity = 45f;
    }

    public void Show(string title, int count, Func<int, string> label, Func<int, bool> enabled, Action<int> confirm)
    {
        _count = count;
        _enabled = enabled;
        _pointer = Input.mousePosition;
        if (_title != null)
        {
            _title.text = title.ToUpperInvariant();
        }
        while (_rows.Count < count)
        {
            int index = _rows.Count;
            _rows.Add(new Row(_prefab, _content, () => _selection.Confirm(index, Time.frameCount)));
        }

        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            row.Button.gameObject.SetActive(i < count);
            if (i < count)
            {
                row.Label.text = label(i);
                row.Button.interactable = enabled(i);
            }
        }

        _panel.gameObject.SetActive(true);
        _selection.Bind(count, enabled, confirm, Time.frameCount);
        Layout(_place(_panel));
    }

    public void Hide()
    {
        _enabled = null;
        _count = 0;
        _selection.Bind(0, null);
        _panel.gameObject.SetActive(false);
    }

    private bool IsEnabled(int index) => _rows[index].Button.interactable;

    private static void Position(RectTransform rect, float left, float top, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(left, -top);
        rect.sizeDelta = new Vector2(width, height);
    }

    private void Layout(Vector2 available)
    {
        _available = available;
        float desired = Mathf.Max(_minWidth, _title != null ? _title.GetPreferredValues(_title.text).x + 48f : 0f);
        for (int i = 0; i < _count; i++)
        {
            var label = _rows[i].Label;
            desired = Mathf.Max(desired, label.GetPreferredValues(label.text).x + 56f);
        }

        float width = Mathf.Min(desired, Mathf.Min(_maxWidth, available.x));
        float header = 0f;
        if (_title != null)
        {
            header = Mathf.Min(available.y * .4f,
                _title.GetPreferredValues(_title.text, Mathf.Max(1f, width - 44f), Mathf.Infinity).y + 20f);
            Position(_title.rectTransform, 22f, 0f, width - 44f, header);
            Position(_divider, 16f, header, width - 30f, 2f);
        }
        float height = 0f;
        for (int i = 0; i < _count; i++)
        {
            var row = _rows[i];
            float line = row.Label.GetPreferredValues(row.Label.text, Mathf.Max(1f, width - 52f), Mathf.Infinity).y;
            float size = Mathf.Max(46f, Mathf.Ceil(line) + 12f);
            Position(row.Rect, 0f, height, width - 24f, size);
            height += size;
        }

        float visible = Mathf.Clamp(height, 0f, Mathf.Max(0f, available.y - header - 20f));
        _panel.sizeDelta = new Vector2(width, header + visible + 20f);
        Position(_viewport, 14f, header + 10f, width - 24f, visible);
        Position(_content, 0f, 0f, width - 24f, height);
        _afterLayout?.Invoke();
        Paint(true);
    }

    private void Paint(bool reveal)
    {
        for (int i = 0; i < _count; i++)
        {
            _rows[i].Paint(i == _selection.Index);
        }

        if (reveal && _selection.Index >= 0)
        {
            var rect = _rows[_selection.Index].Rect;
            float top = -rect.anchoredPosition.y;
            _content.anchoredPosition = Vector2.up * RevealOffset(_content.anchoredPosition.y,
                top, rect.rect.height, _viewport.rect.height);
        }
    }

    internal static float RevealOffset(float offset, float top, float height, float viewport)
    {
        float minimum = top - Mathf.Max(0f, viewport - height);
        return Mathf.Clamp(offset, Mathf.Max(0f, minimum), top);
    }

    internal void Navigate(int direction)
    {
        Cursor.visible = false;
        _selection.Move(direction);
        Paint(true);
    }

    internal void Submit()
    {
        _selection.Confirm(_selection.Index, Time.frameCount);
    }

    internal static bool ConfirmPressed => Input.GetKeyDown(KeyCode.Return) ||
        Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);

    public void ProcessInput()
    {
        var available = _place(_panel);
        if (available != _available)
        {
            Layout(available);
        }

        bool changed = false;
        for (int i = 0; i < _count; i++)
        {
            bool enabled = _enabled(i);
            if (enabled != IsEnabled(i))
            {
                _rows[i].Button.interactable = enabled;
                changed = true;
            }
        }

        int previous = _selection.Index;
        if (changed)
        {
            if (!_selection.Select(_selection.Index))
            {
                _selection.Move(1);
            }
            Paint(true);
        }

        var pointer = Input.mousePosition;
        bool moved = (pointer - _pointer).sqrMagnitude >= 1f;
        _pointer = pointer;
        bool up = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
        bool down = Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
        if (up || down)
        {
            Navigate(up ? -1 : 1);
        }
        else if (ConfirmPressed && previous == _selection.Index)
        {
            Submit();
        }
        else if (moved || Input.GetMouseButtonDown(0) || Input.mouseScrollDelta.y != 0f)
        {
            Cursor.visible = true;
            if (!RectTransformUtility.RectangleContainsScreenPoint(_viewport, pointer))
            {
                return;
            }

            for (int i = 0; i < _count; i++)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(_rows[i].Rect, pointer) && _selection.Select(i))
                {
                    Paint(false);
                    break;
                }
            }
        }
    }
}
