using UnityEngine;

// AI: Keep existing cabin prefab references and serialized reach settings intact.
public class MoveObjectController : MonoBehaviour
{
    public float reachRange = 1.8f;

    private void Start()
    {
        // AI: Preserve the cabin's idle animator state without running its legacy interaction system.
        if (TryGetComponent(out Animator animator))
        {
            animator.enabled = false;
        }

        enabled = false;
    }
}
