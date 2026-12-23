using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(120)]
[RequireComponent(typeof(CharacterController), typeof(FPSMovement))]
public sealed class PlayerAnimation : MonoBehaviour
{
    [SerializeField] private Animator _animator;
    [SerializeField] private SkinnedMeshRenderer _head;
    [SerializeField] private Transform _camera;
    [SerializeField] private Transform _viewPivot;

    public Transform ViewPivot => _viewPivot;

    private static readonly int _moveX = Animator.StringToHash("MoveX");
    private static readonly int _moveZ = Animator.StringToHash("MoveZ");
    private static readonly int _runBlend = Animator.StringToHash("RunBlend");
    private static readonly int _playback = Animator.StringToHash("Playback");
    private static readonly int _moving = Animator.StringToHash("Moving");
    private static readonly int _crouching = Animator.StringToHash("Crouching");
    private static readonly int _jump = Animator.StringToHash("Jump");
    private static readonly int _freeFall = Animator.StringToHash("FreeFall");
    private static readonly int _grounded = Animator.StringToHash("Grounded");

    private CharacterController _controller;
    private FPSMovement _movement;
    private FootstepAudio _steps;
    private LadderPose _ladderPose;
    private ShadowCastingMode _normalShadows;
    private float _airTime;
    private bool _airborne;
    private Vector3 _strideDirection;
    private float _strideGrace;
    private bool _walking;
    private bool _landed;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _movement = GetComponent<FPSMovement>();
        _steps = GetComponent<FootstepAudio>();
        _normalShadows = _head.shadowCastingMode;
        _steps.BindFeet(_animator);
        _ladderPose = new LadderPose(_animator, transform);
        // AI: Unity sends OnAnimatorIK to components on the model, not the player root.
        _animator.gameObject.AddComponent<PlayerPistolPose>().Bind(_animator, _viewPivot, _movement);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
        {
            return;
        }

        bool onFoot = _controller.enabled && _movement.enabled && !_movement.IsInDrivingMode && !_movement.Climber.Attached;
        bool rising = onFoot && _movement.VerticalSpeed > 0f;
        bool grounded = !onFoot || (_controller.isGrounded && !rising);
        _landed = onFoot && grounded && _airborne;
        _airTime = grounded ? 0f : _airTime + dt;
        // AI: Ignore brief losses of contact on stairs, but react immediately to jumps.
        _airborne = !grounded && (_airborne || rising || _airTime >= 0.1f);
        _animator.SetBool(_jump, rising);
        _animator.SetBool(_freeFall, _airborne && !rising);
        _animator.SetBool(_grounded, grounded);

        Vector3 local = onFoot ? transform.InverseTransformDirection(_movement.PlanarVelocity) : Vector3.zero;
        float speed = local.magnitude;
        bool moving = speed > 0.1f;
        bool crouching = onFoot && _movement.isCrouching;
        // AI: Keep the current stride through a brief zero crossing, without playing stationary footsteps.
        _strideGrace = moving && grounded ? 0.06f : Mathf.Max(0f, _strideGrace - dt);
        _animator.SetBool(_moving, moving || (onFoot && grounded && _strideGrace > 0f));
        _animator.SetBool(_crouching, crouching);
        if (moving)
        {
            // AI: Opposing clips cancel near the centre of a directional tree. Switch directly on reversals.
            Vector3 direction = local / speed;
            if (!_walking || Vector3.Dot(_strideDirection, direction) < 0f)
            {
                _strideDirection = direction;
            }
            else
            {
                _strideDirection = Vector3.Lerp(_strideDirection, direction, 1f - Mathf.Exp(-24f * dt)).normalized;
            }
            _animator.SetFloat(_moveX, _strideDirection.x);
            _animator.SetFloat(_moveZ, _strideDirection.z);

            // AI: Input axes ramp up again on reversal. Keep the selected gait and at least normal cadence.
            bool running = _movement.Sprinting && !crouching;
            _animator.SetFloat(_runBlend, running ? 1f : 0f, _walking ? 0.06f : 0f, dt);
            float clipSpeed = crouching ? 1.69f : running ? 3.76f : 1.72f;
            _animator.SetFloat(_playback, Mathf.Clamp(speed / clipSpeed, 1f, 1.65f));
        }
        _walking = moving && grounded;
    }

    private void LateUpdate()
    {
        if (Time.deltaTime > 0f)
        {
            if (_movement.Climber.Attached)
            {
                _ladderPose.Apply(_movement.Climber, _movement.LookYaw, _movement.LookPitch);
            }
            _steps.SampleLadder(_movement.Climber);
            // AI: A landing clip can lower both feet after the initial impact sound.
            bool striding = _walking && _animator.GetCurrentAnimatorStateInfo(0).IsTag("Locomotion");
            _steps.SampleContacts(striding, _landed);
        }

        // AI: Use the final lens position after Cinemachine blends and wall corrections.
        bool close = (_camera.position - _viewPivot.position).sqrMagnitude < 0.35f * 0.35f;
        var mode = close ? ShadowCastingMode.ShadowsOnly : _normalShadows;
        if (_head.shadowCastingMode != mode)
        {
            _head.shadowCastingMode = mode;
        }
    }

    private void OnDisable()
    {
        if (_head)
        {
            _head.shadowCastingMode = _normalShadows;
        }
    }
}
