using Unity.Entities;
using Unity.Mathematics;

namespace SaintAveline.Birds
{
    public struct BirdVelocity : IComponentData
    {
        private Random _random;
        private float3 _destination;
        private float2 _route;
        private float2 _rangeCenter;
        private float _rangeRadius;
        private float2 _rangeAltitude;
        private float _heading;
        private float _speed;
        private float _targetSpeed;
        private float _verticalSpeed;
        private float _bank;
        private float _glideTimer;
        private float _timeToTarget;

        public float3 Offset { get; private set; }
        public bool Gliding { get; private set; }
        public float3 Velocity => new float3(math.sin(_heading) * _speed, _verticalSpeed, math.cos(_heading) * _speed);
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

        internal void Resume(in BirdSpawner area, float3 position, quaternion rotation)
        {
            Offset = position - area.Center;
            float3 direction = math.forward(rotation);
            _heading = math.atan2(direction.x, direction.z);
            _route = default;
            _bank = _verticalSpeed = 0;
            _speed = area.Speed.x;
            Gliding = false;
            _glideTimer = NextGlide(area.Flight);
            ChooseDestination(area);
        }

        private float3 PickPoint(in BirdSpawner area)
        {
            float turnRadius = area.Speed.y / math.radians(area.Flight.TurnRate);
            float reach = math.clamp(area.Radius - turnRadius, 0.55f * area.Radius, 0.78f * area.Radius);
            float2 point = _random.NextFloat2Direction() * (reach * math.sqrt(_random.NextFloat()));
            point += area.RangeOffset.xz;
            return new float3(point.x, _random.NextFloat(area.Altitude.x, area.Altitude.y), point.y);
        }

