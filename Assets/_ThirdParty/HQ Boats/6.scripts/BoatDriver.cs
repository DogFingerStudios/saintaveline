// AI: BoatDriver.cs - throttle, rudder, and camera handoff for piloting a floating boat
// AI: Unity 6000.0.43f1, ASCII only, braces on new lines, private fields use underscore.
#nullable enable
using SaintAveline.Persistence;
using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(0)]
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(AudioSource))]
public class BoatDriver : PoweredVehicle
{
    [Header("References")]
    public BoatWaterDetector WaterDetector = null!;

    [Header("Engine")]
    [SerializeField] private float _maxThrust = 50000f; // AI: Newtons at full ahead
    [SerializeField] private float _reverseThrustFactor = 0.4f; // AI: reverse is weaker
    [SerializeField] private float _throttleChangeRate = 3f; // AI: units per second toward target
    //[SerializeField] private Transform _propulsorPoint = null!; // AI: where thrust is applied (stern)
    [SerializeField] private float _forwardThrottle = 1.0f;
    [SerializeField] private float _reverseThrottle = 1.0f;
    [SerializeField] private float _leftSteer = 1.0f;
    [SerializeField] private float _rightSteer = 1.0f;

    [Header("Rudder / Turning")]
    [SerializeField] private float _rudderTorque = 25000f; // AI: yaw torque scale
    [SerializeField] private float _rudderResponse = 5.0f; // AI: steer smoothing rate
    [SerializeField] private float _maxRudderVisual = 25f; // AI: deg, optional visual wheel/helm
    [SerializeField] private Transform _steeringWheelVisual = null!;

    [Header("Hydrodynamic Drag")]
    [SerializeField] private float _lateralWaterResistance = 600f; // AI: fights side slip (quadratic-ish)
    [SerializeField] private float _longitudinalDrag = 100f; // AI: limits top speed (quadratic-ish)
    [SerializeField] private float _brakeDragMultiplier = 3.0f; // AI: extra drag when Space is held

    [Header("Pilot Handoff")]
    [SerializeField] private Transform _pilotCameraAnchor = null!; // AI: camera mount while piloting
    [SerializeField] private Transform _pilotSeat = null!; // AI: where player sits while piloting
    [SerializeField] private Transform _seatedDriver = null!;
    private readonly List<SkinnedMeshRenderer> _hiddenMeshes = new();
    private Quaternion _wheelRestRotation;
    [SerializeField] private float _cameraLerp = 10f; // AI: how fast camera snaps to anchor

    [Header("Input Map (WASD)")]
    [SerializeField] private KeyCode _enterExitKey = KeyCode.Q;
    [SerializeField] private KeyCode _throttleForwardKey = KeyCode.W;
    [SerializeField] private KeyCode _throttleReverseKey = KeyCode.S;
    [SerializeField] private KeyCode _steerLeftKey = KeyCode.A;
    [SerializeField] private KeyCode _steerRightKey = KeyCode.D;
    [SerializeField] private KeyCode _brakeKey = KeyCode.Space;

    [Header("Audio")]
    [SerializeField] private float _minPitch = 0.8f; // AI: low engine rumble at idle/low speed
    [SerializeField] private float _maxPitch = 1.5f; // AI: high rev at top speed
    [SerializeField] private float _maxSpeedForPitch = 20f; // AI: normalize pitch to this speed (m/s); adjust based on boat

    [Header("Dismount Points")]
    [SerializeField] private Transform _dismountPoint1 = null!;

    [Header("Boat Sounds")]
    [SerializeField] private AudioSource _motorSound = null!;
    //[SerializeField] private AudioSource _idleFloatingSound = null!;

    // AI: runtime state
    private Rigidbody _rb = null!;
    private bool _isPiloting = false;
    private float _throttleTarget = 0f; // AI: -1..+1
    private float _throttle = 0f; // AI: -1..+1 smoothed
    private float _steerTarget = 0f; // AI: -1..+1
    private float _steer = 0f; // AI: -1..+1 smoothed

    private Transform _playerRoot = null!;
    private MonoBehaviour? _disabledMovementA = null!; // AI: optional player movement component to disable
    private MonoBehaviour? _disabledMovementB = null!; // AI: optional secondary component
    private CameraToggle _cameras = null!;
    private Transform _originalPlayerParent = null!;

