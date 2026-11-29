using System;

namespace DatabaseBackupRestoreTool.Common.Models
{
    /// <summary>Result of checking the application database.</summary>
    public sealed class AppDatabaseStatus
    {
        public AppDatabaseState State { get; set; }

        /// <summary>"Server / Database" description without credentials.</summary>
        public string Target { get; set; }

        public string ServerName { get; set; }

        public string DatabaseName { get; set; }

        public string SqlServerVersion { get; set; }

        public string SqlServerEdition { get; set; }

        public int? SchemaVersion { get; set; }

        public DateTime? SchemaAppliedUtc { get; set; }

        /// <summary>User-facing explanation (already masked of secrets).</summary>
        public string Message { get; set; }

        public TimeSpan CheckDuration { get; set; }

        public bool IsReady => State == AppDatabaseState.Ready;
    }
}
