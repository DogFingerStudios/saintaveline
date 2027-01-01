// AI: Describe a map icon and supply its current or cached world pose to map views.
using UnityEngine;

public class MapMarker : MonoBehaviour
{
    public enum MarkerCategory
    {
        Generic, Player, Mission, Vehicle, Family, Companion, Landmark, Business, Service, Hazard, Waypoint
    }

    public enum InitialVisibility { Default, Visible, Hidden }
    public enum LocationRule { Anywhere, OutdoorsOnly, IndoorsOnly }
    public enum TrackingMode { Dynamic, Static, EventDriven }

    [Header("Appearance")]
    [SerializeField] private Sprite _minimapIcon;
    [SerializeField] private Color _color = Color.white;
    [SerializeField, Min(1)] private float _size = 16f;
    [SerializeField] private bool _showOrientation;
    [SerializeField] private float _rotationOffset;
    [SerializeField] private bool _scaleWithZoom;
    [Tooltip("Higher values draw on top.")]
    [SerializeField] private int _priority;
    [Header("Pulse")]
    [SerializeField] private Color _pulseColor = Color.white;
    [Tooltip("Radians per second. Zero disables pulsing.")]
    [SerializeField, Min(0)] private float _pulseSpeed;
    [Header("Visibility")]
    [SerializeField] private bool _showOnMinimap = true;
    [SerializeField, Min(0)] private float _minimumDistance;
    [Tooltip("Metres from the player. Zero means unlimited.")]
    [SerializeField, Min(0)] private float _maximumDistance;
    [SerializeField] private bool _clampToEdge;
    [Tooltip("Indoor rules use overhead cover at the player, independently of map panning.")]
    [SerializeField] private LocationRule _playerLocation;
    [Header("Gameplay")]
    [SerializeField] private InitialVisibility _initialVisibility;
    [SerializeField] private Sprite _alertIcon;
    [SerializeField] private Color _alertColor = new Color32(224, 95, 72, 255);
    [Header("World Map")]
    [SerializeField] private bool _showOnWorldMap = true;
    [Tooltip("Leave empty to use the minimap icon.")]
    [SerializeField] private Sprite _worldMapIcon;
    [SerializeField] private MarkerCategory _category;
    [SerializeField] private string _displayName;
    [SerializeField, TextArea] private string _description;
    [SerializeField] private bool _showLabel;
    [Header("Tracking")]
    [SerializeField] private TrackingMode _tracking;
    [SerializeField] private Transform _target;
    [SerializeField] private Vector3 _localOffset;

    [Tooltip("Sample distant dynamic icons less often. Leave off for precise tracking.")]
    [SerializeField] private bool _throttleDistant;
    [Tooltip("Keep this place individually selectable even on the overview.")]
    [SerializeField] private bool _neverCluster;

    private double _nextSample;
    internal virtual bool CanCluster => !_neverCluster && !IsAlert &&
        Category is MarkerCategory.Landmark or MarkerCategory.Service or MarkerCategory.Business;

    internal Pose DisplayPose(Vector3 player, double now)
    {
        if (!_throttleDistant || _tracking != TrackingMode.Dynamic)
        {
            return WorldPose;
        }

        Vector3 delta = _cachedPose.position - player;
        if (now >= _nextSample || delta.x * delta.x + delta.z * delta.z <= 10000f)
        {
            _cachedPose = ReadPose();
            delta = _cachedPose.position - player;
            _nextSample = now + SampleInterval(delta.x * delta.x + delta.z * delta.z);
        }
        return _cachedPose;
    }

    internal static double SampleInterval(float squaredDistance) =>
        squaredDistance <= 10000f ? 0 : squaredDistance <= 90000f ? .1 : .25;

    private double _expiresAt = double.PositiveInfinity;
    private bool _visible = true;
    private bool _alert;
    internal MapDiscovery Discovery { private get; set; }
    private Pose _cachedPose;
    private string _fallbackName;
    public bool ShowOnWorldMap => _showOnWorldMap;
    public Sprite WorldMapIcon => ResolveIcon(_worldMapIcon ? _worldMapIcon : _minimapIcon);
    private Sprite ResolveIcon(Sprite normal) => _alertIcon && IsAlert ? _alertIcon : normal;
    protected virtual bool IsAlert => _alert;
    protected virtual MarkerCategory DefaultCategory => MarkerCategory.Generic;

