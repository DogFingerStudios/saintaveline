// AI: Open the parent storage from its interaction collider and advertise it for nearby transfers.
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class InventoryAccessPoint : MonoBehaviour, IInteractable
{
    private IStorageContainer _owner;
    private BoxCollider _area;

    public Vector3 Position => transform.TransformPoint(Area.center);
    public bool Available => this && isActiveAndEnabled && Area.enabled;
    private BoxCollider Area => _area ? _area : _area = GetComponent<BoxCollider>();
    public List<InteractionData> Interactions { get; } = new();
    public string HoverText => Available && _owner?.IsAccessible == true
        ? $"Press [Q] to view inventory\nCargo {_owner.Slots.Occupied}/{_owner.Slots.Capacity}"
        : string.Empty;

    private void OnEnable()
    {
        _owner = GetComponentInParent<IStorageContainer>();
        if (_owner == null)
        {
            Debug.LogError("Inventory access requires a parent storage container.", this);
            return;
        }
        InventoryTransferService.Register(_owner);
    }

    private void OnDisable()
    {
        InventoryTransferService.Unregister(_owner);
        _owner = null;
    }

    public void Interact(GameEntity interactor = null)
    {
        var input = PlayerInteractor.Instance;
        if (!Available || _owner?.IsAccessible != true || !input || input.ActiveControl != null ||
            input.FocusedObject != gameObject || !InventoryTransferService.CanReach(input.Player, _owner))
        {
            return;
        }
        InventoryUI.Instance.ShowInventory(_owner);
    }

    public void OnFocus()
    {
    }

    public void OnDefocus()
    {
    }
}
