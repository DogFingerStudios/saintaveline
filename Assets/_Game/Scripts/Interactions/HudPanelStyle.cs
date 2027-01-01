// AI: Share the save browser palette, panel trim and safe screen margins across HUD views.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class HudPanelStyle
{
    public static readonly Color Gold = new Color32(255, 209, 88, 255);
    public static readonly Color Coral = new Color32(255, 138, 121, 255);
    public static readonly Color Mint = new Color32(163, 215, 187, 255);
    public static readonly Color Ivory = new Color32(244, 242, 228, 255);
    public static readonly Color Ink = new Color32(9, 32, 30, 255);
    public static readonly Color Border = new Color32(113, 153, 143, 255);
    public static readonly Color Muted = new Color32(176, 207, 193, 155);
    private static readonly Color _background = new Color32(13, 35, 35, 235);

    public static Image Image(string name, Transform parent, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.gameObject.layer = parent.gameObject.layer;
        image.transform.SetParent(parent, false);
        image.raycastTarget = false;
        image.color = color;
        return image;
    }

    // AI: The owning view releases the generated texture when destroyed.
    public static Texture2D FadingPanel(RawImage background, Color color, float width)
    {
        background.raycastTarget = false;
        var gradient = new Texture2D(4, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        gradient.SetPixels(new[] { Color.white, Color.white, Color.white, new Color(1, 1, 1, 0) });
        gradient.Apply(false, true);
        background.texture = gradient;
        background.color = color;
        var accent = Image("Accent", background.transform, Mint).rectTransform;
        accent.anchorMin = Vector2.zero;
        accent.anchorMax = Vector2.up;
        accent.offsetMin = Vector2.zero;
        accent.offsetMax = new Vector2(width, 0);
        return gradient;
    }

    public static Image Decorate(Image panel)
    {
        panel.color = _background;
        panel.sprite = null;
        var outline = panel.gameObject.AddComponent<Outline>();
        outline.effectColor = Border;
        outline.effectDistance = Vector2.one;
        var accent = Image("Accent", panel.transform, Mint);
        var stripe = accent.rectTransform;
        stripe.anchorMin = Vector2.zero;
        stripe.anchorMax = Vector2.up;
        stripe.offsetMin = Vector2.zero;
        stripe.offsetMax = new Vector2(5f, 0f);
        return accent;
    }

    public static void Label(TextMeshProUGUI label, float size, Color color)
    {
        label.raycastTarget = false;
        label.enableAutoSizing = false;
        label.fontSize = size;
        label.fontStyle = FontStyles.Bold;
        label.color = color;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.Normal;
    }

    internal static Rect SafeBounds(RectTransform parent)
    {
        var safe = Screen.safeArea;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safe.min, null, out var min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safe.max, null, out var max);
        var margin = new Vector2(18f, 16f);
        min = Vector2.Max(min, parent.rect.min) + margin;
        max = Vector2.Min(max, parent.rect.max) - margin;
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    public static Vector2 Place(RectTransform panel, Vector2 anchor)
    {
        var parent = (RectTransform)panel.parent;
        var bounds = SafeBounds(parent);
        var min = bounds.min;
        var max = bounds.max;
        panel.anchorMin = panel.anchorMax = panel.pivot = anchor;
        panel.anchoredPosition = min + Vector2.Scale(max - min, anchor) - parent.rect.min
            - Vector2.Scale(parent.rect.size, anchor);
        return Vector2.Max(max - min, Vector2.one);
    }
}
