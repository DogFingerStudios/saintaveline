using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class FootstepAudio : MonoBehaviour
{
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
        _rig = animator.transform;
        _left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        _right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        _groundMask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player", "ZoneBoxLayer");
    }

    public void SampleContacts(bool walking, bool landed)
    {
        if (!isActiveAndEnabled || !IsEnabled || !walking || landed)
        {
            _leftRaised = false;
            _rightRaised = false;
            if (isActiveAndEnabled && IsEnabled && landed)
            {
                PlayAt(_left.position.y <= _right.position.y ? _left.position : _right.position);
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
        if (!climber.Attached || !isActiveAndEnabled || !IsEnabled)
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
        if (clips == null || clips.Length == 0)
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

    private void PlayAt(Vector3 ankle)
    {
        if (!Physics.Raycast(ankle + Vector3.up * 0.15f, Vector3.down, out RaycastHit hit,
                0.5f, _groundMask, QueryTriggerInteraction.Ignore))
        {
            return;
        }

        var surface = hit.collider.GetComponentInParent<SurfaceIdentifier>();
        AudioClip[] clips = concreteSteps;
        if (surface != null && surface.surfaceType == SurfaceType.Wood)
        {
            clips = woodSteps;
        }
        else if (surface != null && surface.surfaceType == SurfaceType.Dirt)
        {
            clips = dirtSteps;
        }

        if (clips != null && clips.Length > 0)
        {
            _source.pitch = Random.Range(0.9f, 1.1f);
            _source.PlayOneShot(clips[Random.Range(0, clips.Length)]);
        }
    }
}
