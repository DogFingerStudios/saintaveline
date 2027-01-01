// AI: Assign permanent save IDs to placed pickups, controls, discoveries, containers and damageable props, including inactive prefab children.
using System;
using System.Collections.Generic;
using SaintAveline.Persistence;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class WorldObjectIds
{
    static WorldObjectIds()
    {
        EditorSceneManager.sceneSaving += (scene, _) => AssignAutomaticIds(scene);
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    AssignAutomaticIds(SceneManager.GetSceneAt(i));
                }
            }
        };
    }

    // AI: Each placed world switch needs its own save key, including doors and light switches.
    private static void AssignAutomaticIds(Scene scene)
    {
        if (!scene.isLoaded || EditorSceneManager.IsPreviewScene(scene) ||
            PrefabStageUtility.GetCurrentPrefabStage() != null || EditorApplication.isPlaying)
        {
            return;
        }
        if (Assign(scene, automaticOnly: true) > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
        }
    }

    [MenuItem("Tools/Saint Aveline/Assign World Object IDs")]
    private static void AssignActiveScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            Debug.LogWarning("Open a gameplay scene outside Play Mode to assign world IDs.");
            return;
        }
        var scene = SceneManager.GetActiveScene();
        int changed = Assign(scene);
        Debug.Log($"Assigned {changed} world IDs in {scene.name}. Save the scene to retain new IDs.");
    }

    internal static int Assign(Scene scene) => Assign(scene, automaticOnly: false);

    private static int Assign(Scene scene, bool automaticOnly)
    {
        int changed = 0;
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var objects = new List<IWorldIdentity>();
        foreach (var root in scene.GetRootGameObjects())
        {
            root.GetComponentsInChildren(true, objects);
            foreach (var item in objects)
            {
                if (Guid.TryParseExact(item.WorldId, "N", out var id) && id != Guid.Empty && used.Add(item.WorldId))
                {
                    continue;
                }
                if (automaticOnly && item is not WorldSwitch)
                {
                    continue;
                }
                var component = (MonoBehaviour)item;
                var serialized = new SerializedObject(component);
                string key = Guid.NewGuid().ToString("N");
                used.Add(key);
                serialized.FindProperty("_worldId").stringValue = key;
                serialized.ApplyModifiedProperties();
                changed++;
            }
        }
        return changed;
    }
}
