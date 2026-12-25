using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace SaintAveline.Birds
{
    [UpdateBefore(typeof(TransformSystemGroup))]
    public partial struct BirdMovementSystem : ISystem
    {
        private EntityQuery _birds;
        private EntityQuery _probingBirds;

        public void OnCreate(ref SystemState state)
        {
            _birds = SystemAPI.QueryBuilder().WithAll<Bird>().WithAllRW<BirdVelocity, LocalTransform>().Build();
            _probingBirds = SystemAPI.QueryBuilder().WithAll<Bird, BirdVelocity>().WithAllRW<BirdProbe>().Build();
            state.RequireForUpdate(_birds);
        }

        // AI: ScheduleBatch initializes managed job metadata. Only the worker jobs use Burst.
        public void OnUpdate(ref SystemState state)
        {
            int count = _birds.CalculateEntityCount();
            if (count == 0 || SystemAPI.Time.DeltaTime <= 0)
            {
                return;
            }

            var allocator = state.WorldUpdateAllocator;
            var grid = new NativeParallelMultiHashMap<int3, BirdSample>(count, allocator);
            int probeCount = _probingBirds.CalculateEntityCount();
            var probes = CollectionHelper.CreateNativeArray<SpherecastCommand>(probeCount * 2, allocator);
            var hits = CollectionHelper.CreateNativeArray<RaycastHit>(probeCount * 2, allocator);
            var spawners = SystemAPI.GetComponentLookup<BirdSpawner>(true);
            var guides = SystemAPI.GetComponentLookup<FlockGuide>(true);
            var probeLookup = SystemAPI.GetComponentLookup<BirdProbe>(true);
            var routes = new GuideJob { DeltaTime = SystemAPI.Time.DeltaTime }.Schedule(state.Dependency);
            var snapshot = new SnapshotJob
            {
                Spawners = spawners,
                Grid = grid.AsParallelWriter()
            }.ScheduleParallel(_birds, state.Dependency);

            var physics = state.Dependency;
            if (probeCount > 0)
            {
                var commands = new ProbeJob
                {
                    Spawners = spawners,
                    Probes = probes
                }.ScheduleParallel(_probingBirds, state.Dependency);
                physics = SpherecastCommand.ScheduleBatch(probes, hits, 16, 1, commands);
            }

            state.Dependency = new FlightJob
            {
                Spawners = spawners,
                Grid = grid,
                Hits = hits,
                Probes = probeLookup,
                DeltaTime = SystemAPI.Time.DeltaTime,
                Guides = guides
            }.ScheduleParallel(_birds, Unity.Jobs.JobHandle.CombineDependencies(physics, routes, snapshot));
        }

        private static BirdSample Sample(Entity entity, in Bird bird, in BirdVelocity flight, in BirdSpawner area)
        {
            return new BirdSample
            {
                Id = entity,
                Flock = bird.Flock,
                Species = area.Species,
                Position = area.Center + flight.Offset,
                Velocity = flight.Velocity,
                Solitary = flight.Solitary
            };
        }

        [BurstCompile]
        private partial struct GuideJob : IJobEntity
        {
            public float DeltaTime;

            private void Execute(ref FlockGuide guide, in BirdSpawner area)
            {
                guide.Advance(area, DeltaTime);
            }
        }

        [BurstCompile]
        private partial struct SnapshotJob : IJobEntity
        {
            [ReadOnly] public ComponentLookup<BirdSpawner> Spawners;
            public NativeParallelMultiHashMap<int3, BirdSample>.ParallelWriter Grid;

            private void Execute(Entity entity, in Bird bird, in BirdVelocity flight)
            {
                BirdSpawner area = Spawners[bird.Flock];
                if (area.UsesFlocking)
                {
                    BirdSample sample = Sample(entity, bird, flight, area);
                    Grid.Add(BirdSample.Cell(sample.Position), sample);
                }
            }
        }

        [BurstCompile]
        private partial struct ProbeJob : IJobEntity
        {
            [ReadOnly] public ComponentLookup<BirdSpawner> Spawners;
            // AI: Each query index owns exactly two distinct entries, forward and downward.
            [NativeDisableParallelForRestriction] public NativeArray<SpherecastCommand> Probes;

            private void Execute([EntityIndexInQuery] int index, ref BirdProbe probe, in Bird bird, in BirdVelocity flight)
            {
                probe.HitIndex = 2 * index;
                BirdSpawner area = Spawners[bird.Flock];
                float3 position = area.Center + flight.Offset;
                float3 velocity = flight.Velocity;
                var query = new QueryParameters(area.Obstacles, hitTriggers: QueryTriggerInteraction.Ignore);
                float radius = area.Flocking.Clearance;
                float speed = math.length(velocity);
                Probes[probe.HitIndex] = new SpherecastCommand(position, radius, velocity / speed,
                    query, speed * area.Flocking.LookAhead);
                Probes[probe.HitIndex + 1] = new SpherecastCommand(position, radius, Vector3.down,
                    query, 3 * radius);
            }
        }

        [BurstCompile]
        private partial struct FlightJob : IJobEntity
        {
            public float DeltaTime;
            [ReadOnly] public ComponentLookup<BirdSpawner> Spawners;
            [ReadOnly] public NativeParallelMultiHashMap<int3, BirdSample> Grid;
            [ReadOnly] public NativeArray<RaycastHit> Hits;
            [ReadOnly] public ComponentLookup<FlockGuide> Guides;
            [ReadOnly] public ComponentLookup<BirdProbe> Probes;

            private void Execute(Entity entity, in Bird bird,
                ref LocalTransform transform, ref BirdVelocity flight)
            {
                BirdSpawner area = Spawners[bird.Flock];
                BirdSteering steering = default;
                if (area.UsesFlocking)
                {
                    BirdSample sample = Sample(entity, bird, flight, area);
                    steering = BirdNeighborhood.Evaluate(sample, area.Flocking, Grid);
                    Guides[bird.Flock].Guide(flight, area.Flocking, ref steering);
                }
                if (area.Obstacles != 0)
                {
                    AvoidObstacles(Probes[entity].HitIndex, bird.Slot, flight.Velocity, area.Flocking, ref steering);
                }
                flight.Advance(area, DeltaTime, steering);
                transform = LocalTransform.FromPositionRotation(area.Center + flight.Offset, flight.Rotation);
            }

            private void AvoidObstacles(int index, int slot, float3 velocity, in BirdFlockingSettings settings,
                ref BirdSteering steering)
            {
                RaycastHit ahead = Hits[index];
                if (ahead.colliderEntityId != default)
                {
                    float speed = math.length(velocity);
                    steering.Avoid(ahead.normal, ahead.distance, speed * settings.LookAhead,
                        velocity / speed, (slot & 1) == 0 ? 1 : -1);
                }
                RaycastHit below = Hits[index + 1];
                if (below.colliderEntityId != default)
                {
                    steering.Rise(below.distance, 3 * settings.Clearance);
                }
            }
        }
    }
}
