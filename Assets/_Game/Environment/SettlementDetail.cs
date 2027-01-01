// AI: Prepare settlement buildings and select visible detail levels.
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
    private readonly Dictionary<Mesh, Mesh[]> _clinicMeshes = new();
    private readonly Dictionary<GameObject, ExteriorBatch> _batches = new();
    private Transform _player;
    private float _nextCheck;
    private bool _prepared;
    private Coroutine _benchmark;
    private SettlementDetail[] _participants;

    public enum DetailMode
    {
        FullInteriors,
        Original,
        Cached,
        DisabledRenderers,
        VisualBranches,
        Optimized,
        ShellsOnly
    }

    public static DetailMode Mode { get; private set; } = DetailMode.Optimized;
    private static readonly Unity.Profiling.ProfilerMarker _refreshMarker = new("Settlement.Refresh");
    private static readonly Unity.Profiling.ProfilerMarker _drawMarker = new("Settlement.Submit");
    private Vector3 _lastEye;
    private Vector3 _lastPlayer;
    private int _instances;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetMode()
    {
        Mode = DetailMode.Optimized;
    }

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
        public readonly List<Renderer> Disabled = new();
        public readonly List<GameObject> Hidden = new();
        private readonly List<GameObject> _branches = new();
        private readonly HashSet<Renderer> _staticMeshes = new();

        public void CollectVisuals()
        {
            foreach (var renderer in Renderers)
            {
                if (renderer is MeshRenderer && !renderer.GetComponentInParent<GameEntity>(true) &&
                    !renderer.GetComponentInParent<Animator>(true) && !renderer.GetComponentInParent<Animation>(true))
                {
                    _staticMeshes.Add(renderer);
                }
            }
            if (!Root.GetComponent<GameEntity>() && !Root.GetComponent<Animator>() && !Root.GetComponent<Animation>())
            {
                CollectBranches(Root);
            }
        }

        // AI: Only hide complete mesh-only branches. Leave colliders, scripts, lights and animation owners live.
        private void CollectBranches(Transform parent)
        {
            foreach (Transform child in parent)
            {
                if (!child.gameObject.activeSelf || child.GetComponent<Animator>() ||
                    child.GetComponent<Animation>() || child.GetComponent<GameEntity>())
                {
                    continue;
                }
                if (IsVisual(child) && child.GetComponentInChildren<MeshRenderer>(true))
                {
                    _branches.Add(child.gameObject);
                }
                else
                {
                    CollectBranches(child);
                }
            }
        }

        private readonly List<Component> _components = new();

        private bool IsVisual(Transform node)
        {
            node.GetComponents(_components);
            foreach (var component in _components)
            {
                if (component is not (Transform or MeshFilter or MeshRenderer))
                {
                    return false;
                }
            }
            for (int i = 0; i < node.childCount; i++)
            {
                if (!IsVisual(node.GetChild(i)))
                {
                    return false;
                }
            }
            return true;
        }

        private void SetInterior(bool near)
        {
            if (near)
            {
                foreach (var renderer in Disabled)
                {
                    if (renderer)
                    {
                        renderer.enabled = true;
                    }
                }
                Disabled.Clear();
                foreach (var branch in Hidden)
                {
                    if (branch)
                    {
                        branch.SetActive(true);
                    }
                }
                Hidden.Clear();
            }
            foreach (var renderer in Renderers)
            {
                if (!renderer)
                {
                    continue;
                }
                renderer.forceRenderingOff = !near;
                if (!near && Mode >= DetailMode.DisabledRenderers && renderer.enabled && _staticMeshes.Contains(renderer))
                {
                    renderer.enabled = false;
                    Disabled.Add(renderer);
                }
            }
            if (!near && Mode >= DetailMode.VisualBranches)
            {
                foreach (var branch in _branches)
                {
                    if (branch && branch.activeSelf && IsVisual(branch.transform))
                    {
                        branch.SetActive(false);
                        Hidden.Add(branch);
                    }
                }
            }
        }

        public Light[] Lights;
        public SettlementExteriorLights ExteriorLights;
        private readonly List<Light> _suspendedLights = new();
        public ParticleSystem[] Effects;
        public int Level;
        public NativeDetail Native;
        public MeshFilter ClinicFilter;
        public Mesh[] ClinicLevels;
        public Transform ClinicFurniture;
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
            if (ClinicFilter)
            {
                if (ClinicFurniture && (Level == 0 || level == 0))
                {
                    ClinicFurniture.gameObject.SetActive(level == 0);
                }
                ClinicFilter.sharedMesh = ClinicLevels[Math.Min(level, 2)];
                Level = level;
                return;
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
                SetInterior(near);
                if (ExteriorLights)
                {
                    ExteriorLights.SetDistant(!near);
                }
                foreach (var probe in Probes)
                {
                    if (probe)
                    {
                        probe.enabled = near;
                    }
                }
                if (near)
                {
                    foreach (var light in _suspendedLights)
                    {
                        if (light)
                        {
                            light.enabled = true;
                        }
                    }
                    _suspendedLights.Clear();
                }
                else
                {
                    foreach (var light in Lights)
                    {
                        if (light && light.enabled)
                        {
                            _suspendedLights.Add(light);
                            light.enabled = false;
                        }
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
        private Matrix4x4[] _lit = Array.Empty<Matrix4x4>();
        private Matrix4x4[] _distant = Array.Empty<Matrix4x4>();
        private int _litCount;
        private int _distantCount;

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
            _litCount = 0;
            _distantCount = 0;
            foreach (var copy in _copies)
            {
                copy.SetInstanced(false);
            }
        }

        public void Refresh(Vector3 eye, Vector3 player, float near, float far, float margin)
        {
            if (!_mesh || !_material || !_material.enableInstancing || !SystemInfo.supportsInstancing ||
                _mesh.subMeshCount != 1)
            {
                Restore();
                return;
            }

            if (_lit.Length < _copies.Count)
            {
                _lit = new Matrix4x4[_copies.Count];
                _distant = new Matrix4x4[_copies.Count];
            }
            _litCount = 0;
            _distantCount = 0;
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
                    _lit[_litCount++] = r.transform.localToWorldMatrix;
                }
                else
                {
                    _distant[_distantCount++] = r.transform.localToWorldMatrix;
                }
            }
        }

        public int Draw()
        {
            if (!_mesh || !_material || !_material.enableInstancing)
            {
                Restore();
                return 0;
            }
            Submit(_lit, _litCount, ShadowCastingMode.On);
            Submit(_distant, _distantCount, ShadowCastingMode.Off);
            return _litCount + _distantCount;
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
            for (int offset = 0; offset < count; offset += 256)
            {
                Graphics.RenderMeshInstanced(parameters, _mesh, 0, matrices, Math.Min(256, count - offset), offset);
            }
        }
    }

    private void LateUpdate()
    {
        var camera = Camera.main;
        if (!camera)
        {
            Restore();
            return;
        }
        if (!_player)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            _player = player ? player.transform : camera.transform;
        }
        if (!_prepared)
        {
            using var startup = SaintAveline.Shared.StartupProfile.Measure("SettlementDetail.Prepare");
            _prepared = true;
            foreach (var building in _buildings)
            {
                if (building.Interior && building.Exterior)
                {
                    Prepare(building);
                }
            }
        }

        if (Mode == DetailMode.FullInteriors)
        {
            return;
        }
        Vector3 eye = camera.transform.position;
        Vector3 playerPosition = _player.position;
        bool refresh = Time.unscaledTime >= _nextCheck || (eye - _lastEye).sqrMagnitude > 16f ||
                       (playerPosition - _lastPlayer).sqrMagnitude > 16f;
        if (refresh || Mode == DetailMode.Original)
        {
            using (_refreshMarker.Auto())
            {
                foreach (var batch in _batches.Values)
                {
                    batch.Refresh(eye, playerPosition, _interiorDistance, _silhouetteDistance, _margin);
                }
                if (refresh)
                {
                    _lastEye = eye;
                    _lastPlayer = playerPosition;
                    _nextCheck = Time.unscaledTime + 0.15f;
                    UpdateViews(eye, playerPosition);
                }
            }
        }

        // AI: Unity discards instanced submissions each frame, but static building matrices can be reused.
        _instances = 0;
        using (_drawMarker.Auto())
        {
            foreach (var batch in _batches.Values)
            {
                _instances += batch.Draw();
            }
        }
    }

    private void UpdateViews(Vector3 eye, Vector3 playerPosition)
    {
        foreach (var view in _views)
        {
            if (!view.Root)
            {
                continue;
            }
            float distance = Mathf.Min(view.Bounds.SqrDistance(eye), view.Bounds.SqrDistance(playerPosition));
            float near = _interiorDistance + (view.Level == 0 ? _margin : 0f);
            float medium = _facadeDistance + (view.Level == 1 ? _margin : 0f);
            float far = _silhouetteDistance + (view.Level == 2 ? _margin : 0f);
            int level = distance <= near * near ? 0 : distance <= medium * medium ? 1 : 2;
            if (level == 2 && (view.Frames || view.ExteriorLods || view.ShadowCasters != null) && distance > far * far)
            {
                level = 3;
            }
            view.Show(Mode == DetailMode.ShellsOnly && (view.Shell || view.ClinicFilter) ? 3 : level);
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
        if (model == "clinic")
        {
            PrepareClinic(root);
            return;
        }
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
        var exteriorLights = root.GetComponent<SettlementExteriorLights>();
        var view = new View
        {
            Root = root,
            Bounds = new Bounds(root.position, Vector3.zero),
            Renderers = root.GetComponentsInChildren<Renderer>(true).Where(r => !r.forceRenderingOff).ToArray(),
            Probes = root.GetComponentsInChildren<ReflectionProbe>(true).Where(p => p.enabled).ToArray(),
            ExteriorLights = exteriorLights,
            Lights = root.GetComponentsInChildren<Light>(true)
                .Where(l => l.enabled && (!exteriorLights || !exteriorLights.Contains(l))).ToArray(),
            Effects = root.GetComponentsInChildren<ParticleSystem>().Where(p => p.isPlaying).ToArray(),
        };

        view.CollectVisuals();

        // AI: The apartment exterior already has mutually exclusive meshes. Combining them would draw both.
        if (building.Exterior.TryGetComponent<LODGroup>(out var lods) && lods.lodCount == 2)
        {
            view.ExteriorLods = Instantiate(lods, root, false);
            view.Shell = view.ExteriorLods.gameObject;
            view.Shell.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            view.Shell.transform.localScale = Vector3.one;
            // AI: Only the walls cast shadows. Leave the shared lamp proxy shadowless.
            view.ExteriorRenderers = view.Shell.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => r.shadowCastingMode != ShadowCastingMode.Off).ToArray();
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

    private void PrepareClinic(Transform root)
    {
        if (!root.TryGetComponent<MeshFilter>(out var filter) || !root.TryGetComponent<MeshRenderer>(out var renderer) ||
            renderer.isPartOfStaticBatch || !filter.sharedMesh || !filter.sharedMesh.isReadable)
        {
            return;
        }
        var source = filter.sharedMesh;
        if (!_clinicMeshes.TryGetValue(source, out var levels))
        {
            var materials = renderer.sharedMaterials;
            if (materials.Length != source.subMeshCount)
            {
                return;
            }
            levels = new[]
            {
                source,
                ReduceClinic(source, materials, 0.001f),
                ReduceClinic(source, materials, 0.006f)
            };
            _clinicMeshes.Add(source, levels);
        }
        var view = new View
        {
            Root = root,
            ClinicFilter = filter,
            ClinicFurniture = root.Find("Furnishings"),
            ClinicLevels = levels,
            Bounds = new Bounds(root.position, Vector3.zero),
            ShadowCasters = renderer.shadowCastingMode == ShadowCastingMode.On ? new Renderer[] { renderer } : Array.Empty<Renderer>()
        };
        Encapsulate(view, root, source.bounds);
        _views.Add(view);
    }

    private static Mesh ReduceClinic(Mesh source, Material[] materials, float fraction)
    {
        // AI: Trim narrow window bars and fine sign geometry while retaining wall and post submeshes.
        var result = Instantiate(source);
        var vertices = source.vertices;
        float cutoff = source.bounds.size.x * fraction;
        for (int index = 0; index < materials.Length; index++)
        {
            var material = materials[index];
            if (!material || (material.name != "clinicWindows" && material.name != "clinicFloorRoof"))
            {
                continue;
            }

            var triangles = source.GetTriangles(index);
            int count = 0;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                var a = vertices[triangles[i]];
                var b = vertices[triangles[i + 1]];
                var c = vertices[triangles[i + 2]];
                // AI: Twice the triangle area divided by its longest edge gives the minimum altitude.
                float edgeSquared = Mathf.Max((b - a).sqrMagnitude, Mathf.Max((c - a).sqrMagnitude, (c - b).sqrMagnitude));
                if (Vector3.Cross(b - a, c - a).sqrMagnitude < cutoff * cutoff * edgeSquared)
                {
                    continue;
                }
                triangles[count++] = triangles[i];
                triangles[count++] = triangles[i + 1];
                triangles[count++] = triangles[i + 2];
            }
            result.SetTriangles(triangles, 0, count, index, false);
        }
        result.UploadMeshData(true);
        return result;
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
            if (prefab.name is "PF_OfficeBuilding_Exterior" or "PF_OfficeBuilding_2Story_Exterior" &&
                label.StartsWith("Door.", StringComparison.Ordinal))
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

    private static SettlementDetail[] ActiveGroups()
    {
        return FindObjectsByType<SettlementDetail>(FindObjectsSortMode.None)
            .Where(group => group.isActiveAndEnabled).ToArray();
    }

    public static void SelectMode(DetailMode mode)
    {
        var groups = ActiveGroups();
        if (!Application.isPlaying || groups.Any(group => group._benchmark != null))
        {
            return;
        }
        ApplyMode(groups, mode);
        Debug.Log($"[Settlement] {mode}");
    }

    private static void ApplyMode(SettlementDetail[] groups, DetailMode mode)
    {
        foreach (var group in groups)
        {
            if (group)
            {
                group.Restore();
            }
        }
        Mode = mode;
    }

    public static void RunComparison()
    {
        var groups = ActiveGroups();
        if (groups.Length == 0 || groups.Any(group => !group._prepared || group._benchmark != null))
        {
            Debug.LogWarning("[Settlement] Wait for the game scene to finish loading before starting the comparison.");
            return;
        }
        groups[0].StartComparison(groups, new[]
        {
            DetailMode.Original, DetailMode.Cached, DetailMode.DisabledRenderers,
            DetailMode.VisualBranches, DetailMode.Optimized, DetailMode.ShellsOnly, DetailMode.Original
        });
    }

    private DetailMode _previousMode;

    private void StartComparison(SettlementDetail[] groups, DetailMode[] modes)
    {
        _previousMode = Mode;
        _participants = groups;
        _benchmark = StartCoroutine(Compare(groups, modes));
    }

    private System.Collections.IEnumerator Compare(SettlementDetail[] groups, DetailMode[] modes)
    {
        try
        {
            Debug.Log("[Settlement] Starting comparison. Keep the player and camera stationary.");
            var samples = new List<double>(2048);
            foreach (var mode in modes)
            {
                ApplyMode(groups, mode);
                yield return new WaitForSecondsRealtime(2);
                samples.Clear();
                double start = Time.realtimeSinceStartupAsDouble;
                double last = start;
                int first = Time.frameCount;
                do
                {
                    yield return null;
                    double now = Time.realtimeSinceStartupAsDouble;
                    samples.Add((now - last) * 1000);
                    last = now;
                }
                while (last - start < 6 || samples.Count < 20);
                samples.Sort();
                int shells = 0;
                int disabled = 0;
                int hidden = 0;
                int instances = 0;
                foreach (var group in groups)
                {
                    if (!group)
                    {
                        continue;
                    }
                    instances += group._instances;
                    foreach (var view in group._views)
                    {
                        if (view.Shell && view.Shell.activeInHierarchy)
                        {
                            shells++;
                        }
                        disabled += view.Disabled.Count;
                        hidden += view.Hidden.Count;
                    }
                }
                Debug.Log($"[Settlement] {mode} frames {first}-{Time.frameCount} ({samples.Count} samples) " +
                    $"{samples.Count / (last - start):F1} FPS, median {samples[samples.Count / 2]:F2} ms, " +
                    $"p95 {samples[(int)Math.Ceiling(samples.Count * 0.95) - 1]:F2} ms, " +
                    $"shells {shells}, disabled renderers {disabled}, hidden branches {hidden}, instances {instances}");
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
        ApplyMode(_participants, _previousMode);
        Debug.Log($"[Settlement] Comparison ended. Restored {Mode}.");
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
        _instances = 0;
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
        foreach (var levels in _clinicMeshes.Values)
        {
            Destroy(levels[1]);
            Destroy(levels[2]);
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
