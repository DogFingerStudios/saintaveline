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
#endregion

    public GameObject? FocusedObject = null;    
    private IInteractable? _currentFocus;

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
            if (interactable != null)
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
    }

    private void LateUpdate()
    {
        if (ActiveControl == null)
        {
            checkInteractions();
        }

        if (InputManager.Instance.CurrentState != InputState.Gameplay)
        {
            _panel?.Hide();
            return;
        }

        _panel?.Update(ActiveControl ?? _currentFocus, ActiveControl as TruckEntity);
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

        // pick an item up and equip it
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

        // mouse interaction
        if (Input.GetMouseButtonDown(0) && InputManager.Instance.CanAttack)
        {
            _playerEntity!.Attack();
        }
        
        if (Input.GetMouseButtonDown(1))
        {
            _playerEntity!.ThrowEquippedItem();
        }

        CheckInventorySlots();
    }

    private void CheckInventorySlots()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            _playerEntity!.ToggleEquippedItem(0);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            _playerEntity!.ToggleEquippedItem(1);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            _playerEntity!.ToggleEquippedItem(2);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            _playerEntity!.ToggleEquippedItem(3);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha5))
        {
            _playerEntity!.ToggleEquippedItem(4);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha6))
        {
            _playerEntity!.ToggleEquippedItem(5);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha7))
        {
            _playerEntity!.ToggleEquippedItem(6);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha8))
        {
            _playerEntity!.ToggleEquippedItem(7);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha9))
        {
            _playerEntity!.ToggleEquippedItem(8);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha0))
        {
            _playerEntity!.ToggleEquippedItem(9);
        }
    }
}
