using UnityEngine;
using UnityEngine.AI;

public interface INPCTraversalLink
{
    NPCMovementState CreateTraversal(NPCWalkingState walking, Transform target);
}

public interface ITraversalLeader
{
    INPCTraversalLink CurrentLink { get; }
}

public abstract class NPCMovementState : NPCState
{
    protected readonly NavMeshAgent _agent;

    protected NPCMovementState(BaseNPC npc, NavMeshAgent agent) : base(npc)
    {
        _agent = agent;
    }

    public abstract bool IsTraversing { get; }
    public abstract void MoveTo(Vector3 destination);
    public abstract void Stop();

    public virtual void StandStill(Transform faceTarget = null)
    {
        // AI: Traversal must reach a safe landing before the NPC can stand still.
        Stop();
    }

    public virtual void ApplyPose()
    {
    }
}
