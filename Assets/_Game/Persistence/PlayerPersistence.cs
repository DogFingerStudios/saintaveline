// AI: Validate player data before loading and bind it to the destination player at startup.
using System;
using System.IO;
using UnityEngine;

namespace SaintAveline.Persistence
{
    internal sealed class PlayerPersistence : JsonPersistent<PlayerPersistence.State>
    {
        [Serializable]
        internal sealed class State
        {
            public int Version;
            public Vector3 Position;
            public Quaternion Rotation;
            public float LookPitch;
            public float Health;
            public float MaxHealth;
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
            Version = 1,
            Position = _player.transform.position,
            Rotation = _player.transform.rotation,
            LookPitch = _movement.LookPitch,
            Health = _player.Health,
            MaxHealth = _player.MaxHealth
        };

        protected override void Validate(State state)
        {
            float lengthSquared = Quaternion.Dot(state.Rotation, state.Rotation);
            if (state.Version != 1 || !float.IsFinite(state.Position.sqrMagnitude) ||
                !(Mathf.Abs(lengthSquared - 1f) < .001f) || !(Mathf.Abs(state.LookPitch) <= 90f) ||
                !float.IsFinite(state.MaxHealth) || !(state.Health > 0f && state.Health <= state.MaxHealth))
            {
                throw new InvalidDataException("Invalid player position, orientation or health.");
            }
        }

        protected override void Restore(State state)
        {
            _movement.RestorePose(state.Position, state.Rotation.normalized, state.LookPitch);
            _player.RestoreHealth(state.Health, state.MaxHealth);
        }
    }
}
