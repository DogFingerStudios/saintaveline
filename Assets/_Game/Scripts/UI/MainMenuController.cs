// AI: Host main menu dialogs with the same UI Toolkit panel settings as the pause menu.
using SaintAveline.Persistence;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;
using MenuButton = UnityEngine.UI.Button;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private GameObject _menuCanvas;
    [SerializeField] private GameObject _settingsButton;
    [SerializeField] private Sprite _menuBackground;
    [SerializeField] private PanelSettings _panelSettings;

    private UIDocument _document;
    private SaveFileStorage _storage;
    private SaveGameDialog _browser;

    private void Start()
    {
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;
        var group = (RectTransform)_settingsButton.transform.parent;
        group.pivot = new Vector2(.5f, .5f);
        group.anchoredPosition = new Vector2(0, -50);
        var play = group.Find("PlayButton");
        play.GetComponentInChildren<TMP_Text>().text = "New Game";
        _storage = new SaveFileStorage();
        AddButton("Continue", 0).interactable = false;
        var load = AddButton("Load Game", 2);
        load.onClick.AddListener(() => OpenLoadDialog(load));
    }

    private MenuButton AddButton(string title, int index)
    {
        var button = Instantiate(_settingsButton, _settingsButton.transform.parent).GetComponent<MenuButton>();
        button.name = title.Replace(" ", "") + "Button";
        button.transform.SetSiblingIndex(index);
        button.GetComponentInChildren<TMP_Text>().text = title;
        button.onClick = new MenuButton.ButtonClickedEvent();
        return button;
    }

    private void OpenLoadDialog(MenuButton button)
    {
        var screen = OpenDialog();
        if (screen != null)
        {
            _browser = new SaveGameDialog(screen, _menuBackground, _storage, () => CloseDialog(button),
                slot => SceneLoader.LoadSave(_storage, slot));
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            _browser?.Back();
        }
    }

    public void OpenSettings()
    {
        var screen = OpenDialog();
        if (screen != null)
        {
            new SettingsDialog(screen, _menuBackground, () => CloseDialog(_settingsButton.GetComponent<MenuButton>()));
        }
    }

    private VisualElement OpenDialog()
    {
        if (!_document)
        {
            var host = new GameObject("Menu Dialogs");
            host.SetActive(false);
            host.transform.SetParent(transform, false);
            _document = host.AddComponent<UIDocument>();
            _document.panelSettings = _panelSettings;
        }
        if (_document.gameObject.activeSelf)
        {
            return null;
        }
        _document.gameObject.SetActive(true);
        var screen = new VisualElement();
        screen.style.flexGrow = 1;
        _document.rootVisualElement.Add(screen);
        _menuCanvas.SetActive(false);
        return screen;
    }

    private void CloseDialog(MenuButton source)
    {
        _browser = null;
        _document.rootVisualElement.Clear();
        _document.gameObject.SetActive(false);
        _menuCanvas.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(source.interactable ? source.gameObject : _settingsButton);
    }
}
