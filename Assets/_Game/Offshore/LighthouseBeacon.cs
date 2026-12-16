using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
[RequireComponent(typeof(MeshRenderer))]
public sealed class LighthouseBeacon : MonoBehaviour
{
    [SerializeField] private Material _beamMaterial;
    [SerializeField, Min(1f)] private float _secondsPerTurn = 12f;
    [SerializeField, Range(0f, 360f)] private float _startingBearing;
    [SerializeField, Range(0f, 15f)] private float _downwardAngle = 3f;
    [SerializeField, Min(20f)] private float _range = 1600f;
    [SerializeField, Range(1f, 15f)] private float _spread = 5f;
    [SerializeField, Min(0f)] private float _intensity = 85000f;
    [SerializeField] private Vector3 _lanternCenter = new Vector3(-2.524f, -4.094f, 45.85f);

    private static readonly int _directionId = Shader.PropertyToID("_BeaconDirection");
    private Transform _lamp;
    private MeshRenderer _tower;
    private MaterialPropertyBlock _properties;
    private Mesh _cone;
    private float _bearing;

    private void Awake()
    {
        _tower = GetComponent<MeshRenderer>();
        _properties = new MaterialPropertyBlock();
        _bearing = _startingBearing;
        _lamp = new GameObject("Rotating lantern").transform;
        _lamp.SetParent(transform, false);
        _lamp.localPosition = _lanternCenter;

        var spot = _lamp.gameObject.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.color = new Color(1f, .91f, .72f);
        spot.intensity = _intensity;
        spot.range = _range;
        spot.spotAngle = _spread;
        spot.innerSpotAngle = _spread * .55f;
        spot.shadows = LightShadows.None;

        _cone = BuildCone(_range, _spread);
        _lamp.gameObject.AddComponent<MeshFilter>().sharedMesh = _cone;
        var beam = _lamp.gameObject.AddComponent<MeshRenderer>();
        beam.sharedMaterial = _beamMaterial;
        beam.shadowCastingMode = ShadowCastingMode.Off;
        beam.receiveShadows = false;
        beam.lightProbeUsage = LightProbeUsage.Off;
        beam.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    private void OnEnable()
    {
        _lamp.gameObject.SetActive(true);
        Aim();
    }

    private void Update()
    {
        _bearing = Mathf.Repeat(_bearing + Time.deltaTime * 360f / Mathf.Max(1f, _secondsPerTurn), 360f);
        Aim();
    }

    private void Aim()
    {
        // AI: The tower mesh is Z-up, so rotate the lantern about world Y.
        _lamp.rotation = Quaternion.Euler(_downwardAngle, _bearing, 0f);
        _tower.GetPropertyBlock(_properties);
        _properties.SetVector(_directionId, _lamp.forward);
        _tower.SetPropertyBlock(_properties);
    }

    private void OnDisable()
    {
        if (_lamp && _tower)
        {
            _lamp.gameObject.SetActive(false);
            _tower.GetPropertyBlock(_properties);
            _properties.SetVector(_directionId, Vector4.zero);
            _tower.SetPropertyBlock(_properties);
        }
    }

    private void OnDestroy()
    {
        if (_lamp)
        {
            Destroy(_lamp.gameObject);
        }
        Destroy(_cone);
    }

    private static Mesh BuildCone(float length, float angle)
    {
        const int sides = 32;
        var vertices = new Vector3[sides * 2 + 4];
        var normals = new Vector3[vertices.Length];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[sides * 6 + 6];
        float slope = Mathf.Tan(angle * .5f * Mathf.Deg2Rad);
        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides;
            var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            int j = i * 2;
            int next = (j + 2) % (sides * 2);
            vertices[j] = radial * (.95f + 4f * slope) + Vector3.forward * 4f;
            vertices[j + 1] = radial * (.95f + length * slope) + Vector3.forward * length;
            normals[j] = normals[j + 1] = radial;
            uv[j] = Vector2.zero;
            uv[j + 1] = Vector2.right;
            int k = i * 6;
            triangles[k] = j;
            triangles[k + 1] = next;
            triangles[k + 2] = j + 1;
            triangles[k + 3] = next;
            triangles[k + 4] = next + 1;
            triangles[k + 5] = j + 1;
        }
        // AI: A camera-facing halo at the lens remains legible when the tower is only a few pixels wide.
        int first = sides * 2;
        for (int i = 0; i < 4; i++)
        {
            float x = (i & 1) == 0 ? -1f : 1f;
            float y = i < 2 ? -1f : 1f;
            vertices[first + i] = new Vector3(x, y, -1f) * 72f;
            uv[first + i] = new Vector2(x, y + 3f);
        }
        int offset = sides * 6;
        triangles[offset] = first;
        triangles[offset + 1] = first + 1;
        triangles[offset + 2] = first + 2;
        triangles[offset + 3] = first + 2;
        triangles[offset + 4] = first + 1;
        triangles[offset + 5] = first + 3;
        return new Mesh
        {
            name = "Lantern beam",
            vertices = vertices,
            normals = normals,
            uv = uv,
            triangles = triangles
        };
    }
}
