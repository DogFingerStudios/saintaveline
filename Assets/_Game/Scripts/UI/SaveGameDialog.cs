// AI: Display disk-backed saves and discovery failures in both menu browsers.
using System;
using UnityEngine;
using UnityEngine.UIElements;
using SaintAveline.Persistence;

internal sealed class SaveGameDialog
{
    public enum Mode
    {
        Save, Load
    }

    private readonly VisualElement _frame = new();
    private readonly ScrollView _list = new();
    private readonly Label _location = new();
    private readonly Label _details = new();
    private readonly Action _close;
    private readonly VisualElement _screen;
    private VisualElement _modal;
    private Button _row;
    private readonly Button _back;

    public SaveGameDialog(VisualElement screen, Sprite background, Mode mode, SaveCatalog catalog, Action close)
    {
        _screen = screen;
        _close = close;
        bool saving = mode == Mode.Save;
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
        if (catalog.Errors.Count > 0)
        {
            ActionButton(header, $"Save errors: {catalog.Errors.Count}", () =>
                Prompt("Some saves are unavailable", "Unreadable or incompatible saves were skipped. Check the player log for details.", null, null, null));
            foreach (string error in catalog.Errors)
            {
                Debug.LogWarning($"[Saves] {error}");
            }
        }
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
        var primary = ActionButton(footer, saving ? "Save" : "Load", null);
        primary.AddToClassList("save-primary");
        primary.SetEnabled(false);

        foreach (SaveSlot slot in catalog.Slots)
        {
            AddRow(slot);
        }
        if (_row == null)
        {
            _location.text = catalog.Errors.Count == 0 ? "No saved games found" : "No readable saves";
            _details.text = catalog.Errors.Count == 0 ? "" : "Check the player log for details.";
        }
        (_row ?? _back).Focus();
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

    private void AddRow(SaveSlot slot)
    {
        var row = Add(_list, new Button(), "save-row");
        var labels = Add(row, new VisualElement(), "save-labels");
        Add(labels, new Label(slot.Metadata.Name) { enableRichText = false }, "save-name");
        string saved = slot.SavedUtc.ToLocalTime().ToString("dd MMM yyyy   HH:mm");
        Add(labels, new Label($"{saved}    /    {slot.Metadata.Kind}"), "save-time");
        row.clicked += () => Select(slot, row, saved);
        if (_row == null)
        {
            Select(slot, row, saved);
        }
    }

    private void Select(SaveSlot slot, Button row, string saved)
    {
        _row?.RemoveFromClassList("save-selected");
        _row = row;
        _row.AddToClassList("save-selected");
        _location.enableRichText = false;
        _location.text = slot.Metadata.Name;
        _details.enableRichText = false;
        _details.text = $"{slot.Metadata.Scene}    ·    {slot.Metadata.Kind}\nSaved   {saved}\n" +
            $"Playtime   {(int)slot.Playtime.TotalHours:00}h {slot.Playtime.Minutes:00}m {slot.Playtime.Seconds:00}s";
    }

    private void Prompt(string title, string message, string initial, string action, Action<string> accept)
    {
        _frame.SetEnabled(false);
        _modal = Add(_screen, new VisualElement(), "save-scrim");
        var card = Add(_modal, new VisualElement(), "save-card");
        Add(card, new Label(title), "save-place");
        Add(card, new Label(message), "save-details");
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
                Back();
                accept(field?.value);
            });
            confirm.AddToClassList("save-primary");
            if (field != null)
            {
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
