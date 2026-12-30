// AI: Keep the health display synchronized with the current and maximum health of its target.
using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    [SerializeField] private GameObject _targetObject;
    [SerializeField] private Image _fillImage;
    [SerializeField] private Slider _healthSlider;

    private GameEntity _entity;

    private readonly Color _fullColor = Color.green;
    private readonly Color _zeroColor = Color.red;

    private void Awake()
    {
        if (!_targetObject.TryGetComponent<GameEntity>(out _entity))
        {
            throw new System.Exception("Target object does not implement GameEntity interface.");
        }

        _entity.OnHealthChanged += UpdateBar;

        _healthSlider.minValue = 0f;
        UpdateBar(_entity.Health);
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
        _healthSlider.maxValue = _entity.MaxHealth;
        float t = health / _entity.MaxHealth;

        _healthSlider.SetValueWithoutNotify(health);
        _fillImage.color = Color.Lerp(_zeroColor, _fullColor, t);
    }
}