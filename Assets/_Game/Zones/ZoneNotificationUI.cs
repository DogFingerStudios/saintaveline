// AI: Show discovery and return labels above the minimap without intercepting input.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ZoneNotificationUI : MonoBehaviour
{
    [SerializeField] private ZoneManager _manager;
    private const float _fade = .25f;
    private RectTransform _map;
    private RectTransform _strip;
    private TextMeshProUGUI _title;
    private TextMeshProUGUI _heading;
    private CanvasGroup _group;
    private Texture2D _gradient;
    private AudioSource _audio;
    private float _start;
    private float _hold;

    private void Awake()
    {
        _map = (RectTransform)transform;
        // AI: Keep the strip outside the circular mask and reuse it for all visits.
        var panel = new GameObject("Zone notification", typeof(RectTransform), typeof(CanvasGroup), typeof(RawImage));
        panel.layer = gameObject.layer;
        _strip = (RectTransform)panel.transform;
        _strip.SetParent(_map.parent, false);
        _strip.pivot = new Vector2(.5f, 0);
        _strip.anchorMin = _strip.anchorMax = Vector2.zero;
        _group = panel.GetComponent<CanvasGroup>();
        _group.blocksRaycasts = false;
        _group.interactable = false;
        var background = panel.GetComponent<RawImage>();
        background.raycastTarget = false;
        _gradient = new Texture2D(4, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        _gradient.SetPixels(new[] { Color.white, Color.white, Color.white, new Color(1, 1, 1, 0) });
        _gradient.Apply(false, true);
        background.texture = _gradient;
        background.color = HudPanelStyle.Ink;
        var accent = HudPanelStyle.Image("Accent", _strip, HudPanelStyle.Mint).rectTransform;
        accent.anchorMin = Vector2.zero;
        accent.anchorMax = Vector2.up;
        accent.offsetMin = Vector2.zero;
        accent.offsetMax = new Vector2(6, 0);
        _title = Label("Location", 27, HudPanelStyle.Ivory, 0);
        _heading = Label("Discovery", 18, HudPanelStyle.Mint, 46);
        _heading.text = "LOCATION DISCOVERED";
        _heading.outlineColor = HudPanelStyle.Ink;
        _heading.outlineWidth = .22f;
        _audio = gameObject.AddComponent<AudioSource>();
        _audio.playOnAwake = false;
        Hide(null);
    }

    private TextMeshProUGUI Label(string label, float size, Color color, float bottom)
    {
        var obj = new GameObject(label, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.layer = gameObject.layer;
        var text = obj.GetComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent(_strip, false);
        HudPanelStyle.Label(text, size, color);
        text.richText = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.enableAutoSizing = true;
        text.fontSizeMin = 14;
        text.fontSizeMax = size;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.right;
        text.rectTransform.offsetMin = new Vector2(16, bottom);
        text.rectTransform.offsetMax = new Vector2(-40, bottom + (bottom > 0 ? 30 : 46));
        return text;
    }

    private void OnEnable()
    {
        _manager.LocationChanged += Hide;
        _manager.NotificationRequested += Show;
    }

    private void OnDisable()
    {
        _manager.LocationChanged -= Hide;
        _manager.NotificationRequested -= Show;
        Hide(null);
    }

    private void OnDestroy()
    {
        if (_strip)
        {
            Destroy(_strip.gameObject);
        }
        Destroy(_gradient);
    }

    private void Hide(ZoneData location)
    {
        if (_strip)
        {
            _strip.gameObject.SetActive(false);
        }
    }

    private void Show(ZoneData data, bool discovery, float duration)
    {
        _title.text = data.Name;
        _heading.gameObject.SetActive(discovery);
        _start = Time.time;
        _hold = duration;
        _group.alpha = 0;
        _strip.gameObject.SetActive(true);
        if (discovery && data.DiscoverySound)
        {
            _audio.PlayOneShot(data.DiscoverySound);
        }
    }

    private void LateUpdate()
    {
        if (!_strip.gameObject.activeSelf)
        {
            return;
        }

        float elapsed = Time.time - _start;
        float remaining = _hold + 2 * _fade - elapsed;
        if (remaining <= 0)
        {
            Hide(null);
            return;
        }

        _group.alpha = Mathf.Clamp01(Mathf.Min(elapsed, remaining) / _fade);
        var parent = (RectTransform)_strip.parent;
        var bounds = HudPanelStyle.SafeBounds(parent);
        var top = (Vector2)_map.localPosition + new Vector2(_map.rect.center.x, _map.rect.yMax);
        float width = Mathf.Min(300, bounds.width);
        _strip.sizeDelta = new Vector2(width, 46);
        float x = Mathf.Clamp(top.x, bounds.xMin + width / 2, bounds.xMax - width / 2);
        float y = Mathf.Min(top.y + 46, bounds.yMax - 76);
        _strip.anchoredPosition = new Vector2(x, y) - parent.rect.min;
    }
}
