// AI: NavMeshRoute turns stationary animals toward cues, validates travel and grazing paths and tracks movement when Unity cannot report the remaining distance.
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.AI;

namespace SaintAveline.Wildlife
{
    internal sealed class NavMeshRoute : IGroundRoute
    {
        private const float _progressThreshold = 0.05f;
        private const float _stallSeconds = 5f;
        private readonly NavMeshAgent _agent;
        private readonly float _sampleDistance;
        internal float Speed { get; set; }
        private readonly float2 _direction;
        private readonly NavMeshPath _path = new NavMeshPath();
        private Vector3 _target;
        private float _remaining;
        private float2 _progressPosition;
        private float _stalled;
        private Entity _failedSite;
        private float3 _center;
        private string _failure;
        private (HabitatUse Uses, Entity Site, string Reason, string Failure) _lastWarning;

        public NavMeshRoute(NavMeshAgent agent, float sampleDistance, int slot)
        {
            _agent = agent;
            Speed = agent.speed;
            _direction = new float2(math.sin(slot * 2.399963f), math.cos(slot * 2.399963f));
            _sampleDistance = sampleDistance;
        }

        public float3 Position => _agent.transform.position;
        public quaternion Rotation => _agent.transform.rotation;
        public bool Ready => _agent && _agent.isActiveAndEnabled && _agent.isOnNavMesh;

        private NavMeshQueryFilter Filter => new NavMeshQueryFilter
        {
            agentTypeID = _agent.agentTypeID,
            areaMask = _agent.areaMask
        };

        public bool TryStep(in WildlifeHabitat patch, float3 target, float speed)
        {
            return TryDirect(patch, target, speed, 0.2f);
        }

        public bool TryEscape(float3 target, float speed)
        {
            _center = target;
            float radius = math.min(_sampleDistance, math.distance(Position.xz, target.xz) * 0.25f);
            return TryDirect(new WildlifeHabitat { Center = target, Radius = radius }, target, speed, radius);
        }

        private bool TryDirect(in WildlifeHabitat patch, float3 target, float speed, float radius)
        {
            // AI: Keep short steps and escape runs on direct walkable ground.
            if (!NavMesh.SamplePosition(target, out var hit, radius, Filter) ||
                !patch.Contains(hit.position) ||
                math.distance(Position.xz, ((float3)hit.position).xz) < _agent.stoppingDistance + 0.25f ||
                _agent.Raycast(hit.position, out _) || !_agent.CalculatePath(hit.position, _path) ||
                _path.status != NavMeshPathStatus.PathComplete || _path.GetCornersNonAlloc(_stepCorners) != 2)
            {
                return false;
            }
            return Follow(hit.position, speed);
        }

        private readonly Vector3[] _stepCorners = new Vector3[3];

        public bool TryStart(Entity site, in WildlifeHabitat area)
        {
            _failedSite = site;
            _center = area.Center;
            float3 point = area.Center;
            if (area.Capacity > 1)
            {
                point.xz += _direction * math.min(4, area.Radius * 0.6f);
            }
            if (!NavMesh.SamplePosition(point, out var hit, _sampleDistance, Filter) &&
                !NavMesh.SamplePosition(area.Center, out hit, _sampleDistance, Filter))
            {
                return Fail($"No walkable point within {_sampleDistance:F1} m of {point} or the habitat center");
            }
            if (!area.Contains(hit.position))
            {
                return Fail($"Sampled point {hit.position} lies outside the {area.Radius:F1} m habitat radius");
            }
            if (!_agent.CalculatePath(hit.position, _path))
            {
                return Fail($"CalculatePath failed for {hit.position} ({_path.status})");
            }
            if (_path.status != NavMeshPathStatus.PathComplete)
            {
                var partial = _path.corners;
                var end = partial.Length > 0 ? partial[partial.Length - 1] : _agent.nextPosition;
                return Fail($"{_path.status} to {hit.position}, path ends at {end}");
            }

            return Follow(hit.position, Speed);
        }

        private bool Follow(Vector3 target, float speed)
        {
            if (!_agent.SetPath(_path))
            {
                return Fail($"SetPath rejected the complete path to {target}");
            }
            _failedSite = Entity.Null;
            _failure = null;
            _lastWarning = default;
            _agent.isStopped = false;
            _agent.speed = speed;
            _target = target;
            _remaining = float.PositiveInfinity;
            _progressPosition = ((float3)_agent.nextPosition).xz;
            _stalled = 0;
            return true;
        }

        public bool Arrived(in WildlifeHabitat area)
        {
            float tolerance = math.max(0.1f, _agent.stoppingDistance + 0.05f);
            return area.Contains(Position) && math.distance(Position.xz, ((float3)_target).xz) <= tolerance &&
                !_agent.pathPending && (!_agent.hasPath || _agent.remainingDistance <= tolerance);
        }

