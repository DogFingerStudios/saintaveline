// AI: InventoryUI manages item selection, equipment and the return to gameplay.
#nullable enable

using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

using UnityEngine.UI;
using UnityEngine.EventSystems;

// This script is attached to the Inventory UI dialog prefab. 
public class InventoryUI : MonoBehaviour
{
    public static InventoryUI Instance { get; private set; } = null!;

    [SerializeField] private Button _equipButton = null!;
    [SerializeField] private Button _dropButton = null!;
    [SerializeField] private Button _useButton = null!;
    [SerializeField] private Button _transferButton = null!;
    [SerializeField] private TMP_Dropdown _transferDropdown = null!;
    [SerializeField] private Button _closeButton = null!;
    [SerializeField] private Sprite _keycapSprite = null!;
    [SerializeField] private Canvas _inventoryDlg = null!;
    [SerializeField] private Transform _contentPanel = null!;   // Reference to the Content object in ScrollView
    [SerializeField] private GameObject _itemPrefab = null!;    // Reference to the item UI template (e.g., Button)
    private ScrollRect _scroll = null!;
    private TMP_Text _title = null!;
    private readonly HashSet<GameObject> _selection = new HashSet<GameObject>();
    private GameObject? _anchor;
    private TMP_Text _counts = null!;
    private int _occupied;
    private static readonly Color _cream = new Color32(252, 232, 194, 255);
    private static readonly Color _amber = new Color32(231, 154, 35, 255);

    private List<GameObject> _itemObjects = new List<GameObject>(); // Track instantiated items

    // used to preserve the state of the crosshair, cursor lock mode,
    // and cursor visibility
    private UIManagerState? _inputState = null;

    public bool IsActive => _inventoryDlg.enabled;

    private CharacterEntity? _owner = null;

    private int _selectedCount => _selection.Count;
    private readonly List<CharacterEntity> _transferTargets = new List<CharacterEntity>();
    private float _maxTransferDistance = 7.5f;

    private void Awake()
    {
        using var startup = SaintAveline.Shared.StartupProfile.Measure("InventoryUI.Awake");
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        else
        {
            Instance = this;
        }

        _inventoryDlg.enabled = false;
        _scroll = _contentPanel.GetComponentInParent<ScrollRect>();
        var panel = _scroll.transform.parent;
        var shield = AddImage(_inventoryDlg.transform, "Modal input", Color.clear);
        shield.SetAsFirstSibling();
        shield.GetComponent<Image>().raycastTarget = true;
        var divider = AddImage(_scroll.viewport, "Shortcut divider", _ruleColor);
        divider.anchorMax = Vector2.up;
        divider.sizeDelta = new Vector2(2, 0);
        divider.anchoredPosition = new Vector2(70, 0);

        var title = Instantiate(_closeButton.GetComponentInChildren<TMP_Text>(), panel);
        title.rectTransform.anchorMin = title.rectTransform.anchorMax = title.rectTransform.pivot = Vector2.up;
        title.rectTransform.anchoredPosition = new Vector2(20, -8);
        title.rectTransform.sizeDelta = new Vector2(330, 80);
        title.alignment = TextAlignmentOptions.Left;
        title.enableAutoSizing = false;
        title.fontSize = 60;
        _title = title;
        _counts = Instantiate(title, panel);
        _counts.rectTransform.anchoredPosition = new Vector2(380, -8);
        _counts.alignment = TextAlignmentOptions.Right;
        _counts.fontSize = 31;
        StylePanel(panel);

        _equipButton.onClick.AddListener(() => OnEquipButtonClicked());
        _equipButton.interactable = false;

        _useButton.onClick.AddListener(() => OnUseButtonClicked());
        _useButton.interactable = false;

        _dropButton.onClick.AddListener(() => OnDropButtonClicked());
        _dropButton.interactable = false;

        _transferButton.onClick.AddListener(() => OnTransferButtonClicked());
        _transferButton.interactable = false;

        _closeButton.onClick.AddListener(() => CloseDialog());

        InputManager.Instance.RegisterInputHandler(InputState.InventoryDlg, this.ProcessInput);
    }

