// AI: Supply the son's initial player relationship and default to idle only without saved behavior.
using UnityEngine;

public class SonNPC : FriendlyNPC
{
    protected override string InteractionName => "Son";

    protected override RelationshipTraits CreatePlayerRelationship() => new()
    {
        TrustToward = 0.99f,
        Affection = 0.87f,
        FearOf = 0.25f
    };

    protected override void Start()
    {
        base.Start();
        if (stateMachine.CurrentState == null)
        {
            stateMachine.SetState(new NPCIdleState(this));
        }
    }

    private void onGunFired()
    {
        this.Profile.MentalState.Comfort -= (this.Profile.MentalState.Comfort * 0.1f);
        this.Profile.MentalState.Comfort = Mathf.Clamp(this.Profile.MentalState.Comfort, -1f, 1f);
    }
}
