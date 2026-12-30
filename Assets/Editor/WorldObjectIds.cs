// AI: Assign permanent save IDs to placed pickups, controls, containers and damageable props, including inactive prefab children.
using System;
using System.Collections.Generic;
using SaintAveline.Persistence;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class WorldObjectIds
{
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

    internal static int Assign(Scene scene)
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
