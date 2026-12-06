namespace DatabaseBackupRestoreTool.Common.Constants
{
    /// <summary>
    /// Application-wide constant values. Anything a user or administrator may need to change
    /// belongs in App.config (see <see cref="ConfigKeys"/>), not here.
    /// </summary>
    public static class AppConstants
    {
        public const string ApplicationName = "Database Backup Restore Tool";

        /// <summary>Value sent as "Application Name" in SQL Server connection strings (visible in sys.dm_exec_sessions).</summary>
        public const string SqlApplicationName = "DatabaseBackupRestoreTool";

        /// <summary>Name of the per-user data folder created under %LOCALAPPDATA% by default.</summary>
        public const string DataFolderName = "DatabaseBackupTool";

        public const string DefaultScriptsFolderName = "DatabaseScripts";
        public const string DefaultLogsFolderName = "Logs";
        public const string DefaultReportsFolderName = "Reports";

        /// <summary>Name of the connection string (App.config) for the application's own database.</summary>
        public const string AppDatabaseConnectionStringName = "AppDatabase";

        /// <summary>Schema version this build of the application expects in the application database.</summary>
        public const int ExpectedAppDatabaseSchemaVersion = 10;

        /// <summary>Per-user, per-session mutex used to prevent two instances running the same scripts concurrently.</summary>
        public const string SingleInstanceMutexName = @"Local\DatabaseBackupRestoreTool.SingleInstance";

        /// <summary>Replacement text written wherever a secret is removed from logs or messages.</summary>
        public const string MaskedValue = "******";

        public const int MinCommandTimeoutSeconds = 1;
        public const int MaxCommandTimeoutSeconds = 86400;
        public const int MinConnectionTimeoutSeconds = 1;
        public const int MaxConnectionTimeoutSeconds = 300;
        public const int MinLogRetentionDays = 1;
        public const int MaxLogRetentionDays = 3650;

        public const int MaxProfileNameLength = 100;
        public const int MaxServerNameLength = 256;
        public const int MaxInstanceNameLength = 16;
        public const int MaxSqlIdentifierLength = 128;

        /// <summary>Maximum number of log entries kept in memory for the live activity viewer.</summary>
        public const int InMemoryLogCapacity = 500;
    }
}
