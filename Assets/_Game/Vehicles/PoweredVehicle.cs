// AI: Share fuel use, damage, traversal registration and cargo transfers between road and water vehicles.
using System.Collections.Generic;
using SaintAveline.Persistence;
using UnityEngine;

public interface IVehicleAccess
{
    PoweredVehicle Vehicle { get; }
}

[RequireComponent(typeof(Rigidbody))]
public abstract class PoweredVehicle : GameEntity, ITraversalTarget
{
    [SerializeField] private string _traversalId;
    [SerializeField, Range(0, 100)] private float _fuelPercent = 100f;
    [SerializeField, Min(0.1f)] private float _minutesPerTank = 60f;
    [SerializeField, Range(1, CharacterEntity.MaxInventorySize)] private int _cargoCapacity = 12;
    private readonly List<ItemEntity> _cargo = new();
    private int _selected;

    public string TraversalId => _traversalId;
    public float FuelPercent => _fuelPercent;
    internal IReadOnlyList<ItemEntity> Cargo => _cargo;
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
            string hint = $"{Status}\nCargo {_cargo.Count}/{_cargoCapacity}   X Store equipped";
            if (_cargo.Count == 0)
            {
                return hint;
            }
            return $"{hint}\nB Next   Y Take {_cargo[_selected].ItemData.ItemName}";
        }
    }

    internal void SelectNext()
    {
        if (_cargo.Count > 0)
        {
            _selected = (_selected + 1) % _cargo.Count;
        }
    }

    internal string Store(CharacterEntity player)
    {
        var item = player.EquippedItem;
        if (!item)
        {
            return "Equip an item to store it.";
        }
        if (_cargo.Count >= _cargoCapacity)
        {
            return "Cargo full.";
        }
        player.StowEquippedItem();
        player.RemoveItemFromInventory(item);
        item.OwnerEntity = null;
        item.transform.SetParent(transform, false);
        _cargo.Add(item);
        _selected = _cargo.Count - 1;
        return $"Stored {item.ItemData.ItemName}.";
    }

    internal string Take(CharacterEntity player)
    {
        if (_cargo.Count == 0)
        {
            return "Cargo empty.";
        }
        var item = _cargo[_selected];
        if (player.AddItemToInventory(item) < 0)
        {
            return "Inventory full.";
        }
        _cargo.RemoveAt(_selected);
        _selected = Mathf.Max(0, Mathf.Min(_selected, _cargo.Count - 1));
        return $"Took {item.ItemData.ItemName}.";
    }

    internal void RestoreSupplies(float fuel, IEnumerable<ItemEntity> items)
    {
        _fuelPercent = fuel;
        _selected = 0;
        foreach (var item in _cargo)
        {
            if (Application.isPlaying)
            {
                Destroy(item.gameObject);
            }
            else
            {
                DestroyImmediate(item.gameObject);
            }
        }
        _cargo.Clear();
        _cargo.AddRange(items);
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
