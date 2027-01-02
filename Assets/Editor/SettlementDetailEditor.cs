// AI: Pair placed buildings with their exterior prefabs and refresh settlement detail assignments.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
[CustomEditor(typeof(SettlementDetail))]
public sealed class SettlementDetailEditor : Editor
{
    private const string _folder = "Assets/Sun_Temple/Prefabs/Buildings_Prefabbed/";

    private const string _houses = "Assets/_ThirdParty/ALP_Assets/country house01/Prefabs/";

    private const string _apartments = "Assets/_ThirdParty/Buildings/FreeOpenBuilding_1.1.2/FOB_1/Prefab/Building/FOB_LOD.prefab";

    private const string _desert = "Assets/_ThirdParty/Buildings/Desert Buildings/Prefabs/Desert_Building_V";

    private const string _packs = "Assets/_ThirdParty/Buildings/";

    private const string _finalDawn = _packs + "AI_Built_Models/FinalDawn/";

    private const string _radio = _packs + "AI_Built_Models/RadioTower/";

    private static bool TryPack(string path, out string exterior)
    {
        exterior = path;
        if (string.IsNullOrEmpty(path) || !path.StartsWith(_packs, System.StringComparison.Ordinal) ||
            !path.EndsWith(".prefab", System.StringComparison.Ordinal))
        {
            return false;
        }

        string relative = path.Substring(_packs.Length);
        string model = System.IO.Path.GetFileNameWithoutExtension(path);
        switch (relative.Split('/')[0])
        {
            case "Old_Clinic":
                return relative == "Old_Clinic/prefabs/clinic.prefab";
            case "AI_Built_Models":
            case "POLYGON_OfficeBuilding":
            case "FurnishedCabin":
                if (relative != "AI_Built_Models/DowntownChurch/DowntownChurch.prefab" &&
                    relative != "AI_Built_Models/FamilyHome/FamilyHome.prefab" &&
                    relative != "AI_Built_Models/Schoolhouse/Schoolhouse.prefab" &&
                    relative != "AI_Built_Models/Pub/Pub.prefab" &&
                    relative != "AI_Built_Models/FOB_Pub_LOD/FOB_Pub_LOD.prefab" &&
                    relative != "AI_Built_Models/FinalDawn/FinalDawn.prefab" &&
                    relative != "AI_Built_Models/PoliceStation/PoliceStation.prefab" &&
                    path != _radio + "RadioShed.prefab" &&
                    model != "PF_OfficeBuilding" && model != "PF_OfficeBuilding_2Story" &&
                    model != "PFB_Building_Full" && model != "PFB_Building_Base")
                {
                    return false;
                }
                exterior = System.IO.Path.ChangeExtension(path, null) + "_Exterior.prefab";
                return true;
            case "Open_Residential_Buildings":
                return relative.Contains("/CompleteBuilding/") || relative.Contains("/CompleteBuildings/");
            case "Round_Lighthouse":
                return model == "17495_Round_Lighthouse_NEW";
            case "Wooden Houses":
                return model.StartsWith("Wooden_House", System.StringComparison.Ordinal);
            case "Abandoned Buildings":
                return model.StartsWith("house_", System.StringComparison.Ordinal);
            case "Village Buildings":
                return model.StartsWith("Village_", System.StringComparison.Ordinal);
            case "VillagePack":
                return model == "BigHousePrefab" || model == "OldHousePrefab" || model == "Well";
            default:
                return false;
        }
    }

