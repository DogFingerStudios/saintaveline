// AI: GroundPosture sequences reversible body and head transitions for ground animals with a resting pose.
using UnityEngine;

namespace SaintAveline.Wildlife
{
    public abstract class GroundPosture : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float _foldSeconds = 1.6f;
        [SerializeField, Min(0.1f)] private float _headSeconds = 0.8f;
        private float _phase;

        protected float Fold => Mathf.Clamp01(_phase);
        protected float Sleep => Mathf.SmoothStep(0, 1, _phase - 1);
        internal float Stillness => Mathf.SmoothStep(0, 1, Fold * 3);
        internal bool Standing => _phase == 0;
        internal bool Settled { get; private set; } = true;

        internal static bool Reclines(HabitatUse activity)
        {
            return activity != HabitatUse.None && (activity & ~(HabitatUse.Rest | HabitatUse.Sleep)) == 0;
        }

        internal void Advance(HabitatUse activity, float dt)
        {
            // AI: A single reversible timeline keeps the head up until the legs finish folding.
            float target = activity switch
            {
                HabitatUse.Rest => 1,
                HabitatUse.Sleep => 2,
                _ => 0
            };
            float seconds = _phase > 1 || (_phase == 1 && target > 1) ? _headSeconds : _foldSeconds;
            float stop = (_phase - 1) * (target - 1) < 0 ? 1 : target;
            _phase = Mathf.MoveTowards(_phase, stop, dt / seconds);
            Settled = _phase == target;
        }

        internal void ResetPose()
        {
            _phase = 0;
            Settled = true;
        }

        protected virtual void OnDisable()
        {
            ResetPose();
        }
    }
}
