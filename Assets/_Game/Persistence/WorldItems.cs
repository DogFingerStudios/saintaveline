// AI: Reconcile placed pickups and loose runtime items without duplicating inventory or container contents.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SaintAveline.Persistence
{
    internal sealed class WorldItems : JsonPersistent<WorldItems.State>
    {
        [Serializable]
        internal sealed class State
        {
            public int Version;
            public string[] Removed;
            public Entry[] Items;
        }

        [Serializable]
        internal sealed class Entry
        {
            public string Id;
            public string Definition;
            public bool Placed;
            public bool Active;
            public Vector3 Position;
            public Quaternion Rotation;
            public string Properties;
        }

        public override string PersistenceId => "world.items";
        private readonly InventoryCatalog _catalog = InventoryCatalog.Load();
        private readonly Dictionary<string, ItemEntity> _placed = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _removed = new(StringComparer.OrdinalIgnoreCase);
        private Scene _scene;

        private IEnumerable<ItemEntity> LooseItems()
        {
            var items = new List<ItemEntity>();
            foreach (var root in _scene.GetRootGameObjects())
            {
                root.GetComponentsInChildren(true, items);
                foreach (var item in items)
                {
                    if (item.ItemData && !item.OwnerEntity && item.GetComponentInParent<IStorageContainer>(true) == null &&
                        !item.GetComponentInParent<WorldContainer>(true))
                    {
                        yield return item;
                    }
                }
            }
        }

        public void Bind(PlayerEntity player)
        {
            _scene = player.gameObject.scene;
            foreach (var item in LooseItems())
            {
                if (!string.IsNullOrEmpty(item.WorldId) &&
                    (!WorldObjects.ValidId(item.WorldId) || !_placed.TryAdd(item.WorldId, item)))
                {
                    throw new InvalidDataException($"Invalid or duplicate pickup ID on {item}. Run Tools > Saint Aveline > Assign World Object IDs.");
                }
            }
        }

        private bool IsPlaced(ItemEntity item) => !item.WasDropped && !string.IsNullOrEmpty(item.WorldId) &&
            _placed.TryGetValue(item.WorldId, out var original) && original == item;

        protected override State Capture()
        {
            var removed = new SortedSet<string>(_placed.Keys, StringComparer.OrdinalIgnoreCase);
            removed.UnionWith(_removed);
            var entries = new List<Entry>();
            foreach (var item in LooseItems())
            {
                bool placed = IsPlaced(item);
                if (placed)
                {
                    if (_removed.Contains(item.WorldId))
                    {
                        continue;
                    }
                    removed.Remove(item.WorldId);
                }
                else if (!item.gameObject.activeSelf)
                {
                    continue;
                }
                entries.Add(new Entry
                {
                    Id = placed ? item.WorldId : item.SpawnId,
                    Definition = _catalog.Identify(item),
                    Placed = placed,
                    Active = item.gameObject.activeSelf,
                    Position = item.transform.position,
                    Rotation = item.transform.rotation,
                    Properties = item.CaptureProperties()
                });
            }
            var ids = new string[removed.Count];
            removed.CopyTo(ids);
            return new State { Version = 1, Removed = ids, Items = entries.ToArray() };
        }

        protected override void Validate(State state)
        {
            if (state.Version != 1 || state.Removed == null || state.Items == null)
            {
                throw new InvalidDataException("Invalid world item section.");
            }
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string id in state.Removed)
            {
                if (!WorldObjects.ValidId(id) || !ids.Add(id))
                {
                    throw new InvalidDataException("Invalid or duplicate removed pickup ID.");
                }
            }
            foreach (var entry in state.Items)
            {
                if (entry == null || !WorldObjects.ValidId(entry.Id) || !ids.Add(entry.Id) ||
                    (!entry.Placed && !entry.Active) || !float.IsFinite(entry.Position.sqrMagnitude) ||
                    !(Mathf.Abs(Quaternion.Dot(entry.Rotation, entry.Rotation) - 1f) < .001f))
                {
                    throw new InvalidDataException("Invalid or duplicate world item.");
                }
                _catalog.Resolve(entry.Definition).ValidateProperties(entry.Properties);
            }
        }

        protected override void Restore(State state)
        {
            // AI: Replace the runtime population, leaving newly authored pickups and container slots alone.
            foreach (var item in LooseItems())
            {
                if (!IsPlaced(item) && item.gameObject.activeSelf)
                {
                    item.gameObject.SetActive(false);
                    if (Application.isPlaying)
                    {
                        UnityEngine.Object.Destroy(item.gameObject);
                    }
                    else
                    {
                        UnityEngine.Object.DestroyImmediate(item.gameObject);
                    }
                }
            }
            _removed.Clear();
            _removed.UnionWith(state.Removed);
            foreach (string id in _removed)
            {
                if (_placed.TryGetValue(id, out var original) && original)
                {
                    original.gameObject.SetActive(false);
                }
            }
            foreach (var entry in state.Items)
            {
                ItemEntity item;
                if (entry.Placed)
                {
                    if (!_placed.TryGetValue(entry.Id, out item) || !item || _catalog.Identify(item) != entry.Definition)
                    {
                        Debug.LogWarning($"Pickup {entry.Id} was removed or replaced. Keeping the updated scene.");
                        continue;
                    }
                }
                else
                {
                    var prefab = _catalog.Resolve(entry.Definition);
                    var instance = (GameObject)UnityEngine.Object.Instantiate(prefab.gameObject, _scene);
                    item = instance.GetComponent<ItemEntity>();
                    item.SpawnId = entry.Id;
                }
                item.transform.SetPositionAndRotation(entry.Position, entry.Rotation);
                item.gameObject.SetActive(entry.Active);
                item.RestoreProperties(entry.Properties);
                if (!entry.Placed)
                {
                    item.OnRestorePhysics();
                }
            }
        }
    }
}
