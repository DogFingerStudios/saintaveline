// AI: Present the requested save or load action even when gameplay session startup fails.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using SaintAveline.Persistence;

internal sealed class SaveGameDialog
{
    internal enum Mode
    {
        Load,
        Save
    }

    private readonly ISaveCatalog _catalog;
    private readonly GameSession _session;
    private readonly Button _primary;
    private readonly Button _errors;
    private readonly Button _rename;
    private readonly Button _delete;
    private SaveSlot _selected;
    private readonly VisualElement _frame = new();
    private readonly ScrollView _list = new();
    private readonly string _previewJpeg;
    private readonly List<SavePreview> _previews = new();
    private readonly Image _picture = new() { scaleMode = ScaleMode.ScaleToFit };
    private readonly Label _missing = new("No preview available");
    private readonly Label _location = new();
    private readonly Label _details = new();
    private readonly Action _close;
    private readonly Action<SaveSlot> _load;
    private readonly VisualElement _screen;
    private VisualElement _modal;
    private Button _row;
    private readonly Button _back;

    public SaveGameDialog(VisualElement screen, Sprite background, ISaveCatalog catalog, Action close,
        Action<SaveSlot> load, Mode mode, GameSession session = null, string previewJpeg = null)
    {
        _screen = screen;
        _close = close;
        _load = load;
        _catalog = catalog;
        bool saving = mode == Mode.Save;
        _session = saving ? session : null;
        _previewJpeg = previewJpeg;
        StyleScreen(screen, background);

        if (saving && session == null)
        {
            Add(screen, _frame, "save-card");
            Add(_frame, new Label("Save Game"), "save-title");
            Add(_frame, new Label("Saving is unavailable because the game session failed to start. Check the player log for details."), "save-details");
            _back = ActionButton(_frame, "Back", close);
            _back.Focus();
            return;
        }

        Add(screen, _frame, "save-frame");
        var header = Add(_frame, new VisualElement(), "save-line");
        Add(header, new Label("S A I N T   A V E L I N E"), "save-brand");
        _errors = ActionButton(header, "", () =>
            Prompt("Some saves are unavailable", "Unreadable or incompatible saves were skipped. Check the player log for details.", null, null, null));
        Add(_frame, new Label(saving ? "Save Game" : "Load Game"), "save-title");
        var body = Add(_frame, new VisualElement(), "save-body");
        Add(body, _list, "save-list");
        _list.verticalScroller.valueChanged += _ => UpdatePreviews();
        _list.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => UpdatePreviews());
        _screen.RegisterCallback<DetachFromPanelEvent>(_ => ReleasePreviews());
        var info = Add(body, new VisualElement(), "save-info");
        Add(info, _picture, "save-image");
        Add(_picture, _missing, "save-missing");
        Add(info, _location, "save-place");
        Add(info, _details, "save-details");

