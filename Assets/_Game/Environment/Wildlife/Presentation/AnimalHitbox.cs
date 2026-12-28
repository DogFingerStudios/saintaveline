// AI: Bind one body collider to a versioned animal entity and deliver directional damage to that entity only.
using SaintAveline.Shared;
using Unity.Entities;
using UnityEngine;

namespace SaintAveline.Wildlife
{
    [DisallowMultipleComponent, RequireComponent(typeof(SphereCollider))]
    public sealed class AnimalHitbox : MonoBehaviour, IDamageable
    {
        public const int Layer = 11;
        public const int Mask = 1 << Layer;
        private SphereCollider _body;
        private World _world;
        private Entity _entity;

        public static AnimalHitbox Create(Transform bone, Vector3 center, float radius)
        {
            var body = new GameObject("Wildlife body") { layer = AnimalHitbox.Layer };
            body.transform.SetParent(bone, false);
            body.transform.position = center;
            var collider = body.AddComponent<SphereCollider>();
            collider.enabled = false;
            collider.isTrigger = true;
            collider.excludeLayers = ~0;
            collider.radius = radius / Mathf.Max(0.00001f, Mathf.Abs(body.transform.lossyScale.x));
            var hitbox = body.AddComponent<AnimalHitbox>();
            hitbox._body = collider;
            return hitbox;
        }

        public void Bind(World world, Entity entity)
        {
            _world = world;
            _entity = entity;
            if (!_body.enabled)
            {
                _body.enabled = true;
            }
        }

        public void Unbind()
        {
            _world = null;
            _entity = Entity.Null;
            if (_body && _body.enabled)
            {
                _body.enabled = false;
            }
        }

        private void OnDisable()
        {
            Unbind();
        }

        public float TakeDamage(float amount) => TakeDamage(amount, default);

        public float TakeDamage(float amount, ShotDirection direction)
        {
            if (!isActiveAndEnabled || amount <= 0 || _world == null || !_world.IsCreated || !_body.enabled)
            {
                return float.NaN;
            }
            var manager = _world.EntityManager;
            if (!manager.Exists(_entity) || !manager.HasComponent<AnimalDamage>(_entity))
            {
                Unbind();
                return float.NaN;
            }
            var damage = manager.GetComponentData<AnimalDamage>(_entity);
            if (!damage.Lethal)
            {
                damage.Direction = new Unity.Mathematics.float3(direction.X, direction.Y, direction.Z);
                damage.Hits++;
                damage.Total += amount;
                manager.SetComponentData(_entity, damage);
            }
            if (damage.Lethal)
            {
                Unbind();
            }
            return damage.Remaining;
        }
    }
}
