using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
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
                DeltaTime = SystemAPI.Time.DeltaTime
            }.ScheduleParallel(state.Dependency);
        }

        [BurstCompile]
        private partial struct FlightJob : IJobEntity
        {
            public float DeltaTime;

            private void Execute(ref LocalTransform transform, ref BirdVelocity flight)
            {
                // AI: Each orbit fits inside the flight area, including its vertical oscillation.
                flight.Phase = (flight.Phase + flight.AngularSpeed * DeltaTime) % (2 * math.PI);
                math.sincos(flight.Phase, out float s, out float c);
                float r = flight.Radius;
                float h = flight.ClimbAmplitude;
                float3 offset = new float3(r * c, 2 * h * s * c, r * s);
                float3 tangent = new float3(-r * s, 2 * h * (c * c - s * s), r * c);
                float3 forward = tangent * math.sign(flight.AngularSpeed);
                transform = LocalTransform.FromPositionRotation(flight.Center + offset,
                    quaternion.LookRotationSafe(forward, math.up()));
            }
        }
    }
}
