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

    public Transform TruckView => _truck.transform;
    public bool OnFoot => !_truck.enabled && !_boat.enabled;

    private void OnEnable()
    {
        CinemachineCore.BlendCreatedEvent.AddListener(ConfigureBlend);
    }

    private void OnDisable()
    {
        CinemachineCore.BlendCreatedEvent.RemoveListener(ConfigureBlend);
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

    private void Update()
    {
        if (OnFoot && Cursor.lockState == CursorLockMode.Locked && Input.GetKeyDown(_toggleKey))
        {
            int firstPriority = _firstPerson.Priority.Value;
            _thirdPerson.Priority = _thirdPerson.Priority.Value > firstPriority
                ? firstPriority - 1
                : firstPriority + 1;
        }
    }
}
