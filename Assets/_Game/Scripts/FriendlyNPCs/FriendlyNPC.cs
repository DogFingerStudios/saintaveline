// AI: Provide friendly NPC commands and inventory access through the shared NPC menu.
#nullable enable

using System;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public abstract class FriendlyNPC : BaseNPC, IInteractable
{
    // TODO: these three fields should be refactored out of here
    [SerializeField] private GameObject _mapLabelDialogPrefab = null!;
    [SerializeField] private Canvas _uiCanvas = null!;
    private PlayerEntity _playerStats = null!;

    protected override void Start()
    {
        base.Start();

        _playerStats = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerEntity>();
        if (_playerStats == null)
        {
            throw new Exception("PlayerEntity component not found on Player");
        }

        RelationshipWith(_playerStats);
        Interactions.Add(new InteractionData { key = "stay", description = "Stay" });
        Interactions.Add(new InteractionData { key = "follow", description = "Follow" });
        Interactions.Add(new InteractionData { key = "goto", description = "Go To", IsAvailable = () => _playerStats.LabeledPoints.Count > 0 });
        Interactions.Add(new InteractionData { key = "view_inventory", description = "View Inventory" });
    }

#region Interactable Interface Implementation
    public string HoverText 
    {
        get
        {
            if (!this.IsAlive) return $"{this.name} is dead";
            return $"Press [Q] to interact with {this.name}";
        }
    }

#endregion

    protected virtual RelationshipTraits CreatePlayerRelationship() => new();

    public RelationshipTraits RelationshipWith(PlayerEntity player)
    {
        var relationships = Profile.Relationships;
        if (!relationships.TryGetValue(player.gameObject, out var traits))
        {
            traits = CreatePlayerRelationship();
            relationships.Add(player.gameObject, traits);
        }
        return traits;
    }

    [ItemAction("stay")]
    protected virtual void onStay()
    {
        this.setState(new NPCIdleState(this));
    }

    [ItemAction("follow")]
    protected virtual void onFollow()
    {
        this.Panic();

        var entityTraits = this.Profile.Personality;
        var relationshipTraits = RelationshipWith(_playerStats);
        if (DecisionProfile.Evaluate(1, 1, entityTraits, relationshipTraits) == DecisionResult.Obey)
        {
            this.setState(new NPCFollowState(this));
        }
        else
        {
            this.setState(new NPCIdleState(this));
        }
    }

    [ItemAction("goto")]
    protected virtual void onGoTo()
    {
        InteractionManager.Instance.OnLateInteractionAction += ResetCursor;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        var dlgInstance = Instantiate(_mapLabelDialogPrefab, _uiCanvas.transform, worldPositionStays: false);
        Button confirmBtn = dlgInstance.transform.Find("ButtonContainer/ConfirmButton").GetComponent<Button>();
        confirmBtn.onClick.AddListener(() =>
        {
            var labelDropdown = dlgInstance.transform.Find("LabelDropdown").GetComponent<TMP_Dropdown>();
            if (labelDropdown.value == 0) return;

            string labelName = labelDropdown.options[labelDropdown.value].text;
            var destination = _playerStats.LabeledPoints[labelName];
            this.setState(new NPCGoToState(this, destination));

            Destroy(dlgInstance);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        });

        Button cancelBtn = dlgInstance.transform.Find("ButtonContainer/CancelButton").GetComponent<Button>();
        cancelBtn.onClick.AddListener(() =>
        {
            Destroy(dlgInstance);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        });

        var labelDropdown = dlgInstance.transform.Find("LabelDropdown").GetComponent<TMP_Dropdown>();
        labelDropdown.ClearOptions();
        var options = new List<string>(_playerStats.LabeledPoints.Keys);
        options.Insert(0, "Select a label");
        labelDropdown.AddOptions(options);
    }

    [ItemAction("view_inventory")]
    protected virtual void onViewInventory()
    {
        // AI: Capture the restored gameplay cursor and crosshair after the interaction menu closes.
        InteractionManager.Instance.OnLateInteractionAction += OpenInventory;
    }

    private void OpenInventory()
    {
        InteractionManager.Instance.OnLateInteractionAction -= OpenInventory;
        InventoryUI.Instance.ShowInventory(this);
    }

    private void ResetCursor()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        InteractionManager.Instance.OnLateInteractionAction -= ResetCursor;
    }
}

