// AI: Spawn and replace the members of each registered population on the simulation thread.
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;

namespace SaintAveline.Wildlife
{
    // AI: Concrete systems supply a typed ECS query and initialize their locomotion components.
    public abstract partial class PopulationSystem<T> : SystemBase where T : unmanaged, IComponentData, IPopulationSettings<T>
    {
        private readonly Dictionary<Entity, T> _populations = new Dictionary<Entity, T>();
        private readonly HashSet<Entity> _retired = new HashSet<Entity>();
        private readonly List<Entity> _changed = new List<Entity>();
        private EntityQuery _animals;

        private readonly HashSet<Entity> _respawns = new HashSet<Entity>();

        public void RequestRespawn(Entity owner)
        {
            _respawns.Add(owner);
        }

        protected abstract void CollectPopulations();
        protected virtual void ResetPopulation(Entity owner, in T settings)
        {
        }

        protected abstract void Initialize(Entity owner, in T settings, NativeArray<Entity> animals);

        protected override void OnCreate()
        {
            _animals = GetEntityQuery(ComponentType.ReadOnly<Animal>());
        }

        protected void Track(Entity owner, in T settings)
        {
            _retired.Remove(owner);
            if (_respawns.Contains(owner) || !_populations.TryGetValue(owner, out var previous) || !previous.Matches(settings))
            {
                _populations[owner] = settings;
                _changed.Add(owner);
            }
        }

        protected sealed override void OnUpdate()
        {
            _retired.Clear();
            _changed.Clear();
            foreach (Entity owner in _populations.Keys)
            {
                _retired.Add(owner);
            }
            CollectPopulations();
            _respawns.Clear();
            if (_changed.Count == 0 && _retired.Count == 0)
            {
                return;
            }

            foreach (Entity owner in _retired)
            {
                _populations.Remove(owner);
            }
            _retired.UnionWith(_changed);

            // AI: Only retire animals owned by this system. Other species may share the world.
            using var members = _animals.ToComponentDataArray<Animal>(Allocator.Temp);
            using var entities = _animals.ToEntityArray(Allocator.Temp);
            using var commands = new EntityCommandBuffer(Allocator.Temp);
            for (int i = 0; i < members.Length; i++)
            {
                if (_retired.Contains(members[i].Population))
                {
                    commands.DestroyEntity(entities[i]);
                }
            }
            commands.Playback(EntityManager);

            foreach (Entity owner in _changed)
            {
                T settings = _populations[owner];
                ResetPopulation(owner, settings);
                AnimalPopulation population = settings.Population;
                if (population.Count == 0)
                {
                    continue;
                }
                using var animals = new NativeArray<Entity>(population.Count, Allocator.Temp);
                EntityManager.Instantiate(population.Prefab, animals);
                for (int slot = 0; slot < animals.Length; slot++)
                {
                    EntityManager.SetComponentData(animals[slot], new Animal { Population = owner, Slot = slot });
                }
                Initialize(owner, settings, animals);
            }
        }
    }
}
