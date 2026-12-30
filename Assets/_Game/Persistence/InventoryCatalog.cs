// AI: Map permanent item IDs to pickup prefabs in both the main menu and gameplay.
using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace SaintAveline.Persistence
{
    public sealed class InventoryCatalog : ScriptableObject
    {
        [Serializable]
        private struct Definition
        {
            public string Id;
            public ItemEntity Prefab;
        }

        [SerializeField] private Definition[] _items = Array.Empty<Definition>();

        internal static InventoryCatalog Load() =>
            Resources.Load<InventoryCatalog>("InventoryCatalog")
                ?? throw new InvalidDataException("Missing inventory catalog.");

        private readonly Dictionary<string, ItemEntity> _prefabs = new();
        private readonly Dictionary<ItemData, string> _ids = new();

        private void OnEnable()
        {
            _prefabs.Clear();
            _ids.Clear();
            foreach (var entry in _items)
            {
                if (string.IsNullOrWhiteSpace(entry.Id) || !entry.Prefab || !entry.Prefab.ItemData ||
                    !_prefabs.TryAdd(entry.Id, entry.Prefab) || !_ids.TryAdd(entry.Prefab.ItemData, entry.Id))
                {
                    _prefabs.Clear();
                    _ids.Clear();
                    Debug.LogError($"Missing or duplicate inventory definition '{entry.Id}'.", this);
                    return;
                }
            }
        }

        internal string Identify(ItemEntity item)
        {
            if (!item.ItemData || !_ids.TryGetValue(item.ItemData, out var id))
            {
                throw new InvalidDataException($"Unregistered inventory item '{item.name}'.");
            }
            return id;
        }

        internal ItemEntity Resolve(string id)
        {
            if (string.IsNullOrEmpty(id) || !_prefabs.TryGetValue(id, out var prefab))
            {
                throw new InvalidDataException($"Unknown inventory item '{id}'.");
            }
            return prefab;
        }
    }
}
