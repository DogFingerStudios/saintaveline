using KeepDriving;
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(CarMotion), typeof(CarAudio))]
public sealed class TruckEntity : VehicleEntity
{
    [SerializeField] private GameObject _driverPrefab;
    [SerializeField] private AnimationClip _seatedPose;
    [SerializeField] private Sprite _mapIcon;
    private Camera _mapCamera;
    private SpriteRenderer _marker;
    private GameObject _driver;
    private bool _driverReady;
    private readonly System.Collections.Generic.List<Renderer> _head = new();
    [SerializeField, Min(.1f)] private float _suspensionTravel = .65f;
    private TruckGround _ground;
    private Rigidbody _body;
    private CarMotion _motion;
    private CarAudio _audio;
    private AudioSource _horn;
    private TruckEffects _effects;
    private PhysicsMaterial _grip;
    private bool _grounded, _paved, _boost, _brake, _cabin;
    private float _throttle, _steerInput, _steering, _load, _yaw, _pitch, _lastLook;
    private float _zoom = 7f;
    private readonly RaycastHit[] _obstacles = new RaycastHit[16];
    private static readonly Vector3 _seat = new(-.48f, 1.22f, 1.36f);

    private Vector3 _lastBodyPosition;
    private float _roadSpeed;
    private bool _chassisSupported;
    private float _stoppedTime;

    private float Scale => Mathf.Abs(transform.lossyScale.y);
    protected override bool CanPark => _stoppedTime >= .1f;
    internal int SpeedKmh => Mathf.RoundToInt(_roadSpeed * 3.6f);
    internal bool Skidding => _effects.Skidding;
    internal bool InCabin => Occupied && _cabin;
    private bool Active => Occupied && InputManager.Instance.CurrentState == InputState.Gameplay;

    protected override void Awake()
    {
        base.Awake();
        _motion = GetComponent<CarMotion>();
        _audio = GetComponent<CarAudio>();
        _horn = GetComponent<AudioSource>();
        _body = GetComponent<Rigidbody>();
        _body.constraints = RigidbodyConstraints.FreezeRotation;
        // AI: CarMotion already supplies tire grip and rolling resistance.
        _grip = new PhysicsMaterial("Truck chassis")
        {
            staticFriction = 0f,
            dynamicFriction = 0f,
            frictionCombine = PhysicsMaterialCombine.Minimum
        };
        GetComponent<BoxCollider>().sharedMaterial = _grip;
        _ground = new TruckGround(_body, _suspensionTravel);
        _effects = new TruckEffects(transform, _audio);
    }

    private void Start()
    {
        var map = FindFirstObjectByType<MinimapLighting>();
        if (map && _mapIcon && map.TryGetComponent(out _mapCamera))
        {
            _marker = new GameObject("Parked truck").AddComponent<SpriteRenderer>();
            _marker.gameObject.layer = LayerMask.NameToLayer("MinimapLayer");
            _marker.transform.SetParent(transform, false);
            _marker.sprite = _mapIcon;
        }

        for (int i = 0; i < 3; i++)
        {
            if (!_ground.Sample(true, out float lift, out Quaternion rotation, out _paved))
            {
                break;
            }
            _body.position += Vector3.up * lift;
            _body.rotation = rotation;
            _grounded = true;
        }
    }

    private void CreateDriver()
    {
        Transform mount = transform.Find("Rectangle Body");
        _driver = Instantiate(_driverPrefab, mount, false);
        _driver.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        var animator = _driver.GetComponent<Animator>();
        if (!animator || !animator.isHuman || !_seatedPose)
        {
            Debug.LogWarning("The driver needs a humanoid avatar and seated pose.", this);
            _driver.SetActive(false);
            return;
        }
        var head = animator.GetBoneTransform(HumanBodyBones.Head);
        foreach (var collider in _driver.GetComponentsInChildren<Collider>(true))
        {
            collider.enabled = false;
        }
        animator.enabled = false;
        animator.runtimeAnimatorController = null;
        animator.avatar = null;
        _seatedPose.SampleAnimation(_driver, _seatedPose.length);
        _driverReady = true;
        _driver.transform.localPosition += new Vector3(-.48f, 1.14f, 1.24f) - mount.InverseTransformPoint(head.position);
        foreach (var renderer in _driver.GetComponentsInChildren<Renderer>(true))
        {
            string part = renderer.gameObject.name;
            if (part.StartsWith("Head1_") || part.StartsWith("haircut_") ||
                part.StartsWith("helmet_") || part.StartsWith("cap_"))
            {
                _head.Add(renderer);
            }
        }
    }

