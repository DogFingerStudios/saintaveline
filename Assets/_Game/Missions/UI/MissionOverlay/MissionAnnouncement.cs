// AI: Present one mission event above gameplay, replacing the start immediately on a result.
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

internal sealed class MissionAnnouncement : IDisposable
{
    private readonly RectTransform _panel;
    private readonly CanvasGroup _group;
    private readonly TextMeshProUGUI _status;
    private readonly TextMeshProUGUI _title;
    private readonly TextMeshProUGUI _message;
    private readonly MissionMark _mark;
    private readonly Texture2D _gradient;
    private readonly NoticePages _pages;
    private readonly NoticeTiming _timing;
    private Vector2 _rest;
    private Vector2 _size;
    private bool _timed;

    public MissionAnnouncement(RectTransform canvas, TMP_FontAsset titleFont, NoticeTiming timing)
    {
        var root = new GameObject("Mission announcement", typeof(RectTransform), typeof(CanvasGroup));
        root.layer = canvas.gameObject.layer;
        _panel = (RectTransform)root.transform;
        _panel.SetParent(canvas, false);
        _group = root.GetComponent<CanvasGroup>();
        _group.blocksRaycasts = false;
        _group.interactable = false;

        var shade = Child<RawImage>("Shade");
        _gradient = Gradient();
        shade.texture = _gradient;
        shade.color = new Color(.02f, .07f, .1f, .78f);
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.offsetMin = new Vector2(-110, -55);
        shade.rectTransform.offsetMax = new Vector2(110, 45);
        _mark = Child<MissionMark>("Symbol");
        _status = Label("Status", 24);
        _status.characterSpacing = 14f;
        _title = Label("Title", 66, titleFont);
        _timing = timing;
        _message = Label("Message", 26);
        _pages = new NoticePages(timing, _group, _message, Label("Next page", 26));
        root.SetActive(false);
    }

    private T Child<T>(string name) where T : Graphic
    {
        var child = new GameObject(name, typeof(RectTransform), typeof(T)).GetComponent<T>();
        child.gameObject.layer = _panel.gameObject.layer;
        child.rectTransform.SetParent(_panel, false);
        child.raycastTarget = false;
        return child;
    }

