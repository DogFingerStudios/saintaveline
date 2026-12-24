using UnityEngine;

public sealed class NPCStationaryState : NPCMovementState
{
    private readonly NPCWalkingState _walking;
    private Transform _faceTarget;

    internal NPCStationaryState(NPCWalkingState walking) : base(walking.NPC, walking.Agent)
    {
        _walking = walking;
    }

    public override bool IsTraversing => false;

    public override void Enter()
    {
        _walking.Stop();
    }

    public override void StandStill(Transform faceTarget = null)
    {
        _faceTarget = faceTarget;
    }

    public override void MoveTo(Vector3 destination)
    {
        NPC.ChangeMovementState(_walking);
        _walking.MoveTo(destination);
    }

    public override void Stop()
    {
        NPC.ChangeMovementState(_walking);
    }

    public override NPCStateReturnValue Update()
    {
        var traversal = _walking.CheckTraversal();
        if (traversal != null || !_faceTarget)
        {
            return traversal;
        }

        var body = NPC.transform;
        Vector3 direction = _faceTarget.position - body.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f)
        {
            body.rotation = Quaternion.RotateTowards(body.rotation,
                Quaternion.LookRotation(direction), NPC.rotationSpeed * Time.deltaTime);
        }
        return null;
    }

    public override void Exit()
    {
        _faceTarget = null;
    }
}
