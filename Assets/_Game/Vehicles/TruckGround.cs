using UnityEngine;

internal sealed class TruckGround
{
    private readonly Rigidbody _body;
    private readonly Vector3[] _axles = new Vector3[4];
    private readonly float[] _radii = new float[4];
    private readonly RaycastHit[] _hits = new RaycastHit[12];
    private readonly float[] _lift = new float[4];
    private readonly int _mask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Water", "Player", "ZoneBoxLayer", "FriendlyNPC", "EnemyNPC");
    private readonly float _travel;
    private readonly Vector2?[] _lastTrack = new Vector2?[4];

    public TruckGround(Rigidbody body, float travel)
    {
        _body = body;
        _travel = travel;
        Transform model = body.transform.Find("Rectangle Body/ZIL model");
        AddWheel(0, model.Find("Truck_Wheel_FL"), 0f);
        AddWheel(1, model.Find("Truck_Wheel_FR"), 0f);
        if (_axles[0].x > _axles[1].x)
        {
            (_axles[0], _axles[1]) = (_axles[1], _axles[0]);
            (_radii[0], _radii[1]) = (_radii[1], _radii[0]);
        }
        AddWheel(2, model.Find("Truck_Wheel_AR"), -.25f);
        AddWheel(3, model.Find("Truck_Wheel_AR"), .25f);
    }

    private void AddWheel(int index, Transform wheel, float lateral)
    {
        Bounds bounds = wheel.GetComponent<MeshFilter>().sharedMesh.bounds;
        Vector3 center = bounds.center + Vector3.right * (lateral * bounds.size.x);
        _axles[index] = Quaternion.Inverse(_body.rotation) * (wheel.TransformPoint(center) - _body.position);
        _radii[index] = wheel.TransformVector(Vector3.up * bounds.extents.y).magnitude;
    }

    // AI: A rounded tire starts climbing when its leading edge meets the curb.
    public bool Sample(bool spawning, out float lift, out Quaternion rotation, out bool paved)
    {
        rotation = _body.rotation;
        float rise = spawning ? 3f : Mathf.Max(_travel, _radii[0] + .15f);
        float drop = spawning ? 8f : _travel;
        int count = 0;
        int road = 0;
        float sum = 0f;
        for (int i = 0; i < 4; i++)
        {
            Vector3 origin = _body.position + rotation * _axles[i] + Vector3.up * rise;
            int hits = Physics.SphereCastNonAlloc(origin, _radii[i], Vector3.down, _hits,
                rise + drop, _mask, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            RaycastHit contact = default;
            for (int j = 0; j < hits; j++)
            {
                var hit = _hits[j];
                if (hit.rigidbody == _body || hit.normal.y < .52f || hit.distance <= 0f || hit.distance >= nearest)
                {
                    continue;
                }
                nearest = hit.distance;
                contact = hit;
            }
            _lift[i] = 0f;
            Collider support = contact.collider;
            UpdateTrack(i, contact, spawning);
            if (!support)
            {
                continue;
            }
            if (support.TryGetComponent(out SurfaceIdentifier surface)
                ? surface.surfaceType != SurfaceType.Dirt : support is not TerrainCollider)
            {
                road++;
            }
            count++;
            _lift[i] = rise - nearest;
            sum += _lift[i];
        }

        paved = road * 2 > count;
        lift = count > 0 ? sum / count : 0f;
        if (count < 2)
        {
            return false;
        }

        // AI: Fit pitch and roll to the two axles instead of a single terrain triangle.
        Vector3 front = Point(0) + Point(1);
        Vector3 rear = Point(2) + Point(3);
        Vector3 across = Point(1) - Point(0) + Point(3) - Point(2);
        Vector3 normal = Vector3.Cross(front - rear, across).normalized;
        if (normal.y < .6f)
        {
            return false;
        }
        Vector3 heading = Vector3.ProjectOnPlane(rotation * Vector3.forward, Vector3.up);
        rotation = Quaternion.LookRotation(heading - Vector3.up * (Vector3.Dot(heading, normal) / normal.y), normal);
        float correction = 0f;
        for (int i = 0; i < 4; i++)
        {
            correction += (rotation * _axles[i]).y - (_body.rotation * _axles[i]).y;
        }
        lift -= correction * .25f;
        return true;
    }

    private void UpdateTrack(int index, RaycastHit contact, bool spawning)
    {
        var weather = KeepDriving.WeatherController.Instance;
        if (spawning || !contact.collider || !weather || !weather.CanMarkSnow)
        {
            _lastTrack[index] = null;
            return;
        }

        Vector2 point = new(contact.point.x, contact.point.z);
        Vector2 delta = point - (_lastTrack[index] ?? point);
        if (_lastTrack[index].HasValue && delta.sqrMagnitude < .01f)
        {
            return;
        }

        _lastTrack[index] = point;
        if (delta.sqrMagnitude > 0f && delta.sqrMagnitude < 9f)
        {
            weather.MarkSnowTire(contact, delta.normalized, Mathf.Min(delta.magnitude, 1.5f));
        }
    }

    private Vector3 Point(int i)
    {
        return _body.rotation * _axles[i] + Vector3.up * (_lift[i] - _radii[i]);
    }
}
