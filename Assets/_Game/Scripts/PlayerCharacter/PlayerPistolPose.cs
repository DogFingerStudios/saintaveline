// AI: Coordinate pistol pose, shot requests, reloads and empty magazine feedback.
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(125)]
[DisallowMultipleComponent]
public sealed class PlayerPistolPose : MonoBehaviour
{
    // AI: Wrist locations in the Gambry pistol's local frame, in metres.
    private static readonly Vector3 _rightGrip = new Vector3(0.034f, -0.065f, -0.158f);
    private static readonly Vector3 _leftGrip = new Vector3(-0.055f, -0.086f, -0.145f);

    private Animator _animator;
    private PlayerEntity _player;
    private CameraToggle _cameras;
    private FPSMovement _movement;
    private Transform _view;
    private Transform _socket;
    private Transform _rightHand;
    private Transform _leftHand;
    private Quaternion _gripRotation;
    private int _gripFrame = -1;
    private Transform _hips;
    private Transform _upperChest;
    private Transform _head;
    private Transform _rightElbow;
    private Transform _leftElbow;
    private float _crouchBlend;
    private Transform _rightShoulder;
    private Transform _leftShoulder;
    private Quaternion _rightPalm;
    private Quaternion _leftPalm;
    private int _layer;
    private Pistol1Entity _pistol;
    private bool _inHand;
    private bool _onLadder;
    private float _lightDraw;
    private float _lightYaw;
    private float _hintUntil;
    private string _ladderHint;
    public string LadderHint => Time.time < _hintUntil ? _ladderHint : null;

    private void ShowHint(string message)
    {
        _hintUntil = Time.time + 1.2f;
        _ladderHint = message;
    }

    private bool _stowed;
    private float _aim;
    private float _draw;
    private int _holsterSlot = -1;
    private bool _shotPending;
    private float _reloadPose;
    private PistolGrip _rightFingers;
    private PistolGrip _leftFingers;
    private float _support;
    private Vector3 _carry;
    private float _pitch;
    private readonly List<Renderer> _hidden = new();

    public void Bind(Animator animator, Transform view, FPSMovement movement)
    {
        _animator = animator;
        _layer = animator.GetLayerIndex("Pistol IK");
        _movement = movement;
        _view = view;
        _player = movement.GetComponent<PlayerEntity>();
        _cameras = movement.GetComponent<CameraToggle>();
        _hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        _upperChest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
        _head = animator.GetBoneTransform(HumanBodyBones.Head);
        _rightElbow = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        _leftElbow = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        _rightShoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        _leftShoulder = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);

