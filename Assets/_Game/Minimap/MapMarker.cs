// AI: Describe a map icon and supply its current or cached world pose to map views.
using UnityEngine;

public class MapMarker : MonoBehaviour
{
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
    [Header("Tracking")]
    [SerializeField] private TrackingMode _tracking;
    [SerializeField] private Transform _target;
    [SerializeField] private Vector3 _localOffset;

    private Pose _cachedPose;
    public bool Visible { get; set; } = true;
    public virtual bool IsVisible => Visible;
    public Sprite MinimapIcon => _minimapIcon;
    public bool ShowOnMinimap => _showOnMinimap;
    public bool ClampToEdge => _clampToEdge;
    public int Priority => _priority;
    public float RotationOffset => _rotationOffset;
    public bool ShowOrientation => _showOrientation;
    public Pose WorldPose => _tracking == TrackingMode.Dynamic ? ReadPose() : _cachedPose;

    protected virtual void OnEnable()
    {
        RefreshPose();
        MapMarkerRegistry.Register(this);
    }

    protected virtual void OnDisable()
    {
        MapMarkerRegistry.Unregister(this);
    }

    private Pose ReadPose()
    {
        Transform source = _target ? _target : transform;
        return new Pose(source.TransformPoint(_localOffset), source.rotation);
    }

    public void RefreshPose()
    {
        _cachedPose = ReadPose();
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

    public Color ColorAt(float time) => _pulseSpeed <= 0f ? _color :
        Color.Lerp(_color, _pulseColor, .5f + .5f * Mathf.Sin(time * _pulseSpeed));
}
