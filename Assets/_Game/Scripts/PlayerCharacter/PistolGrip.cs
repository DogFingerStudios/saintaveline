using UnityEngine;

// AI: Cache the Survivalist's rest pose once. Animate from that pose, never from last frame's curl.
internal sealed class PistolGrip
{
    private readonly Transform[] _joints = new Transform[15];
    private readonly Quaternion[] _rest = new Quaternion[15];
    private readonly Vector3[] _axes = new Vector3[15];
    private readonly bool _right;

    public PistolGrip(Animator animator, Transform wrist, Quaternion palm, bool right)
    {
        _right = right;
        var first = right ? HumanBodyBones.RightThumbProximal : HumanBodyBones.LeftThumbProximal;
        Vector3 up = wrist.rotation * palm * Vector3.up;
        for (int i = 0; i < _joints.Length; i++)
        {
            var joint = animator.GetBoneTransform(first + i);
            if (joint == null)
            {
                continue;
            }
            _joints[i] = joint;
            _rest[i] = joint.localRotation;
            _axes[i] = joint.parent.InverseTransformDirection(up) * (right ? -1f : 1f);
        }
    }

    public static Quaternion PalmFrame(Animator animator, Transform wrist, bool right)
    {
        var index = right ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal;
        var little = right ? HumanBodyBones.RightLittleProximal : HumanBodyBones.LeftLittleProximal;
        // AI: Use the knuckles to find the palm axes on each mirrored hand.
        Vector3 top = wrist.InverseTransformPoint(animator.GetBoneTransform(index).position);
        Vector3 bottom = wrist.InverseTransformPoint(animator.GetBoneTransform(little).position);
        return Quaternion.LookRotation(top + bottom, top - bottom);
    }

    public void Apply(float weight, float recoil)
    {
        if (weight <= 0f)
        {
            return;
        }
        Curl(0, -7f, -12f, -8f, weight);
        if (_right)
        {
            Curl(3, 0f, 20f + recoil * 19f, 29f, weight);
        }
        else
        {
            Curl(3, 12f, 40f, 35f, weight);
        }
        Curl(6, 14f, 51f, 48f, weight);
        Curl(9, 16f, 56f, 52f, weight);
        Curl(12, 17f, 59f, 54f, weight);
    }

    private void Curl(int first, float baseAngle, float middleAngle, float tipAngle, float weight)
    {
        for (int i = 0; i < 3; i++)
        {
            int index = first + i;
            Transform joint = _joints[index];
            if (joint == null)
            {
                continue;
            }
            float angle = i == 0 ? baseAngle : i == 1 ? middleAngle : tipAngle;
            Quaternion target = Quaternion.AngleAxis(angle, _axes[index]) * _rest[index];
            joint.localRotation = Quaternion.Slerp(joint.localRotation, target, weight);
        }
    }
}
