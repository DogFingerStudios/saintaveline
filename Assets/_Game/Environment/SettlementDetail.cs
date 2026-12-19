using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class SettlementDetail : MonoBehaviour
{
    [Serializable]
    private class Building
    {
        public Transform Interior = null;
        public GameObject Exterior = null;
    }

    [SerializeField] private Building[] _buildings = Array.Empty<Building>();
    [SerializeField, Min(1)] private float _interiorDistance = 18f;
    [SerializeField, Min(1)] private float _facadeDistance = 90f;
    [SerializeField, Min(1)] private float _silhouetteDistance = 250f;
    [SerializeField, Min(0)] private float _margin = 6f;

    private readonly Dictionary<GameObject, List<Part>> _cache = new();
    private readonly List<View> _views = new();
    private readonly Dictionary<GameObject, ExteriorBatch> _batches = new();
    private Transform _player;
    private float _nextCheck;
    private bool _prepared;
    private bool _baseline;
    private Coroutine _benchmark;
    private SettlementDetail[] _participants;

    private class Part
    {
        public Material Material;
        public Mesh Mesh;
        public int LastLevel;
    }

    private sealed class NativeDetail
    {
        private readonly List<(LODGroup group, int medium, int far)> _walls = new();
        private readonly Renderer[] _props;

        public NativeDetail(Transform root, bool residential)
        {
            if (!residential)
            {
                _props = Array.Empty<Renderer>();
                return;
            }

            // AI: Keep the authored positions of stackable wings, including mirrored buildings.
            foreach (var group in root.GetComponentsInChildren<LODGroup>(true))
            {
                if (group.lodCount < 2)
                {
                    continue;
                }
                var levels = group.GetLODs();
                int medium = -1;
                int far = -1;
                for (int i = 1; i < levels.Length; i++)
                {
                    foreach (var renderer in levels[i].renderers)
                    {
                        if (!renderer || !renderer.name.StartsWith("ORB_", StringComparison.Ordinal))
                        {
                            continue;
                        }
                        if (renderer.name.Contains("_Detail_2"))
                        {
                            medium = i;
                        }
                        if (renderer.name.Contains("_Detail_3"))
                        {
                            far = i;
                        }
                    }
                }
                if (medium >= 0 || far >= 0)
                {
                    _walls.Add((group, medium, Math.Max(medium, far)));
                }
            }

            // AI: Some modular buildings have no whole-building silhouette. Keep all structural pieces.
            _props = root.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => !r.forceRenderingOff && IsFurniture(r.name)).ToArray();
        }

        private static bool IsFurniture(string label)
        {
            int separator = label.IndexOf('_');
            string type = separator < 0 ? label : label.Substring(0, separator);
            return type is "Chair" or "Table" or "Cabinet" or "Radiator" or "Bed" or "Oven" or
                "TrashCan" or "Fridge" or "Shelves" or "Toilet" or "Sofa" or "Drawer" or "Bath";
        }

        public void Show(int level)
        {
            foreach (var wall in _walls)
            {
                if (wall.group)
                {
                    // AI: Release the override at close range so the original LOD thresholds work again.
                    wall.group.ForceLOD(level < 2 ? -1 : level == 2 ? wall.medium : wall.far);
                }
            }
            foreach (var prop in _props)
            {
                if (prop)
                {
                    prop.forceRenderingOff = level > 0;
                }
            }
        }
    }

    private class View
    {
        public Transform Root;
        public Bounds Bounds;
        public GameObject Shell;
        public GameObject Trim;
        public GameObject Frames;
        public LODGroup ExteriorLods;
        public Renderer[] ExteriorRenderers;
        public Renderer[] Renderers;
        public Light[] Lights;
        public ParticleSystem[] Effects;
        public int Level;
        public NativeDetail Native;
        public Renderer[] ShadowCasters;
        public ReflectionProbe[] Probes;

        public void Show(int level)
        {
            if (level == Level)
            {
                return;
            }

            if (ShadowCasters != null && (Level == 3 || level == 3))
            {
                foreach (var renderer in ShadowCasters)
                {
                    if (renderer)
                    {
                        renderer.shadowCastingMode = level == 3 ? ShadowCastingMode.Off : ShadowCastingMode.On;
                    }
                }
            }
            if (Native != null)
            {
                Native.Show(level);
                Level = level;
                return;
            }

            bool near = level == 0;
            if (near || Level == 0)
            {
                foreach (var renderer in Renderers)
                {
                    if (renderer)
                    {
                        renderer.forceRenderingOff = !near;
                    }
                }
                foreach (var probe in Probes)
                {
                    if (probe)
                    {
                        probe.enabled = near;
                    }
                }
                foreach (var light in Lights)
                {
                    if (light)
                    {
                        light.enabled = near;
                    }
                }
                foreach (var effect in Effects)
                {
                    if (!effect)
                    {
                        continue;
                    }
                    if (near)
                    {
                        effect.Play(false);
                    }
                    else
                    {
                        effect.Pause(false);
                    }
                }
            }
            if (ExteriorLods)
            {
                Shell.SetActive(!near);
                if (!near)
                {
                    ExteriorLods.ForceLOD(level == 1 ? 0 : 1);
                    foreach (var renderer in ExteriorRenderers)
                    {
                        renderer.shadowCastingMode = level == 3 ? ShadowCastingMode.Off : ShadowCastingMode.On;
                    }
                }
                Level = level;
                return;
            }
            Trim.SetActive(level == 1);
            if (Frames)
            {
                Frames.SetActive(level <= 2);
            }
            Shell.SetActive(!near);
            Level = level;
        }
    }

    private sealed class ExteriorBatch
    {
        private sealed class Copy
        {
            public MeshRenderer Renderer;
            public bool Instanced;
            public bool Cast = true;

            public void SetInstanced(bool value)
            {
                if (Instanced != value && Renderer)
                {
                    Renderer.forceRenderingOff = value;
                    Instanced = value;
                }
            }
        }

        private readonly Mesh _mesh;
        private readonly Material _material;
        private readonly List<Copy> _copies = new();
        private readonly Matrix4x4[] _lit = new Matrix4x4[256];
        private readonly Matrix4x4[] _distant = new Matrix4x4[256];

        public ExteriorBatch(GameObject source)
        {
            // AI: Static batching may replace the scene mesh. Use the original local-space asset.
            _mesh = source.GetComponent<MeshFilter>().sharedMesh;
            _material = source.GetComponent<MeshRenderer>().sharedMaterial;
        }

        public void Add(MeshRenderer renderer)
        {
            if (renderer && !renderer.forceRenderingOff)
            {
                _copies.Add(new Copy { Renderer = renderer });
            }
        }

        public void Restore()
        {
            foreach (var copy in _copies)
            {
                copy.SetInstanced(false);
            }
        }

        public void Draw(Vector3 eye, Vector3 player, float near, float far, float margin)
        {
            if (!_mesh || !_material || !_material.enableInstancing || !SystemInfo.supportsInstancing ||
                _mesh.subMeshCount != 1)
            {
                Restore();
                return;
            }

            int lit = 0;
            int distant = 0;
            foreach (var copy in _copies)
            {
                var r = copy.Renderer;
                if (!r || !r.enabled || !r.gameObject.activeInHierarchy || r.gameObject.layer != 0 ||
                    r.renderingLayerMask != 1 || r.lightmapIndex >= 0 || r.sharedMaterial != _material ||
                    r.HasPropertyBlock() || r.shadowCastingMode != ShadowCastingMode.On || !r.receiveShadows)
                {
                    copy.SetInstanced(false);
                    continue;
                }
                var bounds = r.bounds;
                float distance = Mathf.Min(bounds.SqrDistance(eye), bounds.SqrDistance(player));
                float cutoff = near + (copy.Instanced ? 0 : margin);
                if (distance <= cutoff * cutoff)
                {
                    copy.SetInstanced(false);
                    continue;
                }

                float shadowLimit = far + (copy.Cast ? margin : 0);
                copy.Cast = distance <= shadowLimit * shadowLimit;
                copy.SetInstanced(true);
                if (copy.Cast)
                {
                    _lit[lit++] = r.transform.localToWorldMatrix;
                    if (lit == _lit.Length)
                    {
                        Submit(_lit, lit, ShadowCastingMode.On);
                        lit = 0;
                    }
                }
                else
                {
                    _distant[distant++] = r.transform.localToWorldMatrix;
                    if (distant == _distant.Length)
                    {
                        Submit(_distant, distant, ShadowCastingMode.Off);
                        distant = 0;
                    }
                }
            }
            Submit(_lit, lit, ShadowCastingMode.On);
            Submit(_distant, distant, ShadowCastingMode.Off);
        }

        private void Submit(Matrix4x4[] matrices, int count, ShadowCastingMode shadows)
        {
            if (count == 0)
            {
                return;
            }
            var parameters = new RenderParams(_material)
            {
                layer = 0,
                renderingLayerMask = 1,
                shadowCastingMode = shadows,
                receiveShadows = true,
                lightProbeUsage = LightProbeUsage.BlendProbes
            };
            Graphics.RenderMeshInstanced(parameters, _mesh, 0, matrices, count);
        }
    }

    private void LateUpdate()
    {
        if (_baseline)
        {
            return;
        }
        var camera = Camera.main;
        if (!camera)
        {
            foreach (var batch in _batches.Values)
            {
                batch.Restore();
            }
            return;
        }
        if (!_player)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            _player = player ? player.transform : camera.transform;
        }
        if (!_prepared)
        {
            _prepared = true;
            foreach (var building in _buildings)
            {
                if (building.Interior && building.Exterior)
                {
                    Prepare(building);
                }
            }
        }

        // AI: Instanced draws last a single frame. Only the other buildings can throttle their checks.
        foreach (var batch in _batches.Values)
        {
            batch.Draw(camera.transform.position, _player.position, _interiorDistance, _silhouetteDistance, _margin);
        }
        if (Time.unscaledTime < _nextCheck)
        {
            return;
        }
        _nextCheck = Time.unscaledTime + 0.15f;
        foreach (var view in _views)
        {
            if (!view.Root)
            {
                continue;
            }
            float distance = view.Bounds.SqrDistance(camera.transform.position);
            if (_player)
            {
                distance = Mathf.Min(distance, view.Bounds.SqrDistance(_player.position));
            }
            float near = _interiorDistance + (view.Level == 0 ? _margin : 0f);
            float medium = _facadeDistance + (view.Level == 1 ? _margin : 0f);
            float far = _silhouetteDistance + (view.Level == 2 ? _margin : 0f);
            int level = distance <= near * near ? 0 : distance <= medium * medium ? 1 : 2;
            if (level == 2 && (view.Frames || view.ExteriorLods || view.ShadowCasters != null) && distance > far * far)
            {
                level = 3;
            }
            view.Show(level);
        }
    }

    private void Prepare(Building building)
    {
        var root = building.Interior;
        if (building.Exterior.name.StartsWith("Desert_Building_V", StringComparison.Ordinal))
        {
            if (!_batches.TryGetValue(building.Exterior, out var batch))
            {
                batch = new ExteriorBatch(building.Exterior);
                _batches.Add(building.Exterior, batch);
            }
            batch.Add(root.GetComponent<MeshRenderer>());
            return;
        }
        string model = building.Exterior.name;
        bool residential = model.StartsWith("ORB_", StringComparison.Ordinal);
        if (residential || model == "17495_Round_Lighthouse_NEW" || model.StartsWith("house_", StringComparison.Ordinal))
        {
            // AI: Do not replace the lighthouse hierarchy or turn off beacon lights.
            var meshes = root.GetComponentsInChildren<MeshRenderer>(true);
            var native = new View
            {
                Root = root,
                Bounds = new Bounds(root.position, Vector3.zero),
                Native = new NativeDetail(root, residential),
                ShadowCasters = meshes.Where(r => r.shadowCastingMode == ShadowCastingMode.On).ToArray()
            };
            foreach (var mesh in meshes)
            {
                if (mesh.enabled && mesh.gameObject.activeInHierarchy)
                {
                    native.Bounds.Encapsulate(mesh.bounds);
                }
            }
            _views.Add(native);
            return;
        }
        var view = new View
        {
            Root = root,
            Bounds = new Bounds(root.position, Vector3.zero),
            Renderers = root.GetComponentsInChildren<Renderer>(true).Where(r => !r.forceRenderingOff).ToArray(),
            Probes = root.GetComponentsInChildren<ReflectionProbe>(true).Where(p => p.enabled).ToArray(),
            Lights = root.GetComponentsInChildren<Light>(true).Where(l => l.enabled).ToArray(),
            Effects = root.GetComponentsInChildren<ParticleSystem>().Where(p => p.isPlaying).ToArray(),
        };

        // AI: The apartment exterior already has mutually exclusive meshes. Combining them would draw both.
        if (building.Exterior.TryGetComponent<LODGroup>(out var lods) && lods.lodCount == 2)
        {
            view.ExteriorLods = Instantiate(lods, root, false);
            view.Shell = view.ExteriorLods.gameObject;
            view.Shell.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            view.Shell.transform.localScale = Vector3.one;
            view.ExteriorRenderers = view.Shell.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var renderer in view.ExteriorRenderers)
            {
                renderer.gameObject.layer = root.gameObject.layer;
                Encapsulate(view, renderer.transform, renderer.localBounds);
            }
            view.Shell.SetActive(false);
            _views.Add(view);
            return;
        }

        if (!_cache.TryGetValue(building.Exterior, out var parts))
        {
            parts = Combine(building.Exterior);
            _cache.Add(building.Exterior, parts);
        }
        if (parts.Count == 0)
        {
            return;
        }

        view.Shell = new GameObject("Solid exterior");
        view.Trim = new GameObject("Facade details");
        view.Shell.SetActive(false);
        view.Shell.transform.SetParent(root, false);
        view.Trim.transform.SetParent(view.Shell.transform, false);
        foreach (var part in parts)
        {
            var piece = new GameObject(part.Material.name);
            piece.layer = root.gameObject.layer;
            var parent = part.LastLevel == 1 ? view.Trim : view.Shell;
            if (part.LastLevel == 2)
            {
                if (!view.Frames)
                {
                    view.Frames = new GameObject("Window frames");
                    view.Frames.transform.SetParent(view.Shell.transform, false);
                }
                parent = view.Frames;
            }
            piece.transform.SetParent(parent.transform, false);
            piece.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
            var renderer = piece.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = part.Material;
            renderer.shadowCastingMode = part.LastLevel < 3 ? ShadowCastingMode.Off : ShadowCastingMode.On;
            Encapsulate(view, root, part.Mesh.bounds);
        }
        if (!model.StartsWith("Bld_", StringComparison.Ordinal) && !model.StartsWith("House_", StringComparison.Ordinal))
        {
            view.ShadowCasters = view.Shell.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => r.shadowCastingMode == ShadowCastingMode.On).ToArray();
        }
        _views.Add(view);
    }

    private static void Encapsulate(View view, Transform space, Bounds bounds)
    {
        for (int i = 0; i < 8; i++)
        {
            view.Bounds.Encapsulate(space.TransformPoint(
                (i & 1) == 0 ? bounds.min.x : bounds.max.x,
                (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                (i & 4) == 0 ? bounds.min.z : bounds.max.z));
        }
    }

    private static bool IsIncluded(Transform piece, Transform root)
    {
        // AI: Prefab assets have no live scene hierarchy. Respect locally disabled branches.
        for (var current = piece; current && current != root; current = current.parent)
        {
            if (!current.gameObject.activeSelf)
            {
                return false;
            }
        }
        return true;
    }

    private static List<Part> Combine(GameObject prefab)
    {
        var groups = new Dictionary<(Material material, int lastLevel), List<CombineInstance>>();
        var parts = new List<Part>();
        var inverse = prefab.transform.worldToLocalMatrix;
        foreach (var renderer in prefab.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!renderer.enabled || !IsIncluded(renderer.transform, prefab.transform))
            {
                continue;
            }
            var mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
            var materials = renderer.sharedMaterials;
            if (!mesh || !mesh.isReadable || materials.Length == 0 || materials.Any(m => !m))
            {
                Debug.LogWarning($"Keeping full building detail for {prefab.name}. Check {renderer.name} mesh and materials.", prefab);
                return parts;
            }

            // AI: Keep walls, roofs, closed doors and window panes in the skyline.
            string label = renderer.name;
            bool detail = label.StartsWith("Fol_") || label.StartsWith("Prop_") ||
                          label.StartsWith("Dec_") || label.Contains("_Deco_") ||
                          label.Contains("Windowframe");
            int lastLevel = detail ? 1 : 3;
            if (prefab.name.StartsWith("PFB_Building_", StringComparison.Ordinal) && label.StartsWith("PFB_Curtain", StringComparison.Ordinal))
            {
                lastLevel = 1;
            }
            if (prefab.name == "PF_OfficeBuilding_Exterior" && label.StartsWith("Door.", StringComparison.Ordinal))
            {
                lastLevel = 1;
            }
            if (prefab.name == "House_Prefab_Exterior" || prefab.name == "House_Green_Prefab_Exterior")
            {
                // AI: Keep glazing, walls, roof and closed front door at every distance.
                lastLevel = label == "Windows" ? 1 : label == "Window 1" || label == "windowsCeiling" ? 2 : 3;
            }
            for (int i = 0; i < Mathf.Max(mesh.subMeshCount, materials.Length); i++)
            {
                var key = (materials[Mathf.Min(i, materials.Length - 1)], lastLevel);
                if (!groups.TryGetValue(key, out var instances))
                {
                    instances = new List<CombineInstance>();
                    groups.Add(key, instances);
                }
                instances.Add(new CombineInstance
                {
                    mesh = mesh,
                    subMeshIndex = Mathf.Min(i, mesh.subMeshCount - 1),
                    transform = inverse * renderer.localToWorldMatrix
                });
            }
        }

        foreach (var group in groups)
        {
            var mesh = new Mesh { name = prefab.name, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(group.Value.ToArray(), true, true);
            mesh.UploadMeshData(true);
            parts.Add(new Part { Mesh = mesh, Material = group.Key.material, LastLevel = group.Key.lastLevel });
        }
        return parts;
    }

    [ContextMenu("Benchmark all settlements (Play Mode)")]
    private void Benchmark()
    {
        if (!Application.isPlaying || !isActiveAndEnabled || !_prepared || _benchmark != null)
        {
            return;
        }
        var groups = FindObjectsByType<SettlementDetail>(FindObjectsSortMode.None)
            .Where(group => group.isActiveAndEnabled).ToArray();
        if (groups.Any(group => group._benchmark != null))
        {
            return;
        }
        _participants = groups;
        _benchmark = StartCoroutine(Compare(groups));
    }

    private System.Collections.IEnumerator Compare(SettlementDetail[] groups)
    {
        try
        {
            foreach (bool baseline in new[] { true, false })
            {
                foreach (var group in groups)
                {
                    if (!group)
                    {
                        continue;
                    }
                    group._baseline = baseline;
                    group._nextCheck = 0;
                    if (baseline)
                    {
                        group.Restore();
                    }
                }
                yield return new WaitForSecondsRealtime(2);
                double start = Time.realtimeSinceStartupAsDouble;
                int first = Time.frameCount;
                yield return new WaitForSecondsRealtime(6);
                double elapsed = Time.realtimeSinceStartupAsDouble - start;
                int frames = Time.frameCount - first;
                string mode = baseline ? "Full interiors" : "Distance detail";
                Debug.Log($"[Settlement] {mode} averaged {frames / elapsed:F1} FPS ({elapsed * 1000 / frames:F1} ms/frame).");
            }
        }
        finally
        {
            EndBenchmark();
        }
    }

    private void EndBenchmark()
    {
        if (_participants == null)
        {
            return;
        }
        foreach (var group in _participants)
        {
            if (group)
            {
                group._baseline = false;
                group._nextCheck = 0;
            }
        }
        _participants = null;
        _benchmark = null;
    }

    private void OnDisable()
    {
        if (_benchmark != null)
        {
            StopCoroutine(_benchmark);
            EndBenchmark();
        }
        Restore();
    }

    private void Restore()
    {
        foreach (var batch in _batches.Values)
        {
            batch.Restore();
        }
        foreach (var view in _views)
        {
            if (view.Root)
            {
                view.Show(0);
            }
        }
        _nextCheck = 0;
    }

    private void OnDestroy()
    {
        foreach (var view in _views)
        {
            if (view.Shell)
            {
                Destroy(view.Shell);
            }
        }
        foreach (var parts in _cache.Values)
        {
            foreach (var part in parts)
            {
                Destroy(part.Mesh);
            }
        }
    }
}
