// AI: SaveCatalog exposes validated slot summaries and discovery errors without retaining gameplay payloads.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace SaintAveline.Persistence
{
    public enum SaveKind
    {
        Manual = 1, Autosave, Quicksave
    }

    [Serializable]
    public sealed class SaveMetadata
    {
        public const int MaxNameLength = 42;
        public string Name;
        public string Scene;
        public SaveKind Kind;
        public string PreviewJpeg;

        public SaveMetadata(string name, string scene, SaveKind kind = SaveKind.Manual, string previewJpeg = null)
        {
            Name = name?.Trim();
            Scene = scene;
            Kind = kind;
            PreviewJpeg = previewJpeg;
        }

        internal void Validate()
        {
            if (string.IsNullOrWhiteSpace(Name) || Name.Length > MaxNameLength || Name.Any(char.IsControl) ||
                string.IsNullOrWhiteSpace(Scene) || !Enum.IsDefined(typeof(SaveKind), Kind))
            {
                throw new InvalidDataException("Invalid save name, scene or save type.");
            }
        }
    }

    public sealed class SaveSlot
    {
        public Guid Id { get; }
        public DateTime SavedUtc { get; }
        public SaveMetadata Metadata { get; }
        public TimeSpan Playtime { get; }
        public string WorldSummary { get; }
        internal int SessionVersion { get; }
        public bool HasPlayer { get; }

        internal SaveSlot(Guid id, SaveData data)
        {
            var state = JsonUtility.FromJson<GameSession.State>(data.SectionJson(GameSession.SectionId))
                ?? throw new InvalidDataException("Missing session data.");
            state.Validate();
            SessionVersion = state.Version;
            if (state.HasWorld)
            {
                WorldSummary = WorldPersistence.Describe(data);
            }
            HasPlayer = state.HasPlayer;
            if (HasPlayer)
            {
                var player = new PlayerPersistence();
                player.ReadState(data.SectionJson(player.PersistenceId));
            }
            if (state.Version >= 4)
            {
                new InventoryPersistence(GameSession.InventoryId).ReadState(data.SectionJson(GameSession.InventoryId));
            }
            if (state.Version >= 5)
            {
                var traversal = new TraversalPersistence();
                traversal.ReadState(data.SectionJson(traversal.PersistenceId));
            }
            if (state.Version >= 6)
            {
                var npcs = new NPCPersistence();
                npcs.ReadState(data.SectionJson(npcs.PersistenceId));
            }
            if (state.Version >= 7)
            {
                var objects = new WorldObjects();
                objects.ReadState(data.SectionJson(objects.PersistenceId));
            }
            if (state.Version >= 8)
            {
                var vehicles = new VehiclePersistence();
                vehicles.ReadState(data.SectionJson(vehicles.PersistenceId));
            }
            if (state.Version >= 9)
            {
                var items = new WorldItems();
                items.ReadState(data.SectionJson(items.PersistenceId));
            }
            Id = id;
            SavedUtc = new DateTime(data.SavedUtcTicks, DateTimeKind.Utc);
            Metadata = data.Metadata;
            Playtime = TimeSpan.FromSeconds(state.PlaytimeSeconds);
        }
    }

    public interface ISaveCatalog
    {
        SaveCatalog Discover();
        void Rename(Guid slot, string name);
        void Delete(Guid slot);
    }

    public interface ISaveRepository : ISaveCatalog, ISaveStorage
    {
    }

    public sealed class SaveCatalog
    {
        internal static bool IsReadError(Exception error) =>
            error is IOException || error is UnauthorizedAccessException || error is InvalidDataException ||
            error is ArgumentException || error is OverflowException;

        public IReadOnlyList<SaveSlot> Slots { get; }
        public IReadOnlyList<string> Errors { get; }
        public SaveSlot Latest => Slots.FirstOrDefault();

        internal SaveCatalog(IEnumerable<SaveSlot> slots, List<string> errors)
        {
            Slots = slots.OrderByDescending(slot => slot.SavedUtc).ThenBy(slot => slot.Id).ToArray();
            Errors = errors;
        }
    }
}
