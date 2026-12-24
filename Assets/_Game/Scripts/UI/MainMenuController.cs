using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private GameObject _menuCanvas;
    [SerializeField] private GameObject _settingsButton;
    [SerializeField] private Sprite _menuBackground;
    [SerializeField] private ThemeStyleSheet _theme;

    private PanelSettings _panelSettings;
    private UIDocument _document;

    private void Start()
    {
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;
    }

    public void OpenSettings()
    {
        if (!_document)
        {
            _panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            _panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            _panelSettings.referenceResolution = new Vector2Int(960, 600);
            _panelSettings.match = .5f;
            _panelSettings.themeStyleSheet = _theme;

            var host = new GameObject("Settings UI");
            host.SetActive(false);
            host.transform.SetParent(transform, false);
            _document = host.AddComponent<UIDocument>();
            _document.panelSettings = _panelSettings;
        }

        if (_document.gameObject.activeSelf)
        {
            return;
        }

        _document.gameObject.SetActive(true);
        new SettingsDialog(_document.rootVisualElement, _menuBackground, CloseSettings);
        _menuCanvas.SetActive(false);
    }

    private void CloseSettings()
    {
        _document.rootVisualElement.Clear();
        _document.gameObject.SetActive(false);
        _menuCanvas.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(_settingsButton);
    }

    private void OnDestroy()
    {
        if (_panelSettings)
        {
            Destroy(_panelSettings);
        }
    }
}
