using System;
using System.Collections.Generic;
using System.Linq;

namespace SaintAveline.Simulation
{
    [Serializable]
    public sealed class Scenario
    {
        public Place[] places;
        public Resident[] residents;
    }

    [Serializable]
    public sealed class Place
    {
        public string id, name;
        public float x, y, z;
    }

    [Serializable]
    public sealed class Resident
    {
        public string name, role;
        public Entry[] routine;
    }

    [Serializable]
    public sealed class Entry
    {
        public string at, activity, place;
    }

    public sealed class DayPlan
    {
        public const int End = 86400;
        public readonly List<Step> Events = new List<Step>();
        public readonly Dictionary<Resident,List<Step>> Plans = new Dictionary<Resident,List<Step>>();

        public sealed class Step
        {
            public Resident Person;
            public Place From, To;
            public int Start, Finish;
            public string Activity;

            public double Progress(double seconds)
            {
                return Math.Max(0, Math.Min(1, (seconds - Start) / (Finish - Start)));
            }
        }

        public DayPlan(Scenario data)
        {
            var places = data.places.ToDictionary(p => p.id);
            if (data.residents.Length == 0 || data.residents.Select(r => r.name).Distinct().Count() != data.residents.Length)
            {
                throw new ArgumentException("Supply residents with unique names.");
            }
            foreach (var person in data.residents)
            {
                var list = new List<Step>();
                Plans.Add(person,list);
                Place last = null;
                foreach (var entry in person.routine)
                {
                    if (!TimeSpan.TryParseExact(entry.at, @"hh\:mm", null, out var clock) ||
                        !places.TryGetValue(entry.place, out var target) || string.IsNullOrWhiteSpace(entry.activity))
                    {
                        throw new ArgumentException($"{person.name} / {entry.at} / {entry.place} — check time, place and activity");
                    }
                    int start = (int)clock.TotalSeconds;
                    if (last == null ? start != 0 : start <= list[list.Count-1].Start)
                    {
                        throw new ArgumentException(person.name + " needs increasing times starting at 00:00");
                    }
                    if (last != null)
                    {
                        list[list.Count-1].Finish = start;
                    }
                    list.Add(new Step
                    {
                        Person = person, Start = start, Finish = End, Activity = entry.activity,
                        From = last ?? target, To = target
                    });
                    last = target;
                }
                if (list.Count == 0 || list.Last().From != last)
                {
                    throw new ArgumentException(person.name + " needs a final stationary activity.");
                }
                Events.AddRange(list);
            }
            Events = Events.OrderBy(s => s.Start).ToList();
        }

        public Step Current(Resident resident, double seconds)
        {
            return Plans[resident].Last(s => s.Start <= seconds);
        }

        public int Next(double seconds)
        {
            return Events.FirstOrDefault(s => s.Start > seconds)?.Start ?? End;
        }
    }
}
