// AI: NavMeshRoute validates walking paths and tracks progress without moving the animal through gaps.
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.AI;

namespace SaintAveline.Wildlife
{
    internal sealed class NavMeshRoute : IGroundRoute
    {
        private readonly NavMeshAgent _agent;
        private readonly float _sampleDistance;
        private readonly NavMeshPath _path = new NavMeshPath();
        private Vector3 _target;
        private float _remaining;
        private float _stalled;

        public NavMeshRoute(NavMeshAgent agent, float sampleDistance)
        {
            _agent = agent;
            _sampleDistance = sampleDistance;
        }

        public float3 Position => _agent.transform.position;
        public quaternion Rotation => _agent.transform.rotation;
        public bool Ready => _agent && _agent.isActiveAndEnabled && _agent.isOnNavMesh;

        public bool TryStart(in WildlifeHabitat area)
        {
            var filter = new NavMeshQueryFilter
            {
                agentTypeID = _agent.agentTypeID,
                areaMask = _agent.areaMask
            };
            if (!NavMesh.SamplePosition(area.Center, out var hit, _sampleDistance, filter) ||
                !area.Contains(hit.position) || !_agent.CalculatePath(hit.position, _path) ||
                _path.status != NavMeshPathStatus.PathComplete)
            {
                return false;
            }

            // AI: Reject shortcuts over ladders and jump links. A complete path can still contain links.
            var corners = _path.corners;
            for (int i = 1; i < corners.Length; i++)
            {
                if (NavMesh.Raycast(corners[i - 1], corners[i], out _, filter))
                {
                    return false;
                }
            }
            if (!_agent.SetPath(_path))
            {
                return false;
            }
            _agent.isStopped = false;
            _target = hit.position;
            _remaining = float.PositiveInfinity;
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
            if (_agent.isOnOffMeshLink || _agent.isPathStale ||
                (!_agent.pathPending && (!_agent.hasPath || _agent.pathStatus != NavMeshPathStatus.PathComplete)))
            {
                return false;
            }
            if (_agent.remainingDistance < _remaining - 0.05f)
            {
                _remaining = _agent.remainingDistance;
                _stalled = 0;
            }
            _stalled += deltaTime;
            return _stalled < 5;
        }

        public void Stop()
        {
            if (Ready)
            {
                _agent.isStopped = true;
                // AI: ResetPath completes an active link. Return to its entrance first.
                if (_agent.isOnOffMeshLink && !_agent.Warp(_agent.currentOffMeshLinkData.startPos))
                {
                    return;
                }
                _agent.ResetPath();
            }
        }
    }
}
