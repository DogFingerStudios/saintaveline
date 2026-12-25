using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace SaintAveline.Birds
{
    [UpdateBefore(typeof(BirdFlockingSystem))]
    public partial class BirdVisitSystem : SystemBase
    {
        private readonly List<float4> _reserved = new List<float4>();
        private const int AttemptsPerFrame = 8;

        protected override void OnUpdate()
        {
            float dt = SystemAPI.Time.DeltaTime;
            if (dt <= 0)
            {
                return;
            }

            var areas = SystemAPI.GetComponentLookup<BirdSpawner>(true);
            foreach (var (bird, visit, pose, flight, entity) in SystemAPI.Query<RefRO<Bird>, RefRW<BirdVisit>,
                RefRW<LocalTransform>, RefRW<BirdVelocity>>().WithAll<BirdDeparture>().WithEntityAccess())
            {
                if (visit.ValueRW.Depart(dt, ref pose.ValueRW))
                {
                    BirdSpawner area = areas[bird.ValueRO.Flock];
                    visit.ValueRW.Pose = BirdPose.Fly;
                    flight.ValueRW.Resume(area, pose.ValueRO.Position, pose.ValueRO.Rotation);
                    visit.ValueRW.Delay = visit.ValueRO.Requested == BirdActivity.Automatic
                        ? visit.ValueRW.Random.NextFloat(area.Visits.FlightSeconds.x, area.Visits.FlightSeconds.y) : 0;
                    Transition<BirdDeparture, BirdSteering>(entity);
                }
            }

            foreach (var (bird, visit, pose, entity) in SystemAPI.Query<RefRO<Bird>, RefRW<BirdVisit>,
                RefRW<LocalTransform>>().WithAll<BirdHopping>().WithEntityAccess())
            {
                if (visit.ValueRW.Hopping(dt, ref pose.ValueRW))
                {
                    visit.ValueRW.Launch(areas[bird.ValueRO.Flock], pose.ValueRO);
                    Transition<BirdHopping, BirdDeparture>(entity);
                }
            }

            foreach (var (bird, visit, pose, entity) in SystemAPI.Query<RefRO<Bird>, RefRW<BirdVisit>,
                RefRO<LocalTransform>>().WithAll<BirdPerched>().WithEntityAccess())
            {
                if (visit.ValueRW.Stay(dt))
                {
                    visit.ValueRW.Launch(areas[bird.ValueRO.Flock], pose.ValueRO);
                    Transition<BirdPerched, BirdDeparture>(entity);
                }
            }

            foreach (var (bird, visit, pose, entity) in SystemAPI.Query<RefRO<Bird>, RefRW<BirdVisit>,
                RefRW<LocalTransform>>().WithAll<BirdApproach>().WithEntityAccess())
            {
                if (visit.ValueRW.Approach(dt, ref pose.ValueRW))
                {
                    visit.ValueRW.Settle(areas[bird.ValueRO.Flock].Visits);
                    if (visit.ValueRO.Activity == BirdActivity.Hop)
                    {
                        Transition<BirdApproach, BirdHopping>(entity);
                    }
                    else
                    {
                        Transition<BirdApproach, BirdPerched>(entity);
                    }
                }
            }

            _reserved.Clear();
            foreach (var visit in SystemAPI.Query<RefRO<BirdVisit>>().WithDisabled<BirdSteering>())
            {
                _reserved.Add(Reservation(visit.ValueRO));
            }

            int budget = AttemptsPerFrame;
            foreach (var (bird, visit, pose, flight, entity) in SystemAPI.Query<RefRO<Bird>, RefRW<BirdVisit>,
                RefRO<LocalTransform>, RefRO<BirdVelocity>>().WithAll<BirdSteering>().WithEntityAccess())
            {
                ref BirdVisit plan = ref visit.ValueRW;
                plan.Delay -= dt;
                if (plan.Delay > 0 || budget == 0)
                {
                    continue;
                }

                BirdSpawner area = areas[bird.ValueRO.Flock];
                if (area.Visits.Surfaces.value == 0 ||
                    (area.Visits.Activity == BirdActivity.FlightOnly && plan.Requested == BirdActivity.Automatic))
                {
                    plan.Delay = float.MaxValue;
                    continue;
                }
                budget--;
                plan.Delay = plan.Random.NextFloat(2, 5);
                float3 forward = math.normalizesafe(flight.ValueRO.Velocity * new float3(1, 0, 1), math.forward());
                plan.Begin(area, pose.ValueRO, forward);
                if (TryReserve(ref plan, area, forward))
                {
                    plan.StartApproach(area);
                    _reserved.Add(Reservation(plan));
                    Transition<BirdSteering, BirdApproach>(entity);
                }
            }
        }

        private void Transition<TFrom, TTo>(Entity entity)
            where TFrom : unmanaged, IComponentData, IEnableableComponent
            where TTo : unmanaged, IComponentData, IEnableableComponent
        {
            EntityManager.SetComponentEnabled<TFrom>(entity, false);
            EntityManager.SetComponentEnabled<TTo>(entity, true);
        }

        // AI: Store only the center and radius of the space used during a visit.
        private static float4 Reservation(in BirdVisit visit)
        {
            return new float4((visit.Spot + visit.HopEnd) * 0.5f,
                (visit.Spacing + math.distance(visit.Spot, visit.HopEnd)) * 0.5f);
        }

        private bool TryReserve(ref BirdVisit visit, in BirdSpawner area, float3 forward)
        {
            float radius = math.clamp(area.Flocking.Clearance * 0.45f, 0.08f, 0.4f);
            float reach = math.min(area.Radius * 0.35f, area.Speed.y * 1.5f);
            float height = visit.Origin.y - area.Center.y;
            float approach = math.clamp(height * 1.25f, reach, area.Radius * 0.7f);
            float3 above = visit.Origin + forward * approach;
            float depth = above.y - area.Visits.MinimumHeight;
            int mask = area.Visits.Surfaces.value | area.Obstacles | (1 << 4);
            if (depth < 0.5f || !Surface(above, depth, mask, area.Visits, out visit.Spot))
            {
                return false;
            }

            visit.Exit = visit.Spot + forward * reach;
            visit.Exit.y = math.max(area.Center.y + area.Altitude.x, visit.Spot.y + 3 * area.Flocking.Clearance);
            if (visit.Exit.y > area.Center.y + area.Altitude.y ||
                math.distance(visit.Exit.xz, area.Center.xz) > area.Radius ||
                visit.Origin.y - visit.Spot.y < 0.5f ||
                !Clear(visit.Origin, visit.Spot, radius, mask) ||
                !Clear(visit.Spot, visit.Exit, radius, mask))
            {
                return false;
            }

            visit.HopEnd = visit.Spot;
            if (visit.Activity == BirdActivity.Hop)
            {
                float3 target = visit.Spot + forward * (radius * 2) + math.up() * 0.2f;
                if (!Surface(target, 0.4f, mask, area.Visits, out visit.HopEnd) ||
                    !Clear(visit.Spot, visit.HopEnd, radius, mask) ||
                    !Clear(visit.HopEnd, visit.Exit, radius, mask))
                {
                    return false;
                }
            }
            float4 space = Reservation(visit);
            foreach (float4 other in _reserved)
            {
                float separation = space.w + other.w;
                if (math.distancesq(space.xyz, other.xyz) < separation * separation)
                {
                    return false;
                }
            }
            return true;
        }

        private static bool Surface(float3 start, float depth, int mask, in BirdVisitSettings settings, out float3 point)
        {
            point = default;
            if (!Physics.Raycast(start, Vector3.down, out var hit, depth, mask, QueryTriggerInteraction.Ignore))
            {
                return false;
            }
            point = hit.point;
            int layer = hit.collider.gameObject.layer;
            return layer != 4 && (settings.Surfaces.value & (1 << layer)) != 0 &&
                !hit.rigidbody && hit.normal.y >= 0.94f && point.y >= settings.MinimumHeight;
        }

        private static bool Clear(float3 start, float3 end, float radius, int mask)
        {
            float3 offset = math.up() * (radius + 0.06f);
            float3 delta = end - start;
            return !Physics.CheckSphere(start + offset, radius, mask, QueryTriggerInteraction.Ignore) &&
                !Physics.SphereCast(start + offset, radius, math.normalizesafe(delta), out _, math.length(delta),
                    mask, QueryTriggerInteraction.Ignore);
        }
    }
}
