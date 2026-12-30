// AI: Resume tracking without replaying the warning or resetting the saved deadline.
#nullable enable
using SaintAveline.Persistence;
using System;
using UnityEngine;

[NPCStateTag(EnemyFollowState.Key)]
public class EnemyFollowState : NPCTrackingState
{
    internal const string Key = "EnemyFollow";
    internal const string Warning = "getbackinside";

    internal override NPCBehavior Capture(NPCRelationships actors)
    {
        var frame = CaptureTracking(Key, actors);
        frame.FollowFor = NPCBehavior.Remaining(_followStopTime);
        return frame;
    }

    internal EnemyFollowState(BaseNPC npc, GameEntity target, NPCBehavior frame) : this(npc, target)
    {
        RestoreTracking(frame);
        _followStopTime = Time.time + frame.FollowFor;
    }

    private AudioClip? _getBackInsideSound;

    private readonly GameEntity _targetEntity;



    /// <summary>
    ///  how long we've been following the target
    /// </summary>
    private float _followStopTime = 0f;
    private readonly float FollowTimeout = 30f; // how long to follow before attacking

    /// <param name="npc">The NPC to which this state is attached.</param>
    /// <param name="target">The Target Transform that the NPC will pursue.</param>
    public EnemyFollowState(BaseNPC npc, GameEntity target)
        : base(npc, target.transform)
    {
        if (this.NPC is not EnemyNPC)
        {
            throw new System.Exception("BaseNPC is not an EnemyNPC. Cannot enter pursue state.");
        }

        _targetEntity = target;
        _getBackInsideSound = Resources.Load<AudioClip>("Sounds/GetBackInside");
    }

    public override void Enter()
    {
        if (NPC!.Movement == null)
        {
            throw new System.Exception("NavMeshAgent component is missing on the NPC.");
        }

        base.Enter();
        _followStopTime = Time.time + FollowTimeout;

        this.NPC!.Group.TakeAction(new GroupAction { ID = Warning,
            Action = () => this.NPC!.AudioSource.PlayOneShot(_getBackInsideSound), Cooldown = 5, Initiator = this.NPC! });
    }

    protected override NPCStateReturnValue? UpdateOnGround()
    {
        if (!_targetEntity || !_targetEntity.IsAlive)
        {
            // Target is dead, go back to idle state
            NPC!.Movement!.Stop();

            return new NPCStateReturnValue(
                NPCStateReturnValue.ActionType.PopState);
        }

        if (Time.time >= _followStopTime)
        {
            return new NPCStateReturnValue(
                NPCStateReturnValue.ActionType.ChangeState,
                    new EnemyPursueState(this.NPC!, _targetEntity));
        }

        float distance = Vector3.Distance(this.NPC!.transform.position, this.NPC.Target.position);
        if (distance <= _detectionRange)
        {
            RefreshDestination(this.NPC.Target.position);
        }
        else
        {
            // the target is out of range
            NPC!.Movement!.Stop();

            // Target is out of range, go back to idle state which we pushed earlier
            return new NPCStateReturnValue(
                NPCStateReturnValue.ActionType.PopState);
        }

        return null;
    }
}
