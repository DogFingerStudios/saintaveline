// AI: GroundFeedingVisual synchronizes travel clips and hoof timing with agent speed and blends feeding and rest.
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace SaintAveline.Wildlife
{
    [RequireComponent(typeof(GroundAnimal), typeof(NavMeshAgent))]
    public sealed class GroundFeedingVisual : MonoBehaviour
    {
        [SerializeField] private AnimationClip _idle;
        [SerializeField] private AnimationClip _walk;
        [SerializeField] private AnimationClip _run;
        [SerializeField] private AnimationClip _feed;
        [SerializeField, Min(0.1f)] private float _walkStride = 1.12f;
        [SerializeField, Min(0.1f)] private float _trotStride = 1.35f;
        [SerializeField, Min(0.1f)] private float _runStride = 2.25f;
        private AnimationClipPlayable _walkCycle;
        private AnimationClipPlayable _runCycle;
        private GroundAnimal _animal;
        private GroundPosture _posture;
        private NavMeshAgent _agent;
        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;
        private AnimationClipPlayable _eating;
        private float _feeding;
        private float _moving;
        private float _speed;
        public float Phase { get; private set; }
        public float TrotWeight { get; private set; }
        public float TrotStride => _trotStride;

        private void OnEnable()
        {
            _animal = GetComponent<GroundAnimal>();
            _posture = GetComponent<GroundPosture>();
            _agent = GetComponent<NavMeshAgent>();
            var animator = GetComponentInChildren<Animator>();
            if (!animator || !_idle || !_walk || !_feed)
            {
                Debug.LogError("Assign an Animator and idle, walk and feed clips.", this);
                enabled = false;
                return;
            }

            _moving = _feeding = _speed = TrotWeight = 0;
            Phase = Mathf.Repeat(transform.position.x, 1);
            _graph = PlayableGraph.Create(name);
            _mixer = AnimationMixerPlayable.Create(_graph, 5);
            _mixer.ConnectInput(0, AnimationClipPlayable.Create(_graph, _idle), 0, 1);
            _walkCycle = ConnectCycle(1, _walk);
            _runCycle = ConnectCycle(4, _run ? _run : _walk);
            _eating = AnimationClipPlayable.Create(_graph, _feed);
            _eating.SetTime(Mathf.Repeat(transform.position.x, 1) * _feed.length);
            _mixer.ConnectInput(2, _eating, 0);
            // AI: Keep the idle clip's hoof lifts and head turns out of the folded pose.
            var quiet = AnimationClipPlayable.Create(_graph, _idle);
            quiet.SetSpeed(0);
            _mixer.ConnectInput(3, quiet, 0);
            AnimationPlayableOutput.Create(_graph, "Ground animal", animator).SetSourcePlayable(_mixer);
            _graph.Play();
        }

        private AnimationClipPlayable ConnectCycle(int slot, AnimationClip clip)
        {
            var cycle = AnimationClipPlayable.Create(_graph, clip);
            cycle.SetSpeed(0);
            _mixer.ConnectInput(slot, cycle, 0);
            return cycle;
        }

        private void Update()
        {
            float speed = _agent.isActiveAndEnabled && _agent.isOnNavMesh ? _agent.velocity.magnitude : 0;
            Animate(_animal.Species, speed, Time.deltaTime);
        }

        private void Animate(GroundSpecies species, float speed, float dt)
        {
            if (!species)
            {
                return;
            }
            bool feeding = (_animal.CurrentActivity & HabitatUse.Feed) != 0;
            _feeding = Mathf.MoveTowards(_feeding, feeding ? 1 : 0, 4 * dt);
            _moving = Mathf.MoveTowards(_moving, Mathf.Clamp01(speed / 0.35f), 4 * dt);
            _speed = Mathf.Lerp(_speed, speed, 1 - Mathf.Exp(-dt / 0.08f));
            float fast = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(species.WalkSpeed, species.TrotSpeed, _speed));
            float run = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(species.TrotSpeed, species.RunSpeed, _speed));
            // AI: Travel distance advances one continuous cycle through all gait changes.
            float stride = Mathf.Lerp(Mathf.Lerp(_walkStride, _trotStride, fast), _runStride, run);
            Phase = Mathf.Repeat(Phase + speed * dt / stride, 1);
            _walkCycle.SetTime(Phase * _walk.length);
            _runCycle.SetTime(Phase * _runCycle.GetAnimationClip().length);
            // AI: Repeat the single eating cycle without modifying the imported clip.
            if (_eating.GetTime() >= _feed.length)
            {
                _eating.SetTime(_eating.GetTime() % _feed.length);
            }
            float quiet = _posture ? _posture.Stillness : 0;
            float awake = (1 - quiet) * (1 - _feeding);
            float travel = _moving * awake;
            TrotWeight = travel * (fast - run);
            _mixer.SetInputWeight(0, awake - travel);
            _mixer.SetInputWeight(1, travel * (1 - run));
            _mixer.SetInputWeight(4, travel * run);
            _mixer.SetInputWeight(2, _feeding * (1 - quiet));
            _mixer.SetInputWeight(3, quiet);
        }

        private void OnDisable()
        {
            TrotWeight = 0;
            if (_graph.IsValid())
            {
                _graph.Destroy();
            }
        }
    }
}
