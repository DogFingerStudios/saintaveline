// AI: Track one NPC in the Editor Game view without changing focus, controls or recovery rules.
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

internal sealed class NPCMentalOverlay
{
    public const string ActionKey = "debug_mental_state";
    private BaseNPC _target;
    private GUIStyle _text;
    private GUIStyle _title;
    private static readonly Color _accent = new Color32(244, 185, 88, 255);
    private static readonly Color _positive = new Color32(124, 212, 184, 255);
    private static readonly Color _negative = new Color32(244, 133, 112, 255);

    public List<InteractionData> MenuFor(BaseNPC npc) => new(npc.Interactions)
    {
        new InteractionData(ActionKey, _target == npc ? "Hide Mental State" : "View Mental State")
    };

    public void Toggle(BaseNPC npc) => _target = _target == npc ? null : npc;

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
        var previous = GUI.matrix;
        try
        {
            GUI.matrix = Matrix4x4.TRS(new Vector3(14 * scale, Screen.height - 324 * scale, 0),
                Quaternion.identity, Vector3.one * scale);
            Panel();
        }
        finally
        {
            GUI.matrix = previous;
        }
    }

    private void Panel()
    {
        var mind = _target.Profile.MentalState;
        var traits = _target.Profile.Personality;
        string behavior = _target.StateMachine.CurrentState?.GetType().Name ?? "None";
        Fill(new Rect(0, 0, 352, 232), new Color32(13, 23, 27, 239));
        Fill(new Rect(0, 0, 3, 232), _accent);
        GUI.Label(new Rect(15, 7, 325, 23), _target.name, _title);
        GUI.Label(new Rect(15, 30, 325, 21), "Behavior   " + behavior, _text);
        GUI.Label(new Rect(15, 57, 160, 20), "Mental state", _title);
        GUI.Label(new Rect(297, 57, 50, 20), "Rate", _title);
        Meter(80, "Comfort", mind.Comfort, mind.BaseComfortRate);
        Meter(104, "Calmness", mind.Calmness, mind.BaseCalmRate);
        Meter(128, "Composure", mind.Composure, mind.ReturnToBaseComposureRate);
        GUI.Label(new Rect(15, 155, 160, 20), "Personality", _title);
        Trait(15, 178, "Trusting", traits.Trusting);
        Trait(180, 178, "Empathy", traits.Empathy);
        Trait(15, 201, "Courage", traits.Courage);
        Trait(180, 201, "Dutifulness", traits.Dutifulness);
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