        private void ChooseDestination(in BirdSpawner area)
        {
            _rangeCenter = area.RangeOffset.xz;
            _rangeRadius = area.Radius;
            _rangeAltitude = area.Altitude;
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

        internal void Advance(in BirdSpawner area, float deltaTime, BirdSteering steering)
        {
            if (!_rangeCenter.Equals(area.RangeOffset.xz) || _rangeRadius != area.Radius || !_rangeAltitude.Equals(area.Altitude))
            {
                ChooseDestination(area);
                Gliding = false;
                _glideTimer = NextGlide(area.Flight);
            }
            // AI: Limit the distance covered per steering decision during frame spikes.
            float frequency = math.max(30f, 12f * area.Speed.y / area.Radius);
            int steps = math.clamp((int)math.ceil(deltaTime * frequency), 1, 32);
            float dt = deltaTime / steps;
            for (int i = 0; i < steps; i++)
            {
                Step(area, dt, ref steering);
            }
        }

        private void Step(in BirdSpawner area, float dt, ref BirdSteering steering)
        {
            _timeToTarget -= dt;
            float turnRate = math.radians(area.Flight.TurnRate);
            float arrival = math.min(area.Radius * 0.35f, _speed / turnRate + _speed * 0.25f);
            // AI: Abandon a destination behind a nearby wall instead of steering back into it.
            if (_timeToTarget <= 0 || math.distance(Offset.xz, _destination.xz) < arrival ||
                steering.Blocks(_destination - Offset))
            {
                ChooseDestination(area);
            }
            UpdateGlide(area, dt);
            if (Gliding && steering.Urgency > 0.1f)
            {
                Gliding = false;
                _glideTimer = NextGlide(area.Flight);
            }
            Steer(area, turnRate, dt, steering);
            Move(area, dt, ref steering);
        }

        private void Steer(in BirdSpawner area, float turnRate, float dt, in BirdSteering steering)
        {
            BirdFlightSettings settings = area.Flight;

            // AI: Reserve turning room near the edge. Tight enclosures take priority over the normal turn limit.
            float2 course = _destination.xz - Offset.xz;
            float2 radial = Offset.xz - area.RangeOffset.xz;
            float distance = math.length(radial);
            float margin = math.min(area.Radius * 0.45f, _speed / turnRate + _speed * 0.1f);
            float inward = math.smoothstep(area.Radius - margin, area.Radius, distance);
            // AI: Keep some individual variation while the shared path carries the flock through turns.
            _route = math.lerp(_route, steering.Route, 1 - math.exp(-steering.Response * dt));
            course = math.normalizesafe(course) * (1 - 0.73f * steering.Influence) +
                _route + steering.Social.xz + steering.Separation.xz;
            float travel = math.smoothstep(area.Radius, area.Radius + margin, distance);
            float2 group = math.normalizesafe(_route) * (0.45f * steering.Influence) + steering.Separation.xz;
            course = math.lerp(course, -math.normalizesafe(radial) + travel * group, inward);
            if (math.lengthsq(steering.Avoidance.xz) > 0.001f)
            {
                course = math.lerp(course, steering.Avoidance.xz, math.saturate(steering.Urgency * 3f));
            }
            float error = math.atan2(course.x, course.y) - _heading;
            error = math.atan2(math.sin(error), math.cos(error));
            float limit = math.max(turnRate, 4f * _speed / area.Radius);
            limit *= 1 + steering.Urgency * 1.5f;
            float response = math.max(3f, 2f * limit);
            float yawRate = math.clamp(error * response, -limit, limit);
            _heading = (_heading + yawRate * dt) % (2 * math.PI);
            float maxBank = math.radians(settings.BankAngle);
            float roll = math.clamp(-math.atan(_speed * yawRate / 9.81f), -maxBank, maxBank);
            _bank = math.lerp(_bank, roll, 1 - math.exp(-6f * dt));

            float cruise = math.lerp(_targetSpeed, math.clamp(steering.CruiseSpeed, area.Speed.x, area.Speed.y),
                0.85f * steering.Influence);
            float desired = math.lerp(cruise, area.Speed.x, math.saturate(math.abs(error) * 0.5f + steering.Urgency));
            _speed += math.clamp(desired - _speed, -settings.Deceleration * dt, settings.Acceleration * dt);
        }

        private void Move(in BirdSpawner area, float dt, ref BirdSteering steering)
        {
            BirdFlightSettings settings = area.Flight;
            float climb = Gliding ? -math.min(0.08f * _speed, Offset.y - area.Altitude.x) : _destination.y - Offset.y;
            if (!Gliding)
            {
                climb = math.lerp(climb, steering.Climb, 0.85f * steering.Influence);
                climb += (steering.Social.y + steering.Separation.y) * settings.ClimbSpeed;
            }
            if (steering.Avoidance.y > 0)
            {
                climb = math.max(climb, steering.Avoidance.y * settings.ClimbSpeed);
            }
            else if (steering.Avoidance.y < 0)
            {
                climb = math.min(climb, steering.Avoidance.y * settings.DescentSpeed);
            }
            climb = math.clamp(climb, -settings.DescentSpeed, settings.ClimbSpeed);
            _verticalSpeed = math.lerp(_verticalSpeed, climb, 1 - math.exp(-4f * dt));

            float3 step = steering.LimitStep(Velocity * dt);
            float2 next = Offset.xz + step.xz;
            // AI: A new habitat can be far outside the old flight volume. Enter it at normal flight speed.
            float2 radial = next - area.RangeOffset.xz;
            float length = math.length(radial);
            if (length > area.Radius && math.distance(Offset.xz, area.RangeOffset.xz) <= area.Radius)
            {
                next = area.RangeOffset.xz + radial * (area.Radius / length);
            }
            float height = math.clamp(Offset.y + step.y, math.min(Offset.y, area.Altitude.x),
                math.max(Offset.y, area.Altitude.y));
            Offset = new float3(next.x, height, next.y);
        }

        public quaternion Rotation => quaternion.EulerZXY(-math.atan2(_verticalSpeed, _speed), _heading, _bank);
    }
}
