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

        public void OnCreate(ref SystemState state)
        {
            _birds = SystemAPI.QueryBuilder().WithAll<Bird>().WithAllRW<BirdVelocity, LocalTransform>().Build();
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
            var probes = CollectionHelper.CreateNativeArray<SpherecastCommand>(count * 2, allocator);
            var hits = CollectionHelper.CreateNativeArray<RaycastHit>(count * 2, allocator);
            var spawners = SystemAPI.GetComponentLookup<BirdSpawner>(true);
            var guides = SystemAPI.GetComponentLookup<FlockGuide>(true);
            var routes = new GuideJob { DeltaTime = SystemAPI.Time.DeltaTime }.Schedule(state.Dependency);
            var snapshot = new SnapshotJob
            {
                Spawners = spawners,
                Grid = grid.AsParallelWriter(),
                Probes = probes
            }.ScheduleParallel(_birds, state.Dependency);

            var physics = SpherecastCommand.ScheduleBatch(probes, hits, 16, 1, snapshot);
            state.Dependency = new FlightJob
            {
                Spawners = spawners,
                Grid = grid,
                Hits = hits,
                DeltaTime = SystemAPI.Time.DeltaTime,
                Guides = guides
            }.ScheduleParallel(_birds, Unity.Jobs.JobHandle.CombineDependencies(physics, routes));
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
            // AI: Each query index owns exactly two distinct entries, forward and downward.
            [NativeDisableParallelForRestriction] public NativeArray<SpherecastCommand> Probes;

            private void Execute([EntityIndexInQuery] int index, Entity entity, in Bird bird, in BirdVelocity flight)
            {
                BirdSpawner area = Spawners[bird.Flock];
                BirdSample sample = Sample(entity, bird, flight, area);
                Grid.Add(BirdSample.Cell(sample.Position), sample);
                var query = new QueryParameters(area.Obstacles, hitTriggers: QueryTriggerInteraction.Ignore);
                float radius = area.Flocking.Clearance;
                float speed = math.length(sample.Velocity);
                Probes[2 * index] = new SpherecastCommand(sample.Position, radius, sample.Velocity / speed,
                    query, speed * area.Flocking.LookAhead);
                Probes[2 * index + 1] = new SpherecastCommand(sample.Position, radius, Vector3.down,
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

            private void Execute([EntityIndexInQuery] int index, Entity entity, in Bird bird,
                ref LocalTransform transform, ref BirdVelocity flight)
            {
                BirdSpawner area = Spawners[bird.Flock];
                BirdSample sample = Sample(entity, bird, flight, area);
                BirdSteering steering = BirdNeighborhood.Evaluate(sample, area.Flocking, Grid);
                Guides[bird.Flock].Guide(flight, area.Flocking, ref steering);
                RaycastHit ahead = Hits[2 * index];
                if (ahead.colliderEntityId != default)
                {
                    float speed = math.length(sample.Velocity);
                    steering.Avoid(ahead.normal, ahead.distance, speed * area.Flocking.LookAhead,
                        sample.Velocity / speed, (bird.Slot & 1) == 0 ? 1 : -1);
                }
                RaycastHit below = Hits[2 * index + 1];
                if (below.colliderEntityId != default)
                {
                    steering.Rise(below.distance, 3 * area.Flocking.Clearance);
                }
                flight.Advance(area, DeltaTime, steering);
                transform = LocalTransform.FromPositionRotation(area.Center + flight.Offset, flight.Rotation);
            }
        }
    }
}
