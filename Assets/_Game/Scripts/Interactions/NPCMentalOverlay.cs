// AI: Inspect one NPC and its live relationships in the Editor Game view with keyboard navigation.
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

internal sealed class NPCMentalOverlay
{
    public const string ActionKey = "debug_mental_state";
    private const int _mental = 0;
    private const int _personality = 1;
    private const int _relationships = 2;
    private const int _firstEntry = 3;
    private const int _rowHeight = 24;
    private readonly bool[] _open = { true, true, true };
    private readonly List<GameObject> _entries = new();
    private BaseNPC _target;
    private GameObject _player;
    private GameObject _expanded;
    private int _selected;
    private float _scroll;
    private bool _horizontalHeld;
    private bool _verticalHeld;
    private GUIStyle _text;
    private GUIStyle _title;
    private static readonly Color _accent = new Color32(244, 185, 88, 255);
    private static readonly Color _positive = new Color32(124, 212, 184, 255);
    private static readonly Color _negative = new Color32(244, 133, 112, 255);

    public List<InteractionData> MenuFor(BaseNPC npc) => new(npc.Interactions)
    {
        new InteractionData(ActionKey, _target == npc ? "Hide Mental State" : "View Mental State")
    };

    public void Toggle(BaseNPC npc)
    {
        _target = _target == npc ? null : npc;
        _entries.Clear();
        _expanded = _player = null;
        _selected = _relationships;
        _scroll = 0;
        _horizontalHeld = _verticalHeld = false;
        if (_target)
        {
            Refresh();
        }
    }

    // AI: The legacy movement axes combine arrow keys, WASD and joystick input.
    public void ProcessInput(ref float horizontal, ref float vertical)
    {
        if (!_target || InputManager.Instance.CurrentState != InputState.Gameplay)
        {
            return;
        }

        FilterAxis("Horizontal", ref horizontal, ref _horizontalHeld, KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.A, KeyCode.D);
        FilterAxis("Vertical", ref vertical, ref _verticalHeld, KeyCode.DownArrow, KeyCode.UpArrow, KeyCode.S, KeyCode.W);
        int step = Button(KeyCode.DownArrow) - Button(KeyCode.UpArrow);
        int expand = Button(KeyCode.RightArrow) - Button(KeyCode.LeftArrow);
        if (step != 0 || expand != 0)
        {
            Navigate(step, expand);
        }
    }

    private static int Button(KeyCode key) => Input.GetKeyDown(key) ? 1 : 0;

    private static void FilterAxis(string name, ref float axis, ref bool held, KeyCode negative, KeyCode positive,
        KeyCode alternateNegative, KeyCode alternatePositive)
    {
        // AI: Suppress the smoothed tail after an arrow is released without blocking WASD.
        held = Input.GetKey(negative) || Input.GetKey(positive) ||
            (held && axis != 0f && Input.GetAxisRaw(name) == 0f);
        if (held)
        {
            axis = (Input.GetKey(alternatePositive) ? 1 : 0) - (Input.GetKey(alternateNegative) ? 1 : 0);
        }
    }

    private int RowCount => _firstEntry + (_open[_relationships] ? _entries.Count : 0);

    private void Navigate(int step, int expand)
    {
        Refresh();
        _selected = Mathf.Clamp(_selected + step, 0, RowCount - 1);
        if (expand == 0)
        {
            return;
        }
        if (_selected < _firstEntry)
        {
            _open[_selected] = expand > 0;
            return;
        }

        var entry = _entries[_selected - _firstEntry];
        if (expand > 0)
        {
            _expanded = entry;
        }
        else if (_expanded == entry)
        {
            _expanded = null;
        }
        else
        {
            _selected = _relationships;
        }
    }

    private void Refresh()
    {
        var links = _target.Profile.Relationships;
        // AI: Values are read live. Only rebuild the ordered list when membership changes.
        if (links.Count == _entries.Count)
        {
            bool current = true;
            foreach (var key in _entries)
            {
                if (!key || !links.TryGetValue(key, out var traits) || traits == null)
                {
                    current = false;
                    break;
                }
            }
            if (current)
            {
                return;
            }
        }
        var selected = _selected >= _firstEntry ? _entries[_selected - _firstEntry] : null;
        _entries.Clear();
        _player = null;
        foreach (var pair in links)
        {
            if (!pair.Key || pair.Value == null)
            {
                continue;
            }
            if (pair.Key.TryGetComponent<PlayerEntity>(out _))
            {
                _player = pair.Key;
            }
            _entries.Add(pair.Key);
        }
        _entries.Sort(CompareEntries);
        if (_selected >= _firstEntry)
        {
            int index = _entries.IndexOf(selected);
            _selected = index < 0 ? _relationships : _firstEntry + index;
        }
        if (!_entries.Contains(_expanded))
        {
            _expanded = null;
        }
    }

    private int CompareEntries(GameObject a, GameObject b)
    {
        if (a == b)
        {
            return 0;
        }
        if (a == _player || b == _player)
        {
            return a == _player ? -1 : 1;
        }
        int order = string.CompareOrdinal(a.name, b.name);
        return order != 0 ? order : a.GetInstanceID().CompareTo(b.GetInstanceID());
    }

    private int Height(int row) => row switch
    {
        _mental when _open[_mental] => 4 * _rowHeight,
        _personality when _open[_personality] => 3 * _rowHeight,
        _relationships when _open[_relationships] && _entries.Count == 0 => 2 * _rowHeight,
        >= _firstEntry when _entries[row - _firstEntry] == _expanded => 3 * _rowHeight,
        _ => _rowHeight
    };

