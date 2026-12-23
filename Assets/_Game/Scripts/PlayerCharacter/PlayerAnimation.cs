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

    private static readonly int _speed = Animator.StringToHash("Speed");
    private static readonly int _motionSpeed = Animator.StringToHash("MotionSpeed");
    private static readonly int _grounded = Animator.StringToHash("Grounded");
    private CharacterController _controller;
    private FPSMovement _movement;
    private Vector3 _previousPosition;
    private ShadowCastingMode _normalShadows;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _movement = GetComponent<FPSMovement>();
        _normalShadows = _head.shadowCastingMode;
        _animator.SetFloat(_motionSpeed, 1f);
        _animator.SetBool(_grounded, true);
    }

    private void OnEnable()
    {
        _previousPosition = transform.position;
    }

    private void Update()
    {
        // AI: Measure actual travel because the controller applies gravity in a separate Move call.
        Vector3 delta = transform.position - _previousPosition;
        _previousPosition = transform.position;
        delta.y = 0f;
        float speed = 0f;
        if (_controller.enabled && _movement.enabled && Time.deltaTime > 0f)
        {
            float travel = delta.magnitude / Time.deltaTime;
            float walk = _movement.moveSpeed;
            float run = walk * _movement.sprintSpeedFactor;
            // AI: The imported blend tree uses thresholds 0, 2 and 6.
            speed = travel <= walk ? 2f * Mathf.InverseLerp(0f, walk, travel)
                : Mathf.Lerp(2f, 6f, Mathf.InverseLerp(walk, run, travel));
        }
        _animator.SetFloat(_speed, speed, 0.1f, Time.deltaTime);
        _animator.SetBool(_grounded, !_controller.enabled || _controller.isGrounded);
    }

    private void LateUpdate()
    {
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
