// AI: Mark soft cover with an oriented box that attenuates the player's visibility for all observers.
using System.Collections.Generic;
using UnityEngine;

namespace SaintAveline.Wildlife
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class WildlifeConcealment : MonoBehaviour
    {
        private static readonly List<WildlifeConcealment> _active = new List<WildlifeConcealment>();
        private static readonly Bounds _box = new Bounds(Vector3.zero, Vector3.one);
        [SerializeField, Range(0, 1)] private float _visibilityMultiplier = 0.5f;

        private void OnEnable()
        {
            _active.Add(this);
        }

        private void OnDisable()
        {
            _active.Remove(this);
        }

        public static float VisibilityAt(Vector3 point)
        {
            float visibility = 1;
            foreach (var cover in _active)
            {
                if (Application.IsPlaying(cover.gameObject) == Application.isPlaying &&
                    _box.Contains(cover.transform.InverseTransformPoint(point)))
                {
                    visibility = Mathf.Min(visibility, cover._visibilityMultiplier);
                }
            }
            return visibility;
        }

        private void OnDrawGizmosSelected()
        {
            var matrix = Gizmos.matrix;
            var color = Gizmos.color;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(_box.center, _box.size);
            Gizmos.matrix = matrix;
            Gizmos.color = color;
        }
    }
}
