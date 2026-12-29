// AI: SceneLoader coordinates gameplay entry, timing, input protection and recovery after a failed transition.
using System;
using System.Collections;
using System.Collections.Generic;
using SaintAveline.Persistence;
using SaintAveline.Shared;
using SaintAveline.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

#if UNITY_EDITOR
    using UnityEditor;
#endif

public class SceneLoader : MonoBehaviour
{
    // AI: Editor benchmarks replace the scene source and results destination, keeping the same loading sequence.
    internal class GameLoad
    {
#if UNITY_EDITOR
        internal virtual LoadingCpuCapture StartCapture() => LoadingCpuCapture.Start();
#endif
        internal virtual AsyncOperation Load() => SceneManager.LoadSceneAsync(_gameplayScene, LoadSceneMode.Single);

        internal virtual void Record(LoadingHistory history, LoadingTimings timings)
        {
            history.Record(LoadingHistory.FilePath, timings);
            Debug.Log($"{timings} {history.DescribeMedians(timings.Restoring)}");
        }

        internal virtual void Failed()
        {
        }
    }

    private NavigationStartup _navigation;
    private Action _afterNavigation;

    internal static void WhenNavigationReady(Action restore)
    {
        if (_active && _active._navigation && _active._navigation.Total > 0)
        {
            _active._afterNavigation += restore;
            return;
        }
        restore();
    }

    private GameLoad _load;
    private const string _gameplayScene = "Game";
    private const string _menuScene = "MainMenu";
    private static SceneLoader _active;
    private static string _menuError;
    private AsyncOperation _operation;
    private Exception _failure;
    private bool _sessionFailed;
    private PanelSettings _panel;
    private SessionLoad _request;
    private Action _prepareInput;
    private StartupProfile _profile;
    private LoadingTimings _timings;
    private LoadingHistory _history;

    internal static bool IsLoading => _active != null || _menuError != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearPendingLoad()
    {
        _active = null;
        _menuError = null;
    }

    internal static string TakeMenuError()
    {
        string message = _menuError;
        _menuError = null;
        return message;
    }

    private static bool CanLoad => !IsLoading && Application.CanStreamedLevelBeLoaded(_gameplayScene);

    internal static SessionLoad PrepareContinue(ISaveRepository storage)
    {
        return CanLoad ? SessionLoad.PrepareLatest(storage, _gameplayScene, () => Time.timeAsDouble) : null;
    }

    internal static void LoadSave(PanelSettings settings, ISaveStorage storage, SaveSlot slot, Action<string> failed)
    {
        if (IsLoading)
        {
            return;
        }
        Begin(settings, failed, new SessionLoad(storage, slot, _gameplayScene, () => Time.timeAsDouble));
    }

    internal static void Begin(PanelSettings settings, Action<string> failed, SessionLoad request = null, GameLoad load = null)
    {
        if (IsLoading)
        {
            return;
        }
        if (!CanLoad || !Application.CanStreamedLevelBeLoaded(_menuScene))
        {
            failed("The game or Main Menu scene is missing from this build.");
            return;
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
            loader._load = load ?? new GameLoad();
            loader._request = request;
            _active = loader;
            loader.StartCoroutine(loader.Run(screen, failed));
        }
        catch (Exception error)
        {
            _active = null;
            Destroy(host);
            Debug.LogException(error);
            failed("Could not open the loading screen. Check the player log.");
        }
    }

    private IEnumerator Run(LoadingScreen screen, Action<string> failed)
    {
        float previousScale = Time.timeScale;
        float previousFixedDelta = Time.fixedDeltaTime;
        bool previousPause = AudioListener.pause;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        var steps = LoadGameplay(screen);
        try
        {
            while (Advance(steps))
            {
                yield return steps.Current;
            }
        }
        finally
        {
            steps.Dispose();
            SceneManager.sceneLoaded -= SceneLoaded;
            _profile?.Dispose();
            _request = null;
            _prepareInput = null;
            _active = null;
            Time.timeScale = _operation == null ? previousScale : 1f;
            AudioListener.pause = _operation == null && previousPause;
            if (_operation == null)
            {
                Time.fixedDeltaTime = previousFixedDelta;
            }
            Destroy(gameObject);
        }

        if (_failure != null)
        {
            _load.Failed();
            Recover(failed);
            yield break;
        }
        _load.Record(_history, _timings);
    }

    private bool Advance(IEnumerator steps)
    {
        // AI: Catch exceptions on the frame they occur, including those after the first yield.
        try
        {
            return steps.MoveNext();
        }
        catch (Exception error)
        {
            _failure = error;
            return false;
        }
    }

    private void Recover(Action<string> failed)
    {
        Debug.LogException(_failure);
        if (_operation == null)
        {
            failed("Could not start loading the game. Try again or check the player log.");
            return;
        }

        // AI: Once Unity accepts the switch, the previous scene cannot safely resume.
        _menuError = _sessionFailed
            ? "The game could not initialize the session. Your saves are unchanged. Try another save or start a new game."
            : "The game could not finish starting. Your saves are unchanged. Check the player log and try again.";
        SceneManager.LoadScene(_menuScene);
    }

