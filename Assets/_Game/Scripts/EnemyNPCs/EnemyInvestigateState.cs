// AI: Persist both legs of a sound investigation and its scan progress.
#nullable enable
using SaintAveline.Persistence;

using UnityEngine;
using UnityEngine.AI;
using System.Linq;

[NPCStateTag(EnemyInvestigateState.Key)]
public class EnemyInvestigateState : NPCState
{
    internal const string Key = "EnemyInvestigateState";

    internal override NPCBehavior Capture(NPCRelationships actors) => new()
    {
        Kind = Key,
        Origin = _originalPosition,
        Point = _investigationPoint,
        Returning = _returning,
        ScanElapsed = _timer
    };

    internal EnemyInvestigateState(EnemyNPC npc, NPCBehavior frame) : this(npc, frame.Point)
    {
        _originalPosition = frame.Origin;
        _returning = frame.Returning;
        _timer = frame.ScanElapsed;
    }

    private NavMeshAgent _agent;
    private readonly EnemyNPC _enemyNPC;
    private readonly Vector3 _investigationPoint;
    private readonly Vector3 _originalPosition;
    
    private EntityScanner _entityScanner;
    private float _timer = 0f;
    private readonly float _scanInterval = 0.5f;

    private readonly int _targetMask = LayerMask.GetMask("Player", "FriendlyNPC");
    private readonly int _obstacleMask = LayerMask.GetMask("Default");

    private bool _returning;

    public EnemyInvestigateState(EnemyNPC enemyNPC, Vector3 investigationPoint) 
        : base(enemyNPC)
    {
        if (this.NPC == null)
        {
            throw new System.ArgumentNullException(nameof(this.NPC));
        }

        _enemyNPC = enemyNPC;
        _agent = this.NPC!.GetComponent<NavMeshAgent>();

        _originalPosition = enemyNPC.transform.position;
        _investigationPoint = investigationPoint;

        _entityScanner = new EntityScanner
        {
            ViewDistance = _enemyNPC.DetectionDistance,
            ViewAngle = _enemyNPC.ViewAngle,
            SourceTransform = this.NPC!.transform,
            EyeOffset = _enemyNPC.EyeOffset,
            TargetMask = _targetMask,
            ObstacleMask = _obstacleMask
        };        
    }

    public override void Enter()
    {
        _agent.isStopped = false;
        _agent.SetDestination(_returning ? _originalPosition : _investigationPoint);
    }

    public override void Exit()
    {
        // nothing to do
    }

    public override NPCStateReturnValue? Update()
    {
        if (!_agent.pathPending && _agent.remainingDistance < _enemyNPC.ArrivalThreshold)
        {
            if (!_returning)
            {
                _returning = true;
                _agent.SetDestination(_originalPosition);
            }
            else
            {
                return new NPCStateReturnValue(
                    NPCStateReturnValue.ActionType.PopState
                );
            }
        }

        _timer += Time.deltaTime;
        if (_timer >= _scanInterval)
        {
            var target = _entityScanner.doScan(1).FirstOrDefault();
            if (target != null)
            {
                var targetHealth = target.GetComponent<CharacterEntity>();
                if (targetHealth != null && targetHealth.IsAlive)
                {
                    // this.NPC!.PushState(this);
                    return new NPCStateReturnValue(
                            NPCStateReturnValue.ActionType.ChangeState,
                            new EnemyPursueState(this.NPC!, targetHealth));
                }
            }
            _timer = 0f;
        }        

        return null;
    }
}
