// AI: BirdDecisionSystem applies individual priorities, checks group landing sites and suspends social steering during visits.
using SaintAveline.Wildlife;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace SaintAveline.Birds
{
    [UpdateBefore(typeof(GroupSteeringSystem))]
    public partial class BirdDecisionSystem : ActivitySystem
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

            var groups = SystemAPI.GetComponentLookup<AnimalGroup>(true);
            var destinations = SystemAPI.GetComponentLookup<HabitatReservation>(true);
            var areas = SystemAPI.GetComponentLookup<BirdSpawner>(true);
            var threats = SystemAPI.GetComponentLookup<AnimalThreat>(true);
            _reserved.Clear();
            foreach (var visit in SystemAPI.Query<RefRO<BirdVisit>>().WithDisabled<BirdSteering>())
            {
                _reserved.Add(Reservation(visit.ValueRO));
            }

            int budget = AttemptsPerFrame;
            foreach (var (bird, visit, pose, flight, intent, entity) in SystemAPI.Query<RefRO<Animal>, RefRW<BirdVisit>,
                RefRO<LocalTransform>, RefRO<BirdVelocity>, RefRW<BirdIntent>>().WithAll<BirdSteering>().WithEntityAccess())
            {
                ref BirdVisit plan = ref visit.ValueRW;
                Entity owner = bird.ValueRO.Population;
                var policy = intent.ValueRO.Effective(groups[owner]);
                bool stagger = groups[owner].Plan.Enabled || policy.Automatic || intent.ValueRO.Need != HabitatUse.None;
                if (threats[entity].Active || !intent.ValueRW.Ready(policy, dt, stagger) || budget == 0)
                {
                    continue;
                }

                HabitatReservation destination = destinations[bird.ValueRO.Group];
                if (destination.Managed && (!destination.Open || !destination.Contains(pose.ValueRO.Position)))
                {
                    continue;
                }
                BirdSpawner area = areas[owner].At(destination);
                HabitatUse allowed = policy.Resolve(intent.ValueRO.State.HasRequest ? intent.ValueRO.State.Pending.Use : null);
                if (destination.Managed)
                {
                    allowed &= destination.Area.Activities;
                }
                if (!intent.ValueRW.TryChoose(area.Visits, out var routine, allowed))
                {
                    continue;
                }
                budget--;
                float3 forward = math.normalizesafe(flight.ValueRO.Velocity * new float3(1, 0, 1), math.forward());
                plan.Begin(pose.ValueRO, forward);
                intent.ValueRW.LandingBlocked = !TryReserve(ref plan, area, forward, routine.Hops);
                if (!intent.ValueRO.LandingBlocked)
                {
                    intent.ValueRW.IndividualVisit = intent.ValueRO.State.HasRequest;
                    intent.ValueRW.State.Begin(routine);
                    plan.StartApproach(area);
                    _reserved.Add(Reservation(plan));
                    Transition<BirdSteering, BirdApproach>(entity);
                    if (area.SpawnFlockMembers)
                    {
                        EntityManager.SetComponentEnabled<GroupMember>(entity, false);
                    }
                }
            }
        }

        // AI: Store only the center and radius of the space used during a visit.
        private static float4 Reservation(in BirdVisit visit)
        {
            return new float4((visit.Spot + visit.HopEnd) * 0.5f,
                (visit.Spacing + math.distance(visit.Spot, visit.HopEnd)) * 0.5f);
        }

        private bool TryReserve(ref BirdVisit visit, in BirdSpawner area, float3 forward, bool needsFoothold)
        {
            float radius = math.clamp(area.Flocking.Clearance * 0.45f, 0.08f, 0.4f);
            float reach = math.min(area.Radius * 0.35f, area.Speed.y * 1.5f);
            float height = visit.Origin.y - area.Center.y - area.RangeOffset.y;
            float approach = math.clamp(height * 1.25f, reach, area.Radius * 0.7f);
            float3 above = visit.Origin + forward * approach;
            float depth = above.y - area.Visits.MinimumHeight;
            int mask = area.Visits.Surfaces.value | area.Obstacles | (1 << 4);
            if (math.distance(above.xz, area.Center.xz + area.RangeOffset.xz) > area.Radius ||
                depth < 0.5f || !Surface(above, depth, mask, area.Visits, out visit.Spot))
            {
                return false;
            }

            visit.Exit = visit.Spot + forward * reach;
            visit.Exit.y = math.max(area.Center.y + area.Altitude.x, visit.Spot.y + 3 * area.Flocking.Clearance);
            if (visit.Exit.y > area.Center.y + area.Altitude.y ||
                math.distance(visit.Exit.xz, area.Center.xz + area.RangeOffset.xz) > area.Radius ||
                visit.Origin.y - visit.Spot.y < 0.5f ||
                !Clear(visit.Origin, visit.Spot, radius, mask) ||
                !Clear(visit.Spot, visit.Exit, radius, mask))
            {
                return false;
            }

            visit.HopEnd = visit.Spot;
            if (needsFoothold)
            {
                float3 target = visit.Spot + forward * (radius * 2) + math.up() * 0.2f;
                if (math.distance(target.xz, area.Center.xz + area.RangeOffset.xz) > area.Radius ||
                    !Surface(target, 0.4f, mask, area.Visits, out visit.HopEnd) ||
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
