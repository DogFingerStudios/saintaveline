// AI: Expose cargo access and helm interaction at the boat pilot station.
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(10)]
public class BoatPilotStation : MonoBehaviour, IInteractable, IVehicleAccess
{
    [SerializeField] private BoatDriver _boat = null;

    public PoweredVehicle Vehicle => _boat;
    string IInteractable.HoverText => !_boat || !_boat.IsAlive ? "Boat disabled" : "Press [Q] to start driving the boat";
    List<InteractionData> IInteractable.Interactions { get; } = new();

    void IInteractable.OnFocus()
    {
    }

    void IInteractable.OnDefocus()
    {
    }

    void IInteractable.Interact(GameEntity interactor)
    {
        if (!_boat || !_boat.IsAlive || !_boat.isActiveAndEnabled || _boat.IsCoolingDown() || _boat.IsPiloting())
        {
            return;
        }

        // AI: PlayerInteractor already checked reach and line of sight from both perspectives.
        var input = PlayerInteractor.Instance;
        if (!input || input.ActiveControl != null || input.FocusedObject != gameObject)
        {
            return;
        }

        var player = input.Player;
        if (player.EquippedItem != null)
        {
            BottomTypewriter.Instance.EnqueueError("You must unequip your item before piloting the boat.");
            return;
        }

        _boat.BeginPiloting(player.transform);
    }
}
