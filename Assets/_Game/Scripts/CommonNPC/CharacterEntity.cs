// AI: Provide shared character inventory, health and overridable weapon aim.
#nullable enable
using SaintAveline.Combat;

using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;

using Assert = UnityEngine.Assertions.Assert;
using UnityEngine.AI;

// This class is attached to all characters (players, NPCs, etc.). For the player
// character, the class `PlayerEntity` inherits from this class, and is attached
// to the root player GameObject.
// For NPCs, the class BaseNPC inherits from this class.
public class CharacterEntity : GameEntity, IAimProvider
{
    [SerializeField] public string Name = null!;

    [TextArea]
    [SerializeField]
    public string Description = null!;

    public const UInt16 MaxInventorySize = 30;

    public Transform SpawnLocation = null!;

    [SerializeField] public Transform EquippedItemPos = null!; // the positio where equipped items are held

    private readonly List<ItemEntity?> _inventory = Enumerable.Repeat<ItemEntity?>(null, MaxInventorySize).ToList();
    public IReadOnlyList<ItemEntity?> Inventory => _inventory.AsReadOnly();

    [SerializeField] private List<GameObject> _initialInventory = new List<GameObject>();

    [SerializeField] private int _initialEquippedItemIndex = -1;
    internal bool InventoryInitialized { get; private set; }
    private int _equippedItemIndex = -1; // the item the player is carrying
    public ItemEntity? EquippedItem
    {
        get
        {
            if (_equippedItemIndex == -1) return null;
            if (_equippedItemIndex < 0 || _equippedItemIndex >= _inventory.Count) return null;
            return _inventory[(int)_equippedItemIndex];
        }
    }

    private void setInitialPosition(CharacterController? controller)
    {
        var spawnPos = SpawnLocation.position;

        var renderer = this.GetComponentInChildren<Renderer>();
        if (renderer != null)
        {
            RaycastHit hit;
            Ray ray = new(SpawnLocation.position, Vector3.down);
            if (Physics.Raycast(ray, out hit, Mathf.Infinity, ~0))
            {
                // AI: The player's first renderer may only cover a single piece of clothing.
                float groundOffset = this is PlayerEntity && controller != null
                    ? (controller.height * 0.5f - controller.center.y) * Mathf.Abs(transform.lossyScale.y)
                    : renderer.bounds.extents.y;
                spawnPos.y = hit.point.y + groundOffset;
            }
        }

        this.transform.SetPositionAndRotation(spawnPos, SpawnLocation.rotation);
    }

    protected override void Awake()
    {
        using var startup = SaintAveline.Shared.StartupProfile.Measure("CharacterEntity.Awake");
        base.Awake();

        if (SpawnLocation != null)
        {
            CharacterController? ctrler;
            this.TryGetComponent<CharacterController>(out ctrler);
            if (ctrler != null)
            {
                if (ctrler.enabled)
                { 
                    ctrler.enabled = false;
                }
                else
                {
                    ctrler = null;
                }
            }

            NavMeshAgent? agent;
            this.TryGetComponent<NavMeshAgent>(out agent);
            if (agent != null)
            {
                if (agent.enabled)
                {
                    agent.enabled = false;
                }
                else
                {
                    agent = null;
                }
            }

            setInitialPosition(ctrler);

            if (ctrler != null) ctrler!.enabled = true;
            if (agent != null) agent!.enabled = true;
        }


        // AI: An inactive character can receive a saved inventory before its first Awake.
        if (InventoryInitialized)
        {
            return;
        }
        InventoryInitialized = true;
        foreach (var itemObj in _initialInventory)
        {
            CreateInventoryItem(itemObj, FirstFreeSlot());
        }

        if (_initialEquippedItemIndex != -1)
        {
            var item = _inventory[_initialEquippedItemIndex];
            Assert.IsNotNull(item, 
                $"CharacterEntity.Awake: Initial equipped item index points to null slot");

            this.SetEquippedItem(item!);
        }
    }

    internal virtual IAmmunition AmmunitionFor(IAmmunition magazine) => UnlimitedAmmunition.Instance;

