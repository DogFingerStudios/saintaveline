using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(MeshRenderer))]
public sealed class StoneManager : MonoBehaviour
{
    [SerializeField] private MeshRenderer _renderer;
    [SerializeField] private bool _illuminated = true;
    [SerializeField, ColorUsage(false, true)] private Color _color = new Color(2.1f, 3.5f, 3.8f);
    [SerializeField, Min(0f), Tooltip("Full fade cycles per second. Zero keeps a steady glow.")]
    private float _blinkRate;

    private static readonly int _illuminationId = Shader.PropertyToID("_Illumination");
    private static readonly int _glowId = Shader.PropertyToID("_Glow");
    private static readonly int _pulseId = Shader.PropertyToID("_Pulse");
    private float _pulseStart;
    private MeshRenderer _target;
    private MaterialPropertyBlock _original;
    private MaterialPropertyBlock _properties;

    private void Reset()
    {
        _renderer = GetComponent<MeshRenderer>();
    }

    private void OnEnable()
    {
        Apply();
    }

    private void OnDisable()
    {
        RestoreRenderer();
    }

#if UNITY_EDITOR
    private bool _refresh;

    private void OnValidate()
    {
        // AI: Defer renderer changes to the main thread.
        _refresh = true;
    }

    private void Update()
    {
        if (_refresh)
        {
            _refresh = false;
            Apply();
        }
    }
#endif

    public void SetIlluminated(bool enabled)
    {
        _illuminated = enabled;
        Apply();
    }

    public void SetColor(Color color)
    {
        _color = color;
        Apply();
    }

    public void SetBlink(float rate)
    {
        _blinkRate = Mathf.Max(0f, rate);
        _pulseStart = Time.timeSinceLevelLoad;
        Apply();
    }

    private void RestoreRenderer()
    {
        if (_target)
        {
            _target.SetPropertyBlock(_original.isEmpty ? null : _original);
        }
        _target = null;
    }

    private void Apply()
    {
        if (!isActiveAndEnabled)
        {
            return;
        }

        if (_target != _renderer)
        {
            RestoreRenderer();
            if (_renderer)
            {
                _target = _renderer;
                _original ??= new MaterialPropertyBlock();
                _target.GetPropertyBlock(_original);
            }
        }

        if (!_target)
        {
            return;
        }

        _properties ??= new MaterialPropertyBlock();
        _target.GetPropertyBlock(_properties);
        _properties.SetFloat(_illuminationId, _illuminated ? 1f : 0f);
        // AI: Preserve the HDR picker values without another gamma conversion.
        _properties.SetVector(_glowId, _color);
        _properties.SetVector(_pulseId, new Vector4(_blinkRate, _pulseStart, 0f, 0f));
        _target.SetPropertyBlock(_properties);
    }
}
