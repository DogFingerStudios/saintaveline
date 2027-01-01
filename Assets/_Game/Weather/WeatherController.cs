// AI: WeatherController simulates weather transitions, surface accumulation and effects, and restores saved conditions.
using UnityEngine;
using UnityEngine.Audio;

namespace KeepDriving
{
    [DisallowMultipleComponent]
    public sealed class WeatherController : MonoBehaviour
    {
        public enum WeatherPreset
        {
            Clear,
            Overcast,
            Rain
        }

        public static WeatherController Instance { get; private set; }
        internal float FoliageWind { get; private set; }

        [SerializeField] private WeatherPreset _preset = WeatherPreset.Rain;
        [SerializeField, Range(0f, 1f), Tooltip("Controls rainfall during the Rain preset. 1 is a torrential downpour.")]
        private float _rainIntensity = .9f;
        [SerializeField, Range(0f, 1f), Tooltip("Controls snowfall independently of the weather preset and rain.")]
        private float _snowIntensity;
        [SerializeField, Range(0f, 1f)] private float _maximumSnowCoverage = .9f;
        [SerializeField, Min(1f)] private float _snowAccumulationSeconds = 60f;
        [SerializeField, Min(1f)] private float _snowMeltSeconds = 150f;
        internal bool CanMarkSnow => _snowCoverage >= .12f;
        [SerializeField, Min(1f)] private float _puddleFillSeconds = 60f;
        [SerializeField, Min(1f)] private float _puddleDrainSeconds = 100f;
        [SerializeField, Min(0f)] private float _transitionSeconds = 40f;
        [SerializeField, Range(0f, 360f)] private float _windHeading = 65f;
        [SerializeField, Min(0f)] private float _gustStrength = 3f;
        [SerializeField, Range(0f, 1f)] private float _audioVolume = .45f;
        [SerializeField] private Camera _view;
        [SerializeField] private WeatherSurfaces _surfaces = new();
        internal TruckEntity CabinTruck { get; set; }
        [SerializeField] private Shader _rainShader;
        [SerializeField] private AudioMixerGroup _audioOutput;
        [SerializeField] private AudioClip _softRainClip;
        [SerializeField] private AudioClip _mediumRainClip;
        [SerializeField] private AudioClip _hardRainClip;
        [SerializeField] private LayerMask _shelterLayers = Physics.DefaultRaycastLayers;

        private static readonly int _RoadWetness = Shader.PropertyToID("_StAvRoadWetness");
        private static readonly int _SnowCoverage = Shader.PropertyToID("_StAvSnowCoverage");
        private static readonly int _RoadPuddles = Shader.PropertyToID("_StAvRoadPuddles");
        private static readonly int _SplashMode = Shader.PropertyToID("_SplashMode");
        private static readonly int _TreeWind = Shader.PropertyToID("_CTI_SRP_Wind");
        private static readonly int _TreeTurbulence = Shader.PropertyToID("_CTI_SRP_Turbulence");

        private Material _rainMaterial, _splashMaterial;
        private readonly System.Random _splashRandom = new();
        public float CloudCover => _cloudCover;
        public Vector2 CloudOffset => _cloudOffset;

        private Vector4 _originalTreeWind;
        private float _originalTreeTurbulence, _originalRoadWetness, _originalRoadPuddles;
        private ParticleSystem _rain, _snow, _splashes;
        private static readonly float[] _RainAudioLevels = { .2f, .5f, 1f };
        private readonly AudioSource[] _rainLayers = new AudioSource[_RainAudioLevels.Length];
        private readonly AudioLowPassFilter[] _rainFilters = new AudioLowPassFilter[_RainAudioLevels.Length];
        private AudioClip _generatedRainClip;
        private AudioSource _windAudio;
        private float _cloudCover, _precipitationBlend, _windSpeed, _nextShelterCheck, _nextGrassUpdate;
        private float ActiveRainIntensity => _precipitationBlend * Mathf.Clamp01(_rainIntensity);
        private float _wetness, _puddleLevel, _splashTimer;
        private float _snowCoverage, _snowBurial, _originalSnowCoverage;
        private SnowTracks _snowTracks;
        private Vector2 _cloudOffset;
        private Vector3 _lastCameraPosition;
        private bool _started, _sheltered;

