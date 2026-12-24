#nullable enable

using UnityEngine;

public class NPCFollowState : NPCTrackingState
{
    public NPCFollowState(BaseNPC baseNpc)
        : base(baseNpc)
    {
        if (this.NPC is not FriendlyNPC)
        {
            throw new System.Exception("NPC is not a FriendlyNPC. Cannot enter NPCFollowState state.");
        }

        if (this.NPC.Target == null)
        {
            throw new System.Exception("Target is null. Cannot enter follow state.");
        }
    }

    public override void Enter()
    {
    }

    protected override NPCStateReturnValue? UpdateOnGround()
    {
        var npc = NPC!;
        var target = npc.Target;
        if (!target)
        {
            npc.Movement?.StandStill();
            return null;
        }

        float distance = Vector3.Distance(npc.transform.position, target.position);
        if (distance <= npc.stopDistance || distance >= npc.DetectionDistance)
        {
            npc.Movement!.StandStill(target);
        }
        else
        {
            npc.Movement!.MoveTo(target.position);
        }
        return null;
    }

    public override void Exit()
    {
        NPC?.Movement?.Stop();
    }
}
