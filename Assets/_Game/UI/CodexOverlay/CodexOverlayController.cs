// AI: Control the codex and map overlay.
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class CodexOverlayController : MonoBehaviour
{
    [System.Serializable]
    private class Layer
    {
        public float minX = 0, minZ = 0, size = 0;
        public Vector2 Origin => new Vector2(minX, minZ);
    }

    [System.Serializable]
    private class Atlas
    {
        public Layer world = new Layer();
        public Layer harbour = new Layer();
    }

    public static CodexOverlayController Instance { get; private set; }
    [FormerlySerializedAs("CodexOverlayCanvas")]
    [SerializeField] private Canvas _canvas;
    [SerializeField] private Texture2D _world;
    [SerializeField] private Texture2D _harbour;
    [SerializeField] private TextAsset _definition;
    [SerializeField] private Sprite _rounded;
    [SerializeField] private TMP_FontAsset _font;
    [SerializeField] private TMP_FontAsset _sans;

    private static readonly Color _ink = new Color32(3, 24, 28, 245);
    private static readonly Color _ivory = new Color32(252, 242, 217, 255);
    private static readonly Color _amber = new Color32(255, 203, 58, 255);
    private static readonly Color _mint = new Color32(165, 255, 243, 255);
    private readonly TMP_Text[] _tabs = new TMP_Text[3];
    private readonly TMP_Text[] _ticks = new TMP_Text[4];
    private readonly List<RectTransform> _objectives = new List<RectTransform>();
    private Atlas _atlas;
    private CharacterEntity _player;
    private UIManagerState _previous;
    private RectTransform _root, _view, _heading, _scale, _hints;
    private RectTransform _navigation, _tools, _close, _highlight, _legend;
    private RawImage _terrain, _detail;
    private float _lastDistance;
    private Vector2 _centre, _lastPointer;
    private float _span;
    private bool _dragging;
    public bool IsActive => _canvas.enabled;

    private void Awake()
    {
        using var startup = SaintAveline.Shared.StartupProfile.Measure("CodexOverlayController.Awake");
        Instance = this;
        _canvas.enabled = false;
        _canvas.sortingOrder = 100;
        _atlas = JsonUtility.FromJson<Atlas>(_definition.text);
        InputManager.Instance.RegisterInputHandler(InputState.CodexDlg, ProcessInput);
    }

    public void OpenCodexOverlay(CharacterEntity entity)
    {
        if (IsActive)
        {
            return;
        }

        _player = entity;
        _previous = UIManager.Instance.SetState(false, CursorLockMode.None, true);
        if (_root == null)
        {
            BuildDialog();
        }
        _root.gameObject.SetActive(true);
        _canvas.enabled = true;
        // AI: Frame the island and outlying rocks, excluding the bake's excess northern ocean.
        _centre = _atlas.world.Origin + new Vector2(0.525f, 0.435f) * _atlas.world.size;
        _span = _atlas.world.size * 0.69f;
        SelectTab(1);
        Canvas.ForceUpdateCanvases();
        RefreshMap();
    }

    private void Close()
    {
        if (!IsActive)
        {
            return;
        }
        _dragging = false;
        EventSystem.current.SetSelectedGameObject(null);
        _root.gameObject.SetActive(false);
        _canvas.enabled = false;
        _previous.Dispose();
        InputManager.Instance.SetInputState(InputState.Gameplay);
    }

    private void SelectTab(int index)
    {
        _dragging = false;
        for (int i = 0; i < _tabs.Length; i++)
        {
            bool active = i == index;
            _tabs[i].color = active ? _mint : _ivory;
        }
        _highlight.anchorMin = new Vector2(index / 3f, 0);
        _highlight.anchorMax = new Vector2((index + 1) / 3f, 1);
        _view.gameObject.SetActive(index == 1);
        _hints.gameObject.SetActive(index == 1);
    }

    private static Vector2 Position(Transform target)
    {
        return new Vector2(target.position.x, target.position.z);
    }

    private float ViewLength => Mathf.Min(_view.rect.width, _view.rect.height);

    private void ProcessInput()
    {
        if (Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
            return;
        }
        if (!_view.gameObject.activeSelf || ViewLength <= 0)
        {
            return;
        }

        Vector2 mouse = Input.mousePosition;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_view, mouse, null, out var point);
        bool inside = _view.rect.Contains(point);
        bool overControls = RectTransformUtility.RectangleContainsScreenPoint(_navigation, mouse)
            || RectTransformUtility.RectangleContainsScreenPoint(_tools, mouse)
            || RectTransformUtility.RectangleContainsScreenPoint(_close, mouse)
            || RectTransformUtility.RectangleContainsScreenPoint(_legend, mouse);
        if (Input.GetMouseButtonDown(0))
        {
            _dragging = inside && !overControls;
            _lastPointer = point;
        }
        if (!Input.GetMouseButton(0))
        {
            _dragging = false;
        }
        if (_dragging)
        {
            _centre -= (point - _lastPointer) * (_span / ViewLength);
            _lastPointer = point;
        }

        float wheel = Input.mouseScrollDelta.y;
        if (inside && !overControls && wheel != 0)
        {
            Zoom(wheel, point);
        }
    }

    private void Zoom(float steps, Vector2 point)
    {
        float next = Mathf.Clamp(_span * Mathf.Pow(0.82f, steps), 250, _atlas.world.size);
        _centre += point * ((_span - next) / ViewLength);
        _span = next;
    }

    private void LateUpdate()
    {
        if (IsActive && _view.gameObject.activeSelf)
        {
            RefreshMap();
        }
    }

    internal RawImage BindMinimap(RawImage terrain)
    {
        terrain.texture = _world;
        terrain.raycastTarget = false;
        return Texture(terrain.transform, _harbour);
    }

    // AI: Both views use metres along X/Z. Clip the detail quad to avoid drawing the entire harbour at close zoom.
    internal void PositionMap(RawImage terrain, RawImage detail, Vector2 centre, Vector2 visible,
        float pixels, bool showDetail = true)
    {
        Vector2 origin = centre - visible * .5f;
        var world = _atlas.world;
        terrain.uvRect = new Rect((origin - world.Origin) / world.size, visible / world.size);

        var harbour = _atlas.harbour;
        Vector2 min = Vector2.Max(origin, harbour.Origin);
        Vector2 max = Vector2.Min(origin + visible, harbour.Origin + Vector2.one * harbour.size);
        detail.enabled = showDetail && max.x > min.x && max.y > min.y;
        if (detail.enabled)
        {
            detail.uvRect = new Rect((min - harbour.Origin) / harbour.size, (max - min) / harbour.size);
            detail.rectTransform.sizeDelta = (max - min) * pixels;
            detail.rectTransform.anchoredPosition = ((min + max) * .5f - centre) * pixels;
        }
    }

    private void RefreshMap()
    {
        var size = _view.rect.size;
        if (size.x <= 0 || size.y <= 0)
        {
            return;
        }
        float pixels = ViewLength / _span;
        Vector2 visible = size / pixels;
        var world = _atlas.world;
        _centre = Vector2.Max(world.Origin, Vector2.Min(world.Origin + Vector2.one * world.size, _centre));
        PositionMap(_terrain, _detail, _centre, visible, pixels, _span <= 2250);
        _heading.anchoredPosition = (Position(_player.transform) - _centre) * pixels;
        _heading.localRotation = Quaternion.Euler(0, 0, -_player.transform.eulerAngles.y);
        DrawObjectives(pixels);
        float metres = _span >= 7000 ? 2000 : _span >= 3500 ? 1000 : _span >= 1800 ? 500 :
            _span >= 800 ? 200 : _span >= 400 ? 100 : 50;
        _scale.sizeDelta = new Vector2(metres * pixels, 2);
        if (_lastDistance != metres)
        {
            _lastDistance = metres;
            for (int i = 0; i < _ticks.Length; i++)
            {
                float value = i == 3 ? metres : i * metres / 4;
                _ticks[i].text = (metres >= 1000 ? value / 1000 : value).ToString("0.##")
                    + (i == 3 ? metres >= 1000 ? " km" : " m" : "");
            }
        }
    }

    private void DrawObjectives(float pixels)
    {
        int count = 0;
        var tasks = MissionManager.Instance != null ? MissionManager.Instance.MapTasks : null;
        if (tasks != null)
        {
            for (int i = 0; i < tasks.Count; i++)
            {
                var task = tasks[i];
                if (task.State != TaskState.InProgress || task.MinimapIconObject == null)
                {
                    continue;
                }
                if (count == _objectives.Count)
                {
                    var marker = Symbol(_view, ChartMark.Shape.Diamond, _amber);
                    Place(marker, 0.5f, 0.5f, 0, 0, 32, 32);
                    marker.SetSiblingIndex(_heading.GetSiblingIndex());
                    _objectives.Add(marker);
                }
                var diamond = _objectives[count++];
                diamond.gameObject.SetActive(true);
                diamond.anchoredPosition = (Position(task.MinimapIconObject.transform) - _centre) * pixels;
            }
        }
        for (int i = count; i < _objectives.Count; i++)
        {
            _objectives[i].gameObject.SetActive(false);
        }
    }

    private void BuildDialog()
    {
        _root = Box(_canvas.transform, "Chart backdrop", new Color(0, 0.05f, 0.08f, 0.5f));
        _root.GetComponent<Image>().raycastTarget = true;
        Stretch(_root, 0, 0, 0, 0);
        var panel = Box(_root, "Saint Aveline", _ink);
        panel.anchorMin = new Vector2(0.023f, 0);
        panel.anchorMax = new Vector2(0.977f, 1);
        panel.sizeDelta = Vector2.zero;
        _view = Box(panel, "Nautical chart", _ink);
        Stretch(_view, 0, 0, 0, 0);
        _view.gameObject.AddComponent<RectMask2D>();
        _terrain = Texture(_view, _world);
        _terrain.color = new Color32(189, 255, 235, 255);
        Stretch(_terrain.rectTransform, 0, 0, 0, 0);
        _detail = Texture(_view, _harbour);
        _detail.color = _terrain.color;
        Stretch(Symbol(_view, ChartMark.Shape.Grid, _mint), 34, 24, 34, 34);
        _heading = Symbol(_view, ChartMark.Shape.Arrow, _ivory);
        Place(_heading, 0.5f, 0.5f, 0, 0, 28, 34);

        var compass = Symbol(_view, ChartMark.Shape.Compass, _ivory);
        Place(compass, 1, 1, -102, -155, 105, 105);
        Place(Symbol(compass, ChartMark.Shape.Arrow, _ivory), 0.5f, 1, 0, 14, 16, 18);
        var north = Label(compass, "N", 18);
        north.font = _font;
        Place(north.rectTransform, 0.5f, 1, 0, 34, 30, 24);
        BuildLegend();
        BuildControls();

        _navigation = Rounded(panel, "Sections");
        _navigation.anchorMin = new Vector2(0.34f, 1);
        _navigation.anchorMax = new Vector2(0.66f, 1);
        _navigation.sizeDelta = new Vector2(0, 56);
        _navigation.anchoredPosition = new Vector2(0, -34);
        _highlight = Symbol(_navigation, ChartMark.Shape.Glow, _mint);
        _highlight.sizeDelta = new Vector2(-4, 0);
        AddTab(0, "CODEX");
        AddTab(1, "MAP");
        AddTab(2, "INVENTORY");

        _close = Box(panel, "Close", Color.clear);
        Place(_close, 1, 0, -121, 60, 143, 56);
        Bind(_close, Close);
        var esc = Rounded(_close, "Escape", true);
        Place(esc, 0, 0.5f, 37, 0, 55, 32);
        Stretch(Label(esc, "Esc", 20).rectTransform, 0, 0, 0, 0);
        Place(Label(_close, "Close", 21).rectTransform, 0, 0.5f, 107, 0, 70, 36);
    }

    private void BuildLegend()
    {
        _legend = Rounded(_view, "Legend");
        Place(_legend, 0, 0, 150, 176, 216, 118);
        Place(Symbol(_legend, ChartMark.Shape.Arrow, _ivory), 0, 0.5f, 37, 25, 24, 29);
        Place(Symbol(_legend, ChartMark.Shape.Diamond, _amber), 0, 0.5f, 37, -25, 33, 33);
        for (int i = 0; i < 2; i++)
        {
            var caption = Label(_legend, i == 0 ? "Player" : "Objective", 24);
            caption.characterSpacing = 5;
            caption.alignment = TextAlignmentOptions.Left;
            Place(caption.rectTransform, 0, 0.5f, 137, 25 - 50 * i, 142, 42);
        }

        _scale = Box(_view, "Metric scale", _ivory);
        Place(_scale, 0, 0, 57, 60, 240, 2);
        _scale.pivot = new Vector2(0, 0.5f);
        for (int i = 0; i < _ticks.Length; i++)
        {
            float x = i == 3 ? 1 : i * 0.25f;
            Place(Box(_scale, "Tick", _ivory), x, 0.5f, 0, 4, 2, 13);
            _ticks[i] = Label(_scale, "", 17);
            Place(_ticks[i].rectTransform, x, 0.5f, 0, -18, 68, 26);
        }
    }

    private void BuildControls()
    {
        _tools = Box(_view, "Map controls", Color.clear);
        Place(_tools, 1, 0, -87, 237, 64, 208);
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            var control = Rounded(_tools, i == 0 ? "Zoom in" : i == 1 ? "Zoom out" : "Centre on player");
            Place(control, 0.5f, 0.5f, 0, 73 - 73 * i, 62, 62);
            if (i == 2)
            {
                Place(Symbol(control, ChartMark.Shape.Target, _ivory), 0.5f, 0.5f, 0, 0, 35, 35);
                Bind(control, () => _centre = Position(_player.transform));
            }
            else
            {
                Place(Box(control, "Horizontal", _ivory), 0.5f, 0.5f, 0, 0, 26, 4);
                if (i == 0)
                {
                    Place(Box(control, "Vertical", _ivory), 0.5f, 0.5f, 0, 0, 4, 26);
                }
                Bind(control, () => Zoom(index == 0 ? 1 : -1, Vector2.zero));
            }
        }

        _hints = Box(_view, "Navigation hints", Color.clear);
        Place(_hints, 1, 0, -409, 60, 430, 48);
        for (int i = 0; i < 2; i++)
        {
            float x = i * 204;
            Place(Symbol(_hints, i == 0 ? ChartMark.Shape.Drag : ChartMark.Shape.Wheel, _ivory),
                0, 0.5f, x + 22, 0, 22, 31);
            Place(Label(_hints, i == 0 ? "Drag to pan" : "Scroll to zoom", 21).rectTransform,
                0, 0.5f, x + 116, 0, 161, 36);
            Place(Box(_hints, "Separator", _ivory * 0.65f), 0, 0.5f, x + 207, 0, 1, 26);
        }
    }

    private void AddTab(int index, string caption)
    {
        var rect = Box(_navigation, caption, Color.clear);
        rect.anchorMin = new Vector2(index / 3f, 0);
        rect.anchorMax = new Vector2((index + 1) / 3f, 1);
        rect.sizeDelta = Vector2.zero;
        if (index > 0)
        {
            Place(Box(rect, "Separator", _ivory * 0.55f), 0, 0.5f, 0, 0, 1, 28);
        }
        var text = Label(rect, caption, 21);
        text.font = _font;
        text.characterSpacing = 6;
        text.enableAutoSizing = true;
        text.fontSizeMin = 13;
        text.fontSizeMax = 21;
        Stretch(text.rectTransform, 8, 0, 8, 0);
        _tabs[index] = text;
        Bind(rect, () => SelectTab(index));
    }

    private static void Bind(RectTransform rect, UnityEngine.Events.UnityAction click)
    {
        var image = rect.GetComponent<Image>();
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(click);
    }

    private RectTransform Rounded(Transform parent, string caption, bool key = false)
    {
        var border = Box(parent, caption, key ? _ivory : new Color32(49, 79, 80, 245));
        var face = Box(border, "Face", _ink);
        Stretch(face, 2, 2, 2, 2);
        foreach (var image in border.GetComponentsInChildren<Image>())
        {
            image.sprite = _rounded;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = key ? 1 : 0.42f;
        }
        return border;
    }

    private static RectTransform Symbol(Transform parent, ChartMark.Shape shape, Color color)
    {
        var mark = GraphicFor<ChartMark>(parent, shape.ToString());
        mark.Kind = shape;
        mark.color = color;
        return mark.rectTransform;
    }

    private static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static void Place(RectTransform rect, float u, float v, float x, float y, float w, float h)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(u, v);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
    }

    private static T GraphicFor<T>(Transform parent, string label) where T : Graphic
    {
        var obj = new GameObject(label, typeof(RectTransform), typeof(T));
        obj.layer = parent.gameObject.layer;
        obj.transform.SetParent(parent, false);
        var graphic = obj.GetComponent<T>();
        graphic.raycastTarget = false;
        return graphic;
    }

    private static RectTransform Box(Transform parent, string label, Color color)
    {
        var image = GraphicFor<Image>(parent, label);
        image.color = color;
        return image.rectTransform;
    }

    private static RawImage Texture(Transform parent, Texture2D texture)
    {
        var image = GraphicFor<RawImage>(parent, texture.name);
        image.texture = texture;
        return image;
    }

    private TMP_Text Label(Transform parent, string text, float size)
    {
        var label = GraphicFor<TextMeshProUGUI>(parent, text);
        label.font = _sans;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.color = _ivory;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.text = text;
        return label;
    }
}

