using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// AI: Leave route selection to the agent and take over movement only on ladder links.
internal sealed class NPCLadderTraversal
{
    private readonly BaseNPC _npc;
    private readonly NavMeshAgent _agent;
    private readonly LadderClimber _motor;
    private readonly bool _automatic;
    private LadderNavigation _link;
    private LadderNavigation _follow;
    private NPCState _followingState;
    private bool _goingUp;
    private bool _routing;
    private Vector3 _entry;
    private bool _position;
    private bool _rotation;
    private bool _stopped;
    private ItemEntity _item;
    private LadderPose _pose;

    public bool Busy => !ReferenceEquals(_link, null);

    public NPCLadderTraversal(BaseNPC npc, NavMeshAgent agent)
    {
        _npc = npc;
        _agent = agent;
        _automatic = agent.autoTraverseOffMeshLink;
        _motor = new LadderClimber(agent.transform, agent.baseOffset);
        agent.autoTraverseOffMeshLink = false;
    }

    public void Disable()
    {
        Cancel();
        if (_agent)
        {
            _agent.autoTraverseOffMeshLink = _automatic;
        }
    }

    public bool Tick()
    {
        if (!_agent || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
        {
            Cancel();
            return false;
        }
        if (Busy)
        {
            if (!_link || !_link.isActiveAndEnabled || !_motor.Attached || !_agent.isOnOffMeshLink)
            {
                Cancel();
                return true;
            }
            _motor.Tick(_goingUp ? 1f : -1f, _link.Rail.Speed(true, _link.DebugFastClimb), Time.deltaTime);
            if (!_motor.Attached)
            {
                _agent.CompleteOffMeshLink();
                Restore();
            }
            return true;
        }
        if (!_agent.isOnOffMeshLink)
        {
            if (_agent.autoTraverseOffMeshLink)
            {
                _agent.autoTraverseOffMeshLink = false;
            }
            return FollowAcross();
        }
        var data = _agent.currentOffMeshLinkData;
        if (data.owner is not LadderNavigation link)
        {
            _agent.autoTraverseOffMeshLink = _automatic;
            return false;
        }
        // AI: Scaled agents can stop short of the exact endpoint. Align from their actual position.
        _goingUp = _motor.Feet.y < (link.Lower.y + link.Upper.y) * 0.5f;
        _entry = _goingUp ? link.Lower : link.Upper;
        if (!link.isActiveAndEnabled || !link.Rail.isActiveAndEnabled)
        {
            _agent.Warp(_entry + Vector3.up * _agent.baseOffset);
            return true;
        }
        if (!_motor.TryMountAt(link.Rail, _entry))
        {
            return true;
        }
        _follow = null;
        _link = link;
        _position = _agent.updatePosition;
        _rotation = _agent.updateRotation;
        _stopped = _agent.isStopped;
        _agent.updatePosition = false;
        _agent.updateRotation = false;
        _agent.isStopped = true;
        _item = _npc.EquippedItem;
        _npc.StowEquippedItem();
        return true;
    }

    private bool FollowAcross()
    {
        // AI: Remember a witnessed climb beyond detection range. Wait to see which end the target exits.
        var state = _npc.StateMachine.CurrentState;
        var target = _npc.Target;
        if (state is not (NPCFollowState or NPCFollowIdleState or EnemyPursueState or EnemyFollowState) ||
            !target || !target.TryGetComponent<FPSMovement>(out var movement))
        {
            _follow = null;
            return false;
        }
        if (_followingState != state)
        {
            _follow = null;
        }
        var climber = movement.Climber;
        if (!_follow && climber != null && climber.Attached &&
            Vector3.Distance(target.position, _npc.transform.position) <= _npc.DetectionDistance &&
            climber.Rail.TryGetComponent<LadderNavigation>(out var rail) && rail.isActiveAndEnabled)
        {
            _followingState = state;
            _follow = rail;
            _goingUp = _motor.Feet.y < rail.Lower.y + rail.Rail.Height * 0.5f;
            _routing = false;
            _agent.ResetPath();
        }
        if (!_follow || !_follow.isActiveAndEnabled)
        {
            _follow = null;
            return false;
        }
        if (_routing)
        {
            if (_agent.pathPending || (_agent.hasPath && _agent.pathStatus == NavMeshPathStatus.PathComplete))
            {
                return true;
            }
        }
        else if (climber != null && climber.Attached && climber.Rail == _follow.Rail)
        {
            return true;
        }
        else
        {
            Vector3 exit = _goingUp ? _follow.Upper : _follow.Lower;
            if (Vector3.Distance(target.position, exit) < 3f)
            {
                _agent.isStopped = false;
                _agent.speed = _npc.moveSpeed;
                _routing = _agent.SetDestination(exit);
                return _routing;
            }
        }
        _follow = null;
        return false;
    }

    public void ApplyPose()
    {
        if (!_motor.Attached)
        {
            return;
        }
        var animator = _npc.Animator;
        if (!animator || !animator.isHuman || !animator.isInitialized || !animator.runtimeAnimatorController)
        {
            return;
        }
        if (_pose == null)
        {
            if (!animator.GetBoneTransform(HumanBodyBones.LeftIndexProximal) ||
                !animator.GetBoneTransform(HumanBodyBones.LeftLittleProximal) ||
                !animator.GetBoneTransform(HumanBodyBones.RightIndexProximal) ||
                !animator.GetBoneTransform(HumanBodyBones.RightLittleProximal))
            {
                return;
            }
            _pose = new LadderPose(animator, _npc.transform);
        }
        _pose.Apply(_motor, 0f, 0f);
    }

    public void Cancel()
    {
        _follow = null;
        if (!Busy)
        {
            return;
        }
        _motor.Release();
        if (_npc.IsAlive && _agent)
        {
            _npc.transform.position = _entry + Vector3.up * _agent.baseOffset;
            if (_agent.isActiveAndEnabled && _agent.isOnNavMesh)
            {
                _agent.Warp(_npc.transform.position);
            }
            Restore();
        }
        _link = null;
    }

    private void Restore()
    {
        _link = null;
        _agent.updatePosition = _position;
        _agent.updateRotation = _rotation;
        if (_agent.isActiveAndEnabled && _agent.isOnNavMesh)
        {
            _agent.isStopped = _stopped;
        }
        if (_item && !_npc.EquippedItem && _npc.Inventory.Contains(_item))
        {
            _npc.SetEquippedItem(_item);
        }
        _item = null;
    }
}
