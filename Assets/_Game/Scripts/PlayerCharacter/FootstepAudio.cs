using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class FootstepAudio : MonoBehaviour
{
    public AudioClip[] concreteSteps;
    public AudioClip[] woodSteps;
    public AudioClip[] dirtSteps;
    public bool IsEnabled { get; set; } = true;

    private AudioSource _source;
    private Transform _rig;
    private Transform _left;
    private Transform _right;
    private bool _leftRaised;
    private bool _rightRaised;
    private int _groundMask;

    public void BindFeet(Animator animator)
    {
        _source = GetComponent<AudioSource>();
        _rig = animator.transform;
        _left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        _right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        _groundMask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player", "ZoneBoxLayer");
    }

    public void SampleContacts(bool walking, bool landed)
    {
        if (!isActiveAndEnabled || !IsEnabled || !walking || landed)
        {
            _leftRaised = false;
            _rightRaised = false;
            if (isActiveAndEnabled && IsEnabled && landed)
            {
                PlayAt(_left.position.y <= _right.position.y ? _left.position : _right.position);
            }
            return;
        }

        bool left = Planted(_left, ref _leftRaised);
        bool right = Planted(_right, ref _rightRaised);
        if (left || right)
        {
            PlayAt(left ? _left.position : _right.position);
        }
    }

    private bool Planted(Transform foot, ref bool raised)
    {
        // AI: Survivalist's ankle rests about 13 cm above its sole. Require a swing before each plant.
        float height = foot.position.y - _rig.position.y;
        if (height > 0.20f)
        {
            raised = true;
        }
        else if (raised && height <= 0.17f)
        {
            raised = false;
            return true;
        }
        return false;
    }

    private void PlayAt(Vector3 ankle)
    {
        if (!Physics.Raycast(ankle + Vector3.up * 0.15f, Vector3.down, out RaycastHit hit,
                0.5f, _groundMask, QueryTriggerInteraction.Ignore))
        {
            return;
        }

        var surface = hit.collider.GetComponentInParent<SurfaceIdentifier>();
        AudioClip[] clips = concreteSteps;
        if (surface != null && surface.surfaceType == SurfaceType.Wood)
        {
            clips = woodSteps;
        }
        else if (surface != null && surface.surfaceType == SurfaceType.Dirt)
        {
            clips = dirtSteps;
        }

        if (clips != null && clips.Length > 0)
        {
            _source.pitch = Random.Range(0.9f, 1.1f);
            _source.PlayOneShot(clips[Random.Range(0, clips.Length)]);
        }
    }
}
