// AI: Share fuel use, damage, traversal registration and cargo transfers between road and water vehicles.
using System.Collections.Generic;
using SaintAveline.Persistence;
using UnityEngine;

public interface IVehicleAccess
{
    PoweredVehicle Vehicle { get; }
}

[RequireComponent(typeof(Rigidbody))]
public abstract class PoweredVehicle : GameEntity, ITraversalTarget, IStorageContainer
{
    [SerializeField] private string _traversalId;
    [SerializeField, Range(0, 100)] private float _fuelPercent = 100f;
    [SerializeField, Min(0.1f)] private float _minutesPerTank = 60f;
    [SerializeField, Range(1, CharacterEntity.MaxInventorySize)] private int _cargoCapacity = 12;
    private InventorySlots _slots;
    private int _selected;

    public InventorySlots Slots => _slots ??= new InventorySlots(_cargoCapacity);
    public abstract bool IsOccupied { get; }
    public virtual Vector3 AccessPosition => transform.position;
    public virtual bool IsAccessible => this && isActiveAndEnabled;
    public virtual string TransferName => name;
    public string InventoryTitle => $"{TransferName} Inventory";
    public bool Owns(ItemEntity item) => !item.OwnerEntity && Slots.IndexOf(item) >= 0 && item.transform.parent == transform;

    public void SwapInventorySlots(int from, int to)
    {
        var selected = Slots[_selected];
        Slots.Swap(from, to);
        _selected = selected ? Slots.IndexOf(selected) : 0;
    }

    void IStorageContainer.ReceiveItem(ItemEntity item, int slot)
    {
        item.transform.SetParent(transform, false);
        Slots[slot] = item;
        _selected = slot;
    }

    void IStorageContainer.ReleaseItem(ItemEntity item)
    {
        Slots[Slots.IndexOf(item)] = null;
        if (!Slots[_selected])
        {
            SelectNext();
        }
    }

    void IStorageContainer.Drop(ItemEntity item)
    {
        ((IStorageContainer)this).ReleaseItem(item);
        item.transform.position = AccessPosition + Vector3.up - transform.forward;
        item.OnDropped();
        item.OnRestorePhysics();
    }

    public string TraversalId => _traversalId;
    public float FuelPercent => _fuelPercent;
    public abstract bool TryCapture(FPSMovement movement, TraversalSnapshot state);
    public abstract bool TryResume(FPSMovement movement, TraversalSnapshot state);

    protected virtual void OnEnable()
    {
        TraversalTargets.Register(this);
    }

    protected virtual void OnDisable()
    {
        TraversalTargets.Unregister(this);
    }

    // AI: Measure throttle time in simulation seconds. Empty tanks remain drivable until refueling exists.
    protected internal void ConsumeFuel(float throttle, float seconds)
    {
        float usage = Mathf.Clamp01(Mathf.Abs(throttle)) * seconds / (60f * Mathf.Max(.1f, _minutesPerTank));
        _fuelPercent = Mathf.Max(0f, _fuelPercent - 100f * usage);
    }

    public string Status => $"Fuel {Mathf.CeilToInt(_fuelPercent)}%   Health {Mathf.CeilToInt(100f * Health / MaxHealth)}%";

    internal string CargoHint
    {
        get
        {
            string hint = $"{Status}\nCargo {Slots.Occupied}/{_cargoCapacity}   X Store equipped";
            if (Slots.Occupied == 0)
            {
                return hint;
            }
            return $"{hint}\nB Next   Y Take {Slots[_selected].ItemData.ItemName}";
        }
    }

    internal void SelectNext()
    {
        if (Slots.Occupied == 0)
        {
            _selected = 0;
            return;
        }
        for (int i = 0; i < Slots.Count; i++)
        {
            _selected = (_selected + 1) % Slots.Count;
            if (Slots[_selected])
            {
                return;
            }
        }
    }

    internal string Store(CharacterEntity player)
    {
        var item = player.EquippedItem;
        if (!item)
        {
            return "Equip an item to store it.";
        }
        return InventoryTransferService.TryTransfer(player, this, new[] { item }, out var error)
            ? $"Stored {item.ItemData.ItemName}." : error;
    }

    internal string Take(CharacterEntity player)
    {
        var item = Slots[_selected];
        if (!item)
        {
            return "Cargo empty.";
        }
        return InventoryTransferService.TryTransfer(this, player, new[] { item }, out var error)
            ? $"Took {item.ItemData.ItemName}." : error;
    }

    internal void RestoreSupplies(float fuel, IEnumerable<(int Slot, ItemEntity Item)> items)
    {
        _fuelPercent = fuel;
        _selected = 0;
        foreach (var item in Slots)
        {
            if (!item)
            {
                continue;
            }
            if (Application.isPlaying)
            {
                Destroy(item.gameObject);
            }
            else
            {
                DestroyImmediate(item.gameObject);
            }
        }
        // AI: Preserve overflow slots when a designer reduces the authored capacity.
        var restored = new List<(int Slot, ItemEntity Item)>(items);
        int extent = restored.Count == 0 ? 0 : restored[restored.Count - 1].Slot + 1;
        _slots = new InventorySlots(_cargoCapacity, extent);
        foreach (var entry in restored)
        {
            Slots[entry.Slot] = entry.Item;
        }
        if (restored.Count > 0)
        {
            _selected = restored[0].Slot;
        }
    }

    public override float TakeDamage(float amount)
    {
        Health = Mathf.Max(0f, Health - Mathf.Max(0f, amount));
        RaiseOnHealthChanged(Health);
        return Health;
    }

    public override float Heal(float amount)
    {
        Health = Mathf.Min(MaxHealth, Health + Mathf.Max(0f, amount));
        RaiseOnHealthChanged(Health);
        return Health;
    }
}
