// AI: Control player traversal and separate continuous visibility and ambient noise from contact noise.
using SaintAveline.Shared;
using SaintAveline.Persistence;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class FPSMovement : MonoBehaviour, ITraversalLeader, IDetectable
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;       // Walking speed
    public float sprintSpeedFactor = 5f; // Sprint speed factor
    public float superSpringSpeedFactor = 10f; // Super sprint speed factor
    public float crouchSpeedFactor = 0.5f; // Crouch speed factor
    public bool isCrouching = false; // Is the player crouching?
    public float jumpHeight = 2f;      // Jump power

    [Header("Traversal detectability")]
    [SerializeField] private TraversalState _walking = new TraversalState(0.4f, 1f, 0.5f);
    [SerializeField] private TraversalState _crouching = new TraversalState(0.15f, 0.5f, 0.2f);
    [SerializeField] private TraversalState _sprinting = new TraversalState(0.4f, 1.2f, 1.5f);
    [SerializeField] private TraversalState _climbing = new TraversalState(0.7f, 1f, 0.7f);
    [SerializeField] private TraversalState _airborne = new TraversalState(1f, 1.2f, 0f);

    private TraversalState _traversal;
    private float _travelSpeed;
    private float _fullSpeed;
    private FootstepAudio _contacts;
    public DetectionSignature MovementSample => _traversal.Sample(_travelSpeed, _fullSpeed);
    public DetectionSignature Signature
    {
        get
        {
            var sample = MovementSample;
            return _contacts && _contacts.isActiveAndEnabled
                ? new DetectionSignature(sample.Visibility, _traversal.Sample(0, _fullSpeed).Noise)
                : sample;
        }
    }

    private void SetTraversal(TraversalState state, float speed, float fullSpeed)
    {
        _traversal = state;
        _travelSpeed = speed;
        _fullSpeed = fullSpeed;
    }

    [Header("Mouse Look Settings")]
    public float mouseSensitivity = 2f; // Look sensitivity
    public float maxLookAngle = 60f;    // Up/down clamp

    [Header("Ladder view")]
    [SerializeField, Range(45f, 175f)] private float _firstPersonYaw = 150f;
    [SerializeField, Range(45f, 89f)] private float _ladderPitch = 85f;
    private CameraToggle _cameras;
    public float LookYaw { get; private set; }
    public float LookPitch => _xRotation;

    [Header("Physics")]
    public float gravity = -9.81f;

    private CharacterController _controller;
    [SerializeField] private Transform _viewPivot;
    public LadderClimber Climber { get; private set; }
    public INPCTraversalLink CurrentLink
    {
        get
        {
            if (Climber != null && Climber.Attached &&
                Climber.Rail.TryGetComponent<LadderNavigation>(out var link) && link.isActiveAndEnabled)
            {
                return link;
            }
            return null;
        }
    }

    private CharacterEntity _character;
    private Vector3 _jumpAway;
    private float _jumpTime;
    private float _xRotation = 0f;
    private bool _restoredPose;
    private bool _resumeCrouch;
    private float _standingHeight;
    private Vector3 _standingCenter;
    private Vector3 _standingView;
    [SerializeField] private float _crouchHeight = 1.4f;
    [SerializeField] private KeyCode _alternateCrouchKey = KeyCode.C;
    public float VerticalSpeed { get; private set; }
    public Vector3 PlanarVelocity { get; private set; }
    public bool Sprinting { get; private set; }
    private readonly Collider[] _overlaps = new Collider[16];

    public bool IsInDrivingMode = false;

    private void Awake()
    {
        _contacts = GetComponent<FootstepAudio>();
        SetTraversal(_walking, 0, moveSpeed);
        _controller = GetComponent<CharacterController>();

        Climber = new LadderClimber(_controller);
        _character = GetComponent<CharacterEntity>();
        _cameras = GetComponent<CameraToggle>();
        _standingHeight = _controller.height;
        _standingCenter = _controller.center;

        if (_viewPivot)
        {
            _standingView = _viewPivot.localPosition;
        }
    }

    private void Start()
    {
        // AI: Older player setups without Cinemachine still use the camera directly.
        if (_viewPivot == null)
        {
            _viewPivot = GetComponentInChildren<Camera>().transform;
            _standingView = _viewPivot.localPosition;
        }

        // Lock the cursor to the game window
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (!_restoredPose)
        {
            _controller.Move(Vector3.down * 0.1f);
        }
        else
        {
            _viewPivot.localRotation = Quaternion.Euler(_xRotation, 0f, 0f);
        }
    }

    internal void RestorePose(Vector3 position, Quaternion rotation, float pitch)
    {
        // AI: Startup can restore the player before or after this component's Start.
        var controller = GetComponent<CharacterController>();
        bool enabledBefore = controller.enabled;
        controller.enabled = false;
        try
        {
            transform.SetPositionAndRotation(position, rotation);
        }
        finally
        {
            controller.enabled = enabledBefore;
        }
        _restoredPose = true;
        _xRotation = pitch;
        if (_viewPivot)
        {
            _viewPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }

    internal void CaptureTraversal(TraversalSnapshot state)
    {
        state.Crouching = isCrouching;
        state.VerticalSpeed = VerticalSpeed;
        state.JumpTime = _jumpTime;
        state.JumpAway = _jumpAway;
    }

    internal void RestoreTraversal(TraversalSnapshot state)
    {
        VerticalSpeed = state.VerticalSpeed;
        _jumpTime = state.JumpTime;
        _jumpAway = state.JumpAway;
        _resumeCrouch = state.Crouching;
        SetCrouching(state.Crouching);
        if (_viewPivot)
        {
            _viewPivot.localPosition = ViewPosition;
        }
        SetTraversal(isCrouching ? _crouching : _walking, 0, moveSpeed);
    }

    private Vector3 ViewPosition => _standingView - Vector3.up * (_standingHeight - _controller.height);

    internal bool ResumeClimb(Ladder rail, TraversalSnapshot state)
    {
        if (isCrouching || !Climber.TryResume(rail, state.Height, state.StartedAbove))
        {
            return false;
        }
        LookYaw = state.LookYaw;
        _viewPivot.localRotation = Quaternion.Euler(_xRotation, LookYaw, 0f);
        SetTraversal(_climbing, 0, rail.Speed(false, false));
        return true;
    }

    public bool CanEquip(ItemEntity item)
    {
        return Climber == null || !Climber.Attached ||
            (Climber.Holding && item is Pistol1Entity or FlashlightEntity);
    }

    public Ladder AccessibleLadder()
    {
        if (!enabled || IsInDrivingMode || !_controller.enabled || !_controller.isGrounded || Climber.Attached)
        {
            return null;
        }
        return Ladder.Nearby(Climber.Feet);
    }

    public void Mount(Ladder ladder)
    {
        if (!enabled || IsInDrivingMode || !_controller.enabled || Climber.Attached)
        {
            return;
        }
        SetCrouching(false);
        if (!isCrouching && Climber.TryMount(ladder))
        {
            _character.StowEquippedItem();
            _jumpTime = 0f;
            VerticalSpeed = 0f;
            PlanarVelocity = Vector3.zero;
            Sprinting = false;
            SetTraversal(_climbing, 0, ladder.Speed(false, false));
        }
    }

    private void OnDisable()
    {
        SetTraversal(_walking, 0, moveSpeed);
        if (Climber != null && Climber.Attached)
        {
            _character.StowEquippedItem();
            Climber.Release();
        }
        LookYaw = 0f;
        _jumpTime = 0f;
    }

    private void Climb()
    {
        float input = Input.GetAxisRaw("Vertical");
        if (input != 0f || !Climber.Holding)
        {
            _character.StowEquippedItem();
        }
        bool fast = Input.GetKey(KeyCode.LeftShift);
        float speed = Climber.Rail.Speed(fast, Input.GetKey(KeyCode.Tab));
        bool orbit = _cameras && _cameras.ThirdPerson;
        // AI: Face the landing during the step over so holding W continues onto the deck.
        if (Climber.Exiting)
        {
            LookYaw = Mathf.MoveTowards(LookYaw, 0f, Time.deltaTime * 620f);
            _xRotation = Mathf.MoveTowards(_xRotation, 0f, Time.deltaTime * 260f);
        }
        else
        {
            float dx = Input.GetAxis("Mouse X") * mouseSensitivity;
            float dy = Input.GetAxis("Mouse Y") * mouseSensitivity;
            LookYaw = orbit ? Mathf.DeltaAngle(0f, LookYaw + dx)
                : Mathf.Clamp(LookYaw + dx, -_firstPersonYaw, _firstPersonYaw);
            _xRotation = Mathf.Clamp(_xRotation - dy, -_ladderPitch, _ladderPitch);
        }
        Vector3 before = transform.position;
        float normalSpeed = Climber.Rail.Speed(false, false);
        Climber.Tick(input, speed, Time.deltaTime);
        SetTraversal(_climbing, Vector3.Distance(before, transform.position) / Time.deltaTime, normalSpeed);
        if (!Climber.Attached)
        {
            LookYaw = 0f;
        }
        _viewPivot.localRotation = Quaternion.Euler(_xRotation, LookYaw, 0f);
        // AI: Lean over the shoulder to see below the body when looking down.
        float lean = !orbit && Climber.Attached ? Mathf.InverseLerp(30f, 85f, _xRotation) : 0f;
        Vector3 offset = Quaternion.Euler(0f, LookYaw, 0f) * Vector3.forward * (0.19f * lean);
        _viewPivot.localPosition = Vector3.Lerp(_viewPivot.localPosition, _standingView + offset,
            1f - Mathf.Exp(-16f * Time.deltaTime));
    }

    void Update()
    {
        PlanarVelocity = Vector3.zero;
        _travelSpeed = 0;
        // AI: Do not reuse a menu confirmation as movement or a jump on the resume frame.
        if (Cursor.lockState != CursorLockMode.Locked || Time.deltaTime <= 0f ||
            (InputManager.Instance && InputManager.Instance.GameplayResumedThisFrame))
        {
            return;
        }

        bool jumpingOff = false;
        if (Climber.Attached)
        {
            if (!Input.GetButtonDown("Jump"))
            {
                Climb();
                return;
            }

            _character.StowEquippedItem();
            Vector3 away = -Climber.Rail.Forward;
            float side = Input.GetAxisRaw("Horizontal");
            _jumpAway = (away + Vector3.Cross(away, Vector3.up) * side).normalized * moveSpeed;
            _jumpTime = 0.5f;
            VerticalSpeed = Mathf.Sqrt(jumpHeight * -2f * gravity);
            // AI: Keep the lens heading continuous without changing the ladder-relative launch vector.
            transform.Rotate(Vector3.up * LookYaw);
            LookYaw = 0f;
            Climber.Release();
            jumpingOff = true;
        }

        // 1. Mouse Look
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        // AI: Resolve stance first so a low ceiling also prevents sprinting after key release.
        // AI: Keep a restored crouch until the player presses and releases a crouch key.
        bool crouchHeld = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(_alternateCrouchKey);
        _resumeCrouch &= !crouchHeld;
        SetCrouching(crouchHeld || _resumeCrouch);
        Sprinting = !isCrouching && Input.GetKey(KeyCode.LeftShift);
        var traversal = _walking;
        var localMoveSpeed = moveSpeed;
        if (isCrouching)
        {
            traversal = _crouching;
            localMoveSpeed *= crouchSpeedFactor;
        }
        else if (Sprinting)
        {
            traversal = _sprinting;
#if UNITY_EDITOR
            if (Input.GetKey(KeyCode.Tab))
            {
                localMoveSpeed *= superSpringSpeedFactor;
            }
            else
#endif
            {
                localMoveSpeed *= sprintSpeedFactor;
            }
        }

        _viewPivot.localPosition = Vector3.Lerp(_viewPivot.localPosition, ViewPosition, 1f - Mathf.Exp(-20f * Time.deltaTime));

        // Rotate the camera up/down
        if (!IsInDrivingMode)
        {
            // Rotate the Player body left/right
            transform.Rotate(Vector3.up * mouseX);

            // AI: Ease back from a steep ladder view when jumping.
            float limit = Mathf.Max(maxLookAngle, Mathf.Abs(_xRotation) - 180f * Time.deltaTime);
            _xRotation = Mathf.Clamp(_xRotation - mouseY, -limit, limit);
            _viewPivot.localRotation = Quaternion.Euler(_xRotation, 0f, 0f);
        }

        // 2. Movement
        float horizontal = Input.GetAxis("Horizontal"); // A/D
        float vertical   = Input.GetAxis("Vertical");   // W/S
#if UNITY_EDITOR
        if (!IsInDrivingMode && !jumpingOff && InteractionManager.Instance)
        {
            InteractionManager.Instance.MentalOverlay.ProcessInput(ref horizontal, ref vertical);
        }
#endif
        Vector3 move = transform.right * horizontal + transform.forward * vertical;
        Vector3 velocity = move * localMoveSpeed;
        if (_jumpTime > 0f)
        {
            // AI: Carry the launch away from the rungs before restoring air control.
            velocity = Vector3.Lerp(velocity, _jumpAway, Mathf.Clamp01(_jumpTime / 0.25f));
            _jumpTime = Mathf.Max(0f, _jumpTime - Time.deltaTime);
        }
        Vector3 start = transform.position;
        _controller.Move(velocity * Time.deltaTime);
        // AI: Sample horizontal travel before the gravity Move replaces controller velocity.
        if (Time.deltaTime > 0f)
        {
            PlanarVelocity = Vector3.ProjectOnPlane(transform.position - start, Vector3.up) / Time.deltaTime;
        }

        VerticalSpeed += gravity * Time.deltaTime;
        CollisionFlags flags = _controller.Move(Vector3.up * (VerticalSpeed * Time.deltaTime));
        bool grounded = _controller.isGrounded && !jumpingOff;
        SetTraversal(grounded ? traversal : _airborne, PlanarVelocity.magnitude, localMoveSpeed);
        if (grounded)
        {
            _jumpTime = 0f;
            VerticalSpeed = Input.GetButtonDown("Jump") ? Mathf.Sqrt(jumpHeight * -2f * gravity) : -2f;
        }
        else if ((flags & CollisionFlags.Above) != 0)
        {
            VerticalSpeed = Mathf.Min(VerticalSpeed, 0f);
        }
    }

    private void SetCrouching(bool crouch)
    {
        if (crouch == isCrouching || IsInDrivingMode)
        {
            return;
        }

        if (!crouch)
        {
            // AI: Check the extra space above the crouched capsule before standing.
            float radius = _controller.radius - _controller.skinWidth;
            Vector3 top = transform.TransformPoint(_standingCenter) + Vector3.up * (_standingHeight * 0.5f - _controller.radius);
            Vector3 bottom = top - Vector3.up * (_standingHeight - _controller.height);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, _overlaps, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == _overlaps.Length)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                if (!_overlaps[i].transform.IsChildOf(transform))
                {
                    return;
                }
            }
        }

        _resumeCrouch &= crouch;
        isCrouching = crouch;
        float height = crouch ? Mathf.Min(_crouchHeight, _standingHeight) : _standingHeight;
        float drop = _standingHeight - height;
        _controller.height = height;
        _controller.center = _standingCenter - Vector3.up * (drop * 0.5f);
    }
}
