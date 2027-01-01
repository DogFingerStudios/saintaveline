// AI: Register the save participants required by each session version and bind them to the gameplay scene.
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
                if (Version < 1 || Version > CurrentVersion || !(PlaytimeSeconds >= 0 && PlaytimeSeconds < TimeSpan.MaxValue.TotalSeconds))
                {
                    throw new InvalidDataException("Invalid session version or playtime.");
                }
            }
        }

        internal const int CurrentVersion = 9;
        internal const string InventoryId = "player.inventory";
        public const string SectionId = "game.session";
        public override string PersistenceId => SectionId;
        public SaveManager Manager { get; }
        public string Scene { get; }
        private readonly Func<double> _clock;
        private double _started;
        private double _previous;
        private int _version = 1;
        private PlayerPersistence _player;
        private InventoryPersistence _inventory;
        private TraversalPersistence _traversal;
        private NPCPersistence _npcs;
        private WorldObjects _objects;
        private VehiclePersistence _vehicles;
        private WorldItems _items;

        public GameSession(ISaveStorage storage, string scene, Func<double> clock)
        {
            Scene = scene;
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _started = _clock();
            Manager = new SaveManager(storage);
            Manager.Register(this);
        }

        // AI: Register only the sections required by the saved revision during preflight.
        internal void RegisterSections(int version)
        {
            if (_version < 2 && version >= 2)
            {
                WorldPersistence.Register(Manager);
            }
            if (_version < 3 && version >= 3)
            {
                _player = new PlayerPersistence();
                Manager.Register(_player);
            }
            if (_version < 4 && version >= 4)
            {
                _inventory = new InventoryPersistence(InventoryId);
                Manager.Register(_inventory);
            }
            if (_version < 5 && version >= 5)
            {
                _traversal = new TraversalPersistence();
                Manager.Register(_traversal);
            }
            if (_version < 6 && version >= 6)
            {
                _npcs = new NPCPersistence();
                Manager.Register(_npcs);
            }
            if (_version < 7 && version >= 7)
            {
                _objects = new WorldObjects();
                Manager.Register(_objects);
            }
            if (_version < 8 && version >= 8)
            {
                _vehicles = new VehiclePersistence();
                Manager.Register(_vehicles);
            }
            if (_version < 9 && version >= 9)
            {
                _items = new WorldItems();
                Manager.Register(_items);
            }
            _version = Math.Max(_version, version);
        }

        public GameSession WithWorld()
        {
            RegisterSections(2);
            return this;
        }

        public GameSession WithPlayer(PlayerEntity player)
        {
            RegisterSections(CurrentVersion);
            _player.Bind(player);
            _inventory.Bind(player);
            _traversal.Bind(player);
            _npcs.Bind(player);
            player.Discoveries = new MapDiscoveryTracker();
            _objects.Bind(player);
            _vehicles.Bind(player);
            _items.Bind(player);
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
