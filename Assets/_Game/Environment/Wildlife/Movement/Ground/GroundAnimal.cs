// AI: GroundAnimal connects a scene model and its NavMeshAgent to one wildlife entity.
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.AI;

namespace SaintAveline.Wildlife
{
    [DisallowMultipleComponent, RequireComponent(typeof(NavMeshAgent))]
    public sealed class GroundAnimal : MonoBehaviour
    {
        [SerializeField] private GroundSpecies _species;
        [SerializeField] private HabitatUse _activities = HabitatUse.Feed | HabitatUse.Rest;
        [SerializeField, Min(0.1f)] private float _staySeconds = 10;
        [SerializeField, Min(0.1f)] private float _sampleDistance = 2;
        private World _world;
        private Entity _entity;
        private NavMeshRoute _route;
        private GroundTraveler _traveler;

        public HabitatUse CurrentActivity => _traveler?.CurrentActivity ?? HabitatUse.None;

        private void OnEnable()
        {
            _world = World.DefaultGameObjectInjectionWorld;
            if (!_species || _world == null || !_world.IsCreated)
            {
                Debug.LogError("Ground Animal requires a ground species and an active ECS world.", this);
                enabled = false;
                return;
            }

            var agent = GetComponent<NavMeshAgent>();
            _species.Configure(agent);
            _route = new NavMeshRoute(agent, _sampleDistance);
            var manager = _world.EntityManager;
            _entity = manager.CreateEntity(typeof(Animal), typeof(HabitatReservation), typeof(LocalTransform));
            manager.SetComponentData(_entity, new Animal { Population = _entity });
            manager.SetComponentData(_entity, LocalTransform.FromPositionRotation(transform.position, transform.rotation));
            manager.SetComponentData(_entity, new HabitatReservation { Managed = true });
            _traveler = new GroundTraveler(_species, _activities, _staySeconds, _route);
            manager.AddComponentData(_entity, _traveler);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (_route == null || !_route.Ready)
            {
                return;
            }
            var agent = GetComponent<NavMeshAgent>();
            if (!agent.hasPath)
            {
                return;
            }
            var corners = agent.path.corners;
            Color previous = Gizmos.color;
            Gizmos.color = Color.cyan;
            for (int i = 1; i < corners.Length; i++)
            {
                Gizmos.DrawLine(corners[i - 1] + Vector3.up * 0.15f, corners[i] + Vector3.up * 0.15f);
            }
            Gizmos.color = previous;
        }
#endif

        private void OnDisable()
        {
            _route?.Stop();
            _route = null;
            _traveler = null;
            if (_world != null && _world.IsCreated && _world.EntityManager.Exists(_entity))
            {
                _world.EntityManager.DestroyEntity(_entity);
            }
            _entity = Entity.Null;
        }
    }
}
