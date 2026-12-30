// AI: Store capsule sliding controls and lamp intent independently of distance-based light culling.
#nullable enable
using SaintAveline.Persistence;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class CapsuleControl : WorldSwitch, IInteractable
{
    [SerializeField] private string _label = "";
    [SerializeField] private Vector3 _travel;
    [SerializeField] private Vector3 _openScale = Vector3.one;
    [SerializeField] private Light? _lamp;
    private Vector3 _closedPosition;
    private Vector3 _closedScale;
    private float _progress;
    private bool _open;
    private Coroutine? _motion;

    public string HoverText => $"[Q] {_label}";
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
        _open = _lamp && _lamp.enabled;
        _closedPosition = transform.localPosition;
        _closedScale = transform.localScale;
    }

    protected override bool IsOn => _initialized ? _open : _lamp && _lamp.enabled;

    protected override void RestoreSwitch(bool on)
    {
        Initialize();
        _open = on;
        if (_lamp)
        {
            _lamp!.enabled = on;
            return;
        }
        StopAllCoroutines();
        _motion = null;
        SetProgress(on ? 1f : 0f);
    }

    private void SetProgress(float progress)
    {
        _progress = progress;
        float fraction = Mathf.SmoothStep(0f, 1f, progress);
        transform.localPosition = _closedPosition + fraction * _travel;
        transform.localScale = Vector3.Lerp(_closedScale, _openScale, fraction);
    }

    public void Interact(GameEntity? interactor = null)
    {
        if (_lamp != null)
        {
            RestoreSwitch(!_open);
            return;
        }

        _open = !_open;
        if (_motion != null)
        {
            StopCoroutine(_motion);
        }
        _motion = StartCoroutine(Slide(_open ? 1f : 0f));
    }

    private IEnumerator Slide(float target)
    {
        while (_progress != target)
        {
            SetProgress(Mathf.MoveTowards(_progress, target, Time.deltaTime * 1.8f));
            yield return null;
        }
        _motion = null;
    }

    public void OnFocus()
    {
    }

    public void OnDefocus()
    {
    }
}
