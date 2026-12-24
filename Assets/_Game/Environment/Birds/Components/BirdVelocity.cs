using Unity.Entities;
using Unity.Mathematics;

namespace SaintAveline.Birds
{
    public struct BirdVelocity : IComponentData
    {
        private Random _random;
        private float3 _destination;
        private float _heading;
        private float _speed;
        private float _targetSpeed;
        private float _verticalSpeed;
        private float _bank;
        private float _glideTimer;
        private float _timeToTarget;

        public float3 Offset { get; private set; }
        public bool Gliding { get; private set; }
        public float Bank => _bank;

        public static BirdVelocity Create(in BirdSpawner area, uint seed)
        {
            var flight = new BirdVelocity { _random = new Random(seed) };
            flight.Offset = flight.PickPoint(area);
            flight._speed = flight._random.NextFloat(area.Speed.x, area.Speed.y);
            flight.ChooseDestination(area);
            float3 course = flight._destination - flight.Offset;
            flight._heading = math.atan2(course.x, course.z);
            flight._glideTimer = flight.NextGlide(area.Flight);
            return flight;
        }

        private float3 PickPoint(in BirdSpawner area)
        {
            float turnRadius = area.Speed.y / math.radians(area.Flight.TurnRate);
            float reach = math.clamp(area.Radius - turnRadius, 0.55f * area.Radius, 0.78f * area.Radius);
            float2 point = _random.NextFloat2Direction() * (reach * math.sqrt(_random.NextFloat()));
            return new float3(point.x, _random.NextFloat(area.Altitude.x, area.Altitude.y), point.y);
        }

        private void ChooseDestination(in BirdSpawner area)
        {
            // AI: Prefer a meaningful leg over repeated tight turns around nearby points.
            for (int attempt = 0; attempt < 5; attempt++)
            {
                _destination = PickPoint(area);
                if (math.distance(_destination.xz, Offset.xz) >= area.Radius * 0.55f)
                {
                    break;
                }
            }
            _targetSpeed = _random.NextFloat(area.Speed.x, area.Speed.y);
            _timeToTarget = 3f * area.Radius / area.Speed.x + 360f / area.Flight.TurnRate;
        }

        private float NextGlide(in BirdFlightSettings settings)
        {
            return settings.GlidesPerMinute > 0
                ? _random.NextFloat(0.6f, 1.4f) * 60f / settings.GlidesPerMinute
                : float.MaxValue;
        }

        private void UpdateGlide(in BirdSpawner area, float dt)
        {
            _glideTimer -= dt;
            bool level = area.Altitude.x == area.Altitude.y;
            float clearance = Offset.y - area.Altitude.x;
            if (Gliding)
            {
                if (_glideTimer <= 0 || (!level && clearance < 0.1f))
                {
                    Gliding = false;
                    _glideTimer = NextGlide(area.Flight);
                }
            }
            else if (_glideTimer <= 0 && (level || clearance > 0.3f) && _verticalSpeed <= 0.1f)
            {
                Gliding = true;
                _glideTimer = _random.NextFloat(area.Flight.GlideDuration.x, area.Flight.GlideDuration.y);
            }
        }

        public void Advance(in BirdSpawner area, float deltaTime)
        {
            // AI: Limit the distance covered per steering decision during frame spikes.
            float frequency = math.max(30f, 12f * area.Speed.y / area.Radius);
            int steps = math.clamp((int)math.ceil(deltaTime * frequency), 1, 32);
            float dt = deltaTime / steps;
            for (int i = 0; i < steps; i++)
            {
                Step(area, dt);
            }
        }

        private void Step(in BirdSpawner area, float dt)
        {
            _timeToTarget -= dt;
            float turnRate = math.radians(area.Flight.TurnRate);
            float arrival = math.min(area.Radius * 0.35f, _speed / turnRate + _speed * 0.25f);
            if (_timeToTarget <= 0 || math.distance(Offset.xz, _destination.xz) < arrival)
            {
                ChooseDestination(area);
            }
            UpdateGlide(area, dt);
            Steer(area, turnRate, dt);
            Move(area, dt);
        }

        private void Steer(in BirdSpawner area, float turnRate, float dt)
        {
            BirdFlightSettings settings = area.Flight;

            // AI: Reserve turning room near the edge. Tight enclosures take priority over the normal turn limit.
            float2 course = _destination.xz - Offset.xz;
            float distance = math.length(Offset.xz);
            float margin = math.min(area.Radius * 0.45f, _speed / turnRate + _speed * 0.1f);
            float inward = math.smoothstep(area.Radius - margin, area.Radius, distance);
            course = math.lerp(course, -Offset.xz, inward);
            float error = math.atan2(course.x, course.y) - _heading;
            error = math.atan2(math.sin(error), math.cos(error));
            float limit = math.max(turnRate, 4f * _speed / area.Radius);
            float response = math.max(3f, 2f * limit);
            float yawRate = math.clamp(error * response, -limit, limit);
            _heading = (_heading + yawRate * dt) % (2 * math.PI);
            float maxBank = math.radians(settings.BankAngle);
            float roll = math.clamp(-math.atan(_speed * yawRate / 9.81f), -maxBank, maxBank);
            _bank = math.lerp(_bank, roll, 1 - math.exp(-6f * dt));

            float desired = math.lerp(_targetSpeed, area.Speed.x, math.saturate(math.abs(error) * 0.5f));
            _speed += math.clamp(desired - _speed, -settings.Deceleration * dt, settings.Acceleration * dt);
        }

        private void Move(in BirdSpawner area, float dt)
        {
            BirdFlightSettings settings = area.Flight;
            float climb = Gliding ? -math.min(0.08f * _speed, Offset.y - area.Altitude.x) : _destination.y - Offset.y;
            climb = math.clamp(climb, -settings.DescentSpeed, settings.ClimbSpeed);
            _verticalSpeed = math.lerp(_verticalSpeed, climb, 1 - math.exp(-4f * dt));

            math.sincos(_heading, out float x, out float z);
            float2 next = Offset.xz + new float2(x, z) * (_speed * dt);
            float length = math.length(next);
            if (length > area.Radius)
            {
                next *= area.Radius / length;
            }
            float height = math.clamp(Offset.y + _verticalSpeed * dt, area.Altitude.x, area.Altitude.y);
            Offset = new float3(next.x, height, next.y);
        }

        public quaternion Rotation => quaternion.EulerZXY(-math.atan2(_verticalSpeed, _speed), _heading, _bank);
    }
}
