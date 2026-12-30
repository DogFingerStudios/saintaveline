// AI: WeatherSurfaces applies shared weather materials and restores the original terrain, roads and grass settings.
using System.Collections.Generic;
using UnityEngine;

namespace KeepDriving
{
    [System.Serializable]
    internal sealed class WeatherSurfaces
    {
        [System.Serializable]
        private sealed class RoadSurface
        {
            [SerializeField] private Material _original;
            [SerializeField] private Material _weather;

            public Material Original => _original;
            public Material Weather => _weather;
        }

        [SerializeField] private Material _terrainMaterial;
        [SerializeField] private Transform[] _roadRoots;
        [SerializeField] private RoadSurface[] _roadSurfaces;

        private readonly Dictionary<Terrain, Material> _terrainOriginals = new();
        private readonly Dictionary<TerrainData, Vector2> _grass = new();
        private readonly Dictionary<MeshRenderer, Material> _roadOriginals = new();
        private readonly HashSet<Collider> _roads = new();

        public bool IsGround(Collider collider)
        {
            return collider is TerrainCollider || _roads.Contains(collider);
        }

        public void Initialize()
        {
            bool useTerrainMaterial = CanRender(_terrainMaterial);
            foreach (Terrain terrain in Terrain.activeTerrains)
            {
                TerrainData data = terrain.terrainData;
                _grass[data] = new Vector2(data.wavingGrassStrength, data.wavingGrassSpeed);
                if (useTerrainMaterial && terrain.materialTemplate)
                {
                    _terrainOriginals.Add(terrain, terrain.materialTemplate);
                    terrain.materialTemplate = _terrainMaterial;
                }
            }

            if (_roadRoots == null || _roadSurfaces == null)
            {
                return;
            }

            var materials = new Dictionary<Material, Material>();
            foreach (RoadSurface surface in _roadSurfaces)
            {
                if (surface != null && surface.Original)
                {
                    materials[surface.Original] = CanRender(surface.Weather) ? surface.Weather : null;
                }
            }

            // AI: The street atlas is also used by props. Only change road meshes.
            foreach (Transform root in _roadRoots)
            {
                if (!root)
                {
                    continue;
                }

                foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Material original = renderer.sharedMaterial;
                    if (!original || !materials.TryGetValue(original, out Material weather))
                    {
                        continue;
                    }

                    if (weather && _roadOriginals.TryAdd(renderer, original))
                    {
                        renderer.sharedMaterial = weather;
                    }
                    foreach (Collider collider in renderer.GetComponents<Collider>())
                    {
                        _roads.Add(collider);
                    }
                }
            }
        }

        private static bool CanRender(Material material)
        {
            if (!material)
            {
                return false;
            }

            if (material.shader && material.shader.isSupported && material.FindPass("ForwardLit") >= 0)
            {
                return true;
            }

            Debug.LogWarning($"[Weather] Cannot render {material.name} on {SystemInfo.graphicsDeviceType}. Keeping the original material.", material);
            return false;
        }

        public void ApplyGrassWind(float wind)
        {
            foreach (var pair in _grass)
            {
                if (pair.Key)
                {
                    pair.Key.wavingGrassStrength = Mathf.Lerp(pair.Value.x, 1f, wind);
                    pair.Key.wavingGrassSpeed = Mathf.Lerp(pair.Value.y, 1f, wind);
                }
            }
        }

        public void Restore()
        {
            ApplyGrassWind(0f);
            _grass.Clear();
            foreach (var pair in _terrainOriginals)
            {
                if (pair.Key)
                {
                    pair.Key.materialTemplate = pair.Value;
                }
            }
            foreach (var pair in _roadOriginals)
            {
                if (pair.Key)
                {
                    pair.Key.sharedMaterial = pair.Value;
                }
            }
            _roads.Clear();
            _roadOriginals.Clear();
            _terrainOriginals.Clear();
        }
    }
}