// AI: Draw chart details directly in the canvas so the grid and symbols stay sharp at any zoom.
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class ChartMark : MaskableGraphic
{
    public enum Shape
    {
        Grid, Compass, Arrow, Diamond, Glow, Target, Drag, Wheel
    }

    public Shape Kind { get; set; }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        float r = Mathf.Min(rect.width, rect.height) * 0.48f;
        Color32 ink = color;
        switch (Kind)
        {
            case Shape.Grid:
                Grid(mesh, rect);
                break;
            case Shape.Compass:
                Ring(mesh, r * 0.69f, 1.5f, ink);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 axis = i == 0 ? Vector2.up : i == 1 ? Vector2.right : i == 2 ? Vector2.down : Vector2.left;
                    Vector2 tip = axis * r;
                    Vector2 edge = Vector2.Perpendicular(axis) * (r * 0.12f);
                    Triangle(mesh, Vector2.zero, tip, axis * (r * 0.12f) + edge, ink);
                    Line(mesh, tip, axis * (r * 0.12f) - edge, 1.5f, ink);
                }
                break;
            case Shape.Arrow:
                var tipPoint = new Vector2(0, rect.yMax - 1);
                var notch = new Vector2(0, rect.yMin + rect.height * 0.22f);
                Triangle(mesh, tipPoint, notch, rect.min, ink);
                Triangle(mesh, tipPoint, notch, new Vector2(rect.xMax, rect.yMin), ink);
                break;
            case Shape.Diamond:
                Diamond(mesh, r, 3, ink);
                Diamond(mesh, r * 0.68f, 1.5f, ink);
                break;
            case Shape.Glow:
                for (int i = 0; i < 24; i++)
                {
                    float t = i / 24f;
                    float y = rect.yMin + t * rect.height;
                    var glow = color;
                    glow.a = 0.26f * (1 - t) * (1 - t);
                    Line(mesh, new Vector2(rect.xMin, y), new Vector2(rect.xMax, y), rect.height / 24 + 0.3f, glow);
                }
                Line(mesh, rect.min, new Vector2(rect.xMax, rect.yMin), 2.5f, ink);
                break;
            case Shape.Target:
                Ring(mesh, r * 0.78f, 2, ink);
                Ring(mesh, 1.5f, 3, ink);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 direction = Unit(i * Mathf.PI / 2);
                    Line(mesh, direction * r * 0.57f, direction * r, 2, ink);
                }
                break;
            case Shape.Drag:
            case Shape.Wheel:
                float dy = rect.height / 2 - r;
                for (int side = -1; side <= 1; side += 2)
                {
                    Line(mesh, new Vector2(side * r, dy), new Vector2(side * r, -dy), 1.6f, ink);
                    Vector2 centre = Vector2.up * (dy * side);
                    for (int i = 0; i < 16; i++)
                    {
                        float step = side * Mathf.PI / 16;
                        Line(mesh, centre + Unit(i * step) * r, centre + Unit((i + 1) * step) * r, 1.6f, ink);
                    }
                }
                Line(mesh, Vector2.up * 2, Vector2.up * (dy + r), Kind == Shape.Drag ? 1.5f : 3, ink);
                if (Kind == Shape.Drag)
                {
                    Line(mesh, new Vector2(-r, 2), Vector2.up * 2, 1.5f, ink);
                }
                break;
        }
    }

    private static void Grid(VertexHelper mesh, Rect rect)
    {
        Color32 faint = new Color32(101, 206, 200, 20);
        Color32 edge = new Color32(109, 204, 195, 65);
        Color32 tick = new Color32(240, 239, 214, 140);
        for (int i = 0; i <= 20; i++)
        {
            float x = Mathf.Lerp(rect.xMin, rect.xMax, i / 20f);
            float bottom = rect.yMin;
            float top = rect.yMax - (i >= 7 && i <= 13 ? 32 : 0);
            Line(mesh, new Vector2(x, bottom), new Vector2(x, top), 1.2f, i == 0 || i == 20 ? edge : faint);
            Line(mesh, new Vector2(x, bottom - 3), new Vector2(x, bottom + 5), 1.3f, tick);
        }
        for (int i = 0; i <= 11; i++)
        {
            float y = Mathf.Lerp(rect.yMin, rect.yMax, i / 11f);
            Vector2 a = new Vector2(rect.xMin, y);
            Vector2 b = new Vector2(rect.xMax, y);
            if (i == 11)
            {
                float gap = rect.width * 0.16f + 22;
                Line(mesh, a, new Vector2(-gap, y), 1.5f, edge);
                Line(mesh, new Vector2(gap, y), b, 1.5f, edge);
                continue;
            }
            Line(mesh, a, b, 1.2f, i == 0 ? edge : faint);
            Line(mesh, a - Vector2.right * 5, a + Vector2.right * 3, 1.4f, tick);
            Line(mesh, b - Vector2.right * 3, b + Vector2.right * 5, 1.4f, tick);
        }
    }

    private static Vector2 Unit(float radians) => new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));

    private static void Ring(VertexHelper mesh, float radius, float width, Color32 tint)
    {
        const float step = 2 * Mathf.PI / 56;
        for (int i = 0; i < 56; i++)
        {
            Line(mesh, Unit(i * step) * radius, Unit((i + 1) * step) * radius, width, tint);
        }
    }

    private static void Diamond(VertexHelper mesh, float radius, float width, Color32 tint)
    {
        const float step = Mathf.PI / 2;
        for (int i = 0; i < 4; i++)
        {
            Line(mesh, Unit(i * step) * radius, Unit((i + 1) * step) * radius, width, tint);
        }
    }

    private static void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color32 tint)
    {
        Vector2 direction = (b - a).normalized * (width / 2);
        Vector2 offset = Vector2.Perpendicular(direction);
        a -= direction * 0.4f;
        b += direction * 0.4f;
        int first = mesh.currentVertCount;
        mesh.AddVert(a - offset, tint, Vector2.zero);
        mesh.AddVert(a + offset, tint, Vector2.zero);
        mesh.AddVert(b + offset, tint, Vector2.zero);
        mesh.AddVert(b - offset, tint, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }

    private static void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color32 tint)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(a, tint, Vector2.zero);
        mesh.AddVert(b, tint, Vector2.zero);
        mesh.AddVert(c, tint, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
    }
}
