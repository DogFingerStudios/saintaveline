// AI: Manage the player cameras and suppress perspective changes during scene transitions.
using Unity.Cinemachine;
using UnityEngine;

public class CameraToggle : MonoBehaviour
{
    [SerializeField] private CinemachineBrain _brain;
    [SerializeField] private CinemachineCamera _firstPerson;
    [SerializeField] private CinemachineCamera _thirdPerson;
    [SerializeField] private CinemachineCamera _truck;
    [SerializeField] private CinemachineCamera _boat;
    [SerializeField, Min(0.1f)] private float _vehicleBlendTime = 0.6f;
    [SerializeField] private KeyCode _toggleKey = KeyCode.BackQuote;

    [Header("Pistol aiming")]
    [SerializeField] private Vector3 _aimShoulder = new Vector3(0.52f, 0.025f, 0f);
    [SerializeField] private float _aimDistance = 1.55f;
    [SerializeField] private float _aimFov = 45f;
    private CinemachineThirdPersonFollow _follow;
    private Vector3 _normalShoulder;
    private float _normalDistance;
    private float _normalSide;
    private float _normalFov;
    private float _aimBlend;
    private FPSMovement _movement;
    private string _normalIgnoreTag;
    private float _ladderBlend;

    private void Awake()
    {
        _follow = _thirdPerson.GetComponent<CinemachineThirdPersonFollow>();
        _movement = GetComponent<FPSMovement>();
        _normalIgnoreTag = _follow.AvoidObstacles.IgnoreTag;
        _normalShoulder = _follow.ShoulderOffset;
        _normalDistance = _follow.CameraDistance;
        _normalSide = _follow.CameraSide;
        _normalFov = _thirdPerson.Lens.FieldOfView;
    }

    public void UpdatePistolAim(bool aiming)
    {
        // AI: Keep collision avoidance active throughout the shoulder transition.
        if (!aiming && _aimBlend == 0f)
        {
            return;
        }
        _aimBlend = Mathf.MoveTowards(_aimBlend, aiming ? 1f : 0f, Time.deltaTime / 0.2f);
        float t = Mathf.SmoothStep(0f, 1f, _aimBlend);
        if (BottomTypewriter.Instance)
        {
            BottomTypewriter.Instance.SetAimBlend(t);
        }
        ApplyFollowSettings();
    }

    private void ApplyFollowSettings()
    {
        float blend = Mathf.SmoothStep(0f, 1f, _ladderBlend);
        float aim = Mathf.SmoothStep(0f, 1f, _aimBlend);
        Vector3 shoulder = Vector3.Lerp(_normalShoulder, new Vector3(0f, -0.55f, 0f), blend);
        Vector3 sight = Vector3.Lerp(_aimShoulder, new Vector3(0.28f, -0.09f, 0f), blend);
        float distance = Mathf.Lerp(_normalDistance, 4.35f, blend);
        _follow.ShoulderOffset = Vector3.Lerp(shoulder, sight, aim);
        _follow.CameraDistance = Mathf.Lerp(distance, _aimDistance, aim);
        _follow.CameraSide = Mathf.Lerp(_normalSide, 1f, aim);
        _thirdPerson.Lens.FieldOfView = Mathf.Lerp(_normalFov, _aimFov, aim);
    }

    public Transform TruckView => _truck.transform;
    public bool ThirdPerson => _thirdPerson.Priority.Value > _firstPerson.Priority.Value;
    public bool OnFoot => !_truck.enabled && !_boat.enabled;

    private void OnEnable()
    {
        CinemachineCore.BlendCreatedEvent.AddListener(ConfigureBlend);
    }

    private void OnDisable()
    {
        CinemachineCore.BlendCreatedEvent.RemoveListener(ConfigureBlend);
        if (_follow && _ladderBlend > 0f)
        {
            _follow.AvoidObstacles.IgnoreTag = _normalIgnoreTag;
            _ladderBlend = 0f;
            ApplyFollowSettings();
        }
    }

    public void EnterTruck()
    {
        _truck.enabled = true;
    }

    public void EnterBoat(Transform anchor)
    {
        _boat.Follow = anchor;
        _boat.enabled = true;
    }

    public void ExitVehicle()
    {
        // AI: The on-foot priorities stay unchanged while the vehicle camera is live.
        _truck.enabled = false;
        _boat.enabled = false;
        _boat.Follow = null;
    }

    private bool IsVehicleCamera(ICinemachineCamera camera)
    {
        return ReferenceEquals(camera, _truck) || ReferenceEquals(camera, _boat);
    }

    private void ConfigureBlend(CinemachineCore.BlendEventParams change)
    {
        if (!ReferenceEquals(change.Origin, _brain))
        {
            return;
        }

        var blend = change.Blend;
        if (IsVehicleCamera(blend.CamA) || IsVehicleCamera(blend.CamB))
        {
            // AI: Moving the player to a seat or exit also moves its child cameras.
            // AI: Start at the last rendered pose so that teleport never appears on screen.
            blend.CustomBlender = new VehicleBlend(_brain.State);
            blend.Duration = _vehicleBlendTime;
        }
    }

    private sealed class VehicleBlend : CinemachineBlend.IBlender
    {
        private readonly CameraState _start;

        public VehicleBlend(CameraState start)
        {
            _start = start;
        }

        public CameraState GetIntermediateState(ICinemachineCamera from, ICinemachineCamera to, float t)
        {
            return CameraState.Lerp(_start, to.State, t);
        }
    }

    private void UpdateLadderCamera()
    {
        bool climbing = _movement && _movement.Climber.Attached;
        if (!climbing && _ladderBlend <= 0f)
        {
            return;
        }

        // AI: The open lattice has a solid physics proxy. Keep all other obstacle checks active.
        _follow.AvoidObstacles.IgnoreTag = climbing ? "LadderFrame" : _normalIgnoreTag;
        _ladderBlend = Mathf.MoveTowards(_ladderBlend, climbing ? 1f : 0f, Time.deltaTime * 4f);
        ApplyFollowSettings();
    }

    internal void SetPerspective(bool thirdPerson)
    {
        _thirdPerson.Priority = _firstPerson.Priority.Value + (thirdPerson ? 1 : -1);
    }

    private void Update()
    {
        UpdateLadderCamera();
        if (!SceneLoader.IsLoading && OnFoot && Cursor.lockState == CursorLockMode.Locked && Input.GetKeyDown(_toggleKey))
        {
            SetPerspective(!ThirdPerson);
        }
    }
}
