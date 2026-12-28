// AI: BirdActivities queues requests. BirdIntent manages scheduled sleep and maps needs, schedules and manual decisions to one bird routine per visit.
using System;
using SaintAveline.Wildlife;
using Unity.Entities;
using Unity.Mathematics;
using Random = Unity.Mathematics.Random;

namespace SaintAveline.Birds
{
    // AI: Keep serialized Inspector values stable. Only the authoring boundary knows the policy options.
    public enum BirdActivity
    {
        Automatic = 0, FlightOnly = 1, Perch = 2, Hop = 3, Feed = 4, Preen = 5, Rest = 6, Sleep = 7, Scheduled = 8, Drink = 9, Bathe = 10
    }

    public static class BirdActivities
    {
        public static BirdActivity Current(in AnimalGroup group)
        {
            return group.Plan.Enabled ? BirdActivity.Scheduled :
                group.Decision.FlightOnly ? BirdActivity.FlightOnly : BirdIntent.Command(group.Decision.Command);
        }

        public static void Select(ref AnimalGroup group, BirdActivity activity, HabitatUse allowed)
        {
            group.Plan.Select(activity == BirdActivity.Scheduled);
            group.Decision = BirdIntent.Policy(activity, allowed);
        }

        public static void Request(EntityManager manager, Entity bird, BirdActivity activity)
        {
            var owner = manager.GetComponentData<Animal>(bird).Population;
            var policy = manager.GetComponentData<AnimalGroup>(owner).Decision;
            var routine = BirdRoutine.For(activity);
            if ((routine.Use & policy.Allowed) == 0)
            {
                throw new ArgumentException("This activity is disabled for the flock.", nameof(activity));
            }
            var intent = manager.GetComponentData<BirdIntent>(bird);
            intent.State.Request(routine);
            manager.SetComponentData(bird, intent);
        }
    }

    internal readonly struct BirdRoutine
    {
        public readonly HabitatUse Use;
        public readonly BirdPose Pose;
        public readonly bool Hops;
        private readonly float _activeSeconds;

        private BirdRoutine(HabitatUse use, BirdPose pose, float activeSeconds = 4, bool hops = false)
        {
            Use = use;
            Pose = pose;
            Hops = hops;
            _activeSeconds = activeSeconds;
        }

        public BirdPose PoseAt(float elapsed)
        {
            return elapsed % 4 < _activeSeconds ? Pose : BirdPose.Idle;
        }

        public static BirdRoutine For(BirdActivity activity)
        {
            return activity switch
            {
                BirdActivity.Perch => new BirdRoutine(HabitatUse.Perch, BirdPose.Idle),
                BirdActivity.Hop => new BirdRoutine(HabitatUse.Hop, BirdPose.Idle, hops: true),
                BirdActivity.Drink => new BirdRoutine(HabitatUse.Drink, BirdPose.Peck, 2),
                BirdActivity.Bathe => new BirdRoutine(HabitatUse.Bathe, BirdPose.Preen, 3),
                BirdActivity.Feed => new BirdRoutine(HabitatUse.Feed, BirdPose.Peck, 1.4f),
                BirdActivity.Preen => new BirdRoutine(HabitatUse.Groom, BirdPose.Preen, 2.5f),
                BirdActivity.Rest => new BirdRoutine(HabitatUse.Rest, BirdPose.Rest),
                BirdActivity.Sleep => new BirdRoutine(HabitatUse.Sleep, BirdPose.Sleep),
                _ => throw new ArgumentOutOfRangeException(nameof(activity))
            };
        }
    }

    internal struct BirdIntent : IComponentData
    {
        private HabitatUse _lastChoices;
        private bool _initialized;
        public HabitatUse Need;
        public bool IndividualVisit;

        public ActivityDecision Effective(in AnimalGroup group)
        {
            var policy = group.Decision;
            if (State.HasRequest || IndividualVisit || (!policy.Automatic && !group.Plan.Enabled) ||
                (Need & policy.Allowed) == 0)
            {
                return policy;
            }
            return new ActivityDecision(policy.Allowed, Need);
        }

