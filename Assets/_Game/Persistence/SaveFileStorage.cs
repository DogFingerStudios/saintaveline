// AI: SaveFileStorage stores one versioned JSON document and its previous revision per slot.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SaintAveline.Persistence
{
    public sealed class SaveFileStorage : ISaveStorage, ISaveCatalog
    {
        private readonly string _directory;

        public SaveFileStorage() : this(Path.Combine(Application.persistentDataPath, "Saves"))
        {
        }

        public SaveFileStorage(string directory)
        {
            _directory = Path.GetFullPath(directory);
        }

        private string SlotPath(Guid slot)
        {
            if (slot == Guid.Empty)
            {
                throw new ArgumentException("A nonempty slot ID is required.", nameof(slot));
            }
            return Path.Combine(_directory, slot.ToString("N") + ".json");
        }

        public void Write(Guid slot, SaveData data)
        {
            string path = SlotPath(slot);
            Validate(slot, data);
            if (File.Exists(path))
            {
                // AI: Never rotate a damaged document over the last readable backup.
                Read(slot);
            }
            AtomicFile.Write(path, JsonUtility.ToJson(data, true), path + ".bak");
        }

        public void Rename(Guid slot, string name)
        {
            var data = Read(slot);
            data.Metadata = new SaveMetadata(name, data.Metadata.Scene, data.Metadata.Kind);
            data.Metadata.Validate();

            // AI: Rename only the primary document. Keep the previous gameplay revision intact.
            AtomicFile.Write(SlotPath(slot), JsonUtility.ToJson(data, true));
        }

        public void Delete(Guid slot)
        {
            string path = SlotPath(slot);
            string pending = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            // AI: Keep the primary recoverable until the optional backup has been removed.
            File.Move(path, pending);
            try
            {
                File.Delete(path + ".bak");
                File.Delete(pending);
            }
            catch
            {
                File.Move(pending, path);
                throw;
            }
        }

        public SaveData Read(Guid slot, bool backup = false)
        {
            string path = SlotPath(slot) + (backup ? ".bak" : string.Empty);
            string json = File.ReadAllText(path);
            try
            {
                var data = JsonUtility.FromJson<SaveData>(json);
                Validate(slot, data);
                return data;
            }
            catch (ArgumentException error)
            {
                throw new InvalidDataException($"Invalid JSON in {path}.", error);
            }
        }

        public SaveCatalog Discover()
        {
            var slots = new List<SaveSlot>();
            var errors = new List<string>();
            try
            {
                foreach (string path in Directory.EnumerateFiles(_directory, "*.json"))
                {
                    string key = Path.GetFileNameWithoutExtension(path);
                    if (!Guid.TryParseExact(key, "N", out Guid id) || key != id.ToString("N"))
                    {
                        continue;
                    }
                    try
                    {
                        slots.Add(new SaveSlot(id, Read(id)));
                    }
                    catch (Exception error) when (IsCatalogError(error))
                    {
                        errors.Add($"{key}: {error.Message}");
                    }
                }
            }
            catch (DirectoryNotFoundException)
            {
                // AI: A new installation has no save directory until the first write.
            }
            catch (Exception error) when (IsCatalogError(error))
            {
                errors.Add($"Could not list saves: {error.Message}");
            }
            return new SaveCatalog(slots, errors);
        }

        private static bool IsCatalogError(Exception error) =>
            error is IOException || error is UnauthorizedAccessException || error is InvalidDataException ||
            error is ArgumentException || error is OverflowException;

        private static void Validate(Guid slot, SaveData data)
        {
            if (data == null || data.Version != SaveData.CurrentVersion || data.Metadata == null || data.SlotId != slot.ToString("N") ||
                data.SavedUtcTicks <= 0 || data.SavedUtcTicks > DateTime.MaxValue.Ticks ||
                data.Sections == null || data.Sections.Length == 0)
            {
                throw new InvalidDataException($"Invalid or incompatible save slot {slot:N}.");
            }

            data.Metadata.Validate();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var section in data.Sections)
            {
                if (section == null || string.IsNullOrWhiteSpace(section.Id) ||
                    !ids.Add(section.Id) || string.IsNullOrWhiteSpace(section.Json))
                {
                    throw new InvalidDataException($"Invalid or duplicate section in save slot {slot:N}.");
                }
            }
        }
    }
}
