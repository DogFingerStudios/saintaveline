// AI: GroundFeedingVisual blends movement and feeding with a quiet idle frame for procedural resting poses.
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
        [SerializeField] private AnimationClip _feed;
        private GroundAnimal _animal;
        private GroundPosture _posture;
        private NavMeshAgent _agent;
        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;
        private AnimationClipPlayable _eating;
        private float _feeding;
        private float _walking;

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

            _graph = PlayableGraph.Create(name);
            _mixer = AnimationMixerPlayable.Create(_graph, 4);
            _mixer.ConnectInput(0, AnimationClipPlayable.Create(_graph, _idle), 0, 1);
            _mixer.ConnectInput(1, AnimationClipPlayable.Create(_graph, _walk), 0);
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

        private void Update()
        {
            float blend = 4 * Time.deltaTime;
            bool feeding = (_animal.CurrentActivity & HabitatUse.Feed) != 0;
            _feeding = Mathf.MoveTowards(_feeding, feeding ? 1 : 0, blend);
            float speed = _agent.isActiveAndEnabled && _agent.isOnNavMesh ? _agent.velocity.magnitude : 0;
            _walking = Mathf.MoveTowards(_walking, Mathf.Clamp01(speed / 0.35f), blend);
            // AI: Repeat the single eating cycle without modifying the imported clip.
            if (_eating.GetTime() >= _feed.length)
            {
                _eating.SetTime(_eating.GetTime() % _feed.length);
            }
            float quiet = _posture ? _posture.Stillness : 0;
            float awake = (1 - quiet) * (1 - _feeding);
            _mixer.SetInputWeight(0, (1 - _walking) * awake);
            _mixer.SetInputWeight(1, _walking * awake);
            _mixer.SetInputWeight(2, _feeding * (1 - quiet));
            _mixer.SetInputWeight(3, quiet);
        }

        private void OnDisable()
        {
            if (_graph.IsValid())
            {
                _graph.Destroy();
            }
        }
    }
}
