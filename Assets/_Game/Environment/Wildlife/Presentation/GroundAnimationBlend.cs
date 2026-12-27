// AI: GroundAnimationBlend computes clip weights and a continuous stride phase without owning a Unity animation graph.
using UnityEngine;

namespace SaintAveline.Wildlife
{
    internal struct GroundAnimationBlend
    {
        private float _feeding;
        private float _moving;
        private float _speed;

        public float Phase { get; private set; }
        public float Idle { get; private set; }
        public float Walk { get; private set; }
        public float Trot { get; private set; }
        public float Run { get; private set; }
        public float Feed { get; private set; }
        public float Quiet { get; private set; }

        public GroundAnimationBlend(float phase) : this()
        {
            Phase = phase;
            Idle = 1;
        }

        public void Advance(GroundSpecies species, float speed, float feedTarget, float stillness,
            float walkStride, float trotStride, float runStride, float dt)
        {
            _feeding = Mathf.MoveTowards(_feeding, feedTarget, 4 * dt);
            _moving = Mathf.MoveTowards(_moving, Mathf.Clamp01(speed / 0.35f), 4 * dt);
            _speed = Mathf.Lerp(_speed, speed, 1 - Mathf.Exp(-dt / 0.08f));
            float fast = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(species.WalkSpeed, species.TrotSpeed, _speed));
            float run = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(species.TrotSpeed, species.RunSpeed, _speed));

            // AI: Advance one stride clock by distance traveled, including during a change of gait.
            float stride = Mathf.Lerp(Mathf.Lerp(walkStride, trotStride, fast), runStride, run);
            Phase = Mathf.Repeat(Phase + speed * dt / stride, 1);

            Quiet = stillness;
            Feed = _feeding * (1 - Quiet);
            float awake = (1 - Quiet) * (1 - _feeding);
            float travel = _moving * awake;
            Idle = awake - travel;
            Walk = travel * (1 - fast);
            Trot = travel * (fast - run);
            Run = travel * run;
        }
    }
}
