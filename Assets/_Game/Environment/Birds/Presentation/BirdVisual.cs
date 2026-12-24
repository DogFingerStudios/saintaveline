using UnityEngine;

namespace SaintAveline.Birds
{
    public sealed class BirdVisual : MonoBehaviour
    {
        private static readonly int _flying = Animator.StringToHash("flying");
        private static readonly int _flightState = Animator.StringToHash("Base Layer.fly");
        private static readonly int _turn = Animator.StringToHash("flyingDirectionX");
        private const float GlidePose = 0.25f;

        private Animator _animator;
        private bool _holdingPose;
        private float _animationSpeed = 1;
        private float _waitForPose;

        private void Awake()
        {
            _animator = GetComponentInChildren<Animator>();
            _animator.applyRootMotion = false;
            _animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        }

        public void SetAnimationSpeed(float speed)
        {
            _animationSpeed = speed;
            if (!_holdingPose)
            {
                _animator.speed = speed;
            }
        }

        public void ApplyFlight(in BirdVelocity flight, float deltaTime)
        {
            if (!flight.Gliding)
            {
                if (_holdingPose)
                {
                    _holdingPose = false;
                    _animator.speed = _animationSpeed;
                }
                _waitForPose = 0;
                _animator.SetFloat(_turn, Mathf.Clamp(-flight.Bank * Mathf.Rad2Deg / 45f, -1, 1));
                return;
            }

            if (_holdingPose)
            {
                return;
            }

            // AI: Catch the spread-wing frame of flyStraight. Bound the wait for slow or culled Animators.
            _animator.SetFloat(_turn, 0);
            _waitForPose += deltaTime;
            float phase = Mathf.Repeat(_animator.GetCurrentAnimatorStateInfo(0).normalizedTime, 1);
            if (Mathf.Abs(phase - GlidePose) > 0.08f && _waitForPose < 0.22f)
            {
                return;
            }
            _animator.Play(_flightState, 0, GlidePose);
            _animator.speed = 0;
            _holdingPose = true;
        }

        private void OnEnable()
        {
            _holdingPose = false;
            _waitForPose = 0;
            _animator.speed = _animationSpeed;
            _animator.SetBool(_flying, true);
            _animator.Play(_flightState, 0, Mathf.Repeat(transform.GetSiblingIndex() * 0.618034f, 1f));
        }
    }
}
