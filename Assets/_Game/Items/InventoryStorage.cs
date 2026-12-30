// AI: Separate storage, access and optional equipment behavior from the inventory dialog.
#nullable enable
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IInventoryAccess
{
    string InventoryTitle { get; }
    string TransferName { get; }
    Vector3 AccessPosition { get; }
    bool IsAccessible { get; }
}

public interface IStorageContainer : IInventoryAccess
{
    InventorySlots Slots { get; }
    bool Owns(ItemEntity item);
    void SwapInventorySlots(int from, int to);
    void Drop(ItemEntity item);
    internal void ReleaseItem(ItemEntity item);
    internal void ReceiveItem(ItemEntity item, int slot);
}

public interface IEquipmentUser
{
    ItemEntity? EquippedItem { get; }
    bool CanEquip(ItemEntity item);
    void ToggleEquippedItem(int slot);
    ItemEntity? SetEquippedItem(ItemEntity item, bool autoUnequip = false);
}

// AI: Keep slot indices stable while items move. Only the owning container writes to its slots.
public sealed class InventorySlots : IReadOnlyList<ItemEntity?>
{
    private readonly ItemEntity?[] _items;
    public int Count => _items.Length;
    public int Capacity { get; }
    public int Occupied { get; private set; }
    public ItemEntity? this[int index]
    {
        get => _items[index];
        internal set
        {
            Occupied += (value ? 1 : 0) - (_items[index] ? 1 : 0);
            _items[index] = value;
        }
    }

    public InventorySlots(int capacity, int restoredCount = 0)
    {
        Capacity = capacity;
        _items = new ItemEntity?[Mathf.Max(capacity, restoredCount)];
    }

    public int IndexOf(ItemEntity item) => System.Array.IndexOf(_items, item);
    internal int FirstFreeSlot() => System.Array.FindIndex(_items, item => !item);

    internal void Swap(int from, int to)
    {
        (_items[from], _items[to]) = (_items[to], _items[from]);
    }

    public IEnumerator<ItemEntity?> GetEnumerator() => ((IEnumerable<ItemEntity?>)_items).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
