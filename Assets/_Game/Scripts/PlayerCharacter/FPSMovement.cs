using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class FPSMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;       // Walking speed
    public float sprintSpeedFactor = 5f; // Sprint speed factor
    public float superSpringSpeedFactor = 10f; // Super sprint speed factor
    public float crouchSpeedFactor = 0.5f; // Crouch speed factor
    public bool isCrouching = false; // Is the player crouching?
    public float jumpHeight = 2f;      // Jump power

    [Header("Mouse Look Settings")]
    public float mouseSensitivity = 2f; // Look sensitivity
    public float maxLookAngle = 60f;    // Up/down clamp

    [Header("Physics")]
    public float gravity = -9.81f;

    private CharacterController _controller;
    [SerializeField] private Transform _viewPivot;
    private float _xRotation = 0f;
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

    void Start()
    {
        // Get the CharacterController
        _controller = GetComponent<CharacterController>();

        // Get the default height and center
        _standingHeight = _controller.height;
        _standingCenter = _controller.center;

        // AI: Older player setups without Cinemachine still use the camera directly.
        if (_viewPivot == null)
        {
            _viewPivot = GetComponentInChildren<Camera>().transform;
        }

        _standingView = _viewPivot.localPosition;
        // Lock the cursor to the game window
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        _controller.Move(Vector3.down * 0.1f);
    }

    void Update()
    {
        PlanarVelocity = Vector3.zero;
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            _viewPivot.localRotation = Quaternion.Euler(_xRotation, 0f, 0f);
            return;
        }

        // 1. Mouse Look
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        // AI: Resolve stance first so a low ceiling also prevents sprinting after key release.
        SetCrouching(Input.GetKey(KeyCode.LeftControl) || Input.GetKey(_alternateCrouchKey));
        Sprinting = !isCrouching && Input.GetKey(KeyCode.LeftShift);
        var localMoveSpeed = moveSpeed;
        if (isCrouching)
        {
            localMoveSpeed *= crouchSpeedFactor;
        }
        else if (Sprinting)
        {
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

        Vector3 view = _standingView - Vector3.up * (_standingHeight - _controller.height);
        _viewPivot.localPosition = Vector3.Lerp(_viewPivot.localPosition, view, 1f - Mathf.Exp(-20f * Time.deltaTime));

        // Rotate the camera up/down
        if (!IsInDrivingMode)
        {
            // Rotate the Player body left/right
            transform.Rotate(Vector3.up * mouseX);

            _xRotation -= mouseY;
            _xRotation = Mathf.Clamp(_xRotation, -maxLookAngle, maxLookAngle);
            _viewPivot.localRotation = Quaternion.Euler(_xRotation, 0f, 0f);
        }

        // 2. Movement
        float horizontal = Input.GetAxis("Horizontal"); // A/D
        float vertical   = Input.GetAxis("Vertical");   // W/S
        Vector3 move = transform.right * horizontal + transform.forward * vertical;
        Vector3 start = transform.position;
        _controller.Move(move * localMoveSpeed * Time.deltaTime);
        // AI: Sample horizontal travel before the gravity Move replaces controller velocity.
        if (Time.deltaTime > 0f)
        {
            PlanarVelocity = Vector3.ProjectOnPlane(transform.position - start, Vector3.up) / Time.deltaTime;
        }

        VerticalSpeed += gravity * Time.deltaTime;
        CollisionFlags flags = _controller.Move(Vector3.up * (VerticalSpeed * Time.deltaTime));
        if (_controller.isGrounded)
        {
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

        isCrouching = crouch;
        float height = crouch ? Mathf.Min(_crouchHeight, _standingHeight) : _standingHeight;
        float drop = _standingHeight - height;
        _controller.height = height;
        _controller.center = _standingCenter - Vector3.up * (drop * 0.5f);
    }
}
