// AI: Shared movement states start and follow ground routes. The traveler owns the route and reservation.

namespace SaintAveline.Wildlife
{
    internal sealed partial class GroundTraveler
    {
        private static readonly GroundMovementState _stationary = new StationaryState();
        private static readonly GroundMovementState _traveling = new TravelingState();
        private GroundMovementState _movement = _stationary;

        internal bool Traveling => _movement.Traveling;

        private abstract class GroundMovementState
        {
            public abstract bool Traveling { get; }

            public abstract void Tick(GroundTraveler animal, HabitatRegistrySystem registry, HabitatSearch search,
                in GroupSteering steering, ref HabitatReservation claim, float duration, float dt);

            public virtual void Exit(IGroundRoute route)
            {
            }
        }

        private sealed class StationaryState : GroundMovementState
        {
            public override bool Traveling => false;

            public override void Tick(GroundTraveler animal, HabitatRegistrySystem registry, HabitatSearch search,
                in GroupSteering steering, ref HabitatReservation claim, float duration, float dt)
            {
                // AI: Reserve starts the agent immediately. Hold the animal still until it stands.
                if (animal.NeedsToStand || !animal._visit.Ready(dt))
                {
                    return;
                }
                search.PreferAlternative(animal._previous, animal._previousUses);
                search.Origin += steering.Social + steering.Separation;
                if (!registry.Reserve(search, ref claim, animal._route))
                {
                    animal.Report(registry, search.Uses, claim, registry.Explain(search));
                    animal._visit.Wait(2);
                    return;
                }
                animal.WaitingReason = null;
                claim.Open = false;
                animal._movement = _traveling;
                // AI: A nearby destination can already be within stopping distance.
                _traveling.Tick(animal, registry, search, steering, ref claim, duration, dt);
            }
        }

        private sealed class TravelingState : GroundMovementState
        {
            public override bool Traveling => true;

            public override void Tick(GroundTraveler animal, HabitatRegistrySystem registry, HabitatSearch search,
                in GroupSteering steering, ref HabitatReservation claim, float duration, float dt)
            {
                var route = animal._route;
                if (route.Arrived(claim.Area))
                {
                    animal.StopTravel();
                    claim.Open = true;
                    animal.BeginVisit(animal.Choose(search.Uses & claim.Area.Activities), duration);
                    return;
                }
                if (!route.Advancing(dt))
                {
                    animal.Report(registry, search.Uses, claim, "Path blocked");
                    animal.Cancel(registry, ref claim);
                    return;
                }
                route.Steer(steering, dt);
            }

            public override void Exit(IGroundRoute route)
            {
                route.Stop();
            }
        }

        private void StopTravel()
        {
            _movement.Exit(_route);
            _movement = _stationary;
        }
    }
}
