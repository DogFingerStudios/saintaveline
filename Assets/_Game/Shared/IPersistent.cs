// AI: IPersistent lets a game system capture JSON and prepare a validated restore without changing live state.
using System;

namespace SaintAveline.Shared
{
    public interface IPersistent
    {
        string PersistenceId { get; }
        string CaptureState();
        Action PrepareRestore(string json);
    }
}
