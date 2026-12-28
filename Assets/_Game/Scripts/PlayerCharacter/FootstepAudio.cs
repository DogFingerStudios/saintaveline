// AI: Sample animated contacts once for sound playback and independent, surface-dependent movement cues.
using SaintAveline.Shared;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class FootstepAudio : MonoBehaviour, IMovementContactSource
{
    [System.Serializable]
    public sealed class SurfaceNoise
    {
        [Min(0)] public float Grass = 0.6f;
        [Min(0)] public float Sand = 0.7f;
        [Min(0)] public float Dirt = 1;
        [Min(0)] public float Concrete = 1.1f;
        [Min(0)] public float Gravel = 1.3f;
        [Min(0)] public float Wood = 1.5f;
        [Min(0)] public float Metal = 1.8f;
        [Min(0)] public float ShallowWater = 2;

        public float this[SurfaceType surface] => surface switch
        {
            SurfaceType.Grass => Grass,
            SurfaceType.Sand => Sand,
            SurfaceType.Dirt => Dirt,
            SurfaceType.Gravel => Gravel,
            SurfaceType.Wood => Wood,
            SurfaceType.Metal => Metal,
            SurfaceType.ShallowWater => ShallowWater,
            _ => Concrete
        };
    }

    [SerializeField] private SurfaceNoise _noise = new SurfaceNoise();
    [SerializeField, Min(0.01f)] private float _contactSeconds = 0.28f;
    [SerializeField, Min(0)] private float _landingNoise = 1;
    private FPSMovement _movement;
    public MovementContact Contact { get; private set; }

    private void OnDisable()
    {
        Contact = default;
        _leftRaised = _rightRaised = false;
        _ladder = null;
    }

    private void Emit(Vector3 point, SurfaceType surface, float minimum = 0)
    {
        float noise = Mathf.Max(minimum, _movement.MovementSample.Noise) * _noise[surface];
        Contact = new MovementContact(point.x, point.y, point.z, noise, surface.ToString(),
            Time.timeAsDouble + _contactSeconds);
    }

    public AudioClip[] concreteSteps;
    public AudioClip[] woodSteps;
    public AudioClip[] dirtSteps;
    public bool IsEnabled { get; set; } = true;

    [Header("Ladder contacts")]
    [SerializeField] private AudioClip[] _rungSteps;
    [SerializeField] private AudioClip[] _rungGrips;
    [SerializeField, Range(0f, 1f)] private float _rungVolume = 0.72f;
    private Ladder _ladder;
    private float _lastHeight;
    private float _lastLip;
    private float _nextBoot;
    private float _nextGrip;
    private int _lastStep;
    private int _lastGrip;

    private AudioSource _source;
    private Transform _rig;
    private Transform _left;
    private Transform _right;
    private bool _leftRaised;
    private bool _rightRaised;
    private int _groundMask;

    public void BindFeet(Animator animator)
    {
        _source = GetComponent<AudioSource>();
        _movement = GetComponent<FPSMovement>();
        _rig = animator.transform;
        _left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        _right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        _groundMask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player", "ZoneBoxLayer");
    }

    public void SampleContacts(bool walking, bool landed)
    {
        if (!isActiveAndEnabled || !walking || landed)
        {
            _leftRaised = false;
            _rightRaised = false;
            if (isActiveAndEnabled && landed)
            {
                PlayAt(_left.position.y <= _right.position.y ? _left.position : _right.position, _landingNoise);
            }
            return;
        }

        bool left = Planted(_left, ref _leftRaised);
        bool right = Planted(_right, ref _rightRaised);
        if (left || right)
        {
            PlayAt(left ? _left.position : _right.position);
        }
    }

    public void SampleLadder(LadderClimber climber)
    {
        if (!climber.Attached || !isActiveAndEnabled)
        {
            _ladder = null;
            return;
        }

        var ladder = climber.Rail;
        float height = climber.Height / ladder.Spacing;
        if (_ladder != ladder)
        {
            _ladder = ladder;
            _lastHeight = height;
            _lastLip = climber.Lip;
            PlayContact(_rungGrips, ref _lastGrip, 0.5f);
            return;
        }

        // AI: Count crossings in either direction. Discard skipped contacts at debug speed.
        bool up = height > _lastHeight;
        float before = up ? _lastHeight : -_lastHeight;
        float after = up ? height : -height;
        bool boot = Mathf.FloorToInt(before) != Mathf.FloorToInt(after);
        bool grip = Mathf.FloorToInt(before + 0.35f) != Mathf.FloorToInt(after + 0.35f);
        bool landing = _lastLip < 0.68f && climber.Lip >= 0.68f;
        bool descending = _lastLip > 0.68f && climber.Lip <= 0.68f;
        _lastHeight = height;
        _lastLip = climber.Lip;
        // AI: A quiet grip must never mask the next boot strike at low frame rates.
        if (landing || (boot && Time.time >= _nextBoot))
        {
            Emit(transform.position, SurfaceType.Metal);
            PlayContact(_rungSteps, ref _lastStep, landing ? 1f : 0.8f);
            _nextBoot = Time.time + 0.105f;
        }
        else if (descending || (grip && after - before <= 9f * Time.deltaTime && Time.time >= _nextGrip))
        {
            PlayContact(_rungGrips, ref _lastGrip, 0.26f);
            _nextGrip = Time.time + 0.105f;
        }
    }

    private void PlayContact(AudioClip[] clips, ref int previous, float volume)
    {
        if (!IsEnabled || !_source.isActiveAndEnabled || clips == null || clips.Length == 0)
        {
            return;
        }
        previous = (previous + Random.Range(1, clips.Length)) % clips.Length;
        _source.pitch = 1f;
        _source.PlayOneShot(clips[previous], volume * _rungVolume);
    }

    private bool Planted(Transform foot, ref bool raised)
    {
        // AI: Survivalist's ankle rests about 13 cm above its sole. Require a swing before each plant.
        float height = foot.position.y - _rig.position.y;
        if (height > 0.20f)
        {
            raised = true;
        }
        else if (raised && height <= 0.17f)
        {
            raised = false;
            return true;
        }
        return false;
    }

    private void PlayAt(Vector3 ankle, float minimum = 0)
    {
        if (!Physics.Raycast(ankle + Vector3.up * 0.15f, Vector3.down, out RaycastHit hit,
                0.5f, _groundMask, QueryTriggerInteraction.Ignore))
        {
            return;
        }

        var surface = SurfaceIdentifier.Resolve(hit);
        Emit(hit.point, surface, minimum);
        var clips = surface switch
        {
            SurfaceType.Wood => woodSteps,
            SurfaceType.Dirt or SurfaceType.Grass or SurfaceType.Sand or SurfaceType.Gravel => dirtSteps,
            _ => concreteSteps
        };

        if (IsEnabled && _source.isActiveAndEnabled && clips != null && clips.Length > 0)
        {
            _source.pitch = Random.Range(0.9f, 1.1f);
            _source.PlayOneShot(clips[Random.Range(0, clips.Length)]);
        }
    }
}
