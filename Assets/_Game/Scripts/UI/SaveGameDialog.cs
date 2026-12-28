// AI: Present sample slots in a shared split-view browser with inline selection and modal actions.
using System;
using UnityEngine;
using UnityEngine.UIElements;
using Slot = SampleSaveCatalog.Slot;

internal sealed class SaveGameDialog
{
    public enum Mode
    {
        Save, Load, Continue
    }

    private readonly SampleSaveCatalog _catalog = SampleSaveCatalog.Current;
    private readonly Texture2D _atlas = Resources.Load<Texture2D>("SavePreviews");
    private readonly VisualElement _frame = new();
    private readonly VisualElement _screen;
    private readonly ScrollView _list = new();
    private readonly Image _preview = new();
    private readonly Label _location = new();
    private readonly Label _details = new();
    private readonly Button _back, _delete, _rename, _primary;
    private readonly Action _close;
    private readonly bool _saving;
    private Slot _selected;
    private Button _row;
    private VisualElement _modal;

    public SaveGameDialog(VisualElement screen, Sprite background, Mode mode, Action close)
    {
        _screen = screen;
        _close = close;
        _saving = mode == Mode.Save;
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
        Add(header, new Label("PREVIEW   /   Sample saves only"), "save-muted");
        Add(_frame, new Label(_saving ? "Save Game" : "Load Game"), "save-title");
        var body = Add(_frame, new VisualElement(), "save-body");
        Add(body, _list, "save-list");
        var info = Add(body, new VisualElement(), "save-info");
        Add(info, _preview, "save-image");
        Add(info, _location, "save-place");
        Add(info, _details, "save-details");

        var footer = Add(_frame, new VisualElement(), "save-footer");
        _back = ActionButton(footer, "Back", close);
        _delete = ActionButton(footer, "Delete", Delete);
        _rename = ActionButton(footer, "Rename", Rename);
        Add(footer, new VisualElement(), "save-spacer");
        _primary = ActionButton(footer, _saving ? "Save" : "Load", Activate);
        _primary.AddToClassList("save-primary");
        Populate(_saving ? null : _catalog.Latest);
        if (mode == Mode.Continue && _selected != null)
        {
            Activate();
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

    private void Populate(Slot selection)
    {
        _list.Clear();
        _row = null;
        if (_saving)
        {
            AddRow(null, selection);
        }
        foreach (var slot in _catalog.Slots)
        {
            AddRow(slot, selection);
        }
        if (_row == null)
        {
            Select(null, null);
            _back.Focus();
        }
        else
        {
            var row = _row;
            row.schedule.Execute(() => _list.ScrollTo(row));
            row.Focus();
        }
    }

    private void AddRow(Slot slot, Slot selection)
    {
        var row = Add(_list, new Button(), "save-row");
        if (slot != null)
        {
            Picture(Add(row, new Image(), "save-thumb"), slot.Preview);
        }
        var labels = Add(row, new VisualElement(), "save-labels");
        Add(labels, new Label(slot?.Name ?? "+   New Save"), "save-name");
        if (slot != null)
        {
            Add(labels, new Label(slot.Time + "    /    " + slot.Kind), "save-time");
        }
        row.clicked += () => Select(slot, row);
        row.RegisterCallback<ClickEvent>(evt =>
        {
            if (evt.button == 0 && evt.clickCount == 2 && !_saving && _modal == null)
            {
                Select(slot, row);
                Activate();
            }
        });
        if (slot == selection)
        {
            Select(slot, row);
        }
    }

    private void Picture(Image image, int index)
    {
        // AI: The four landscape crops share the filmstrip concept texture.
        image.image = _atlas;
        image.uv = new Rect((49 + 399 * index) / 1672f, 182f / 941, 376f / 1672, 171f / 941);
        image.scaleMode = ScaleMode.ScaleAndCrop;
    }

    private void Select(Slot slot, Button row)
    {
        _row?.RemoveFromClassList("save-selected");
        _row = row;
        _row?.AddToClassList("save-selected");
        _selected = slot;
        _rename.SetEnabled(slot != null);
        _delete.SetEnabled(slot != null);
        _primary.SetEnabled(_saving || slot != null);
        _primary.text = !_saving ? "Load" : slot == null ? "Save" : "Overwrite";
        _preview.style.display = row == null ? DisplayStyle.None : DisplayStyle.Flex;
        Picture(_preview, slot?.Preview ?? 0);
        _location.text = slot?.Location ?? (_saving ? "Downtown" : "No saved games");
        _details.text = slot != null
            ? $"{slot.Weather}    ·    Health {slot.Health}%    ·    Playtime {slot.Playtime}\nSaved   {slot.Saved}"
            : _saving ? "Day 4   18:05    ·    Rain    ·    Health 82%\nCreate a sample save for this session." : "";
    }

    private void Activate()
    {
        if (!_saving)
        {
            Prompt("Load “" + _selected.Name + "”", "Preview only. Loading a sample leaves the game unchanged.", null, null, null);
            return;
        }

        var target = _selected;
        Prompt(target == null ? "New Save" : "Overwrite save?",
            target == null ? "Enter a save name." : $"Replace “{target.Name}” with the current sample?",
            target?.Name ?? "Downtown", target == null ? "Save" : "Overwrite",
            name => Populate(_catalog.Save(name, target)));
    }

    private void Rename()
    {
        Prompt("Rename save", "Enter a save name.", _selected.Name, "Rename", name =>
        {
            _selected.Name = name.Trim();
            Populate(_selected);
        });
    }

    private void Delete()
    {
        Prompt("Delete save?", $"Remove “{_selected.Name}” from this session?", null, "Delete", _ =>
        {
            _catalog.Delete(_selected);
            Populate(_catalog.Latest);
        });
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
        _row?.Focus();
    }
}