        [System.Serializable]
        internal sealed class WeatherState
        {
            public int Version;
            public WeatherPreset Preset;
            public float RainIntensity, SnowIntensity, MaximumSnowCoverage;
            public float CloudCover, PrecipitationBlend, WindSpeed, WindHeading, GustStrength;
            public Vector2 CloudOffset;
            public float Wetness, PuddleLevel, SnowCoverage;

            private static bool Unit(float value) => value >= 0 && value <= 1;

            public void Validate()
            {
                if (Version != 1 || !System.Enum.IsDefined(typeof(WeatherPreset), Preset) ||
                    !Unit(RainIntensity) || !Unit(SnowIntensity) || !Unit(MaximumSnowCoverage) ||
                    !Unit(CloudCover) || !Unit(PrecipitationBlend) || !Unit(Wetness) || !Unit(PuddleLevel) ||
                    !Unit(SnowCoverage) || !(WindHeading >= 0 && WindHeading <= 360) ||
                    !(WindSpeed >= 0 && WindSpeed <= 8) || !(GustStrength >= 0 && float.IsFinite(GustStrength)) ||
                    !float.IsFinite(CloudOffset.x) || !float.IsFinite(CloudOffset.y))
                {
                    throw new System.IO.InvalidDataException("Invalid saved weather conditions.");
                }
            }
        }

        internal WeatherState CaptureWeather()
        {
            return new WeatherState
            {
                Version = 1, Preset = _preset, RainIntensity = _rainIntensity, SnowIntensity = _snowIntensity,
                MaximumSnowCoverage = _maximumSnowCoverage, CloudCover = _cloudCover, CloudOffset = _cloudOffset,
                PrecipitationBlend = _precipitationBlend, WindSpeed = _windSpeed, WindHeading = _windHeading,
                GustStrength = _gustStrength, Wetness = _wetness, PuddleLevel = _puddleLevel, SnowCoverage = _snowCoverage
            };
        }

        internal void RestoreWeather(WeatherState state)
        {
            _preset = state.Preset;
            _rainIntensity = state.RainIntensity;
            _snowIntensity = state.SnowIntensity;
            _maximumSnowCoverage = state.MaximumSnowCoverage;
            _cloudCover = state.CloudCover;
            _cloudOffset = state.CloudOffset;
            _precipitationBlend = state.PrecipitationBlend;
            _windSpeed = state.WindSpeed;
            _windHeading = state.WindHeading;
            _gustStrength = state.GustStrength;
            _wetness = state.Wetness;
            _puddleLevel = state.PuddleLevel;
            _snowCoverage = state.SnowCoverage;
            _nextGrassUpdate = 0;
        }

        private (float Clouds, float Precipitation, float Wind) Target => _preset switch
        {
            WeatherPreset.Rain => (.94f, 1f, 8f),
            WeatherPreset.Overcast => (.72f, 0f, 5f),
            _ => (.24f, 0f, 1.5f)
        };

        public void SetPreset(WeatherPreset value)
        {
            _preset = value;
        }

        private void OnEnable()
        {
            if (Instance && Instance != this)
            {
                enabled = false;
                return;
            }

            Instance = this;
            // AI: Initialize before session restoration. Camera-dependent setup can run later.
            (_cloudCover, _precipitationBlend, _windSpeed) = Target;
            _wetness = ActiveRainIntensity;
            _snowCoverage = 0f;
            _puddleLevel = 0f;
        }