    private FPSMovement? _fpsMovement = null!;
    private FootstepAudio? _footstepAudio = null!;
    private CharacterController? _characterController = null!;

    public override bool TryCapture(FPSMovement movement, TraversalSnapshot state)
    {
        if (!_isPiloting || movement != _fpsMovement)
        {
            return false;
        }
        state.CaptureVehicle(_rb, _yRotation, _xRotation);
        return true;
    }

    public override bool TryResume(FPSMovement movement, TraversalSnapshot state)
    {
        if (movement != _fpsMovement || !_dismountPoint1 || !movement.enabled || _isPiloting)
        {
            return false;
        }
        BeginPiloting(movement.transform);
        if (!_isPiloting)
        {
            return false;
        }
        state.PlaceVehicle(_rb);
        _xRotation = Mathf.Clamp(state.LookPitch, 4f, _maxLookAngle);
        _yRotation = state.LookYaw;
        _pilotCameraAnchor.rotation = Quaternion.Euler(_xRotation, transform.eulerAngles.y + _yRotation, 0f);
        return true;
    }

    private void Start()
    {
        var playerObject = GameObject.FindGameObjectWithTag("Player");
        _fpsMovement = playerObject.GetComponent<FPSMovement>();
        _footstepAudio = playerObject.GetComponent<FootstepAudio>();
        _characterController = playerObject.GetComponent<CharacterController>();

        _rb = GetComponent<Rigidbody>();
        _motorSound.loop = true;
        if (_steeringWheelVisual != null)
        {
            _wheelRestRotation = _steeringWheelVisual.localRotation;
        }

        // AI: reasonable Rigidbody defaults for surface craft
        _rb.linearDamping = Mathf.Max(_rb.linearDamping, 0.5f);
        _rb.angularDamping = Mathf.Max(_rb.angularDamping, 2f);
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        InputManager.Instance.RegisterInputHandler(InputState.BoatDriving, ProcessInput);
    }

    private float _mouseSensitivity = 2f;
    private float _maxLookAngle = 60f;
    private float _xRotation = 0f;
    private float _yRotation = 0f;

    private void ProcessInput()
    {
        if (_isPiloting)
        {
            // AI: read inputs
            float localThrottle = 0f;
            if (Input.GetKey(_throttleForwardKey))
            {
                localThrottle += _forwardThrottle;
            }
            if (Input.GetKey(_throttleReverseKey))
            {
                localThrottle -= _reverseThrottle;
            }

            _throttleTarget = Mathf.Clamp(localThrottle, -1, 1);
            float localSteer = 0f;
            if (Input.GetKey(_steerLeftKey))
            {
                localSteer -= _leftSteer;
            }
            if (Input.GetKey(_steerRightKey))
            {
                localSteer += _rightSteer;
            }

            _steerTarget = Mathf.Clamp(localSteer, -1, 1);

            // AI: smooth control
            _throttle = Mathf.MoveTowards(_throttle, _throttleTarget, _throttleChangeRate * Time.deltaTime);
            _steer = Mathf.MoveTowards(_steer, _steerTarget, _rudderResponse * Time.deltaTime);

            // AI: optional exit
            if (Input.GetKeyDown(_enterExitKey) && !IsCoolingDown())
            {
                EndPiloting();
            }
        }

        if (_isPiloting)
        {
            _yRotation += Input.GetAxis("Mouse X") * _mouseSensitivity;
            _xRotation = Mathf.Clamp(_xRotation - Input.GetAxis("Mouse Y") * _mouseSensitivity, 4f, _maxLookAngle);
        }
    }

    private void LateUpdate()
    {
        if (!_isPiloting)
        {
            return;
        }

        // AI: Follow the interpolated hull heading without transferring wave roll to the horizon.
        Quaternion heading = Quaternion.Euler(_xRotation, transform.eulerAngles.y + _yRotation, 0f);
        _pilotCameraAnchor.rotation = Quaternion.Slerp(_pilotCameraAnchor.rotation, heading,
            1f - Mathf.Exp(-_cameraLerp * Time.deltaTime));
    }

