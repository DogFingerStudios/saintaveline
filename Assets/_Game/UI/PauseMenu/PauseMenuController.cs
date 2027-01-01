// AI: Manage pause state and host the settings and save dialogs without resuming gameplay.
using System.Collections;
using SaintAveline.Persistence;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

// AI: Restore only after movement, vehicle physics and input handlers have initialized.
[DefaultExecutionOrder(100)]
public class PauseMenuController : MonoBehaviour
{
    public static PauseMenuController Instance { get; private set; }

    [SerializeField] private string _mainMenuSceneName = "MainMenu";

    private VisualElement _screen;
    private VisualElement _root;
    private VisualElement _overlay;
    private Button _resume;
    public GameSession Session { get; private set; }
    private SaveFileStorage _storage;
    private SaveFileStorage Storage => _storage ??= new SaveFileStorage();
    private SaveGameDialog _browser;
    private string _previewJpeg;
    private Coroutine _capture;

    // AI: Pause state and original times
    private bool _isPaused = false;
    private float _cachedTimeScale = 1f;
    private float _cachedFixedDelta = 0.02f;

    private void Awake()
    {
        Instance = this;
        _screen = GetComponent<UIDocument>().rootVisualElement;
        _root = _screen.Q("Root");
        var save = _root.Q<Button>("btnSave");
        var load = _root.Q<Button>("btnLoad");
        save.clicked += () => OpenBrowser(save, SaveGameDialog.Mode.Save);
        load.clicked += () => OpenBrowser(load, SaveGameDialog.Mode.Load);
        _resume = _root.Q<Button>("btnResume");
        _resume.clicked += ResumeGame;
        _root.Query<Button>(className: "pm-button").ForEach(ConfigureChoice);
        _root.Q<Button>("btnSettings").clicked += OnSettingsClicked;
        _root.Q<Button>("btnMainMenu").clicked += OnMainMenuClicked;
        _root.Q<Button>("btnExit").clicked += OnExitClicked;
        SetMenuVisible(false);
    }

    private static void ConfigureChoice(Button button)
    {
        var marker = new VisualElement
        {
            pickingMode = PickingMode.Ignore
        };
        marker.AddToClassList("pm-marker");
        marker.generateVisualContent += DrawMarker;
        button.Add(marker);

        // AI: Move native focus only on deliberate motion so a parked pointer cannot override keyboard input.
        button.RegisterCallback<PointerMoveEvent>(evt =>
        {
            if (evt.deltaPosition.sqrMagnitude > 0f && button.focusController?.focusedElement != button)
            {
                button.Focus();
            }
        });
    }

    private static void DrawMarker(MeshGenerationContext context)
    {
        var bounds = context.visualElement.contentRect;
        var painter = context.painter2D;
        painter.fillColor = HudPanelStyle.Ink;
        painter.BeginPath();
        painter.MoveTo(bounds.min);
        painter.LineTo(new Vector2(bounds.xMax, bounds.center.y));
        painter.LineTo(new Vector2(bounds.xMin, bounds.yMax));
        painter.ClosePath();
        painter.Fill();
    }

    private void Start()
    {
        Session = SceneLoader.OpenSession(Storage, gameObject.scene.name, PrepareGameplayInput);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void Back()
    {
        if (_browser != null)
        {
            _browser.Back();
            return;
        }
        ResumeGame();
    }

    private void OpenBrowser(Button source, SaveGameDialog.Mode mode)
    {
        OpenOverlay();
        _browser = new SaveGameDialog(_overlay, null, Storage, () =>
        {
            ClearOverlay();
            SetMenuVisible(true);
            (source.enabledSelf ? source : _root.Q<Button>("btnSave")).Focus();
        }, LoadSave, mode, Session, _previewJpeg);
    }

    private void LoadSave(SaveSlot slot)
    {
        SceneLoader.LoadSave(GetComponent<UIDocument>().panelSettings, Storage, slot, _browser.ShowError);
        if (SceneLoader.IsLoading)
        {
            Time.fixedDeltaTime = _cachedFixedDelta;
        }
    }

    private void OpenOverlay()
    {
        SetMenuVisible(false);
        _overlay = new VisualElement();
        _overlay.style.position = Position.Absolute;
        _overlay.style.left = _overlay.style.right = 0;
        _overlay.style.top = _overlay.style.bottom = 0;
        _screen.Add(_overlay);
    }

    private void ClearOverlay()
    {
        _browser = null;
        _overlay?.RemoveFromHierarchy();
        _overlay = null;
    }

    public void PauseGame()
    {
        if (SceneLoader.IsLoading || _isPaused)
        {
            return;
        }

        _isPaused = true;

        // AI: Cache times and freeze simulation
        _cachedTimeScale = Time.timeScale;
        _cachedFixedDelta = Time.fixedDeltaTime;

        Time.timeScale = 0f;
        Time.fixedDeltaTime = 0f;

        // AI: Pause audio globally
        AudioListener.pause = true;

        // AI: Keep the pause UI out of the last gameplay frame.
        _capture = StartCoroutine(CaptureAndShowMenu());
    }

    private IEnumerator CaptureAndShowMenu()
    {
        yield return new WaitForEndOfFrame();
        _capture = null;
        _previewJpeg = SavePreview.Capture();
        SetMenuVisible(true);
        _resume.Focus();
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public void ResumeGame()
    {
        if (SceneLoader.IsLoading || !_isPaused)
        {
            return;
        }

        if (_capture != null)
        {
            StopCoroutine(_capture);
            _capture = null;
        }
        _previewJpeg = null;
        ClearOverlay();
        _isPaused = false;
        SetMenuVisible(false);
        PrepareGameplayInput();
        Time.timeScale = _cachedTimeScale > 0f ? _cachedTimeScale : 1f;
        Time.fixedDeltaTime = _cachedFixedDelta > 0f ? _cachedFixedDelta : 0.02f;
        AudioListener.pause = false;
    }

    private static void PrepareGameplayInput()
    {
        InputManager.Instance.ReturnToGameplay();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void SetMenuVisible(bool visible)
    {
        if (_root != null)
        {
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }

    private void OnMainMenuClicked()
    {
        // AI: Unpause before switching scenes to avoid persistent zero timescale
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        AudioListener.pause = false;

        if (!string.IsNullOrEmpty(_mainMenuSceneName))
        {
            SceneManager.LoadScene(_mainMenuSceneName);
        }
        else
        {
            Debug.LogWarning("AI: Main Menu scene name is not set on PauseMenuController.");
        }
    }

    private void OnSettingsClicked()
    {
        OpenOverlay();
        new SettingsDialog(_overlay, null, ResumeGame, inGame: true);
        _overlay.Q<Button>()?.Focus();
    }

    private void OnExitClicked()
    {
        // AI: Unpause first to clean up state
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        AudioListener.pause = false;

#if UNITY_EDITOR
        // AI: Stop Play Mode in Editor
        UnityEditor.EditorApplication.isPlaying = false;
#else
        // AI: Quit the application in builds
        Application.Quit();
#endif
    }

    private void LateUpdate()
    {
        if (_isPaused)
        {
            if (UnityEngine.Cursor.lockState != CursorLockMode.None)
            {
                UnityEngine.Cursor.lockState = CursorLockMode.None;
            }
            Cursor.visible = true;
        }
    }
}
