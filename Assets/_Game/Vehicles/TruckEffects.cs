using UnityEngine;

internal sealed class TruckEffects
{
    sealed class WheelVisual
    {
        const float _MaxSteeringAngle = 35f;

        readonly Transform _wheel;
        readonly Quaternion _restRotation;
        readonly Vector3 _centerOffset;
        readonly Vector3 _axleCenter;
        readonly float _radius;
        readonly bool _steers;
        float _spinAngle;

        public WheelVisual(MeshFilter mesh, bool steerable)
        {
            _wheel = mesh.transform;
            _restRotation = _wheel.localRotation;
            Bounds bounds = mesh.sharedMesh.bounds;
            _centerOffset = Vector3.Scale(bounds.center, _wheel.localScale);
            _axleCenter = _wheel.localPosition + _restRotation * _centerOffset;
            _radius = Mathf.Max(.01f, _wheel.TransformVector(Vector3.up * bounds.extents.y).magnitude);
            _steers = steerable;
        }

        public void UpdatePose(float distance, float steering)
        {
            _spinAngle = (_spinAngle + distance / _radius * Mathf.Rad2Deg) % 360f;
            Quaternion steerRotation = Quaternion.AngleAxis(_steers ? steering * _MaxSteeringAngle : 0f, Vector3.up);
            Quaternion spinRotation = Quaternion.AngleAxis(_spinAngle, Vector3.right);
            // AI: Use the model's axle direction for both front wheels, including the mirrored one.
            _wheel.localRotation = steerRotation * spinRotation * _restRotation;
            _wheel.localPosition = _axleCenter - _wheel.localRotation * _centerOffset;
        }
    }
    static AudioClip CreateTyreSkidClip()
    {
        const int sampleRate = 22050;
        var samples = new float[sampleRate];
        var random = new System.Random(81);
        float fast = 0f, slow = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float noise = (float)random.NextDouble() * 2f - 1f;
            fast += (noise - fast) * .35f;
            slow += (noise - slow) * .045f;
            float edge = Mathf.Clamp01(Mathf.Min(i, samples.Length - 1 - i) / 80f);
            samples[i] = (fast - slow) * edge * .75f;
        }

        var clip = AudioClip.Create("Generated tyre scrub", samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }


    private readonly Transform _body;
    private readonly WheelVisual[] _wheels;
    private readonly AudioSource _skid;
    private readonly TrailRenderer[] _trails = new TrailRenderer[2];
    private readonly Material _rubber;
    private float _slip;
    public bool Skidding => _slip > 0f;

    public TruckEffects(Transform root, KeepDriving.CarAudio audio)
    {
        _body = root.Find("Rectangle Body");
        Transform model = _body.Find("ZIL model");
        _wheels = new WheelVisual[]
        {
            new(model.Find("Truck_Wheel_FL").GetComponent<MeshFilter>(), true),
            new(model.Find("Truck_Wheel_FR").GetComponent<MeshFilter>(), true),
            new(model.Find("Truck_Wheel_AR").GetComponent<MeshFilter>(), false)
        };

        _skid = root.gameObject.AddComponent<AudioSource>();
        _skid.playOnAwake = false;
        _skid.loop = true;
        _skid.outputAudioMixerGroup = audio.SfxGroup;
        _skid.clip = CreateTyreSkidClip();
        _skid.volume = 0f;
        _rubber = new Material(model.GetComponent<Renderer>().sharedMaterial.shader)
        {
            color = new Color(.12f, .12f, .12f)
        };
        for (int i = 0; i < _trails.Length; i++)
        {
            var mark = new GameObject("Tyre Skid " + i).AddComponent<TrailRenderer>();
            mark.emitting = false;
            mark.transform.SetParent(root, false);
            mark.time = 15f;
            mark.startWidth = mark.endWidth = .16f;
            mark.minVertexDistance = .12f;
            mark.sharedMaterial = _rubber;
            mark.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _trails[i] = mark;
        }
    }

    public void Step(float speed, float lateral, float steering, float acceleration, float yawRate, bool grounded, float dt)
    {
        foreach (var wheel in _wheels)
        {
            wheel.UpdatePose(grounded ? speed * dt : 0f, steering);
        }
        float pitch = grounded ? Mathf.Clamp(-acceleration * .35f, -4f, 4f) : 0f;
        float roll = grounded ? Mathf.Clamp(yawRate * Mathf.Abs(speed) * .009f, -6f, 6f) : 0f;
        _body.localRotation = Quaternion.Lerp(_body.localRotation, Quaternion.Euler(pitch, 0f, roll), 1f - Mathf.Exp(-7f * dt));

        float angle = Mathf.Atan2(lateral, Mathf.Abs(speed) + .1f);
        _slip = grounded && speed * speed + lateral * lateral > 25f && angle > 7f * Mathf.Deg2Rad
            ? Mathf.InverseLerp(1.25f, 9f, lateral) : 0f;
        for (int i = 0; i < _trails.Length; i++)
        {
            var mark = _trails[i];
            Vector3 start = _body.parent.TransformPoint(i == 0 ? -.8f : .8f, 0f, -1.65f);
            if (Skidding && Physics.Raycast(start, Vector3.down, out var hit, 1.1f * Mathf.Abs(_body.lossyScale.y),
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                mark.transform.position = hit.point + hit.normal * .025f;
                mark.emitting = true;
            }
            else
            {
                mark.emitting = false;
            }
        }
    }

    public void UpdateSound(bool active)
    {
        _skid.volume = Mathf.MoveTowards(_skid.volume, active ? _slip * .5f : 0f, Time.unscaledDeltaTime * 3f);
        if (_skid.volume > 0f && !_skid.isPlaying)
        {
            _skid.Play();
        }
        else if (_skid.volume == 0f && _skid.isPlaying)
        {
            _skid.Stop();
        }
    }

    public void Stop()
    {
        _slip = 0f;
        _skid.Stop();
        _skid.volume = 0f;
        _body.localRotation = Quaternion.identity;
        foreach (var trail in _trails)
        {
            trail.emitting = false;
        }
    }

    public void Dispose()
    {
        if (_skid)
        {
            Object.Destroy(_skid.clip);
        }
        Object.Destroy(_rubber);
    }
}
