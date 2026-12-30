// AI: Restore the manual lamp setting separately from visibility, switch audio and transient flicker.
#nullable enable

using SaintAveline.Persistence;
using System.Collections;
using UnityEngine;

public class LampEntity : ItemEntity, IWorldObject
{
    [SerializeField, HideInInspector] private string _worldId = "";
    private bool _on;
    public string WorldId => _worldId;
    public WorldValue ReadValue() => WorldValue.Toggle(_on);

    public void ApplyValue(WorldValue value)
    {
        _on = value.IsOn;
        if (_on && isActiveAndEnabled)
        {
            EnableLightFlicker();
        }
        else
        {
            DisableLightFlicker();
        }
    }

    private void OnEnable()
    {
        if (_on)
        {
            EnableLightFlicker();
        }
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    public Light Light = null!;

    public override string HoverText
    {
        get { return "Press [Q] to toggle lamp"; }
    }

    public AudioClip lampSwitchSound = null!;

    [Header("Flickering Settings")]
    public float minTurnOnDelay = 0f;
    public float maxTurnOnDelay = 2f;
    public float minIntensity = 0.8f;
    public float maxIntensity = 1.2f;
    public float lightChangeSpeed = 0.5f;
    private float _targetIntensity;
    public float minFlickerTime = 0.1f;
    public float maxFlickerTime = 1f;

    protected override void Awake()
    {
        base.Awake();
        Light.enabled = false;
    }

    public override void Interact(GameEntity? interactor = null)
    {
        if (Light == null)
        {
            Debug.Log("No Light component found on LampEntity, should probably have one.");
            return;
        }

        ApplyValue(WorldValue.Toggle(!_on));

        AudioSource audioSource = GetComponent<AudioSource>();
        if (lampSwitchSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(lampSwitchSound);
        }
    }

    public override void OnFocus()
    {
        // Debug.Log("Looking at lamp " + gameObject.name);
    }

    public override void OnDefocus()
    {
        // Debug.Log("Defocused from lamp " + gameObject.name);
    }

    #region Flickering

    private void EnableLightFlicker()
    {
        _schedule = default;
        Light.enabled = true;
        StartCoroutine(FlickerLight());
    }

    private void DisableLightFlicker()
    {
        Light.enabled = false;
        StopAllCoroutines();
    }

    private IEnumerator FlickerLight()
    {
        _targetIntensity = Random.Range(minIntensity, maxIntensity);
        yield return new WaitForSeconds(Random.Range(minFlickerTime, maxFlickerTime));
        StartCoroutine(FlickerLight());
    }

    private LampUpdateSchedule _schedule;

    protected override void Update()
    {
        if (Light && Light.enabled && _schedule.Tick(Light, out float elapsed))
        {
            Light.intensity = Mathf.Lerp(Light.intensity, _targetIntensity, lightChangeSpeed * elapsed);
        }
    }

    #endregion

}

// AI: Keep nearby flicker continuous and sample distant light changes less often without changing switch state.
public struct LampUpdateSchedule
{
    private static int _cameraFrame = -1;
    private static Vector3 _eye;
    private static bool _hasCamera;
    private float _nextCheck;
    private float _nextTick;
    private float _lastTick;
    private float _interval;

    public bool Tick(Light light, out float elapsed)
    {
        elapsed = Time.deltaTime;
        if (SettlementDetail.Mode < SettlementDetail.DetailMode.Optimized)
        {
            return true;
        }
        float now = Time.time;
        if (now < _nextTick || !light.isActiveAndEnabled)
        {
            return false;
        }
        if (now >= _nextCheck)
        {
            if (_cameraFrame != Time.frameCount)
            {
                var camera = Camera.main;
                _cameraFrame = Time.frameCount;
                _hasCamera = camera != null;
                if (camera)
                {
                    _eye = camera.transform.position;
                }
            }
            float distance = _hasCamera ? (light.transform.position - _eye).sqrMagnitude : 0f;
            _interval = distance <= 30f * 30f ? 0f : distance <= 90f * 90f ? 0.1f : 0.5f;
            _nextCheck = now + 0.25f;
        }
        if (_lastTick > 0f)
        {
            elapsed = Mathf.Min(now - _lastTick, Mathf.Max(Time.deltaTime, 0.5f));
        }
        _lastTick = now;
        _nextTick = now + _interval;
        return true;
    }
}
