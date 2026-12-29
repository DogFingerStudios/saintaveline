// AI: HerdAuthoring restores routine controls, sets the schedule, territory and gait, owns one group entity and reuses scene animals before creating additional members.
using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.AI;
using Random = Unity.Mathematics.Random;

namespace SaintAveline.Wildlife
{
    [DefaultExecutionOrder(-40), DisallowMultipleComponent]
    public sealed class HerdAuthoring : AnimalGroupAuthoring<GroundSpecies>
    {
        [SerializeField, Min(0), Tooltip("Only herds and habitats with matching territory numbers can use each other. Zero is the default.")]
        private int _territory;
        [SerializeField] private GroundAnimal _memberPrefab;
        [SerializeField, InspectorName("Allowed Activities")] private HabitatUse _activities = ActivityDecision.Ground & ~HabitatUse.Drink;
        [SerializeField] private GroundActivity _activity;
        [SerializeField] private GroundGait _travelGait;
        public GroundGait TravelGait
        {
            get => _travelGait;
            set
            {
                _travelGait = value;
                _dirty = true;
            }
        }

        [SerializeField, Min(0), Tooltip("Zero keeps each member's own visit duration.")]
        private float _staySeconds;
        private readonly List<GroundAnimal> _members = new List<GroundAnimal>();
        private World _world;
        private bool _dirty;
        private AnimalGroup _group;

        public int Territory => _territory;
        public int Count
        {
            get => _count;
            set
            {
                _count = math.max(0, value);
                _dirty = true;
            }
        }

        public GroundActivity Activity
        {
            get => _activity;
            set
            {
                _activity = value;
                _dirty = true;
            }
        }

        public Entity Owner { get; private set; }
        internal GroundSpecies Species => _species;
        protected override float StaySeconds => math.max(0, _staySeconds);
        protected override bool Scheduled => _activity == GroundActivity.Scheduled;
        protected override ActivityDecision Decision => ActivityDecision.ForGround(_activities, _activity);
        protected override GroupSettings SpeciesSettings => _species.GroupSettings;

        private void Reset()
        {
            _count = 4;
            _radius = 8;
        }

        private void OnEnable()
        {
            using var startup = SaintAveline.Shared.StartupProfile.Measure("HerdAuthoring.OnEnable");
            _world = World.DefaultGameObjectInjectionWorld;
            if (!_species || _world == null || !_world.IsCreated)
            {
                Debug.LogError("Herd Authoring needs a ground species and an active ECS world.", this);
                enabled = false;
                return;
            }

            Owner = _world.EntityManager.CreateEntity(typeof(AnimalGroup));
            _members.Clear();
            foreach (Transform child in transform)
            {
                if (child.TryGetComponent<GroundAnimal>(out var member))
                {
                    _members.Add(member);
                }
            }
            Apply();
            RoutineCheckpoint.Restored += RestoreControls;
        }

        private void RestoreControls(World world)
        {
            if (_world == world && world.EntityManager.Exists(Owner))
            {
                _group = world.EntityManager.GetComponentData<AnimalGroup>(Owner);
                _activities = _group.Decision.Allowed;
                _activity = _group.Plan.Enabled ? GroundActivity.Scheduled : (GroundActivity)_group.Decision.Command;
            }
        }

        private void OnValidate()
        {
            _dirty = true;
        }

        private void Update()
        {
            if (_dirty && _species)
            {
                Apply();
            }
        }

        private void Apply()
        {
            _dirty = false;
            int previousCount = _group.Population.Count;
            var next = BuildGroup(transform.position);
            next.Territory = _territory;
            bool rebind = _group.Population.Seed != 0 && (!_group.Species.Equals(next.Species) ||
                _group.Population.Seed != next.Population.Seed ||
                _group.Settings.SolitaryChance != next.Settings.SolitaryChance);
            _group = next;
            _world.EntityManager.SetComponentData(Owner, next);
            int count = next.Population.Count;
            while (_members.Count < count)
            {
                if (!_memberPrefab || !TrySpawnPosition(_members.Count, out var position))
                {
                    Debug.LogWarning("Assign a ground prefab and allow enough walkable space in Radius.", this);
                    break;
                }
                var member = Instantiate(_memberPrefab, position, transform.rotation, transform);
                _members.Add(member);
            }
            for (int i = 0; i < _members.Count; i++)
            {
                var member = _members[i];
                if (!member)
                {
                    continue;
                }
                if (i >= count || i >= previousCount)
                {
                    member.gameObject.SetActive(i < count);
                }
                if (i < count && member.isActiveAndEnabled)
                {
                    member.Join(this, rebind);
                }
            }
        }

        private bool TrySpawnPosition(int slot, out Vector3 position)
        {
            var random = Random.CreateFromIndex(_group.Population.Seed + (uint)slot);
            var agent = _memberPrefab.GetComponent<NavMeshAgent>();
            var filter = _species.Filter(agent);
            for (int attempt = 0; attempt < 24; attempt++)
            {
                float2 offset = random.NextFloat2Direction() * (math.sqrt(random.NextFloat()) * _radius);
                Vector3 point = transform.position + new Vector3(offset.x, 0, offset.y);
                if (NavMesh.SamplePosition(point, out var hit, 2, filter) && HasSpace(hit.position))
                {
                    position = hit.position;
                    return true;
                }
            }
            position = default;
            return false;
        }

        private bool HasSpace(Vector3 point)
        {
            float spacing = _group.Settings.PersonalSpace;
            foreach (var member in _members)
            {
                if (member && (point - member.transform.position).sqrMagnitude < spacing * spacing)
                {
                    return false;
                }
            }
            return true;
        }

        private void OnDisable()
        {
            RoutineCheckpoint.Restored -= RestoreControls;
            foreach (var member in _members)
            {
                if (member)
                {
                    member.Leave();
                    if (gameObject.activeInHierarchy)
                    {
                        member.gameObject.SetActive(false);
                    }
                }
            }
            if (_world != null && _world.IsCreated && _world.EntityManager.Exists(Owner))
            {
                _world.EntityManager.DestroyEntity(Owner);
            }
            Owner = Entity.Null;
            _group = default;
        }
    }
}