        var footer = Add(_frame, new VisualElement(), "save-footer");
        _back = ActionButton(footer, "Back", close);
        _delete = ActionButton(footer, "Delete", BeginDelete);
        _rename = ActionButton(footer, "Rename", BeginRename);
        Add(footer, new VisualElement(), "save-spacer");
        _primary = ActionButton(footer, saving ? "Save" : "Load", saving ? BeginSave : BeginLoad);
        _primary.AddToClassList("save-primary");
        Refresh();
    }

    private static void StyleScreen(VisualElement screen, Sprite background)
    {
        screen.styleSheets.Add(Resources.Load<StyleSheet>("SettingsButtons"));
        screen.styleSheets.Add(Resources.Load<StyleSheet>("SaveGameDialog"));
        screen.AddToClassList("save-screen");
        if (background)
        {
            screen.style.backgroundImage = new StyleBackground(background);
            screen.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
        }
    }

    internal void ShowError(string message)
    {
        _modal?.RemoveFromHierarchy();
        Prompt("Unable to load game", message, null, null, null);
    }

    private void Refresh(Guid? written = null, string success = null)
    {
        var catalog = _catalog.Discover();
        _errors.style.display = catalog.Errors.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
        _errors.text = $"Save errors: {catalog.Errors.Count}";
        foreach (string error in catalog.Errors)
        {
            Debug.LogWarning($"[Saves] {error}");
        }

        ReleasePreviews();
        _picture.style.display = DisplayStyle.None;
        _list.Clear();
        _row = null;
        SetSelection(null);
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
        if (success != null)
        {
            _details.text += written.HasValue && _selected?.Id != written
                ? "\n\nFile updated, but the save could not be listed. Check the player log."
                : $"\n\n{success}";
        }
        (_row ?? _back).Focus();
        var selectedRow = _row;
        if (selectedRow != null)
        {
            selectedRow.schedule.Execute(() =>
            {
                _list.ScrollTo(selectedRow);
                UpdatePreviews();
            });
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

    private void UpdatePreviews()
    {
        Rect viewport = _list.contentViewport.worldBound;
        foreach (var preview in _previews)
        {
            preview.UpdateVisibility(viewport, _row);
        }
    }

    private void ReleasePreviews()
    {
        _picture.image = null;
        foreach (var preview in _previews)
        {
            preview.Release();
        }
        _previews.Clear();
    }

    private void AddRow(SaveSlot slot, Guid? written)
    {
        var row = Add(_list, new Button(), "save-row");
        var thumb = Add(row, new Image { scaleMode = ScaleMode.ScaleAndCrop }, "save-thumb");
        var preview = new SavePreview(thumb, slot == null ? _previewJpeg : slot.Metadata.PreviewJpeg);
        _previews.Add(preview);
        var labels = Add(row, new VisualElement(), "save-labels");
        Add(labels, new Label(slot?.Metadata.Name ?? "+   New Save") { enableRichText = false }, "save-name");
        string saved = slot?.SavedUtc.ToLocalTime().ToString("dd MMM yyyy   HH:mm");
        if (slot != null)
        {
            Add(labels, new Label($"{saved}    /    {slot.Metadata.Kind}"), "save-time");
        }
        row.clicked += () => Select(slot, row, saved, preview);
        if (_row == null || (written.HasValue && slot?.Id == written))
        {
            Select(slot, row, saved, preview);
        }
    }

    private void Select(SaveSlot slot, Button row, string saved, SavePreview preview)
    {
        _row?.RemoveFromClassList("save-selected");
        _row = row;
        _row.AddToClassList("save-selected");
        SetSelection(slot);
        UpdatePreviews();
        _picture.style.display = DisplayStyle.Flex;
        _picture.image = preview.Texture;
        _missing.style.display = _picture.image ? DisplayStyle.None : DisplayStyle.Flex;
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
            : $"{slot.Metadata.Scene}    ·    {slot.Metadata.Kind}    ·    {slot.WorldSummary ?? "Playtime only"}\nSaved   {saved}";
        _details.text = $"{description}\nPlaytime   {(int)playtime.TotalHours:00}h {playtime.Minutes:00}m {playtime.Seconds:00}s";
    }

    private void SetSelection(SaveSlot slot)
    {
        _selected = slot;
        _primary.SetEnabled(_session != null || slot != null);
        _rename.SetEnabled(slot != null);
        _delete.SetEnabled(slot != null);
    }

    private void BeginLoad()
    {
        var target = _selected;
        string saved = target.SavedUtc.ToLocalTime().ToString("dd MMM yyyy   HH:mm:ss");
        string spawn = target.HasPlayer ? "Resume at the saved position." : "Start at the default spawn.";
        Prompt("Load game?", $"Load “{target.Metadata.Name}” saved {saved}? {spawn} Unsaved progress will be lost.",
            null, "Load", _ => _load(target));
    }

    private void BeginRename()
    {
        var target = _selected;
        EditSlot("Rename save", "Enter a save name.", target.Metadata.Name, "Rename", name =>
        {
            _catalog.Rename(target.Id, name);
            return target.Id;
        }, "Save renamed.");
    }

    private void BeginDelete()
    {
        var target = _selected;
        string saved = target.SavedUtc.ToLocalTime().ToString("dd MMM yyyy   HH:mm:ss");
        EditSlot("Delete save?", $"Permanently delete “{target.Metadata.Name}” saved {saved} and its backup?",
            null, "Delete", _ =>
            {
                _catalog.Delete(target.Id);
                return null;
            }, "Save deleted.");
    }

    private void BeginSave()
    {
        var target = _selected;
        if (target == null)
        {
            EditSlot("New Save", "Enter a save name. Saves world conditions, player position, health, inventory and ammunition.", "", "Save", name => _session.Save(name, previewJpeg: _previewJpeg), "Game saved.");
            return;
        }
        EditSlot("Overwrite save?", $"Replace “{target.Metadata.Name}”? Saves world conditions, player position, health, inventory and ammunition.",
            null, "Overwrite", _ => _session.Overwrite(target, _previewJpeg), "Game saved.");
    }

    private void EditSlot(string title, string message, string initial, string action, Func<string, Guid?> accept, string success)
    {
        Prompt(title, message, initial, action, value =>
        {
            Guid? written = accept(value);
            Back();
            Refresh(written, success);
        });
    }

    private void Prompt(string title, string message, string initial, string action, Action<string> accept)
    {
        _frame.SetEnabled(false);
        _modal = Add(_screen, new VisualElement(), "save-scrim");
        var card = Add(_modal, new VisualElement(), "save-card");
        Add(card, new Label(title), "save-place");
        var feedback = Add(card, new Label(message) { enableRichText = false }, "save-details");
        TextField field = null;
        if (initial != null)
        {
            field = Add(card, new TextField { maxLength = SaveMetadata.MaxNameLength, value = initial }, "save-field");
        }
        var buttons = Add(card, new VisualElement(), "save-line");
        var cancel = ActionButton(buttons, accept == null ? "OK" : "Cancel", Back);
        cancel.Focus();
        if (accept != null)
        {
            var confirm = ActionButton(buttons, action, () =>
            {
                try
                {
                    accept(field?.value);
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    feedback.text = $"{message}\n\n{action} failed. Check the player log and retry.";
                    field?.Focus();
                    return;
                }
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
        if (SceneLoader.IsLoading)
        {
            return;
        }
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