    static SettlementDetailEditor()
    {
        EditorApplication.hierarchyChanged += Refresh;
        EditorApplication.projectChanged += Refresh;
        EditorSceneManager.sceneSaving += BeforeSave;
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "_buildings", "m_Script");
        serializedObject.ApplyModifiedProperties();
        using (new EditorGUI.DisabledScope(true))
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_buildings"), true);
        }
        var group = (SettlementDetail)target;
        if (Application.isPlaying)
        {
            var mode = (SettlementDetail.DetailMode)EditorGUILayout.EnumPopup("All settlements", SettlementDetail.Mode);
            if (mode != SettlementDetail.Mode)
            {
                SettlementDetail.SelectMode(mode);
            }
            if (GUILayout.Button("Run Phase 2 Comparison"))
            {
                SettlementDetail.RunComparison();
            }
        }
        using (new EditorGUI.DisabledScope(!CanEdit(group)))
        {
            if (GUILayout.Button("Rebuild Building Registry"))
            {
                Rebuild(group, true);
            }
        }
    }

    [MenuItem("Tools/Settlement Performance/Run Phase 2 Comparison", true)]
    private static bool CanCompare()
    {
        return Application.isPlaying && !EditorApplication.isPaused;
    }

    [MenuItem("Tools/Settlement Performance/Run Phase 2 Comparison")]
    private static void Compare()
    {
        SettlementDetail.RunComparison();
    }

    private static bool CanEdit(SettlementDetail group)
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode &&
               group.gameObject.scene.isLoaded &&
               !EditorSceneManager.IsPreviewScene(group.gameObject.scene);
    }

    private static void Refresh()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }
        foreach (var group in Object.FindObjectsByType<SettlementDetail>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (CanEdit(group))
            {
                Rebuild(group, false);
            }
        }
    }

    private static void BeforeSave(Scene scene, string path)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var group in root.GetComponentsInChildren<SettlementDetail>(true))
            {
                if (CanEdit(group))
                {
                    Rebuild(group, false);
                }
            }
        }
    }

    private static void Collect(Transform parent, List<(Transform interior, GameObject exterior)> pairs, List<string> missing)
    {
        foreach (Transform child in parent)
        {
            if (child.TryGetComponent<SettlementDetail>(out _))
            {
                continue;
            }
            if (!PrefabUtility.IsAnyPrefabInstanceRoot(child.gameObject))
            {
                Collect(child, pairs, missing);
                continue;
            }

            string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(child.gameObject);
            string solid;
            Transform interior = child;
            if (path == _radio + "RadioTower.prefab")
            {
                // AI: Register the nested shed independently and keep the beacon outside the mast swap.
                Collect(child, pairs, missing);
                interior = child.Find("Mast");
                if (!interior)
                {
                    missing.Add($"{child.name} needs its Mast child");
                    continue;
                }
                solid = _radio + "RadioTower_Exterior.prefab";
            }
            else if (path == _finalDawn + "FinalDawnApproach.prefab")
            {
                // AI: Only swap the watch room. The gate, perimeter and outdoor lights stay independent.
                interior = child.Find("Guardhouse");
                if (!interior)
                {
                    missing.Add($"{child.name} needs its Guardhouse child");
                    continue;
                }
                solid = _finalDawn + "Guardhouse_Exterior.prefab";
            }
            else if (!string.IsNullOrEmpty(path) && path.StartsWith(_desert, System.StringComparison.Ordinal) &&
                path.Length == _desert.Length + 8 && path[_desert.Length] >= '1' && path[_desert.Length] <= '5' &&
                path.EndsWith(".prefab", System.StringComparison.Ordinal))
            {
                // AI: These models already consist of a single exterior mesh.
                solid = path;
            }
            else if (path == _apartments || path == _houses + "House_Prefab.prefab" || path == _houses + "House_Green_Prefab.prefab")
            {
                solid = System.IO.Path.ChangeExtension(path, null) + "_Exterior.prefab";
            }
            else if (!string.IsNullOrEmpty(path) && path.StartsWith(_folder + "Bld_", System.StringComparison.Ordinal))
            {
                // AI: Stop at the building root to skip its furniture and nested props.
                int suffix = path.LastIndexOf("_Interior", System.StringComparison.Ordinal);
                if (suffix < 0)
                {
                    continue;
                }
                solid = path.Substring(0, suffix) + ".prefab";
            }
            else if (!TryPack(path, out solid))
            {
                Collect(child, pairs, missing);
                continue;
            }
            var exterior = AssetDatabase.LoadAssetAtPath<GameObject>(solid);
            if (!exterior)
            {
                missing.Add($"{child.name} needs {solid}");
                continue;
            }
            pairs.Add((interior, exterior));
        }
    }

    private static void Rebuild(SettlementDetail group, bool manual)
    {
        var pairs = new List<(Transform interior, GameObject exterior)>();
        var missing = new List<string>();
        Collect(group.transform, pairs, missing);
        using var data = new SerializedObject(group);
        var entries = data.FindProperty("_buildings");
        bool changed = entries.arraySize != pairs.Count;
        if (changed)
        {
            entries.arraySize = pairs.Count;
        }
        for (int i = 0; i < pairs.Count; i++)
        {
            var entry = entries.GetArrayElementAtIndex(i);
            var interior = entry.FindPropertyRelative("Interior");
            var exterior = entry.FindPropertyRelative("Exterior");
            if (interior.objectReferenceValue != pairs[i].interior || exterior.objectReferenceValue != pairs[i].exterior)
            {
                interior.objectReferenceValue = pairs[i].interior;
                exterior.objectReferenceValue = pairs[i].exterior;
                changed = true;
            }
        }
        if (changed)
        {
            // AI: Automatic updates follow hierarchy undo without adding a second undo step.
            if (manual)
            {
                data.ApplyModifiedProperties();
            }
            else
            {
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            if (PrefabUtility.IsPartOfPrefabInstance(group))
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(group);
            }
            EditorSceneManager.MarkSceneDirty(group.gameObject.scene);
        }
        if (missing.Count > 0)
        {
            Debug.LogWarning($"{group.name} skipped buildings with missing exteriors.\n{string.Join("\n", missing)}", group);
        }
    }
}
