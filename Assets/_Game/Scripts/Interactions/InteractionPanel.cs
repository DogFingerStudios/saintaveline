// AI: Display interaction hints and vehicle status with a left status stripe and an optional keycap.
#nullable enable
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class InteractionPanel
{
    private static readonly Color _amber = new Color32(255, 178, 32, 255);
    private readonly TextMeshProUGUI _label;
    private readonly RectTransform _panel;
    private readonly CanvasGroup _fade;
    private readonly InteractionCallout _callout;
    private readonly Image _accent;
    private readonly Image _key;
    private string? _message;
    private int _speed = -1;
    private bool _skidding;
    private float _width;

    public InteractionPanel(TextMeshProUGUI label)
    {
        _label = label;
        var background = HudPanelStyle.Image("Interaction hint", label.transform.parent, Color.clear);
        _panel = background.rectTransform;
        _fade = background.gameObject.AddComponent<CanvasGroup>();
        _fade.blocksRaycasts = false;
        Hide();

        _accent = HudPanelStyle.Decorate(background);
        _callout = new InteractionCallout(_panel);
        _key = HudPanelStyle.Image("Keycap", _panel, HudPanelStyle.Mint);
        _key.rectTransform.sizeDelta = new Vector2(24f, 24f);

        var rect = label.rectTransform;
        rect.SetParent(_panel, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(21f, 9f);
        rect.offsetMax = new Vector2(-16f, -9f);
        HudPanelStyle.Label(label, 20f, HudPanelStyle.Ivory);
        label.richText = true;
        label.lineSpacing = 6f;
        label.alignment = TextAlignmentOptions.MidlineRight;
        label.gameObject.SetActive(true);
    }

    public void Hide()
    {
        _fade.alpha = 0f;
        _panel.gameObject.SetActive(false);
    }

    public void Update(IInteractable? target, TruckEntity? truck, string? hint = null, Vector2? point = null)
    {
        string? message = hint ?? target?.HoverText;
        if (target is IVehicleAccess access && access.Vehicle)
        {
            message += "\n" + access.Vehicle.CargoHint;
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
        _accent.color = target is VehicleEntity vehicle && vehicle.InteractionBlocked ? _amber : HudPanelStyle.Mint;

        _callout.SetPoint(point);
        RefreshText(message!, truck);
        _callout.Place();
    }

    private void RefreshText(string message, TruckEntity? truck)
    {
        int speed = truck?.SpeedKmh ?? -1;
        bool skidding = truck?.Skidding ?? false;
        float width = Mathf.Clamp(_callout.Available(_panel).x - 37f, 1f, 400f);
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
        _label.text = text.Replace("[Q]", "<mspace=26px><color=#09201E><b>Q</b></color></mspace>");
        Vector2 size = _label.GetPreferredValues(_label.text, width, Mathf.Infinity);
        _panel.sizeDelta = new Vector2(Mathf.Min(width, Mathf.Ceil(size.x) + 1f) + 37f, Mathf.Ceil(size.y) + 18f);

        // AI: Match the key background to the rendered glyph even when a long prompt wraps.
        _key.enabled = keyIndex >= 0;
        if (_key.enabled)
        {
            _label.ForceMeshUpdate();
            var glyph = _label.textInfo.characterInfo[keyIndex];
            _key.rectTransform.anchoredPosition = _label.rectTransform.anchoredPosition + (Vector2)(glyph.bottomLeft + glyph.topRight) * .5f;
        }
    }
}
