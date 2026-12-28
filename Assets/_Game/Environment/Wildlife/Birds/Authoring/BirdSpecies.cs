// AI: Configure the visual, flight, health and body cleanup settings for a bird species.
using SaintAveline.Wildlife;
using UnityEngine;

namespace SaintAveline.Birds
{
    public enum BirdMovementMode
    {
        Flocking,
        Independent
    }

    [CreateAssetMenu(menuName = "Saint Aveline/Birds/Species")]
    public sealed class BirdSpecies : AnimalSpecies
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
        [SerializeField] private GroupSettings _flocking = GroupSettings.Default;

        [SerializeField, Min(0.01f)] private float _health = 20;
        [SerializeField, Min(0), Tooltip("Seconds to keep a bird visible after it lands.")]
        private float _cleanupSeconds = 8;
        public float Health => Mathf.Max(0.01f, _health);
        public float CleanupSeconds => Mathf.Max(0, _cleanupSeconds);
        public BirdVisual VisualPrefab => _visualPrefab;
        public Vector2 Altitude => _altitude;
        public Vector2 Speed => _speed;
        public BirdFlightSettings Flight => _flight;
        public BirdMovementMode MovementMode => _movementMode;
        public bool ObstacleAvoidance => _obstacleAvoidance;
        public GroupSettings Flocking => _flocking;

        protected override void OnValidate()
        {
            base.OnValidate();
            _flight.GlideDuration.x = Mathf.Max(0.1f, _flight.GlideDuration.x);
            _flight.GlideDuration.y = Mathf.Max(_flight.GlideDuration.x, _flight.GlideDuration.y);
            _speed.x = Mathf.Max(0.1f, _speed.x);
            _speed.y = Mathf.Max(_speed.x, _speed.y);
            _altitude.y = Mathf.Max(_altitude.x, _altitude.y);
        }
    }
}