    protected override void Update()
    {
        base.Update();
        // AI: visual wheel turn
        if (_steeringWheelVisual != null)
        {
            float angle = _steer * _maxRudderVisual;
            _steeringWheelVisual.localRotation = _wheelRestRotation * Quaternion.Euler(0f, 0f, -angle);
        }

        // AI: motor sound control
        if (_motorSound != null)
        {
            if (_isPiloting && IsAlive)
            {
                Vector3 vLocal = transform.InverseTransformDirection(_rb.linearVelocity);
                float speed = Mathf.Abs(vLocal.z);
                float normalizedSpeed = Mathf.Clamp01(speed / _maxSpeedForPitch);
                if (normalizedSpeed > 0.01f)
                {
                    if (!_motorSound.isPlaying)
                    {
                        _motorSound.Play();
                    }
                    _motorSound.pitch = Mathf.Lerp(_minPitch, _maxPitch, normalizedSpeed);
                }
                else
                {
                    if (_motorSound.isPlaying)
                    {
                        _motorSound.Stop();
                    }
                }
            }
            else
            {
                if (_motorSound.isPlaying)
                {
                    _motorSound.Stop();
                }
            }
        }

        if (_coolDownClock > 0f)
        {
            _coolDownClock -= Time.deltaTime;
        }
    }

    private void FixedUpdate()
    {
        // AI: apply propulsion and hydrodynamics only when piloting
        if (!_isPiloting)
        {
            return;
        }

        // AI: compute thrust
        float thrust = _throttle >= 0f ? _throttle * _maxThrust : _throttle * _maxThrust * _reverseThrustFactor;
        Vector3 thrustDir = transform.forward;
        //Vector3 thrustPos = _propulsorPoint != null ? _propulsorPoint.position : transform.position;
        //_rb.AddForceAtPosition(thrustDir * thrust, thrustPos, ForceMode.Force);        

        // AI: rudder torque scales with forward speed to avoid spinning in place
        Vector3 vLocal = transform.InverseTransformDirection(_rb.linearVelocity);
        float speedFactor = Mathf.Clamp01(Mathf.Abs(vLocal.z) / 2f); // AI: scale onset around 2 m/s
        float yawTorque = _steer * _rudderTorque * (0.3f + 0.7f * speedFactor);

        // AI: quadratic-like water resistance
        // AI: lateral (sideways) resistance
        Vector3 lateralLocal = new Vector3(vLocal.x, 0f, 0f);
        Vector3 lateralWorld = transform.TransformDirection(lateralLocal);
        Vector3 lateralDrag = -lateralWorld * _lateralWaterResistance * Mathf.Abs(vLocal.x);

        // AI: longitudinal drag
        Vector3 longWorld = transform.forward * vLocal.z;
        Vector3 longDrag = -longWorld * _longitudinalDrag * Mathf.Abs(vLocal.z);

        // Apply forces
        if (WaterDetector.IsOnWater)
        {
            if (IsAlive)
            {
                ConsumeFuel(_throttle, Time.fixedDeltaTime);
                _rb.AddForce(thrustDir * thrust, ForceMode.Force);
                _rb.AddTorque(Vector3.up * yawTorque, ForceMode.Force);
            }
            _rb.AddForce(lateralDrag, ForceMode.Force);
            _rb.AddForce(longDrag, ForceMode.Force);
        }

        // AI: brake drag
        if (Input.GetKey(_brakeKey))
        {
            _rb.AddForce(-_rb.linearVelocity * _brakeDragMultiplier, ForceMode.Force);
        }
    }

