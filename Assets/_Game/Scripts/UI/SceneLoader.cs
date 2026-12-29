// AI: SceneLoader keeps one progress screen alive until the destination session is ready.
using System;
using System.Collections;
using SaintAveline.Persistence;
using SaintAveline.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

#if UNITY_EDITOR
    using UnityEditor;
#endif

public class SceneLoader : MonoBehaviour
{
    private const string _gameplayScene = "Game";
    private static SceneLoader _active;
    private PanelSettings _panel;
    private SessionLoad _request;
    private Action _resume;

    internal static bool IsLoading => _active != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearPendingLoad()
    {
        _active = null;
    }

    private static bool CanLoad => !IsLoading && Application.CanStreamedLevelBeLoaded(_gameplayScene);

    internal static SessionLoad PrepareContinue(ISaveRepository storage)
    {
        return CanLoad ? SessionLoad.PrepareLatest(storage, _gameplayScene, () => Time.timeAsDouble) : null;
    }

    internal static void LoadSave(PanelSettings settings, ISaveStorage storage, SaveSlot slot)
    {
        Begin(settings, new SessionLoad(storage, slot, _gameplayScene, () => Time.timeAsDouble));
    }

    internal static void Begin(PanelSettings settings, SessionLoad request = null)
    {
        if (IsLoading)
        {
            return;
        }
        if (!CanLoad)
        {
            throw new InvalidOperationException("The gameplay scene is unavailable.");
        }

        var host = new GameObject("Loading Screen");
        host.SetActive(false);
        DontDestroyOnLoad(host);
        var loader = host.AddComponent<SceneLoader>();
        try
        {
            // AI: Keep the menu's scaling without changing its shared panel or inheriting its lifetime.
            loader._panel = Instantiate(settings);
            loader._panel.sortingOrder = 32000;
            var document = host.AddComponent<UIDocument>();
            document.panelSettings = loader._panel;
            host.SetActive(true);
            var screen = new LoadingScreen(request?.Name);
            document.rootVisualElement.Add(screen);
            loader._request = request;
            _active = loader;
            loader.StartCoroutine(loader.LoadGameplay(screen));
        }
        catch
        {
            _active = null;
            Destroy(host);
            throw;
        }
    }

    private IEnumerator LoadGameplay(LoadingScreen screen)
    {
        float previousScale = Time.timeScale;
        bool previousPause = AudioListener.pause;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        try
        {
            // AI: UI events can arrive after the panel update. Allow a full frame to render zero.
            yield return null;
            yield return null;
            var operation = SceneManager.LoadSceneAsync(_gameplayScene, LoadSceneMode.Single);
            if (operation == null)
            {
                throw new InvalidOperationException("Unity could not start loading the gameplay scene.");
            }

            // AI: Frame yields continue even when loading from a paused game.
            while (!operation.isDone)
            {
                screen.ReportSceneProgress(operation.progress);
                yield return null;
            }

            screen.ReportSceneProgress(1f);
            yield return null;
            if (_resume == null)
            {
                throw new InvalidOperationException("The gameplay scene did not initialize its session.");
            }

            screen.SetProgress(100);
            yield return null;
        }
        finally
        {
            _active = null;
            Time.timeScale = previousScale;
            AudioListener.pause = previousPause;
            Destroy(gameObject);
        }
        _resume();
    }

    internal static GameSession OpenSession(ISaveStorage storage, string scene, Action resume)
    {
        var loader = scene == _gameplayScene ? _active : null;
        var session = loader?._request?.Complete(scene) ?? new GameSession(storage, scene, () => Time.timeAsDouble);
        if (loader != null)
        {
            loader._resume = resume;
        }
        return session;
    }

    private void OnDestroy()
    {
        if (_panel != null)
        {
            Destroy(_panel);
        }
    }

    public void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void ReloadScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
