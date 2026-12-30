// AI: Offer conversation through the shared NPC interaction menu.
#nullable enable

using UnityEngine;

/// <summary>
/// This class is attached to root NPC objects
/// </summary>
public class InteractableEnemyNPC : EnemyNPC, IInteractable
{
    public string HoverText
    {
        get
        {
            if (!this.IsAlive) return $"{this.name} is dead";
            return $"Press [Q] to interact with the enemy named {this.name}";
        }
    }
    
    [SerializeField]
    Conversationer _conversationer = null!;
    public Conversationer Conversationer
    {
        get => _conversationer;
        set => _conversationer = value;
    }

    protected override void Start()
    {
        base.Start();
        Interactions.Add(new InteractionData { key = "converse", description = "Converse" });
    }

    [ItemAction("converse", ItemAction.Flags.SkipStateChange | ItemAction.Flags.SkipCrossHairReset)]
    protected virtual void OnConverse()
    {
        if (_conversationer == null) return;
        var conversation = _conversationer.GetConversation();
        if (conversation == null) return;
        ConversationManager.Instance.StartConversation(this, conversation);
    }
}