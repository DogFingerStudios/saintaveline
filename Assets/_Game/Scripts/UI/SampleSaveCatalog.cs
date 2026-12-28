// AI: Store example save slots in memory for menu testing across scenes in one session.
using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed class SampleSaveCatalog
{
    internal sealed class Slot
    {
        public string Name { get; internal set; }
        public readonly string Location, Time, Kind, Weather, Playtime, Saved;
        public readonly int Preview, Health;

        public Slot(string name, int preview, string location, string time, string kind,
            string weather, int health, string playtime, string saved)
        {
            Name = name;
            Preview = preview;
            Location = location;
            Time = time;
            Kind = kind;
            Weather = weather;
            Health = health;
            Playtime = playtime;
            Saved = saved;
        }
    }

    public static SampleSaveCatalog Current { get; private set; }
    private readonly List<Slot> _slots = new()
    {
        new Slot("Downtown", 0, "Downtown", "Day 4   17:42", "Manual", "Rain", 82, "04h 32m", "28 Dec 2026   14:35"),
        new Slot("Church", 1, "Church", "Day 3   08:15", "Manual", "Overcast", 95, "03h 06m", "28 Dec 2026   13:09"),
        new Slot("Fishing Village", 2, "Fishing Village", "Day 2   16:20", "Autosave", "Fog", 74, "02h 10m", "28 Dec 2026   12:13"),
        new Slot("Pier 2", 3, "Pier 2", "Day 1   06:30", "Quicksave", "Rain", 100, "00h 12m", "28 Dec 2026   10:15")
    };

    public IReadOnlyList<Slot> Slots => _slots;
    public Slot Latest => _slots.Count == 0 ? null : _slots[0];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        Current = new SampleSaveCatalog();
    }

    public Slot Save(string name, Slot replace)
    {
        var slot = new Slot(name.Trim(), 0, "Downtown", "Day 4   18:05", "Manual",
            "Rain", 82, "04h 55m", DateTime.Now.ToString("dd MMM yyyy   HH:mm"));
        _slots.Remove(replace);
        _slots.Insert(0, slot);
        return slot;
    }

    public void Delete(Slot slot)
    {
        _slots.Remove(slot);
    }
}
