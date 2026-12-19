using UnityEngine;

public class OilLampFlicker : MonoBehaviour
{
    public Light oilLampLight;
    public float minIntensity = 0.8f;
    public float maxIntensity = 1.2f;
    public float flickerSpeed = 0.1f;
    public float secondaryFlickerSpeed = 0.3f;

    private LampUpdateSchedule _schedule;

    private void Update()
    {
        if (!oilLampLight || !_schedule.Tick(oilLampLight, out _))
        {
            return;
        }
        float primary = Mathf.PerlinNoise(Time.time * flickerSpeed, 0);
        float secondary = Mathf.PerlinNoise(Time.time * secondaryFlickerSpeed, 1);
        oilLampLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, (primary + secondary * 0.5f) / 1.5f);
    }
}