        _rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        _leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        _rightPalm = PistolGrip.PalmFrame(animator, _rightHand, true);
        _leftPalm = PistolGrip.PalmFrame(animator, _leftHand, false);
        _rightFingers = new PistolGrip(animator, _rightHand, _rightPalm, true);
        _leftFingers = new PistolGrip(animator, _leftHand, _leftPalm, false);
        _socket = new GameObject("Pistol Grip").transform;
        _socket.SetParent(_rightHand, false);
        _socket.localPosition = _rightPalm * -_rightGrip;
    }

    public void RequestShot(Pistol1Entity pistol)
    {
        if (pistol == _pistol && !pistol.IsFiring && !pistol.Reloading && _holsterSlot < 0)
        {
            if (!pistol.Ammunition.CanFire)
            {
                BottomTypewriter.Instance?.Enqueue(pistol.SpareRounds > 0 ? "Press T to reload" : "Out of ammunition");
                return;
            }
            _shotPending = true;
        }
    }

    public void RequestReload(Pistol1Entity pistol)
    {
        if (!_movement.Climber.Attached && pistol == _pistol && !_shotPending && _holsterSlot < 0)
        {
            pistol.BeginReload();
        }
    }

    public bool TryHolster(int slot)
    {
        if (!_inHand || !_pistol || _player.EquippedItem != _pistol || !_player.Inventory[slot])
        {
            return false;
        }
        _shotPending = false;
        _pistol.CancelReload();
        _holsterSlot = slot;
        return true;
    }

    private void Update()
    {
        var pistol = _player.EquippedItem as Pistol1Entity;
        bool playing = InputManager.Instance.CurrentState == InputState.Gameplay &&
            _cameras.OnFoot && Cursor.lockState == CursorLockMode.Locked;
        if (!playing)
        {
            _shotPending = false;
            _holsterSlot = -1;
        }

        float dt = Time.deltaTime;
        if (_holsterSlot >= 0 && pistol && pistol == _pistol && _cameras.ThirdPerson)
        {
            _draw = Mathf.MoveTowards(_draw, 0f, dt / 0.24f);
            if (_draw <= 0f)
            {
                _player.ToggleEquippedItem(_holsterSlot);
                _holsterSlot = -1;
                pistol = _player.EquippedItem as Pistol1Entity;
            }
        }

        _onLadder = _movement.Climber.Holding;
        if (!_onLadder || !pistol)
        {
            _hintUntil = 0f;
        }
        if (!_onLadder || _player.EquippedItem is not FlashlightEntity)
        {
            _lightDraw = 0f;
            _lightYaw = 0f;
        }
        bool inHand = pistol && _cameras.OnFoot && (_cameras.ThirdPerson || _onLadder);
        bool hide = pistol && !_cameras.OnFoot;
        if (pistol != _pistol || inHand != _inHand || hide != _stowed)
        {
            SetAttachment(pistol, inHand, hide);
        }

        if (pistol && playing)
        {
            pistol.UpdateReload(dt);
        }
        bool sighted = playing && inHand && !pistol.Reloading && _holsterSlot < 0 && Input.GetMouseButton(1);
        if (_onLadder && (_shotPending || sighted) && !WithinLadderAim(_movement.LookYaw, _movement.LookPitch))
        {
            _shotPending = false;
            sighted = false;
            ShowHint("Outside aiming range");
        }
        _cameras.UpdatePistolAim(sighted && _cameras.ThirdPerson);
        _crouchBlend = Mathf.MoveTowards(_crouchBlend, _movement.isCrouching ? 1f : 0f, dt / 0.18f);
        if (!_inHand)
        {
            return;
        }

        if (_holsterSlot < 0)
        {
            _draw = Mathf.MoveTowards(_draw, 1f, dt / 0.26f);
        }
        bool moving = _movement.PlanarVelocity.sqrMagnitude > 0.01f;
        bool crouch = _movement.isCrouching;
        bool sprint = moving && _movement.Sprinting && !crouch;
        bool raised = _holsterSlot < 0 && !pistol.Reloading &&
            (_shotPending || pistol.IsFiring || sighted || (pistol.IsRaised && !sprint));
        _aim = Mathf.MoveTowards(_aim, raised ? 1f : 0f, dt * (raised ? 14f : 5f));
        _support = Mathf.MoveTowards(_support, crouch || raised || pistol.Reloading ? 1f : 0f, dt * 10f);
        _reloadPose = Mathf.MoveTowards(_reloadPose, pistol.Reloading && pistol.ReloadProgress < 0.83f ? 1f : 0f, dt * 6f);

        // AI: Offsets from the animated shoulder midpoint follow the player's stance and stride.
        Vector3 target = new Vector3(0.32f, -0.51f, 0.09f);
        float pitch = 66f;
        if (crouch)
        {
            target = new Vector3(0.065f, -0.18f, 0.35f);
            pitch = 23f;
        }
        else if (sprint)
        {
            target = new Vector3(0.34f, -0.41f, 0.21f);
            pitch = 52f;
        }
        else if (moving)
        {
            target = new Vector3(0.19f, -0.27f, 0.35f);
            pitch = 32f;
        }

        float blend = 1f - Mathf.Exp(-14f * dt);
        _carry = Vector3.Lerp(_carry, target, blend);
        _pitch = Mathf.Lerp(_pitch, pitch, blend);
    }

    private void SetAttachment(Pistol1Entity pistol, bool inHand, bool hide)
    {
        foreach (var mesh in _hidden)
        {
            if (mesh)
            {
                mesh.forceRenderingOff = false;
            }
        }
        _hidden.Clear();

        // AI: Inventory and drop actions already reparent a removed item. Leave it where they placed it.
        _shotPending = false;
        _holsterSlot = -1;
        _draw = _pistol == pistol ? 1f : 0f;
        _reloadPose = 0f;
        _pistol = pistol;
        _inHand = inHand;
        _stowed = hide;
        // AI: The ladder pose owns the supporting arm, even while the pistol is raised.
        _animator.SetLayerWeight(_layer, inHand && !_onLadder ? 1f : 0f);
        _aim = 0f;
        _support = 0f;
        _carry = new Vector3(0.32f, -0.51f, 0.09f);
        _pitch = 66f;
        if (!pistol)
        {
            return;
        }

        if (inHand)
        {
            // AI: Cancel the camera mount's item rotation without changing the pistol's saved equip pose.
            _socket.localRotation = _rightPalm * Quaternion.Inverse(Quaternion.Euler(pistol.ItemData.EquippedRotation));
        }
        pistol.transform.SetParent(inHand ? _socket : _player.EquippedItemPos, false);
        pistol.SetInHand(inHand);

        if (hide)
        {
            foreach (var mesh in pistol.GetComponentsInChildren<Renderer>())
            {
                if (!mesh.forceRenderingOff)
                {
                    mesh.forceRenderingOff = true;
                    _hidden.Add(mesh);
                }
            }
        }
    }

    private void OnAnimatorIK(int layerIndex)
    {
        if (_onLadder || !_inHand || layerIndex != _layer || !_pistol)
        {
            return;
        }

        Vector3 centre = (_rightShoulder.position + _leftShoulder.position) * 0.5f;
        Quaternion body = _movement.transform.rotation;
        float draw = Mathf.SmoothStep(0f, 1f, _draw);
        float aim = _aim * draw;
        // AI: Draw from the animated hip, lifting the barrel clear before turning it forward.
        Vector3 hip = _hips.position + body * new Vector3(0.255f, 0.04f, -0.07f);
        Vector3 carry = Vector3.Lerp(hip, centre + body * _carry, draw);
        carry += body * new Vector3(0.045f, 0.13f, 0f) * Mathf.Sin(draw * Mathf.PI);
        Vector3 extended = _view.rotation * new Vector3(0.12f, 0.125f, 0.45f);
        Vector3 wrist = Vector3.Lerp(carry, centre + extended, aim);
        Quaternion ready = body * Quaternion.Euler(Mathf.Lerp(85f, _pitch, draw), 0f, 0f);
        Quaternion rotation = ready;
        if (aim > 0f)
        {
            rotation = Quaternion.Slerp(ready, SightRotation(wrist), aim);
        }

        wrist = Vector3.Lerp(wrist, centre + body * new Vector3(0.11f, -0.12f, 0.31f), _reloadPose);
        rotation = Quaternion.Slerp(rotation, body * Quaternion.Euler(-18f, -12f, -30f), _reloadPose);
        wrist -= rotation * Vector3.forward * (0.045f * _pistol.Recoil);
        rotation *= Quaternion.Euler(-12f * _pistol.Recoil, 0f, 0f);

        _gripRotation = rotation;
        _gripFrame = Time.frameCount;
        Vector3 support = _reloadPose > 0f
            ? Vector3.Lerp(_leftGrip, _pistol.MagazineGrip, _reloadPose) : _leftGrip;
        SetArm(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, wrist,
            rotation * Quaternion.Inverse(_rightPalm), centre + body * new Vector3(0.42f, -0.4f, 0f), 1f);
        SetArm(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, wrist + rotation * (support - _rightGrip),
            rotation * Quaternion.Euler(0f, 15f, 0f) * Quaternion.Inverse(_leftPalm),
            centre + body * new Vector3(-0.42f, -0.4f, 0f), _support * draw);
    }

    private Quaternion SightRotation(Vector3 wrist)
    {
        Vector3 direction = _pistol.CrosshairTarget(Camera.main) - wrist;
        if (Vector3.Dot(direction, _view.forward) < 0.45f)
        {
            return _view.rotation;
        }

        // AI: Aim the barrel axis through the target, accounting for the grip below the bore.
        Vector3 bore = _pistol.LocalMuzzle - _rightGrip;
        bore.z = 0f;
        Quaternion sight = Quaternion.LookRotation(direction, _view.up);
        return Quaternion.FromToRotation(direction, direction - sight * bore) * sight;
    }

    private void AlignCrouchedAim(float weight)
    {
        // AI: The crouch clips turn the right shoulder back. Square the chest while retaining the gaze.
        Transform body = _movement.transform;
        Vector3 span = Vector3.ProjectOnPlane(_rightShoulder.position - _leftShoulder.position, body.up);
        float yaw = Mathf.Clamp(Vector3.SignedAngle(span, body.right, body.up), -55f, 55f);
        Quaternion gaze = _head.rotation;
        _upperChest.rotation = Quaternion.AngleAxis(yaw * weight, body.up) * _upperChest.rotation;
        _head.rotation = gaze;

        // AI: Keep the forearms below the face even when the barrel points steeply upward.
        Vector3 centre = (_rightShoulder.position + _leftShoulder.position) * 0.5f;
        float pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, _view.localEulerAngles.x), -16f, 50f);
        Quaternion reach = body.rotation * Quaternion.Euler(pitch, 0f, 0f);
        Vector3 offset = new Vector3(0.165f, 0.015f, 0.415f - 0.045f * _pistol.Recoil);
        Vector3 wrist = centre + reach * offset;
        Quaternion grip = SightRotation(wrist) * Quaternion.Euler(-12f * _pistol.Recoil, 0f, 0f);
        _gripRotation = Quaternion.Slerp(_gripRotation, grip, weight);

        // AI: Re-solve from the corrected shoulders after Unity's IK pass, keeping both hands on one grip.
        TwoBoneIK.Solve(_rightShoulder, _rightElbow, _rightHand, wrist,
            centre + body.rotation * new Vector3(0.48f, -0.38f, 0.12f), weight);
        TwoBoneIK.Solve(_leftShoulder, _leftElbow, _leftHand, wrist + grip * (_leftGrip - _rightGrip),
            centre + body.rotation * new Vector3(-0.4f, -0.4f, 0.14f), weight * _support);
    }

    private const float _maxYaw = 100f;
    private const float _upLimit = 55f;
    private const float _downLimit = 65f;

    public static bool WithinLadderAim(float yaw, float pitch)
    {
        return Mathf.Abs(yaw) <= _maxYaw && pitch >= -_upLimit && pitch <= _downLimit;
    }

    // AI: Run after LadderPose. The right arm blends from its current rung while the other limbs stay planted.
    private void PoseLadderItem(FlashlightEntity light)
    {
        Transform body = _movement.transform;
        float yaw = Mathf.Clamp(_movement.LookYaw, -_maxYaw, _maxYaw);
        float pitch = Mathf.Clamp(_movement.LookPitch, -_upLimit, _downLimit);
        if (light)
        {
            // AI: Keep the beam from flipping between shoulders when the orbit crosses 180 degrees.
            _lightYaw = Mathf.MoveTowards(_lightYaw, yaw, Time.deltaTime * 320f);
            yaw = _lightYaw;
        }
        Quaternion gaze = body.rotation * Quaternion.Euler(pitch, yaw, 0f);
        float draw = Mathf.SmoothStep(0f, 1f, light ? _lightDraw : _draw);
        float aim = light ? 1f : Mathf.SmoothStep(0f, 1f, _aim);
        float recoil = light ? 0f : _pistol.Recoil;
        Vector3 shoulder = _rightShoulder.position;
        Vector3 ready = shoulder + body.rotation * new Vector3(0.24f, -0.34f, 0.14f);
        Vector3 reach = shoulder + gaze * new Vector3(0.045f, 0.055f, 0.41f - 0.045f * recoil);
        // AI: Keep the wrist outside the mast and in front of the chest when reaching across the body.
        Vector3 local = body.InverseTransformPoint(reach);
        local.z = Mathf.Clamp(local.z, 0.18f, _movement.Climber.Rail.Reach - 0.10f);
        Vector3 target = Vector3.Lerp(ready, body.TransformPoint(local), aim);
        Vector3 hint = shoulder + body.rotation * new Vector3(0.5f, -0.32f, -0.15f);
        Quaternion start = _rightHand.rotation;
        TwoBoneIK.Solve(_rightShoulder, _rightElbow, _rightHand, target, hint, draw);
        Quaternion rotation = gaze;
        if (!light)
        {
            Quaternion carry = body.rotation * Quaternion.Euler(59f, 25f, 0f);
            rotation = Quaternion.Slerp(carry, SightRotation(_rightHand.position), aim)
                * Quaternion.Euler(-12f * recoil, 0f, 0f);
        }
        _rightHand.rotation = Quaternion.Slerp(start, rotation * Quaternion.Inverse(_rightPalm), draw);
        _rightFingers.Apply(draw, recoil);
        if (light)
        {
            // AI: Use the beam's authored local axis rather than the camera mount's rotation.
            Transform item = light.transform;
            if (item.parent != _rightHand)
            {
                item.SetParent(_rightHand, true);
            }
            item.localPosition = _rightPalm * new Vector3(-0.025f, 0.015f, 0.085f);
            item.localRotation = _rightPalm * Quaternion.Inverse(light.FlashlightLight.transform.localRotation);
        }
    }

    private void LateUpdate()
    {
        if (_onLadder && _player.EquippedItem is FlashlightEntity light)
        {
            _lightDraw = Mathf.MoveTowards(_lightDraw, 1f, Time.deltaTime / 0.24f);
            PoseLadderItem(light);
            return;
        }
        if (!_pistol || _player.EquippedItem != _pistol || !_cameras.OnFoot)
        {
            return;
        }
        if (_onLadder)
        {
            PoseLadderItem(null);
        }
        else if (_inHand)
        {
            // AI: IK solves arm reach. Align the actual palms after the humanoid solver and camera blend.
            if (_gripFrame == Time.frameCount)
            {
                if (_aim >= 1f && _draw >= 1f && _reloadPose == 0f)
                {
                    _gripRotation = SightRotation(_rightHand.position) * Quaternion.Euler(-12f * _pistol.Recoil, 0f, 0f);
                }
                float crouchedAim = _crouchBlend * _aim * _draw * (1f - _reloadPose);
                if (crouchedAim > 0f)
                {
                    AlignCrouchedAim(Mathf.SmoothStep(0f, 1f, crouchedAim));
                }
                _rightHand.rotation = _gripRotation * Quaternion.Inverse(_rightPalm);
                Quaternion support = _gripRotation * Quaternion.Euler(0f, 15f, 0f) * Quaternion.Inverse(_leftPalm);
                _leftHand.rotation = Quaternion.Slerp(_leftHand.rotation, support, _support * _draw);
            }
            _rightFingers.Apply(1f, _pistol.Recoil);
            _leftFingers.Apply(_support * Mathf.SmoothStep(0f, 1f, _draw), 0f);
        }
        // AI: Sample the final muzzle and lens after humanoid IK and Cinemachine have both run.
        if (_shotPending && (!_inHand || (_draw >= 1f && _aim >= 1f)))
        {
            _shotPending = false;
            if (_onLadder && (!_movement.Climber.Holding || !WithinLadderAim(_movement.LookYaw, _movement.LookPitch)))
            {
                return;
            }
            if (_onLadder && _pistol.MuzzleBlocked(_player.transform.position))
            {
                ShowHint("Muzzle blocked");
                return;
            }
            if (InputManager.Instance.CanAttack)
            {
                _pistol.Attack();
            }
        }
    }

    private void SetArm(AvatarIKGoal goal, AvatarIKHint elbow, Vector3 wrist, Quaternion rotation,
        Vector3 hint, float weight)
    {
        _animator.SetIKPositionWeight(goal, weight);
        _animator.SetIKRotationWeight(goal, weight);
        _animator.SetIKHintPositionWeight(elbow, weight);
        _animator.SetIKPosition(goal, wrist);
        _animator.SetIKRotation(goal, rotation);
        _animator.SetIKHintPosition(elbow, hint);
    }
}
