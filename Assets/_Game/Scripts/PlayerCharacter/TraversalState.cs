// AI: Each traversal state supplies its own visibility and noise at rest and during movement.
using SaintAveline.Shared;
using UnityEngine;

[System.Serializable]
public class TraversalState
{
    [SerializeField, Min(0)] private float _restVisibility;
    [SerializeField, Min(0)] private float _movingVisibility;
    [SerializeField, Min(0)] private float _restNoise;
    [SerializeField, Min(0)] private float _movingNoise;

    public TraversalState(float restVisibility, float movingVisibility, float movingNoise, float restNoise = 0)
    {
        _restVisibility = restVisibility;
        _movingVisibility = movingVisibility;
        _restNoise = restNoise;
        _movingNoise = movingNoise;
    }

    public virtual DetectionSignature Sample(float speed, float fullSpeed)
    {
        float fraction = Mathf.Clamp01(speed / Mathf.Max(0.01f, fullSpeed));
        return new DetectionSignature(Mathf.Lerp(_restVisibility, _movingVisibility, fraction),
            Mathf.Lerp(_restNoise, _movingNoise, fraction));
    }
}
