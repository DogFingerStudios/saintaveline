// AI: Manage placed pickup IDs, ownership, equipment and optional per-item save properties.
#nullable enable
using System;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[AttributeUsage(AttributeTargets.Method, Inherited = false)]
public class ItemAction : Attribute
{
    [Flags]
    public enum Flags
    {
        None    = 0,
        SkipStateChange = 1 << 0, 
        SkipCrossHairReset = 1 << 1,
    }

    public string ActionName { get; }
    public Flags ActionFlags { get; set; } = Flags.None;

    public ItemAction(string actionName)
    {
        ActionName = actionName;
    }

    public ItemAction(string actionName, Flags actionFlags)
    {
        ActionName = actionName;
        ActionFlags = actionFlags;
    }
}

/// <summary>
/// This script is attached to an item in the game world to
/// allow entities to interact with it.
/// </summary>
public class ItemEntity : GameEntity, IInteractable, SaintAveline.Persistence.IWorldIdentity
{
    [SerializeField, HideInInspector] private string _worldId = "";
    public string WorldId => _worldId;
    internal bool WasDropped { get; private set; }
    internal string SpawnId { get; set; } = Guid.NewGuid().ToString("N");
    [SerializeField] private ItemData? _itemData;
    public ItemData? ItemData { get => _itemData; }
    
    public CharacterEntity? OwnerEntity { get; set; }
    public virtual bool CanUseFromInventory => false;
    public virtual string InventoryLabel => _itemData!.ItemName;

    internal virtual string CaptureProperties() => string.Empty;

    internal virtual void ValidateProperties(string properties)
    {
        if (!string.IsNullOrEmpty(properties))
        {
            throw new System.IO.InvalidDataException($"Unexpected item properties for {name}.");
        }
    }

    internal virtual void RestoreProperties(string properties)
    {
    }

    private CharacterEntity? _playerEntity;

    public List<InteractionData> Interactions { get; } = new List<InteractionData>();

    public virtual string HoverText => $"Press [Q] to interact with '{_itemData?.ItemName}'";

    public virtual void Interact(GameEntity? interactor = null)
    {
        if (ItemData == null) return;

        InputManager.Instance.SetInputState(InputState.InteractionMenu);
        InteractionManager.Instance.OnInteractionAction += this.DoInteraction;
        InteractionManager.Instance.OnMenuClosed += () =>
        {
            InteractionManager.Instance.OnInteractionAction -= this.DoInteraction;
            InteractionManager.Instance.OnMenuClosed -= () => { };
        };
        InteractionManager.Instance.OpenMenu(Interactions);
    }

    public virtual void OnFocus()
    {
        // nothing to do
    }

    public virtual void OnDefocus()
    {
        // nothing to do
    }

    protected override void Awake()
    {
        base.Awake();

        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            throw new Exception("Player GameObject not found. Make sure the Player has the 'Player' tag.");
        }

        _playerEntity = player.GetComponent<CharacterEntity>();
        if (_playerEntity == null)
        {
            throw new Exception("CharacterEntity script not found on Player. Make sure the Player has the CharacterEntity component.");
        }

        ResolvePhysics();

        if (_itemData != null && _itemData.Equippable)
        {
            Interactions.Add(new InteractionData { key = "take_equip", description = "Take/Equip" });
        }

        if (_itemData != null && _itemData.Storable)
        {
            Interactions.Add(new InteractionData { key = "store", description = "Store" });
        }        
    }

    [ItemAction("take_equip")]
    protected virtual void onTakeEquip()
    {
        _playerEntity?.SetEquippedItem(this);
    }

    [ItemAction("store")]
    protected virtual void onStore()
    {
        if (ItemData == null) return;
        _playerEntity?.AddItemToInventory(this);
    }

    public override float Heal(float amount)
    {
        // Items typically don't heal, so we can just return 0
        return 0f;
    }

    public override float TakeDamage(float damage)
    {
        // Items typically don't take damage, so we can just return 0
        return 0f;
    }

    /// <summary>
    /// Code in this region is used as a default attack for items. This 
    /// has the player swing the item in a direction.
    /// </summary>
