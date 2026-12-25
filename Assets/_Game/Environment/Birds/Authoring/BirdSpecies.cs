using UnityEngine;

namespace SaintAveline.Birds
{
    public enum BirdMovementMode
    {
        Flocking,
        Independent
    }

    [CreateAssetMenu(menuName = "Saint Aveline/Birds/Species")]
    public sealed class BirdSpecies : ScriptableObject
    {
        [SerializeField] private BirdVisual _visualPrefab;
        [SerializeField, Tooltip("Minimum and maximum metres above the spawner.")]
        private Vector2 _altitude = new Vector2(5, 12);
        [SerializeField, Tooltip("Minimum and maximum horizontal metres per second.")]
        private Vector2 _speed = new Vector2(3, 6);
        [SerializeField] private BirdFlightSettings _flight = BirdFlightSettings.Default;
        [SerializeField, Tooltip("Independent birds ignore the shared route and all neighbor steering.")]
        private BirdMovementMode _movementMode = BirdMovementMode.Flocking;
        [SerializeField, Tooltip("Check solid obstacles at spawn and during flight in either movement mode.")]
        private bool _obstacleAvoidance = true;
        [SerializeField] private BirdFlockingSettings _flocking = BirdFlockingSettings.Default;
        [SerializeField, Range(0.1f, 2f)] private float _animationSpeed = 1;
        [SerializeField] private AudioClip[] _calls;
        [SerializeField, Range(0, 1)] private float _volume = 0.25f;
        [SerializeField, Tooltip("Base interval in seconds for one bird. Larger flocks call more often.")]
        private Vector2 _callInterval = new Vector2(8, 20);
        [SerializeField, Range(0, 1), Tooltip("Chance of a quick response within a group of calls.")]
        private float _replyChance = 0.35f;
        [SerializeField, Min(1)] private float _audibleRange = 65;

        public BirdVisual VisualPrefab => _visualPrefab;
        public Vector2 Altitude => _altitude;
        public Vector2 Speed => _speed;
        public BirdFlightSettings Flight => _flight;
        public BirdMovementMode MovementMode => _movementMode;
        public bool ObstacleAvoidance => _obstacleAvoidance;
        public BirdFlockingSettings Flocking => _flocking;
        public float AnimationSpeed => _animationSpeed;
        public float Volume => _volume;
        public float ReplyChance => _replyChance;
        public float AudibleRange => _audibleRange;
        public bool HasCalls => _volume > 0 && _calls != null && _calls.Length > 0;

        public AudioClip PickCall(ref Unity.Mathematics.Random random)
        {
            return _calls[random.NextInt(_calls.Length)];
        }

        public Vector2 CallInterval => _callInterval;

        private void OnValidate()
        {
            _flight.GlideDuration.x = Mathf.Max(0.1f, _flight.GlideDuration.x);
            _flight.GlideDuration.y = Mathf.Max(_flight.GlideDuration.x, _flight.GlideDuration.y);
            _speed.x = Mathf.Max(0.1f, _speed.x);
            _speed.y = Mathf.Max(_speed.x, _speed.y);
            _altitude.y = Mathf.Max(_altitude.x, _altitude.y);
            _callInterval.x = Mathf.Max(1, _callInterval.x);
            _callInterval.y = Mathf.Max(_callInterval.x, _callInterval.y);
        }
    }
}
