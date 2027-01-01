// AI: Resolve reachable interaction targets and route player controls, including parked vehicle cargo.
#nullable enable
using TMPro;
using UnityEngine;

public interface IPlayerControl : IInteractable
{
    void ProcessControlInput();
}

/// <summary>
/// This script is attached to the Main Camera which is a child of the Player object.
/// 
/// When a player looks at an interactable object, aka an Item, within a certain 
/// range, this script is responsible for detecting if the player is looking at an 
/// interactable object, displaying the help text, and invoking the Item's
/// interaction menu.
/// </summary>
// AI: Resolve the crosshair after the Cinemachine Brain updates at order 100.
[DefaultExecutionOrder(150)]
public class PlayerInteractor : MonoBehaviour
{
    // AI: Singleton instance
    public static PlayerInteractor? Instance
    {
        get; private set;
    }

#region Interaction Interface Settings
    public float interactRange = 3f;
    [SerializeField] private Transform _viewPivot = null!;
    private int _interactionMask;
    public UnityEngine.UI.Image? crosshairImage;
    public Color defaultColor = Color.white;
    public Color highlightColor = Color.green;
    public TextMeshProUGUI? helpTextUI;
    private InteractionPanel? _panel;
    internal RectTransform? VisibleHint => helpTextUI && helpTextUI.isActiveAndEnabled && _panel != null
        ? (RectTransform)helpTextUI.transform.parent : null;
    private Camera _camera = null!;
    private Collider? _focusCollider;
    private Vector3 _localHit;
    private Vector2? _screenPoint;

    internal Vector2? PointFor(GameEntity target) => FocusedObject == target.gameObject ? _screenPoint : null;

    private Vector2? Project(Vector3 world)
    {
        Vector3 pixel = _camera.WorldToScreenPoint(world);
        if (pixel.z <= 0f || !_camera.pixelRect.Contains((Vector2)pixel))
        {
            return null;
        }

        return (Vector2)pixel;
    }

    private void TrackHit(RaycastHit hit)
    {
        // AI: Keep the contact on the same part of the object as the camera or target moves.
        if (_focusCollider != hit.collider)
        {
            _focusCollider = hit.collider;
            _localHit = hit.collider.transform.InverseTransformPoint(hit.point);
        }

        var contact = hit.collider.transform.TransformPoint(_localHit);
        var bounds = hit.collider.bounds;
        var right = transform.right;
        float radius = Mathf.Abs(right.x) * bounds.extents.x + Mathf.Abs(right.z) * bounds.extents.z;

        // AI: Put the marker near the visible side of compact targets. Keep large surfaces tied to contact.
        if (radius < .7f)
        {
            float lateral = Vector3.Dot(bounds.center - contact, right);
            contact += right * (lateral + radius * .85f);
        }
        _screenPoint = Project(contact) ?? Project(hit.point);
    }
#endregion

    public GameObject? FocusedObject = null;    
    private IInteractable? _currentFocus;

    private FPSMovement? _movement;
    private PlayerPistolPose? _pistolPose;
    private CharacterEntity? _playerEntity = null;

    public IPlayerControl? ActiveControl { get; private set; }
    public CharacterEntity Player => _playerEntity!;

    public void SetControl(IPlayerControl? control)
    {
        ClearFocus();
        ActiveControl = control;
    }

    private void Start()
    {
        _camera = GetComponent<Camera>();
        _movement = _playerEntity!.GetComponent<FPSMovement>();
        _pistolPose = _playerEntity!.GetComponentInChildren<PlayerPistolPose>();
        if (helpTextUI != null)
        {
            _panel = new InteractionPanel(helpTextUI);
        }
    }

    private bool TryGetInteractionHit(out RaycastHit hit)
    {
        // AI: Aim from the lens, but measure reach from the player's eyes in both views.
        Vector3 eye = _viewPivot.position;
        Vector3 lens = transform.position;
        Vector3 forward = transform.forward;
        float depth = Mathf.Max(0f, Vector3.Dot(eye - lens, forward));
        if (!Physics.Raycast(lens, forward, out hit, depth + interactRange, _interactionMask))
        {
            return false;
        }

        Vector3 toHit = hit.point - eye;
        if (hit.distance < depth || toHit.sqrMagnitude > interactRange * interactRange)
        {
            return false;
        }

        // AI: The raised third-person camera can see over cover the player cannot reach through.
        return depth < 0.001f
            || !Physics.Linecast(eye, hit.point, out var blocker, _interactionMask, QueryTriggerInteraction.Ignore)
            || blocker.collider == hit.collider;
    }

