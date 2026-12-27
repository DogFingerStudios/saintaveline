// AI: GroundPosture moves the body and head toward the active state’s posture target.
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

        internal void Advance(float target, float dt)
        {
            // AI: A single reversible timeline keeps the head up until the legs finish folding.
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
