using System.Linq;
using Unity.AI.Navigation;
using Unity.AI.Navigation.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class GameNavigationMenu
{
    private const string _menu = "Tools/Saint Aveline/Rebake Game Navigation";
    private const string _scene = "Assets/_Game/Scenes/Game.unity";

    [MenuItem(_menu, true)]
    private static bool CanBake()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode
            && SceneManager.sceneCount == 1
            && SceneManager.GetActiveScene().path == _scene;
    }

    [MenuItem(_menu)]
    private static void Bake()
    {
        var surfaces = SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<NavMeshSurface>())
            .Where(surface => surface.isActiveAndEnabled)
            .ToArray();

        if (surfaces.Length == 0)
        {
            Debug.LogWarning("No active navigation surfaces found in Game.");
            return;
        }

        Physics.SyncTransforms();
        NavMeshAssetManager.instance.StartBakingSurfaces(surfaces);
    }
}
