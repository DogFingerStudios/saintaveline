// AI: SessionLoad validates the selected revision before a scene change and applies it once at startup.
using System;
using System.IO;

namespace SaintAveline.Persistence
{
    public sealed class SessionLoad
    {
        private readonly GameSession _session;
        private Action _apply;
        private readonly bool _hasPlayer;

        public Guid SlotId { get; }
        public string Scene => _session.Scene;
        public string Name { get; }

        public static SessionLoad PrepareLatest(ISaveRepository storage, string gameplayScene, Func<double> clock)
        {
            // AI: Discovery orders the slots. Run the same preflight as a manual load before accepting one.
            foreach (SaveSlot slot in storage.Discover().Slots)
            {
                try
                {
                    return new SessionLoad(storage, slot, gameplayScene, clock);
                }
                catch (Exception error) when (SaveCatalog.IsReadError(error))
                {
                    // AI: A stale or incompatible slot must not hide an older playable save.
                    continue;
                }
            }
            return null;
        }

        public SessionLoad(ISaveStorage storage, SaveSlot selected, string gameplayScene, Func<double> clock)
        {
            SlotId = selected.Id;
            var data = storage.Read(SlotId);
            if (data.Metadata.Scene != gameplayScene || data.Metadata.Scene != selected.Metadata.Scene)
            {
                throw new InvalidDataException("This save belongs to an unsupported scene.");
            }
            if (data.SavedUtcTicks != selected.SavedUtc.Ticks || data.Metadata.Name != selected.Metadata.Name)
            {
                throw new InvalidDataException("This save changed. Reopen the save list and try again.");
            }

            Name = data.Metadata.Name;
            _session = new GameSession(storage, gameplayScene, clock);
            _hasPlayer = selected.HasPlayer;
            if (_hasPlayer)
            {
                _session.RegisterPlayer();
            }
            else if (selected.HasWorld)
            {
                _session.WithWorld();
            }
            _apply = _session.Manager.PrepareRestore(SlotId, data);
        }

        public GameSession Complete(string scene, PlayerEntity player = null)
        {
            if (scene != Scene || _apply == null)
            {
                throw new InvalidOperationException("No pending restore for this scene.");
            }
            if (_hasPlayer)
            {
                _session.WithPlayer(player);
            }
            var apply = _apply;
            _apply = null;
            apply();
            // AI: Add missing participants after legacy state is applied. Only a later save writes them.
            return !_hasPlayer && player ? _session.WithPlayer(player) : _session;
        }
    }
}
