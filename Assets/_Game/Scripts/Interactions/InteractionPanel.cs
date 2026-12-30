// AI: Display interaction hints and vehicle status with a left status stripe and an optional keycap.
#nullable enable
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class InteractionPanel
{
    private static readonly Color _ivory = new Color32(255, 242, 216, 255);
    private static readonly Color _amber = new Color32(255, 178, 32, 255);
    private readonly TextMeshProUGUI _label;
    private readonly RectTransform _panel;
    private readonly CanvasGroup _fade;
    private readonly Image _accent;
    private readonly Image _key;
    private string? _message;
    private int _speed = -1;
    private bool _skidding;
    private float _width;

    public InteractionPanel(TextMeshProUGUI label)
    {
        _label = label;
        var background = CreateImage("Interaction hint", label.transform.parent, new Color32(18, 22, 26, 201));
        _panel = background.rectTransform;
        _panel.anchorMin = _panel.anchorMax = _panel.pivot = Vector2.one;
        _panel.anchoredPosition = new Vector2(-18f, -16f);
        _fade = background.gameObject.AddComponent<CanvasGroup>();
        _fade.blocksRaycasts = false;
        Hide();

        _accent = CreateImage("Status", _panel, _ivory);
        var stripe = _accent.rectTransform;
        stripe.anchorMin = Vector2.zero;
        stripe.anchorMax = Vector2.up;
        stripe.offsetMin = new Vector2(3f, 4f);
        stripe.offsetMax = new Vector2(8f, -4f);
        _key = CreateImage("Keycap", _panel, _ivory);
        _key.rectTransform.sizeDelta = new Vector2(24f, 24f);

        var rect = label.rectTransform;
        rect.SetParent(_panel, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(21f, 9f);
        rect.offsetMax = new Vector2(-16f, -9f);
        label.raycastTarget = false;
        label.richText = true;
        label.fontSize = 20f;
        label.lineSpacing = 6f;
        label.alignment = TextAlignmentOptions.MidlineRight;
        label.gameObject.SetActive(true);
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.gameObject.layer = parent.gameObject.layer;
        image.transform.SetParent(parent, false);
        image.raycastTarget = false;
        image.color = color;
        return image;
    }

    public void Hide()
    {
        _fade.alpha = 0f;
        _panel.gameObject.SetActive(false);
    }

    public void Update(IInteractable? target, TruckEntity? truck, string? hint = null)
    {
        string? message = hint ?? target?.HoverText;
        if (target is IVehicleAccess access && access.Vehicle)
        {
            message += "\n" + (truck ? truck.Status : access.Vehicle.CargoHint);
        }
        if (string.IsNullOrEmpty(message))
        {
            if (_panel.gameObject.activeSelf)
            {
                _fade.alpha = Mathf.MoveTowards(_fade.alpha, 0f, Time.unscaledDeltaTime * 8f);
                if (_fade.alpha <= 0f)
                {
                    Hide();
                }
            }
            return;
        }

        if (!_panel.gameObject.activeSelf)
        {
            _panel.gameObject.SetActive(true);
        }
        _fade.alpha = Mathf.MoveTowards(_fade.alpha, 1f, Time.unscaledDeltaTime * 10f);
        _accent.color = target is VehicleEntity vehicle && vehicle.InteractionBlocked ? _amber : _ivory;

        int speed = truck?.SpeedKmh ?? -1;
        bool skidding = truck?.Skidding ?? false;
        float width = Mathf.Clamp(((RectTransform)_panel.parent).rect.width - 72f, 120f, 400f);
        if (_message == message && _speed == speed && _skidding == skidding && _width == width)
        {
            return;
        }

        _message = message;
        _speed = speed;
        _skidding = skidding;
        _width = width;
        string status = speed < 0 ? "" : $"{(skidding ? "SKIDDING   " : "")}{speed} km/h\n";
        string text = status + message;
        int keyIndex = text.IndexOf("[Q]", System.StringComparison.Ordinal);
        _label.text = text.Replace("[Q]", "<mspace=26px><color=#17191B><b>Q</b></color></mspace>");
        Vector2 size = _label.GetPreferredValues(_label.text, width, Mathf.Infinity);
        _panel.sizeDelta = new Vector2(Mathf.Min(width, Mathf.Ceil(size.x) + 1f) + 37f, Mathf.Ceil(size.y) + 18f);

        // AI: Match the key background to the rendered glyph even when a long prompt wraps.
        _key.enabled = keyIndex >= 0;
        if (_key.enabled)
        {
            _label.ForceMeshUpdate();
            var glyph = _label.textInfo.characterInfo[keyIndex];
            _key.rectTransform.localPosition = _label.rectTransform.localPosition + (glyph.bottomLeft + glyph.topRight) * .5f;
        }
    }
}
