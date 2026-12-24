using UnityEngine.AI;
using System.Linq;
using UnityEngine;

public sealed class NPCClimbLadderState : NPCMovementState
{
    private readonly NPCWalkingState _walking;
    private readonly LadderNavigation _link;
    private readonly LadderClimber _motor;
    private readonly LadderClimber _leader;
    private readonly bool _ascending;
    private readonly Vector3 _entry;
    private readonly Vector3 _exit;
    private bool _mounted;
    private bool _finished;
    private bool _cancelled;
    private bool _position;
    private bool _rotation;
    private bool _stopped;
    private ItemEntity _item;
    private LadderPose _pose;

    internal NPCClimbLadderState(NPCWalkingState walking, LadderNavigation link, LadderClimber leader)
        : base(walking.NPC, walking.Agent)
    {
        _walking = walking;
        _link = link;
        _leader = leader;
        _motor = new LadderClimber(_agent.transform, _agent.baseOffset);
        _ascending = _motor.Feet.y < (link.Lower.y + link.Upper.y) * 0.5f;
        _entry = _ascending ? link.Lower : link.Upper;
        _exit = _ascending ? link.Upper : link.Lower;
    }

    public override bool IsTraversing => true;

    public override void Enter()
    {
        _agent.autoTraverseOffMeshLink = false;
        _stopped = _agent.isStopped;
        if (!_agent.isOnOffMeshLink)
        {
            _agent.isStopped = false;
            _agent.speed = NPC.moveSpeed;
            _cancelled = !_agent.SetDestination(_exit);
        }
        else
        {
            TryMount();
        }
    }

    public override void MoveTo(Vector3 destination)
    {
        _cancelled = Vector3.Distance(destination, _entry) < Vector3.Distance(destination, _exit);
    }

    public override void Stop()
    {
        _cancelled = true;
    }

    private void TryMount()
    {
        if (!_motor.TryMountAt(_link.Rail, _entry, _leader))
        {
            return;
        }
        _mounted = true;
        _position = _agent.updatePosition;
        _rotation = _agent.updateRotation;
        _agent.updatePosition = false;
        _agent.updateRotation = false;
        _agent.isStopped = true;
        _item = NPC.EquippedItem;
        NPC.StowEquippedItem();
    }

    private NPCStateReturnValue Walk()
    {
        return new NPCStateReturnValue(NPCStateReturnValue.ActionType.ChangeState, _walking);
    }

    public override NPCStateReturnValue Update()
    {
        if (!_agent || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh ||
            !_link || !_link.isActiveAndEnabled || !_link.Rail.isActiveAndEnabled)
        {
            return Walk();
        }

        bool sharing = _leader != null && _leader.Rail == _link.Rail;
        if (_leader != null && !sharing)
        {
            // AI: A jump leaves the leader below the deck even if it started near the top.
            _cancelled |= _leader.ExitedAbove != _ascending;
        }
        if (!_mounted)
        {
            if (_cancelled)
            {
                return Walk();
            }
            if (_agent.isOnOffMeshLink)
            {
                if (_agent.currentOffMeshLinkData.owner != _link)
                {
                    return Walk();
                }
                TryMount();
            }
            else if (!_agent.pathPending && (!_agent.hasPath || _agent.pathStatus != NavMeshPathStatus.PathComplete))
            {
                return Walk();
            }
            return null;
        }
        if (!_motor.Attached || !_agent.isOnOffMeshLink)
        {
            return Walk();
        }

        float speed = _link.Rail.Speed(true, _link.DebugFastClimb);
        float input = _ascending != _cancelled ? 1f : -1f;
        if (sharing && !_cancelled)
        {
            float gap = _leader.ClearanceFromEntry - _motor.ClearanceFromEntry;
            float correction = gap - LadderClimber.FollowGap;
            if (correction < 0f)
            {
                input = -input;
            }
            speed = Mathf.Min(speed, Mathf.Abs(correction) / Mathf.Max(Time.deltaTime, 0.0001f));
        }
        _motor.Tick(input, speed, Time.deltaTime);
        if (_motor.Attached)
        {
            return null;
        }

        // AI: Completing a reversed link would teleport the NPC to the opposite landing.
        if (_motor.ExitedAbove == _ascending)
        {
            _agent.CompleteOffMeshLink();
            _finished = true;
        }
        return Walk();
    }

    public override void Exit()
    {
        if (_motor.Attached)
        {
            _motor.Release();
        }
        if (!_agent)
        {
            return;
        }
        if (NPC.IsAlive && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
        {
            if (!_finished && _agent.isOnOffMeshLink)
            {
                _agent.Warp(_entry + Vector3.up * _agent.baseOffset);
            }
            if (!_finished)
            {
                _agent.ResetPath();
            }
            _agent.isStopped = _stopped;
        }
        if (_mounted)
        {
            _agent.updatePosition = _position;
            _agent.updateRotation = _rotation;
            if (NPC.IsAlive && _item && !NPC.EquippedItem && NPC.Inventory.Contains(_item))
            {
                NPC.SetEquippedItem(_item);
            }
        }
    }

    public override void ApplyPose()
    {
        if (!_motor.Attached)
        {
            return;
        }
        var animator = NPC.Animator;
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
            _pose = new LadderPose(animator, NPC.transform);
        }
        _pose.Apply(_motor, 0f, 0f);
    }
}
