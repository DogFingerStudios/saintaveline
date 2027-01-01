// AI: Track a character's life and health, optionally using its authored biography.
using UnityEngine;

public sealed class CharacterMapMarker : EntityMapMarker<CharacterEntity>
{
    [SerializeField] private bool _useCharacterDetails;
    protected override MarkerCategory DefaultCategory => MarkerCategory.Companion;

    protected override void OnEnable()
    {
        base.OnEnable();
        if (_useCharacterDetails && Entity)
        {
            SetDetails(Entity.Name, Entity.Description);
        }
    }
}