    private static readonly Color _ruleColor = new Color32(160, 141, 114, 255);

    private void StylePanel(Transform panel)
    {
        AddRule(panel, 0, 1, 0);
        AddRule(panel, 0, 0, 0);
        AddRule(panel, 20, 1, -91);
        AddRule(panel, 20, 0, 85);
        for (int side = 0; side <= 1; side++)
        {
            var edge = AddImage(panel, "Side border", _cream);
            edge.anchorMin = new Vector2(side, 0);
            edge.anchorMax = new Vector2(side, 1);
            edge.pivot = new Vector2(side, 0.5f);
            edge.sizeDelta = new Vector2(2, 0);
        }

        AddInset(_equipButton.image);
        AddInset(_useButton.image);
        AddInset(_dropButton.image);
        AddInset(_transferDropdown.image);
        AddInset(_transferButton.image);

        // AI: Keep the original button as one hit area for the key and the label.
        _closeButton.image.color = Color.clear;
        var close = _closeButton.GetComponentInChildren<TMP_Text>();
        close.rectTransform.offsetMin = new Vector2(76, 0);
        close.rectTransform.offsetMax = Vector2.zero;
        close.alignment = TextAlignmentOptions.Left;
        var key = AddImage(_closeButton.transform, "Escape key", _cream);
        key.anchorMin = key.anchorMax = key.pivot = new Vector2(0, 0.5f);
        key.sizeDelta = new Vector2(60, 40);
        var border = key.GetComponent<Image>();
        border.sprite = _keycapSprite;
        border.type = Image.Type.Sliced;
        AddInset(border);
        _closeButton.targetGraphic = border;
        var esc = Instantiate(close, key);
        esc.rectTransform.offsetMin = esc.rectTransform.offsetMax = Vector2.zero;
        esc.text = "ESC";
        esc.alignment = TextAlignmentOptions.Center;
        esc.fontSizeMax = 24;
        esc.raycastTarget = false;
    }

    private static void AddRule(Transform panel, float inset, float anchor, float offset)
    {
        var line = AddImage(panel, "Horizontal rule", _cream);
        line.anchorMin = new Vector2(0, anchor);
        line.anchorMax = new Vector2(1, anchor);
        line.pivot = new Vector2(0.5f, anchor);
        line.anchoredPosition = new Vector2(0, offset);
        line.sizeDelta = new Vector2(-2 * inset, 2);
    }

    private static void AddInset(Image border)
    {
        border.color = _cream;
        var face = AddImage(border.transform, "Inset", new Color32(20, 19, 18, 255));
        face.SetAsFirstSibling();
        face.sizeDelta = new Vector2(-4, -4);
        var fill = face.GetComponent<Image>();
        fill.sprite = border.sprite;
        fill.type = border.type;
        fill.pixelsPerUnitMultiplier = 1.4f;
    }

