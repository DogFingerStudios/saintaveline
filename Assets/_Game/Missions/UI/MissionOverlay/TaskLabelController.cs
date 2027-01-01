// AI: Highlight a new objective, then display its result briefly before retirement.
using System;
using TMPro;
using UnityEngine;

public class TaskLabelController : MonoBehaviour
{
    private static readonly Color _gold = new Color32(255, 209, 88, 255);
    private static readonly Color _coral = new Color32(255, 138, 121, 255);
    private const float _hold = 3f;
    private const float _fade = .25f;

    private TextMeshProUGUI _label;
    private RectTransform _highlight;
    private RectTransform _icon;
    private CanvasGroup _group;
    private float _deadline;
    private Action _retire;

    public void Show(TextMeshProUGUI label, string title)
    {
        _label = label;
        MissionOverlayController.StyleLabel(label, 23f);
        label.text = title;
        label.margin = new Vector4(36, 0, 65, 0);
        _highlight = HudPanelStyle.Image("Highlight", transform, new Color(1f, .78f, .24f, .12f)).rectTransform;
        _highlight.anchorMin = Vector2.zero;
        _highlight.anchorMax = Vector2.one;
        _highlight.offsetMin = new Vector2(-16, -2);
        _highlight.offsetMax = new Vector2(16, 2);

        var badge = new GameObject("New", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        badge.gameObject.layer = gameObject.layer;
        badge.rectTransform.SetParent(_highlight, false);
        badge.rectTransform.anchorMin = badge.rectTransform.anchorMax = new Vector2(1, .5f);
        badge.rectTransform.sizeDelta = new Vector2(60, 26);
        badge.rectTransform.anchoredPosition = new Vector2(-46, 0);
        HudPanelStyle.Label(badge, 17f, _gold);
        badge.alignment = TextAlignmentOptions.Right;
        badge.characterSpacing = 6f;
        badge.text = "NEW";

        _icon = Box(transform, "Diamond", _gold, 11, 0, 17, 17, 45);
        Box(_icon, "Inset", HudPanelStyle.Ink, 0, 0, 11, 11);
        _deadline = Time.time + _hold;
    }

    private void RemoveHighlight()
    {
        _highlight.gameObject.SetActive(false);
        _label.margin = new Vector4(36, 0, 0, 0);
    }

    public void Finish(TaskState state, Action retire)
    {
        RemoveHighlight();
        _icon.gameObject.SetActive(false);
        bool success = state == TaskState.Completed;
        _label.color = success ? HudPanelStyle.Mint : _coral;
        var box = Box(transform, "Result", _label.color, 11, 0, 22, 22);
        if (success)
        {
            Box(box, "Check", HudPanelStyle.Ink, -4, -2, 8, 3, -45);
            Box(box, "Tick", HudPanelStyle.Ink, 3, 0, 14, 3, 45);
        }
        else
        {
            Box(box, "Cross", HudPanelStyle.Ink, 0, 0, 18, 3, -45);
            Box(box, "Cross", HudPanelStyle.Ink, 0, 0, 18, 3, 45);
        }
        _group = gameObject.AddComponent<CanvasGroup>();
        _deadline = Time.time + _hold;
        _retire = retire;
        enabled = true;
    }

    // AI: Draw status marks without relying on special characters in the HUD font.
    private RectTransform Box(Transform parent, string name, Color color, float x, float y,
        float width, float height, float angle = 0)
    {
        var rect = HudPanelStyle.Image(name, parent, color).rectTransform;
        rect.anchorMin = rect.anchorMax = parent == transform
            ? new Vector2(0, .5f) : new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, y);
        rect.localRotation = Quaternion.Euler(0, 0, angle);
        return rect;
    }

    private void Update()
    {
        float elapsed = Time.time - _deadline;
        if (elapsed < 0)
        {
            return;
        }
        if (_retire == null)
        {
            RemoveHighlight();
            enabled = false;
            return;
        }
        _group.alpha = Mathf.Clamp01(1f - elapsed / _fade);
        if (elapsed >= _fade)
        {
            _retire();
        }
    }

    public void Dismiss()
    {
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
