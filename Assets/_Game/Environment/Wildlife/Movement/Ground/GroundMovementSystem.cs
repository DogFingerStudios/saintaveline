// AI: GroundMovementSystem updates individual travelers. GroundTraveler coordinates individual needs, scheduled visits, alert pauses, grazing and movement states with ECS claims.
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SaintAveline.Wildlife
{
    internal interface IGroundRoute : IHabitatRoute
    {
        float3 Position { get; }
        quaternion Rotation { get; }
        bool Ready { get; }
        bool TryEscape(float3 target, float speed);
        bool TryStep(in WildlifeHabitat patch, float3 target, float speed);
        bool Arrived(in WildlifeHabitat area);
        bool Advancing(float deltaTime);
        void Steer(in GroupSteering steering, float deltaTime);
        void ReportWait(HabitatRegistrySystem registry, HabitatUse uses, in HabitatReservation claim, string reason, bool escape = false);
        void Face(float3 target, float dt);
        void Stop();
    }

    internal sealed partial class GroundTraveler : IComponentData
    {
        private IGroundRoute _route;
        private readonly GroundPosture _posture;
        private bool HasPosture => _posture && _posture.isActiveAndEnabled;
        private bool NeedsToStand => HasPosture && !_posture.Standing;
        public HabitatUse? ActivityOverride { get; set; }
        private HabitatUse _uses;
        private HabitatUse _need;

        internal void EvaluateNeeds(ref AnimalNeeds needs, in AnimalGroup group, in GroupMember member, float dt)
        {
            var activity = _watching || Traveling || (HasPosture && !_posture.Settled) ? HabitatUse.None : CurrentActivity;
            needs.Advance(group.Needs, activity, math.length(member.Sample.Velocity.xz) / 5, dt);
            needs.Decide(group, ActivityOverride.HasValue);
            _need = needs.Request;
        }
        private Entity _previous;
        private HabitatUse _previousUses;
        private ActivityState<HabitatUse> _visit;
        private GrazingCycle _grazing;
        private readonly int _slot;
        private SchedulePlan.MemberClock _memberClock;
        private float _staySeconds;
        private uint _sequence;
        public string WaitingReason { get; private set; }

        internal AnimalActivityState Activity => AnimalActivityState.For(_visit.Current);
        public HabitatUse CurrentActivity => _visit.Current;

        public GroundTraveler()
        {
        }

        public GroundTraveler(float staySeconds, IGroundRoute route, HabitatUse? activityOverride = null,
            GroundPosture posture = null, GrazingCycle grazing = default, int slot = 0, float runSpeed = 5)
        {
            _runSpeed = runSpeed;
            _slot = slot;
            _grazing = grazing;
            _route = route;
            _posture = posture;
            _staySeconds = staySeconds;
            ActivityOverride = activityOverride;
        }

        public void Tick(HabitatRegistrySystem registry, in AnimalGroup group, in GroupMember member,
            ref HabitatReservation claim, ref LocalTransform pose, float dt)
        {
            UpdateVisit(registry, group, member, ref claim, ref pose, dt);
            if (HasPosture)
            {
                _posture.Advance(Activity.PostureTarget, dt);
            }
        }

        public void ResetPose()
        {
            if (_posture)
            {
                _posture.ResetPose();
            }
        }

        private AnimalActivityState Choose(HabitatUse choices)
        {
            return AnimalActivityState.For(ActivityDecision.Choose(choices, _sequence));
        }

        private void BeginVisit(AnimalActivityState next, float duration)
        {
            EndVisit(0);
            _sequence++;
            next.Enter(ref _visit, duration);
            _grazing.Pause();
        }

        private void EndVisit(float delay)
        {
            if (_visit.Active)
            {
                StopTravel();
                Activity.Exit(ref _visit);
            }
            _visit.Wait(delay);
        }

        private void UpdateVisit(HabitatRegistrySystem registry, in AnimalGroup group, in GroupMember member,
            ref HabitatReservation claim, ref LocalTransform pose, float dt)
        {
            pose.Position = _route.Position;
            pose.Rotation = _route.Rotation;
            HabitatUse? request = _need == HabitatUse.None ? ActivityOverride : _need;
            var search = group.Search(pose.Position, 1, request);
            float duration = group.StaySeconds > 0 ? group.StaySeconds : _staySeconds;
            if (group.Plan.Enabled && !request.HasValue)
            {
                var window = _memberClock.Read(group, _slot);
                search.Uses = window.Current;
                search.ShelterPreference = window.ShelterPreference;
                duration = math.max(duration, window.MinimumStaySeconds);
            }
            if (!_route.Ready)
            {
                Report(registry, search.Uses, claim, "Off the NavMesh");
                Cancel(registry, ref claim);
                return;
            }
            if (_uses != search.Uses || (claim.Open && !_visit.Active && claim.Site != Entity.Null))
            {
                // AI: Hold the resting place through wake-up. A new rest request can reverse the transition.
                if (claim.Open && claim.Site != Entity.Null && claim.Area.Contains(pose.Position))
                {
                    var next = Choose(search.Uses & claim.Area.Activities);
                    if (next.CanStay(search.Uses) && registry.Valid(search, claim))
                    {
                        _uses = search.Uses;
                        BeginVisit(next, duration);
                        return;
                    }
                    if (NeedsToStand)
                    {
                        EndVisit(0);
                        return;
                    }
                }
                Cancel(registry, ref claim, 0);
                _uses = search.Uses;
                WaitingReason = null;
            }
            if (_uses == HabitatUse.None)
            {
                Report(registry, search.Uses, claim, "No permitted activity");
                return;
            }
            if (claim.Site != Entity.Null && !registry.Valid(search, claim))
            {
                Report(registry, search.Uses, claim, "Site unavailable");
                Cancel(registry, ref claim);
                return;
            }
            if (_visit.Active)
            {
                if (claim.Area.Contains(pose.Position))
                {
                    if (_need != HabitatUse.None || !Activity.Finished(ref _visit, _posture, dt))
                    {
                        Activity.DuringVisit(this, claim.Area, member.Steering, dt);
                        return;
                    }
                    // AI: Renew a fixed resting visit in place when there is no alternative site.
                    search.PreferAlternative(claim.Site, claim.Area.Activities);
                    if (Activity.CanStay(_uses) && registry.Find(search, claim) == claim.Site)
                    {
                        BeginVisit(Choose(_uses & claim.Area.Activities), duration);
                        return;
                    }
                }
                EndVisit(0);
                _previous = claim.Site;
                _previousUses = claim.Area.Activities;
                registry.Release(ref claim);
            }
            _movement.Tick(this, registry, search, member.Steering, ref claim, duration, dt);
        }

        private void Report(HabitatRegistrySystem registry, HabitatUse uses, in HabitatReservation claim, string reason)
        {
            WaitingReason = reason;
            _route.ReportWait(registry, uses, claim, reason);
        }

        private void Cancel(HabitatRegistrySystem registry, ref HabitatReservation claim, float delay = 2)
        {
            if (claim.Site != Entity.Null)
            {
                _previous = claim.Site;
                registry.Release(ref claim);
            }
            StopTravel();
            EndVisit(delay);
        }
    }

    [UpdateAfter(typeof(HabitatRegistrySystem))]
    [UpdateBefore(typeof(GroupSteeringSystem))]
    public partial class GroundMovementSystem : SystemBase
    {
        private HabitatRegistrySystem _registry;

        protected override void OnCreate()
        {
            _registry = World.GetOrCreateSystemManaged<HabitatRegistrySystem>();
        }

        protected override void OnUpdate()
        {
            float dt = SystemAPI.Time.DeltaTime;
            if (dt <= 0)
            {
                return;
            }
            var groups = SystemAPI.GetComponentLookup<AnimalGroup>(true);
            foreach (var (traveler, member, claim, pose, needs, threat) in SystemAPI.Query<GroundTraveler, RefRO<GroupMember>,
                RefRW<HabitatReservation>, RefRW<LocalTransform>, RefRW<AnimalNeeds>, RefRO<AnimalThreat>>())
            {
                var group = groups[member.ValueRO.Sample.Population];
                traveler.EvaluateNeeds(ref needs.ValueRW, group, member.ValueRO, dt);
                if (traveler.React(_registry, threat.ValueRO, ref claim.ValueRW, ref pose.ValueRW, dt))
                {
                    continue;
                }
                traveler.Tick(_registry, group, member.ValueRO, ref claim.ValueRW, ref pose.ValueRW, dt);
            }
        }
    }
}
