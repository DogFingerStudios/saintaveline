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

    private CharacterController controller;
    private Vector3 velocity;          
    [SerializeField] private Transform _viewPivot;
    private float xRotation = 0f;
    private float cachedXRotation;
    private float _standingHeight;
    private Vector3 _standingCenter;
    private Vector3 _standingView;
    private Transform _visuals;
    private Vector3 _standingScale;
    private Vector3 _standingPosition;
    private readonly Collider[] _overlaps = new Collider[16];

    public bool IsInDrivingMode = false;

    void Start()
    {
        // Get the CharacterController
        controller = GetComponent<CharacterController>();

        // Get the default height and center
        _standingHeight = controller.height;
        _standingCenter = controller.center;

        // AI: Older player setups without Cinemachine still use the camera directly.
        if (_viewPivot == null)
        {
            _viewPivot = GetComponentInChildren<Camera>().transform;
        }

        _standingView = _viewPivot.localPosition;
        _visuals = transform.Find("PlayerVisuals");
        if (_visuals != null)
        {
            _standingScale = _visuals.localScale;
            _standingPosition = _visuals.localPosition;
        }

        // Lock the cursor to the game window
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        controller.Move(Vector3.down * 0.1f);
    }

    void Update()
    {
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            _viewPivot.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
            return;
        }

        // 1. Mouse Look
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        // Sprint speed factor
        var localMoveSpeed = moveSpeed;
        if (Input.GetKey(KeyCode.LeftShift))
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

        SetCrouching(Input.GetKey(KeyCode.LeftControl));
        if (isCrouching)
        {
            localMoveSpeed *= crouchSpeedFactor;
        }

        // Rotate the camera up/down
        if (!IsInDrivingMode)
        {
            // Rotate the Player body left/right
            transform.Rotate(Vector3.up * mouseX);

            xRotation -= mouseY;
            xRotation = Mathf.Clamp(xRotation, -maxLookAngle, maxLookAngle);
            _viewPivot.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        }

        // 2. Movement
        float horizontal = Input.GetAxis("Horizontal"); // A/D
        float vertical   = Input.GetAxis("Vertical");   // W/S
        Vector3 move = transform.right * horizontal + transform.forward * vertical;
        controller.Move(move * localMoveSpeed * Time.deltaTime);

        // 3. Gravity & Jump
        if (controller.isGrounded && velocity.y < 0)
        {
            velocity.y = -2f; // keep the player grounded
        }

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);

        if (Input.GetButtonDown("Jump") && controller.isGrounded)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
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
            float radius = controller.radius - controller.skinWidth;
            Vector3 top = transform.TransformPoint(_standingCenter) + Vector3.up * (_standingHeight * 0.5f - controller.radius);
            Vector3 bottom = top - Vector3.up * (_standingHeight - controller.height);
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
        float height = crouch ? Mathf.Min(1f, _standingHeight) : _standingHeight;
        float drop = _standingHeight - height;
        controller.height = height;
        controller.center = _standingCenter - Vector3.up * (drop * 0.5f);
        _viewPivot.localPosition = _standingView - Vector3.up * drop;
        if (_visuals != null)
        {
            _visuals.localPosition = _standingPosition - Vector3.up * (drop * 0.5f);
            _visuals.localScale = Vector3.Scale(_standingScale, new Vector3(1f, height / _standingHeight, 1f));
        }
    }
}
