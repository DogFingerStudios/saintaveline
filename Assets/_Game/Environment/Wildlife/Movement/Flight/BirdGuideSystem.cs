// AI: BirdGuideSystem combines shared social steering with each active flock route.
using SaintAveline.Wildlife;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace SaintAveline.Birds
{
    [BurstCompile]
    [UpdateAfter(typeof(GroupSteeringSystem))]
    [UpdateBefore(typeof(BirdAvoidanceSystem))]
    public partial struct BirdGuideSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<FlockGuide>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;
            if (dt <= 0)
            {
                return;
            }

            var routes = new GuideJob
            {
                DeltaTime = dt,
                Spawners = SystemAPI.GetComponentLookup<BirdSpawner>(true)
            }.Schedule(state.Dependency);
            state.Dependency = new ApplyGuideJob
            {
                Spawners = SystemAPI.GetComponentLookup<BirdSpawner>(true),
                Guides = SystemAPI.GetComponentLookup<FlockGuide>(true)
            }.ScheduleParallel(routes);
        }

        [BurstCompile]
        private partial struct GuideJob : IJobEntity
        {
            public float DeltaTime;

            [ReadOnly] public ComponentLookup<BirdSpawner> Spawners;

            private void Execute(ref FlockGuide guide, in FlockRoute route, in HabitatReservation destination)
            {
                if (route.Count > 0)
                {
                    guide.Advance(route.Area(Spawners[route.Owner]).At(destination), DeltaTime);
                }
            }
        }

        [BurstCompile]
        private partial struct ApplyGuideJob : IJobEntity
        {
            [ReadOnly] public ComponentLookup<BirdSpawner> Spawners;
            [ReadOnly] public ComponentLookup<FlockGuide> Guides;

            private void Execute(in GroupMember member, in BirdVelocity flight, ref BirdSteering steering)
            {
                AnimalSample sample = member.Sample;
                GroupSettings settings = Spawners[sample.Population].Flocking;
                GroupSteering group = member.Steering;
                steering.Social = group.Social;
                steering.Separation = group.Separation;
                Guides[sample.Group].Guide(member, flight.Offset, settings, ref steering);
            }
        }
    }
}
