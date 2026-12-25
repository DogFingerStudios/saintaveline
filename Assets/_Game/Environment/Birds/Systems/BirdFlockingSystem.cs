using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace SaintAveline.Birds
{
    [BurstCompile]
    [UpdateBefore(typeof(BirdAvoidanceSystem))]
    public partial struct BirdFlockingSystem : ISystem
    {
        private EntityQuery _members;

        public void OnCreate(ref SystemState state)
        {
            _members = SystemAPI.QueryBuilder().WithAll<BirdVelocity, BirdSteering>().WithAllRW<FlockMember>().Build();
            state.RequireForUpdate(_members);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;
            if (dt <= 0)
            {
                return;
            }

            var grid = new NativeParallelMultiHashMap<int3, BirdSample>(_members.CalculateEntityCount(), state.WorldUpdateAllocator);
            var spawners = SystemAPI.GetComponentLookup<BirdSpawner>(true);
            var guides = SystemAPI.GetComponentLookup<FlockGuide>(true);
            var routes = new GuideJob { DeltaTime = dt }.Schedule(state.Dependency);
            var snapshot = new SnapshotJob
            {
                Spawners = spawners,
                Grid = grid.AsParallelWriter()
            }.ScheduleParallel(_members, state.Dependency);

            state.Dependency = new FlockingJob
            {
                Spawners = spawners,
                Guides = guides,
                Grid = grid
            }.ScheduleParallel(Unity.Jobs.JobHandle.CombineDependencies(routes, snapshot));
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

            private void Execute(ref FlockMember member, in BirdVelocity flight)
            {
                ref BirdSample sample = ref member.Sample;
                sample.Position = Spawners[sample.Flock].Center + flight.Offset;
                sample.Velocity = flight.Velocity;
                Grid.Add(BirdSample.Cell(sample.Position), sample);
            }
        }

        [BurstCompile]
        private partial struct FlockingJob : IJobEntity
        {
            [ReadOnly] public ComponentLookup<BirdSpawner> Spawners;
            [ReadOnly] public ComponentLookup<FlockGuide> Guides;
            [ReadOnly] public NativeParallelMultiHashMap<int3, BirdSample> Grid;

            private void Execute(in FlockMember member, in BirdVelocity flight, ref BirdSteering steering)
            {
                BirdSample sample = member.Sample;
                BirdFlockingSettings settings = Spawners[sample.Flock].Flocking;
                steering = BirdNeighborhood.Evaluate(sample, settings, Grid);
                Guides[sample.Flock].Guide(member, flight.Offset, settings, ref steering);
            }
        }
    }
}
