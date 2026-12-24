#nullable enable
using System;
using UnityEngine;

[NPCStateTag("EnemyFollow")]
public class EnemyFollowState : NPCTrackingState
{
    private AudioClip? _getBackInsideSound;

    private readonly GameEntity _targetEntity;

    // TODO: this is a poor man's way to stop chasing, eventually we will want to be a 
    // little smarter -- for example, if the NPC cannot "see" the Target, then the NPC could
    // go to the last position it saw the Target, and if the Target is not in range or
    // not visible, then the NPC could return to previous state
    private float _detectionRange;

    /// <summary>
    ///  how long we've been following the target
    /// </summary>
    private float _followStopTime = 0f;
    private readonly float FollowTimeout = 30f; // how long to follow before attacking

    /// <param name="npc">The NPC to which this state is attached.</param>
    /// <param name="target">The Target Transform that the NPC will pursue.</param>
    public EnemyFollowState(BaseNPC npc, GameEntity target)
        : base(npc)
    {
        // TODO: CHANGE ME!!
        this.NPC!.Target = target.transform;

        if (this.NPC is not EnemyNPC)
        {
            throw new System.Exception("BaseNPC is not an EnemyNPC. Cannot enter pursue state.");
        }

        _targetEntity = this.NPC!.Target!.GetComponent<GameEntity>();
        _getBackInsideSound = Resources.Load<AudioClip>("Sounds/GetBackInside");
    }

    public override void Enter()
    {
        if (NPC!.Movement == null)
        {
            throw new System.Exception("NavMeshAgent component is missing on the NPC.");
        }

        _detectionRange = this.NPC.DetectionDistance;
        _followStopTime = Time.time + FollowTimeout;

        this.NPC!.Group.TakeAction(new GroupAction { ID = "getbackinside", 
            Action = () => this.NPC!.AudioSource.PlayOneShot(_getBackInsideSound), Cooldown = 5, Initiator = this.NPC! });
    }

    public override void Exit()
    {
        // nothing to do
    }

    protected override NPCStateReturnValue? UpdateOnGround()
    {
        if (!_targetEntity!.IsAlive)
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
