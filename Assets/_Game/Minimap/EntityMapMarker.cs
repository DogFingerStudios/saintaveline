// AI: Share health notifications and death visibility across characters and powered vehicles.
using UnityEngine;

public abstract class EntityMapMarker<T> : MapMarker where T : GameEntity
{
    [SerializeField] private bool _hideWhenDead = true;
    [Tooltip("Fraction of maximum health. Zero disables health alerts.")]
    [SerializeField, Range(0f, 1f)] private float _lowHealthThreshold = .25f;
    private bool _lowHealth;
    protected T Entity { get; private set; }

    public override bool IsVisible => base.IsVisible && Entity && (!_hideWhenDead || Entity.IsAlive);
    protected override bool IsAlert => base.IsAlert || _lowHealth;

    protected override void OnEnable()
    {
        Entity = GetComponentInParent<T>();
        if (Entity)
        {
            Entity.OnHealthChanged += HealthChanged;
            HealthChanged(Entity.Health);
        }
        base.OnEnable();
    }

    protected override void OnDisable()
    {
        if (Entity)
        {
            Entity.OnHealthChanged -= HealthChanged;
        }
        base.OnDisable();
    }

    private void HealthChanged(float health)
    {
        _lowHealth = _lowHealthThreshold > 0 && health <= Entity.MaxHealth * _lowHealthThreshold;
    }
}
