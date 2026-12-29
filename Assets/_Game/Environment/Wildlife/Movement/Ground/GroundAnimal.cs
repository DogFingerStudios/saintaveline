// AI: GroundAnimal restores standalone commands and connects individual needs, a schedule, body hitboxes, directional collapse, model, grazing cycle, posture and NavMeshAgent to one wildlife entity.
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.AI;

namespace SaintAveline.Wildlife
{
    [DisallowMultipleComponent, RequireComponent(typeof(NavMeshAgent))]
    public sealed class GroundAnimal : AnimalBody
    {
        [System.Serializable]
        private struct BodyRegion
        {
            public string Bone;
            public Vector3 Center;
            [Min(0.01f)] public float Radius;
        }

        [SerializeField] private BodyRegion[] _hitRegions = System.Array.Empty<BodyRegion>();
        [SerializeField] private GroundSpecies _species;
        [SerializeField, Tooltip("Use this animal’s Activities instead of the herd selection.")]
        private bool _overrideActivities;
        [SerializeField] private HabitatUse _activities = HabitatUse.Feed | HabitatUse.Rest;
        [SerializeField] private GroundActivity _activity;
        [SerializeField, Tooltip("Standalone animals only. Herd members use the herd travel gait.")]
        private GroundGait _travelGait;
        private HerdAuthoring _herd;
        internal GroundSpecies Species { get; private set; }
        private GroundGait TravelGait => _herd ? _herd.TravelGait : _travelGait;
        private ActivityDecision Decision => ActivityDecision.ForGround(_activities, _activity);
        private HabitatUse? Override => _overrideActivities && !_standalone && _activity != GroundActivity.Scheduled
            ? Decision.Choices : null;
        private SchedulePlan Plan => new SchedulePlan
        {
            Asset = Species.DefaultSchedule,
            Enabled = _activity == GroundActivity.Scheduled
        };
        private GroundPosture _posture;
        private bool _retired;
        internal Entity MemberEntity => _retired ? Entity.Null : _entity;
        [SerializeField, Min(0.1f)] private float _staySeconds = 10;
        [SerializeField, Min(0.1f)] private float _sampleDistance = 2;
        private bool _standalone;
        private World _world;
        private Entity _entity;
        private NavMeshRoute _route;
        private GroundTraveler _traveler;

        internal float FeedWeight => _traveler?.FeedWeight ?? 0;
        public HabitatUse CurrentActivity => _traveler?.CurrentActivity ?? HabitatUse.None;

        protected override AnimalHitbox[] CreateHitboxes()
        {
            var bones = GetComponentsInChildren<Transform>(true);
            var hitboxes = new System.Collections.Generic.List<AnimalHitbox>(_hitRegions.Length);
            foreach (var region in _hitRegions)
            {
                var bone = System.Array.Find(bones, candidate => candidate.name == region.Bone);
                if (!bone)
                {
                    Debug.LogWarning($"[Wildlife] {name} cannot attach a hitbox. Missing bone {region.Bone}.", this);
                    continue;
                }
                hitboxes.Add(AnimalHitbox.Create(bone, bone.TransformPoint(region.Center), region.Radius));
            }
            if (hitboxes.Count == 0)
            {
                var agent = GetComponent<NavMeshAgent>();
                hitboxes.Add(AnimalHitbox.Create(transform, transform.position + transform.up * (agent.height * 0.5f),
                    Mathf.Min(agent.radius, agent.height * 0.5f)));
            }
            return hitboxes.ToArray();
        }

        private void LateUpdate()
        {
            BindHitboxes(_world, MemberEntity);
        }

        private void OnEnable()
        {
            using var startup = SaintAveline.Shared.StartupProfile.Measure("GroundAnimal.OnEnable");
            if (_retired)
            {
                _retired = false;
                GetComponent<NavMeshAgent>().enabled = true;
            }
            var herd = transform.parent ? transform.parent.GetComponent<HerdAuthoring>() : null;
            Join(herd, false);
        }