    public void BeginPiloting(Transform playerRoot)
    {
        if (_isPiloting || !_pilotCameraAnchor || !playerRoot.TryGetComponent(out _cameras)
            || !_cameras.isActiveAndEnabled || !_cameras.OnFoot)
        {
            return;
        }

        _playerRoot = playerRoot;
        _xRotation = 15f;
        _yRotation = 0f;
        _pilotCameraAnchor.rotation = Quaternion.Euler(_xRotation, transform.eulerAngles.y, 0f);
        _cameras.EnterBoat(_pilotCameraAnchor);

        // AI: disable common movement scripts if present; extend if you use different names
        _disabledMovementA = TryDisable<MonoBehaviour>(_playerRoot, "FPSMovement");
        _disabledMovementB = TryDisable<MonoBehaviour>(_playerRoot, "FirstPersonController");

        // AI: remember original player transform
        _originalPlayerParent = _playerRoot.parent;

        // AI: parent player to seat or boat
        Transform seat = _pilotSeat ? _pilotSeat : transform;
        _characterController!.enabled = false;
        _playerRoot.SetParent(seat);
        _playerRoot.localPosition = Vector3.zero;
        _playerRoot.localRotation = Quaternion.identity;

        // AI: Keep the player and camera active while the fitted helm pose replaces the on-foot meshes.
        if (_seatedDriver != null)
        {
            foreach (var mesh in _playerRoot.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!mesh.forceRenderingOff)
                {
                    mesh.forceRenderingOff = true;
                    _hiddenMeshes.Add(mesh);
                }
            }
            _seatedDriver.gameObject.SetActive(true);
        }

        _throttleTarget = 0f;
        _throttle = 0f;
        _steerTarget = 0f;
        _steer = 0f;
        _isPiloting = true;

        _fpsMovement!.IsInDrivingMode = true;
        _footstepAudio!.IsEnabled = false;

        BottomTypewriter.Instance?.Enqueue("Press [Q] to stop piloting the boat.");
        InputManager.Instance.SetPlayState(InputState.BoatDriving);
        this.StartCoolDown();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (_isPiloting && _playerRoot && _dismountPoint1 && InputManager.Instance)
        {
            EndPiloting();
        }
    }

    // AI: call to exit piloting and restore player
    public void EndPiloting()
    {
        if (!_isPiloting)
        {
            return;
        }
        _isPiloting = false;
        if (_seatedDriver != null)
        {
            _seatedDriver.gameObject.SetActive(false);
        }
        foreach (var mesh in _hiddenMeshes)
        {
            if (mesh != null)
            {
                mesh.forceRenderingOff = false;
            }
        }
        _hiddenMeshes.Clear();

        if (_cameras)
        {
            _cameras.ExitVehicle();
        }

        // AI: restore player parent and local transform
        if (_playerRoot != null)
        {
            _playerRoot.SetParent(_originalPlayerParent);
            _playerRoot.SetPositionAndRotation(_dismountPoint1.position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
        }

        // AI: re-enable movement scripts
        if (_disabledMovementA != null)
        {
            _disabledMovementA.enabled = true;
        }

        if (_disabledMovementB != null)
        {
            _disabledMovementB.enabled = true;
        }

        _disabledMovementA = null;
        _disabledMovementB = null;

        if (_motorSound != null && _motorSound.isPlaying)
        {
            _motorSound.Stop();
        }

        _characterController!.enabled = true;
        _fpsMovement!.IsInDrivingMode = false;
        _footstepAudio!.IsEnabled = true;
        this.StartCoolDown();
        InputManager.Instance.SetPlayState(InputState.Gameplay);
    }

    // AI: utility to find and disable a component by type name
    private T? TryDisable<T>(Transform root, string typeName)
        where T : MonoBehaviour
    {
        if (root == null)
        {
            return null;
        }

        T[] list = root.GetComponentsInChildren<T>(true);
        for (int i = 0; i < list.Length; i++)
        {
            T c = list[i];
            if (c != null && c.GetType().Name == typeName)
            {
                c.enabled = false;
                return c;
            }
        }

        return null;
    }

    // AI: convenience for external systems
    public override bool IsOccupied => IsPiloting();

    public bool IsPiloting()
    {
        return _isPiloting;
    }

    public float CurrentThrottle01()
    {
        return (_throttle + 1f) * 0.5f;
    }

    public float CurrentSteer01()
    {
        return (_steer + 1f) * 0.5f;
    }

    private const float _coolDownPeriod = 1f;
    private float _coolDownClock = 0f;

    private void StartCoolDown()
    {
        _coolDownClock = _coolDownPeriod;
    }

    public bool IsCoolingDown()
    {
        return _coolDownClock > 0f;
    }

}