    private TextMeshProUGUI Label(string name, float size, TMP_FontAsset font = null)
    {
        var text = Child<TextMeshProUGUI>(name);
        if (font != null)
        {
            text.font = font;
        }
        MissionOverlayController.StyleLabel(text, size);
        text.alignment = TextAlignmentOptions.Center;
        var material = text.fontMaterial;
        material.EnableKeyword("UNDERLAY_ON");
        material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0, 0, 0, .85f));
        material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -.6f);
        material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, .45f);
        text.UpdateMeshPadding();
        return text;
    }

    private static Texture2D Gradient()
    {
        const int size = 32;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float side = Mathf.Abs(2f * x / (size - 1) - 1f);
                float alpha = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.55f, 1f, side))
                    * Mathf.SmoothStep(0, 1, y / 10f) * Mathf.SmoothStep(0, 1, (size - 1 - y) / 6f);
                texture.SetPixel(x, y, new Color(1, 1, 1, alpha));
            }
        }
        texture.Apply(false, true);
        return texture;
    }

    internal static (string Status, string Message, Color Accent) Content(Mission mission, MissionState state)
    {
        return state switch
        {
            MissionState.InProgress => ("MISSION STARTED", mission.StartMessage, HudPanelStyle.Gold),
            MissionState.Completed => ("MISSION COMPLETE", mission.SuccessMessage, HudPanelStyle.Mint),
            MissionState.Failed => ("MISSION FAILED", mission.FailureMessage, HudPanelStyle.Coral),
            _ => throw new ArgumentOutOfRangeException(nameof(state))
        };
    }

    public void Show(Mission mission, MissionState state, string fallback = null)
    {
        var notice = Content(mission, state);
        _panel.gameObject.SetActive(true);
        _status.text = notice.Status;
        _status.color = notice.Accent;
        _title.text = mission.Name;
        var message = string.IsNullOrWhiteSpace(notice.Message) ? fallback : notice.Message;
        _pages.Show(message, _timing.MissionHold(state), mission.Name);
        _mark.SetState(state, notice.Accent);
        _size = Vector2.zero;
        _group.alpha = 0f;
    }

    public void Hide()
    {
        _pages.Cancel();
    }

    public void Tick(bool timed)
    {
        if (!_panel.gameObject.activeSelf)
        {
            return;
        }

        var size = ((RectTransform)_panel.parent).rect.size;
        if (_size != size || _timed != timed)
        {
            _size = size;
            _timed = timed;
            Layout();
            _rest = _panel.anchoredPosition;
        }
        if (!_pages.Advance(Time.deltaTime))
        {
            Hide();
            return;
        }
        _panel.anchoredPosition = _rest + Vector2.up * _pages.Slide;
    }

    private void Layout()
    {
        var available = HudPanelStyle.Place(_panel, new Vector2(.5f, 1f));
        float width = Mathf.Min(860, available.x * .45f);
        float scale = Mathf.Min(1f, width / 600f, available.y / 850f);
        _panel.localScale = Vector3.one * scale;
        width /= scale;
        _panel.anchoredPosition += Vector2.down * (_timed ? 100f : 10f);
        float statusWidth = _status.GetPreferredValues(_status.text).x + 6;
        Place(_status, statusWidth, 0, 48, 30);
        Place(_mark, statusWidth * 2 + 240, 0, 48, -statusWidth * .5f - 10);
        _mark.StatusWidth = statusWidth;

        float height = 48 + Fit(_title, width, 48, 92, 66, 36);
        float bodyHeight = _pages.Measure(width);
        if (_pages.HasMessage)
        {
            Place(_message, width, height + 6, bodyHeight);
            height += 6 + bodyHeight;
        }
        _panel.sizeDelta = new Vector2(width, height);
    }

    private static float Fit(TextMeshProUGUI label, float width, float top, float limit, float size, float min)
    {
        label.fontSize = size;
        float height = label.GetPreferredValues(label.text, width, Mathf.Infinity).y;
        while (height > limit && label.fontSize > min)
        {
            label.fontSize -= 2;
            height = label.GetPreferredValues(label.text, width, Mathf.Infinity).y;
        }
        Place(label, width, top, height);
        return height;
    }

    private static void Place(Graphic child, float width, float top, float height, float x = 0)
    {
        var rect = child.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, -top - height * .5f);
    }

    public void Dispose()
    {
        Object.Destroy(_gradient);
        if (_panel != null)
        {
            Object.Destroy(_panel.gameObject);
        }
    }
}

// AI: Use chart drawing primitives for font-independent mission symbols and rules.
internal sealed class MissionMark : HudMark
{
    private MissionState _state;
    public float StatusWidth { get; set; }

    public void SetState(MissionState state, Color accent)
    {
        _state = state;
        color = accent;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var left = Vector2.left * 36;
        var right = Vector2.right * (StatusWidth + 56);
        Line(mesh, left, left + Vector2.left * 58, 2, color);
        Line(mesh, right, right + Vector2.right * 58, 2, color);
        switch (_state)
        {
            case MissionState.InProgress:
                Diamond(mesh, 19, 3, color);
                break;
            case MissionState.Completed:
                Ring(mesh, 19, 3, color);
                Line(mesh, new Vector2(-10, 0), new Vector2(-3, -7), 4, color);
                Line(mesh, new Vector2(-3, -7), new Vector2(10, 7), 4, color);
                break;
            case MissionState.Failed:
                Ring(mesh, 19, 3, color);
                Line(mesh, new Vector2(-8, -8), new Vector2(8, 8), 4, color);
                Line(mesh, new Vector2(-8, 8), new Vector2(8, -8), 4, color);
                break;
        }
    }
}
