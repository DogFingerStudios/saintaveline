// AI: Register and update scene lights for the day and night cycle.
using System.Collections.Generic;
using UnityEngine;

namespace SaintAveline
{
    [ExecuteAlways]
    public sealed class DaylightLightController : MonoBehaviour
    {
        [SerializeField, Tooltip("Light controlled by the ambient sky brightness.")]
        private Light _light;
        [SerializeField, Min(0), Tooltip("Peak intensity in darkness, before flicker.")]
        private float _maxIntensity = 100f;
        [SerializeField, Range(0, 100), Tooltip("Sky brightness (%) where the fade reaches zero.")]
        private float _turnOffThreshold = 70f;
        [SerializeField, Range(0, 100), Tooltip("Sky brightness (%) at or below which the lamp reaches full output.")]
        private float _fullIntensityThreshold = 30f;
        [SerializeField, Range(0, 100), Tooltip("Disable the light at this percentage of peak output or lower.")]
        private float _disableThreshold = 5f;
        [SerializeField, Range(0, 100), Tooltip("Disable shadows at this percentage of peak output or lower.")]
        private float _shadowThreshold = 20f;
        [SerializeField, Range(0, 10), Tooltip("Extra percentage points required to re-enable lights and shadows.")]
        private float _hysteresis = 2f;

        [SerializeField, Tooltip("Optional bulb renderer using URP Unlit or an emission-enabled material.")]
        private Renderer _emissionRenderer;

        private static readonly int _emissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly int _baseColor = Shader.PropertyToID("_BaseColor");
        private bool _useBaseColor;
        private Color _offColor;
        private MaterialPropertyBlock _originalProperties;
        private MaterialPropertyBlock _glowProperties;
        private Renderer _glowingRenderer;
        private float _lastGlow;

        private static readonly HashSet<DaylightLightController> _lamps = new();
        private Light _target;
        private LightShadows _originalShadows;
        private float _originalIntensity;
        private bool _originalEnabled;
        private bool _lit;
        private bool _casting;
        private float _flicker = 1f;

        private void Reset()
        {
            _light = GetComponentInChildren<Light>(true);
            if (_light)
            {
                _maxIntensity = _light.intensity;
            }
        }

        private void OnValidate()
        {
            _turnOffThreshold = Mathf.Max(0.01f, _turnOffThreshold);
            _fullIntensityThreshold = Mathf.Min(_fullIntensityThreshold, _turnOffThreshold - 0.01f);
        }

        private void OnEnable()
        {
            using var startup = SaintAveline.Shared.StartupProfile.Measure("DaylightLightController.OnEnable");
            _lit = false;
            _casting = false;
            _lamps.Add(this);
        }

        private void OnDisable()
        {
            _lamps.Remove(this);
            Restore();
        }

        public void SetFlicker(float multiplier)
        {
            _flicker = Mathf.Clamp01(multiplier);
        }

        internal static void ApplySkyBrightness(float brightness)
        {
            foreach (var lamp in _lamps)
            {
                if (Application.IsPlaying(lamp) == Application.isPlaying &&
                    lamp.gameObject.scene.isLoaded)
                {
                    lamp.Apply(brightness);
                }
            }
        }

#if UNITY_EDITOR
        internal static void EndPreview()
        {
            foreach (var lamp in _lamps)
            {
                lamp.Restore();
            }
        }
#endif

        private void Restore()
        {
            if (_target)
            {
                _target.intensity = _originalIntensity;
                _target.shadows = _originalShadows;
                _target.enabled = _originalEnabled;
            }
            _target = null;
            RestoreGlow();
        }

        private void RestoreGlow()
        {
            if (_glowingRenderer)
            {
                _glowingRenderer.SetPropertyBlock(_originalProperties.isEmpty ? null : _originalProperties);
            }
            _glowingRenderer = null;
            _lastGlow = 0f;
        }

        private void ApplyGlow(float level)
        {
            if (_glowingRenderer != _emissionRenderer || level <= 0f)
            {
                RestoreGlow();
            }
            if (!_emissionRenderer || level <= 0f || level == _lastGlow)
            {
                return;
            }
            if (!_glowingRenderer)
            {
                Material material = _emissionRenderer.sharedMaterial;
                if (!material)
                {
                    return;
                }
                _useBaseColor = !material.HasProperty(_emissionColor) && material.HasProperty(_baseColor);
                if (_useBaseColor)
                {
                    _offColor = material.GetColor(_baseColor).linear;
                }
                _glowingRenderer = _emissionRenderer;
                _originalProperties ??= new MaterialPropertyBlock();
                _glowProperties ??= new MaterialPropertyBlock();
                _glowingRenderer.GetPropertyBlock(_originalProperties);
                _glowingRenderer.GetPropertyBlock(_glowProperties);
            }

            // AI: Drive unlit bulbs directly so shader keyword changes cannot disable their glow.
            Color tint = _target.color.linear;
            if (_target.useColorTemperature)
            {
                tint *= Mathf.CorrelatedColorTemperatureToRGB(_target.colorTemperature);
            }
            if (_useBaseColor)
            {
                Color glow = _offColor + tint * (12f * level);
                glow.a = 1f;
                _glowProperties.SetVector(_baseColor, glow);
            }
            else
            {
                _glowProperties.SetColor(_emissionColor, (tint * (4f * level)).gamma);
            }
            _glowingRenderer.SetPropertyBlock(_glowProperties);
            _lastGlow = level;
        }

        private bool ShouldEnable(bool active, float percent, float threshold)
        {
            return percent > threshold && (active || percent >= Mathf.Min(100f, threshold + _hysteresis));
        }

        private void Apply(float brightness)
        {
            if (_target != _light)
            {
                Restore();
                if (!_light)
                {
                    return;
                }
                _target = _light;
                _originalShadows = _light.shadows;
                _originalIntensity = _light.intensity;
                _originalEnabled = _light.enabled;
            }
            if (!_target)
            {
                return;
            }

            // AI: Gate on the daylight fade so individual flickers cannot toggle shadows.
            float output = Mathf.InverseLerp(_turnOffThreshold, _fullIntensityThreshold, brightness);
            _lit = _maxIntensity > 0 && ShouldEnable(_lit, output * 100f, _disableThreshold);
            _casting = _lit && ShouldEnable(_casting, output * 100f, _shadowThreshold);
            float intensity = _lit ? _maxIntensity * output * _flicker : 0f;
            if (_emissionRenderer || _glowingRenderer)
            {
                ApplyGlow(_lit ? output * _flicker : 0f);
            }
            LightShadows shadows = _casting ? _originalShadows : LightShadows.None;
            if (_target.shadows != shadows)
            {
                _target.shadows = shadows;
            }
            if (_target.intensity != intensity)
            {
                _target.intensity = intensity;
            }
            if (_target.enabled != _lit)
            {
                _target.enabled = _lit;
            }
        }
    }
}
