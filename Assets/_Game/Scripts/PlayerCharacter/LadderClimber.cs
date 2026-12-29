// AI: Manage ladder attachment, saved holds and movement between landings.
using UnityEngine;

// AI: Movement is driven by signed travel input so players and NPCs share the same transitions.
public sealed class LadderClimber
{
    private enum Phase
    {
        Align, Travel, CrossLip, StepOff
    }

    private readonly CharacterController _controller;
    private readonly Transform _body;
    private readonly float _baseOffset;
    private Phase _phase;
    private Vector3 _origin;
    private Quaternion _facing;
    private float _progress;
    private bool _fromDeck;
    private bool _moving;
    private float _cooldown;

    public Ladder Rail { get; private set; }
    public bool Attached => Rail && Rail.isActiveAndEnabled;
    public bool Holding => Attached && _phase == Phase.Travel && !_moving;
    public bool Exiting => _phase == Phase.StepOff || (_phase == Phase.CrossLip && !_fromDeck);
    internal const float FollowGap = 2.2f;
    internal bool StartedAbove { get; private set; }
    internal bool ExitedAbove { get; private set; }
    internal float ClearanceFromEntry => StartedAbove ? UpperStop - Height : Height;
    public float Height { get; private set; }
    public float Weight { get; private set; }
    public float Lip { get; private set; }
    public Vector3 Feet => _body.position + Vector3.up * (_controller == null ? -_baseOffset : _controller.center.y - _controller.height * 0.5f);
    private float UpperStop => Rail.Height - 0.9f;
    private Vector3 OnRail => Rail.Bottom + Vector3.up * Height;

    public LadderClimber(CharacterController controller)
    {
        _controller = controller;
        _body = controller.transform;
    }

    public LadderClimber(Transform body, float baseOffset)
    {
        _body = body;
        _baseOffset = baseOffset;
    }

    public bool TryMount(Ladder ladder)
    {
        return TryMountAt(ladder, Feet);
    }

    internal bool TryMountAt(Ladder ladder, Vector3 landing, LadderClimber leader = null)
    {
        if (Attached || !ladder || !ladder.isActiveAndEnabled || Time.time < _cooldown ||
            (_controller != null && !_controller.isGrounded) ||
            !ladder.CanMount(landing, out _fromDeck) || !ladder.Reserve(this, leader, _fromDeck))
        {
            return false;
        }

        _moving = false;
        Rail = ladder;
        StartedAbove = _fromDeck;
        ExitedAbove = false;
        Height = _fromDeck ? UpperStop : Rail.Spacing;
        _origin = Feet;
        _facing = _body.rotation;
        _progress = 0f;
        Lip = _fromDeck ? 1f : 0f;
        Weight = 0f;
        _phase = Phase.Align;
        return true;
    }

    internal bool TryResume(Ladder ladder, float height, bool startedAbove)
    {
        // AI: Resume a mount or dismount on the rail instead of replaying a partial animation.
        if (Attached || height > ladder.Height - .9f || !ladder.Reserve(this, null, startedAbove))
        {
            return false;
        }
        Rail = ladder;
        Height = height;
        StartedAbove = _fromDeck = startedAbove;
        ExitedAbove = _moving = false;
        _phase = Phase.Travel;
        Lip = _progress = 0f;
        Weight = 1f;
        var position = _body.position + (OnRail - Feet);
        _controller.enabled = false;
        _body.SetPositionAndRotation(position, Quaternion.LookRotation(Rail.Forward));
        _controller.enabled = true;
        return true;
    }

    public void Release()
    {
        if (Rail)
        {
            Rail.Release(this);
        }
        Rail = null;
        Weight = 0f;
        _cooldown = Time.time + 0.35f;
    }

    private bool MoveTo(Vector3 feet)
    {
        if (_controller == null)
        {
            _body.position = feet + Vector3.up * _baseOffset;
            return true;
        }
        _controller.Move(feet - Feet);
        return (feet - Feet).sqrMagnitude < 0.08f * 0.08f;
    }

    public void Tick(float input, float speed, float dt)
    {
        if (!Attached || dt <= 0f)
        {
            return;
        }

        _moving = input != 0f;
        Quaternion facing = Quaternion.LookRotation(Rail.Forward);
        if (_phase == Phase.Align)
        {
            _progress = Mathf.Min(1f, _progress + dt / 0.48f);
            float t = Mathf.SmoothStep(0f, 1f, _progress);
            _body.rotation = Quaternion.Slerp(_facing, facing, t);
            Weight = _fromDeck ? 0f : t;
            bool reached = MoveTo(Vector3.Lerp(_origin, _fromDeck ? Rail.Deck : OnRail, t));
            if (_progress >= 1f)
            {
                if (!reached)
                {
                    Release();
                    return;
                }
                _phase = _fromDeck ? Phase.CrossLip : Phase.Travel;
            }
            return;
        }

        _body.rotation = facing;
        if (_phase == Phase.Travel)
        {
            float next = Mathf.Clamp(Height + input * speed * dt, 0f, UpperStop);
            if (MoveTo(Rail.Bottom + Vector3.up * next))
            {
                Height = next;
                if (input > 0f && Height >= UpperStop)
                {
                    _fromDeck = false;
                    _phase = Phase.CrossLip;
                }
                else if (input < 0f && Height <= 0f)
                {
                    _phase = Phase.StepOff;
                    _progress = 0f;
                }
            }
            return;
        }

        if (_phase == Phase.StepOff)
        {
            _progress = Mathf.Min(1f, _progress + dt / 0.32f);
            Weight = 1f - Mathf.SmoothStep(0f, 1f, _progress);
            MoveTo(Rail.Bottom - Rail.Forward * (0.38f * (1f - Weight)));
            if (_progress >= 1f)
            {
                Release();
            }
            return;
        }

        // AI: Raise the whole capsule clear of the deck before crossing its edge. Reverse for descent.
        Lip = Mathf.MoveTowards(Lip, _fromDeck ? 0f : 1f, dt / 1.22f);
        float rise = Mathf.SmoothStep(0f, 1f, Lip / 0.53f);
        float across = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.53f, 1f, Lip));
        Weight = 1f - across;
        Vector3 crest = Rail.Top + Vector3.up * 0.065f;
        Vector3 point = Vector3.Lerp(Vector3.Lerp(OnRail, crest, rise), Rail.Deck, across);
        if (!MoveTo(point))
        {
            // AI: Retreat along the same arc if the landing is obstructed.
            _fromDeck = !_fromDeck;
            return;
        }
        if (Lip <= 0f)
        {
            _phase = Phase.Travel;
        }
        else if (Lip >= 1f)
        {
            ExitedAbove = true;
            Release();
        }
    }
}
