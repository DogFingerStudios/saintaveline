// AI: Keep each character’s personality, current mental state and relationships together.
using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class EntityProfile
{
    [SerializeField]
    private PersonalityProfile _personality = new();
    public PersonalityProfile Personality
    {
        get => _personality;
        set => _personality = value;
    }
    
    [SerializeField]
    private MentalState _mentalState = new();
    public MentalState MentalState
    {
        get => _mentalState;
        set => _mentalState = value;
    }

    private Dictionary<GameObject, RelationshipTraits> _relationships = new();
    public Dictionary<GameObject, RelationshipTraits> Relationships 
    {
        get => _relationships;
        set => _relationships = value;
    }
}