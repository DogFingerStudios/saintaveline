// AI: Bind placed objects by permanent scene ID and save only differences from the authored world.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SaintAveline.Persistence
{
    public interface IWorldIdentity
    {
        string WorldId { get; }
    }

    // AI: Initialize scene-specific state before recording the baseline for a new or restored session.
    internal interface IWorldSessionObject
    {
        void BeginSession(PlayerEntity player);
    }

    public interface IWorldObject : IWorldIdentity
    {
        WorldValue ReadValue();
        void ApplyValue(WorldValue value);
    }

    [Serializable]
    public struct WorldValue
    {
        public enum Category { Switch = 1, Durability, Contents }
        public Category Kind;
        public float Value;
        public int[] Taken;

        public static WorldValue Toggle(bool on) => new() { Kind = Category.Switch, Value = on ? 1 : 0 };
        public bool IsOn => Value == 1;

        internal bool Valid()
        {
            if (!float.IsFinite(Value) || Value < 0)
            {
                return false;
            }
            if (Kind == Category.Contents)
            {
                if (Value != 0 || Taken == null)
                {
                    return false;
                }
                int previous = -1;
                foreach (int slot in Taken)
                {
                    if (slot <= previous)
                    {
                        return false;
                    }
                    previous = slot;
                }
                return true;
            }
            return !(Taken?.Length > 0) && (Kind == Category.Durability ||
                Kind == Category.Switch && (Value == 0 || Value == 1));
        }

        internal bool Matches(WorldValue other) => Kind == other.Kind && Value == other.Value &&
            Taken.AsSpan().SequenceEqual(other.Taken);
    }

    public abstract class WorldSwitch : MonoBehaviour, IWorldObject
    {
        [SerializeField, HideInInspector] private string _worldId;
        public string WorldId => _worldId;
        protected abstract bool IsOn { get; }
        protected abstract void RestoreSwitch(bool on);
        public WorldValue ReadValue() => WorldValue.Toggle(IsOn);
        public void ApplyValue(WorldValue value) => RestoreSwitch(value.IsOn);
    }

    internal sealed class WorldObjects : JsonPersistent<WorldObjects.State>
    {
        [Serializable]
        internal sealed class State
        {
            public int Version;
            public Change[] Changes;
        }

        [Serializable]
        internal sealed class Change
        {
            public string Id;
            public WorldValue Data;
        }

        public override string PersistenceId => "world.objects";
        private readonly SortedDictionary<string, (IWorldObject Object, WorldValue Initial)> _objects =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly List<Change> _absent = new();

        public void Bind(PlayerEntity player)
        {
            var components = new List<IWorldObject>();
            foreach (var root in player.gameObject.scene.GetRootGameObjects())
            {
                root.GetComponentsInChildren(true, components);
                foreach (var item in components)
                {
                    if (item is IWorldSessionObject participant)
                    {
                        participant.BeginSession(player);
                    }
                    if (!ValidId(item.WorldId) || !_objects.TryAdd(item.WorldId, (item, item.ReadValue())))
                    {
                        throw new InvalidDataException($"Missing or duplicate world ID on {item}. Run Tools > Saint Aveline > Assign World Object IDs.");
                    }
                }
            }
        }

        internal static bool ValidId(string id) => Guid.TryParseExact(id, "N", out var guid) && guid != Guid.Empty;

        protected override State Capture()
        {
            var changes = new List<Change>(_absent);
            foreach (var pair in _objects)
            {
                var (item, initial) = pair.Value;
                var data = item.ReadValue();
                if (!initial.Matches(data))
                {
                    changes.Add(new Change { Id = pair.Key, Data = data });
                }
            }
            return new State { Version = 1, Changes = changes.ToArray() };
        }

        protected override void Validate(State state)
        {
            if (state.Version != 1 || state.Changes == null)
            {
                throw new InvalidDataException("Invalid world object section.");
            }
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var change in state.Changes)
            {
                if (change == null || !ValidId(change.Id) || !ids.Add(change.Id) || !change.Data.Valid())
                {
                    throw new InvalidDataException("Invalid world object ID, duplicate ID or invalid state.");
                }
            }
        }

        protected override void Restore(State state)
        {
            _absent.Clear();
            var saved = new Dictionary<string, WorldValue>(StringComparer.OrdinalIgnoreCase);
            foreach (var change in state.Changes)
            {
                if (!_objects.TryGetValue(change.Id, out var entry))
                {
                    _absent.Add(change);
                    continue;
                }
                if (change.Data.Kind != entry.Initial.Kind)
                {
                    Debug.LogWarning($"World object {change.Id} changed category. Keeping the authored state.");
                    continue;
                }
                saved.Add(change.Id, change.Data);
            }
            foreach (var pair in _objects)
            {
                var (item, initial) = pair.Value;
                var value = saved.TryGetValue(pair.Key, out var data) ? data : initial;
                if (!item.ReadValue().Matches(value))
                {
                    item.ApplyValue(value);
                }
            }
        }
    }
}
