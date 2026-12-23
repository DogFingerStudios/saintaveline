using UnityEngine;

// AI: Use the same humanoid bones and post-animation solver as the two-handed pistol pose.
internal sealed class LadderPose
{
    private readonly Transform _hips;
    private readonly Transform _chest;
    private readonly Transform _head;
    private float _turn;
    private float _tilt;
    private readonly Side _left;
    private readonly Side _right;

    public LadderPose(Animator animator, Transform body)
    {
        _head = animator.GetBoneTransform(HumanBodyBones.Head);
        _hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        _chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        _left = new Side(animator, body, false);
        _right = new Side(animator, body, true);
    }

    public void Apply(LadderClimber climber, float yaw, float pitch)
    {
        float weight = climber.Weight;
        if (weight <= 0f)
        {
            return;
        }

        Ladder ladder = climber.Rail;
        Vector3 forward = ladder.Forward;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        float cycle = climber.Height / ladder.Spacing;
        float sway = Mathf.Sin(cycle * Mathf.PI);
        float pull = Mathf.Sin(climber.Lip * Mathf.PI);
        _hips.position += weight * (right * (0.045f * sway) + forward * 0.035f
            - Vector3.up * (0.055f + pull * 0.16f));
        // AI: Fade the turn at the back of a full orbit so the neck never snaps across 360 degrees.
        float rear = Mathf.InverseLerp(150f, 180f, Mathf.Abs(yaw));
        float target = Mathf.Clamp(yaw, -92f, 92f) * (1f - rear);
        _turn = Mathf.MoveTowards(_turn, target, 320f * Time.deltaTime);
        _tilt = Mathf.MoveTowards(_tilt, Mathf.Clamp(pitch, -60f, 52f), 250f * Time.deltaTime);
        float twist = weight * _turn;
        float tilt = weight * _tilt;
        if (_chest)
        {
            _chest.rotation = Quaternion.AngleAxis(twist * 0.24f + weight * sway * 7f, Vector3.up)
                * Quaternion.AngleAxis(weight * (8f + pull * 16f) + tilt * 0.18f, right) * _chest.rotation;
        }
        // AI: Solve the arms after the chest twist to preserve both grips.
        Vector3 headRight = Quaternion.AngleAxis(twist, Vector3.up) * right;
        _head.rotation = Quaternion.AngleAxis(tilt * 0.82f, headRight)
            * Quaternion.AngleAxis(twist * 0.76f, Vector3.up) * _head.rotation;
        _left.Apply(climber, cycle, right);
        _right.Apply(climber, cycle, right);
    }

    private sealed class Side
    {
        private readonly int _sign;
        private readonly Transform _shoulder;
        private readonly Transform _elbow;
        private readonly Transform _hand;
        private readonly Transform _thigh;
        private readonly Transform _knee;
        private readonly Transform _foot;
        private readonly Quaternion _sole;
        private readonly Quaternion _palm;
        private readonly PistolGrip _fingers;

        public Side(Animator animator, Transform body, bool right)
        {
            _sign = right ? 1 : -1;
            _shoulder = animator.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
            _elbow = animator.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
            _hand = animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            _thigh = animator.GetBoneTransform(right ? HumanBodyBones.RightUpperLeg : HumanBodyBones.LeftUpperLeg);
            _knee = animator.GetBoneTransform(right ? HumanBodyBones.RightLowerLeg : HumanBodyBones.LeftLowerLeg);
            _foot = animator.GetBoneTransform(right ? HumanBodyBones.RightFoot : HumanBodyBones.LeftFoot);
            _sole = Quaternion.Inverse(body.rotation) * _foot.rotation;
            _palm = PistolGrip.PalmFrame(animator, _hand, right);
            _fingers = new PistolGrip(animator, _hand, _palm, right);
        }

        // AI: Each limb rests for one rung of body travel, then advances two rungs.
        // AI: Sampling by height keeps contacts reversible on direction changes.
        private static float Plant(float cycle, int offset, out float swing)
        {
            float phase = Mathf.Repeat(cycle - offset, 2f);
            float t = Mathf.SmoothStep(0f, 1f, phase - 1f);
            swing = 4f * t * (1f - t);
            return cycle - phase + 1f + 2f * t;
        }

        public void Apply(LadderClimber climber, float cycle, Vector3 right)
        {
            Ladder ladder = climber.Rail;
            float weight = climber.Weight;
            Vector3 forward = ladder.Forward;
            Quaternion facing = Quaternion.LookRotation(forward);
            Vector3 side = right * _sign;
            int offset = _sign > 0 ? 1 : 0;
            float grip = Plant(cycle, offset, out float reach) * ladder.Spacing
                + Mathf.Round(1.5f / ladder.Spacing) * ladder.Spacing;
            // AI: A stop can happen halfway through a reach. Settle the supporting hand on a rung.
            if (climber.Holding && _sign < 0)
            {
                grip = Mathf.Round(grip / ladder.Spacing) * ladder.Spacing;
                reach = 0f;
            }
            float step = Plant(cycle, 1 - offset, out float lift) * ladder.Spacing;
            float rail = Mathf.InverseLerp(ladder.Height - ladder.Spacing, ladder.Height + ladder.Spacing, grip);
            float rise = Mathf.SmoothStep(0f, 1f, climber.Lip / 0.53f);
            float across = 1f - weight;
            Vector3 wrist = ladder.Bottom + Vector3.up * (Mathf.Min(grip + rise * 0.65f, ladder.Height + 1.09f) - 0.045f)
                + forward * (ladder.Reach - 0.09f - 0.085f * reach) + side * Mathf.Lerp(0.215f, 0.405f, rail);
            Quaternion handRotation = facing * Quaternion.Euler(-24f, 0f, _sign * (90f - 90f * rail))
                * Quaternion.Inverse(_palm);
            Quaternion start = _hand.rotation;
            TwoBoneIK.Solve(_shoulder, _elbow, _hand, wrist,
                _shoulder.position + side * 0.42f - Vector3.up * 0.36f - forward * 0.12f, weight);
            _hand.rotation = Quaternion.Slerp(start, handRotation, weight);
            _fingers.Apply(weight, 0f);

            Vector3 ankle = ladder.Bottom + Vector3.up * (Mathf.Max(step, ladder.Spacing) + 0.15f)
                + side * 0.16f + forward * (ladder.Reach - 0.155f - 0.115f * lift);
            if (climber.Lip > 0f)
            {
                // AI: Lead with the right knee and follow with the trailing boot once above the lip.
                float plant = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(
                    _sign > 0 ? 0f : 0.18f, _sign > 0 ? 0.51f : 0.72f, climber.Lip));
                Vector3 landing = ladder.Top + side * 0.16f + forward * (0.78f + 0.52f * across)
                    + Vector3.up * 0.15f;
                ankle = Vector3.Lerp(ankle, landing, plant)
                    + Vector3.up * (0.31f * Mathf.Sin(plant * Mathf.PI));
            }
            Quaternion footRotation = _foot.rotation;
            TwoBoneIK.Solve(_thigh, _knee, _foot, ankle,
                _thigh.position + forward * 0.54f + side * 0.23f, weight);
            _foot.rotation = Quaternion.Slerp(footRotation, facing * _sole, weight);
        }
    }
}
