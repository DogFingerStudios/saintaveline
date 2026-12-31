// AI: Project world XZ positions into the rotating baked HUD map and constrain edge markers.
using UnityEngine;

internal sealed class MinimapMarkerRenderer : MapMarkerRenderer
{
    private Vector2 _centre;
    private float _heading;
    private float _radius;
    private float _pixelsPerMetre;
    private float _zoom;

    public MinimapMarkerRenderer(RectTransform terrain) : base(terrain)
    {
    }

    public void Render(Vector3 player, float heading, float diameter, float span, float zoom)
    {
        _centre = new Vector2(player.x, player.z);
        _heading = heading;
        _radius = diameter * .5f;
        _pixelsPerMetre = diameter / span;
        _zoom = zoom;
        Draw(player);
    }

    protected override bool TryProject(MapMarker marker, out Vector2 position, out float rotation, out float size)
    {
        position = default;
        rotation = size = 0f;
        if (!marker.ShowOnMinimap || !marker.MinimapIcon)
        {
            return false;
        }

        Pose pose = marker.WorldPose;
        Vector2 delta = new Vector2(pose.position.x, pose.position.z) - _centre;
        if (!marker.InRange(delta.sqrMagnitude))
        {
            return false;
        }

        size = Mathf.Min(marker.SizeAt(_zoom), _radius);
        if (!Project(delta, _pixelsPerMetre, _radius, size, marker.ClampToEdge, out position))
        {
            return false;
        }

        // AI: The terrain already rotates with the map. Counter-rotate upright symbols.
        rotation = marker.RotationOffset - (marker.ShowOrientation ? pose.rotation.eulerAngles.y : _heading);
        return true;
    }

    internal static bool Project(Vector2 delta, float pixelsPerMetre, float radius, float size,
        bool clamp, out Vector2 position)
    {
        position = delta * pixelsPerMetre;
        if (clamp)
        {
            position = Vector2.ClampMagnitude(position, Mathf.Max(0f, radius - size * .5f));
            return true;
        }
        return position.sqrMagnitude <= radius * radius;
    }
}
