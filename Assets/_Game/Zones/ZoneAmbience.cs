// AI: Crossfade the winning zone's local sound without changing weather or global audio.
using UnityEngine;
using UnityEngine.Audio;

[DisallowMultipleComponent]
public sealed class ZoneAmbience : MonoBehaviour
{
    [SerializeField] private ZoneManager _manager;
    [SerializeField] private AudioMixerGroup _output;
    [SerializeField, Min(0)] private float _fadeSeconds = 1.25f;
    private AudioSource _current;
    private AudioSource _outgoing;
    private float _from;
    private float _to;
    private float _outgoingFrom;
    private float _elapsed;

    private AudioSource CreateLoop()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.volume = 0;
        source.outputAudioMixerGroup = _output;
        return source;
    }

    internal void OnEnable()
    {
        if (!_manager)
        {
            Debug.LogWarning("Assign the player ZoneManager to zone ambience.", this);
            return;
        }
        _manager.LocationChanged += Transition;
        Transition(_manager.CurrentZone ? _manager.CurrentZone.Data : null);
    }

    internal void OnDisable()
    {
        if (_manager)
        {
            _manager.LocationChanged -= Transition;
        }
        Silence(_current);
        Silence(_outgoing);
    }

    private static void Silence(AudioSource source)
    {
        if (source)
        {
            source.Stop();
            source.clip = null;
            source.volume = 0;
        }
    }

    private void Transition(ZoneData next)
    {
        var clip = next ? next.Ambience : null;
        if (!_current && !clip)
        {
            return;
        }
        if (!_current)
        {
            _current = CreateLoop();
            _outgoing = CreateLoop();
        }

        if (clip && _current.clip != clip)
        {
            // AI: Reuse the returning loop or replace the quieter of two fading sources.
            if (_outgoing.clip == clip || _outgoing.volume <= _current.volume)
            {
                (_current, _outgoing) = (_outgoing, _current);
            }
            if (_current.clip != clip)
            {
                Silence(_current);
                _current.clip = clip;
                _current.Play();
            }
        }
        _from = _current.volume;
        _outgoingFrom = _outgoing.volume;
        _to = clip ? next.AmbienceVolume : 0;
        _elapsed = 0;
        Advance(0);
    }

    private void Update()
    {
        if (_current && _elapsed < _fadeSeconds)
        {
            Advance(Time.deltaTime);
        }
    }

    internal void Advance(float delta)
    {
        _elapsed += delta;
        float t = _fadeSeconds > 0 ? Mathf.Clamp01(_elapsed / _fadeSeconds) : 1;
        _current.volume = Mathf.Lerp(_from, _to, t);
        _outgoing.volume = Mathf.Lerp(_outgoingFrom, 0, t);
        if (t >= 1)
        {
            Silence(_outgoing);
            if (_to == 0)
            {
                Silence(_current);
            }
        }
    }
}
