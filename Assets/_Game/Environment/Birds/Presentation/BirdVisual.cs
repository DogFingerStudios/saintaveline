using UnityEngine;

namespace SaintAveline.Birds
{
    public sealed class BirdVisual : MonoBehaviour
    {
        private static readonly int _flying = Animator.StringToHash("flying");
        private static readonly int _flightState = Animator.StringToHash("Base Layer.fly");

        private void OnEnable()
        {
            Animator animator = GetComponentInChildren<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            animator.SetBool(_flying, true);
            animator.Play(_flightState, 0, Mathf.Repeat(transform.GetSiblingIndex() * 0.618034f, 1f));
        }
    }
}
