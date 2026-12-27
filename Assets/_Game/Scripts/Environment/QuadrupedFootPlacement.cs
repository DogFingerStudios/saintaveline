// AI: QuadrupedFootPlacement fits an animated quadruped to the ground without moving its navigation root.
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class QuadrupedFootPlacement : MonoBehaviour
{
    [SerializeField] private LayerMask _groundLayers = 9;
    [SerializeField, Min(0.01f)] private float _probeRange = 0.35f;
    [SerializeField, Min(0.001f)] private float _liftHeight = 0.065f;
    [SerializeField, Min(0)] private float _plantRadius = 0.12f;
    [SerializeField, Min(0)] private float _bodyTravel = 0.18f;
    [SerializeField, Min(0.01f)] private float _blendSeconds = 0.08f;
    [SerializeField, Range(0, 1)] private float _weight = 1;

    private PhysicsScene _physics;
    private Transform _body;
    private Leg[] _legs;
    private Vector3 _animatedBody;
    private float _offset;
    private bool _posed;

    private void OnEnable()
    {
        _physics = gameObject.scene.GetPhysicsScene();
        var bones = GetComponentsInChildren<Transform>(true);
        Transform Find(string suffix) => Array.Find(bones, bone => bone.name.EndsWith(suffix, StringComparison.Ordinal));
        _body = Find("_ROOTSHJnt");
        _legs = new[]
        {
            new Leg(Find("_l_FrontLeg_ToeSHJnt"), 1),
            new Leg(Find("_r_FrontLeg_ToeSHJnt"), 1),
            new Leg(Find("_l_HindLeg_ToeSHJnt"), -1),
            new Leg(Find("_r_HindLeg_ToeSHJnt"), -1)
        };
        if (!_body || _body == transform || !Array.TrueForAll(_legs, leg => leg.Valid(_body)))
        {
            Debug.LogWarning($"[Wildlife] {name} cannot place hooves. Check the skeleton root and four leg chains.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        // AI: Remove the previous correction before animation, even on frames culled by the Animator.
        Restore();
    }

    private void OnDisable()
    {
        Restore();
        _offset = 0;
    }

    private void Restore()
    {
        if (!_posed)
        {
            return;
        }
        _body.localPosition = _animatedBody;
        foreach (var leg in _legs)
        {
            leg.Restore();
        }
        _posed = false;
    }

    private void LateUpdate()
    {
        PlaceFeet(Time.deltaTime);
    }

    private void PlaceFeet(float deltaTime)
    {
        _animatedBody = _body.localPosition;
        float blend = 1 - Mathf.Exp(-deltaTime / _blendSeconds);
        float lowest = _bodyTravel;
        float support = 0;
        foreach (var leg in _legs)
        {
            leg.Sample(this, blend);
            support = Mathf.Max(support, leg.Support);
        }
        foreach (var leg in _legs)
        {
            lowest = Mathf.Min(lowest, leg.BodyLimit(_bodyTravel, support));
        }

        // AI: Adjust the skeleton for the leg with the least reach. Leave the agent's position untouched.
        float target = Mathf.Clamp(lowest, -_bodyTravel, _bodyTravel) * support;
        _offset = Mathf.Lerp(_offset, target, blend);
        _body.position += Vector3.up * (_offset * _weight);
        foreach (var leg in _legs)
        {
            leg.Apply(transform.forward, _weight);
        }
        _posed = true;
    }

    private sealed class Leg
    {
        private readonly Transform _hip;
        private readonly Transform _knee;
        private readonly Transform _lower;
        private readonly Transform _ankle;
        private readonly Transform _ball;
        private readonly Transform _toe;
        private readonly float _bend;
        private Quaternion _hipPose;
        private Quaternion _kneePose;
        private Quaternion _anklePose;
        private Quaternion _alignment = Quaternion.identity;
        private Vector3 _anchor;
        private Vector3 _target;
        private Vector3 _correction;
        private float _stance;
        private bool _planted;

        private float _contact;

        public float Support => _contact * _stance;

        public Leg(Transform toe, float bend)
        {
            _toe = toe;
            _ball = toe?.parent;
            _ankle = _ball?.parent;
            _lower = _ankle?.parent;
            _knee = _lower?.parent;
            _hip = _knee?.parent;
            _bend = bend;
        }

        public bool Valid(Transform body)
        {
            return _hip && _hip.IsChildOf(body) && _hip.name.EndsWith("_HipSHJnt", StringComparison.Ordinal) &&
                _knee.name.EndsWith("_Knee1SHJnt", StringComparison.Ordinal) &&
                _lower.name.EndsWith("_Knee2SHJnt", StringComparison.Ordinal) &&
                _ankle.name.EndsWith("_AnkleSHJnt", StringComparison.Ordinal) &&
                _ball.name.EndsWith("_BallSHJnt", StringComparison.Ordinal);
        }

        public void Restore()
        {
            _hip.localRotation = _hipPose;
            _knee.localRotation = _kneePose;
            _ankle.localRotation = _anklePose;
        }

        public void Sample(QuadrupedFootPlacement rig, float blend)
        {
            _hipPose = _hip.localRotation;
            _kneePose = _knee.localRotation;
            _anklePose = _ankle.localRotation;
            Vector3 sole = (_ball.position + _toe.position) * 0.5f;
            float ground = rig.transform.position.y;
            float lift = Mathf.Clamp01((sole.y - ground) / rig._liftHeight);
            Vector3 point = sole;
            point.y = ground;
            _stance = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(0.25f, 1, lift));
            if (!_planted || lift >= 1)
            {
                _anchor = point;
            }
            _anchor.y = ground;
            _anchor = point + Vector3.ClampMagnitude(_anchor - point, rig._plantRadius * _stance);
            Vector3 origin = _anchor + Vector3.up * rig._probeRange;
            if (!rig._physics.Raycast(origin, Vector3.down, out var hit, 2 * rig._probeRange,
                    rig._groundLayers, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.6f)
            {
                _planted = false;
                _target = _ankle.position + _correction;
                _contact = Mathf.Lerp(_contact, 0, blend);
                return;
            }

            _planted = lift <= 0.4f || (_planted && lift < 1);
            var up = Vector3.ProjectOnPlane(Vector3.up, _toe.position - _ball.position).normalized;
            var tilt = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(up, hit.normal), _stance);
            _alignment = Quaternion.Slerp(_alignment, tilt, blend);
            // AI: Follow rising ground during swing while keeping the lift from the source clip.
            float clearance = Mathf.Max(0, sole.y - ground) * (1 - _stance);
            _target = hit.point + Vector3.up * clearance + _alignment * (_ankle.position - sole);
            _correction = _target - _ankle.position;
            _contact = Mathf.Lerp(_contact, 1, blend);
        }

        public float BodyLimit(float travel, float support)
        {
            if (Support < 0.001f)
            {
                return travel;
            }
            // AI: Keep the animated second knee bend. Treat the knee-to-ankle span as the lower link.
            float reach = Vector3.Distance(_hip.position, _knee.position) +
                Vector3.Distance(_knee.position, _ankle.position) - 0.002f;
            Vector3 delta = _target - _hip.position;
            float vertical = Mathf.Sqrt(Mathf.Max(0, reach * reach - delta.x * delta.x - delta.z * delta.z));
            return Mathf.Lerp(travel, delta.y + vertical, Support / support);
        }

        public void Apply(Vector3 forward, float weight)
        {
            float influence = weight * _contact;
            if (influence < 0.001f)
            {
                return;
            }
            Quaternion rotation = Quaternion.Slerp(_ankle.rotation, _alignment * _ankle.rotation, influence);
            Vector3 hint = Vector3.Lerp(_knee.position, _hip.position + forward * _bend, _stance);
            TwoBoneIK.Solve(_hip, _knee, _ankle, _target, hint, 1);
            _hip.localRotation = Quaternion.Slerp(_hipPose, _hip.localRotation, influence);
            _knee.localRotation = Quaternion.Slerp(_kneePose, _knee.localRotation, influence);
            _ankle.rotation = rotation;
        }
    }
}
