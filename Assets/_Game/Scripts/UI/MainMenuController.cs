// AI: Share the menu's UI Toolkit host between settings and the sample save browser.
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
    [SerializeField] private ThemeStyleSheet _theme;

    private PanelSettings _panelSettings;
    private UIDocument _document;
    private MenuButton _continue, _load;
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
        _continue = AddButton("Continue", 0, SaveGameDialog.Mode.Continue);
        _load = AddButton("Load Game", 2, SaveGameDialog.Mode.Load);
        RefreshButtons();
    }

    private MenuButton AddButton(string title, int index, SaveGameDialog.Mode mode)
    {
        var button = Instantiate(_settingsButton, _settingsButton.transform.parent).GetComponent<MenuButton>();
        button.name = title.Replace(" ", "") + "Button";
        button.transform.SetSiblingIndex(index);
        button.GetComponentInChildren<TMP_Text>().text = title;
        button.onClick = new MenuButton.ButtonClickedEvent();
        button.onClick.AddListener(() =>
        {
            var screen = OpenDialog();
            if (screen != null)
            {
                _browser = new SaveGameDialog(screen, _menuBackground, mode, () => CloseDialog(button));
            }
        });
        return button;
    }

    private void RefreshButtons()
    {
        _continue.interactable = _load.interactable = SampleSaveCatalog.Current.Latest != null;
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
            _panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            _panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            _panelSettings.referenceResolution = new Vector2Int(960, 600);
            _panelSettings.match = .5f;
            _panelSettings.themeStyleSheet = _theme;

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
        RefreshButtons();
        EventSystem.current?.SetSelectedGameObject(source.interactable ? source.gameObject : _settingsButton);
    }

    private void OnDestroy()
    {
        if (_panelSettings)
        {
            Destroy(_panelSettings);
        }
    }
}
