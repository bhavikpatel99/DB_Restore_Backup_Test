using System;

namespace DatabaseBackupRestoreTool.Common.Logging
{
    /// <summary>A rendered, already-masked log entry for display in the UI.</summary>
    public sealed class LogEntry
    {
        public LogEntry(DateTime timestamp, string level, string source, string message, string exception)
        {
            Timestamp = timestamp;
            Level = level;
            Source = source;
            Message = message;
            Exception = exception;
        }

        public DateTime Timestamp { get; }

        /// <summary>Verbose, Debug, Information, Warning, Error or Fatal.</summary>
        public string Level { get; }

        /// <summary>Short source name (class name without namespace).</summary>
        public string Source { get; }

        public string Message { get; }

        public string Exception { get; }
    }
}
