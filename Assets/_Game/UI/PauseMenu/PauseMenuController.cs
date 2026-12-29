// AI: Manage pause state and host the settings and save dialogs without resuming gameplay.
using System.Collections;
using SaintAveline.Persistence;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

public class PauseMenuController : MonoBehaviour
{
    public static PauseMenuController Instance { get; private set; }

    [SerializeField] private string _mainMenuSceneName = "MainMenu";

    private VisualElement _screen;
    private VisualElement _root;
    private VisualElement _overlay;
    public GameSession Session { get; private set; }
    private SaveFileStorage _storage;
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
        _storage = new SaveFileStorage();
        _screen = GetComponent<UIDocument>().rootVisualElement;
        _root = _screen.Q("Root");
        var save = _root.Q<Button>("btnSave");
        var load = _root.Q<Button>("btnLoad");
        save.clicked += () => OpenBrowser(save, Session);
        load.clicked += () => OpenBrowser(load);
        _root.Q<Button>("btnResume").clicked += ResumeGame;
        _root.Q<Button>("btnSettings").clicked += OnSettingsClicked;
        _root.Q<Button>("btnMainMenu").clicked += OnMainMenuClicked;
        _root.Q<Button>("btnExit").clicked += OnExitClicked;
        SetMenuVisible(false);
    }

    private void Start()
    {
        string scene = gameObject.scene.name;
        Session = SceneLoader.TakeSession(scene);
        if (Session == null)
        {
            Session = new GameSession(_storage, scene, () => Time.timeAsDouble);
            return;
        }

        // AI: The input manager has started and the session has applied all registered state.
        EnterGameplay(1f, Time.fixedDeltaTime);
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

    private void OpenBrowser(Button source, GameSession session = null)
    {
        OpenOverlay();
        _browser = new SaveGameDialog(_overlay, null, _storage, () =>
        {
            ClearOverlay();
            SetMenuVisible(true);
            (source.enabledSelf ? source : _root.Q<Button>("btnSave")).Focus();
        }, LoadSave, session, _previewJpeg);
    }

    private void LoadSave(SaveSlot slot)
    {
        SceneLoader.LoadSave(_storage, slot);
        Time.fixedDeltaTime = _cachedFixedDelta;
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
        if (_isPaused)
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
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public void ResumeGame()
    {
        if (!_isPaused)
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
        EnterGameplay(_cachedTimeScale, _cachedFixedDelta);
    }

    private static void EnterGameplay(float timeScale, float fixedDelta)
    {
        InputManager.Instance.ReturnToGameplay();
        Time.timeScale = timeScale > 0f ? timeScale : 1f;
        Time.fixedDeltaTime = fixedDelta > 0f ? fixedDelta : 0.02f;
        AudioListener.pause = false;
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
