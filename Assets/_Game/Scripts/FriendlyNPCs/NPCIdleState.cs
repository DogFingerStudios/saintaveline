// AI: Keep a friendly NPC stationary until a new command arrives.
#nullable enable
using SaintAveline.Persistence;

// The NPCIdleState never leaves here "voluntarily". The only time and NPC will leave
// from this state is when it is told to by the player or it dies.
public class NPCIdleState : NPCState
{
    internal const string Key = "FriendlyIdle";

    internal override NPCBehavior Capture(NPCRelationships actors) => new() { Kind = Key };

    public NPCIdleState(BaseNPC baseNpc) : base(baseNpc)
    {
        if (baseNpc is not FriendlyNPC)
        {
            throw new System.Exception("BaseNPC is not a FriendlyNPC. Cannot enter idle state.");
        }
    }

    public override void Enter()
    {
        NPC!.Movement?.StandStill(NPC.Target);
    }

    public override NPCStateReturnValue? Update()
    {
        NPC!.Movement?.StandStill(NPC.Target);
        return null;
    }

    public override void Exit()
    {
        NPC?.Movement?.Stop();
    }
}
