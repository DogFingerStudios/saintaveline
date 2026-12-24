using System.Collections.Generic;
using UnityEngine;

namespace KeepDriving
{
    [System.Serializable]
    internal sealed class WeatherSurfaces
    {
        [SerializeField] private Shader _terrainShader;
        [SerializeField] private Shader _roadShader;
        [SerializeField] private Transform[] _roadRoots;
        [SerializeField] private Material[] _roadMaterials;

        private readonly Dictionary<Terrain, Material> _terrainOriginals = new();
        private readonly Dictionary<TerrainData, Vector2> _grass = new();
        private readonly Dictionary<MeshRenderer, Material> _roadOriginals = new();
        private readonly Dictionary<Material, Material> _variants = new();
        private readonly HashSet<Collider> _roads = new();

        public bool IsGround(Collider collider)
        {
            return collider is TerrainCollider || _roads.Contains(collider);
        }

        public void Initialize()
        {
            foreach (Terrain terrain in Terrain.activeTerrains)
            {
                TerrainData data = terrain.terrainData;
                _grass[data] = new Vector2(data.wavingGrassStrength, data.wavingGrassSpeed);
                if (_terrainShader && terrain.materialTemplate)
                {
                    _terrainOriginals.Add(terrain, terrain.materialTemplate);
                    terrain.materialTemplate = Variant(terrain.materialTemplate, _terrainShader);
                }
            }

            if (!_roadShader || _roadRoots == null || _roadMaterials == null)
            {
                return;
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
                    if (!original || System.Array.IndexOf(_roadMaterials, original) < 0 ||
                        !_roadOriginals.TryAdd(renderer, original))
                    {
                        continue;
                    }

                    renderer.sharedMaterial = Variant(original, _roadShader);
                    foreach (Collider collider in renderer.GetComponents<Collider>())
                    {
                        _roads.Add(collider);
                    }
                }
            }
        }

        private Material Variant(Material source, Shader shader)
        {
            if (!_variants.TryGetValue(source, out Material variant))
            {
                variant = new Material(source)
                {
                    shader = shader
                };
                _variants.Add(source, variant);
            }

            return variant;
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
            foreach (Material variant in _variants.Values)
            {
                Object.Destroy(variant);
            }
            _variants.Clear();
            _roads.Clear();
            _roadOriginals.Clear();
            _terrainOriginals.Clear();
        }
    }
}