    private void checkInteractions()
    {
        if (InputManager.Instance.CurrentState == InputState.Gameplay && TryGetInteractionHit(out var hit))
        {
            IInteractable interactable = hit.collider.GetComponent<IInteractable>();
            if (interactable == null && hit.rigidbody != null)
            {
                interactable = hit.rigidbody.GetComponent<IInteractable>();
            }
            // AI: Mirrored props keep the interaction on the parent of their collision box.
            if (interactable == null && hit.collider is BoxCollider box && box.transform.parent)
            {
                interactable = box.transform.parent.GetComponent<IInteractable>();
            }
            // AI: Only the endpoint proximity check can grant ladder access.
            if (interactable != null && interactable is not Ladder)
            {
                if (interactable != _currentFocus)
                {
                    ClearFocus();
                    _currentFocus = interactable;
                    _currentFocus!.OnFocus();
                    
                    if (crosshairImage != null)
                    {
                        crosshairImage.color = defaultColor;
                    }

                    FocusedObject = interactable is Component owner ? owner.gameObject : hit.collider.gameObject;
                }
                TrackHit(hit);
            }
            else
            {
                ClearFocus();
            }
        }
        else
        {
            ClearFocus();
        }
    }

    private void Awake()
    {
        // AI: Implement singleton pattern
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            throw new System.Exception("PlayerInteractor: Player GameObject not found. Make sure the Player has the 'Player' tag.");
        }

        var playerEntity = player.GetComponent<CharacterEntity>();
        if (playerEntity == null)
        {
            throw new System.Exception("PlayerInteractor: CharacterEntity script not found on Player object.");
        }

        _playerEntity = playerEntity;
        _interactionMask = ~LayerMask.GetMask("Player", "ZoneBoxLayer");

