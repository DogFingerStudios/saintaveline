// AI: Resume the patrol waypoint and scan timer, including queued investigations.
#nullable enable
using SaintAveline.Persistence;

using UnityEngine;
using UnityEngine.AI;
using System.Linq;

[NPCStateTag(EnemyPatrolState.Key)]
public class EnemyPatrolState : NPCState
{
    internal const string Key = "EnemyPatrol";

    internal override NPCState? Pending => _nextState;

    internal override NPCBehavior Capture(NPCRelationships actors) => new()
    {
        Kind = Key,
        Waypoint = _currentIndex,
        ScanElapsed = _timer
    };

    internal EnemyPatrolState(EnemyNPC npc, NPCBehavior frame) : this(npc)
    {
        _currentIndex = frame.Waypoint;
        _timer = frame.ScanElapsed;
    }

    private NavMeshAgent _agent;
    private readonly EnemyNPC _enemyNPC;

    private readonly int _targetMask = LayerMask.GetMask("Player", "FriendlyNPC");
    private readonly int _obstacleMask = LayerMask.GetMask("Default");

    private int _currentIndex = 0;
    private float _timer = 0f;
    private readonly float _scanInterval = 0.5f;

    private EntityScanner _entityScanner;

    private NPCState? _nextState = null;

    public EnemyPatrolState(EnemyNPC enemyNPC) 
        : base(enemyNPC)
    {
        if (this.NPC == null)
        {
            throw new System.Exception("BaseNPC is not an EnemyNPC. Cannot enter patrol state.");
        }

        _enemyNPC = enemyNPC;
        _agent = this.NPC.GetComponent<NavMeshAgent>();

        _entityScanner = new EntityScanner
        {
            ViewDistance = _enemyNPC.DetectionDistance,
            ViewAngle = _enemyNPC.ViewAngle,
            SourceTransform = this.NPC.transform,
            EyeOffset = _enemyNPC.EyeOffset,
            TargetMask = _targetMask,
            ObstacleMask = _obstacleMask
        };
    }

    public override void Enter()
    {
        if (_currentIndex >= _enemyNPC.PatrolPoints.Length || !_enemyNPC.PatrolPoints[_currentIndex])
        {
            NPC!.setState(new EnemyIdleState(_enemyNPC));
            return;
        }
        _agent.isStopped = false;
        _agent.SetDestination(_enemyNPC.PatrolPoints[_currentIndex].position);
    }

    public override NPCStateReturnValue? Update()
    {
        if (_nextState != null)
        {
            // AI: Push once when the transition commits, even if several sounds arrived.
            NPC!.PushState(this);
            return new NPCStateReturnValue(
                NPCStateReturnValue.ActionType.ChangeState,
                _nextState
            );
        }

        if (!_agent.pathPending && _agent.remainingDistance < _enemyNPC.ArrivalThreshold)
        {
            _currentIndex = (_currentIndex + 1) % _enemyNPC.PatrolPoints.Length; 
            _agent.SetDestination(_enemyNPC.PatrolPoints[_currentIndex].position);
        }

        _timer += Time.deltaTime;
        if (this.NPC!.IsAggro && _timer >= _scanInterval)
        {
            var target = _entityScanner.doScan(1).FirstOrDefault();
            if (target != null)
            {
                var targetEntity = target.GetComponent<GameEntity>();
                if (targetEntity != null && targetEntity.IsAlive)
                {
                    this.NPC!.PushState(this);
                    return new NPCStateReturnValue(
                            NPCStateReturnValue.ActionType.ChangeState,
                            new EnemyPursueState(this.NPC, targetEntity));
                }
            }
            _timer = 0f;
        }

        return null;
    }

    public override void Exit()
    {
        _nextState = null;
    }

    public override void HandleSound(SoundStimulus stim)
    {
        base.HandleSound(stim);

        if (stim.PromptsInvestigation)
        {
            _nextState = new EnemyInvestigateState(_enemyNPC, stim.Position);
        }
    }
}
