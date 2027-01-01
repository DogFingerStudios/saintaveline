// AI: Share location identity, ambience, map settings and notification policy across zone volumes.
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
    [SerializeField, HideInInspector] private string _locationId = System.Guid.NewGuid().ToString("N");
    public string LocationId => _locationId;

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

    [Header("Local ambience")]
    [SerializeField] private AudioClip? _ambience;
    [SerializeField, Range(0f, 1f)] private float _ambienceVolume = .25f;

    public AudioClip? Ambience => _ambience;
    public float AmbienceVolume => _ambienceVolume;

    [Header("Discovery marker")]
    [SerializeField] private bool _showOnWorldMap;
    [SerializeField] private bool _showOnMinimap;
    [SerializeField] private Sprite? _markerIcon;
    [SerializeField, Tooltip("World metres from the first volume centre in ZoneRoot hierarchy order.")]
    private Vector3 _markerOffset;

    public bool ShowOnWorldMap => _showOnWorldMap;
    public bool ShowOnMinimap => _showOnMinimap;
    public Sprite? MarkerIcon => _markerIcon;
    public Vector3 MarkerOffset => _markerOffset;
    public bool HasMarker => (_showOnWorldMap || _showOnMinimap) && _markerIcon;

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

#if UNITY_EDITOR
// AI: Copy the asset GUID into new or duplicated locations so builds need no editor API.
internal sealed class ZoneIdentityImporter : UnityEditor.AssetPostprocessor
{
    private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] previous)
    {
        foreach (string path in imported)
        {
            if (!path.EndsWith(".asset", System.StringComparison.OrdinalIgnoreCase) ||
                UnityEditor.AssetDatabase.GetMainAssetTypeAtPath(path) != typeof(ZoneData))
            {
                continue;
            }

            var zone = UnityEditor.AssetDatabase.LoadAssetAtPath<ZoneData>(path);
            string guid = UnityEditor.AssetDatabase.AssetPathToGUID(path);
            if (zone && zone.LocationId != guid)
            {
                var serialized = new UnityEditor.SerializedObject(zone);
                serialized.FindProperty("_locationId").stringValue = guid;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                UnityEditor.AssetDatabase.SaveAssetIfDirty(zone);
            }
        }
    }
}
#endif
