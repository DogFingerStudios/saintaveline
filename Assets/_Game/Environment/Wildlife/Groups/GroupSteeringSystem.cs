// AI: GroupSteeringSystem takes one spatial snapshot and computes social steering for every active group member.
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace SaintAveline.Wildlife
{
    [BurstCompile]
    public partial struct GroupSteeringSystem : ISystem
    {
        private EntityQuery _members;

        public void OnCreate(ref SystemState state)
        {
            _members = SystemAPI.QueryBuilder().WithAll<LocalTransform>().WithAllRW<GroupMember>().Build();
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
            var grid = new NativeParallelMultiHashMap<int3, AnimalSample>(
                _members.CalculateEntityCountWithoutFiltering(), state.WorldUpdateAllocator);
            var snapshot = new SnapshotJob
            {
                InverseDelta = 1 / dt,
                Grid = grid.AsParallelWriter()
            }.ScheduleParallel(_members, state.Dependency);
            state.Dependency = new SteeringJob
            {
                Groups = SystemAPI.GetComponentLookup<AnimalGroup>(true),
                Grid = grid
            }.ScheduleParallel(_members, snapshot);
        }

        [BurstCompile]
        private partial struct SnapshotJob : IJobEntity
        {
            public float InverseDelta;
            public NativeParallelMultiHashMap<int3, AnimalSample>.ParallelWriter Grid;

            private void Execute(ref GroupMember member, in LocalTransform pose)
            {
                ref AnimalSample sample = ref member.Sample;
                sample.Velocity = (pose.Position - sample.Position) * InverseDelta;
                sample.Position = pose.Position;
                Grid.Add(AnimalSample.Cell(sample.Position), sample);
            }
        }

        [BurstCompile]
        private partial struct SteeringJob : IJobEntity
        {
            [ReadOnly] public ComponentLookup<AnimalGroup> Groups;
            [ReadOnly] public NativeParallelMultiHashMap<int3, AnimalSample> Grid;

            private void Execute(ref GroupMember member)
            {
                var sample = member.Sample;
                member.Steering = GroupNeighborhood.Evaluate(sample, Groups[sample.Population].Settings, Grid);
            }
        }
    }
}
