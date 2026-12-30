// AI: Find eligible recipients and validate the entire transfer before changing ownership or equipment.
#nullable enable
using System.Collections.Generic;
using UnityEngine;

public static class InventoryTransferService
{
    private const float _reach = 7.5f;
    private static readonly HashSet<IStorageContainer> _containers = new();

    internal static void Register(IStorageContainer container) => _containers.Add(container);
    internal static void Unregister(IStorageContainer container) => _containers.Remove(container);

    public static IEnumerable<IStorageContainer> Nearby(IStorageContainer source)
    {
        foreach (var obj in GameObject.FindGameObjectsWithTag("FriendlyNPC"))
        {
            if (obj.TryGetComponent<IStorageContainer>(out var target) && CanReach(source, target))
            {
                yield return target;
            }
        }
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player && player.TryGetComponent<IStorageContainer>(out var recipient) && CanReach(source, recipient))
        {
            yield return recipient;
        }
        foreach (var container in _containers)
        {
            if (CanReach(source, container))
            {
                yield return container;
            }
        }
    }

    public static bool CanReach(IStorageContainer source, IStorageContainer target) =>
        !ReferenceEquals(source, target) && source.IsAccessible && target.IsAccessible &&
        (source.AccessPosition - target.AccessPosition).sqrMagnitude <= _reach * _reach;

    public static bool TryTransfer(IStorageContainer source, IStorageContainer target,
        IReadOnlyList<ItemEntity> items, out string error)
    {
        if (!CanReach(source, target))
        {
            error = "Inventory out of reach.";
            return false;
        }

        var selected = new HashSet<ItemEntity>();
        foreach (var item in items)
        {
            if (!item || !item.ItemData || !selected.Add(item) || !source.Owns(item) || target.Slots.IndexOf(item) >= 0)
            {
                error = "The selected items are no longer available.";
                return false;
            }
        }
        if (selected.Count == 0)
        {
            error = "Select at least one item.";
            return false;
        }

        var reserved = new List<int>(selected.Count);
        for (int i = 0; i < target.Slots.Count && reserved.Count < selected.Count; i++)
        {
            if (!target.Slots[i])
            {
                reserved.Add(i);
            }
        }
        if (reserved.Count != selected.Count || target.Slots.Occupied + selected.Count > target.Slots.Capacity)
        {
            error = $"{target.TransferName} does not have enough free slots.";
            return false;
        }

        // AI: Every destination slot is reserved before any item is stowed or detached.
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            source.ReleaseItem(item);
            target.ReceiveItem(item, reserved[i]);
        }
        error = string.Empty;
        return true;
    }
}
