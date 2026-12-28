// AI: BirdSpawnSystem resets survivor counts and initializes health, individual needs and flight components and registers social birds with their group.
using SaintAveline.Wildlife;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SaintAveline.Birds
{
    [UpdateBefore(typeof(WildlifeThreatSystem))]
    [UpdateBefore(typeof(BirdVisitSystem))]
    public partial class BirdSpawnSystem : PopulationSystem<BirdSpawner>
    {
        protected override void CollectPopulations()
        {
            foreach (var (settings, owner) in SystemAPI.Query<RefRO<BirdSpawner>>().WithEntityAccess())
            {
                Track(owner, settings.ValueRO);
            }
        }

        protected override void ResetPopulation(Entity owner, in BirdSpawner settings)
        {
            var manager = EntityManager;
            manager.RemoveComponent<PopulationLosses>(owner);
            ResetRoute(owner, owner, settings.Count);
            if (manager.HasComponent<FlockDispersal>(owner))
            {
                var state = manager.GetComponentData<FlockDispersal>(owner);
                state.Phase = default;
                manager.SetComponentData(owner, state);
                var parts = manager.GetBuffer<FlockPart>(owner, true);
                for (int i = 1; i < parts.Length; i++)
                {
                    ResetRoute(parts[i].Route, owner, 0);
                }
            }
        }

        private void ResetRoute(Entity id, Entity owner, int count)
        {
            var manager = EntityManager;
            var index = manager.GetComponentData<FlockRoute>(id).Index;
            manager.SetComponentData(id, new FlockRoute { Owner = owner, Count = count, Index = index });
            var claim = manager.GetComponentData<HabitatReservation>(id);
            manager.SetComponentData(id, new HabitatReservation { Managed = claim.Managed });
            if (manager.HasComponent<BirdHabitatPlan>(id))
            {
                manager.SetComponentData(id, default(BirdHabitatPlan));
            }
            if (manager.HasComponent<FlockGuide>(id))
            {
                manager.SetComponentData(id, default(FlockGuide));
            }
        }

        protected override void Initialize(Entity owner, in BirdSpawner settings, NativeArray<Entity> birds)
        {
            EntityManager manager = EntityManager;
            if (settings.Obstacles != 0)
            {
                manager.AddComponent<BirdProbe>(birds);
            }
            manager.AddComponent<AnimalThreat>(birds);
            manager.AddComponent<AnimalDamage>(birds);
            var species = settings.Species.Value;
            var reaction = new AnimalThreat { Settings = species ? species.Threats : ThreatSettings.Default };
            var random = new Random(settings.Seed);
            int obstructed = 0;
            for (int i = 0; i < birds.Length; i++)
            {
                var flight = BirdVelocity.Create(settings, random.NextUInt(1, uint.MaxValue));
                // AI: A sphere cast cannot report a surface that already overlaps its origin.
                int retries = 12;
                while (settings.Obstacles != 0 && UnityEngine.Physics.CheckSphere(settings.Center + flight.Offset, settings.Flocking.Clearance,
                    settings.Obstacles, UnityEngine.QueryTriggerInteraction.Ignore))
                {
                    if (retries-- == 0)
                    {
                        obstructed++;
                        break;
                    }
                    flight = BirdVelocity.Create(settings, random.NextUInt(1, uint.MaxValue));
                }
                manager.SetComponentData(birds[i], species.CreateDamage());
                manager.SetComponentData(birds[i], reaction);
                manager.SetComponentData(birds[i], flight);
                manager.SetComponentData(birds[i], LocalTransform.FromPositionRotation(settings.Center + flight.Offset, flight.Rotation));
                manager.SetComponentData(birds[i], AnimalNeeds.Create(settings.Seed, i));
                manager.SetComponentData(birds[i], BirdIntent.Create(settings, i));
                manager.SetComponentData(birds[i], new BirdVisit { Spacing = settings.Flocking.PersonalSpace });
            }

            if (settings.SpawnFlockMembers)
            {
                // AI: Keep formation choices independent of flight destinations and spawn retries.
                var formation = Random.CreateFromIndex(settings.Seed);
                var group = manager.GetComponentData<AnimalGroup>(owner);
                manager.AddComponent<GroupMember>(birds);
                foreach (Entity bird in birds)
                {
                    var position = manager.GetComponentData<LocalTransform>(bird).Position;
                    manager.SetComponentData(bird, BirdFormation.Create(settings, group, owner, bird, position, ref formation));
                }
            }
            if (obstructed > 0)
            {
                UnityEngine.Debug.LogWarning($"[Wildlife] No clear spawn found for {obstructed} birds near {settings.Center}. Adjust the spawner or altitude range.");
            }
        }
    }
}
