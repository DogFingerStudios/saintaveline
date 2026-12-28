// AI: BirdVisitSystem maintains scheduled sleep and applies visit priorities and durations, advances activities and restores the current group route after takeoff.
using SaintAveline.Wildlife;
using Unity.Entities;
using Unity.Transforms;

namespace SaintAveline.Birds
{
    [UpdateBefore(typeof(BirdDecisionSystem))]
    public partial class BirdVisitSystem : ActivitySystem
    {
        protected override void OnUpdate()
        {
            float dt = SystemAPI.Time.DeltaTime;
            if (dt <= 0)
            {
                return;
            }

            var threats = SystemAPI.GetComponentLookup<AnimalThreat>();
            var groups = SystemAPI.GetComponentLookup<AnimalGroup>(true);
            var destinations = SystemAPI.GetComponentLookup<HabitatReservation>(true);
            var areas = SystemAPI.GetComponentLookup<BirdSpawner>(true);
            foreach (var (bird, visit, pose, flight, intent, entity) in SystemAPI.Query<RefRO<Animal>, RefRW<BirdVisit>,
                RefRW<LocalTransform>, RefRW<BirdVelocity>, RefRW<BirdIntent>>().WithAll<BirdDeparture>().WithEntityAccess())
            {
                ref var threat = ref threats.GetRefRW(entity).ValueRW;
                threat.HoldForTakeoff();
                if (visit.ValueRW.Depart(dt, ref pose.ValueRW))
                {
                    BirdSpawner area = areas[bird.ValueRO.Population].At(destinations[bird.ValueRO.Group]);
                    visit.ValueRW.Pose = BirdPose.Fly;
                    flight.ValueRW.Resume(area, pose.ValueRO.Position, pose.ValueRO.Rotation);
                    if (threat.Active && intent.ValueRO.IndividualVisit && !intent.ValueRO.State.HasRequest)
                    {
                        intent.ValueRW.State.Request(intent.ValueRO.State.Current);
                    }
                    intent.ValueRW.Complete(area.Visits);
                    if (threat.Active)
                    {
                        intent.ValueRW.State.Wait(0);
                    }
                    Transition<BirdDeparture, BirdSteering>(entity);
                    if (area.SpawnFlockMembers)
                    {
                        var member = EntityManager.GetComponentData<GroupMember>(entity);
                        member.Sample.Position = pose.ValueRO.Position;
                        EntityManager.SetComponentData(entity, member);
                        EntityManager.SetComponentEnabled<GroupMember>(entity, true);
                    }
                }
            }

            foreach (var (bird, visit, pose, intent, entity) in SystemAPI.Query<RefRO<Animal>, RefRW<BirdVisit>,
                RefRW<LocalTransform>, RefRW<BirdIntent>>().WithAll<BirdHopping>().WithEntityAccess())
            {
                bool finished = intent.ValueRW.State.Advance(dt) || threats[entity].Active ||
                    intent.ValueRO.ShouldLeave(intent.ValueRO.Effective(groups[bird.ValueRO.Population]));
                visit.ValueRW.Hop(intent.ValueRO.State.Elapsed, ref pose.ValueRW);
                if (finished && visit.ValueRO.Pose != BirdPose.Hop)
                {
                    visit.ValueRW.Launch(areas[bird.ValueRO.Population], pose.ValueRO);
                    Transition<BirdHopping, BirdDeparture>(entity);
                }
            }

            foreach (var (bird, visit, pose, intent, entity) in SystemAPI.Query<RefRO<Animal>, RefRW<BirdVisit>,
                RefRO<LocalTransform>, RefRW<BirdIntent>>().WithAll<BirdPerched>().WithEntityAccess())
            {
                bool expired = intent.ValueRW.State.Advance(dt);
                var group = groups[bird.ValueRO.Population];
                bool hold = intent.ValueRO.HoldSleep(group, destinations[bird.ValueRO.Group]);
                bool finished = threats[entity].Active || (expired && !hold && intent.ValueRO.Need != intent.ValueRO.State.Current.Use) ||
                    intent.ValueRO.ShouldLeave(intent.ValueRO.Effective(group));
                visit.ValueRW.Pose = intent.ValueRO.State.Current.PoseAt(intent.ValueRO.State.Elapsed);
                if (finished)
                {
                    visit.ValueRW.Launch(areas[bird.ValueRO.Population], pose.ValueRO);
                    Transition<BirdPerched, BirdDeparture>(entity);
                }
            }

            foreach (var (bird, visit, pose, intent, entity) in SystemAPI.Query<RefRO<Animal>, RefRW<BirdVisit>,
                RefRW<LocalTransform>, RefRW<BirdIntent>>().WithAll<BirdApproach>().WithEntityAccess())
            {
                if (threats[entity].Active)
                {
                    // AI: Retrace the clear approach segment instead of crossing untested space.
                    visit.ValueRW.Exit = visit.ValueRO.Origin;
                    visit.ValueRW.Heading = Unity.Mathematics.math.mul(visit.ValueRO.Heading,
                        Unity.Mathematics.quaternion.RotateY(Unity.Mathematics.math.PI));
                    visit.ValueRW.Launch(areas[bird.ValueRO.Population], pose.ValueRO);
                    Transition<BirdApproach, BirdDeparture>(entity);
                    continue;
                }
                if (visit.ValueRW.Approach(dt, ref pose.ValueRW))
                {
                    Entity owner = bird.ValueRO.Population;
                    float minimum = intent.ValueRO.IndividualVisit || intent.ValueRO.Need != HabitatUse.None
                        ? 0 : groups[owner].Plan.Window.MinimumStaySeconds;
                    intent.ValueRW.Arrive(areas[owner].Visits, minimum);
                    visit.ValueRW.Pose = intent.ValueRO.State.Current.Pose;
                    if (intent.ValueRO.State.Current.Hops)
                    {
                        Transition<BirdApproach, BirdHopping>(entity);
                    }
                    else
                    {
                        Transition<BirdApproach, BirdPerched>(entity);
                    }
                }
            }
        }
    }
}
