using System;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Data.SqlServer;

namespace DatabaseBackupRestoreTool.Business.Interfaces
{
    /// <summary>The currently established target connection (singleton). Used by every later module.</summary>
    public interface IActiveConnectionContext
    {
        /// <summary>Raised when a connection is established, switched or closed (any thread).</summary>
        event EventHandler Changed;

        /// <summary>The active connection, or null when not connected.</summary>
        ActiveConnection Current { get; }

        bool IsConnected { get; }

        void Set(ActiveConnection connection);

        void Clear();

        /// <summary>
        /// Builds a connection string for the active connection, decrypting the password only for this call.
        /// Never log or display the returned value.
        /// </summary>
        /// <exception cref="InvalidOperationException">No connection is active.</exception>
        string BuildConnectionString(ConnectionPurpose purpose);
    }
}
