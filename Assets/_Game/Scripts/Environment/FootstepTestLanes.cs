// AI: Build eight labeled contact surfaces on the wildlife range using the floor material and existing surface tags.
using UnityEngine;

[RequireComponent(typeof(Renderer))]
public sealed class FootstepTestLanes : MonoBehaviour
{
    private readonly SurfaceType[] _surfaces =
    {
        SurfaceType.Grass, SurfaceType.Sand, SurfaceType.Dirt, SurfaceType.Concrete,
        SurfaceType.Gravel, SurfaceType.Wood, SurfaceType.Metal, SurfaceType.ShallowWater
    };
    private readonly Color[] _colors =
    {
        new Color(0.28f, 0.43f, 0.19f), new Color(0.78f, 0.67f, 0.44f),
        new Color(0.43f, 0.29f, 0.19f), new Color(0.57f, 0.56f, 0.53f),
        new Color(0.34f, 0.32f, 0.29f), new Color(0.61f, 0.39f, 0.2f),
        new Color(0.35f, 0.41f, 0.46f), new Color(0.21f, 0.45f, 0.52f)
    };
    private Transform[] _lanes;

    private void Start()
    {
        var floor = GetComponent<Renderer>();
        var properties = new MaterialPropertyBlock();
        _lanes = new Transform[_surfaces.Length];
        for (int i = 0; i < _surfaces.Length; i++)
        {
            var lane = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lane.name = _surfaces[i].ToString();
            lane.transform.position = floor.bounds.center + new Vector3((i - 3.5f) * 1.8f, -0.007f, -10);
            lane.transform.localScale = new Vector3(1.79f, 0.02f, 13);
            lane.transform.SetParent(transform, true);
            lane.AddComponent<SurfaceIdentifier>().surfaceType = _surfaces[i];
            var renderer = lane.GetComponent<Renderer>();
            renderer.sharedMaterial = floor.sharedMaterial;
            properties.SetColor("_BaseColor", _colors[i]);
            properties.SetColor("_Color", _colors[i]);
            renderer.SetPropertyBlock(properties);
            _lanes[i] = lane.transform;
        }
    }

    private void OnGUI()
    {
        var camera = Camera.main;
        if (!camera || _lanes == null || Event.current.type != EventType.Repaint)
        {
            return;
        }
        foreach (var lane in _lanes)
        {
            var point = camera.WorldToScreenPoint(lane.position + Vector3.back * 6 + Vector3.up * 0.15f);
            if (point.z > 0 && point.z < 10)
            {
                GUI.Box(new Rect(point.x - 49, Screen.height - point.y - 11, 98, 22), lane.name);
            }
        }
    }
}
