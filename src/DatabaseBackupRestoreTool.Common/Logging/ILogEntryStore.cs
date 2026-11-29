using System;
using System.Collections.Generic;

namespace DatabaseBackupRestoreTool.Common.Logging
{
    /// <summary>Recent log entries kept in memory for the live activity / log viewer.</summary>
    public interface ILogEntryStore
    {
        /// <summary>
        /// Raised for each new entry. Raised on the thread that wrote the log entry, which may be a
        /// background thread: UI subscribers must marshal to the UI thread.
        /// </summary>
        event EventHandler<LogEntry> EntryAdded;

        /// <summary>Returns a snapshot, oldest first.</summary>
        IReadOnlyList<LogEntry> GetEntries();
    }
}
