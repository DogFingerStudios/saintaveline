// AI: Save player movement and resolve the occupied ladder or vehicle after the scene initializes.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SaintAveline.Persistence
{
    public interface ITraversalTarget
    {
        string TraversalId { get; }
        bool TryCapture(FPSMovement movement, TraversalSnapshot state);
        bool TryResume(FPSMovement movement, TraversalSnapshot state);
    }

    public static class TraversalTargets
    {
        private static readonly HashSet<ITraversalTarget> _active = new();

        public static void Register(ITraversalTarget target) => _active.Add(target);
        public static void Unregister(ITraversalTarget target) => _active.Remove(target);

        private static ITraversalTarget Resolve(string id)
        {
            ITraversalTarget match = null;
            foreach (var target in _active)
            {
                if (target.TraversalId != id)
                {
                    continue;
                }
                if (match != null)
                {
                    return null;
                }
                match = target;
            }
            return match;
        }

        internal static void Capture(FPSMovement movement, TraversalSnapshot state)
        {
            foreach (var target in _active)
            {
                if (!target.TryCapture(movement, state))
                {
                    continue;
                }
                if (!Guid.TryParseExact(target.TraversalId, "N", out _) || Resolve(target.TraversalId) != target)
                {
                    throw new InvalidDataException("The occupied vehicle or ladder needs a unique traversal ID.");
                }
                state.TargetId = target.TraversalId;
                return;
            }
        }

        internal static bool Resume(FPSMovement movement, TraversalSnapshot state) =>
            string.IsNullOrEmpty(state.TargetId) || Resolve(state.TargetId)?.TryResume(movement, state) == true;
    }

    [Serializable]
    public sealed class TraversalSnapshot
    {
        public int Version;
        public bool ThirdPerson, Crouching;
        public float VerticalSpeed, JumpTime;
        public Vector3 JumpAway;
        public string TargetId;
        public float LookYaw, LookPitch, Height, Zoom;
        public bool StartedAbove, Cabin;
        public Vector3 VehiclePosition;
        public Quaternion VehicleRotation = Quaternion.identity;

        public void CaptureVehicle(Rigidbody body, float yaw, float pitch)
        {
            if (Version < 2)
            {
                VehiclePosition = body.position;
                VehicleRotation = body.rotation;
            }
            LookYaw = yaw;
            LookPitch = pitch;
        }

        public void PlaceVehicle(Rigidbody body)
        {
            // AI: Session 8 places every vehicle before player traversal. Only old saves carry the driver's pose here.
            if (Version < 2)
            {
                PlaceVehicle(body, VehiclePosition, VehicleRotation);
            }
        }

        internal static void PlaceVehicle(Rigidbody body, Vector3 position, Quaternion rotation)
        {
            // AI: Resume stationary. Never replay the throttle or steering held at save time.
            body.transform.SetPositionAndRotation(position, rotation.normalized);
            body.position = position;
            body.rotation = rotation.normalized;
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }
    }

    internal sealed class TraversalPersistence : JsonPersistent<TraversalSnapshot>
    {
        public override string PersistenceId => "player.traversal";
        private FPSMovement _movement;
        private CameraToggle _camera;
        private Pose _spawn;

        public void Bind(PlayerEntity player)
        {
            _movement = player.GetComponent<FPSMovement>();
            _camera = player.GetComponent<CameraToggle>();
            _spawn = new Pose(player.transform.position, player.transform.rotation);
        }

        protected override TraversalSnapshot Capture()
        {
            var state = new TraversalSnapshot { Version = 2, ThirdPerson = _camera && _camera.ThirdPerson };
            _movement.CaptureTraversal(state);
            TraversalTargets.Capture(_movement, state);
            return state;
        }

        protected override void Validate(TraversalSnapshot state)
        {
            if (state.Version is < 1 or > 2 || (!string.IsNullOrEmpty(state.TargetId) &&
                !Guid.TryParseExact(state.TargetId, "N", out _)) ||
                !float.IsFinite(state.VehiclePosition.sqrMagnitude) ||
                !(Mathf.Abs(Quaternion.Dot(state.VehicleRotation, state.VehicleRotation) - 1f) < .001f) ||
                !float.IsFinite(state.LookYaw) || !(Mathf.Abs(state.LookPitch) <= 90f) ||
                !(state.Height >= 0 && float.IsFinite(state.Height)) || !(state.Zoom >= 0 && state.Zoom <= 11) ||
                !float.IsFinite(state.VerticalSpeed) || !float.IsFinite(state.JumpAway.sqrMagnitude) ||
                !(state.JumpTime >= 0 && state.JumpTime <= .5f))
            {
                throw new InvalidDataException("Invalid player traversal or camera data.");
            }
        }

        protected override void Restore(TraversalSnapshot state)
        {
            if (_camera)
            {
                _camera.SetPerspective(state.ThirdPerson);
            }
            _movement.RestoreTraversal(state);
            if (!TraversalTargets.Resume(_movement, state))
            {
                Debug.LogWarning($"Cannot resume traversal {state.TargetId}. Returning to the player spawn.", _movement);
                _movement.RestorePose(_spawn.position, _spawn.rotation, 0f);
                _movement.RestoreTraversal(new TraversalSnapshot());
            }
        }
    }
}
