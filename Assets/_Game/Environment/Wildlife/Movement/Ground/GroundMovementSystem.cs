// AI: GroundMovementSystem updates individual travelers. GroundTraveler manages reservations, visits and retries.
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
        bool Arrived(in WildlifeHabitat area);
        bool Advancing(float deltaTime);
        void Steer(in GroupSteering steering, float deltaTime);
        void Stop();
    }

    internal sealed class GroundTraveler : IComponentData
    {
        private IGroundRoute _route;
        public HabitatUse? ActivityOverride { get; set; }
        private HabitatUse _uses;
        private Entity _previous;
        private HabitatUse _previousUses;
        private ActivityState<HabitatUse> _visit;
        private float _staySeconds;

        public HabitatUse CurrentActivity => _visit.Current;

        public GroundTraveler()
        {
        }

        public GroundTraveler(float staySeconds, IGroundRoute route, HabitatUse? activityOverride = null)
        {
            _route = route;
            _staySeconds = staySeconds;
            ActivityOverride = activityOverride;
        }

        public void Tick(HabitatRegistrySystem registry, in AnimalGroup group, in GroupMember member,
            ref HabitatReservation claim, ref LocalTransform pose, float dt)
        {
            pose.Position = _route.Position;
            pose.Rotation = _route.Rotation;
            var search = group.Search(pose.Position, 1, ActivityOverride);
            if (!_route.Ready)
            {
                Cancel(registry, ref claim);
                return;
            }
            if (_uses != search.Uses)
            {
                Cancel(registry, ref claim);
                _uses = search.Uses;
                _visit.Wait(0);
            }
            if (claim.Site != Entity.Null && !registry.Valid(search, claim))
            {
                Cancel(registry, ref claim);
                return;
            }
            if (_visit.Active)
            {
                if (claim.Area.Contains(pose.Position) && !_visit.Advance(dt))
                {
                    return;
                }
                _visit.Complete(0);
                _previous = claim.Site;
                _previousUses = claim.Area.Activities;
                registry.Release(ref claim);
            }
            if (claim.Site == Entity.Null)
            {
                if (!_visit.Ready(dt))
                {
                    return;
                }
                search.PreferAlternative(_previous, _previousUses);
                // AI: Favor nearby group members while leaving the actual path to the navigation agent.
                search.Origin += member.Steering.Social + member.Steering.Separation;
                if (!registry.Reserve(search, ref claim, _route))
                {
                    _visit.Wait(2);
                    return;
                }
                claim.Open = false;
            }
            if (_route.Arrived(claim.Area))
            {
                _route.Stop();
                claim.Open = true;
                _visit.Begin(search.Uses & claim.Area.Activities);
                _visit.Arrive(group.StaySeconds > 0 ? group.StaySeconds : _staySeconds);
                return;
            }
            if (!_route.Advancing(dt))
            {
                Cancel(registry, ref claim);
                return;
            }
            _route.Steer(member.Steering, dt);
        }

        private void Cancel(HabitatRegistrySystem registry, ref HabitatReservation claim)
        {
            if (claim.Site != Entity.Null)
            {
                _previous = claim.Site;
                _route.Stop();
                registry.Release(ref claim);
            }
            _visit.Complete(2);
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
            foreach (var (traveler, member, claim, pose) in SystemAPI.Query<GroundTraveler, RefRO<GroupMember>,
                RefRW<HabitatReservation>, RefRW<LocalTransform>>())
            {
                var group = groups[member.ValueRO.Sample.Population];
                traveler.Tick(_registry, group, member.ValueRO, ref claim.ValueRW, ref pose.ValueRW, dt);
            }
        }
    }
}
