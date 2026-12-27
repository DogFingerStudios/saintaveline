// AI: BirdMovementSystem advances each bird toward its active group destination.
using SaintAveline.Wildlife;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;

namespace SaintAveline.Birds
{
    [BurstCompile]
    [UpdateBefore(typeof(TransformSystemGroup))]
    public partial struct BirdMovementSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<BirdVelocity>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;
            if (dt <= 0)
            {
                return;
            }
            state.Dependency = new FlightJob
            {
                Spawners = SystemAPI.GetComponentLookup<BirdSpawner>(true),
                Destinations = SystemAPI.GetComponentLookup<HabitatReservation>(true),
                DeltaTime = dt
            }.ScheduleParallel(state.Dependency);
        }

        [BurstCompile]
        private partial struct FlightJob : IJobEntity
        {
            public float DeltaTime;
            [ReadOnly] public ComponentLookup<BirdSpawner> Spawners;

            [ReadOnly] public ComponentLookup<HabitatReservation> Destinations;

            private void Execute(in Animal bird, ref LocalTransform transform, ref BirdVelocity flight, ref BirdSteering steering)
            {
                BirdSpawner area = Spawners[bird.Population].At(Destinations[bird.Group]);
                flight.Advance(area, DeltaTime, steering);
                steering = default;
                transform = LocalTransform.FromPositionRotation(area.Center + flight.Offset, flight.Rotation);
            }
        }
    }
}
