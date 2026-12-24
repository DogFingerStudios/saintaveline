using UnityEngine;
using UnityEngine.AI;

public sealed class NPCWalkingState : NPCMovementState
{
    private readonly bool _automatic;
    private readonly NPCStationaryState _stationary;

    public NPCWalkingState(BaseNPC npc, NavMeshAgent agent) : base(npc, agent)
    {
        _automatic = agent.autoTraverseOffMeshLink;
        _stationary = new NPCStationaryState(this);
    }

    internal NavMeshAgent Agent => _agent;
    public override bool IsTraversing => false;

    public override void Enter()
    {
        _agent.autoTraverseOffMeshLink = false;
    }

    public override void Exit()
    {
        // AI: Keep automatic link traversal disabled across movement state transitions.
    }

    internal void RestoreNavigation()
    {
        if (_agent)
        {
            _agent.autoTraverseOffMeshLink = _automatic;
        }
    }

    public override void MoveTo(Vector3 destination)
    {
        _agent.speed = NPC.moveSpeed;
        _agent.angularSpeed = NPC.rotationSpeed;
        _agent.isStopped = false;
        _agent.SetDestination(destination);
    }

    public override void StandStill(Transform faceTarget = null)
    {
        _stationary.StandStill(faceTarget);
        NPC.ChangeMovementState(_stationary);
    }

    public override void Stop()
    {
        if (_agent && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
        {
            _agent.isStopped = true;
            _agent.ResetPath();
        }
    }

    public override NPCStateReturnValue Update()
    {
        return CheckTraversal();
    }

    internal NPCStateReturnValue CheckTraversal()
    {
        if (!_agent || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
        {
            return null;
        }

        var target = NPC.StateMachine.CurrentState?.FollowTarget;
        if (target && (target.position - NPC.transform.position).sqrMagnitude > NPC.DetectionDistance * NPC.DetectionDistance)
        {
            target = null;
        }

        INPCTraversalLink link;
        if (_agent.isOnOffMeshLink)
        {
            link = _agent.currentOffMeshLinkData.owner as INPCTraversalLink;
            if (link == null)
            {
                _agent.autoTraverseOffMeshLink = _automatic;
                return null;
            }
        }
        else
        {
            _agent.autoTraverseOffMeshLink = false;
            if (!target || !target.TryGetComponent<ITraversalLeader>(out var leader))
            {
                return null;
            }
            link = leader.CurrentLink;
            if (link == null)
            {
                return null;
            }
        }

        return new NPCStateReturnValue(NPCStateReturnValue.ActionType.ChangeState, link.CreateTraversal(this, target));
    }
}
