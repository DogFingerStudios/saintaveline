// AI: Gate a placed marker behind a persistent discovery without changing its gameplay visibility.
using SaintAveline.Persistence;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent, RequireComponent(typeof(MapMarker))]
public sealed class MapDiscovery : WorldSwitch, IWorldSessionObject
{
    [SerializeField, Min(0f), Tooltip("Horizontal distance in metres. Zero disables proximity discovery.")]
    private float _radius = 25f;
    [SerializeField, Tooltip("Entering any of these dialogue nodes reveals this marker.")]
    private DialogNodeSO[] _revealOnDialogue = System.Array.Empty<DialogNodeSO>();
    [SerializeField] private UnityEvent _onDiscovered = new();

    private MapMarker _marker;
    public float Radius => _radius;
    public UnityEvent OnDiscovered => _onDiscovered;
    public bool IsDiscovered { get; private set; }
    protected override bool IsOn => IsDiscovered;

    void IWorldSessionObject.BeginSession(PlayerEntity player)
    {
        IsDiscovered = false;
        _marker = GetComponent<MapMarker>();
        _marker.Discovery = this;
        player.Discoveries.Register(this, _radius, _revealOnDialogue);
    }

    // AI: Loading an existing discovery must not replay notifications or scripted rewards.
    protected override void RestoreSwitch(bool on)
    {
        IsDiscovered = on;
    }

    public void Discover()
    {
        if (IsDiscovered)
        {
            return;
        }
        IsDiscovered = true;
        _onDiscovered.Invoke();
    }

    internal void CheckProximity(Vector3 player)
    {
        if (!IsDiscovered && isActiveAndEnabled && _marker && _marker.isActiveAndEnabled &&
            WithinRadius(player, _marker.WorldPose.position, _radius))
        {
            Discover();
        }
    }

    internal static bool WithinRadius(Vector3 player, Vector3 target, float radius)
    {
        float x = player.x - target.x;
        float z = player.z - target.z;
        return radius > 0f && x * x + z * z <= radius * radius;
    }
}
