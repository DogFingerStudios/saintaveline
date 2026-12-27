// AI: AnimalScheduleSystem resolves the current window directly and invalidates cached plans after seeks and loads.
using Unity.Entities;

namespace SaintAveline.Wildlife
{
    public struct SchedulePlan
    {
        public UnityObjectRef<AnimalSchedule> Asset;
        public bool Enabled;
        public ScheduleWindow Window;
        private Unity.Mathematics.int4 _minuteKey;
        private bool _resolved;
        private uint _revision;
        private uint _seed;
        private HabitatUse _allowed;
        private UnityObjectRef<AnimalSchedule> _source;

        public void Select(bool enabled)
        {
            Enabled = enabled;
            Window = default;
            _resolved = false;
        }

        internal void Update(ref ActivityDecision decision, uint seed)
        {
            if (!Enabled)
            {
                return;
            }
            var clock = AnimalScheduleSystem.Clock;
            var schedule = Asset.Value;
            if (clock == null || !schedule)
            {
                Window = default;
                decision = new ActivityDecision(decision.Allowed, HabitatUse.None, automatic: HabitatUse.None);
                _resolved = false;
                return;
            }
            var key = new Unity.Mathematics.int4(
                (int)clock.MinuteOfDay, clock.MinutesPerDay, clock.Sunrise, clock.Sunset);
            if (_resolved && key.Equals(_minuteKey) && _source.Equals(Asset) && _allowed == decision.Allowed &&
                _seed == seed && _revision == RoutineTimeline.Revision)
            {
                return;
            }
            _revision = RoutineTimeline.Revision;
            _source = Asset;
            _seed = seed;
            _allowed = decision.Allowed;
            _minuteKey = key;
            _resolved = true;
            Window = schedule.Resolve(clock, decision.Allowed, seed, 0);
            decision = new ActivityDecision(decision.Allowed, Window.Current, automatic: HabitatUse.None);
        }

        // AI: Ground travelers keep one result per minute. Flocks share the group result for their destination.
        internal struct MemberClock
        {
            private Unity.Mathematics.int4 _time;
            private uint _revision;
            private uint _seed;
            private UnityObjectRef<AnimalSchedule> _asset;
            private HabitatUse _allowed;
            private ScheduleWindow _window;

            public ScheduleWindow Read(in AnimalGroup group, int slot)
            {
                ref readonly var plan = ref group.Plan;
                if (!plan._resolved)
                {
                    return plan.Window;
                }
                if (_revision == plan._revision && _seed == plan._seed &&
                    _time.Equals(plan._minuteKey) && _allowed == group.Decision.Allowed && _asset.Equals(plan.Asset))
                {
                    return _window;
                }
                _revision = plan._revision;
                _seed = plan._seed;
                _time = plan._minuteKey;
                _allowed = group.Decision.Allowed;
                _asset = plan.Asset;
                var schedule = _asset.Value;
                uint seed = group.Population.Seed;
                int shift = schedule.MemberOffset(seed, slot);
                _window = shift == 0 ? plan.Window : schedule.Resolve(AnimalScheduleSystem.Clock, _allowed, seed, shift);
                return _window;
            }
        }
    }

    // AI: The gameplay clock can invalidate plans without depending on ECS types.
    public static class RoutineTimeline
    {
        public static uint Revision { get; private set; }

        public static void Refresh()
        {
            Revision++;
        }

    }

    [UpdateBefore(typeof(HabitatRegistrySystem))]
    public partial class AnimalScheduleSystem : SystemBase
    {
        public static IAnimalClock Clock { get; set; }
        public static System.Func<int, float> SecondsUntil { get; set; }

        protected override void OnUpdate()
        {
            foreach (var item in SystemAPI.Query<RefRW<AnimalGroup>>())
            {
                ref var group = ref item.ValueRW;
                group.Plan.Update(ref group.Decision, group.Population.Seed);
            }
        }
    }
}
