// AI: Save sparse character inventories and restore each item through its own state and equipment hooks.
using System;
using System.Collections.Generic;
using System.IO;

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
        private readonly InventoryCatalog _catalog = InventoryCatalog.Load();
        private CharacterEntity _owner;

        public InventoryPersistence(string id)
        {
            PersistenceId = id;
        }

        public void Bind(CharacterEntity owner)
        {
            _owner = owner;
        }

        protected override State Capture()
        {
            var entries = new List<Entry>();
            var inventory = _owner.Inventory;
            for (int index = 0; index < inventory.Count; index++)
            {
                var item = inventory[index];
                if (!item)
                {
                    continue;
                }
                entries.Add(new Entry
                {
                    Slot = index + 1,
                    Id = _catalog.Identify(item),
                    Equipped = item == _owner.EquippedItem,
                    Properties = item.CaptureProperties()
                });
            }
            return new State { Version = 1, Items = entries.ToArray() };
        }

        protected override void Validate(State state)
        {
            if (state.Version != 1 || state.Items == null || state.Items.Length > CharacterEntity.MaxInventorySize)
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

        protected override void Restore(State state)
        {
            _owner.ClearInventory();
            ItemEntity equipped = null;
            foreach (var entry in state.Items)
            {
                var item = _owner.CreateInventoryItem(_catalog.Resolve(entry.Id).gameObject, entry.Slot - 1);
                item.RestoreProperties(entry.Properties);
                if (entry.Equipped)
                {
                    equipped = item;
                }
            }
            if (equipped && !_owner.SetEquippedItem(equipped))
            {
                throw new InvalidOperationException("Could not equip the saved item.");
            }
        }
    }
}