        public bool Advancing(float deltaTime)
        {
            if (_agent.isOnOffMeshLink)
            {
                _agent.autoTraverseOffMeshLink = GroundNavigationSurface.IsCrossing(_agent);
                return _agent.autoTraverseOffMeshLink || Fail("Route requires an unsupported off-mesh link");
            }
            _agent.autoTraverseOffMeshLink = false;
            if (_agent.isPathStale)
            {
                return Fail("NavMesh path became stale");
            }
            if (!_agent.pathPending && (!_agent.hasPath || _agent.pathStatus != NavMeshPathStatus.PathComplete))
            {
                return Fail($"Agent lost its path to {_target} ({_agent.pathStatus})");
            }
            float remaining = _agent.remainingDistance;
            float2 position = ((float3)_agent.nextPosition).xz;
            // AI: Compare distance only between known readings. Accumulate small steps from the last progress point.
            bool useDistance = math.isfinite(remaining) && math.isfinite(_remaining);
            bool progressed = useDistance
                ? _remaining - remaining >= _progressThreshold
                : math.distancesq(position, _progressPosition) >= _progressThreshold * _progressThreshold;
            if (!useDistance || progressed)
            {
                _remaining = remaining;
            }
            if (progressed)
            {
                _progressPosition = position;
                _stalled = 0;
                return true;
            }
            _stalled += deltaTime;
            if (_stalled < _stallSeconds)
            {
                return true;
            }
            string distance = math.isfinite(remaining) ? $"{remaining:F1} m remaining" : "remaining distance unknown";
            return Fail($"No progress for {_stallSeconds} seconds, {distance}");
        }

        private bool Fail(string detail)
        {
            _failure = detail;
            return false;
        }

        // AI: Report only after all eligible sites fail. Ignore identical retries until travel resumes.
        public void ReportWait(HabitatRegistrySystem registry, HabitatUse uses, in HabitatReservation claim, string reason, bool escape = false)
        {
            Entity site = claim.Site != Entity.Null ? claim.Site : _failedSite;
            float3 center = claim.Site != Entity.Null ? claim.Area.Center : _center;
            var warning = (uses, site, reason, Failure: _failure);
            _failedSite = Entity.Null;
            _failure = null;
            if (_lastWarning.Equals(warning) || !_agent)
            {
                return;
            }
            _lastWarning = warning;
            var manager = registry.EntityManager;
            string destination = "no destination selected";
            if (escape)
            {
                destination = $"escape target {(Vector3)_center}";
            }
            else if (site != Entity.Null)
            {
                string label = manager.Exists(site) && manager.HasComponent<HabitatLabel>(site)
                    ? manager.GetComponentData<HabitatLabel>(site).Name.ToString() : site.ToString();
                destination = $"{label} at {(Vector3)center}";
            }
            var parent = _agent.transform.parent;
            string animal = parent ? $"{parent.name}/{_agent.name}" : _agent.name;
            string detail = warning.Failure == null ? "" : $" — {warning.Failure}";
            string action = escape ? "Flee" : uses.ToString();
            Debug.LogWarning($"[Wildlife] {animal} at {_agent.transform.position} trying {action} → {destination}. " +
                $"{reason}{detail}. Agent type {_agent.agentTypeID}, area mask {_agent.areaMask}.", _agent.gameObject);
        }

        public void Steer(in GroupSteering steering, float deltaTime)
        {
            if (_agent.isOnOffMeshLink)
            {
                return;
            }
            // AI: Change pace along the path. Apply only small walkable sideways corrections away from the goal.
            float2 forward = math.normalizesafe(((float3)_agent.desiredVelocity).xz);
            float2 force = steering.Social.xz + steering.Separation.xz;
            float along = math.dot(forward, force);
            _agent.speed = Speed * math.clamp(1 + 0.18f * along, 0.6f, 1.25f);
            float2 side = force - forward * along;
            if (_agent.remainingDistance < 1 || math.lengthsq(side) < 0.001f)
            {
                return;
            }
            side *= 0.3f * Speed * deltaTime / math.max(1, math.length(side));
            var step = new Vector3(side.x, 0, side.y);
            if (!_agent.Raycast(_agent.nextPosition + step, out _))
            {
                _agent.Move(step);
            }
        }

        public void Face(float3 target, float dt)
        {
            var body = _agent.transform;
            Vector3 direction = (Vector3)target - body.position;
            direction.y = 0;
            if (direction.sqrMagnitude > 0.0001f)
            {
                body.rotation = Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(direction), 180 * dt);
            }
        }

        public void Stop()
        {
            if (Ready)
            {
                _agent.autoTraverseOffMeshLink = false;
                _agent.speed = Speed;
                _agent.isStopped = true;
                // AI: ResetPath completes an active link. Return to its entrance first.
                if (_agent.isOnOffMeshLink && !GroundNavigationSurface.IsCrossing(_agent) && !_agent.Warp(_agent.currentOffMeshLinkData.startPos))
                {
                    return;
                }
                _agent.ResetPath();
            }
        }
    }
}
