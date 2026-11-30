using System;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Data.GitHub;

namespace DatabaseBackupRestoreTool.Business.Interfaces
{
    /// <summary>The repository / branch / folder selection in use (singleton). Used by Phase 4 to download scripts.</summary>
    public interface IActiveRepositoryContext
    {
        /// <summary>Raised when the selection changes or is refreshed (any thread).</summary>
        event EventHandler Changed;

        ActiveRepository Current { get; }

        bool HasRepository { get; }

        void Set(ActiveRepository repository);

        void Clear();

        /// <summary>API context for the active repository, decrypting the token only for this call. Never log it.</summary>
        /// <exception cref="InvalidOperationException">No repository is active.</exception>
        GitApiContext CreateApiContext();
    }
}
