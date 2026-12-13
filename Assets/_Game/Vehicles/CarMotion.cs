using UnityEngine;

namespace KeepDriving
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class CarMotion : MonoBehaviour
    {
        [Header("Speed Limits (km/h)")]
        [SerializeField, Min(0f)] private float _maxForwardKmh = 140f;
        [SerializeField, Min(0f)] private float _maxBoostedForwardKmh = 165f;
        [SerializeField, Min(0f)] private float _maxReverseKmh = 25.2f;
        [SerializeField, Min(0f)] private float _maxBoostedReverseKmh = 30f;

        [Header("Acceleration and Braking")]
        [SerializeField, Min(0f)] private float _acceleration = 8f;
        [SerializeField, Min(0f)] private float _boostedAcceleration = 10.5f;
        [SerializeField, Min(0f)] private float _topSpeedAcceleration = 2f;
        [SerializeField, Min(0f)] private float _handbrakeDeceleration = 6f;
        [SerializeField, Min(0f)] private float _directionChangeDeceleration = 11f;
        [SerializeField, Min(0f)] private float _directionChangeSpeed = .5f;
        [SerializeField, Min(0f)] private float _rollingDrag = .55f;
        [SerializeField, Min(0f)] private float _speedSquaredDrag = .0018f;

        [Header("Grip")]
        [SerializeField, Min(0f)] private float _lateralGrip = 7f;
        [SerializeField, Min(0f)] private float _handbrakeLateralGrip = 1.3f;
        [SerializeField, Min(0f)] private float _handbrakeSlideSpeed = 5f;
        [SerializeField, Range(0f, 1f)] private float _offRouteTraction = .76f;

        [Header("Steering")]
        [SerializeField, Min(0f)] private float _steeringResponse = 5f;
        [SerializeField, Min(0f)] private float _lowSpeedYawRate = 82f;
        [SerializeField, Min(0f)] private float _highSpeedYawRate = 24f;
        [SerializeField, Min(0f)] private float _yawFadeStartSpeed = 6f;
        [SerializeField, Min(0f)] private float _yawFadeEndSpeed = 36f;
        [SerializeField, Min(0f)] private float _fullSteeringSpeed = 4f;
        [SerializeField, Min(0f)] private float _handbrakeYawMultiplier = 1.25f;

        [Header("Ground Contact")]
        [SerializeField, Min(0f), Tooltip("Scales project gravity for the truck’s vertical motion.")]
        private float _gravityMultiplier = 1.5f;

        public float MaxForwardKmh => _maxForwardKmh;
        public float MaxBoostedForwardKmh => _maxBoostedForwardKmh;
        public float GravityMultiplier => _gravityMultiplier;
        public float OffRouteTraction => _offRouteTraction;

        private const float _KmhPerMetrePerSecond = 3.6f;
        private const float _ThrottleDeadzone = .01f;

        public float StepSteering(float steering, float input, float dt)
        {
            return Mathf.MoveTowards(steering, input, _steeringResponse * dt);
        }

        // AI: Velocity is horizontal. The controller applies ground support and gravity separately.
        public Vector3 Step(Vector3 velocity, Vector3 forward, float throttle, bool boost,
            bool handbrake, float dt, float traction = 1f)
        {
            forward.y = 0f;
            forward.Normalize();
            velocity.y = 0f;
            float longitudinal = Vector3.Dot(velocity, forward);
            Vector3 sideways = velocity - forward * longitudinal;

            if (handbrake)
            {
                longitudinal = Mathf.MoveTowards(longitudinal, 0f, _handbrakeDeceleration * traction * dt);
            }
            else if (Mathf.Abs(throttle) > _ThrottleDeadzone)
            {
                bool reversingDirection = (throttle < 0f && longitudinal > _directionChangeSpeed)
                    || (throttle > 0f && longitudinal < -_directionChangeSpeed);
                if (reversingDirection)
                {
                    longitudinal = Mathf.MoveTowards(longitudinal, 0f, _directionChangeDeceleration * traction * dt);
                }
                else
                {
                    float limit = throttle > 0f
                        ? (boost ? _maxBoostedForwardKmh : _maxForwardKmh)
                        : (boost ? _maxBoostedReverseKmh : _maxReverseKmh);
                    float target = throttle * limit / _KmhPerMetrePerSecond;
                    float speedRatio = Mathf.InverseLerp(0f, Mathf.Abs(target), Mathf.Abs(longitudinal));
                    float driveAcceleration = Mathf.Lerp(boost ? _boostedAcceleration : _acceleration, _topSpeedAcceleration, speedRatio);
                    longitudinal = Mathf.MoveTowards(longitudinal, target, driveAcceleration * traction * dt);
                }
            }

            float grip = handbrake && velocity.sqrMagnitude > _handbrakeSlideSpeed * _handbrakeSlideSpeed
                ? _handbrakeLateralGrip : _lateralGrip;
            sideways *= Mathf.Exp(-grip * traction * dt);
            Vector3 result = forward * longitudinal + sideways;
            if (!handbrake && Mathf.Abs(throttle) > _ThrottleDeadzone)
            {
                return result;
            }

            float drag = _rollingDrag + _speedSquaredDrag * velocity.sqrMagnitude;
            return Vector3.MoveTowards(result, Vector3.zero, drag * dt);
        }

        public float YawRate(float steer, float longitudinalSpeed, float traction, bool handbrake)
        {
            float speed = Mathf.Abs(longitudinalSpeed);
            float speedRatio = Mathf.InverseLerp(_yawFadeStartSpeed, _yawFadeEndSpeed, speed);
            float authority = Mathf.Lerp(_lowSpeedYawRate, _highSpeedYawRate, Mathf.SmoothStep(0f, 1f, speedRatio));
            if (handbrake && speed > _handbrakeSlideSpeed)
            {
                authority *= _handbrakeYawMultiplier;
            }
            return steer * authority * traction * Mathf.Clamp(longitudinalSpeed / Mathf.Max(_fullSteeringSpeed, Mathf.Epsilon), -1f, 1f);
        }

    }
}
