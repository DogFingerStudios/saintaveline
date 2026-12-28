// AI: RoutineCheckpoint captures wildlife commands and needs by population and slot, without storing ECS handles.
using System;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using Unity.Entities;

namespace SaintAveline.Wildlife
{
    [Serializable]
    public sealed class RoutineCheckpoint
    {
        internal static event Action<World> Restored;

        [Serializable]
        private struct Member
        {
            public int Slot;
            public float Hunger;
            public float Thirst;
            public float Fatigue;
            public HabitatUse Request;

            public bool Matches(int slot)
            {
                return Slot == slot && Hunger >= 0 && Hunger <= 1 && Thirst >= 0 && Thirst <= 1 &&
                    Fatigue >= 0 && Fatigue <= 1 &&
                    Request is HabitatUse.None or HabitatUse.Feed or HabitatUse.Drink or HabitatUse.Rest or HabitatUse.Sleep;
            }
        }

        [Serializable]
        private sealed class Population
        {
            public string Key;
            public bool Scheduled;
            public HabitatUse Allowed;
            public HabitatUse Command;
            public bool FlightOnly;
            public HabitatUse Automatic;
            public List<Member> Members = new List<Member>();
        }

        // AI: The live index exists only for one capture or restore operation.
        private sealed class LivePopulation
        {
            public Entity Owner;
            public AnimalGroup Group;
            public readonly SortedDictionary<int, Entity> Members = new SortedDictionary<int, Entity>();
        }

        [UnityEngine.SerializeField] private List<Population> _populations;

        private static Dictionary<string, LivePopulation> Index(EntityManager manager)
        {
            var owners = new Dictionary<Entity, LivePopulation>();
            var index = new Dictionary<string, LivePopulation>();
            using var groups = manager.CreateEntityQuery(typeof(AnimalGroup));
            using var entities = groups.ToEntityArray(Allocator.Temp);
            foreach (var owner in entities)
            {
                var group = manager.GetComponentData<AnimalGroup>(owner);
                var pop = group.Population;
                var center = pop.Center;
                string key = FormattableString.Invariant(
                    $"{group.Species.Value.name}/{group.Plan.Asset.Value?.name}/{group.Territory}/{pop.Seed}/{center.x:R}/{center.y:R}/{center.z:R}");
                var live = new LivePopulation { Owner = owner, Group = group };
                if (!index.TryAdd(key, live))
                {
                    throw new InvalidOperationException($"Ambiguous wildlife population {key}. Give each spawner a unique seed or position.");
                }
                owners.Add(owner, live);
            }
            using var animals = manager.CreateEntityQuery(typeof(Animal), typeof(AnimalNeeds));
            using var members = animals.ToEntityArray(Allocator.Temp);
            foreach (var id in members)
            {
                var animal = manager.GetComponentData<Animal>(id);
                owners[animal.Population].Members.Add(animal.Slot, id);
            }
            return index;
        }

        private static EntityManager Manager()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                throw new InvalidOperationException("Wait for the wildlife world to load.");
            }
            return world.EntityManager;
        }

        public static RoutineCheckpoint Capture()
        {
            var manager = Manager();
            var result = new RoutineCheckpoint { _populations = new List<Population>() };
            foreach (var pair in Index(manager))
            {
                var live = pair.Value;
                var decision = live.Group.Decision;
                var record = new Population
                {
                    Key = pair.Key,
                    Scheduled = live.Group.Plan.Enabled,
                    Allowed = decision.Allowed,
                    Command = decision.Command,
                    FlightOnly = decision.FlightOnly,
                    Automatic = decision.Choices
                };
                foreach (var member in live.Members)
                {
                    var needs = manager.GetComponentData<AnimalNeeds>(member.Value);
                    record.Members.Add(new Member
                    {
                        Slot = member.Key, Hunger = needs.Hunger, Thirst = needs.Thirst,
                        Fatigue = needs.Fatigue, Request = needs.Request
                    });
                }
                result._populations.Add(record);
            }
            return result;
        }

        public void Restore()
        {
            var manager = Manager();
            var live = Index(manager);
            // AI: Check the complete roster before changing any live state.
            if (_populations == null || live.Count != _populations.Count)
            {
                throw new InvalidDataException("Load the same wildlife populations before restoring this checkpoint.");
            }
            var seen = new HashSet<string>();
            foreach (var record in _populations)
            {
                if (record == null || string.IsNullOrEmpty(record.Key) || !seen.Add(record.Key) || !live.TryGetValue(record.Key, out var population) ||
                    record.Members == null || record.Members.Count != population.Members.Count)
                {
                    throw new InvalidDataException("Wildlife population or member count changed. Check active spawners and schedules.");
                }
                int i = 0;
                foreach (int slot in population.Members.Keys)
                {
                    if (!record.Members[i++].Matches(slot))
                    {
                        throw new InvalidDataException($"Invalid wildlife member {slot} in {record.Key}.");
                    }
                }
            }
            foreach (var record in _populations)
            {
                var population = live[record.Key];
                var group = population.Group;
                group.Plan.Select(record.Scheduled);
                group.Decision = new ActivityDecision(record.Allowed, record.Command, record.FlightOnly, record.Automatic);
                manager.SetComponentData(population.Owner, group);
                foreach (var member in record.Members)
                {
                    Entity id = population.Members[member.Slot];
                    var needs = manager.GetComponentData<AnimalNeeds>(id);
                    needs.Hunger = member.Hunger;
                    needs.Thirst = member.Thirst;
                    needs.Fatigue = member.Fatigue;
                    needs.Request = member.Request;
                    manager.SetComponentData(id, needs);
                }
            }
            Restored?.Invoke(World.DefaultGameObjectInjectionWorld);
        }
    }
}
