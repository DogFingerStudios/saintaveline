// AI: NavigationZoneBake tracks independent zone and agent bake inputs.
using System.Collections.Generic;
using System.IO;
using SaintAveline.Wildlife;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

internal static class NavigationZoneBake
{
    public static string Key(NavMeshSurface surface, NavigationZone zone)
    {
        return $"Library/NavigationZones/{surface.agentTypeID}-{zone.name}.hash";
    }

    public static string Fingerprint(List<NavMeshBuildSource> sources, NavMeshBuildSettings settings,
        Bounds bounds, Dictionary<int, Hash128> assets)
    {
        var hash = Hash128.Compute("IslandNavigation-616");
        hash.Append(ref bounds);
        hash.Append(ref settings);
        foreach (var source in sources)
        {
            var transform = source.transform;
            var size = source.size;
            hash.Append(ref transform);
            hash.Append(ref size);
            hash.Append((int)source.shape);
            hash.Append(source.area);
            hash.Append(source.generateLinks ? 1 : 0);
            var asset = source.sourceObject;
            if (!asset)
            {
                continue;
            }
            int key = asset.GetInstanceID();
            if (!assets.TryGetValue(key, out var dependency))
            {
                var path = AssetDatabase.GetAssetPath(asset);
                dependency = string.IsNullOrEmpty(path) ? Hash128.Compute(EditorJsonUtility.ToJson(asset)) :
                    AssetDatabase.GetAssetDependencyHash(path);
                dependency.Append(GlobalObjectId.GetGlobalObjectIdSlow(asset).ToString());
                assets.Add(key, dependency);
            }
            hash.Append(ref dependency);
        }
        return hash.ToString();
    }

    public static void Record(Dictionary<string, string> hashes)
    {
        Directory.CreateDirectory("Library/NavigationZones");
        foreach (var pair in hashes)
        {
            File.WriteAllText(pair.Key, pair.Value);
        }
    }
}