    internal ItemEntity CreateInventoryItem(GameObject prefab, int slot)
    {
        if (slot < 0 || slot >= _inventory.Count || _inventory[slot])
        {
            throw new InvalidOperationException($"Cannot populate inventory slot {slot}.");
        }
        var item = Instantiate(prefab).GetComponent<ItemEntity>();
        // AI: Some pickup prefabs start inactive. Run Awake before stowing the item.
        item.gameObject.SetActive(true);
        StoreItem(item, slot);
        return item;
    }

    internal void ClearInventory()
    {
        InventoryInitialized = true;
        StowEquippedItem();
        for (int slot = 0; slot < _inventory.Count; slot++)
        {
            var item = _inventory[slot];
            _inventory[slot] = null;
            if (!item)
            {
                continue;
            }
            item!.OwnerEntity = null;
            if (Application.isPlaying)
            {
                Destroy(item.gameObject);
            }
            else
            {
                DestroyImmediate(item.gameObject);
            }
        }
    }

    public void SwapInventorySlots(int from, int to)
    {
        if (from == to)
        {
            return;
        }

        (_inventory[from], _inventory[to]) = (_inventory[to], _inventory[from]);
        if (_equippedItemIndex == from)
        {
            _equippedItemIndex = to;
        }
        else if (_equippedItemIndex == to)
        {
            _equippedItemIndex = from;
        }
    }

    private int FirstFreeSlot()
    {
        for (int idx = 0; idx < _inventory.Count; idx++)
        {
            if (_inventory[idx] == null) return idx;
        }

        return -1;
    }

    public int AddItemToInventory(ItemEntity item)
    {
        if (_inventory.Contains(item)) return _inventory.IndexOf(item);

        var freeSlot = FirstFreeSlot();
        if (freeSlot == -1) return -1;

        StoreItem(item, freeSlot);
        return freeSlot;
    }

    private void StoreItem(ItemEntity item, int slot)
    {
        item.OnRemovePhysics();
        item.OnPickedUp(EquippedItemPos);
        item.gameObject.SetActive(false);
        InventoryInitialized = true;
        _inventory[slot] = item;
        item.OwnerEntity = this;
    }

    // used when transferring items between characters
    public void RemoveItemFromInventory(ItemEntity item)
    {
        int slot = _inventory.IndexOf(item);
        if (slot == -1)
        {
            throw new Exception($"RemoveItemFromInventory: Cannot remove item '{item.name}' from inventory, item not found.");
        }

        _inventory[slot] = null;
    }

    public ItemEntity? SetEquippedItem(ItemEntity item, bool autoUnequip = false)
    {
        // AI: Reject an incompatible slot before disturbing the item already in hand.
        if (TryGetComponent<FPSMovement>(out var movement) && !movement.CanEquip(item))
        {
            return null;
        }

        if (item.ItemData == null)
        {
            throw new System.Exception($"EquippedItem: Item '{item.name}' does not have ItemData.");
        }

        if (_equippedItemIndex != -1)
        {
            Assert.IsTrue(_equippedItemIndex >= 0 && _equippedItemIndex < _inventory.Count,
                $"EquippedItem: _equippedItemIndex {_equippedItemIndex} is out of range for character '{name}' inventory.");

            var equippedItem = _inventory[_equippedItemIndex];
            Assert.IsNotNull(equippedItem, $"SetEquippedItem: Equipped item set to slot '{_equippedItemIndex}', but slot is empty");

            if (autoUnequip)
            {
                equippedItem!.OnRemovePhysics();
                equippedItem!.OnPickedUp(EquippedItemPos); // set the item's position to the character's equipped item pos
                equippedItem!.gameObject.SetActive(false);
                equippedItem!.OnUnEquipped(false); 
            }
            else
            {
                throw new System.Exception($"EquippedItem: Character '{name}' already has an equipped item '{equippedItem!.name}'.");
            }
        }

        var itemIndex = _inventory.IndexOf(item);
        if (itemIndex == -1) itemIndex = AddItemToInventory(item);

        // can happen if all slots in inventory are full
        if (itemIndex == -1) return null;

        Assert.IsTrue(itemIndex >= 0 && itemIndex < _inventory.Count && itemIndex < MaxInventorySize,
            $"EquippedItem: itemIndex {itemIndex} is out of range for character '{name}' inventory.");   

        item.OnRemovePhysics();
        item.OnPickedUp(EquippedItemPos); // set the item's position to the character's equipped item pos
        item.gameObject.SetActive(true);
        item.OnEquipped();
        
        _equippedItemIndex = itemIndex; 

        return item;
    }