    private void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == _gameplayScene)
        {
            _profile.SceneLoaded();
        }
    }

    private IEnumerator<object> LoadGameplay(LoadingScreen screen)
    {
#if UNITY_EDITOR
        using var capture = _load.StartCapture();
#endif
        _history = LoadingHistory.Read(LoadingHistory.FilePath);
        // AI: UI events can arrive after the panel update. Allow a full frame to render zero.
        yield return null;
        yield return null;
        double start = Time.realtimeSinceStartupAsDouble;
        var progress = new LoadingProgress(_history, _request != null, start);
        _timings = new LoadingTimings(start, _request != null);
        _operation = _load.Load();
        if (_operation == null)
        {
            throw new InvalidOperationException("Unity could not start loading the gameplay scene.");
        }

        // AI: Hold activation until we observe the 90% boundary, even on a fast load.
        _operation.allowSceneActivation = false;
        try
        {
            while (!_operation.isDone && _operation.progress < 0.9f)
            {
                screen.SetProgress(progress.Advance(Time.realtimeSinceStartupAsDouble));
                yield return null;
                _timings.Frame(Time.realtimeSinceStartupAsDouble);
            }
            double activation = Time.realtimeSinceStartupAsDouble;
            _timings.BeginActivation(activation);
            progress.BeginActivation(activation);
#if UNITY_EDITOR
            capture?.BeginActivation();
#endif
            _profile = new StartupProfile();
            SceneManager.sceneLoaded += SceneLoaded;
        }
        finally
        {
            _operation.allowSceneActivation = true;
        }

        while (!_operation.isDone)
        {
            screen.SetProgress(progress.Advance(Time.realtimeSinceStartupAsDouble));
            yield return null;
            _timings.Frame(Time.realtimeSinceStartupAsDouble);
        }
        if (_prepareInput == null && _failure == null)
        {
            // AI: Allow Start to run if the operation completed before session registration.
            yield return null;
            _timings.Frame(Time.realtimeSinceStartupAsDouble);
        }
        if (_failure != null)
        {
            yield break;
        }
        if (_prepareInput == null)
        {
            throw new InvalidOperationException("The gameplay scene did not initialize its session.");
        }

#if UNITY_EDITOR
        // AI: Collect activation samples before the navigation frames displace them.
        capture?.Ready(_timings.ActivationFrameGap);
#endif
        if (_navigation != null && _navigation.Total > 0)
        {
            _timings.BeginNavigation(Time.realtimeSinceStartupAsDouble);
            while (true)
            {
                int completed = _navigation.Completed;
                int total = _navigation.Total;
                screen.SetNavigationProgress(completed, total, progress.ReportTiles(completed, total));
                yield return null;
                _timings.Frame(Time.realtimeSinceStartupAsDouble);
                if (completed == total)
                {
                    break;
                }
                _navigation.RegisterBatch();
            }
            _navigation.ReleaseClients();
            _navigation = null;
            _afterNavigation?.Invoke();
            _afterNavigation = null;
            // AI: Give newly enabled agents a frame to run Start while gameplay is still paused.
            yield return null;
            _timings.Frame(Time.realtimeSinceStartupAsDouble);
        }
        _timings.Complete(Time.realtimeSinceStartupAsDouble);
        string report = _profile.Report();
        _profile.Dispose();
        _prepareInput();
screen.SetProgress(100);
        yield return null;
        Debug.Log(report);
    }

    internal static void DeferNavigation(NavigationStartup navigation)
    {
        var loader = _active;
        if (loader == null || navigation.gameObject.scene.name != _gameplayScene)
        {
            return;
        }
        try
        {
            if (loader._navigation != null)
            {
                throw new InvalidOperationException("Multiple navigation startup roots in the gameplay scene.");
            }
            loader._navigation = navigation;
            navigation.Prepare();
        }
        catch (Exception error)
        {
            loader._failure = error;
        }
    }

    internal static GameSession OpenSession(ISaveStorage storage, string scene, Action prepareInput)
    {
        if (scene != _gameplayScene)
        {
            return new GameSession(storage, scene, () => Time.timeAsDouble);
        }

        var loader = _active;

        // AI: Start runs outside the coroutine. Forward its failure to the transition owner.
        try
        {
            double started = Time.realtimeSinceStartupAsDouble;
            using var startup = StartupProfile.Measure("GameSession.Open");
            WorldPersistence.RequireControllers();
            var player = GameObject.FindWithTag("Player")?.GetComponent<PlayerEntity>();
            if (!player)
            {
                throw new InvalidOperationException("The gameplay scene needs an active PlayerEntity tagged Player.");
            }
            var session = loader?._request?.Complete(scene, player)
                ?? new GameSession(storage, scene, () => Time.timeAsDouble).WithPlayer(player);
            if (loader == null)
            {
                return session;
            }
            loader._timings.SessionReady(Time.realtimeSinceStartupAsDouble - started);
            loader._prepareInput = prepareInput;
            return session;
        }
        catch (Exception error) when (loader != null)
        {
            loader._sessionFailed = true;
            loader._failure = error;
            return null;
        }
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
        if (!IsLoading)
        {
            SceneManager.LoadScene(sceneName);
        }
    }

    public void QuitGame()
    {
        if (IsLoading)
        {
            return;
        }
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void ReloadScene()
    {
        LoadScene(SceneManager.GetActiveScene().name);
    }
}
