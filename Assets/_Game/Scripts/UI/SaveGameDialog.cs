// AI: Browse disk saves and confirm manual writes when the pause menu supplies a session.
using System;
using UnityEngine;
using UnityEngine.UIElements;
using SaintAveline.Persistence;

internal sealed class SaveGameDialog
{
    private readonly ISaveCatalog _catalog;
    private readonly GameSession _session;
    private readonly Button _primary;
    private readonly Button _errors;
    private SaveSlot _selected;
    private readonly VisualElement _frame = new();
    private readonly ScrollView _list = new();
    private readonly Label _location = new();
    private readonly Label _details = new();
    private readonly Action _close;
    private readonly VisualElement _screen;
    private VisualElement _modal;
    private Button _row;
    private readonly Button _back;

    public SaveGameDialog(VisualElement screen, Sprite background, ISaveCatalog catalog, Action close, GameSession session = null)
    {
        _screen = screen;
        _close = close;
        _catalog = catalog;
        _session = session;
        bool saving = session != null;
        screen.styleSheets.Add(Resources.Load<StyleSheet>("SettingsButtons"));
        screen.styleSheets.Add(Resources.Load<StyleSheet>("SaveGameDialog"));
        screen.AddToClassList("save-screen");
        if (background)
        {
            screen.style.backgroundImage = new StyleBackground(background);
            screen.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
        }

        Add(screen, _frame, "save-frame");
        var header = Add(_frame, new VisualElement(), "save-line");
        Add(header, new Label("S A I N T   A V E L I N E"), "save-brand");
        _errors = ActionButton(header, "", () =>
            Prompt("Some saves are unavailable", "Unreadable or incompatible saves were skipped. Check the player log for details.", null, null, null));
        Add(_frame, new Label(saving ? "Save Game" : "Load Game"), "save-title");
        var body = Add(_frame, new VisualElement(), "save-body");
        Add(body, _list, "save-list");
        var info = Add(body, new VisualElement(), "save-info");
        Add(info, _location, "save-place");
        Add(info, _details, "save-details");

        var footer = Add(_frame, new VisualElement(), "save-footer");
        _back = ActionButton(footer, "Back", close);
        ActionButton(footer, "Delete", null).SetEnabled(false);
        ActionButton(footer, "Rename", null).SetEnabled(false);
        Add(footer, new VisualElement(), "save-spacer");
        _primary = ActionButton(footer, saving ? "Save" : "Load", saving ? BeginSave : null);
        _primary.AddToClassList("save-primary");
        _primary.SetEnabled(saving);
        Refresh();
    }

    private void Refresh(Guid? written = null)
    {
        var catalog = _catalog.Discover();
        _errors.style.display = catalog.Errors.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
        _errors.text = $"Save errors: {catalog.Errors.Count}";
        foreach (string error in catalog.Errors)
        {
            Debug.LogWarning($"[Saves] {error}");
        }

        _list.Clear();
        _row = null;
        _selected = null;
        if (_session != null)
        {
            AddRow(null, written);
        }
        foreach (SaveSlot slot in catalog.Slots)
        {
            AddRow(slot, written);
        }
        if (_row == null)
        {
            _location.text = catalog.Errors.Count == 0 ? "No saved games found" : "No readable saves";
            _details.text = catalog.Errors.Count == 0 ? "" : "Check the player log for details.";
        }
        if (written.HasValue)
        {
            _details.text += _selected?.Id == written
                ? "\n\nGame saved."
                : "\n\nFile written, but the save could not be listed. Check the player log.";
        }
        (_row ?? _back).Focus();
        var selectedRow = _row;
        if (selectedRow != null)
        {
            selectedRow.schedule.Execute(() => _list.ScrollTo(selectedRow));
        }
    }

    private static T Add<T>(VisualElement parent, T child, string style) where T : VisualElement
    {
        child.AddToClassList(style);
        parent.Add(child);
        return child;
    }

