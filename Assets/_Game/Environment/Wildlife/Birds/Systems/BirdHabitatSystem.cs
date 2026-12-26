// AI: BirdHabitatSystem reserves a destination for a flock and waits for visits to finish.
using System.Collections.Generic;
using SaintAveline.Wildlife;
using Unity.Entities;
using Unity.Mathematics;

namespace SaintAveline.Birds
{
    internal struct BirdHabitatPlan : IComponentData
    {
        public double ReconsiderAt;
        public bool Visited;
    }

    [UpdateAfter(typeof(HabitatRegistrySystem))]
    [UpdateAfter(typeof(BirdSpawnSystem))]
    [UpdateBefore(typeof(BirdVisitSystem))]
    public partial class BirdHabitatSystem : SystemBase
    {
        private HabitatRegistrySystem _registry;
        private readonly HashSet<Entity> _visiting = new HashSet<Entity>();
        private readonly Dictionary<Entity, HabitatUse> _requests = new Dictionary<Entity, HabitatUse>();
        private double _nextCheck;

        protected override void OnCreate()
        {
            RequireForUpdate<BirdHabitatPlan>();
            _registry = World.GetOrCreateSystemManaged<HabitatRegistrySystem>();
        }

        protected override void OnUpdate()
        {
            double now = SystemAPI.Time.ElapsedTime;
            if (now < _nextCheck || SystemAPI.Time.DeltaTime <= 0)
            {
                return;
            }
            _nextCheck = now + 0.5;
            _visiting.Clear();
            _requests.Clear();
            foreach (var (animal, intent) in SystemAPI.Query<RefRO<Animal>, RefRO<BirdIntent>>())
            {
                Entity owner = animal.ValueRO.Population;
                ref readonly var state = ref intent.ValueRO.State;
                if (state.Active)
                {
                    _visiting.Add(owner);
                }
                if (state.HasRequest)
                {
                    _requests.TryAdd(owner, state.Pending.Use);
                }
            }
            foreach (var (settings, group, plan, claim, owner) in SystemAPI.Query<RefRO<BirdSpawner>, RefRO<AnimalGroup>,
                RefRW<BirdHabitatPlan>, RefRW<HabitatReservation>>().WithEntityAccess())
            {
                UpdateDestination(owner, settings.ValueRO, group.ValueRO, ref plan.ValueRW, ref claim.ValueRW, now);
            }
        }

        private void UpdateDestination(Entity owner, in BirdSpawner area, in AnimalGroup group, ref BirdHabitatPlan plan,
            ref HabitatReservation claim, double now)
        {
            bool busy = _visiting.Contains(owner);
            plan.Visited |= busy;
            bool requested = _requests.TryGetValue(owner, out var use);
            float3 origin = claim.Site == Entity.Null ? area.Center : claim.Area.Center;
            var search = group.Search(origin, area.Count, requested ? use : null);
            // AI: An unavailable individual request stays queued without blocking the rest of the flock.
            if (requested && _registry.Find(search, claim) == Entity.Null)
            {
                requested = false;
                search.Uses = group.Uses;
            }
            bool valid = _registry.Valid(search, claim);
            bool rotate = !requested && area.Visits.Activity == BirdActivity.Automatic;
            if (valid && (now < plan.ReconsiderAt || (!rotate && plan.Visited)))
            {
                claim.Open = true;
                return;
            }

            // AI: Stop admitting visits and let birds already on the ground finish before moving the guide.
            claim.Open = false;
            if (busy)
            {
                return;
            }
            if (valid)
            {
                search.PreferAlternative(claim.Site, claim.Area.Activities);
            }
            if (!_registry.Reserve(search, ref claim))
            {
                return;
            }

            float trip = math.distance(origin, claim.Area.Center) / area.Speed.x;
            plan.ReconsiderAt = now + trip + math.max(group.StaySeconds, area.Visits.FlightSeconds.y);
            plan.Visited = false;
        }
    }
}
