using System.Collections.Generic;
using UnityEngine;

public sealed class OfficeDoorHandle : MonoBehaviour, IInteractable
{
    private DoorMech _hinge;

    private void Awake()
    {
        _hinge = GetComponentInParent<DoorMech>();
    }

    public string HoverText => _hinge.HoverText;
    public List<InteractionData> Interactions => _hinge.Interactions;

    public void OnFocus()
    {
        _hinge.OnFocus();
    }

    public void OnDefocus()
    {
        _hinge.OnDefocus();
    }

    public void Interact(GameEntity interactor = null)
    {
        _hinge.Interact(interactor);
    }
}
