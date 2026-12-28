using SaintAveline.Wildlife;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace SaintAveline.Birds
{
    [UpdateBefore(typeof(BirdMovementSystem))]
    public partial struct BirdAvoidanceSystem : ISystem
    {
        private EntityQuery _birds;

        public void OnCreate(ref SystemState state)
        {
            _birds = SystemAPI.QueryBuilder().WithAll<BirdProbe, Animal, BirdVelocity>().WithAllRW<BirdSteering>().Build();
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
            var probes = CollectionHelper.CreateNativeArray<SpherecastCommand>(count * 2, allocator);
            var hits = CollectionHelper.CreateNativeArray<RaycastHit>(count * 2, allocator);
            var spawners = SystemAPI.GetComponentLookup<BirdSpawner>(true);

            // AI: Both jobs use the same query and index order for the duration of the batch.
            var commands = new ProbeJob { Spawners = spawners, Probes = probes }.ScheduleParallel(_birds, state.Dependency);
            var physics = SpherecastCommand.ScheduleBatch(probes, hits, 16, 1, commands);
            state.Dependency = new AvoidanceJob { Spawners = spawners, Hits = hits }.ScheduleParallel(_birds, physics);
        }

        [BurstCompile]
        private partial struct ProbeJob : IJobEntity
        {
            [ReadOnly] public ComponentLookup<BirdSpawner> Spawners;
            // AI: Each query index owns exactly two distinct entries, forward and downward.
            [NativeDisableParallelForRestriction] public NativeArray<SpherecastCommand> Probes;

            private void Execute([EntityIndexInQuery] int index, in Animal bird, in BirdVelocity flight)
            {
                int hitIndex = 2 * index;
                BirdSpawner area = Spawners[bird.Population];
                float3 position = area.Center + flight.Offset;
                float3 velocity = flight.Velocity;
                var query = new QueryParameters(area.Obstacles, hitTriggers: QueryTriggerInteraction.Ignore);
                float radius = area.Flocking.Clearance;
                float speed = math.length(velocity);
                Probes[hitIndex] = new SpherecastCommand(position, radius, velocity / speed,
                    query, speed * area.Flocking.LookAhead);
                Probes[hitIndex + 1] = new SpherecastCommand(position, radius, Vector3.down,
                    query, 3 * radius);
            }
        }

        [BurstCompile]
        private partial struct AvoidanceJob : IJobEntity
        {
            [ReadOnly] public ComponentLookup<BirdSpawner> Spawners;
            [ReadOnly] public NativeArray<RaycastHit> Hits;

            private void Execute([EntityIndexInQuery] int index, in Animal bird, in BirdVelocity flight, ref BirdSteering steering)
            {
                GroupSettings settings = Spawners[bird.Population].Flocking;
                RaycastHit ahead = Hits[2 * index];
                if (ahead.colliderEntityId != default)
                {
                    float3 velocity = flight.Velocity;
                    float speed = math.length(velocity);
                    steering.Avoid(ahead.normal, ahead.distance, speed * settings.LookAhead,
                        velocity / speed, (bird.Slot & 1) == 0 ? 1 : -1);
                }
                RaycastHit below = Hits[2 * index + 1];
                if (below.colliderEntityId != default)
                {
                    steering.Rise(below.distance, 3 * settings.Clearance);
                }
            }
        }
    }
}