    protected virtual bool HiddenByDefault => false;

    protected virtual void Reset()
    {
        _category = DefaultCategory;
    }

    protected virtual void Awake()
    {
        Visible = _initialVisibility switch
        {
            InitialVisibility.Hidden => false,
            InitialVisibility.Visible => true,
            _ => !HiddenByDefault
        };
    }

    public virtual bool ShowDistance => false;

    protected void ConfigurePoint(MarkerCategory category, int priority, float size, Color color)
    {
        _category = category;
        _priority = priority;
        _size = size;
        _color = color;
        _tracking = TrackingMode.Static;
        _clampToEdge = true;
        _showLabel = true;
    }

    protected void ConfigureViews(bool minimap, bool worldMap, bool clampToEdge)
    {
        _showOnMinimap = minimap;
        _showOnWorldMap = worldMap;
        _clampToEdge = clampToEdge;
    }

    protected void SetIcon(Sprite icon)
    {
        _minimapIcon = icon;
    }

    public void SetAlert(bool active)
    {
        _alert = active;
    }

    public void SetVisible(bool visible)
    {
        Visible = visible;
    }

    public void ShowForSeconds(float seconds)
    {
        Visible = seconds > 0;
        _expiresAt = Time.timeAsDouble + seconds;
    }

    internal bool AllowsLocation(Vector3 player)
    {
        return _playerLocation == LocationRule.Anywhere ||
            MapMarkerRegistry.UnderCover(player) == (_playerLocation == LocationRule.IndoorsOnly);
    }

    public MarkerCategory Category => _category;
    public bool ShowLabel => _showLabel;
    public string DisplayName => string.IsNullOrWhiteSpace(_displayName) ? (_fallbackName ??= name) : _displayName;
    public string Description => _description;

    public void SetDetails(string title, string description)
    {
        _displayName = title;
        _description = description;
    }

    public bool Visible
    {
        get => _visible && (double.IsPositiveInfinity(_expiresAt) || Time.timeAsDouble < _expiresAt);
        set
        {
            _visible = value;
            _expiresAt = double.PositiveInfinity;
        }
    }
    public virtual bool IsVisible => Visible && (!Discovery || Discovery.IsDiscovered);
    public Sprite MinimapIcon => ResolveIcon(_minimapIcon);
    public bool ShowOnMinimap => _showOnMinimap;
    public bool ClampToEdge => _clampToEdge;
    public int Priority => _priority;
    public float RotationOffset => _rotationOffset;
    public bool ShowOrientation => _showOrientation;
    public Pose WorldPose => _tracking == TrackingMode.Dynamic ? ReadPose() : _cachedPose;

    protected virtual void OnEnable()
    {
        Discovery = GetComponent<MapDiscovery>();
        RefreshPose();
        MapMarkerRegistry.Register(this);
    }

    protected virtual void OnDisable()
    {
        MapMarkerRegistry.Unregister(this);
    }

    internal Pose ReadPose()
    {
        Transform source = _target ? _target : transform;
        return new Pose(source.TransformPoint(_localOffset), source.rotation);
    }

    public void RefreshPose()
    {
        _cachedPose = ReadPose();
        _nextSample = 0;
    }

    public void SetEventPose(Pose pose)
    {
        if (_tracking == TrackingMode.EventDriven)
        {
            _cachedPose = pose;
        }
    }

    public bool InRange(float distanceSquared)
    {
        return distanceSquared >= _minimumDistance * _minimumDistance &&
            (_maximumDistance <= 0f || distanceSquared <= _maximumDistance * _maximumDistance);
    }

    public float SizeAt(float zoom) => _scaleWithZoom ? _size * zoom : _size;

    public Color ColorAt(float time)
    {
        Color tint = IsAlert ? _alertColor : _color;
        return _pulseSpeed <= 0f ? tint :
            Color.Lerp(tint, _pulseColor, .5f + .5f * Mathf.Sin(time * _pulseSpeed));
    }
}