    private static RectTransform AddImage(Transform parent, string label, Color color)
    {
        var image = new GameObject(label, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.gameObject.layer = parent.gameObject.layer;
        image.color = color;
        image.raycastTarget = false;
        var rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;
        return rect;
    }

    private static bool ShiftHeld => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

    public void ProcessInput()
    {
        if (!IsActive)
        {
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CloseDialog();
            return;
        }

        if (_transferDropdown.IsExpanded)
        {
            return;
        }

        int step = Input.GetKeyDown(KeyCode.DownArrow) ? 1 : Input.GetKeyDown(KeyCode.UpArrow) ? -1 : 0;
        if (step != 0)
        {
            int index = _itemObjects.IndexOf(EventSystem.current.currentSelectedGameObject);
            if (ShiftHeld && _anchor == null && index >= 0)
            {
                _anchor = _itemObjects[index];
            }
            FocusRow(index < 0 ? (step > 0 ? 0 : _itemObjects.Count - 1) : index + step, step);
            var focused = EventSystem.current.currentSelectedGameObject;
            if (ShiftHeld && focused != null && _itemObjects.IndexOf(focused) != index)
            {
                SelectRow(focused);
            }
        }
    }

    private void FocusRow(int index, int step)
    {
        for (int i = index; i >= 0 && i < _itemObjects.Count; i += step)
        {
            var row = _itemObjects[i];
            if (!row.GetComponent<Button>().enabled)
            {
                continue;
            }

            EventSystem.current.SetSelectedGameObject(row);
            var rect = (RectTransform)row.transform;
            var view = _scroll.viewport;
            float top = view.InverseTransformPoint(rect.TransformPoint(rect.rect.center)).y + rect.rect.height / 2;
            float offset = top > view.rect.yMax ? view.rect.yMax - top : Mathf.Max(0, view.rect.yMin - top + rect.rect.height);
            _scroll.StopMovement();
            _scroll.content.anchoredPosition += Vector2.up * offset;
            return;
        }
    }

    private void SelectRow(GameObject row)
    {
        // AI: Unity maps Space to Submit, which also invokes the focused row's click handler.
        if (Input.GetKeyDown(KeyCode.Space))
        {
            return;
        }

        bool shift = ShiftHeld;
        bool additive = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
            Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand);

        if (shift && _anchor != null)
        {
            int start = _anchor.transform.GetSiblingIndex();
            int end = row.transform.GetSiblingIndex();
            if (!additive)
            {
                _selection.Clear();
            }
            for (int i = Mathf.Min(start, end); i <= Mathf.Max(start, end); i++)
            {
                if (_itemObjects[i].GetComponent<InventoryItemHelper>().ItemEntity != null)
                {
                    _selection.Add(_itemObjects[i]);
                }
            }
        }
        else
        {
            _anchor = row;
            if (!_selection.Remove(row))
            {
                if (!additive)
                {
                    _selection.Clear();
                }
                _selection.Add(row);
            }
        }

        foreach (var entry in _itemObjects)
        {
            var helper = entry.GetComponent<InventoryItemHelper>();
            if (helper.ItemEntity != null)
            {
                bool selected = _selection.Contains(entry);
                entry.GetComponent<Image>().color = selected ? _amber : _itemPrefab.GetComponent<Image>().color;
                helper.ItemName.color = helper.ShortcutText.color = selected ? Color.black : _cream;
            }
        }
        SetButtonsState();
    }

