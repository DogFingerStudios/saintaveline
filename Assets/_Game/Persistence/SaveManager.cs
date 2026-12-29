// AI: SaveManager coordinates registered systems and validates the entire save before applying changes.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SaintAveline.Shared;
using UnityEngine;

namespace SaintAveline.Persistence
{
    public abstract class JsonPersistent<T> : IPersistent where T : class
    {
        public abstract string PersistenceId { get; }
        protected abstract T Capture();
        protected abstract void Validate(T state);
        protected abstract void Restore(T state);

        public string CaptureState()
        {
            T state = Capture() ?? throw new InvalidDataException($"Missing state for {PersistenceId}.");
            Validate(state);
            return JsonUtility.ToJson(state);
        }

        internal T ReadState(string json)
        {
            T state = JsonUtility.FromJson<T>(json) ?? throw new InvalidDataException($"Missing state for {PersistenceId}.");
            Validate(state);
            return state;
        }

        public Action PrepareRestore(string json)
        {
            var state = ReadState(json);
            return () => Restore(state);
        }
    }

    [Serializable]
    public sealed class SaveData
    {
        [Serializable]
        public sealed class Section
        {
            public string Id;
            public string Json;
        }

        public const int CurrentVersion = 2;
        public int Version;
        public SaveMetadata Metadata;
        public string SlotId;
        public long SavedUtcTicks;
        public Section[] Sections;

        internal string SectionJson(string id) =>
            Array.Find(Sections, section => section.Id == id)?.Json
                ?? throw new InvalidDataException($"Missing save section {id}.");
    }

    public interface ISaveStorage
    {
        void Write(Guid slot, SaveData data);
        SaveData Read(Guid slot, bool backup = false);
    }

    public sealed class SaveManager
    {
        private readonly ISaveStorage _storage;
        private readonly SortedDictionary<string, IPersistent> _registry = new(StringComparer.Ordinal);

        public SaveManager(ISaveStorage storage)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        }

        public void Register(IPersistent participant)
        {
            string id = participant?.PersistenceId;
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
            {
                throw new ArgumentException("A stable persistence ID is required.", nameof(participant));
            }
            _registry.Add(id, participant);
        }

        public bool Unregister(IPersistent participant)
        {
            return participant != null && _registry.TryGetValue(participant.PersistenceId, out var current)
                && ReferenceEquals(current, participant) && _registry.Remove(participant.PersistenceId);
        }

        public Guid Save(SaveMetadata metadata)
        {
            Guid slot = Guid.NewGuid();
            Save(slot, metadata);
            return slot;
        }

        public void Save(Guid slot, SaveMetadata metadata)
        {
            if (_registry.Count == 0)
            {
                throw new InvalidOperationException("No save participants registered.");
            }
            var data = new SaveData
            {
                Version = SaveData.CurrentVersion,
                Metadata = metadata,
                SlotId = slot.ToString("N"),
                SavedUtcTicks = DateTime.UtcNow.Ticks,
                Sections = _registry.Select(pair => new SaveData.Section
                {
                    Id = pair.Key,
                    Json = pair.Value.CaptureState()
                }).ToArray()
            };
            _storage.Write(slot, data);
        }

        public void Load(Guid slot, bool backup = false)
        {
            PrepareRestore(slot, _storage.Read(slot, backup))();
        }

        internal Action PrepareRestore(Guid slot, SaveData data)
        {
            var sections = data.Sections.ToDictionary(section => section.Id, StringComparer.Ordinal);
            if (!_registry.Keys.SequenceEqual(sections.Keys.OrderBy(id => id, StringComparer.Ordinal)))
            {
                throw new InvalidDataException($"Registered systems do not match save slot {slot:N}.");
            }

            // AI: Prepare every section first so invalid data cannot trigger a partial restore.
            var actions = new List<Action>(_registry.Count);
            foreach (var pair in _registry)
            {
                actions.Add(pair.Value.PrepareRestore(sections[pair.Key].Json)
                    ?? throw new InvalidDataException($"No restore action for {pair.Key}."));
            }
            return () =>
            {
                foreach (Action apply in actions)
                {
                    apply();
                }
            };
        }
    }
}
