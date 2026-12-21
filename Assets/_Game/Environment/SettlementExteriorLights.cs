using UnityEngine;

// AI: These lights belong to the exterior even when their detailed fixtures are hidden.
[DisallowMultipleComponent]
public sealed class SettlementExteriorLights : MonoBehaviour
{
    [SerializeField] private Light[] _lights = System.Array.Empty<Light>();
    private LightShadows[] _nearShadows;

    public bool Contains(Light source)
    {
        return System.Array.IndexOf(_lights, source) >= 0;
    }

    public void SetDistant(bool distant)
    {
        if (_nearShadows == null)
        {
            _nearShadows = new LightShadows[_lights.Length];
        }
        for (int i = 0; i < _lights.Length; i++)
        {
            var source = _lights[i];
            if (!source)
            {
                continue;
            }
            if (distant)
            {
                _nearShadows[i] = source.shadows;
                source.shadows = LightShadows.None;
            }
            else
            {
                source.shadows = _nearShadows[i];
            }
        }
    }
}
