// AI: GroundFeedingVisual maps ground animation weights to Unity clips and exposes stride timing to the hoof solver.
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
        private GroundAnimationBlend _blend;
        public float Phase => _blend.Phase;
        public float TrotWeight => _blend.Trot;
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

            _blend = new GroundAnimationBlend(Mathf.Repeat(transform.position.x, 1));
            _graph = PlayableGraph.Create(name);
            _mixer = AnimationMixerPlayable.Create(_graph, 5);
            _mixer.ConnectInput(0, AnimationClipPlayable.Create(_graph, _idle), 0, 1);
            _walkCycle = ConnectCycle(1, _walk);
            _runCycle = ConnectCycle(4, _run ? _run : _walk);
            _eating = AnimationClipPlayable.Create(_graph, _feed);
            _eating.SetTime(Phase * _feed.length);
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
            float quiet = _posture ? _posture.Stillness : 0;
            _blend.Advance(species, speed, _animal.FeedWeight, quiet, _walkStride, _trotStride, _runStride, dt);
            _walkCycle.SetTime(Phase * _walk.length);
            _runCycle.SetTime(Phase * _runCycle.GetAnimationClip().length);
            // AI: Repeat the single eating cycle without modifying the imported clip.
            if (_eating.GetTime() >= _feed.length)
            {
                _eating.SetTime(_eating.GetTime() % _feed.length);
            }
            _mixer.SetInputWeight(0, _blend.Idle);
            // AI: Trot uses the walk clip for the torso. The hoof solver supplies the diagonal steps.
            _mixer.SetInputWeight(1, _blend.Walk + _blend.Trot);
            _mixer.SetInputWeight(2, _blend.Feed);
            _mixer.SetInputWeight(3, _blend.Quiet);
            _mixer.SetInputWeight(4, _blend.Run);
        }

        private void OnDisable()
        {
            _blend = default;
            if (_graph.IsValid())
            {
                _graph.Destroy();
            }
        }
    }
}
