#nullable enable

using UnityEngine;

[NPCStateTag("EnemyPursue")]
public class EnemyPursueState : NPCTrackingState
{
    private AudioClip? _warningSound;
    private AudioClip? _willFindYouSound;
    private float _nextFireTime = 0f;

    private readonly GameEntity _targetEntity;
    
    // TODO: this is a poor man's way to stop chasing, eventually we will want to be a 
    // little smarter -- for example, if the NPC cannot "see" the Target, then the NPC could
    // go to the last position it saw the Target, and if the Target is not in range or
    // not visible, then the NPC could return to previous state
    private float _detectionRange;

    /// <param name="npc">The NPC to which this state is attached.</param>
    /// <param name="target">The Target Transform that the NPC will pursue.</param>
    public EnemyPursueState(BaseNPC npc, GameEntity target)
        : base(npc)
    {
        // TODO: CHANGE ME!!
        this.NPC!.Target = target.transform;

        if (this.NPC is not EnemyNPC)
        {
            throw new System.Exception("BaseNPC is not an EnemyNPC. Cannot enter pursue state.");
        }

        _warningSound = Resources.Load<AudioClip>("Sounds/Freeze");
        _willFindYouSound = Resources.Load<AudioClip>("Sounds/IWillFindYou");

        _targetEntity = this.NPC!.Target!.GetComponent<GameEntity>();

    }

    public override void Enter()
    {
        if (NPC!.Movement == null)
        {
            throw new System.Exception("NavMeshAgent component is missing on the NPC.");
        }

        _detectionRange = this.NPC.DetectionDistance;
        this.NPC!.AudioSource.dopplerLevel = 0f;
        this.NPC!.AudioSource.spatialBlend = 1f;
        this.NPC!.AudioSource.PlayOneShot(_warningSound);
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
        
        float distance = Vector3.Distance(this.NPC!.transform.position, this.NPC.Target.position);
        if (distance < this.NPC!.stopDistance)
        {
            NPC!.Movement!.Stop();

            this.NPC.PushState(this);
            return new NPCStateReturnValue(
                NPCStateReturnValue.ActionType.ChangeState,
                new EnemyAttackState(this.NPC, _targetEntity));
        }

        if (distance <= _detectionRange)
        {
            RefreshDestination(this.NPC.Target.position);
        }
        else
        {
            this.NPC!.AudioSource.PlayOneShot(_willFindYouSound);
            NPC!.Movement!.Stop();

            // Target is out of range, go back to idle state which we pushed earlier
            return new NPCStateReturnValue(
                NPCStateReturnValue.ActionType.PopState);
        }

        if (Time.time >= _nextFireTime)
        {
            this.NPC!.EquippedItem?.Attack();

            // get a random time between 0.5 and 1.5 seconds
            float randomTime = UnityEngine.Random.Range(0.5f, 1.5f);
            _nextFireTime = Time.time + randomTime;
        }

        return null;
    }
}
