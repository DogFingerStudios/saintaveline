// AI: Keep cab controls separate from the parked vehicle inventory access point.
#nullable enable
using System.Collections.Generic;
using UnityEngine;

public abstract class VehicleEntity : PoweredVehicle, IPlayerControl
{
    private readonly List<Behaviour> _suspended = new();
    private readonly List<Renderer> _hidden = new();
    private PlayerInteractor? _controls;
    private CharacterController _controller = null!;
    private CameraToggle _cameras = null!;
    private Vector3 _entryPosition;
    private bool _blocked;

    [SerializeField] private InventoryAccessPoint? _cargoAccess;
    [SerializeField] private string _cargoName = "Truck";
    public override string TransferName => _cargoName;
    public override Vector3 AccessPosition => _cargoAccess ? _cargoAccess!.Position : base.AccessPosition;
    public override bool IsAccessible => base.IsAccessible && !Occupied &&
        (_cargoAccess == null || _cargoAccess.Available);

    protected bool Occupied => _controls != null;
    protected Transform View => _cameras.TruckView;
    protected abstract bool CanPark { get; }
    protected abstract void SetDriving(bool driving);
    public abstract void ProcessControlInput();

    public List<InteractionData> Interactions { get; } = new();
    internal bool InteractionBlocked => Occupied ? !CanPark || _blocked : !IsAlive;
    public string HoverText => $"{DrivingHint}\n{Status}";
    private string DrivingHint => !Occupied
        ? (IsAlive ? "Press [Q] to enter truck" : "Truck disabled")
        : !CanPark ? "Stop to exit" : _blocked ? "Exit blocked — move the truck" : "Press [Q] to exit truck";

    public void OnFocus()
    {
    }

    public void OnDefocus()
    {
    }

    public void Interact(GameEntity? interactor = null)
    {
        if (Occupied)
        {
            if (CanPark && TryExit(out Vector3 position))
            {
                Release(position);
            }
            else
            {
                _blocked = CanPark;
            }
            return;
        }

        var input = PlayerInteractor.Instance;
        if (input == null || input.FocusedObject != gameObject)
        {
            return;
        }

        TryEnter(input);
    }

    protected bool TryEnter(PlayerInteractor input, bool resuming = false)
    {
        if (Occupied || (!resuming && !IsAlive) || !input || input.ActiveControl != null)
        {
            return false;
        }
        var player = input.Player;
        _controller = player.GetComponent<CharacterController>();
        var movement = player.GetComponent<FPSMovement>();
        if (!_controller || !_controller.enabled || !movement || !movement.enabled)
        {
            return false;
        }

        if (!player.TryGetComponent(out _cameras) || !_cameras.isActiveAndEnabled || !_cameras.OnFoot)
        {
            return false;
        }

        _controls = input;
        _entryPosition = player.transform.position;
        _cameras.EnterTruck();
        Suspend(movement);
        Suspend(player.GetComponent<FootstepAudio>());
        _controller.enabled = false;
        foreach (var renderer in player.GetComponentsInChildren<Renderer>())
        {
            if (renderer.enabled && (renderer is MeshRenderer || renderer is SkinnedMeshRenderer)
                && !renderer.GetComponentInParent<MinimapPlayerIcon>())
            {
                renderer.enabled = false;
                _hidden.Add(renderer);
            }
        }

        input.SetControl(this);
        _blocked = false;
        SetDriving(true);
        return true;
    }

    private void Suspend(Behaviour component)
    {
        if (component && component.enabled)
        {
            _suspended.Add(component);
            component.enabled = false;
        }
    }

    protected void FollowSeat(Vector3 seat)
    {
        _controller.transform.SetPositionAndRotation(seat, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
        if (!CanPark)
        {
            _blocked = false;
        }
    }

    private bool TryExit(out Vector3 position)
    {
        float radius = _controller.radius;
        float half = Mathf.Max(radius, _controller.height * .5f);
        var box = GetComponent<BoxCollider>();
        float clearance = box.size.x * .5f * Mathf.Abs(transform.lossyScale.x) + radius + .54f;
        float reach = box.size.y * Mathf.Abs(transform.lossyScale.y) + 1f;
        for (int i = 0; i < 6; i++)
        {
            Vector3 side = transform.right * (i % 2 == 0 ? -clearance : clearance);
            Vector3 point = transform.position + side + transform.TransformVector(Vector3.forward * (1.6f - i / 2 * 1.6f));
            if (!Physics.Raycast(point + Vector3.up, Vector3.down, out var hit, reach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.normal.y < .7f)
            {
                continue;
            }

            Vector3 bottom = hit.point + Vector3.up * (radius + .1f);
            Vector3 top = bottom + Vector3.up * (2f * (half - radius));
            if (!Physics.CheckCapsule(bottom, top, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                position = (bottom + top) * .5f - _controller.transform.TransformVector(_controller.center);
                return true;
            }
        }
        position = default;
        return false;
    }

    private void Release(Vector3 position)
    {
        SetDriving(false);
        _controller.transform.position = position;
        if (_cameras)
        {
            _cameras.ExitVehicle();
        }
        _controller.enabled = true;
        foreach (var component in _suspended)
        {
            if (component)
            {
                component.enabled = true;
            }
        }
        _suspended.Clear();
        foreach (var renderer in _hidden)
        {
            if (renderer)
            {
                renderer.enabled = true;
            }
        }
        _hidden.Clear();
        _controls!.SetControl(null);
        _controls = null;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (Occupied && _controller)
        {
            Release(TryExit(out var position) ? position : _entryPosition);
        }
    }
}
