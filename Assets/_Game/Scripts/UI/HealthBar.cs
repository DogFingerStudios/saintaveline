// AI: Bind the player's fixed health track to health changes.
using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    [SerializeField] private GameObject _targetObject;
    [SerializeField] private Image _fillImage;
    [SerializeField] private Slider _healthSlider;

    private GameEntity _entity;
    private RectTransform _rect;

    private static readonly Color _healthy = new Color32(80, 242, 16, 255);
    private static readonly Color _wounded = new Color32(255, 204, 0, 255);
    private static readonly Color _low = new Color32(245, 31, 28, 255);
    private static readonly Color _critical = new Color32(155, 5, 15, 255);

    private void Awake()
    {
        if (!_targetObject || !_targetObject.TryGetComponent(out _entity))
        {
            throw new System.InvalidOperationException("HealthBar requires a GameEntity target.");
        }

        _rect = (RectTransform)transform;
        _entity.OnHealthChanged += UpdateBar;
        _healthSlider.minValue = 0f;
        UpdateBar(_entity.Health);
    }

    private void OnEnable()
    {
        HudPanelStyle.Place(_rect, Vector2.one);
    }

    private void OnRectTransformDimensionsChange()
    {
        if (_rect && isActiveAndEnabled)
        {
            HudPanelStyle.Place(_rect, Vector2.one);
        }
    }

    private void OnDestroy()
    {
        if (_entity)
        {
            _entity.OnHealthChanged -= UpdateBar;
        }
    }

    private void UpdateBar(float health)
    {
        _healthSlider.maxValue = Mathf.Max(0f, _entity.MaxHealth);
        _healthSlider.SetValueWithoutNotify(health);
        _fillImage.color = FillColor(_healthSlider.normalizedValue);
    }

    // AI: Blend across narrow bands around 15%, 40% and 75% as health falls or recovers.
    internal static Color FillColor(float fraction)
    {
        var color = Color.Lerp(_critical, _low, Mathf.InverseLerp(.12f, .18f, fraction));
        color = Color.Lerp(color, _wounded, Mathf.InverseLerp(.37f, .43f, fraction));
        return Color.Lerp(color, _healthy, Mathf.InverseLerp(.72f, .78f, fraction));
    }
}
