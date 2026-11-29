using System;
using DatabaseBackupRestoreTool.Business.Models;

namespace DatabaseBackupRestoreTool.Business.Interfaces
{
    /// <summary>Thread-safe holder of the current <see cref="SessionState"/> (singleton).</summary>
    public interface IAppSessionContext
    {
        /// <summary>Raised after every update, possibly on a background thread.</summary>
        event EventHandler Changed;

        /// <summary>Returns a copy of the current state; modifying it has no effect.</summary>
        SessionState GetSnapshot();

        /// <summary>Applies <paramref name="mutation"/> atomically and raises <see cref="Changed"/>.</summary>
        void Update(Action<SessionState> mutation);
    }
}