#region AttackCode

    private Vector3 _defaultLocalPosition;
    private Quaternion _defaultLocalRotation;
    private Coroutine? _swingCoroutine;
    [SerializeField] protected Collider? _hitCollider;
    private Rigidbody? _rigidbody;
    private readonly HashSet<Collider> _alreadyHit = new HashSet<Collider>();

    public virtual void OnEquipped()
    {
        _defaultLocalPosition = transform.localPosition;
        _defaultLocalRotation = transform.localRotation;
    }

    public virtual void OnUnEquipped(bool resetOwner)
    {
        if (resetOwner)
        {
            OwnerEntity = null;
        }
    }

    private void ResolvePhysics()
    {
        // AI: Preserve any assigned child collider on mirrored items.
        if (!_hitCollider)
        {
            _hitCollider = GetComponent<Collider>();
        }
        if (!_hitCollider)
        {
            throw new InvalidOperationException($"Item '{name}' needs a pickup collider.");
        }
        if (!_rigidbody)
        {
            _rigidbody = GetComponent<Rigidbody>();
        }
    }

    public void OnRemovePhysics()
    {
        ResolvePhysics();
        _hitCollider!.enabled = false;
        _rigidbody!.isKinematic = true;
    }

    public void OnRestorePhysics()
    {
        ResolvePhysics();
        _hitCollider!.enabled = true;
        _rigidbody!.isKinematic = false;
    }

    public void OnPickedUp(Transform equippedPoint)
    {
        transform.SetParent(equippedPoint);
        transform.localPosition = _itemData!.EquippedPosition;
        transform.localRotation = Quaternion.Euler(_itemData!.EquippedRotation);
    }

    public virtual void OnDropped()
    {
        OwnerEntity = null;
        WasDropped = true;
        transform.SetParent(null);
        this.gameObject.SetActive(true);
    }

    public virtual void Attack()
    {
        if (_swingCoroutine != null)
        {
            StopCoroutine(_swingCoroutine);
        }

        _swingCoroutine = StartCoroutine(AnimateSwing());
    }

    public virtual void PrimaryAction()
    {
        // nothing to do
        Debug.Log("PrimaryAction called on ItemEntity");
    }

    private IEnumerator AnimateSwing()
    {
        OnStartAttack();

        float duration = 0.25f;
        float elapsed = 0f;

        // AI: Define arc positions
        Vector3 rightStart = _defaultLocalPosition + new Vector3(0.25f, -0.05f, -0.1f);
        Vector3 leftEnd    = _defaultLocalPosition + new Vector3(-0.25f,  0.05f, -0.1f);

        // AI: Correct rotation for sideways twist (no forward thrust)
        Quaternion startRot = _defaultLocalRotation * Quaternion.Euler(0f, 45f, 15f);   // cocked back
        Quaternion endRot   = _defaultLocalRotation * Quaternion.Euler(0f, -45f, -15f); // full swing

        transform.localPosition = rightStart;
        transform.localRotation = startRot;

        yield return null;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            transform.localPosition = Vector3.Lerp(rightStart, leftEnd, t);
            transform.localRotation = Quaternion.Slerp(startRot, endRot, t);

            yield return null;
        }

        OnEndAttack();

        transform.localPosition = _defaultLocalPosition;
        transform.localRotation = _defaultLocalRotation;
        _swingCoroutine = null;
    }
    
    // used for collision detection when swinging the item
    private void OnTriggerEnter(Collider other)
    {
        if (_itemData == null) return;
        if ((_itemData.TargetCollisionLayers & (1 << other.gameObject.layer)) == 0) return;
        if (this.gameObject.transform.root == other.gameObject.transform.root) return;
        if (_alreadyHit.Contains(other)) return;

        var entity = other.GetComponent<GameEntity>();
        if (entity == null) return;
        entity.TakeDamage(_itemData.DamageScore);
        _alreadyHit.Add(other);
    }

    protected virtual void OnStartAttack()
    {
        if (_hitCollider)
        {
            _hitCollider.enabled = true;
            _hitCollider.isTrigger = true;
        }
    }

    protected virtual void OnEndAttack()
    {
        if (_hitCollider)
        {
            _hitCollider.enabled = false;
            _hitCollider.isTrigger = false;
        }
        _alreadyHit.Clear();
    }

#endregion AttackCode
  
}
