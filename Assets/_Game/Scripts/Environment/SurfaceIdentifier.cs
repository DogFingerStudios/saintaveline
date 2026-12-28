// AI: Identify ground materials for vehicles and footsteps. Preserve the original serialized material indices.
using UnityEngine;

public enum SurfaceType
{
    Concrete, Wood, Dirt, Grass, Sand, Gravel, Metal, ShallowWater
}

public class SurfaceIdentifier : MonoBehaviour
{
    public SurfaceType surfaceType;

    public static SurfaceType Resolve(in RaycastHit hit)
    {
        var marker = hit.collider.GetComponentInParent<SurfaceIdentifier>();
        if (marker)
        {
            return marker.surfaceType;
        }
        if (hit.collider.gameObject.layer == 4)
        {
            return SurfaceType.ShallowWater;
        }
        if (!hit.collider.TryGetComponent<Terrain>(out var terrain))
        {
            return SurfaceType.Concrete;
        }

        var data = terrain.terrainData;
        var layers = data.terrainLayers;
        if (layers.Length == 0)
        {
            return SurfaceType.Dirt;
        }
        var local = hit.point - terrain.transform.position;
        int x = Mathf.Clamp((int)(local.x / data.size.x * data.alphamapWidth), 0, data.alphamapWidth - 1);
        int z = Mathf.Clamp((int)(local.z / data.size.z * data.alphamapHeight), 0, data.alphamapHeight - 1);
        var weights = data.GetAlphamaps(x, z, 1, 1);
        int dominant = 0;
        for (int i = 1; i < layers.Length; i++)
        {
            if (weights[0, 0, i] > weights[0, 0, dominant])
            {
                dominant = i;
            }
        }
        return layers[dominant] ? TerrainSurface(layers[dominant].name) : SurfaceType.Dirt;
    }

    public static SurfaceType TerrainSurface(string layer)
    {
        string name = layer.ToLowerInvariant();
        return name switch
        {
            _ when name.Contains("grass") || name.Contains("heather") => SurfaceType.Grass,
            _ when name.Contains("tidal_pool") => SurfaceType.ShallowWater,
            _ when name.Contains("sand") => SurfaceType.Sand,
            _ when name.Contains("gravel") || name.Contains("pebble") || name.Contains("rock") => SurfaceType.Gravel,
            _ when name.Contains("pavement") || name.Contains("concrete") => SurfaceType.Concrete,
            _ => SurfaceType.Dirt
        };
    }
}
