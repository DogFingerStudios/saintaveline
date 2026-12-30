// AI: Save character inventories and vehicle cargo and restore each item through its own state and equipment hooks.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SaintAveline.Persistence
{
    internal sealed class InventoryPersistence : JsonPersistent<InventoryPersistence.State>
    {
        [Serializable]
        internal sealed class State
        {
            public int Version;
            public Entry[] Items;
        }

        [Serializable]
        internal sealed class Entry
        {
            public int Slot;
            public string Id;
            public bool Equipped;
            public string Properties;
        }

        public override string PersistenceId { get; }
        private readonly CharacterInventory _inventory = new();
        private CharacterEntity _owner;

        public InventoryPersistence(string id)
        {
            PersistenceId = id;
        }

        public void Bind(CharacterEntity owner)
        {
            _owner = owner;
        }

        protected override State Capture() => _inventory.Capture(_owner);
        protected override void Validate(State state) => _inventory.Validate(state);
        protected override void Restore(State state) => _inventory.Restore(_owner, state);
    }

    // AI: Player and NPC inventories share slot validation, item properties and equipment hooks.
    internal sealed class CharacterInventory
    {
        private readonly InventoryCatalog _catalog = InventoryCatalog.Load();

        internal InventoryPersistence.State Capture(CharacterEntity owner) => Capture(owner.Inventory, owner.EquippedItem);

        internal InventoryPersistence.State Capture(IReadOnlyList<ItemEntity> inventory, ItemEntity equipped)
        {
            var entries = new List<InventoryPersistence.Entry>();
            for (int index = 0; index < inventory.Count; index++)
            {
                var item = inventory[index];
                if (!item)
                {
                    continue;
                }
                entries.Add(new InventoryPersistence.Entry
                {
                    Slot = index + 1,
                    Id = _catalog.Identify(item),
                    Equipped = item == equipped,
                    Properties = item.CaptureProperties()
                });
            }
            return new InventoryPersistence.State { Version = 1, Items = entries.ToArray() };
        }

        internal void Validate(InventoryPersistence.State state)
        {
            if (state == null || state.Version != 1 || state.Items == null || state.Items.Length > CharacterEntity.MaxInventorySize)
            {
                throw new InvalidDataException("Invalid inventory section.");
            }

            var occupied = new HashSet<int>();
            bool equipped = false;
            foreach (var entry in state.Items)
            {
                if (entry == null || entry.Slot < 1 || entry.Slot > CharacterEntity.MaxInventorySize ||
                    !occupied.Add(entry.Slot) || (equipped && entry.Equipped))
                {
                    throw new InvalidDataException("Invalid or duplicate inventory or equipment slot.");
                }
                _catalog.Resolve(entry.Id).ValidateProperties(entry.Properties);
                equipped |= entry.Equipped;
            }
        }

        internal IEnumerable<(int Slot, ItemEntity Item)> RestoreCargo(Transform parent, InventoryPersistence.State state)
        {
            foreach (var entry in state.Items)
            {
                var item = UnityEngine.Object.Instantiate(_catalog.Resolve(entry.Id), parent);
                item.gameObject.SetActive(true);
                item.OnRemovePhysics();
                item.gameObject.SetActive(false);
                item.RestoreProperties(entry.Properties);
                yield return (entry.Slot - 1, item);
            }
        }

        internal void Restore(CharacterEntity owner, InventoryPersistence.State state)
        {
            owner.ClearInventory();
            ItemEntity equipped = null;
            foreach (var entry in state.Items)
            {
                var item = owner.CreateInventoryItem(_catalog.Resolve(entry.Id).gameObject, entry.Slot - 1);
                item.RestoreProperties(entry.Properties);
                if (entry.Equipped)
                {
                    equipped = item;
                }
            }
            if (equipped && !owner.SetEquippedItem(equipped))
            {
                throw new InvalidOperationException("Could not equip the saved item.");
            }
        }
    }
}
