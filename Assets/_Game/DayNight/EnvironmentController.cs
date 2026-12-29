// AI: Apply lighting and weather to the live environment or an independent preview clock.
using SaintAveline.Shared;
using KeepDriving;
using UnityEngine;
using UnityEngine.Rendering;

namespace SaintAveline
{
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(GameTimeController))]
    [DisallowMultipleComponent]
    public sealed class EnvironmentController : MonoBehaviour
    {
        [Header("Sun path")]
        [SerializeField] private Light _sun;
        [SerializeField] private Shader _skyShader;
        [Tooltip("Degrees clockwise from world north (+Z). East is 90.")]
        [SerializeField, Range(0, 360)] private float _sunriseDirection = 90;
        [SerializeField, Range(1, 89)] private float _maximumElevation = 65;
        [Tooltip("Daylight progress to arc progress. Start at 0 and finish at 1.")]
        [SerializeField] private AnimationCurve _sunRotationCurve = AnimationCurve.Linear(0, 0, 1, 1);

        [Header("Sunlight and shadows (sunrise to sunset)")]
        [SerializeField] private Gradient _sunColor = SunColors();
        [SerializeField] private AnimationCurve _sunIntensity = new(
            new Keyframe(0, 0), new Keyframe(.12f, .72f), new Keyframe(.5f, 1.25f),
            new Keyframe(.88f, .72f), new Keyframe(1, 0));
        [SerializeField] private AnimationCurve _shadowStrength = AnimationCurve.Constant(0, 1, .9f);

        [Header("Visible sun")]
        [SerializeField] private Gradient _discColor = SunColors();
        [SerializeField, Min(.01f)] private float _discDiameterDegrees = 1.2f;
        [SerializeField, Min(0)] private float _discBrightness = 4;
        [SerializeField] private Gradient _glowColor = SunColors();
        [SerializeField, Min(.01f)] private float _glowRadiusDegrees = 7;
        [SerializeField, Min(0)] private float _glowIntensity = .6f;

        [Header("Sky (25% sunrise, 50% noon, 75% sunset)")]
        [SerializeField] private Gradient _skyColor = Palette(0x091125, 0x607ba5, 0x71b7f4, 0x675783);
        [SerializeField] private Gradient _horizonColor = Palette(0x172036, 0xffaa68, 0xc0dcf0, 0xff713e);
        [SerializeField] private Gradient _groundColor = Palette(0x090c15, 0x513b36, 0x938978, 0x562f2a);
        [SerializeField] private Gradient _cloudColor = Palette(0x181f30, 0xffc698, 0xf8faff, 0xf58c69);
        [SerializeField] private Gradient _cloudShadowColor = Palette(0x070b13, 0x443d56, 0x8996a5, 0x45334a);
        [SerializeField] private AnimationCurve _skyBrightness = AnimationCurve.Constant(0, 1, 1);

        [Header("Ambient lighting")]
        [SerializeField] private Gradient _ambientSky = Palette(0x101832, 0x856d79, 0xd1e3ff, 0xa46c60);
        [SerializeField] private Gradient _ambientEquator = Palette(0x0c1222, 0x785652, 0xbec6cf, 0x965540);
        [SerializeField] private Gradient _ambientGround = Palette(0x080b13, 0x3e3130, 0x938678, 0x492621);
        [SerializeField] private AnimationCurve _ambientIntensity = AnimationCurve.Constant(0, 1, 1);
        [SerializeField] private AnimationCurve _reflectionIntensity = new(
            new Keyframe(0, .04f), new Keyframe(.25f, .25f), new Keyframe(.5f, 1),
            new Keyframe(.75f, .25f), new Keyframe(1, .04f));

        [Header("Fog")]
        [SerializeField] private bool _fogEnabled;
        [SerializeField] private FogMode _fogMode = FogMode.ExponentialSquared;
        [SerializeField] private Gradient _fogColor = Palette(0x10182a, 0xbb8870, 0xbacfe0, 0xb06753);
        [SerializeField] private AnimationCurve _fogDensity = AnimationCurve.Constant(0, 1, .0005f);
        [SerializeField] private AnimationCurve _fogStart = AnimationCurve.Constant(0, 1, 100);
        [SerializeField] private AnimationCurve _fogEnd = AnimationCurve.Constant(0, 1, 2500);

        private GameTimeController _clock;
        private Material _sky;
        private Material _previousSky;
        private Light _previousSun;
        private AmbientMode _previousMode;
        private Color _previousTop, _previousMiddle, _previousBottom, _previousFog;
        private float _previousReflection, _previousDensity, _previousStart, _previousEnd;
        private bool _previousFogEnabled;
        private FogMode _previousFogMode;
        public float SolarElevation { get; private set; }
        public float DirectTransmission { get; private set; }

        private static Color RGB(int hex)
        {
            return new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
        }

        private static Gradient SunColors()
        {
            return GradientOf(new GradientColorKey(RGB(0xff6b30), 0),
                new GradientColorKey(RGB(0xffd495), .12f), new GradientColorKey(RGB(0xfff9ee), .5f),
                new GradientColorKey(RGB(0xffc070), .88f), new GradientColorKey(RGB(0xff4420), 1));
        }

        private static Gradient Palette(int night, int dawn, int noon, int dusk)
        {
            return GradientOf(new GradientColorKey(RGB(night), 0), new GradientColorKey(RGB(night), .20f),
                new GradientColorKey(RGB(dawn), .25f), new GradientColorKey(RGB(noon), .36f),
                new GradientColorKey(RGB(noon), .64f), new GradientColorKey(RGB(dusk), .75f),
                new GradientColorKey(RGB(night), .80f), new GradientColorKey(RGB(night), 1));
        }

        private static Gradient GradientOf(params GradientColorKey[] keys)
        {
            var gradient = new Gradient();
            gradient.SetKeys(keys, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            return gradient;
        }

        private void OnEnable()
        {
            using var startup = SaintAveline.Shared.StartupProfile.Measure("EnvironmentController.OnEnable");
            _clock = GetComponent<GameTimeController>();
            if (!_sun || !_skyShader)
            {
                Debug.LogError("Assign the sun light and weather sky shader.", this);
                enabled = false;
                return;
            }

            _sky = new Material(_skyShader);
            BindLighting();
        }

        private void BindLighting()
        {
            _previousSky = RenderSettings.skybox;
            _previousSun = RenderSettings.sun;
            _previousMode = RenderSettings.ambientMode;
            _previousTop = RenderSettings.ambientSkyColor;
            _previousMiddle = RenderSettings.ambientEquatorColor;
            _previousBottom = RenderSettings.ambientGroundColor;
            _previousReflection = RenderSettings.reflectionIntensity;
            _previousFogEnabled = RenderSettings.fog;
            _previousFogMode = RenderSettings.fogMode;
            _previousFog = RenderSettings.fogColor;
            _previousDensity = RenderSettings.fogDensity;
            _previousStart = RenderSettings.fogStartDistance;
            _previousEnd = RenderSettings.fogEndDistance;
            RenderSettings.skybox = _sky;
            RenderSettings.sun = _sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
        }

        private void OnDisable()
        {
            if (!_sky)
            {
                return;
            }

            RestoreLighting();
            Destroy(_sky);
            _sky = null;
        }

        private void RestoreLighting()
        {
            if (RenderSettings.skybox == _sky)
            {
                RenderSettings.skybox = _previousSky;
                RenderSettings.sun = _previousSun;
                RenderSettings.ambientMode = _previousMode;
                RenderSettings.ambientSkyColor = _previousTop;
                RenderSettings.ambientEquatorColor = _previousMiddle;
                RenderSettings.ambientGroundColor = _previousBottom;
                RenderSettings.reflectionIntensity = _previousReflection;
                RenderSettings.fog = _previousFogEnabled;
                RenderSettings.fogMode = _previousFogMode;
                RenderSettings.fogColor = _previousFog;
                RenderSettings.fogDensity = _previousDensity;
                RenderSettings.fogStartDistance = _previousStart;
                RenderSettings.fogEndDistance = _previousEnd;
            }
        }

#if UNITY_EDITOR
        private Quaternion _previousRotation;
        private Color _previousColor;
        private float _previousIntensity, _previousShadowStrength;
        private bool _previousChanged;
        private Light _previewSun;

        public Shader PreviewShader => _skyShader;
        public bool CanPreview => !Application.isPlaying && isActiveAndEnabled && _sun && _skyShader;

        public void BeginPreview(GameClock clock, Material sky)
        {
            if (!CanPreview || _sky)
            {
                return;
            }

            _previewSun = _sun;
            _previousRotation = _sun.transform.localRotation;
            _previousChanged = _sun.transform.hasChanged;
            _previousColor = _sun.color;
            _previousIntensity = _sun.intensity;
            _previousShadowStrength = _sun.shadowStrength;
            _sky = sky;
            BindLighting();
            ApplyLighting(clock);
        }

        public void EndPreview()
        {
            if (ReferenceEquals(_previewSun, null))
            {
                return;
            }

            DaylightLightController.EndPreview();
            RestoreLighting();
            if (_previewSun)
            {
                _previewSun.transform.localRotation = _previousRotation;
                _previewSun.transform.hasChanged = _previousChanged;
                _previewSun.color = _previousColor;
                _previewSun.intensity = _previousIntensity;
                _previewSun.shadowStrength = _previousShadowStrength;
            }
            _previewSun = null;
            _sky = null;
        }
#endif

        private void LateUpdate()
        {
            ApplyLighting(_clock.Clock);
        }

        private void ApplyLighting(GameClock clock)
        {
            var weather = WeatherController.Instance;
            float cover = weather ? weather.CloudCover : .24f;
            Vector2 offset = weather ? weather.CloudOffset : Vector2.zero;
            float overcast = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.24f, .72f, cover));
            float t = clock.SolarTime;
            ApplySun(clock, cover, offset, overcast);
            ApplyAtmosphere(t, overcast);
            _sky.SetFloat("_CloudCover", cover);
            _sky.SetVector("_CloudOffset", new Vector4(offset.x, offset.y, 0, 0));
        }

        private void ApplySun(GameClock clock, float cover, Vector2 offset, float overcast)
        {
            // AI: Rotate in a tilted plane. Opposite horizons meet the night arc continuously.
            float phase = clock.PhaseProgress;
            float arc = clock.IsDaytime ? Mathf.Clamp01(_sunRotationCurve.Evaluate(phase)) : 1 + phase;
            float angle = Mathf.PI * arc;
            float tilt = _maximumElevation * Mathf.Deg2Rad;
            Vector3 rise = Quaternion.Euler(0, _sunriseDirection, 0) * Vector3.forward;
            Vector3 peak = Vector3.up * Mathf.Sin(tilt) + Vector3.Cross(rise, Vector3.up) * Mathf.Cos(tilt);
            Vector3 direction = rise * Mathf.Cos(angle) + peak * Mathf.Sin(angle);
            SolarElevation = Mathf.Asin(Mathf.Clamp(direction.y, -1, 1)) * Mathf.Rad2Deg;
            _sun.transform.rotation = Quaternion.LookRotation(-direction, Vector3.up);

            float daylight = clock.IsDaytime ? phase : (phase < .5f ? 1 : 0);
            float cloud = CloudField.Sample(direction, cover, offset);
            DirectTransmission = (1 - overcast) * (1 - cloud);
            float above = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 3, SolarElevation));
            _sun.color = _sunColor.Evaluate(daylight);
            _sun.intensity = clock.IsDaytime ? Mathf.Max(0, _sunIntensity.Evaluate(daylight)) *
                above * Mathf.Lerp(.18f, 1, DirectTransmission) : 0;
            _sun.shadowStrength = Mathf.Clamp01(_shadowStrength.Evaluate(daylight)) * DirectTransmission * above;

            _sky.SetVector("_SunDirection", direction);
            _sky.SetColor("_DiscColor", _discColor.Evaluate(daylight) * _discBrightness);
            _sky.SetColor("_GlowColor", _glowColor.Evaluate(daylight) * _glowIntensity);
            _sky.SetFloat("_DiscRadius", Mathf.Min(90, _discDiameterDegrees * .5f) * Mathf.Deg2Rad);
            _sky.SetFloat("_GlowRadius", _glowRadiusDegrees * Mathf.Deg2Rad);
            _sky.SetFloat("_Overcast", overcast);
        }

        private void ApplyAtmosphere(float t, float overcast)
        {
            float dim = Mathf.Lerp(1, .62f, overcast);
            _sky.SetColor("_SkyColor", _skyColor.Evaluate(t));
            _sky.SetColor("_HorizonColor", _horizonColor.Evaluate(t));
            _sky.SetColor("_GroundColor", _groundColor.Evaluate(t));
            _sky.SetColor("_CloudColor", _cloudColor.Evaluate(t));
            _sky.SetColor("_CloudShadowColor", _cloudShadowColor.Evaluate(t));
            _sky.SetFloat("_SkyBrightness", Mathf.Max(0, _skyBrightness.Evaluate(t)) * dim);

            float ambient = Mathf.Max(0, _ambientIntensity.Evaluate(t)) * dim;
            Color sky = _ambientSky.Evaluate(t) * ambient;
            RenderSettings.ambientSkyColor = sky;
            // AI: Compare weather-adjusted ambient light with the clear midday sky.
            float noon = _ambientSky.Evaluate(.5f).grayscale * _ambientIntensity.Evaluate(.5f);
            DaylightLightController.ApplySkyBrightness(100f * Mathf.Clamp01(sky.grayscale / Mathf.Max(.0001f, noon)));
            RenderSettings.ambientEquatorColor = _ambientEquator.Evaluate(t) * ambient;
            RenderSettings.ambientGroundColor = _ambientGround.Evaluate(t) * ambient;
            RenderSettings.reflectionIntensity = Mathf.Max(0, _reflectionIntensity.Evaluate(t)) * dim;
            RenderSettings.fog = _fogEnabled;
            if (_fogEnabled)
            {
                RenderSettings.fogMode = _fogMode;
                RenderSettings.fogColor = Color.Lerp(_fogColor.Evaluate(t), _cloudShadowColor.Evaluate(t), overcast) * dim;
                RenderSettings.fogDensity = Mathf.Max(0, _fogDensity.Evaluate(t));
                RenderSettings.fogStartDistance = Mathf.Max(0, _fogStart.Evaluate(t));
                RenderSettings.fogEndDistance = Mathf.Max(RenderSettings.fogStartDistance + 1, _fogEnd.Evaluate(t));
            }
        }
    }
}
