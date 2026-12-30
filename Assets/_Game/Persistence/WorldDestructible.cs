// AI: Give a placed prop damageable health and preserve its destroyed state without replaying hits.
using SaintAveline.Shared;
using UnityEngine;

namespace SaintAveline.Persistence
{
    [DisallowMultipleComponent]
    public sealed class WorldDestructible : MonoBehaviour, IWorldObject, IDamageable
    {
        [SerializeField, HideInInspector] private string _worldId;
        [SerializeField, Min(0.01f)] private float _health = 100f;
        public string WorldId => _worldId;
        public float Health => _health;

        public float TakeDamage(float amount, ShotDirection direction) => TakeDamage(amount);

        public float TakeDamage(float amount)
        {
            if (amount > 0 && float.IsFinite(amount))
            {
                SetHealth(Mathf.Max(0, _health - amount));
            }
            return _health;
        }

        private void SetHealth(float health)
        {
            bool destroyed = _health == 0;
            _health = health;
            if (destroyed != (_health == 0))
            {
                gameObject.SetActive(_health > 0);
            }
        }

        public WorldValue ReadValue() => new() { Kind = WorldValue.Category.Durability, Value = _health };
        public void ApplyValue(WorldValue value) => SetHealth(value.Value);
    }
}
