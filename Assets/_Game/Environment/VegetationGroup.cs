using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
#endif

// AI: The EditorOnly hierarchy indexes native terrain content without duplicating renderers.
[DisallowMultipleComponent]
public sealed class VegetationGroup : MonoBehaviour
{
#if UNITY_EDITOR
    [System.Serializable]
    private sealed class Tile
    {
        [SerializeField] private Terrain _terrain = default;
        [SerializeField] private TerrainData _source = default;
        [SerializeField] private int _start = default;
        [SerializeField] private int _end = default;

        public Terrain Terrain => _terrain;
        public TerrainData Source => _source;
        public int Start => _start;
        public int End => _end;
    }

    [SerializeField] private bool _isRoot = default;
    [SerializeField] private GameObject _prototype = default;
    [SerializeField] private Tile[] _tiles = System.Array.Empty<Tile>();

    private const string _menu = "Tools/Saint Aveline/Bake Vegetation";
    private const string _folder = "Assets/_Game/Terrain/VegetationBakes";

    private static VegetationGroup FindRoot()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            return null;
        }

        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<VegetationGroup>(true))
            .SingleOrDefault(group => group._isRoot);
    }

    [MenuItem(_menu, true)]
    private static bool CanBake()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling && FindRoot() != null;
    }

    [MenuItem(_menu)]
    private static void Bake()
    {
        if (!CanBake())
        {
            return;
        }

        var root = FindRoot();
        var groups = root.GetComponentsInChildren<VegetationGroup>(true).Where(group => !group._isRoot).ToArray();
        var settings = groups.Single(group => group._prototype == null);
        var outputs = new List<(Terrain terrain, TerrainData data)>();
        var created = new List<string>();
        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Bake Vegetation");
        try
        {
            // AI: Prepare all outputs before changing scene references.
            foreach (var tile in settings._tiles)
            {
                var terrain = tile.Terrain;
                EditorUtility.DisplayProgressBar("Bake Vegetation", terrain.name, (float)outputs.Count / settings._tiles.Length);
                if (terrain.terrainData != tile.Source && !AssetDatabase.GetAssetPath(terrain.terrainData).StartsWith(_folder + "/"))
                {
                    throw new System.InvalidOperationException($"Unexpected terrain asset on {terrain.name}. Check the source before baking.");
                }

                outputs.Add((terrain, Filter(tile, groups, created, root.enabled)));
            }

            bool optimized = root.enabled && settings.enabled && settings.gameObject.activeInHierarchy;
            foreach (var (terrain, data) in outputs)
            {
                var collider = terrain.GetComponent<TerrainCollider>();
                Undo.RecordObject(terrain, "Bake Vegetation");
                if (collider != null && collider.terrainData != data)
                {
                    Undo.RecordObject(collider, "Bake Vegetation");
                    collider.terrainData = data;
                }

                terrain.terrainData = data;
                terrain.treeDistance = optimized ? 1500f : 5000f;
                terrain.treeBillboardDistance = optimized ? 150f : 2000f;
                terrain.detailObjectDistance = optimized ? 70f : 485f;
                terrain.detailObjectDensity = optimized ? 0.5f : 1f;
                terrain.Flush();
            }

            Undo.FlushUndoRecordObjects();
            Undo.CollapseUndoOperations(undo);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            SceneView.RepaintAll();
            Debug.Log($"Vegetation baked with {outputs.Sum(item => item.data.treeInstanceCount):N0} trees. Save the scene to keep this selection.", root);
        }
        catch
        {
            Undo.FlushUndoRecordObjects();
            Undo.RevertAllDownToGroup(undo);
            foreach (string path in created)
            {
                AssetDatabase.DeleteAsset(path);
            }
            throw;
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    private static TerrainData Filter(Tile tile, VegetationGroup[] groups, List<string> created, bool enabled)
    {
        var source = tile.Source;
        var trees = source.treePrototypes;
        var details = source.detailPrototypes;
        var exclusions = new List<(int start, int end, int type)>();
        var layers = new List<int>();
        int last = 0;
        foreach (var group in groups)
        {
            if (group._prototype == null)
            {
                continue;
            }

            var range = group._tiles.SingleOrDefault(entry => entry.Terrain == tile.Terrain);
            if (range == null)
            {
                continue;
            }

            last = Mathf.Max(last, range.End);
            if (enabled && group.enabled && group.gameObject.activeInHierarchy)
            {
                continue;
            }

            if (range.End > range.Start)
            {
                int type = System.Array.FindIndex(trees, item => item.prefab == group._prototype);
                if (type < 0)
                {
                    throw new System.InvalidOperationException($"Missing tree prototype {group.name} on {source.name}");
                }
                exclusions.Add((range.Start, range.End, type));
            }
            else
            {
                int layer = System.Array.FindIndex(details, item => item.prototype == group._prototype);
                if (layer < 0)
                {
                    throw new System.InvalidOperationException($"Missing detail prototype {group.name} on {source.name}");
                }
                layers.Add(layer);
            }
        }

        if (exclusions.Count == 0 && layers.Count == 0)
        {
            return source;
        }

        if (exclusions.Count > 0 && last != source.treeInstanceCount)
        {
            throw new System.InvalidOperationException($"Tree count changed on {source.name}. Refresh phase ranges before filtering trees.");
        }

        // AI: Keep each baked combination separate so undo and returning to the source are lossless.
        if (EditorUtility.IsDirty(source))
        {
            throw new System.InvalidOperationException($"Save changes to {source.name} before baking vegetation.");
        }
        string original = AssetDatabase.GetAssetPath(source);
        string signature = AssetDatabase.GetAssetDependencyHash(original) + "|" + string.Join(",", exclusions) + "|" + string.Join(",", layers);
        string path = $"{_folder}/{source.name}_{Hash128.Compute(signature)}.asset";
        var output = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
        if (output != null)
        {
            return output;
        }

        if (!AssetDatabase.IsValidFolder(_folder))
        {
            AssetDatabase.CreateFolder("Assets/_Game/Terrain", "VegetationBakes");
        }

        if (!AssetDatabase.CopyAsset(original, path))
        {
            throw new System.IO.IOException($"Could not create {path}");
        }
        created.Add(path);
        output = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
        if (exclusions.Count > 0)
        {
            var instances = source.treeInstances;
            var keep = new List<TreeInstance>(instances.Length);
            for (int index = 0; index < instances.Length; index++)
            {
                var tree = instances[index];
                bool excluded = false;
                foreach (var rule in exclusions)
                {
                    if (index >= rule.start && index < rule.end && tree.prototypeIndex == rule.type)
                    {
                        excluded = true;
                        break;
                    }
                }
                if (!excluded)
                {
                    keep.Add(tree);
                }
            }
            output.SetTreeInstances(keep.ToArray(), false);
        }

        if (layers.Count > 0)
        {
            // AI: Clear only the disabled detail layers, one square terrain patch at a time.
            int size = output.detailResolutionPerPatch;
            if (size <= 0 || output.detailHeight % size != 0 || output.detailWidth % size != 0)
            {
                throw new System.InvalidOperationException("Invalid terrain detail patch dimensions.");
            }
            var empty = new int[size, size];
            foreach (int layer in layers)
            {
                for (int y = 0; y < output.detailHeight; y += size)
                {
                    for (int x = 0; x < output.detailWidth; x += size)
                    {
                        output.SetDetailLayer(x, y, layer, empty);
                    }
                }
            }
        }
        EditorUtility.SetDirty(output);
        AssetDatabase.SaveAssetIfDirty(output);
        return output;
    }

    [CustomEditor(typeof(VegetationGroup))]
    public sealed class GroupInspector : Editor
    {
        public override void OnInspectorGUI()
        {
            var group = (VegetationGroup)target;
            EditorGUILayout.HelpBox("Toggle phases or individual types in the Hierarchy, then bake in Edit Mode. Phase 1 controls draw settings. Enable everything and bake before editing the original terrain.", UnityEditor.MessageType.Info);
            bool canBake = CanBake();
            using (new EditorGUI.DisabledScope(!canBake))
            {
                if (GUILayout.Button("Bake Vegetation"))
                {
                    Bake();
                }
            }
            if (group._isRoot)
            {
                return;
            }

            if (group._prototype != null)
            {
                EditorGUILayout.ObjectField("Source prefab", group._prototype, typeof(GameObject), false);
            }

            foreach (var tile in group._tiles)
            {
                var terrain = tile.Terrain;
                if (terrain == null || terrain.terrainData == null)
                {
                    EditorGUILayout.HelpBox("Missing terrain reference", UnityEditor.MessageType.Warning);
                    continue;
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(terrain.name))
                    {
                        Selection.activeGameObject = terrain.gameObject;
                    }

                    if (tile.End > tile.Start && canBake && SceneView.lastActiveSceneView != null && GUILayout.Button("Locate source", GUILayout.Width(105)))
                    {
                        LocateTree(tile, group._prototype);
                    }
                }
            }
        }

        private static void LocateTree(Tile tile, GameObject prototype)
        {
            var terrain = tile.Terrain;
            var data = FindRoot().GetComponentsInChildren<VegetationGroup>(true)
                .Single(group => !group._isRoot && group._prototype == null)
                ._tiles.Single(entry => entry.Terrain == terrain).Source;
            var types = data.treePrototypes;
            // AI: Phases 2 and 3 share prefabs. Restrict lookup to the original phase range.
            for (int index = tile.Start; index < Mathf.Min(tile.End, data.treeInstanceCount); index++)
            {
                var tree = data.GetTreeInstance(index);
                if (types[tree.prototypeIndex].prefab == prototype)
                {
                    var position = terrain.GetPosition() + Vector3.Scale(tree.position, data.size);
                    SceneView.lastActiveSceneView.Frame(new Bounds(position + Vector3.up * 10f, Vector3.one * 28f), false);
                    return;
                }
            }

            Debug.LogWarning("No matching tree in this phase range. The terrain may have been repainted.", terrain);
        }
    }
#endif
}