    private void UpdateDriverView()
    {
        foreach (var renderer in _head)
        {
            renderer.forceRenderingOff = _cabin;
        }
        _yaw = _cabin ? 0f : transform.eulerAngles.y;
        _pitch = _cabin ? 0f : 12f;
    }

    protected override void SetDriving(bool driving)
    {
        if (WeatherController.Instance)
        {
            WeatherController.Instance.CabinTruck = driving ? this : null;
        }

        _throttle = _steerInput = _steering = _load = 0f;
        _boost = _brake = false;
        _lastBodyPosition = _body.position;
        _roadSpeed = 0f;
        _stoppedTime = 0f;
        _chassisSupported = false;
        if (driving && !_driver)
        {
            CreateDriver();
        }
        _driver.SetActive(driving && _driverReady);
        UpdateDriverView();
        _lastLook = Time.time;
        if (!driving)
        {
            _horn.Stop();
            _body.linearVelocity = Vector3.zero;
            _effects.Stop();
        }
        _body.collisionDetectionMode = CollisionDetectionMode.Discrete;
        _body.isKinematic = !driving;
        if (driving)
        {
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }
    }

    public override void ProcessControlInput()
    {
        _throttle = Input.GetAxisRaw("Vertical");
        _steerInput = Input.GetAxisRaw("Horizontal");
        _brake = Input.GetKey(KeyCode.Space);
        _boost = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        if (Input.GetMouseButton(1) && !_horn.isPlaying)
        {
            _horn.Play();
        }
        else if (!Input.GetMouseButton(1) && _horn.isPlaying)
        {
            _horn.Stop();
        }

        if (Input.GetKeyDown(KeyCode.BackQuote))
        {
            _cabin = !_cabin;
            UpdateDriverView();
        }
        float dx = Input.GetAxis("Mouse X");
        float dy = Input.GetAxis("Mouse Y");
        if (dx != 0f || dy != 0f)
        {
            _lastLook = Time.time;
            _yaw += dx * 2f;
            _pitch = Mathf.Clamp(_pitch - dy * 2f, -45f, 70f);
        }
        _zoom = Mathf.Clamp(_zoom - Input.mouseScrollDelta.y * .5f, 6f, 11f);
    }

    private void FixedUpdate()
    {
        if (!Occupied)
        {
            return;
        }

        float dt = Time.fixedDeltaTime;
        // AI: Measure completed physics steps so blocked drive input and suspension lift cannot inflate speed.
        Vector3 travel = (_body.position - _lastBodyPosition) / dt;
        _lastBodyPosition = _body.position;
        float verticalSpeed = Mathf.Abs(travel.y);
        travel.y = 0f;
        _roadSpeed = travel.magnitude;
        if (_roadSpeed < .25f)
        {
            _roadSpeed = 0f;
            travel = Vector3.zero;
        }
        bool powered = Active && IsAlive;
        bool brake = !powered || _brake;
        float throttle = powered ? _throttle : 0f;
        _steering = _motion.StepSteering(_steering, powered ? _steerInput : 0f, dt);
        Vector3 forward = Vector3.ProjectOnPlane(_body.rotation * Vector3.forward, Vector3.up).normalized;
        Vector3 velocity = _body.linearVelocity;
        float previous = Vector3.Dot(velocity, forward);
        float yawRate = 0f;
        _grounded = _ground.Sample(false, out float lift, out Quaternion slope, out _paved);
        // AI: Preserve takeoff momentum while the wheels are separating from the surface.
        if (_grounded && lift < -.05f && Vector3.Dot(velocity, slope * Vector3.up) > .5f)
        {
            _grounded = false;
        }
        bool settled = _roadSpeed == 0f && verticalSpeed < .75f && (_grounded || _chassisSupported);
        _chassisSupported = false;
        _stoppedTime = settled ? _stoppedTime + dt : 0f;

        if (_grounded)
        {
            float traction = _paved ? 1f : _motion.OffRouteTraction;
            Vector3 next = _motion.Step(velocity, forward, throttle, _boost, brake, dt, traction);
            Vector3 normal = slope * Vector3.up;
            float climb = -Vector3.Dot(next, normal) / normal.y;
            next.y = climb + lift * (1f - Mathf.Exp(-20f * dt)) / dt - Physics.gravity.y * dt;
            _body.linearVelocity = next;
            yawRate = _motion.YawRate(_steering, Vector3.Dot(next, forward), traction, brake);
            Quaternion heading = Quaternion.AngleAxis(yawRate * dt, Vector3.up);
            _body.MoveRotation(heading * Quaternion.Slerp(_body.rotation, slope, 1f - Mathf.Exp(-15f * dt)));
        }
        else
        {
            // AI: Rotation is controller-driven, so recover pitch and roll in flight while preserving yaw.
            Quaternion level = Quaternion.LookRotation(forward, Vector3.up);
            _body.MoveRotation(Quaternion.Slerp(_body.rotation, level, 1f - Mathf.Exp(-3f * dt)));
            _body.AddForce(Physics.gravity * (_motion.GravityMultiplier - 1f), ForceMode.Acceleration);
        }

        float speed = Vector3.Dot(travel, forward);
        float acceleration = (Vector3.Dot(_body.linearVelocity, forward) - previous) / dt;
        _load = !brake && throttle != 0f
            ? Mathf.Lerp(.2f, 1f, Mathf.InverseLerp(0f, 8f, acceleration * Mathf.Sign(throttle))) : 0f;
        float lateral = Mathf.Abs(Vector3.Dot(travel, Vector3.Cross(Vector3.up, forward)));
        _effects.Step(speed, lateral, _steering, acceleration, yawRate, _grounded, dt);
    }

