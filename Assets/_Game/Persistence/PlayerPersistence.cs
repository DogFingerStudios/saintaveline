// AI: Save and validate player pose, health and named waypoints, then restore them on the destination player.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SaintAveline.Persistence
{
    internal sealed class PlayerPersistence : JsonPersistent<PlayerPersistence.State>
    {
        [Serializable]
        internal sealed class Waypoint
        {
            public string Name;
            public int Icon;
            public bool RemoveOnArrival;
            public Vector3 Position;
        }

        [Serializable]
        internal sealed class State
        {
            public int Version;
            public Vector3 Position;
            public Quaternion Rotation;
            public float LookPitch;
            public float Health;
            public float MaxHealth;
            public Waypoint[] Waypoints;
        }

        public override string PersistenceId => "player.body";
        private PlayerEntity _player;
        private FPSMovement _movement;

        public void Bind(PlayerEntity player)
        {
            if (!player || !player.TryGetComponent(out _movement))
            {
                throw new InvalidOperationException("The gameplay scene needs a player with FPSMovement.");
            }
            _player = player;
        }

        protected override State Capture() => new State
        {
            Version = 2,
            Waypoints = CaptureWaypoints(),
            Position = _player.transform.position,
            Rotation = _player.transform.rotation,
            LookPitch = _movement.LookPitch,
            Health = _player.Health,
            MaxHealth = _player.MaxHealth
        };

        private Waypoint[] CaptureWaypoints()
        {
            var points = new Waypoint[_player.LabeledPoints.Count];
            int index = 0;
            foreach (var pair in _player.LabeledPoints)
            {
                var options = _player.OptionsFor(pair.Key);
                points[index++] = new Waypoint
                {
                    Name = pair.Key,
                    Position = pair.Value,
                    Icon = options.Icon,
                    RemoveOnArrival = options.RemoveOnArrival
                };
            }
            return points;
        }

        protected override void Validate(State state)
        {
            float lengthSquared = Quaternion.Dot(state.Rotation, state.Rotation);
            if (state.Version is < 1 or > 2 || !float.IsFinite(state.Position.sqrMagnitude) ||
                !(Mathf.Abs(lengthSquared - 1f) < .001f) || !(Mathf.Abs(state.LookPitch) <= 90f) ||
                !float.IsFinite(state.MaxHealth) || !(state.Health > 0f && state.Health <= state.MaxHealth))
            {
                throw new InvalidDataException("Invalid player position, orientation or health.");
            }
            if (state.Version == 1)
            {
                state.Waypoints = Array.Empty<Waypoint>();
            }
            if (state.Waypoints == null)
            {
                throw new InvalidDataException("Missing player waypoints.");
            }
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var point in state.Waypoints)
            {
                if (point == null || string.IsNullOrWhiteSpace(point.Name) || point.Name != point.Name.Trim() ||
                    point.Icon < 0 || !names.Add(point.Name) || !float.IsFinite(point.Position.sqrMagnitude))
                {
                    throw new InvalidDataException("Invalid or duplicate player waypoint.");
                }
            }
        }

        protected override void Restore(State state)
        {
            _movement.RestorePose(state.Position, state.Rotation.normalized, state.LookPitch);
            _player.RestoreHealth(state.Health, state.MaxHealth);
            var points = _player.LabeledPoints;
            points.Clear();
            _player.WaypointSettings.Clear();
            foreach (var point in state.Waypoints)
            {
                points.Add(point.Name, point.Position);
                _player.WaypointSettings.Add(point.Name, new WaypointOptions(point.Icon, point.RemoveOnArrival));
            }
            if (_player.TryGetComponent<MapLabeler>(out var labeler))
            {
                labeler.SyncMarkers(points);
            }
        }
    }
}
