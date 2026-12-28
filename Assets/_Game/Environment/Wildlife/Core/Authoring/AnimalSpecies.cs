// AI: AnimalSpecies supplies health, cleanup time, needs, a default schedule, animation speed and call settings.
using UnityEngine;

namespace SaintAveline.Wildlife
{
    public abstract class AnimalSpecies : ScriptableObject
    {
        [SerializeField, Min(0.01f)] private float _health = 20;
        [SerializeField, Min(0), Tooltip("Seconds to keep the body visible after it settles.")]
        private float _cleanupSeconds = 8;
        public float Health => Mathf.Max(0.01f, _health);
        public float CleanupSeconds => Mathf.Max(0, _cleanupSeconds);

        public AnimalDamage CreateDamage()
        {
            return new AnimalDamage { MaxHealth = Health, CleanupSeconds = CleanupSeconds };
        }

        [SerializeField] private ThreatSettings _threats = ThreatSettings.Default;
        [SerializeField] private AudioClip[] _alarmCalls;
        public ThreatSettings Threats => _threats;

        public AudioClip PickAlarm(ref Unity.Mathematics.Random random)
        {
            if (_alarmCalls != null && _alarmCalls.Length > 0)
            {
                return _alarmCalls[random.NextInt(_alarmCalls.Length)];
            }
            return HasCalls ? PickCall(ref random) : null;
        }

        [SerializeField] private NeedSettings _needs = NeedSettings.Default;
        public NeedSettings Needs => _needs;

        [SerializeField] private AnimalSchedule _defaultSchedule;
        public AnimalSchedule DefaultSchedule => _defaultSchedule;

        [SerializeField, Range(0.1f, 2f)] private float _animationSpeed = 1;
        [SerializeField] private AudioClip[] _calls;
        [SerializeField, Range(0, 1)] private float _volume = 0.25f;
        [SerializeField, Tooltip("Base interval in seconds for one animal. Larger groups call more often.")]
        private Vector2 _callInterval = new Vector2(8, 20);
        [SerializeField, Range(0, 1), Tooltip("Chance of a quick response within a group of calls.")]
        private float _replyChance = 0.35f;
        [SerializeField, Min(1)] private float _audibleRange = 65;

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

        protected virtual void OnValidate()
        {
            _callInterval.x = Mathf.Max(1, _callInterval.x);
            _callInterval.y = Mathf.Max(_callInterval.x, _callInterval.y);
        }
    }
}