    // AI: A truck high-centered on an obstacle can be parked even with its wheels off the ground.
    private void OnCollisionStay(Collision collision)
    {
        for (int i = 0; i < collision.contactCount && !_chassisSupported; i++)
        {
            _chassisSupported = collision.GetContact(i).normal.y >= .6f;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (Occupied && collision.contactCount > 0)
        {
            _audio.PlayImpact(Mathf.Abs(Vector3.Dot(collision.relativeVelocity, collision.GetContact(0).normal)));
        }
    }

    private void LateUpdate()
    {
        if (_marker && _mapCamera)
        {
            _marker.enabled = !Occupied;
            Vector3 point = transform.position;
            point.y = _mapCamera.transform.position.y - 12f;
            _marker.transform.SetPositionAndRotation(point, Quaternion.Euler(90f, transform.eulerAngles.y, 0f));
            _marker.transform.localScale = Vector3.one * (_mapCamera.orthographicSize * .13f);
        }

        float speed = _roadSpeed;
        _audio.UpdateMix(Active && IsAlive, _cabin, speed, speed * 3.6f / _motion.MaxForwardKmh,
            Active ? _load : 0f, _boost && _load > 0f, _grounded, _paved);
        if (!Active && _horn.isPlaying)
        {
            _horn.Stop();
        }
        if (!Occupied)
        {
            return;
        }

        _effects.UpdateSound(Active);
        Vector3 seat = _driver.transform.parent.TransformPoint(_seat);
        FollowSeat(seat);
        if (_cabin)
        {
            _yaw = Mathf.Clamp(_yaw, -95f, 95f);
            View.SetPositionAndRotation(seat, transform.rotation * Quaternion.Euler(_pitch, _yaw, 0f));
            return;
        }
        if (Time.time - _lastLook > 1.25f)
        {
            float follow = 1f - Mathf.Exp(-3.5f * Time.deltaTime);
            _yaw = Mathf.LerpAngle(_yaw, transform.eulerAngles.y, follow);
            _pitch = Mathf.Lerp(_pitch, 12f, follow);
        }
        Quaternion look = Quaternion.Euler(_pitch, _yaw, 0f);
        Vector3 pivot = transform.position + Vector3.up * (1.9f * Scale);
        Vector3 back = look * Vector3.back;
        float distance = _zoom * Scale;
        int count = Physics.SphereCastNonAlloc(pivot, .25f, back, _obstacles, distance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (_obstacles[i].rigidbody != _body)
            {
                distance = Mathf.Min(distance, _obstacles[i].distance);
            }
        }
        View.SetPositionAndRotation(pivot + back * distance, look);
    }

    private void OnDestroy()
    {
        _effects?.Dispose();
        Destroy(_grip);
    }
}
