using UnityEngine;

internal static class TwoBoneIK
{
    public static void Solve(Transform root, Transform middle, Transform end,
        Vector3 target, Vector3 hint, float weight)
    {
        // AI: Solve the joint angle from the rig's actual bone lengths without stretching either bone.
        Vector3 upper = middle.position - root.position;
        Vector3 lower = end.position - middle.position;
        Vector3 delta = Vector3.Lerp(end.position, target, weight) - root.position;
        Vector3 axis = delta.normalized;
        float length = Mathf.Clamp(delta.magnitude, Mathf.Abs(upper.magnitude - lower.magnitude) + 0.001f,
            upper.magnitude + lower.magnitude - 0.001f);
        float along = (upper.sqrMagnitude - lower.sqrMagnitude + length * length) / (2f * length);
        float bend = Mathf.Sqrt(Mathf.Max(0f, upper.sqrMagnitude - along * along));
        Vector3 pole = Vector3.Lerp(middle.position, hint, weight) - root.position;
        Vector3 joint = axis * along + Vector3.ProjectOnPlane(pole, axis).normalized * bend;
        root.rotation = Quaternion.FromToRotation(upper, joint) * root.rotation;
        middle.rotation = Quaternion.FromToRotation(end.position - middle.position, axis * length - joint)
            * middle.rotation;
    }
}