    private static Button ActionButton(VisualElement parent, string text, Action action)
    {
        var button = Add(parent, new Button(action) { text = text }, "settings-button");
        button.AddToClassList("save-action");
        return button;
    }

    private void AddRow(SaveSlot slot, Guid? written)
    {
        var row = Add(_list, new Button(), "save-row");
        var labels = Add(row, new VisualElement(), "save-labels");
        Add(labels, new Label(slot?.Metadata.Name ?? "+   New Save") { enableRichText = false }, "save-name");
        string saved = slot?.SavedUtc.ToLocalTime().ToString("dd MMM yyyy   HH:mm");
        if (slot != null)
        {
            Add(labels, new Label($"{saved}    /    {slot.Metadata.Kind}"), "save-time");
        }
        row.clicked += () => Select(slot, row, saved);
        if (_row == null || (written.HasValue && slot?.Id == written))
        {
            Select(slot, row, saved);
        }
    }

    private void Select(SaveSlot slot, Button row, string saved)
    {
        _row?.RemoveFromClassList("save-selected");
        _row = row;
        _row.AddToClassList("save-selected");
        _selected = slot;
        _location.enableRichText = false;
        _details.enableRichText = false;
        if (_session != null)
        {
            _primary.text = slot == null ? "Save" : "Overwrite";
        }
        _location.text = slot?.Metadata.Name ?? "New Save";
        var playtime = slot?.Playtime ?? TimeSpan.FromSeconds(_session.PlaytimeSeconds);
        string description = slot == null
            ? $"{_session.Scene}    ·    Manual"
            : $"{slot.Metadata.Scene}    ·    {slot.Metadata.Kind}\nSaved   {saved}";
        _details.text = $"{description}\nPlaytime   {(int)playtime.TotalHours:00}h {playtime.Minutes:00}m {playtime.Seconds:00}s";
    }

    private void BeginSave()
    {
        var target = _selected;
        if (target == null)
        {
            Prompt("New Save", "Enter a save name. Only session details and playtime are saved.", "", "Save", name => _session.Save(name));
            return;
        }
        Prompt("Overwrite save?", $"Replace “{target.Metadata.Name}”? Only session details and playtime will be saved.",
            null, "Overwrite", _ => _session.Overwrite(target));
    }

    private void Prompt(string title, string message, string initial, string action, Func<string, Guid> accept)
    {
        _frame.SetEnabled(false);
        _modal = Add(_screen, new VisualElement(), "save-scrim");
        var card = Add(_modal, new VisualElement(), "save-card");
        Add(card, new Label(title), "save-place");
        var feedback = Add(card, new Label(message) { enableRichText = false }, "save-details");
        TextField field = null;
        if (initial != null)
        {
            field = Add(card, new TextField { maxLength = 42, value = initial }, "save-field");
        }
        var buttons = Add(card, new VisualElement(), "save-line");
        var cancel = ActionButton(buttons, accept == null ? "OK" : "Cancel", Back);
        cancel.Focus();
        if (accept != null)
        {
            var confirm = ActionButton(buttons, action, () =>
            {
                Guid written;
                try
                {
                    written = accept(field?.value);
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    feedback.text = "Could not save. Check the save name, free space and folder permissions, then retry.";
                    field?.Focus();
                    return;
                }
                Back();
                Refresh(written);
            });
            confirm.AddToClassList("save-primary");
            if (field != null)
            {
                confirm.SetEnabled(!string.IsNullOrWhiteSpace(field.value));
                field.RegisterValueChangedCallback(evt => confirm.SetEnabled(!string.IsNullOrWhiteSpace(evt.newValue)));
                field.Focus();
                field.SelectAll();
            }
        }
    }

    public void Back()
    {
        if (_modal == null)
        {
            _close();
            return;
        }
        _modal.RemoveFromHierarchy();
        _modal = null;
        _frame.SetEnabled(true);
        (_row ?? _back).Focus();
    }
}
