// AI: SceneLoader manages the shared progress screen and times successful gameplay transitions.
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
    private LoadingTimings _timings;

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
        string path = LoadingHistory.FilePath;
        var history = LoadingHistory.Read(path);
        Time.timeScale = 0f;
        AudioListener.pause = true;
        try
        {
            // AI: UI events can arrive after the panel update. Allow a full frame to render zero.
            yield return null;
            yield return null;
            double start = Time.realtimeSinceStartupAsDouble;
            var progress = new LoadingProgress(history, _request != null, start);
            _timings = new LoadingTimings(start, _request != null);
            var operation = SceneManager.LoadSceneAsync(_gameplayScene, LoadSceneMode.Single);
            if (operation == null)
            {
                throw new InvalidOperationException("Unity could not start loading the gameplay scene.");
            }

            // AI: Hold activation until we observe the 90% boundary, even on a fast load.
            operation.allowSceneActivation = false;
            try
            {
                while (operation.progress < 0.9f)
                {
                    screen.SetProgress(progress.Advance(Time.realtimeSinceStartupAsDouble));
                    yield return null;
                    _timings.Frame(Time.realtimeSinceStartupAsDouble);
                }
                double activation = Time.realtimeSinceStartupAsDouble;
                _timings.BeginActivation(activation);
                progress.BeginActivation(activation);
            }
            finally
            {
                operation.allowSceneActivation = true;
            }

            while (!operation.isDone)
            {
                screen.SetProgress(progress.Advance(Time.realtimeSinceStartupAsDouble));
                yield return null;
                _timings.Frame(Time.realtimeSinceStartupAsDouble);
            }
            if (_resume == null)
            {
                // AI: Allow Start to run if the operation completed before session registration.
                yield return null;
                _timings.Frame(Time.realtimeSinceStartupAsDouble);
            }
            if (_resume == null)
            {
                throw new InvalidOperationException("The gameplay scene did not initialize its session.");
            }

            _timings.Complete(Time.realtimeSinceStartupAsDouble);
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
        history.Record(path, _timings);
        Debug.Log($"{_timings} {history.DescribeMedians(_timings.Restoring)}");
    }

    internal static GameSession OpenSession(ISaveStorage storage, string scene, Action resume)
    {
        var loader = scene == _gameplayScene ? _active : null;
        double started = Time.realtimeSinceStartupAsDouble;
        var session = loader?._request?.Complete(scene) ?? new GameSession(storage, scene, () => Time.timeAsDouble);
        if (loader != null)
        {
            loader._timings.SessionReady(Time.realtimeSinceStartupAsDouble - started);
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
