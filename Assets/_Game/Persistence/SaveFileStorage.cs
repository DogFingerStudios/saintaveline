// AI: SaveFileStorage stores one versioned JSON document and its previous revision per slot.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SaintAveline.Persistence
{
    public sealed class SaveFileStorage : ISaveStorage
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

        private static void Validate(Guid slot, SaveData data)
        {
            if (data == null || data.Version != 1 || data.SlotId != slot.ToString("N") ||
                data.SavedUtcTicks <= 0 || data.SavedUtcTicks > DateTime.MaxValue.Ticks ||
                data.Sections == null || data.Sections.Length == 0)
            {
                throw new InvalidDataException($"Invalid or incompatible save slot {slot:N}.");
            }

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
