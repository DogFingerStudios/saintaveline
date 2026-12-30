// AI: Manage ladder access, climbing speeds and shared traversal for a leader and follower.
using System.Collections.Generic;
using SaintAveline.Persistence;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class Ladder : MonoBehaviour, IInteractable, ITraversalTarget
{
    [SerializeField] private string _traversalId;
    public string TraversalId => _traversalId;

    public bool TryCapture(FPSMovement movement, TraversalSnapshot state)
    {
        if (movement.Climber?.Rail != this)
        {
            return false;
        }
        state.Height = movement.Climber.Height;
        state.StartedAbove = movement.Climber.StartedAbove;
        state.LookYaw = movement.LookYaw;
        return true;
    }

    public bool TryResume(FPSMovement movement, TraversalSnapshot state) => movement.ResumeClimb(this, state);

    [SerializeField] private Transform _bottom;
    [SerializeField] private Transform _top;
    [SerializeField] private Transform _deck;
    [SerializeField, Min(0.1f)] private float _spacing = 0.3f;
    [SerializeField, Min(0f)] private float _reach = 0.43f;
    [SerializeField, Min(0.1f)] private float _speed = 0.9f;
    [SerializeField, Min(0.1f)] private float _fastSpeed = 1.8f;
#if UNITY_EDITOR
    [SerializeField, Min(0.1f)] private float _debugSpeed = 30f;
#endif

    private static readonly List<Ladder> _active = new();
    private bool _descending;
    private LadderClimber _leader;
    private LadderClimber _follower;

    internal bool Reserve(LadderClimber climber, LadderClimber leader, bool fromDeck)
    {
        if (_leader == null)
        {
            _leader = climber;
            return true;
        }

        // AI: Only a follower entering behind its own target can share the rail.
        if (_follower != null || _leader != leader || leader.StartedAbove != fromDeck ||
            leader.ClearanceFromEntry < LadderClimber.FollowGap + Spacing)
        {
            return false;
        }
        _follower = climber;
        return true;
    }

    internal void Release(LadderClimber climber)
    {
        if (_leader == climber)
        {
            _leader = _follower;
            _follower = null;
        }
        else if (_follower == climber)
        {
            _follower = null;
        }
    }

    public Vector3 Bottom => _bottom.position;
    public Vector3 Top => _top.position;
    public Vector3 Deck => _deck.position;
    public Vector3 Forward => _bottom.forward;
    public float Height => Top.y - Bottom.y;
    public float Spacing => _spacing;
    public float Reach => _reach;
    public Vector3 InteractionPoint => _descending ? Top : Bottom + Vector3.up * Mathf.Min(1.35f, Height);
    public string HoverText => _descending ? "[Q] Climb down" : "[Q] Climb up";
    public List<InteractionData> Interactions { get; } = new();

    public float Speed(bool fast, bool debug)
    {
#if UNITY_EDITOR
        if (fast && debug)
        {
            return _debugSpeed;
        }
#endif
        return fast ? _fastSpeed : _speed;
    }

    private void OnEnable()
    {
        if (_bottom && _top && _deck && Height > 1.5f)
        {
            _active.Add(this);
            TraversalTargets.Register(this);
        }
    }

    private void OnDisable()
    {
        _follower?.Release();
        _leader?.Release();
        _active.Remove(this);
        TraversalTargets.Unregister(this);
    }

    // AI: The upper interaction must work from the safe side of the lip without looking straight down.
    public bool CanMount(Vector3 feet, out bool above)
    {
        above = Mathf.Abs(feet.y - Deck.y) < 0.4f;
        Vector3 delta = feet - (above ? Deck : Bottom);
        float depth = Vector3.Dot(delta, Forward);
        float side = Vector3.Dot(delta, _bottom.right);
        return Mathf.Abs(delta.y) < 0.4f && Mathf.Abs(side) < 0.72f &&
            (above ? depth >= -0.58f && depth <= 1.15f : depth >= -1.25f && depth <= 0.32f);
    }

    public static Ladder Nearby(Vector3 feet)
    {
        foreach (var ladder in _active)
        {
            if (ladder._leader == null && ladder.CanMount(feet, out bool above))
            {
                ladder._descending = above;
                return ladder;
            }
        }
        return null;
    }

    public void Interact(GameEntity interactor = null)
    {
        if (interactor && interactor.TryGetComponent<FPSMovement>(out var movement))
        {
            movement.Mount(this);
        }
    }

    public void OnFocus()
    {
    }

    public void OnDefocus()
    {
    }
}