    private float Layout(float available)
    {
        float top = 0;
        for (int row = 0; row < RowCount; row++)
        {
            float bottom = top + Height(row);
            if (row == _selected)
            {
                _scroll = Mathf.Clamp(_scroll, bottom - available, top);
            }
            top = bottom;
        }
        _scroll = Mathf.Clamp(_scroll, 0, Mathf.Max(0, top - available));
        return Mathf.Min(top, available);
    }

    public void Draw()
    {
        if (!_target || Event.current.type != EventType.Repaint)
        {
            return;
        }

        _text ??= Label(14, FontStyle.Normal, Color.white);
        _title ??= Label(15, FontStyle.Bold, _accent);
        float scale = Mathf.Min(Screen.width / 380f, Mathf.Clamp(Screen.height / 900f, .85f, 2f),
            Screen.height / 360f);
        Refresh();
        float visible = Layout(Screen.height / scale - 196);
        float height = visible + 88;
        var previous = GUI.matrix;
        try
        {
            GUI.matrix = Matrix4x4.TRS(new Vector3(14 * scale, Screen.height - (height + 92) * scale, 0),
                Quaternion.identity, Vector3.one * scale);
            Panel(visible, height);
        }
        finally
        {
            GUI.matrix = previous;
        }
    }

    private void Panel(float visible, float height)
    {
        string behavior = _target.StateMachine.CurrentState?.GetType().Name ?? "None";
        Fill(new Rect(0, 0, 352, height), new Color32(13, 23, 27, 239));
        Fill(new Rect(0, 0, 3, height), _accent);
        GUI.Label(new Rect(15, 7, 325, 23), _target.name, _title);
        GUI.Label(new Rect(15, 30, 325, 21), "Behavior   " + behavior, _text);
        GUI.Label(new Rect(15, height - 27, 330, 21), "↑ ↓  Select       ←  Collapse       →  Expand", _text);

        GUI.BeginGroup(new Rect(4, 54, 348, visible));
        try
        {
            float y = -_scroll;
            for (int row = 0; row < RowCount && y < visible; row++)
            {
                int size = Height(row);
                if (y + size > 0)
                {
                    DrawRow(row, y);
                }
                y += size;
            }
        }
        finally
        {
            GUI.EndGroup();
        }
    }

    private void DrawRow(int row, float y)
    {
        bool section = row < _firstEntry;
        var entry = section ? null : _entries[row - _firstEntry];
        string name = row switch
        {
            _mental => "Mental State",
            _personality => "Personality",
            _relationships => $"Relationships ({_entries.Count})",
            _ => entry == _player ? entry.name + " (Player)" : entry.name
        };
        if (row == _selected)
        {
            Fill(new Rect(3, y, 338, 23), new Color32(55, 81, 86, 255));
        }
        float x = section ? 10 : 26;
        bool expanded = section ? _open[row] : entry == _expanded;
        GUI.Label(new Rect(x, y, 333 - x, 23), (expanded ? "−  " : "+  ") + name, section ? _title : _text);
        if (!expanded)
        {
            return;
        }

        switch (row)
        {
            case _mental:
                var mind = _target.Profile.MentalState;
                GUI.Label(new Rect(297, y, 50, 23), "Rate", _title);
                Meter(y + 24, "Comfort", mind.Comfort, mind.BaseComfortRate);
                Meter(y + 48, "Calmness", mind.Calmness, mind.BaseCalmRate);
                Meter(y + 72, "Composure", mind.Composure, mind.ReturnToBaseComposureRate);
                break;
            case _personality:
                var traits = _target.Profile.Personality;
                Trait(15, y + 24, "Trusting", traits.Trusting);
                Trait(180, y + 24, "Empathy", traits.Empathy);
                Trait(15, y + 48, "Courage", traits.Courage);
                Trait(180, y + 48, "Dutifulness", traits.Dutifulness);
                break;
            case _relationships:
                if (_entries.Count == 0)
                {
                    GUI.Label(new Rect(26, y + 24, 300, 21), "No relationships", _text);
                }
                break;
            default:
                var link = _target.Profile.Relationships[entry];
                Trait(26, y + 24, "Trust", link.TrustToward);
                Trait(180, y + 24, "Affection", link.Affection);
                Trait(26, y + 48, "Fear", link.FearOf);
                Trait(180, y + 48, "Suspicion", link.SuspicionOf);
                break;
        }
    }

    private void Trait(float x, float y, string name, float value)
    {
        GUI.Label(new Rect(x, y, 96, 21), name, _text);
        GUI.Label(new Rect(x + 99, y, 56, 21), Signed(value), _text);
    }

    private void Meter(float y, string name, float value, float rate)
    {
        GUI.Label(new Rect(15, y, 90, 21), name, _text);
        Fill(new Rect(108, y + 7, 112, 8), new Color32(57, 74, 78, 255));
        float width = 56 * Mathf.Clamp(value, -1, 1);
        Fill(new Rect(164 + Mathf.Min(0, width), y + 7, Mathf.Abs(width), 8), value < 0 ? _negative : _positive);
        Fill(new Rect(164, y + 5, 1, 12), Color.white);
        GUI.Label(new Rect(231, y, 58, 21), Signed(value), _text);
        GUI.Label(new Rect(297, y, 52, 21), rate.ToString("0.###"), _text);
    }

    private static string Signed(float value) => value.ToString("+0.00#;-0.00#;0.00");

    private static GUIStyle Label(int size, FontStyle weight, Color color)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = size,
            fontStyle = weight,
            alignment = TextAnchor.MiddleLeft,
            clipping = TextClipping.Clip,
            wordWrap = false
        };
        style.normal.textColor = color;
        return style;
    }

    private static void Fill(Rect rect, Color color)
    {
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, 0);
    }
}
#endif
