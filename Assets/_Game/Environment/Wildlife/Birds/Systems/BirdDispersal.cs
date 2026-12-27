// AI: BirdHabitatSystem uses scheduled targets and changes group membership only after visits finish and releases the old reservations together.
using SaintAveline.Wildlife;
using Unity.Entities;

namespace SaintAveline.Birds
{
    public partial class BirdHabitatSystem
    {
        private void UpdateMembership()
        {
            var groups = SystemAPI.GetComponentLookup<AnimalGroup>(true);
            var routes = SystemAPI.GetComponentLookup<FlockRoute>();
            var claims = SystemAPI.GetComponentLookup<HabitatReservation>();
            var plans = SystemAPI.GetComponentLookup<BirdHabitatPlan>();
            var guides = SystemAPI.GetComponentLookup<FlockGuide>();
            bool changed = false;
            foreach (var (state, parts, owner) in SystemAPI.Query<RefRW<FlockDispersal>, DynamicBuffer<FlockPart>>().WithEntityAccess())
            {
                var group = groups[owner];
                var next = state.ValueRO.Settings.Phase(AnimalScheduleSystem.Clock, group.Decision, group.Plan.Enabled,
                    group.Plan.Window.PreferredHabitat);
                if (next == state.ValueRO.Phase && !routes[owner].Draining)
                {
                    continue;
                }

                bool split = next == DispersalPhase.Dispersed;
                bool reassign = split != routes[owner].Dispersed;
                bool drain = reassign && Visiting(parts);
                int count = split ? parts.Length : 1;
                for (int i = 0; i < parts.Length; i++)
                {
                    Entity id = parts[i].Route;
                    var route = routes[id];
                    route.Draining = drain;
                    var claim = claims[id];
                    if (drain)
                    {
                        claim.Open = false;
                    }
                    else if (reassign)
                    {
                        _registry.Release(ref claim);
                        guides[id] = default;
                        plans[id] = default;
                        route.Count = DailyDispersal.Members(group.Population.Count, count, i);
                    }
                    route.Phase = drain ? state.ValueRO.Phase : next;
                    routes[id] = route;
                    claims[id] = claim;
                }
                if (!drain)
                {
                    state.ValueRW.Phase = next;
                    changed |= reassign;
                }
            }
            if (changed)
            {
                AssignMembers();
            }
        }

        private bool Visiting(DynamicBuffer<FlockPart> parts)
        {
            foreach (var part in parts)
            {
                if (_visiting.Contains(part.Route))
                {
                    return true;
                }
            }
            return false;
        }

        private void AssignMembers()
        {
            var routes = SystemAPI.GetBufferLookup<FlockPart>(true);
            var states = SystemAPI.GetComponentLookup<FlockDispersal>(true);
            foreach (var (animal, member) in SystemAPI.Query<RefRW<Animal>, RefRW<GroupMember>>()
                .WithAll<BirdIntent>().WithPresent<GroupMember>())
            {
                Entity owner = animal.ValueRO.Population;
                if (!routes.TryGetBuffer(owner, out var parts))
                {
                    continue;
                }
                Entity id = states[owner].Phase == DispersalPhase.Dispersed
                    ? parts[animal.ValueRO.Slot % parts.Length].Route : Entity.Null;
                animal.ValueRW.TemporaryGroup = id;
                member.ValueRW.Sample.TemporaryGroup = id;
            }
        }
    }
}
