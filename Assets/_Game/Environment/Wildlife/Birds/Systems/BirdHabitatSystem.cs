// AI: BirdHabitatSystem refreshes destinations on time changes, updates individual needs and plans trips to scheduled habitats for critical needs and upcoming routines.
using SaintAveline.Shared;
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
        public HabitatUse Early;
        public float LeadSeconds;
        public HabitatUse Serving;
        public DispersalPhase Phase;
    }

    [UpdateAfter(typeof(HabitatRegistrySystem))]
    [UpdateAfter(typeof(BirdSpawnSystem))]
    [UpdateBefore(typeof(BirdVisitSystem))]
    public partial class BirdHabitatSystem : SystemBase
    {
        private HabitatRegistrySystem _registry;
        private readonly HashSet<Entity> _visiting = new HashSet<Entity>();
        private readonly Dictionary<Entity, HabitatUse> _requests = new Dictionary<Entity, HabitatUse>();
        private static readonly HabitatUse[] _responses = { HabitatUse.Feed, HabitatUse.Drink, HabitatUse.Rest, HabitatUse.Sleep };
        private readonly Dictionary<Entity, int4> _votes = new Dictionary<Entity, int4>();
        private double _nextCheck;
        private uint _revision;

        protected override void OnCreate()
        {
            RequireForUpdate<BirdIntent>();
            _registry = World.GetOrCreateSystemManaged<HabitatRegistrySystem>();
        }

        protected override void OnUpdate()
        {
            double now = SystemAPI.Time.ElapsedTime;
            bool refresh = _revision != GameClock.CurrentRevision;
            if ((!refresh && now < _nextCheck) || SystemAPI.Time.DeltaTime <= 0)
            {
                return;
            }
            _revision = GameClock.CurrentRevision;
            float dt = _nextCheck == 0 ? SystemAPI.Time.DeltaTime : (float)(now - _nextCheck + 0.5);
            _nextCheck = now + 0.5;
            _visiting.Clear();
            _requests.Clear();
            _votes.Clear();
            foreach (var (animal, intent) in SystemAPI.Query<RefRO<Animal>, RefRO<BirdIntent>>())
            {
                if (intent.ValueRO.State.Active)
                {
                    _visiting.Add(animal.ValueRO.Group);
                }
            }
            UpdateMembership();
            var groups = SystemAPI.GetComponentLookup<AnimalGroup>(true);
            var spawners = SystemAPI.GetComponentLookup<BirdSpawner>(true);
            var threats = SystemAPI.GetComponentLookup<AnimalThreat>(true);
            var perched = SystemAPI.GetComponentLookup<BirdPerched>(true);
            foreach (var (animal, intent, needs, flight, entity) in SystemAPI.Query<RefRO<Animal>, RefRW<BirdIntent>,
                RefRW<AnimalNeeds>, RefRO<BirdVelocity>>().WithEntityAccess())
            {
                Entity owner = animal.ValueRO.Group;
                ref readonly var state = ref intent.ValueRO.State;
                var group = groups[animal.ValueRO.Population];
                bool landed = !threats[entity].Active && perched.IsComponentEnabled(entity);
                float effort = landed ? 0 : flight.ValueRO.Gliding ? 0.4f : 1;
                needs.ValueRW.Advance(group.Needs, landed ? state.Current.Use : HabitatUse.None, effort, dt);
                needs.ValueRW.Decide(group, state.HasRequest || intent.ValueRO.IndividualVisit);
                var need = needs.ValueRO.Request;
                intent.ValueRW.Need = need;
                if (threats[entity].Active)
                {
                    continue;
                }
                if (need != HabitatUse.None)
                {
                    _votes.TryGetValue(owner, out var counts);
                    int index = System.Array.IndexOf(_responses, need);
                    if (index >= 0)
                    {
                        counts[index]++;
                    }
                    _votes[owner] = counts;
                }
                if (state.HasRequest)
                {
                    _requests.TryAdd(owner, state.Pending.Use);
                }
            }
            foreach (var (route, plan, claim, id) in SystemAPI.Query<RefRO<FlockRoute>,
                RefRW<BirdHabitatPlan>, RefRW<HabitatReservation>>().WithEntityAccess())
            {
                ref readonly var part = ref route.ValueRO;
                if (part.Count == 0 || part.Draining)
                {
                    continue;
                }
                if (refresh)
                {
                    plan.ValueRW.Early = HabitatUse.None;
                    plan.ValueRW.Serving = HabitatUse.None;
                    plan.ValueRW.LeadSeconds = 0;
                }
                plan.ValueRW.Phase = part.Phase;
                UpdateDestination(id, part.Area(spawners[part.Owner]), groups[part.Owner], ref plan.ValueRW, ref claim.ValueRW, now);
            }
        }

        // AI: Finish serving a need before switching the entire flock to a different site.
        private HabitatUse SelectNeed(Entity owner, HabitatSearch search, in HabitatReservation claim, HabitatUse serving)
        {
            if (!_votes.TryGetValue(owner, out var counts))
            {
                return HabitatUse.None;
            }
            int best = 0;
            var choice = HabitatUse.None;
            for (int i = 0; i < _responses.Length; i++)
            {
                search.Uses = _responses[i];
                if (counts[i] > 0 && (counts[i] > best || serving == search.Uses) && _registry.Find(search, claim) != Entity.Null)
                {
                    if (serving == search.Uses)
                    {
                        return serving;
                    }
                    best = counts[i];
                    choice = search.Uses;
                }
            }
            return choice;
        }

        private bool DepartEarly(in AnimalGroup group, in BirdSpawner area, in HabitatReservation claim,
            ref BirdHabitatPlan plan, ref HabitatSearch search)
        {
            var window = group.Plan.Window;
            var clock = GameClock.Current;
            bool unchanged = window.Next == window.Current && window.NextHabitat == window.PreferredHabitat;
            if (!group.Plan.Enabled || clock == null || window.Next == HabitatUse.None || unchanged)
            {
                return false;
            }
            var next = group.Search(search.Origin, area.Count, window.Next);
            next.ShelterPreference = window.NextShelterPreference;
            next.PreferredHabitat = window.NextHabitat;
            float distance = _registry.Distance(next, claim);
            float remaining = clock.SecondsUntil(window.MinutesLeft);
            if (!math.isfinite(distance) || !math.isfinite(remaining))
            {
                return false;
            }
            float lead = distance / math.max(0.1f, area.Speed.x) +
                math.max(area.Visits.StaySeconds.y, window.MinimumStaySeconds);
            // AI: Reserve part of each short routine for its own activity before departing for the next one.
            if (window.PreferredHabitat != HabitatKind.Any && window.MinutesElapsed < window.MinutesLeft)
            {
                return false;
            }
            if (remaining > lead && (plan.Early != window.Next || remaining > plan.LeadSeconds))
            {
                return false;
            }
            plan.Early = window.Next;
            plan.LeadSeconds = remaining;
            search = next;
            return true;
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
                search = group.Search(origin, area.Count);
            }
            plan.Serving = requested ? HabitatUse.None : SelectNeed(owner, search, claim, plan.Serving);
            if (plan.Serving != HabitatUse.None)
            {
                search = group.Search(origin, area.Count, plan.Serving);
                requested = true;
            }
            // AI: Gather above one compatible staging site. Urgent needs and commands still take priority.
            var target = group.Plan.Window.PreferredHabitat;
            search.PreferredHabitat = requested ? HabitatKind.Any : target;
            bool staging = !requested && (plan.Phase == DispersalPhase.Gathering || target == HabitatKind.Staging);
            if (staging)
            {
                var stage = group.Search(origin, area.Count, HabitatUse.Perch | HabitatUse.Rest);
                stage.Avoid = group.Home;
                stage.PreferredHabitat = HabitatKind.Staging;
                staging = _registry.Find(stage, claim) != Entity.Null;
                if (staging)
                {
                    search = stage;
                }
            }
            bool regroupFirst = plan.Phase == DispersalPhase.Dispersed && group.Plan.Window.Next == HabitatUse.Sleep;
            bool early = !requested && !staging && !regroupFirst && DepartEarly(group, area, claim, ref plan, ref search);
            search.PreferVacant = plan.Phase == DispersalPhase.Dispersed;
            if (!early)
            {
                plan.Early = HabitatUse.None;
            }
            bool valid = _registry.Valid(search, claim);
            if (valid && search.PreferredHabitat != HabitatKind.Any &&
                (claim.Area.Kind != search.PreferredHabitat || search.PreferredHabitat == HabitatKind.Roost))
            {
                valid = _registry.Find(search, claim) == claim.Site;
            }
            bool rotate = !requested && !group.Plan.Enabled && group.Decision.Automatic;
            if (valid && (staging || early || requested || now < plan.ReconsiderAt || (!rotate && plan.Visited)))
            {
                claim.Open = !staging && (!early || (claim.Area.Activities & group.Uses) != 0);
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

            claim.Open = !early && !staging;
            float trip = math.distance(origin, claim.Area.Center) / area.Speed.x;
            plan.ReconsiderAt = now + trip + math.max(group.StaySeconds, area.Visits.FlightSeconds.y);
            plan.Visited = false;
        }
    }
}
