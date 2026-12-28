// AI: Animate live birds and fold wings on contact and attach a body hitbox to the existing bird skeleton.
using SaintAveline.Wildlife;
using UnityEngine;

namespace SaintAveline.Birds
{
    public sealed class BirdVisual : AnimalVisual
    {
        private static readonly int _flying = Animator.StringToHash("flying");
        private static readonly int _flightState = Animator.StringToHash("Base Layer.fly");
        private static readonly int _turn = Animator.StringToHash("flyingDirectionX");
        private static readonly int _landing = Animator.StringToHash("landing");
        private static readonly int _perched = Animator.StringToHash("perched");
        private static readonly int _idle = Animator.StringToHash("Base Layer.Idle");
        private static readonly int _preen = Animator.StringToHash("Base Layer.preen");
        private static readonly int _peck = Animator.StringToHash("Base Layer.peck");
        private static readonly int _hop = Animator.StringToHash("Base Layer.hopForward");
        private static readonly int _land = Animator.StringToHash("Base Layer.landing");
        private BirdPose _pose;
        public override bool Silent => _pose == BirdPose.Sleep;
        private const float GlidePose = 0.25f;

        private Animator _animator;
        private bool _holdingPose;
        private bool _folding;
        private float _animationSpeed = 1;
        private float _waitForPose;

        private void Awake()
        {
            _animator = GetComponentInChildren<Animator>();
            _animator.applyRootMotion = false;
            _animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        }

        protected override AnimalHitbox CreateHitbox()
        {
            var bones = _animator.GetComponentsInChildren<Transform>();
            var spine = System.Array.Find(bones, bone => bone.name == "Bip01 Spine");
            var neck = System.Array.Find(bones, bone => bone.name == "Bip01 Neck");
            if (spine && neck)
            {
                float length = Vector3.Distance(spine.position, neck.position);
                return AnimalHitbox.Create(spine, Vector3.Lerp(spine.position, neck.position, 0.45f),
                    Mathf.Max(0.045f, length * 0.7f));
            }
            return AnimalHitbox.Create(transform, transform.position + transform.up * 0.08f, 0.08f);
        }

        public override void SetAnimationSpeed(float speed)
        {
            _animationSpeed = speed;
            if (!_holdingPose)
            {
                _animator.speed = PoseSpeed();
            }
        }

        private float PoseSpeed()
        {
            return _pose switch
            {
                BirdPose.Sleep => 0,
                BirdPose.Rest => _animationSpeed * 0.3f,
                BirdPose.Hop => 1,
                _ => _animationSpeed
            };
        }

        internal void ApplyDeath(in BirdFall fall)
        {
            if (fall.Contact && !_folding)
            {
                _folding = true;
                _animator.SetBool(_flying, false);
                _animator.SetBool(_landing, false);
                _animator.SetBool(_perched, true);
                _animator.CrossFadeInFixedTime(_idle, 0.14f, 0);
            }
            _animator.speed = fall.Contact && !fall.Settled ? 1 : 0;
        }

        internal void Apply(BirdPose pose, in BirdVelocity flight, float deltaTime)
        {
            if (_pose != pose)
            {
                _pose = pose;
                _holdingPose = false;
                _waitForPose = 0;
                bool flying = pose == BirdPose.Fly || pose == BirdPose.Flap;
                _animator.speed = PoseSpeed();
                _animator.SetFloat(_turn, 0);
                _animator.SetBool(_flying, flying);
                _animator.SetBool(_landing, pose == BirdPose.Land);
                _animator.SetBool(_perched, !flying && pose != BirdPose.Land);
                int state = pose switch
                {
                    BirdPose.Fly or BirdPose.Flap => _flightState,
                    BirdPose.Land => _land,
                    BirdPose.Hop => _hop,
                    BirdPose.Peck => _peck,
                    BirdPose.Preen or BirdPose.Sleep => _preen,
                    _ => _idle
                };
                _animator.Play(state, 0, Silent ? 0.45f : 0);
            }
            if (pose == BirdPose.Fly)
            {
                ApplyFlight(flight, deltaTime);
            }
        }

        private void ApplyFlight(in BirdVelocity flight, float deltaTime)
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
            _folding = false;
            _pose = BirdPose.Fly;
            _animator.SetBool(_perched, false);
            _animator.SetBool(_landing, false);
            _holdingPose = false;
            _waitForPose = 0;
            _animator.speed = _animationSpeed;
            _animator.SetBool(_flying, true);
            _animator.Play(_flightState, 0, Mathf.Repeat(transform.GetSiblingIndex() * 0.618034f, 1f));
        }
    }
}
