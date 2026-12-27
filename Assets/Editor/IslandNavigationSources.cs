// AI: IslandNavigationSources classifies island colliders and terrain for Editor navigation bakes.
using System;
using System.Collections.Generic;
using SaintAveline.Wildlife;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

internal static class IslandNavigationSources
{
    private const float _seaLevel = -5f;
    private const float _cell = 12f;

    public static List<NavMeshBuildSource> Collect(NavMeshSurface surface, Bounds bounds)
    {
        int id = surface.agentTypeID;
        var marks = new List<NavMeshBuildMarkup>();
        foreach (var m in NavMeshModifier.activeModifiers)
        {
            if (m.gameObject.scene == surface.gameObject.scene && m.AffectsAgentType(id))
            {
                marks.Add(new NavMeshBuildMarkup
                {
                    root = m.transform, overrideArea = m.overrideArea, area = m.area,
                    ignoreFromBuild = m.ignoreFromBuild, applyToChildren = m.applyToChildren,
                    overrideGenerateLinks = m.overrideGenerateLinks, generateLinks = m.generateLinks
                });
            }
        }
        var sources = new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(bounds, surface.layerMask, surface.useGeometry, surface.defaultArea,
            false, marks, false, sources);
        sources.RemoveAll(s => s.component && (s.component.gameObject.scene != surface.gameObject.scene ||
            s.component.GetComponentInParent<NavMeshAgent>() || s.component.GetComponentInParent<NavMeshObstacle>()));
        for (int i = 0; i < sources.Count; i++)
        {
            var source = sources[i];
            if (!source.component || source.area != 0)
            {
                continue;
            }
            if (source.shape == NavMeshBuildSourceShape.Terrain)
            {
                source.area = (int)GroundArea.Grassland;
            }
            else
            {
                string label = source.component.name + " " + (source.sourceObject ? source.sourceObject.name : "");
                var renderer = source.component.GetComponent<Renderer>();
                if (renderer && renderer.sharedMaterial)
                {
                    label += " " + renderer.sharedMaterial.name;
                }
                if (Contains(label, "road") || Contains(label, "asphalt"))
                {
                    source.area = (int)(Contains(label, "dirt") || Contains(label, "gravel")
                        ? GroundArea.DirtRoad : GroundArea.PavedRoad);
                }
            }
            sources[i] = source;
        }

        foreach (var terrain in Terrain.activeTerrains)
        {
            if (terrain.gameObject.scene == surface.gameObject.scene && terrain.terrainData)
            {
                Classify(terrain, bounds, sources);
            }
        }
        // AI: Append authored volumes last so designers can correct the automatic terrain areas.
        foreach (var volume in NavMeshModifierVolume.activeModifiers)
        {
            if (volume.gameObject.scene != surface.gameObject.scene || !volume.AffectsAgentType(id) ||
                (surface.layerMask.value & (1 << volume.gameObject.layer)) == 0)
            {
                continue;
            }
            var t = volume.transform;
            Vector3 size = Vector3.Scale(volume.size, t.lossyScale);
            Vector3 center = t.TransformPoint(volume.center);
            if (bounds.SqrDistance(center) > size.sqrMagnitude / 4)
            {
                continue;
            }
            AddBox(sources, center, t.rotation,
                new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)), volume.area);
        }
        return sources;
    }

    private static bool Contains(string value, string part)
    {
        return value.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static void AddBox(List<NavMeshBuildSource> sources, Vector3 center, Quaternion rotation, Vector3 size, int area)
    {
        sources.Add(new NavMeshBuildSource
        {
            shape = NavMeshBuildSourceShape.ModifierBox, area = area, size = size,
            transform = Matrix4x4.TRS(center, rotation, Vector3.one)
        });
    }

    private static void Classify(Terrain terrain, Bounds bounds, List<NavMeshBuildSource> sources)
    {
        var data = terrain.terrainData;
        var origin = terrain.GetPosition();
        var start = Vector3.Max(bounds.min, origin);
        var end = Vector3.Min(bounds.max, origin + data.size);
        if (start.x >= end.x || start.z >= end.z || end.y < _seaLevel)
        {
            return;
        }
        // AI: Anchor sampling to the terrain so overlapping zone bakes classify the same cells.
        start.x = origin.x + Mathf.Floor((start.x - origin.x) / _cell) * _cell;
        start.z = origin.z + Mathf.Floor((start.z - origin.z) / _cell) * _cell;
        end.x = Mathf.Min(origin.x + data.size.x, origin.x + Mathf.Ceil((end.x - origin.x) / _cell) * _cell);
        end.z = Mathf.Min(origin.z + data.size.z, origin.z + Mathf.Ceil((end.z - origin.z) / _cell) * _cell);
        int width = Mathf.CeilToInt((end.x - start.x) / _cell);
        int depth = Mathf.CeilToInt((end.z - start.z) / _cell);
        var density = new int[width, depth];
        foreach (var tree in data.treeInstances)
        {
            Vector3 local = origin + Vector3.Scale(tree.position, data.size) - start;
            int x = Mathf.FloorToInt(local.x / _cell);
            int z = Mathf.FloorToInt(local.z / _cell);
            if (x >= 0 && x < width && z >= 0 && z < depth)
            {
                density[x, z]++;
            }
        }

        var layers = data.terrainLayers;
        var types = new GroundArea[layers.Length];
        for (int i = 0; i < layers.Length; i++)
        {
            var layer = layers[i];
            string label = layer ? layer.name + " " + (layer.diffuseTexture ? layer.diffuseTexture.name : "") : "";
            types[i] = Contains(label, "sand") || Contains(label, "beach") ? GroundArea.Beach :
                Contains(label, "rock") || Contains(label, "cliff") ? GroundArea.RockyTerrain : GroundArea.Grassland;
        }

        // AI: Read one strip at a time to bound memory on high resolution terrain maps.
        for (int z = 0; z < depth; z++)
        {
            float length = Mathf.Min(_cell, end.z - start.z - z * _cell);
            float worldZ = start.z + z * _cell + length / 2;
            float v = (worldZ - origin.z) / data.size.z;
            float[,,] strip = null;
            // AI: Merge adjacent cells of the same area into strips to reduce the number of build sources.
            int run = sources.Count;
            for (int x = 0; x < width; x++)
            {
                float span = Mathf.Min(_cell, end.x - start.x - x * _cell);
                float worldX = start.x + x * _cell + span / 2;
                float u = (worldX - origin.x) / data.size.x;
                float y = origin.y + data.GetInterpolatedHeight(u, v);
                if (y < _seaLevel - 2)
                {
                    continue;
                }
                var type = GroundArea.Grassland;
                if (types.Length > 0)
                {
                    strip ??= data.GetAlphamaps(0, Mathf.RoundToInt(v * (data.alphamapHeight - 1)), data.alphamapWidth, 1);
                    int col = Mathf.RoundToInt(u * (data.alphamapWidth - 1));
                    int best = 0;
                    for (int k = 1; k < types.Length; k++)
                    {
                        if (strip[0, col, k] > strip[0, col, best])
                        {
                            best = k;
                        }
                    }
                    type = types[best];
                }
                float slope = data.GetSteepness(u, v);
                if (y < _seaLevel + 0.4f)
                {
                    type = GroundArea.ShallowWater;
                }
                else if (slope >= 25)
                {
                    type = GroundArea.RockyTerrain;
                }
                else if (density[x, z] >= 4)
                {
                    type = GroundArea.Forest;
                }
                if (type != GroundArea.Grassland)
                {
                    float halfHeight = 1 + _cell * Mathf.Tan(Mathf.Min(45, slope) * Mathf.Deg2Rad);
                    if (sources.Count > run)
                    {
                        var previous = sources[sources.Count - 1];
                        Vector3 center = previous.transform.GetColumn(3);
                        Vector3 size = previous.size;
                        float left = worldX - span / 2;
                        if (previous.area == (int)type && Mathf.Abs(center.x + size.x / 2 - left) < 0.01f &&
                            Mathf.Abs(center.y - y) < 1f)
                        {
                            float bottom = Mathf.Min(center.y - size.y / 2, y - halfHeight);
                            float top = Mathf.Max(center.y + size.y / 2, y + halfHeight);
                            center.x += span / 2;
                            center.y = (top + bottom) / 2;
                            previous.transform = Matrix4x4.Translate(center);
                            previous.size = new Vector3(size.x + span, top - bottom, length);
                            sources[sources.Count - 1] = previous;
                            continue;
                        }
                    }
                    AddBox(sources, new Vector3(worldX, y, worldZ), Quaternion.identity,
                        new Vector3(span, 2 * halfHeight, length), (int)type);
                }
            }
        }
    }
}