    // can be called on a non-equipped item
    public void DropItem(ItemEntity item)
    {
        int slotIdx = _inventory.IndexOf(item);
        if (slotIdx == -1)
        {
            throw new Exception($"DropItem: Item '{item.name}' cannot be dropped. Item is not in inventory.");
        }

        item.OnDropped();
        item.OnRestorePhysics();
        item.gameObject.SetActive(true);
        
        _inventory[slotIdx] = null;
    }

    public ItemEntity? DropEquippedItem()
    {
        if (_equippedItemIndex == -1) return null;
        Assert.IsNotNull(_inventory[_equippedItemIndex],
            $"DropEquippedItem: Equipped Item Index is null");

        var item = _inventory[_equippedItemIndex];
        item!.OnUnEquipped(true);
        this.DropItem(item!);

        _equippedItemIndex = -1;
        return item;
    }

    public void ThrowEquippedItem()
    {
        if (_equippedItemIndex == -1) return;

        Assert.IsNotNull(_inventory[_equippedItemIndex],
            $"ThrowEquippedItem: Equipped item's inventory slot is null");

        var item = _inventory[_equippedItemIndex];
        item!.OnUnEquipped(true);
        item!.OnDropped();
        item!.OnRestorePhysics();

        if (item.TryGetComponent<Rigidbody>(out var rb))
        {
            float _throwForce = 10f;
            rb.AddForce(Camera.main.transform.forward * _throwForce, ForceMode.VelocityChange);
        }

        _inventory[(int)_equippedItemIndex] = null;
        _equippedItemIndex = -1;
    }

    public void Attack()
    {
        if (_equippedItemIndex == -1) return;

        Assert.IsNotNull(_inventory[_equippedItemIndex],
            $"Attack: Equipped item's inventory slot is null");

        _inventory[_equippedItemIndex]!.Attack();
    }

    public void PrimaryAction()
    {
        if (_equippedItemIndex == -1) return;

        Assert.IsNotNull(_inventory[_equippedItemIndex],
            $"PrimaryAction: Equipped item's inventory slot is null");

        _inventory[(int)_equippedItemIndex]!.PrimaryAction();  
    }

    // will equip the item in the specified slot, 
    // or unequip if already equipped
    public void StowEquippedItem()
    {
        if (_equippedItemIndex >= 0)
        {
            ToggleEquippedItem(_equippedItemIndex);
        }
    }

    public void ToggleEquippedItem(int slot)
    {
        if (slot < 0 || slot >= MaxInventorySize)
        {
            throw new System.Exception($"ToggleEquippedItem: Slot {slot} is out of range for character '{name}' inventory.");
        }

        if (_equippedItemIndex != -1 && _equippedItemIndex == slot)
        {
            
            var equippedItem = _inventory[slot];
            Assert.IsNotNull(equippedItem,
                $"ToggleEquippedItem: Equipped item at slot {slot} is null for character '{name}'.");

            // TODO: this unequip logic is duplicated in a few places,
            // should refactor into its own method
            equippedItem!.OnRemovePhysics();
            equippedItem!.OnPickedUp(EquippedItemPos); // set the item's position to the character's equipped item pos
            equippedItem!.gameObject.SetActive(false);
            equippedItem!.OnUnEquipped(false); 

            _equippedItemIndex = -1;
            return;
        }

        var item = _inventory[slot];
        if (item == null) return;

        SetEquippedItem(item!, autoUnequip: true);
    }

    public override float Heal(float amount)
    {
        Health += amount;
        if (Health > MaxHealth) Health = MaxHealth;
        RaiseOnHealthChanged(Health);
        return Health;
    }

    public override float TakeDamage(float amount)
    {
        Health -= amount;
        if (Health < 0) Health = 0;
        RaiseOnHealthChanged(Health);
        return Health;
    }

    public Transform Shooter => transform;

    public virtual ShotAim Aim(Vector3 muzzle, float range)
    {
        Vector3 direction = DirectionToTarget(true);
        return new ShotAim(muzzle, muzzle + direction * range, direction);
    }

    public virtual Vector3 DirectionToTarget(bool addFuzziness = false)
    {
        return transform.forward;
    }
}