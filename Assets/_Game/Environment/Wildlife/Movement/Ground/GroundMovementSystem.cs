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
        void Stop();
    }

    internal sealed class GroundTraveler : IComponentData
    {
        private IGroundRoute _route;
        private HabitatSearch _search;
        private ActivityState<HabitatUse> _visit;
        private float _staySeconds;

        public HabitatUse CurrentActivity => _visit.Current;

        public GroundTraveler()
        {
        }

        public GroundTraveler(GroundSpecies species, HabitatUse activities, float staySeconds, IGroundRoute route)
        {
            _route = route;
            _staySeconds = staySeconds;
            _search = new HabitatSearch
            {
                Species = species,
                Uses = activities,
                Slots = 1
            };
        }

        public void Tick(HabitatRegistrySystem registry, ref HabitatReservation claim, ref LocalTransform pose, float dt)
        {
            pose.Position = _route.Position;
            pose.Rotation = _route.Rotation;
            if (!_route.Ready || (claim.Site != Entity.Null && !registry.Valid(_search, claim)))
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
                _search.Avoid = claim.Site;
                _search.PreferredUses = _search.Uses & ~claim.Area.Activities;
                registry.Release(ref claim);
            }
            if (claim.Site == Entity.Null)
            {
                if (!_visit.Ready(dt))
                {
                    return;
                }
                _search.Origin = pose.Position;
                if (!registry.Reserve(_search, ref claim, _route))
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
                _visit.Begin(_search.Uses & claim.Area.Activities);
                _visit.Arrive(_staySeconds);
                return;
            }
            if (!_route.Advancing(dt))
            {
                Cancel(registry, ref claim);
            }
        }

        private void Cancel(HabitatRegistrySystem registry, ref HabitatReservation claim)
        {
            if (claim.Site != Entity.Null)
            {
                _search.Avoid = claim.Site;
                _route.Stop();
                registry.Release(ref claim);
            }
            _visit.Complete(2);
        }
    }

    [UpdateAfter(typeof(HabitatRegistrySystem))]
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
            foreach (var (traveler, claim, pose) in SystemAPI.Query<GroundTraveler,
                RefRW<HabitatReservation>, RefRW<LocalTransform>>())
            {
                traveler.Tick(_registry, ref claim.ValueRW, ref pose.ValueRW, dt);
            }
        }
    }
}