        private void LateUpdate()
        {
            if (!_view)
            {
                _view = Camera.main;
            }

            if (!_view)
            {
                return;
            }

            if (!_started)
            {
                StartWeather();
            }

            var (clouds, precipitation, wind) = Target;
            float dt = Time.deltaTime;
            float blend = _transitionSeconds > 0f ? dt / _transitionSeconds : 1f;
            _cloudCover = Mathf.MoveTowards(_cloudCover, clouds, blend);
            _precipitationBlend = Mathf.MoveTowards(_precipitationBlend, precipitation, blend);
            _windSpeed = Mathf.MoveTowards(_windSpeed, wind, blend * 8f);
            float gust = Mathf.PerlinNoise(Time.time * .23f, 4f) * _gustStrength * _cloudCover;
            float gustPulse = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.36f, .68f,
                Mathf.PerlinNoise(Time.time * .4f, 12f)));
            Vector3 direction = Quaternion.Euler(0f, _windHeading, 0f) * Vector3.forward;
            Vector3 windVelocity = direction * (_windSpeed + gust);

            _cloudOffset += new Vector2(windVelocity.x, windVelocity.z) * (dt * .0015f);
            FoliageWind = Mathf.Clamp01(windVelocity.magnitude / 12f);
            Shader.SetGlobalVector(_TreeWind, new Vector4(direction.x, 0f, direction.z, FoliageWind));
            if (Time.time >= _nextGrassUpdate)
            {
                _surfaces.ApplyGrassWind(FoliageWind);
                _nextGrassUpdate = Time.time + .5f;
            }

