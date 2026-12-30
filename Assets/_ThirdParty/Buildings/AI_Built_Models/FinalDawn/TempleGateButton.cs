// AI: Operate the temple gate and restore both its height and push button without running the motor.
using SaintAveline.Persistence;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class TempleGateButton : WorldSwitch, IInteractable
{
    [SerializeField] private Rigidbody _gate = null;
    [SerializeField] private Transform _plunger = null;
    [SerializeField, Min(1f)] private float _lift = 5.2f;
    [SerializeField, Min(0.1f)] private float _speed = 1.6f;

    private readonly Collider[] _hits = new Collider[16];
    private Vector3 _closed;
    private Vector3 _rest;
    private float _height;
    private bool _raising;

    public string HoverText => _raising ? "Press [Q] to lower gate" : "Press [Q] to raise gate";
    public List<InteractionData> Interactions { get; } = new();

    private bool _initialized;

    private void Awake() => Initialize();

    private void Initialize()
    {
        if (_initialized)
        {
            return;
        }
        _initialized = true;
        _closed = _gate.transform.localPosition;
        _rest = _plunger.localPosition;
        enabled = false;
    }

    protected override bool IsOn => _raising;

    protected override void RestoreSwitch(bool on)
    {
        Initialize();
        SetDirection(on);
        _height = on ? _lift : 0f;
        _gate.transform.localPosition = _closed + Vector3.up * _height;
        _gate.position = _gate.transform.position;
        enabled = false;
    }

    public void OnFocus()
    {
    }

    public void OnDefocus()
    {
    }

    public void Interact(GameEntity interactor = null)
    {
        SetDirection(!_raising);
    }

    private void SetDirection(bool raising)
    {
        _raising = raising;
        _plunger.localPosition = _rest + (raising ? Vector3.back * 0.025f : Vector3.zero);
        enabled = true;
    }

    private bool PassageOccupied()
    {
        // AI: Check the whole lane above the sill, clear of the fixed guide posts.
        Transform frame = _gate.transform.parent;
        int count = Physics.OverlapBoxNonAlloc(frame.TransformPoint(_closed + Vector3.up * (_lift * 0.5f + 0.18f)),
            new Vector3(3.72f, _lift * 0.5f, 0.72f), _hits, frame.rotation, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (_hits[i].attachedRigidbody != _gate)
            {
                return true;
            }
        }
        return false;
    }

    private void FixedUpdate()
    {
        if (!_raising && PassageOccupied())
        {
            SetDirection(true);
        }

        float target = _raising ? _lift : 0f;
        _height = Mathf.MoveTowards(_height, target, _speed * Time.fixedDeltaTime);
        _gate.MovePosition(_gate.transform.parent.TransformPoint(_closed + Vector3.up * _height));
        if (_height == target)
        {
            enabled = false;
        }
    }
}
