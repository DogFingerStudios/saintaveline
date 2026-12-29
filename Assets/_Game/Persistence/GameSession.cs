// AI: GameSession registers elapsed playtime and optional world state with its own save manager.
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

            internal bool HasWorld => Version == 2;

            internal void Validate()
            {
                if ((Version != 1 && !HasWorld) || !(PlaytimeSeconds >= 0 && PlaytimeSeconds < TimeSpan.MaxValue.TotalSeconds))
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
        private bool _hasWorld;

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
            if (!_hasWorld)
            {
                WorldPersistence.Register(Manager);
                _hasWorld = true;
            }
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

        protected override State Capture() => new State { Version = _hasWorld ? 2 : 1, PlaytimeSeconds = PlaytimeSeconds };

        protected override void Validate(State state)
        {
            state.Validate();
            if (state.HasWorld != _hasWorld)
            {
                throw new InvalidDataException("The session and world sections do not match.");
            }
        }

        protected override void Restore(State state)
        {
            _previous = state.PlaytimeSeconds;
            _started = _clock();
        }
    }
}
