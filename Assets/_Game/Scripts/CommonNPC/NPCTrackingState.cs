// AI: Track an NPC objective and restore the route and remaining path refresh delay.
#nullable enable
using SaintAveline.Persistence;
using UnityEngine;

public abstract class NPCTrackingState : NPCState
{
    private readonly Transform _target;
    protected readonly float _detectionRange;

    protected NPCTrackingState(BaseNPC npc) : this(npc, npc.Target)
    {
    }

    protected NPCTrackingState(BaseNPC npc, Transform target) : base(npc)
    {
        _target = target;
        _detectionRange = npc.DetectionDistance;
    }

    public override void Enter()
    {
        NPC!.Target = _target;
    }

    public override Transform? FollowTarget => NPC?.Target;

    public sealed override NPCStateReturnValue? Update()
    {
        // AI: Keep the objective while traversal controls the route beyond normal detection range.
        if (NPC!.IsTraversing)
        {
            _destination = null;
            _nextRefresh = 0f;
            return null;
        }
        return UpdateOnGround();
    }

    private float _nextRefresh;
    private Vector3? _destination;

    internal NPCBehavior CaptureTracking(string key, NPCRelationships actors)
    {
        return new NPCBehavior
        {
            Kind = key,
            Target = actors.Identify(_target),
            RefreshIn = NPCBehavior.Remaining(_nextRefresh),
            HasDestination = _destination.HasValue,
            Point = _destination.GetValueOrDefault()
        };
    }

    internal void RestoreTracking(NPCBehavior frame)
    {
        _nextRefresh = Time.time + frame.RefreshIn;
        _destination = frame.HasDestination ? frame.Point : null;
    }

    internal override void Resume()
    {
        NPC!.Target = _target;
        if (_destination.HasValue)
        {
            NPC!.Movement?.MoveTo(_destination.Value);
        }
    }

    public override void Exit()
    {
        _destination = null;
    }

    protected void RefreshDestination(Vector3 destination)
    {
        if (_destination == destination || Time.time < _nextRefresh)
        {
            return;
        }
        NPC!.Movement!.MoveTo(destination);
        _destination = destination;
        _nextRefresh = Time.time + 1f;
    }

    protected abstract NPCStateReturnValue? UpdateOnGround();
}
