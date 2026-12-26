// AI: ActivityState manages queued requests, arrival timing and safe completion of wildlife visits.
namespace SaintAveline.Wildlife
{
    // AI: Embed this value in an ECS component. An animal can travel while its activity is active.
    public struct ActivityState<T> where T : unmanaged
    {
        public T Current { get; private set; }
        public T Pending { get; private set; }
        public bool HasRequest { get; private set; }
        public bool Active { get; private set; }
        public float Elapsed { get; private set; }
        private float _duration;
        private float _delay;

        public void Request(in T activity)
        {
            Pending = activity;
            HasRequest = true;
            _delay = 0;
        }

        public void ClearRequest()
        {
            Pending = default;
            HasRequest = false;
        }

        public void Wait(float seconds)
        {
            _delay = seconds;
        }

        public bool Ready(float dt)
        {
            if (Active)
            {
                return false;
            }
            _delay -= dt;
            return _delay <= 0;
        }

        // AI: Consume a request only after the animal has secured a destination.
        public void Begin(in T activity)
        {
            Current = activity;
            ClearRequest();
            Active = true;
            Elapsed = 0;
        }

        public void Arrive(float duration)
        {
            _duration = duration;
            Elapsed = 0;
        }

        public bool Advance(float dt)
        {
            Elapsed += dt;
            return Elapsed >= _duration;
        }

        public void Complete(float delay)
        {
            Current = default;
            Active = false;
            Elapsed = 0;
            _duration = 0;
            _delay = HasRequest ? 0 : delay;
        }
    }
}
