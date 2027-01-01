// AI: Share location identity, notification policy and timing across zone volumes.
#nullable enable
using UnityEngine;

public enum ZoneNotificationMode
{
    DiscoveryAndRevisits,
    DiscoveryOnly,
    EveryEntry,
    Disabled
}

[CreateAssetMenu(fileName = "NewZone", menuName = "Game/Zone")]
public class ZoneData : ScriptableObject
{
    public string Name = null!;
    [TextArea] public string Description = null!;

    [Header("Location notifications")]
    [SerializeField] private ZoneNotificationMode _mode = ZoneNotificationMode.DiscoveryAndRevisits;
    [SerializeField, Min(0)] private float _entryDelay = .5f;
    [SerializeField, Min(0)] private float _discoveryDuration = 4f;
    [SerializeField, Min(0)] private float _revisitDuration = 2f;
    [SerializeField, Min(0), Tooltip("Seconds between announcements of this location. Set to zero for every return.")]
    private float _revisitCooldown = 60f;
    [SerializeField] private AudioClip? _discoverySound;

    public float EntryDelay => _entryDelay;
    public float RevisitCooldown => _revisitCooldown;
    public AudioClip? DiscoverySound => _discoverySound;

    internal float Duration(bool firstVisit, out bool showHeading)
    {
        showHeading = firstVisit && _mode is ZoneNotificationMode.DiscoveryAndRevisits or ZoneNotificationMode.DiscoveryOnly;
        return _mode switch
        {
            ZoneNotificationMode.Disabled => 0f,
            ZoneNotificationMode.DiscoveryOnly when !firstVisit => 0f,
            _ => showHeading ? _discoveryDuration : _revisitDuration
        };
    }
}
