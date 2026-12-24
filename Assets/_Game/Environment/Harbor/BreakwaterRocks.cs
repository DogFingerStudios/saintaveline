using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
public sealed class BreakwaterRocks : MonoBehaviour
{
    [SerializeField] private Terrain _terrain;
    [SerializeField] private Material _material;
    [SerializeField] private Mesh[] _rocks;
    [SerializeField] private Vector3[] _path;
    [SerializeField] private int _seed;

    private readonly List<Section> _sections = new List<Section>();
    private volatile bool _dirty = true;
    private readonly Plane[] _planes = new Plane[6];

    private sealed class Section
    {
        public Mesh Mesh;
        public Bounds Bounds;
        public Matrix4x4[] Instances;
        public int LargeCount;
    }

    private void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += Draw;
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= Draw;
        _sections.Clear();
    }

    private void OnValidate()
    {
        _dirty = true;
    }

    private void Build()
    {
        var random = new System.Random(_seed);
        for (int i = 1; i < _path.Length; i++)
        {
            Vector3 start = transform.TransformPoint(_path[i - 1]);
            Vector3 end = transform.TransformPoint(_path[i]);
            int count = Mathf.CeilToInt(Vector3.Distance(start, end) / 60f);
            for (int j = 0; j < count; j++)
            {
                Vector3 a = Vector3.Lerp(start, end, (float)j / count);
                Vector3 b = Vector3.Lerp(start, end, (float)(j + 1) / count);
                AddSection(a, b, random, i == _path.Length - 1 && j == count - 1);
            }
        }
    }

    private void AddSection(Vector3 a, Vector3 b, System.Random random, bool tip)
    {
        Mesh mesh = _rocks[_sections.Count % _rocks.Length];
        var matrices = new List<Matrix4x4>();
        Vector3 along = (b - a).normalized;
        Vector3 across = Vector3.Cross(Vector3.up, along);
        float length = Vector3.Distance(a, b);
        Bounds bounds = new Bounds(a, Vector3.zero);

        float Range(float min, float max)
        {
            return Mathf.Lerp(min, max, (float)random.NextDouble());
        }

        void Place(Vector3 point, float size)
        {
            point.y = _terrain.SampleHeight(point) + _terrain.transform.position.y;
            if (point.y < -6.25f)
            {
                return;
            }

            point.y -= size * Range(0.04f, 0.15f);
            Vector3 dimensions = mesh.bounds.size;
            Vector3 scale = new Vector3(size / dimensions.x, size * Range(0.65f, 1.05f) / dimensions.y,
                size * Range(0.8f, 1.2f) / dimensions.z);
            Quaternion rotation = Quaternion.Euler(Range(-28, 28), Range(0, 360), Range(-32, 32));
            Vector3 pivot = point - rotation * Vector3.Scale(mesh.bounds.center, scale);
            matrices.Add(Matrix4x4.TRS(pivot, rotation, scale));
            bounds.Encapsulate(point);
        }

        // AI: Keep the larger stones first so distant views can draw a prefix of the same buffer.
        for (int side = -1; side <= 1; side += 2)
        {
            for (float s = Range(0, 1); s < length; s += Range(1.65f, 2.35f))
            {
                Place(a + along * s + across * (side * Range(4.3f, 6.1f)), Range(2.2f, 3.6f));
            }
        }
        if (tip)
        {
            for (int i = 0; i < 9; i++)
            {
                float angle = Mathf.PI * (i + 0.5f) / 9;
                Place(b + (along * Mathf.Sin(angle) + across * Mathf.Cos(angle)) * 5, Range(2.4f, 3.5f));
            }
        }
        int largeCount = matrices.Count;
        for (int side = -1; side <= 1; side += 2)
        {
            for (float s = Range(0, 1); s < length; s += Range(1.2f, 1.75f))
            {
                Place(a + along * s + across * (side * Range(6.6f, 8.2f)), Range(1.55f, 2.55f));
                Place(a + along * s + across * (side * Range(2.3f, 3.9f)), Range(0.75f, 1.7f));
            }
        }
        bounds.Expand(8);
        _sections.Add(new Section
        {
            Mesh = mesh,
            Bounds = bounds,
            Instances = matrices.ToArray(),
            LargeCount = largeCount
        });
    }

    private void Draw(ScriptableRenderContext context, Camera camera)
    {
        if (!SystemInfo.supportsInstancing || !_material || !_terrain || camera.cameraType == CameraType.Preview ||
            (camera.cullingMask & (1 << gameObject.layer)) == 0)
        {
            return;
        }
        if (_dirty || _sections.Count == 0)
        {
            if (_path == null || _path.Length < 2 || _rocks == null || _rocks.Length == 0)
            {
                return;
            }
            foreach (Mesh mesh in _rocks)
            {
                if (!mesh)
                {
                    return;
                }
            }
            _dirty = false;
            _sections.Clear();
            Build();
        }
        GeometryUtility.CalculateFrustumPlanes(camera, _planes);
        var parameters = new RenderParams(_material)
        {
            camera = camera,
            layer = gameObject.layer,
            receiveShadows = true,
            shadowCastingMode = ShadowCastingMode.Off,
            lightProbeUsage = LightProbeUsage.Off
        };
        foreach (Section section in _sections)
        {
            float distance = section.Bounds.SqrDistance(camera.transform.position);
            if (distance > 650f * 650f || !GeometryUtility.TestPlanesAABB(_planes, section.Bounds))
            {
                continue;
            }
            int count = distance > 180f * 180f ? section.LargeCount : section.Instances.Length;
            if (count > 0)
            {
                parameters.worldBounds = section.Bounds;
                Graphics.RenderMeshInstanced(parameters, section.Mesh, 0, section.Instances, count);
            }
        }
    }
}
