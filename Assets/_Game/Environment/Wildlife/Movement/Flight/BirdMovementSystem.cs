// AI: BirdMovementSystem advances each bird toward its active group destination.
using SaintAveline.Wildlife;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;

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

            private void Execute(in Animal bird, in AnimalThreat threat, ref LocalTransform transform, ref BirdVelocity flight, ref BirdSteering steering)
            {
                BirdSpawner area = Spawners[bird.Population].At(Destinations[bird.Group]);
                if (threat.Escaping)
                {
                    // AI: Shift the flight range without changing the population origin or its reservation.
                    float3 refuge = threat.Refuge;
                    refuge.y = area.Center.y + area.RangeOffset.y;
                    area = Spawners[bird.Population].At(new HabitatReservation
                    {
                        Site = bird.Population,
                        Area = new WildlifeHabitat { Center = refuge, Radius = math.max(6, area.Speed.y) }
                    });
                    area.Flight.GlidesPerMinute = 0;
                    steering.Social = default;
                    steering.Route = math.normalizesafe(refuge.xz - transform.Position.xz);
                    steering.Influence = 1;
                    steering.Response = 10;
                    steering.CruiseSpeed = area.Speed.y;
                    steering.Climb = area.Flight.ClimbSpeed;
                }
                flight.Advance(area, DeltaTime, steering);
                steering = default;
                transform = LocalTransform.FromPositionRotation(area.Center + flight.Offset, flight.Rotation);
            }
        }
    }
}
