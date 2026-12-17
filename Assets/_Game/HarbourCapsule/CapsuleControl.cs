#nullable enable
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class CapsuleControl : MonoBehaviour, IInteractable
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

    private void Awake()
    {
        _closedPosition = transform.localPosition;
        _closedScale = transform.localScale;
    }

    public void Interact(GameEntity? interactor = null)
    {
        if (_lamp != null)
        {
            _lamp.enabled = !_lamp.enabled;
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
            _progress = Mathf.MoveTowards(_progress, target, Time.deltaTime * 1.8f);
            float fraction = Mathf.SmoothStep(0f, 1f, _progress);
            transform.localPosition = _closedPosition + fraction * _travel;
            transform.localScale = Vector3.Lerp(_closedScale, _openScale, fraction);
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
