// AI: SceneLoader switches scenes and hands a validated save to the next gameplay session.
using SaintAveline.Persistence;
using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
    using UnityEditor;
#endif

public class SceneLoader : MonoBehaviour
{
    private const string _gameplayScene = "Game";
    private static SessionLoad _pending;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearPendingLoad()
    {
        _pending = null;
    }

    private static bool CanLoad => _pending == null && Application.CanStreamedLevelBeLoaded(_gameplayScene);

    internal static SessionLoad PrepareContinue(ISaveRepository storage)
    {
        return CanLoad ? SessionLoad.PrepareLatest(storage, _gameplayScene, () => Time.timeAsDouble) : null;
    }

    internal static void LoadSave(ISaveStorage storage, SaveSlot slot)
    {
        LoadSave(new SessionLoad(storage, slot, _gameplayScene, () => Time.timeAsDouble));
    }

    internal static void LoadSave(SessionLoad request)
    {
        if (!CanLoad)
        {
            throw new System.InvalidOperationException("The gameplay scene is unavailable or already loading.");
        }

        if (SceneManager.LoadSceneAsync(request.Scene, LoadSceneMode.Single) == null)
        {
            throw new System.InvalidOperationException("Unity could not start loading the gameplay scene.");
        }
        _pending = request;
        Time.timeScale = 0f;
    }

    internal static GameSession TakeSession(string scene)
    {
        if (_pending == null || _pending.Scene != scene)
        {
            return null;
        }
        var request = _pending;
        _pending = null;
        return request.Complete(scene);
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