        public bool LandingBlocked;
        public ActivityState<BirdRoutine> State;
        private Random _random;

        public static BirdIntent Create(in BirdSpawner area, int slot)
        {
            var intent = new BirdIntent
            {
                _random = Random.CreateFromIndex(math.hash(new uint2(area.Seed, (uint)slot)) % uint.MaxValue)
            };
            intent.State.Wait(intent._random.NextFloat(0.5f, math.max(1, area.Visits.FlightSeconds.y)));
            return intent;
        }

        public static BirdActivity Command(HabitatUse action)
        {
            return action switch
            {
                HabitatUse.Perch => BirdActivity.Perch,
                HabitatUse.Hop => BirdActivity.Hop,
                HabitatUse.Drink => BirdActivity.Drink,
                HabitatUse.Bathe => BirdActivity.Bathe,
                HabitatUse.Feed => BirdActivity.Feed,
                HabitatUse.Groom => BirdActivity.Preen,
                HabitatUse.Rest => BirdActivity.Rest,
                HabitatUse.Sleep => BirdActivity.Sleep,
                _ => BirdActivity.Automatic
            };
        }

        public static ActivityDecision Policy(BirdActivity command, HabitatUse allowed)
        {
            HabitatUse use = command is BirdActivity.Automatic or BirdActivity.FlightOnly or BirdActivity.Scheduled
                ? HabitatUse.None : BirdRoutine.For(command).Use;
            return new ActivityDecision(allowed & ActivityDecision.BirdOptions, use, command == BirdActivity.FlightOnly,
                ActivityDecision.BirdOptions & ~HabitatUse.Sleep);
        }

        public bool Ready(in ActivityDecision policy, float dt, bool stagger = false)
        {
            if (State.HasRequest && (policy.Allowed & State.Pending.Use) == 0)
            {
                State.ClearRequest();
            }
            if (_initialized && _lastChoices != policy.Choices)
            {
                State.Wait(!stagger || State.HasRequest ? 0 : _random.NextFloat(0, 3));
                LandingBlocked = false;
            }
            _lastChoices = policy.Choices;
            _initialized = true;
            if (!State.HasRequest && policy.Choices == HabitatUse.None)
            {
                return false;
            }
            return State.Ready(dt);
        }

        public bool HoldSleep(in AnimalGroup group, in HabitatReservation destination)
        {
            return group.Plan.Enabled && group.Plan.Window.Current == HabitatUse.Sleep &&
                State.Current.Use == HabitatUse.Sleep && !State.HasRequest && !IndividualVisit &&
                (!destination.Managed || destination.Open);
        }

        public bool ShouldLeave(in ActivityDecision policy)
        {
            return (State.Current.Use & (IndividualVisit ? policy.Allowed : policy.Choices)) == 0;
        }

        public bool TryChoose(in BirdVisitSettings settings, out BirdRoutine routine, HabitatUse allowed)
        {
            routine = State.Pending;
            State.Wait(_random.NextFloat(2, 5));
            if (settings.Surfaces.value == 0)
            {
                return false;
            }
            if (State.HasRequest)
            {
                return (allowed & routine.Use) != 0;
            }

            HabitatUse use = ActivityDecision.Choose(allowed, _random.NextUInt());
            if (use == HabitatUse.None)
            {
                return false;
            }
            routine = BirdRoutine.For(Command(use));
            return true;
        }

        public void Arrive(in BirdVisitSettings settings, float minimum = 0)
        {
            State.Arrive(math.max(minimum, _random.NextFloat(settings.StaySeconds.x, settings.StaySeconds.y)));
        }

        public void Complete(in BirdVisitSettings settings)
        {
            IndividualVisit = false;
            State.Complete(_random.NextFloat(settings.FlightSeconds.x, settings.FlightSeconds.y));
        }
    }
}
