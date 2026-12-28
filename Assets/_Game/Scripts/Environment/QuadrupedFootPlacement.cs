// AI: QuadrupedFootPlacement fits traveling, standing, kneeling, sleeping and directional collapses to terrain without moving its navigation root.
using System;
using SaintAveline.Wildlife;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class QuadrupedFootPlacement : GroundPosture
{
    [SerializeField, Min(0.1f)] private float _restHeight = 0.433f;
    [SerializeField, Range(0, 90)] private float _sleepAngle = 64;
    [SerializeField] private LayerMask _groundLayers = 9;
    [SerializeField, Min(0.01f)] private float _probeRange = 0.35f;
    [SerializeField, Min(0.001f)] private float _liftHeight = 0.065f;
    [SerializeField, Min(0)] private float _plantRadius = 0.12f;
    [SerializeField, Min(0)] private float _bodyTravel = 0.18f;
    [SerializeField, Min(0.01f)] private float _blendSeconds = 0.08f;
    [SerializeField, Range(0, 1)] private float _weight = 1;

    [SerializeField, Min(0.01f)] private float _trotLift = 0.12f;
    private GroundFeedingVisual _motion;
    private PhysicsScene _physics;
    private Transform _body;
    private Transform _neck;
    private Quaternion _bodyRotation;
    private Quaternion _neckRotation;
    private Leg[] _legs;
    private Vector3 _animatedBody;
    private float _offset;
    private bool _posed;
    private bool _hasGroundSample;
    private bool _hasRestingPlane;
    private Vector3 _restingCenter;
    private Vector3 _restingNormal;

    private void OnEnable()
    {
        _motion = GetComponent<GroundFeedingVisual>();
        _physics = gameObject.scene.GetPhysicsScene();
        var bones = GetComponentsInChildren<Transform>(true);
        Transform Find(string suffix) => Array.Find(bones, bone => bone.name.EndsWith(suffix, StringComparison.Ordinal));
        _body = Find("_ROOTSHJnt");
        _neck = Find("_Neck_01SHJnt");
        _legs = new Leg[]
        {
            new Foreleg(0, Find("_l_FrontLeg_ToeSHJnt")),
            new Foreleg(0.5f, Find("_r_FrontLeg_ToeSHJnt")),
            new HindLeg(0.5f, Find("_l_HindLeg_ToeSHJnt")),
            new HindLeg(0, Find("_r_HindLeg_ToeSHJnt"))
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

    protected override void OnDisable()
    {
        base.OnDisable();
        Restore();
        _offset = 0;
        _hasGroundSample = false;
        _hasRestingPlane = false;
    }

    private void Restore()
    {
        if (!_posed)
        {
            return;
        }
        _body.localPosition = _animatedBody;
        _body.localRotation = _bodyRotation;
        if (_neck)
        {
            _neck.localRotation = _neckRotation;
        }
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
        _bodyRotation = _body.localRotation;
        if (_neck)
        {
            _neckRotation = _neck.localRotation;
        }
        // AI: A newly enabled animal has no previous terrain sample to blend from.
        float blend = _hasGroundSample ? 1 - Mathf.Exp(-deltaTime / _blendSeconds) : 1;
        _hasGroundSample = true;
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
        if (CollapseWeight == 0)
        {
            _hasRestingPlane = false;
        }
        if (Fold > 0)
        {
            Recline();
        }
        _posed = true;
    }

    private void Recline()
    {
        Vector3 center = transform.position;
        Vector3 normal = Vector3.up;
        if (CollapseWeight > 0)
        {
            if (!_hasRestingPlane)
            {
                DeathSurface.Sample(_physics, center, transform.forward, 0.36f, 0.2f,
                    Mathf.Max(_probeRange, 0.45f), _groundLayers, out _restingCenter, out _restingNormal);
                _hasRestingPlane = true;
            }
            center = _restingCenter;
            normal = _restingNormal;
        }
        else if (_physics.Raycast(center + Vector3.up * _probeRange, Vector3.down, out var hit,
            2 * _probeRange, _groundLayers, QueryTriggerInteraction.Ignore) && hit.normal.y >= 0.6f)
        {
            center = hit.point;
            normal = hit.normal;
        }

        // AI: The forelegs kneel first. Reversing this curve stands the hindquarters up first.
        float front = Mathf.SmoothStep(0, 1, Fold / 0.75f);
        float rear = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.25f, 1, Fold));
        float depth = (front + rear) * 0.5f;
        float collapse = Mathf.SmoothStep(0, 1, CollapseWeight);
        float breath = Mathf.Sin(Time.time * 2.2f) * 0.004f * (1 - collapse);
        var slope = Quaternion.FromToRotation(Vector3.up, normal);
        var forward = slope * transform.forward;
        var right = slope * transform.right;
        var tilt = Quaternion.AngleAxis(14 * (front - rear), right) * Quaternion.Slerp(Quaternion.identity, slope, depth);
        Vector3 pivot = _body.position - transform.position;
        float height = Mathf.Lerp(pivot.y, _restHeight + breath, depth);
        height = Mathf.Lerp(height, _restHeight * 0.61f, collapse);
        // AI: Keep the spine above the fitted plane as the shoulders roll. Pitch decays before contact.
        float recoil = 4 * collapse * (1 - collapse);
        var support = Quaternion.Slerp(tilt, slope, collapse);
        tilt = Quaternion.AngleAxis(72 * RollSide * collapse, forward) *
            Quaternion.AngleAxis(12 * ImpactPitch * recoil, right) * tilt;
        foreach (var leg in _legs)
        {
            leg.CaptureStandingPose();
        }
        _body.position = Vector3.Lerp(transform.position, center, depth) +
            support * new Vector3(pivot.x, height, pivot.z);
        _body.rotation = tilt * _body.rotation;
        foreach (var leg in _legs)
        {
            leg.Fold(center, normal, forward, right, front, rear);
        }
        if (_neck)
        {
            _neck.rotation = Quaternion.AngleAxis(_sleepAngle * Sleep, right) * _neck.rotation;
        }
    }

    private sealed class Foreleg : Leg
    {
        public Foreleg(float phase, Transform toe) : base(toe, 1, phase)
        {
        }

        protected override Pose Tuck(Pose standing, Vector3 target, Vector3 normal, Vector3 right, float amount)
        {
            // AI: Lift the toes clear of the ground as the front hoof rotates backwards.
            var ankle = Vector3.Lerp(standing.position, target, amount);
            ankle += normal * (Mathf.Sin(Mathf.PI * amount) * 0.08f);
            return new Pose(ankle, Quaternion.AngleAxis(145 * amount, right) * standing.rotation);
        }
    }

    private sealed class HindLeg : Leg
    {
        public HindLeg(float phase, Transform toe) : base(toe, -1, phase)
        {
        }

        protected override Pose Tuck(Pose standing, Vector3 target, Vector3 normal, Vector3 right, float amount)
        {
            // AI: Rear hooves support the body while the forelegs kneel.
            var slide = Vector3.ProjectOnPlane(target - standing.position, normal);
            return new Pose(standing.position + slide * amount, standing.rotation);
        }
    }

    private abstract class Leg
    {
        private readonly Transform _hip;
        private readonly Transform _knee;
        private readonly Transform _lower;
        private readonly Transform _ankle;
        private readonly Transform _ball;
        private readonly Transform _toe;
        private readonly float _bend;
        private readonly float _phaseOffset;
        private Quaternion _hipPose;
        private Quaternion _kneePose;
        private Quaternion _anklePose;
        private Quaternion _alignment = Quaternion.identity;
        private Vector3 _anchor;
        private Vector3 _target;
        private Vector3 _correction;
        private float _stance;
        private bool _planted;
        private Pose _standing;

        private float _contact;

        public float Support => _contact * _stance;

        protected Leg(Transform toe, float bend, float phase)
        {
            _toe = toe;
            _ball = toe?.parent;
            _ankle = _ball?.parent;
            _lower = _ankle?.parent;
            _knee = _lower?.parent;
            _hip = _knee?.parent;
            _bend = bend;
            _phaseOffset = phase;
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

        private Vector3 TravelPoint(QuadrupedFootPlacement rig, Vector3 sole)
        {
            var motion = rig._motion;
            if (!motion || motion.TrotWeight <= 0)
            {
                return sole;
            }

            // AI: Opposite diagonal pairs share a beat. Move back at ground speed during contact.
            const float contact = 0.4f;
            float phase = Mathf.Repeat(motion.Phase + _phaseOffset, 1);
            float swing = Mathf.InverseLerp(contact, 1, phase);
            float reach = (contact * 0.5f - phase + Mathf.SmoothStep(0, 1, swing)) * motion.TrotStride;
            Vector3 forward = rig.transform.forward;
            Vector3 point = sole + forward * (reach - Vector3.Dot(sole - _hip.position, forward));
            point.y = rig.transform.position.y + rig._trotLift * Mathf.Sin(Mathf.PI * swing);
            return Vector3.Lerp(sole, point, motion.TrotWeight);
        }

        public void Sample(QuadrupedFootPlacement rig, float blend)
        {
            _hipPose = _hip.localRotation;
            _kneePose = _knee.localRotation;
            _anklePose = _ankle.localRotation;
            Vector3 sole = (_ball.position + _toe.position) * 0.5f;
            float ground = rig.transform.position.y;
            Vector3 point = TravelPoint(rig, sole);
            float height = point.y - ground;
            float lift = Mathf.Clamp01(height / rig._liftHeight);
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
            // AI: Follow rising ground during swing while preserving the gait lift.
            float clearance = Mathf.Max(0, height) * (1 - _stance);
            _target = hit.point + Vector3.up * clearance + _alignment * (_ankle.position - sole);
            _correction = _target - _ankle.position;
            _contact = Mathf.Lerp(_contact, 1, blend);
        }

        public void CaptureStandingPose()
        {
            _standing = new Pose(_ankle.position, _ankle.rotation);
        }

        public void Fold(Vector3 center, Vector3 normal, Vector3 forward, Vector3 right, float front, float rear)
        {
            float amount = _bend > 0 ? front : rear;
            // AI: Keep the knee above the support plane while the lower leg tucks under the body.
            Vector3 hip = _hip.position;
            float height = Vector3.Dot(hip - center, normal);
            float upper = Vector3.Distance(hip, _knee.position);
            float lower = Vector3.Distance(_knee.position, _ankle.position);
            const float clearance = 0.075f;
            float drop = Mathf.Clamp(height - clearance, 0, upper);
            float tuck = Mathf.Max(0, Mathf.Sqrt(upper * upper - drop * drop) - lower);
            Vector3 direction = forward * _bend;
            Vector3 target = hip + direction * tuck + normal * (clearance - height);
            Pose hoof = Tuck(_standing, target, normal, right, amount);
            TwoBoneIK.Solve(_hip, _knee, _ankle, hoof.position, hip + direction, 1);
            _ankle.rotation = hoof.rotation;
        }

        protected abstract Pose Tuck(Pose standing, Vector3 target, Vector3 normal, Vector3 right, float amount);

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
