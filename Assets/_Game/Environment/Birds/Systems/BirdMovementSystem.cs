using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;

namespace SaintAveline.Birds
{
    [UpdateBefore(typeof(TransformSystemGroup))]
    public partial struct BirdMovementSystem : ISystem
    {
        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            state.Dependency = new FlightJob
            {
                Spawners = SystemAPI.GetComponentLookup<BirdSpawner>(true),
                DeltaTime = SystemAPI.Time.DeltaTime
            }.ScheduleParallel(state.Dependency);
        }

        [BurstCompile]
        private partial struct FlightJob : IJobEntity
        {
            public float DeltaTime;

            [ReadOnly] public ComponentLookup<BirdSpawner> Spawners;

            private void Execute(in Bird bird, ref LocalTransform transform, ref BirdVelocity flight)
            {
                if (!Spawners.TryGetComponent(bird.Flock, out var area))
                {
                    return;
                }
                flight.Advance(area, DeltaTime);
                transform = LocalTransform.FromPositionRotation(area.Center + flight.Offset, flight.Rotation);
            }
        }
    }
}
