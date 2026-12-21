using System.Collections.Generic;
using UnityEngine;

public sealed class OfficeLightSwitch : MonoBehaviour, IInteractable
{
    [System.Serializable]
    public struct Fixture
    {
        public Light Light;
        public Renderer Housing;
        public Material Lit;
        public Material Unlit;
    }

    [SerializeField] private Fixture[] _fixtures;
    [SerializeField] private Transform _rocker;
    private bool _on;

    public string HoverText => _on ? "Press [Q] to turn lights off" : "Press [Q] to turn lights on";
    public List<InteractionData> Interactions { get; } = new();

    public void OnFocus()
    {
    }

    public void OnDefocus()
    {
    }

    public void Interact(GameEntity interactor = null)
    {
        _on = !_on;
        _rocker.localRotation = Quaternion.Euler(_on ? -14f : 14f, 0f, 0f);
        foreach (var fixture in _fixtures)
        {
            // AI: SettlementDetail controls Light.enabled while the office is distant.
            fixture.Light.gameObject.SetActive(_on);
            fixture.Housing.sharedMaterial = _on ? fixture.Lit : fixture.Unlit;
        }
    }

#if UNITY_EDITOR
    public void Configure(Transform rocker, Fixture[] fixtures)
    {
        _rocker = rocker;
        _fixtures = fixtures;
    }
#endif
}
