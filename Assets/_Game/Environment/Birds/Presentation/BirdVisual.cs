using UnityEngine;

namespace SaintAveline.Birds
{
    public sealed class BirdVisual : MonoBehaviour
    {
        private static readonly int _flying = Animator.StringToHash("flying");
        private static readonly int _flightState = Animator.StringToHash("Base Layer.fly");

        private Animator _animator;

        private void Awake()
        {
            _animator = GetComponentInChildren<Animator>();
            _animator.applyRootMotion = false;
            _animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        }

        public void SetAnimationSpeed(float speed)
        {
            _animator.speed = speed;
        }

        private void OnEnable()
        {
            _animator.SetBool(_flying, true);
            _animator.Play(_flightState, 0, Mathf.Repeat(transform.GetSiblingIndex() * 0.618034f, 1f));
        }
    }
}
