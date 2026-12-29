// AI: GameSession registers elapsed playtime and optional world and player state with its own save manager.
using System;
using System.IO;

namespace SaintAveline.Persistence
{
    public sealed class GameSession : JsonPersistent<GameSession.State>
    {
        [Serializable]
        public sealed class State
        {
            public int Version;
            public double PlaytimeSeconds;

            internal bool HasWorld => Version >= 2;
            internal bool HasPlayer => Version >= 3;

            internal void Validate()
            {
                if (Version < 1 || Version > 3 || !(PlaytimeSeconds >= 0 && PlaytimeSeconds < TimeSpan.MaxValue.TotalSeconds))
                {
                    throw new InvalidDataException("Invalid session version or playtime.");
                }
            }
        }

        public const string SectionId = "game.session";
        public override string PersistenceId => SectionId;
        public SaveManager Manager { get; }
        public string Scene { get; }
        private readonly Func<double> _clock;
        private double _started;
        private double _previous;
        private int _version = 1;
        private PlayerPersistence _player;

        public GameSession(ISaveStorage storage, string scene, Func<double> clock)
        {
            Scene = scene;
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _started = _clock();
            Manager = new SaveManager(storage);
            Manager.Register(this);
        }

        public GameSession WithWorld()
        {
            if (_version < 2)
            {
                WorldPersistence.Register(Manager);
                _version = 2;
            }
            return this;
        }

        internal void RegisterPlayer()
        {
            WithWorld();
            if (_player == null)
            {
                _player = new PlayerPersistence();
                Manager.Register(_player);
                _version = 3;
            }
        }

        public GameSession WithPlayer(PlayerEntity player)
        {
            RegisterPlayer();
            _player.Bind(player);
            return this;
        }

        public double PlaytimeSeconds => _previous + (_clock() - _started);

        public Guid Save(string name, SaveKind kind = SaveKind.Manual, string previewJpeg = null)
        {
            return Manager.Save(new SaveMetadata(name, Scene, kind, previewJpeg));
        }

        public Guid Overwrite(SaveSlot slot, string previewJpeg = null)
        {
            if (slot == null)
            {
                throw new ArgumentNullException(nameof(slot));
            }
            Manager.Save(slot.Id, new SaveMetadata(slot.Metadata.Name, Scene, slot.Metadata.Kind, previewJpeg));
            return slot.Id;
        }

        protected override State Capture() => new State { Version = _version, PlaytimeSeconds = PlaytimeSeconds };

        protected override void Validate(State state)
        {
            state.Validate();
            if (state.Version != _version)
            {
                throw new InvalidDataException("The session and registered sections do not match.");
            }
        }

        protected override void Restore(State state)
        {
            _previous = state.PlaytimeSeconds;
            _started = _clock();
        }
    }
}