    public void ShowInventory(CharacterEntity entity)
    {
        InputManager.Instance.SetInputState(InputState.InventoryDlg);
        _title.fontSize = entity is PlayerEntity ? 60 : 46;
        _title.text = entity is PlayerEntity ? "Inventory" : $"{entity.name}'s Inventory";
        _title.fontSizeMax = entity is PlayerEntity ? 60 : 46;
        _title.fontSizeMin = 16;
        _title.enableAutoSizing = true;
        _title.textWrappingMode = TextWrappingModes.Normal;
        _inputState = UIManager.Instance.SetState(false, CursorLockMode.None, true);

        _contentPanel.DetachChildren();
        foreach (GameObject item in _itemObjects)
        {
            Destroy(item);
        }
        _itemObjects.Clear();

        _owner = entity;

        _transferTargets.Clear();
        _transferDropdown.ClearOptions();
        var player = GameObject.FindGameObjectWithTag("Player");
        foreach (var obj in GameObject.FindGameObjectsWithTag("FriendlyNPC").Append(player))
        {
            if (obj != null && obj.TryGetComponent<CharacterEntity>(out var target) && target != entity &&
                Vector3.Distance(entity.transform.position, target.transform.position) <= _maxTransferDistance)
            {
                _transferTargets.Add(target);
            }
        }
        _transferDropdown.AddOptions(_transferTargets.Count == 0
            ? new List<string> { "Nobody nearby" }
            : _transferTargets.Select(target => target.gameObject == player ? "Player" : target.name).ToList());
        _transferDropdown.interactable = _transferTargets.Count > 0;

        _selection.Clear();
        _anchor = null;
        _occupied = 0;
        foreach (var item in entity.Inventory)
        {
            var row = Instantiate(_itemPrefab, _contentPanel);
            _itemObjects.Add(row);
            var helper = row.GetComponent<InventoryItemHelper>();
            var rule = AddImage(row.transform, "Separator", _ruleColor);
            rule.anchorMax = Vector2.right;
            rule.pivot = new Vector2(0.5f, 0);
            rule.sizeDelta = new Vector2(0, 2);
            var button = row.GetComponent<Button>();
            helper.UpdateShortcut();
            bool filled = item != null && item.ItemData != null;
            button.enabled = filled;
            helper.Thumbnail!.enabled = filled && item!.ItemData!.Thumbnail != null;
            if (!filled)
            {
                helper.ItemName.text = "-";
                helper.ShortcutText.color = helper.ItemName.color = _cream * 0.75f;
                continue;
            }

            _occupied++;
            helper.ItemEntity = item;
            helper.Thumbnail.sprite = item!.ItemData!.Thumbnail;
            helper.ItemName.text = item.ItemData.ItemName + (item == entity.EquippedItem ? "   [Equipped]" : "");
            if (item is FlashlightEntity && !helper.Thumbnail.enabled)
            {
                // AI: Build a flashlight silhouette from the existing UI image without importing art.
                var icon = helper.Thumbnail.rectTransform;
                helper.Thumbnail.enabled = true;
                helper.Thumbnail.color = new Color32(156, 148, 129, 255);
                icon.sizeDelta = new Vector2(74, 18);
                var lens = Instantiate(helper.Thumbnail, icon);
                lens.rectTransform.anchorMin = lens.rectTransform.anchorMax = Vector2.one * 0.5f;
                lens.rectTransform.anchoredPosition = new Vector2(-44, 0);
                lens.rectTransform.sizeDelta = new Vector2(23, 34);
                var rim = Instantiate(lens, icon);
                rim.rectTransform.anchoredPosition = new Vector2(-57, 0);
                rim.rectTransform.sizeDelta = new Vector2(5, 38);
                rim.color = _cream;
            }

            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.Explicit;
            button.navigation = navigation;
            var colors = button.colors;
            colors.selectedColor = new Color(1.65f, 1.45f, 1.25f);
            button.colors = colors;
            button.onClick.AddListener(() => SelectRow(row));
        }

        SetButtonsState();
        _inventoryDlg.enabled = true;
        _scroll.StopMovement();
        _scroll.content.anchoredPosition = Vector2.zero;
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_scroll.transform);
        EventSystem.current.SetSelectedGameObject(null);
        FocusRow(0, 1);
    }

    public void SwapSlots(InventoryItemHelper source, InventoryItemHelper target)
    {
        if (!IsActive || _owner == null)
        {
            return;
        }

        int from = source.transform.GetSiblingIndex();
        int to = target.transform.GetSiblingIndex();
        _owner.SwapInventorySlots(from, to);
        source.transform.SetSiblingIndex(to);
        target.transform.SetSiblingIndex(from);
        _itemObjects[from] = target.gameObject;
        _itemObjects[to] = source.gameObject;
        source.UpdateShortcut();
        target.UpdateShortcut();
    }

    private IEnumerable<ItemEntity> SelectedItems()
    {
        foreach (var row in _itemObjects)
        {
            var helper = row.GetComponent<InventoryItemHelper>();
            if (helper.ItemEntity != null && _selection.Contains(row))
            {
                yield return helper.ItemEntity;
            }
        }
    }

    private int SlotOf(ItemEntity item)
    {
        return _itemObjects.FindIndex(row => row.GetComponent<InventoryItemHelper>().ItemEntity == item);
    }

    private void OnEquipButtonClicked()
    {
        if (_owner == null || _selectedCount != 1)
        {
            return;
        }

        var item = SelectedItems().Single();
        bool equipped = item == _owner.EquippedItem;
        _owner.ToggleEquippedItem(SlotOf(item));
        BottomTypewriter.Instance.Enqueue($"Item '{item.ItemData!.ItemName}' {(equipped ? "unequipped" : "equipped")}.");
        CloseDialog();
    }

    private void OnUseButtonClicked()
    {
        if (_owner != null && _selectedCount == 1 && SelectedItems().Single() is FlashlightEntity light)
        {
            if (_owner.EquippedItem != light)
            {
                if (_owner.SetEquippedItem(light, autoUnequip: true) == null)
                {
                    return;
                }
            }
            light.PrimaryAction();
            CloseDialog();
        }
    }

    private void OnTransferButtonClicked()
    {
        if (_owner == null || _transferTargets.Count == 0 || _selectedCount == 0)
        {
            return;
        }

        int index = _transferDropdown.value;
        var entity = _transferTargets[index];
        string targetName = _transferDropdown.options[index].text;
        var itemsToTransfer = SelectedItems().ToList();
        if (entity == null || !entity.isActiveAndEnabled ||
            Vector3.Distance(_owner.transform.position, entity.transform.position) > _maxTransferDistance)
        {
            CloseDialog();
            BottomTypewriter.Instance.Enqueue($"Cannot transfer to {targetName}: out of reach.");
            return;
        }

        if (entity.Inventory.Count(slot => slot == null) < itemsToTransfer.Count)
        {
            BottomTypewriter.Instance.Enqueue($"{targetName} does not have enough free slots.");
            return;
        }

        foreach (var itemToTransfer in itemsToTransfer)
        {
            if (_owner.EquippedItem == itemToTransfer)
            {
                _owner.ToggleEquippedItem(SlotOf(itemToTransfer));
            }
            if (entity.AddItemToInventory(itemToTransfer) >= 0)
            {
                _owner.RemoveItemFromInventory(itemToTransfer);
            }
        }

        if (itemsToTransfer.Count == 1)
        {
            BottomTypewriter.Instance.Enqueue($"Transferred '{itemsToTransfer[0].ItemData!.ItemName}' to {targetName}");
        }
        else
        {
            BottomTypewriter.Instance.Enqueue($"Transferred {itemsToTransfer.Count} items to {targetName}");
        }

        CloseDialog();
    }

    private void OnDropButtonClicked()
    {
        var droppedItems = SelectedItems().ToList();
        foreach (var item in droppedItems)
        {
            if (_owner!.EquippedItem == item)
            {
                _owner.DropEquippedItem();
            }
            else
            {
                _owner.DropItem(item);
                item.OwnerEntity = null;
            }
        }

        if (droppedItems.Count == 1)
        {
            BottomTypewriter.Instance.Enqueue($"Dropped '{droppedItems[0].ItemData!.ItemName}'");
        }
        else
        {
            BottomTypewriter.Instance.Enqueue($"Dropped {droppedItems.Count} items");
        }

        CloseDialog();
        return;
    }

    private void CloseDialog()
    {
        InputManager.Instance.ReturnToGameplay();
        _inputState?.Dispose();
        _transferDropdown.Hide();
        EventSystem.current.SetSelectedGameObject(null);
        foreach (var row in _itemObjects)
        {
            row.GetComponent<InventoryItemHelper>().CancelDrag();
        }
        _inventoryDlg.enabled = false;
        _owner = null;
    }

    private void SetButtonsState()
    {
        _counts.text = $"{_occupied} / {_itemObjects.Count}     |     {_selectedCount} selected";
        var single = _selectedCount == 1 ? SelectedItems().Single() : null;
        bool allowed = single != null && _owner != null &&
            (!_owner.TryGetComponent<FPSMovement>(out var movement) || movement.CanEquip(single));
        _equipButton.interactable = allowed;
        _useButton.interactable = allowed && single is FlashlightEntity;
        _dropButton.interactable = _selectedCount > 0;
        _transferButton.interactable = _selectedCount > 0 && _transferTargets.Count > 0;
        SetLabelColor(_equipButton);
        SetLabelColor(_useButton);
        SetLabelColor(_dropButton);
        SetLabelColor(_transferButton);
        _transferDropdown.captionText.color = _transferDropdown.interactable ? _cream : Color.gray;
        _equipButton.GetComponentInChildren<TMP_Text>().text =
            single != null && single == _owner!.EquippedItem ? "Unequip" : "Equip";
    }

    private static void SetLabelColor(Button button)
    {
        button.GetComponentInChildren<TMP_Text>().color = button.interactable ? _cream : Color.gray;
    }
}