        InputManager.Instance.RegisterInputHandler(InputState.Gameplay, this.ProcessInput);
    }

    void ClearFocus()
    {
        if (_currentFocus != null)
        {
            _currentFocus!.OnDefocus();
            _currentFocus = null;
        }

        if (crosshairImage != null)
        {
            crosshairImage.color = defaultColor;
        }
        FocusedObject = null;
        _screenPoint = null;
        _focusCollider = null;
    }

    private void LateUpdate()
    {
        if (_movement != null && _movement.Climber.Attached)
        {
            ClearFocus();
            if (InputManager.Instance.CurrentState == InputState.Gameplay)
            {
                _panel?.Update(null, null, _pistolPose?.LadderHint);
            }
            else
            {
                _panel?.Hide();
            }
            return;
        }
        if (InputManager.Instance.CurrentState == InputState.BoatDriving)
        {
            var boat = Player.GetComponentInParent<PoweredVehicle>();
            _panel?.Update(null, null, boat ? $"{boat.Status}\nPress [Q] to stop piloting" : null);
            return;
        }
        if (ActiveControl == null)
        {
            var ladder = _movement?.AccessibleLadder();
            if (ladder != null && InputManager.Instance.CurrentState == InputState.Gameplay)
            {
                if (!ReferenceEquals(_currentFocus, ladder))
                {
                    ClearFocus();
                    _currentFocus = ladder;
                    FocusedObject = ladder.gameObject;
                }
                _screenPoint = Project(ladder.InteractionPoint);
            }
            else
            {
                checkInteractions();
            }
        }

        if (InputManager.Instance.CurrentState != InputState.Gameplay)
        {
            _panel?.Hide();
            return;
        }

        _panel?.Update(ActiveControl ?? _currentFocus, ActiveControl as TruckEntity, point: _screenPoint);
    }

    private void OnDisable()
    {
        _panel?.Hide();
    }

    void ProcessInput()
    {
        if (ActiveControl != null)
        {
            if (Input.GetKeyDown(KeyCode.Q))
            {
                ActiveControl.Interact(Player);
            }
            else
            {
                ActiveControl.ProcessControlInput();
            }
            return;
        }

        if (_movement != null && _movement.Climber.Attached)
        {
            if (_movement.Climber.Holding && Input.GetAxisRaw("Vertical") == 0f && !Input.GetButtonDown("Jump"))
            {
                ProcessLadderItems();
            }
            return;
        }
        if (_currentFocus is Ladder ladder && Input.GetKeyDown(KeyCode.Q))
        {
            ladder.Interact(Player);
            return;
        }

        if (_currentFocus is IVehicleAccess access && access.Vehicle)
        {
            var vehicle = access.Vehicle;
            if (Input.GetKeyDown(KeyCode.X))
            {
                BottomTypewriter.Instance?.Enqueue(vehicle.Store(Player));
                return;
            }
            if (Input.GetKeyDown(KeyCode.B))
            {
                vehicle.SelectNext();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Y))
            {
                BottomTypewriter.Instance?.Enqueue(vehicle.Take(Player));
                return;
            }
        }

        // AI: Pick an item up and equip it.
        if (Input.GetKeyDown(KeyCode.R))
        {
            if (_playerEntity!.EquippedItem == null)
            {
                if (FocusedObject == null) return;

                var itemEntity = FocusedObject!.GetComponent<ItemEntity>();
                if (itemEntity == null) return;

                _playerEntity!.SetEquippedItem(itemEntity!);
                BottomTypewriter.Instance.Enqueue("Picked up item '" + itemEntity.ItemData!.ItemName + "'");
            }
            else
            {
                var droppedItem = _playerEntity!.DropEquippedItem();
                if (droppedItem != null)
                {
                    BottomTypewriter.Instance.Enqueue("Dropped equipped item '" + droppedItem!.ItemData!.ItemName + "'");
                }
            }
        }
        else if (Input.GetKeyDown(KeyCode.Z))
        {
            if (FocusedObject == null) return;

            var itemEntity = FocusedObject.GetComponent<ItemEntity>();
            if (itemEntity == null) return;

            _playerEntity!.AddItemToInventory(itemEntity);
            BottomTypewriter.Instance.Enqueue("Added item '" + itemEntity.ItemData!.ItemName + "' to inventory.");
        }
        else if (Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(2)) 
        {
            _playerEntity!.PrimaryAction();
        }
        else if (Input.GetKeyDown(KeyCode.F))
        {
            if (FocusedObject != null)
            {
                var itemEntity = FocusedObject!.GetComponent<ItemEntity>();
                if (itemEntity == null)
                {
                    return;
                }

                _playerEntity!.AddItemToInventory(itemEntity);
                BottomTypewriter.Instance.Enqueue("Added item '" + itemEntity.ItemData!.ItemName + "' to inventory.");
            }
            else if (_playerEntity!.EquippedItem != null)
            {
                var itemEntity = _playerEntity!.EquippedItem;
                _playerEntity!.AddItemToInventory(_playerEntity!.EquippedItem!);
                BottomTypewriter.Instance.Enqueue("Added item '" + itemEntity.ItemData!.ItemName + "' to inventory.");
            }
        }
        else if (Input.GetKeyDown(KeyCode.Q) && _currentFocus != null)
        {
            _currentFocus!.Interact();
        }

        if (_playerEntity!.EquippedItem is Pistol1Entity pistol && _pistolPose != null)
        {
            if (Input.GetKeyDown(KeyCode.G))
            {
                _playerEntity.ThrowEquippedItem();
            }
            else if (Input.GetKeyDown(KeyCode.T))
            {
                _pistolPose.RequestReload(pistol);
            }
            else if (Input.GetMouseButtonDown(0) && InputManager.Instance.CanAttack)
            {
                _pistolPose.RequestShot(pistol);
            }
        }
        else
        {
            if (Input.GetMouseButtonDown(0) && InputManager.Instance.CanAttack)
            {
                _playerEntity.Attack();
            }
            if (Input.GetMouseButtonDown(1))
            {
                _playerEntity.ThrowEquippedItem();
            }
        }

        CheckInventorySlots();
    }

    private void ProcessLadderItems()
    {
        CheckInventorySlots();
        bool use = Input.GetMouseButtonDown(0) && InputManager.Instance.CanAttack;
        if (Player.EquippedItem is FlashlightEntity light)
        {
            if (use || Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(2))
            {
                light.PrimaryAction();
            }
        }
        else if (Player.EquippedItem is Pistol1Entity pistol && use)
        {
            _pistolPose?.RequestShot(pistol);
        }
    }

    private void CheckInventorySlots()
    {
        for (int slot = 0; slot < 10; slot++)
        {
            KeyCode key = slot == 9 ? KeyCode.Alpha0 : KeyCode.Alpha1 + slot;
            if (!Input.GetKeyDown(key))
            {
                continue;
            }

            if ((_movement != null && _movement.Climber.Attached) ||
                _pistolPose == null || !_pistolPose.TryHolster(slot))
            {
                _playerEntity!.ToggleEquippedItem(slot);
            }
            return;
        }
    }
}
