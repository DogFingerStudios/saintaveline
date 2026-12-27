// AI: EnemyPatrolState handles nearby gunshots and wildlife alarms during enemy behavior.
#nullable enable

using UnityEngine;
using UnityEngine.AI;
using System.Linq;

[NPCStateTag("EnemyPatrol")]
public class EnemyPatrolState : NPCState
{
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
        try
        {
            if (_enemyNPC.PatrolPoints.Length == 0)
            {
                throw new System.Exception("EnemyNPC has no patrol points assigned. Cannot enter patrol state.");
            }

            _agent.SetDestination(_enemyNPC.PatrolPoints[_currentIndex].position);
        }
        catch 
        {
            _nextState = new EnemyIdleState(_enemyNPC);
        }
    }

    public override NPCStateReturnValue? Update()
    {
        if (_nextState != null)
        {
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
            this.NPC!.PushState(this);
            _nextState = new EnemyInvestigateState(_enemyNPC, stim.Position);
        }
    }
}