        internal void Join(HerdAuthoring herd, bool rebind)
        {
            if (_retired || (herd && herd.Owner == Entity.Null))
            {
                return;
            }
            if (_entity != Entity.Null && !rebind)
            {
                _route.Speed = Species.Speed(TravelGait);
                return;
            }
            Leave();
            _world = World.DefaultGameObjectInjectionWorld;
            GroundSpecies species = herd ? herd.Species : _species;
            if (!species || _world == null || !_world.IsCreated)
            {
                Debug.LogError("Ground Animal requires a ground species and an active ECS world.", this);
                enabled = false;
                return;
            }

            var agent = GetComponent<NavMeshAgent>();
            _herd = herd;
            Species = species;
            species.Configure(agent);
            var manager = _world.EntityManager;
            _entity = manager.CreateEntity(typeof(Animal), typeof(HabitatReservation), typeof(LocalTransform), typeof(GroupMember), typeof(AnimalDamage));
            _standalone = !herd;
            Entity owner = herd ? herd.Owner : _entity;
            int slot = herd ? transform.GetSiblingIndex() : 0;
            _route = new NavMeshRoute(agent, _sampleDistance, slot)
            {
                Speed = species.Speed(TravelGait)
            };
            if (!herd)
            {
                RoutineCheckpoint.Restored += RestoreControls;
                manager.AddComponentData(owner, new AnimalGroup
                {
                    Population = new AnimalPopulation { Count = 1, Center = transform.position, Seed = 1 },
                    Species = species,
                    Needs = species.Needs,
                    Decision = Decision,
                    Plan = Plan,
                    Settings = species.GroupSettings
                });
            }
            var group = manager.GetComponentData<AnimalGroup>(owner);
            var random = Unity.Mathematics.Random.CreateFromIndex(group.Population.Seed + (uint)slot);
            var member = group.Member(owner, _entity, transform.position, random.NextFloat());
            member.Sample.Solitary |= !herd;
            manager.SetComponentData(_entity, species.CreateDamage());
            manager.AddComponentData(_entity, new GroundBody { Visual = this });
            manager.AddComponentData(_entity, new AnimalThreat { Settings = species.Threats });
            manager.AddComponentData(_entity, AnimalNeeds.Create(group.Population.Seed, slot));
            manager.SetComponentData(_entity, member);
            manager.SetComponentData(_entity, new Animal { Population = owner, Slot = slot });
            manager.SetComponentData(_entity, LocalTransform.FromPositionRotation(transform.position, transform.rotation));
            manager.SetComponentData(_entity, new HabitatReservation { Managed = true });
            _traveler = new GroundTraveler(_staySeconds, _route, Override,
                GetComponent<GroundPosture>(), new GrazingCycle(species.Grazing, random), slot, species.Speed(GroundGait.Run));
            manager.AddComponentData(_entity, _traveler);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (_traveler != null)
            {
                _traveler.ActivityOverride = Override;
                _refresh = _standalone;
            }
        }

        private bool _refresh;

        private void Update()
        {
            if (_refresh && _traveler != null && _standalone)
            {
                _refresh = false;
                _route.Speed = Species.Speed(TravelGait);
                var manager = _world.EntityManager;
                var group = manager.GetComponentData<AnimalGroup>(_entity);
                group.Decision = Decision;
                group.Plan = Plan;
                manager.SetComponentData(_entity, group);
            }
        }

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
            Leave();
        }

        private void RestoreControls(World world)
        {
            if (_world == world && world.EntityManager.Exists(_entity))
            {
                var group = world.EntityManager.GetComponentData<AnimalGroup>(_entity);
                _activities = group.Decision.Allowed;
                _activity = group.Plan.Enabled ? GroundActivity.Scheduled : (GroundActivity)group.Decision.Command;
            }
        }

        internal void Retire(in DeathImpact impact)
        {
            _posture = GetComponent<GroundPosture>();
            _posture?.BeginCollapse(impact.Roll, impact.Pitch);
            _retired = true;
            StopLiving();
            GetComponent<NavMeshAgent>().enabled = false;
        }

        internal bool Collapse(float dt)
        {
            return !_posture || !_posture.isActiveAndEnabled || _posture.Collapse(dt);
        }

        internal void Recycle()
        {
            // AI: The death system owns final destruction of the ECS body.
            _entity = Entity.Null;
            gameObject.SetActive(false);
        }

        private void StopLiving()
        {
            ReleaseHitboxes();
            RoutineCheckpoint.Restored -= RestoreControls;
            _route?.Stop();
            _route = null;
            _traveler = null;
        }

        internal void Leave()
        {
            _traveler?.ResetPose();
            StopLiving();
            _posture?.ResetPose();
            if (_world != null && _world.IsCreated && _world.EntityManager.Exists(_entity))
            {
                _world.EntityManager.DestroyEntity(_entity);
            }
            _entity = Entity.Null;
        }
    }
}
