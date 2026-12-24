using UnityEngine;
using UnityEngine.Audio;

namespace KeepDriving
{
    [DisallowMultipleComponent]
    public sealed class CarAudio : MonoBehaviour
    {
        [SerializeField] AudioMixerGroup _sfxGroup;
        [SerializeField] AudioClip _idleClip;
        [SerializeField] AudioClip _engineClip;
        [SerializeField] AudioClip _boostClip;
        [SerializeField] AudioClip _pavementClip;
        [SerializeField] AudioClip _gravelClip;

        [Header("Collision one-shots")]
        [SerializeField] AudioClip _lowSpeedImpactClip;
        [SerializeField] AudioClip _metalCrunchClip;
        [SerializeField] AudioClip _hardImpactClip;

        AudioSource _idle, _engine, _boost, _pavement, _gravel, _impact;
        float _nextImpactTime;
        bool _wasBoosting;

        internal AudioMixerGroup SfxGroup => _sfxGroup;

        void Awake()
        {
            if (!_sfxGroup)
            {
                return;
            }

            _idle = CreateSource(_idleClip, true, .7f);
            _engine = CreateSource(_engineClip, true, .7f);
            _boost = CreateSource(_boostClip, false, .7f);
            _pavement = CreateSource(_pavementClip, true, 0f);
            _gravel = CreateSource(_gravelClip, true, .7f);

            AudioClip initialImpact = _lowSpeedImpactClip ? _lowSpeedImpactClip
                : (_metalCrunchClip ? _metalCrunchClip : _hardImpactClip);
            _impact = CreateSource(initialImpact, false, .65f);
            if (_impact)
            {
                _impact.volume = 1f;
            }
        }

        AudioSource CreateSource(AudioClip clip, bool loop, float spatialBlend)
        {
            if (!clip)
            {
                return null;
            }

            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = _sfxGroup;
            source.clip = clip;
            source.loop = loop;
            source.volume = 0f;
            source.spatialBlend = spatialBlend;
            source.dopplerLevel = 0f;
            source.minDistance = 5f;
            return source;
        }

        internal void UpdateMix(bool driving, bool inCabin, float speed, float speedRatio, float load,
            bool boosting, bool grounded, bool onPavement)
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            float running = driving ? Mathf.Max(Mathf.InverseLerp(0f, 7f, speed), load * .6f) : 0f;
            float road = driving && grounded ? Mathf.InverseLerp(1f, 24f, speed) : 0f;
            SetLoop(_idle, driving ? .24f * (1f - running) : 0f, 1f + .12f * load, dt);
            SetLoop(_engine, running * Mathf.Lerp(.16f, .44f, load),
                Mathf.Lerp(.72f, 1.4f, speedRatio) + .15f * load, dt);

            // AI: The _pavement recording is from inside the cabin. Use a quieter bed in chase view.
            SetLoop(_pavement, onPavement ? road * (inCabin ? .30f : .17f) : 0f,
                Mathf.Lerp(.75f, 1.15f, road), dt);
            SetLoop(_gravel, onPavement ? 0f : road * .29f, Mathf.Lerp(.7f, 1.2f, road), dt);

            if (_boost)
            {
                if (!driving)
                {
                    _boost.Stop();
                }
                else if (boosting && !_wasBoosting)
                {
                    _boost.volume = .27f;
                    _boost.Play();
                }
            }
            _wasBoosting = driving && boosting;
        }

        internal void PlayImpact(float speedIntoSurface)
        {
            const float minimumSpeed = 1.1f;
            if (!isActiveAndEnabled || !_impact || speedIntoSurface < minimumSpeed ||
                Time.unscaledTime < _nextImpactTime)
            {
                return;
            }

            AudioClip clip = speedIntoSurface >= 8f ? _hardImpactClip
                : (speedIntoSurface >= 3.5f ? _metalCrunchClip : _lowSpeedImpactClip);
            if (!clip)
            {
                clip = _impact.clip;
            }

            _nextImpactTime = Time.unscaledTime + .4f;
            float strength = Mathf.InverseLerp(minimumSpeed, 14f, speedIntoSurface);
            _impact.PlayOneShot(clip, Mathf.Lerp(.20f, .85f, strength));
        }

        static void SetLoop(AudioSource source, float volume, float pitch, float dt)
        {
            if (!source)
            {
                return;
            }

            source.pitch = Mathf.MoveTowards(source.pitch, pitch, 2f * dt);
            source.volume = Mathf.MoveTowards(source.volume, volume, 1.6f * dt);
            if (source.volume > 0f)
            {
                if (!source.isPlaying)
                {
                    source.Play();
                }
            }
            else if (source.isPlaying)
            {
                source.Stop();
            }
        }

        void OnDisable()
        {
            if (_idle)
            {
                _idle.Stop();
            }
            if (_engine)
            {
                _engine.Stop();
            }
            if (_boost)
            {
                _boost.Stop();
            }
            if (_pavement)
            {
                _pavement.Stop();
            }
            if (_gravel)
            {
                _gravel.Stop();
            }
            if (_impact)
            {
                _impact.Stop();
            }
            _nextImpactTime = 0f;
            _wasBoosting = false;
        }

        void OnDestroy()
        {
            if (_idle)
            {
                Destroy(_idle);
            }
            if (_engine)
            {
                Destroy(_engine);
            }
            if (_boost)
            {
                Destroy(_boost);
            }
            if (_pavement)
            {
                Destroy(_pavement);
            }
            if (_gravel)
            {
                Destroy(_gravel);
            }
            if (_impact)
            {
                Destroy(_impact);
            }
        }
    }
}
