using UnityEngine;

namespace SaintAveline.Wildlife
{
    public abstract class AnimalVisual : MonoBehaviour
    {
        public virtual bool Silent => false;
        public abstract void SetAnimationSpeed(float speed);
    }
}
