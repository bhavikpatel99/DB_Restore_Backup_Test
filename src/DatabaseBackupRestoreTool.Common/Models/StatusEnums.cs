namespace DatabaseBackupRestoreTool.Common.Models
{
    /// <summary>Status of an individual SQL script within an execution session.</summary>
    public enum ScriptExecutionStatus
    {
        Pending,
        Running,
        Passed,
        Failed,
        Skipped
    }

    /// <summary>Final status of an execution session (see the execution report).</summary>
    public enum ExecutionOverallStatus
    {
        /// <summary>All selected scripts executed successfully.</summary>
        Success,

        /// <summary>One or more scripts failed and none passed.</summary>
        Failed,

        /// <summary>Some scripts passed and some failed.</summary>
        PartialSuccess,

        Cancelled,

        /// <summary>No eligible scripts were selected.</summary>
        NoScripts,

        /// <summary>The session is still executing (history only).</summary>
        Running,

        /// <summary>The application ended before the session completed (history only).</summary>
        Interrupted
    }

    /// <summary>Generic outcome of a one-off operation such as a connection test or a backup.</summary>
    public enum OperationOutcome
    {
        NotRun,
        Succeeded,
        Failed
    }

    /// <summary>State of the application's own database.</summary>
    public enum AppDatabaseState
    {
        Unknown,

        /// <summary>No "AppDatabase" connection string is configured.</summary>
        NotConfigured,

        /// <summary>The SQL Server instance could not be reached or the login failed.</summary>
        Unreachable,

        /// <summary>The server is reachable but the database or its schema has not been deployed.</summary>
        NotInitialized,

        /// <summary>The deployed schema is older than this build expects.</summary>
        OutdatedSchema,

        Ready
    }
}