            Shader.SetGlobalFloat(_TreeTurbulence, gust * .15f);
            _wetness = Mathf.MoveTowards(_wetness, ActiveRainIntensity, dt * .10f);
            Shader.SetGlobalFloat(_RoadWetness, _wetness);
            UpdateGroundPuddles(dt);
            UpdateSnowCover(dt);
            // AI: Steady wind tips falling drops slightly. Gusts carry them further sideways.
            UpdatePrecipitation(direction * (_windSpeed * .19f + gustPulse * (_gustStrength + gust) * .6f), windVelocity, dt);
        }

        private void UpdateSnowCover(float dt)
        {
            float snowfall = Mathf.Clamp01(_snowIntensity);
            float limit = Mathf.Clamp01(_maximumSnowCoverage);
            _snowCoverage = Mathf.Min(_snowCoverage, limit);
            if (snowfall > 0f)
            {
                _snowCoverage = Mathf.MoveTowards(_snowCoverage, limit,
                    snowfall * limit * dt / Mathf.Max(1f, _snowAccumulationSeconds));
                _snowBurial += snowfall * dt / 14f;
            }
            else
            {
                _snowCoverage = Mathf.MoveTowards(_snowCoverage, 0f, limit * dt / Mathf.Max(1f, _snowMeltSeconds));
            }

            Shader.SetGlobalFloat(_SnowCoverage, _snowCoverage);
            if (_snowTracks != null)
            {
                if (_snowCoverage <= 0f)
                {
                    ClearSnowTracks();
                }
                else
                {
                    Vector3 position = _view.transform.position;
                    _snowTracks.Update(new Vector2(position.x, position.z), _snowBurial);
                }
            }
        }

        internal void MarkSnowTire(RaycastHit hit, Vector2 direction, float travel)
        {
            if (!CanMarkSnow || hit.normal.y < .72f || !_surfaces.IsGround(hit.collider))
            {
                return;
            }

            _snowTracks ??= new SnowTracks();
            Vector2 center = new Vector2(hit.point.x, hit.point.z) - direction * (travel * .5f);
            _snowTracks.Add(center, direction, .32f + travel, .24f, _snowBurial);
        }

        private void ClearSnowTracks()
        {
            _snowTracks?.Dispose();
            _snowTracks = null;
        }

        private void UpdateGroundPuddles(float dt)
        {
            float rainfall = ActiveRainIntensity;
            if (rainfall > .001f)
            {
                _puddleLevel = Mathf.Clamp01(_puddleLevel + rainfall * dt / Mathf.Max(1f, _puddleFillSeconds));
            }
            else
            {
                _puddleLevel = Mathf.MoveTowards(_puddleLevel, 0f, dt / Mathf.Max(1f, _puddleDrainSeconds));
            }

            Shader.SetGlobalFloat(_RoadPuddles, _puddleLevel);
        }

        private void StartWeather()
        {
            _surfaces.Initialize();
            _originalTreeWind = Shader.GetGlobalVector(_TreeWind);
            _originalTreeTurbulence = Shader.GetGlobalFloat(_TreeTurbulence);
            _originalRoadWetness = Shader.GetGlobalFloat(_RoadWetness);
            _originalSnowCoverage = Shader.GetGlobalFloat(_SnowCoverage);
            _snowBurial = 0f;
            _originalRoadPuddles = Shader.GetGlobalFloat(_RoadPuddles);
            _splashTimer = 0f;
            _nextShelterCheck = 0f;
            _nextGrassUpdate = 0f;
            _lastCameraPosition = _view.transform.position;

            if (_rainShader)
            {
                CreateRain();
                CreateSplashes();
            }

            if (_softRainClip || _mediumRainClip || _hardRainClip)
            {
                CreateRainLayer(0, "Soft rain", _softRainClip);
                CreateRainLayer(1, "Medium rain", _mediumRainClip);
                CreateRainLayer(2, "Hard rain", _hardRainClip);
            }
            else
            {
                _generatedRainClip = GenerateAmbience("Rain ambience", true);
                CreateRainLayer(1, "Rain ambience", _generatedRainClip);
            }

            _windAudio = CreateAmbienceSource("Wind ambience", GenerateAmbience("Wind ambience", false));
            _started = true;
        }

        private ParticleSystem CreateEmitter(string objectName)
        {
            // AI: The game renderer excludes Default from its transparent pass.
            var emitter = new GameObject(objectName)
            {
                layer = LayerMask.NameToLayer("TransparentFX")
            };
            emitter.transform.SetParent(transform, false);
            var particles = emitter.AddComponent<ParticleSystem>();
            particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            return particles;
        }

        private void CreateRain()
        {
            _rain = CreateEmitter("Weather rain");

            var main = _rain.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.60f, .95f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(.009f, .019f);
            main.maxParticles = 5200;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

            var shape = _rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(23f, .15f, 23f);

            var velocity = _rain.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-.45f, .45f);
            velocity.y = new ParticleSystem.MinMaxCurve(-19f, -14f);
            velocity.z = new ParticleSystem.MinMaxCurve(-.45f, .45f);

            var renderer = _rain.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.cameraVelocityScale = 0f;
            renderer.velocityScale = .014f;
            renderer.lengthScale = 1.6f;
            _rainMaterial = new Material(_rainShader);
            renderer.sharedMaterial = _rainMaterial;
        }

        private void CreateSnow()
        {
            _snow = CreateEmitter("Weather snow");

            var main = _snow.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(.035f, .105f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(.83f, .9f, .96f, .48f), new Color(1f, 1f, 1f, .92f));
            main.maxParticles = 3600;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

            var shape = _snow.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(24f, 3f, 24f);

            var velocity = _snow.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.y = new ParticleSystem.MinMaxCurve(-2.3f, -1.1f);

            var flutter = _snow.noise;
            flutter.enabled = true;
            flutter.strength = .6f;
            flutter.frequency = .55f;
            flutter.scrollSpeed = .45f;

            var renderer = _snow.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = _rainMaterial;
        }

        private void UpdateSnow(Vector3 cameraPosition, Vector3 wind, bool underCover, bool cameraMoved)
        {
            float intensity = Mathf.Clamp01(_snowIntensity);
            if (!_snow)
            {
                if (underCover || intensity <= 0f || !_rainMaterial)
                {
                    return;
                }

                CreateSnow();
            }

            if (underCover)
            {
                if (_snow.isPlaying || _snow.particleCount > 0)
                {
                    _snow.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                }

                return;
            }

            if (cameraMoved)
            {
                _snow.Clear(false);
            }

            Vector3 drift = wind * .22f;
            _snow.transform.position = cameraPosition + Vector3.up * 4.5f - drift * 2.5f;
            var velocity = _snow.velocityOverLifetime;
            velocity.x = new ParticleSystem.MinMaxCurve(drift.x - .5f, drift.x + .5f);
            velocity.z = new ParticleSystem.MinMaxCurve(drift.z - .5f, drift.z + .5f);
            var emission = _snow.emission;
            emission.rateOverTime = intensity * Mathf.Lerp(85f, 880f, intensity);

            if (intensity > 0f && !_snow.isPlaying)
            {
                _snow.Play(false);
            }
            else if (intensity <= 0f && _snow.isPlaying)
            {
                _snow.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void CreateSplashes()
        {
            _splashes = CreateEmitter("Rain splashes");

            var main = _splashes.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.14f, .26f);
            main.maxParticles = 32;

            var emission = _splashes.emission;
            emission.enabled = false;
            var shape = _splashes.shape;
            shape.enabled = false;
            var size = _splashes.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, .25f, 1f, 1f));
            var color = _splashes.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;

            _splashMaterial = new Material(_rainShader);
            _splashMaterial.SetFloat(_SplashMode, 1f);
            var renderer = _splashes.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            renderer.sharedMaterial = _splashMaterial;
            _splashes.Play(false);
        }

        private void UpdateSplashes(Vector3 cameraPosition, bool underCover, float dt)
        {
            if (!_splashes)
            {
                return;
            }

            if (underCover || ActiveRainIntensity < .02f)
            {
                return;
            }

            _splashTimer -= dt * ActiveRainIntensity;
            if (_splashTimer > 0f)
            {
                return;
            }

            _splashTimer = .09f;
            Vector3 look = Vector3.ProjectOnPlane(_view.transform.forward, Vector3.up).normalized;
            Vector3 center = cameraPosition + look * 4.5f;
            for (int index = 0; index < 4; index++)
            {
                float angle = (float)_splashRandom.NextDouble() * 2f * Mathf.PI;
                float radius = Mathf.Sqrt((float)_splashRandom.NextDouble()) * 6.5f;
                Vector3 origin = center + new Vector3(Mathf.Cos(angle) * radius, 6f, Mathf.Sin(angle) * radius);
                if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 16f,
                    _shelterLayers, QueryTriggerInteraction.Ignore) || !_surfaces.IsGround(hit.collider) || hit.normal.y < .88f)
                {
                    continue;
                }

                bool road = hit.collider is not TerrainCollider;
                // AI: Match the terrain fill and slope limits in TerrainWeather.hlsl.
                float level = road ? _puddleLevel : _puddleLevel * .65f;
                bool inPuddle = hit.normal.y > (road ? .94f : .99f) &&
                    IsInPuddle(new Vector2(hit.point.x, hit.point.z), level);
                var drop = new ParticleSystem.EmitParams
                {
                    position = hit.point + Vector3.up * .025f,
                    startSize = Mathf.Lerp(.13f, .29f, (float)_splashRandom.NextDouble()),
                    startColor = new Color(.72f, .79f, .83f, road ? .48f : .27f)
                };
                if (inPuddle)
                {
                    drop.startSize *= 1.6f;
                    drop.startLifetime = .38f;
                    drop.startColor = new Color(.76f, .85f, .93f, .68f);
                }

                _splashes.Emit(drop, 1);
            }
        }

        // AI: Match the world-space mask in GroundWeather.hlsl.
        private static bool IsInPuddle(Vector2 mapPosition, float level)
        {
            if (level <= .08f)
            {
                return false;
            }

            Vector2 cell = mapPosition / 6f;
            int east = Mathf.FloorToInt(cell.x);
            int north = Mathf.FloorToInt(cell.y);
            uint hash;
            unchecked
            {
                hash = (uint)east * 1664525u ^ (uint)north * 1013904223u;
                hash ^= hash >> 16;
                hash *= 0x7feb352du;
                hash ^= hash >> 15;
            }

            float threshold = Mathf.Lerp(.08f, .57f, ((hash >> 16) & 255u) / 255f);
            float fill = Mathf.Clamp01((level - threshold) / (1f - threshold));
            var center = new Vector2(.35f + .30f * ((hash & 255u) / 255f),
                .35f + .30f * (((hash >> 8) & 255u) / 255f));
            Vector2 offset = (cell - new Vector2(east, north) - center) * 6f;
            offset.x += ((hash & 0x01000000u) == 0u ? -.25f : .25f) * offset.y;
            offset.x /= 1.65f;
            offset.y /= 1.15f;
            return offset.sqrMagnitude < fill;
        }

        internal static bool HasCover(Vector3 origin, int layers)
        {
            return Physics.Raycast(origin, Vector3.up, 10f, layers, QueryTriggerInteraction.Ignore);
        }

        internal static int ShelterLayers => Instance ? Instance._shelterLayers.value : Physics.DefaultRaycastLayers;

        private void UpdatePrecipitation(Vector3 wind, Vector3 snowWind, float dt)
        {
            Vector3 cameraPosition = _view.transform.position;
            if (Time.time >= _nextShelterCheck)
            {
                _sheltered = HasCover(cameraPosition + Vector3.up * .1f, _shelterLayers);
                _nextShelterCheck = Time.time + .15f;
            }

            bool underCover = _sheltered || (CabinTruck && CabinTruck.InCabin);
            bool cameraMoved = (cameraPosition - _lastCameraPosition).sqrMagnitude > 40f * 40f;
            UpdateSnow(cameraPosition, snowWind, underCover, cameraMoved);
            if (_rain)
            {
                if (cameraMoved)
                {
                    _rain.Clear(false);
                    if (_splashes)
                    {
                        _splashes.Clear(false);
                    }
                }

                // AI: Emit upwind so slanted drops still pass through the camera's surroundings.
                _rain.transform.position = cameraPosition + Vector3.up * 8f - wind * .32f;
                var velocity = _rain.velocityOverLifetime;
                velocity.x = new ParticleSystem.MinMaxCurve(wind.x - .45f, wind.x + .45f);
                velocity.z = new ParticleSystem.MinMaxCurve(wind.z - .45f, wind.z + .45f);

                var emission = _rain.emission;
                float intensity = ActiveRainIntensity;
                emission.rateOverTime = underCover ? 0f : intensity * Mathf.Lerp(550f, 5200f, intensity);
                var main = _rain.main;
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(.57f, .66f, .73f, Mathf.Lerp(.14f, .29f, intensity)),
                    new Color(.72f, .79f, .83f, Mathf.Lerp(.30f, .56f, intensity)));
                if (underCover && _rain.isPlaying)
                {
                    _rain.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
                else if (!underCover && ActiveRainIntensity > .001f && !_rain.isPlaying)
                {
                    _rain.Play(false);
                }
            }

            UpdateSplashes(cameraPosition, underCover, dt);
            _lastCameraPosition = cameraPosition;
            float audioBlend = 1f - Mathf.Exp(-6f * dt);
            UpdateRainAudio(ActiveRainIntensity, audioBlend, underCover);
            _windAudio.volume = Mathf.Lerp(_windAudio.volume,
                _audioVolume * FoliageWind * (underCover ? .2f : .58f), audioBlend);
        }

        private void UpdateRainAudio(float intensity, float blend, bool underCover)
        {
            int lower = -1, upper = -1;
            for (int index = 0; index < _rainLayers.Length; index++)
            {
                if (!_rainLayers[index])
                {
                    continue;
                }

                if (_RainAudioLevels[index] <= intensity)
                {
                    lower = index;
                }

                if (upper < 0 && _RainAudioLevels[index] >= intensity)
                {
                    upper = index;
                }
            }

            if (lower < 0)
            {
                lower = upper;
            }

            if (upper < 0)
            {
                upper = lower;
            }

            float mix = 0f;
            if (lower >= 0 && upper != lower)
            {
                mix = Mathf.InverseLerp(_RainAudioLevels[lower], _RainAudioLevels[upper], intensity);
            }

            float volume = _audioVolume * intensity * (underCover ? .48f : 1f);
            for (int index = 0; index < _rainLayers.Length; index++)
            {
                AudioSource source = _rainLayers[index];
                if (!source)
                {
                    continue;
                }

                float weight = 0f;
                if (index == lower)
                {
                    weight = 1f - mix;
                }
                else if (index == upper)
                {
                    weight = mix;
                }

                source.volume = Mathf.Lerp(source.volume, volume * weight, blend);
                _rainFilters[index].cutoffFrequency = underCover ? 850f : 22000f;
            }
        }

        private void CreateRainLayer(int index, string objectName, AudioClip clip)
        {
            if (!clip)
            {
                return;
            }

            AudioSource source = CreateAmbienceSource(objectName, clip);
            _rainLayers[index] = source;
            _rainFilters[index] = source.gameObject.AddComponent<AudioLowPassFilter>();
        }

        private AudioSource CreateAmbienceSource(string objectName, AudioClip clip)
        {
            var audioObject = new GameObject(objectName);
            audioObject.transform.SetParent(transform, false);
            var source = audioObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.volume = 0f;
            source.outputAudioMixerGroup = _audioOutput;
            source.clip = clip;
            source.Play();
            return source;
        }

        private static AudioClip GenerateAmbience(string clipName, bool precipitation)
        {
            // AI: Filter two passes of the same noise so the filter state wraps at the loop boundary.
            const int sampleRate = 24000;
            var samples = new float[sampleRate * 3];
            float low = 0f, smooth = 0f;
            for (int pass = 0; pass < 2; pass++)
            {
                var random = new System.Random(precipitation ? 91 : 131);
                for (int i = 0; i < samples.Length; i++)
                {
                    float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                    low += .012f * (noise - low);
                    smooth += .28f * (noise - smooth);
                    samples[i] = precipitation ? (smooth - low) * .8f : low * 2f;
                }
            }

            var clip = AudioClip.Create(clipName, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDisable()
        {
            if (Instance != this)
            {
                return;
            }

            Instance = null;
            if (!_started)
            {
                return;
            }

            _started = false;
            FoliageWind = 0f;
            _surfaces.Restore();

            Shader.SetGlobalVector(_TreeWind, _originalTreeWind);
            Shader.SetGlobalFloat(_TreeTurbulence, _originalTreeTurbulence);
            Shader.SetGlobalFloat(_RoadWetness, _originalRoadWetness);
            Shader.SetGlobalFloat(_SnowCoverage, _originalSnowCoverage);
            ClearSnowTracks();
            Shader.SetGlobalFloat(_RoadPuddles, _originalRoadPuddles);
            if (_splashes)
            {
                _splashes.gameObject.SetActive(false);
                Destroy(_splashes.gameObject);
            }

            _splashes = null;
            Destroy(_splashMaterial);
            _splashMaterial = null;
            if (_rain)
            {
                _rain.gameObject.SetActive(false);
                Destroy(_rain.gameObject);
            }

            _rain = null;
            if (_snow)
            {
                _snow.gameObject.SetActive(false);
                Destroy(_snow.gameObject);
            }

            _snow = null;
            Destroy(_rainMaterial);
            _rainMaterial = null;
            for (int index = 0; index < _rainLayers.Length; index++)
            {
                StopAmbience(_rainLayers[index]);
                _rainLayers[index] = null;
                _rainFilters[index] = null;
            }

            Destroy(_generatedRainClip);
            _generatedRainClip = null;
            if (_windAudio)
            {
                Destroy(_windAudio.clip);
                StopAmbience(_windAudio);
                _windAudio = null;
            }
        }

        private static void StopAmbience(AudioSource source)
        {
            if (source)
            {
                source.Stop();
                Destroy(source.gameObject);
            }
        }
    }
}
