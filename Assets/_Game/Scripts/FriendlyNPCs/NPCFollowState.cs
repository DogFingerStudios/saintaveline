// AI: Track the commanded character and restore the target when this objective becomes active.
#nullable enable
using SaintAveline.Persistence;

using UnityEngine;

public class NPCFollowState : NPCTrackingState
{
    internal const string Key = "FriendlyFollow";

    internal override NPCBehavior Capture(NPCRelationships actors) => CaptureTracking(Key, actors);

    public NPCFollowState(BaseNPC baseNpc) : this(baseNpc, baseNpc.Target)
    {
    }

    internal NPCFollowState(BaseNPC baseNpc, Transform target) : base(baseNpc, target)
    {
        if (this.NPC is not FriendlyNPC)
        {
            throw new System.Exception("NPC is not a FriendlyNPC. Cannot enter NPCFollowState state.");
        }

        if (!target)
        {
            throw new System.Exception("Target is null. Cannot enter follow state.");
        }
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
