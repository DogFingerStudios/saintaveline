#nullable enable
using UnityEngine;

public abstract class NPCTrackingState : NPCState
{
    protected NPCTrackingState(BaseNPC npc) : base(npc)
    {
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
