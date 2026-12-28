// AI: Shared activity states control alert pauses, visit timing, drinking, grazing, posture and reuse of a resting site. Each animal keeps its own timer.
namespace SaintAveline.Wildlife
{
    internal abstract class AnimalActivityState
    {
        private static readonly AnimalActivityState _idle = new IdleState();
        private static readonly AnimalActivityState _feed = new FeedingState();
        private static readonly AnimalActivityState _drink = new DrinkingState();
        private static readonly AnimalActivityState _rest = new RestingState();
        private static readonly AnimalActivityState _sleep = new SleepingState();

        public static AnimalActivityState For(HabitatUse activity) => activity switch
        {
            HabitatUse.Feed => _feed,
            HabitatUse.Drink => _drink,
            HabitatUse.Rest => _rest,
            HabitatUse.Sleep => _sleep,
            _ => _idle
        };

        protected abstract HabitatUse Use { get; }
        public virtual bool CanWatch => false;
        public virtual float FeedWeight => 0;
        public virtual float PostureTarget => 0;
        public virtual bool CanStay(HabitatUse choices) => false;

        public virtual void Enter(ref ActivityState<HabitatUse> visit, float duration)
        {
            visit.Begin(Use);
            visit.Arrive(duration);
        }

        public virtual bool Finished(ref ActivityState<HabitatUse> visit, GroundPosture posture, float dt)
        {
            return visit.Advance(dt);
        }

        public virtual void DuringVisit(GroundTraveler animal, in WildlifeHabitat area, in GroupSteering steering, float dt)
        {
        }

        public virtual void Exit(ref ActivityState<HabitatUse> visit)
        {
            visit.Complete(0);
        }

        private sealed class IdleState : AnimalActivityState
        {
            protected override HabitatUse Use => HabitatUse.None;
        }

        private abstract class HeadDownState : AnimalActivityState
        {
            public override bool CanWatch => true;
            public override float FeedWeight => 1;
        }

        private sealed class DrinkingState : HeadDownState
        {
            protected override HabitatUse Use => HabitatUse.Drink;
            public override bool CanStay(HabitatUse choices) => choices == Use;
        }

        private sealed class FeedingState : HeadDownState
        {
            protected override HabitatUse Use => HabitatUse.Feed;

            public override void DuringVisit(GroundTraveler animal, in WildlifeHabitat area, in GroupSteering steering, float dt)
            {
                animal.Graze(area, steering, dt);
            }
        }

        private class RestingState : AnimalActivityState
        {
            protected override HabitatUse Use => HabitatUse.Rest;
            public override float PostureTarget => 1;

            public override bool CanStay(HabitatUse choices)
            {
                return (choices & ~(HabitatUse.Rest | HabitatUse.Sleep)) == 0;
            }

            public override bool Finished(ref ActivityState<HabitatUse> visit, GroundPosture posture, float dt)
            {
                return (!posture || !posture.isActiveAndEnabled || posture.Settled) && visit.Advance(dt);
            }
        }

        private sealed class SleepingState : RestingState
        {
            protected override HabitatUse Use => HabitatUse.Sleep;
            public override float PostureTarget => 2;
        }
    }
}
