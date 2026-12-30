// AI: Remember which authored pickup slots have been emptied without duplicating character inventory items.
using System.Collections.Generic;
using UnityEngine;

namespace SaintAveline.Persistence
{
    [DisallowMultipleComponent]
    public sealed class WorldContainer : MonoBehaviour, IWorldObject
    {
        [SerializeField, HideInInspector] private string _worldId;
        [SerializeField, Tooltip("Child pickups in permanent slot order. Append new slots without reordering existing ones.")]
        private ItemEntity[] _items = System.Array.Empty<ItemEntity>();
        private int[] _taken = System.Array.Empty<int>();
        public string WorldId => _worldId;

        private void Reset()
        {
            _items = GetComponentsInChildren<ItemEntity>(true);
        }

        public WorldValue ReadValue()
        {
            var taken = new SortedSet<int>(_taken);
            for (int i = 0; i < _items.Length; i++)
            {
                var item = _items[i];
                if (!item || item.OwnerEntity || !item.transform.IsChildOf(transform))
                {
                    taken.Add(i);
                }
            }
            var slots = new int[taken.Count];
            taken.CopyTo(slots);
            return new WorldValue { Kind = WorldValue.Category.Contents, Taken = slots };
        }

        public void ApplyValue(WorldValue value)
        {
            var previous = _taken;
            _taken = value.Taken;
            for (int i = 0; i < _items.Length; i++)
            {
                var item = _items[i];
                if (item && !item.OwnerEntity && item.transform.IsChildOf(transform))
                {
                    bool taken = System.Array.BinarySearch(_taken, i) >= 0;
                    if (taken || System.Array.BinarySearch(previous, i) >= 0)
                    {
                        item.gameObject.SetActive(!taken);
                    }
                }
            }
        }
    }
}
