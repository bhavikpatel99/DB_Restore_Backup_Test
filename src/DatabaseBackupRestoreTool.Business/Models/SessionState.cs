using System;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Models
{
    /// <summary>
    /// What the user has done so far in the current application session. Modules update it via
    /// <see cref="Interfaces.IAppSessionContext.Update"/>; the dashboard and workflow read snapshots.
    /// Contains no secrets.
    /// </summary>
    public sealed class SessionState
    {
        // Steps 1-3: database connection
        public bool HasConnectionDetails { get; set; }
        public OperationOutcome ConnectionTestOutcome { get; set; }
        public bool IsConnected { get; set; }
        public string ConnectionProfileName { get; set; }
        public string ServerName { get; set; }
        public string DatabaseName { get; set; }
        public bool IsProductionDatabase { get; set; }

        // Steps 4-7: repository and scripts
        public string RepositoryFullName { get; set; }
        public string BranchName { get; set; }
        public string ScriptFolderPath { get; set; }
        public string CommitSha { get; set; }
        public DateTime? LastSyncUtc { get; set; }
        public int DownloadedScriptCount { get; set; }

        // Step 8
        public int SelectedScriptCount { get; set; }

        // Step 9
        public OperationOutcome BackupOutcome { get; set; }
        public string LastBackupFile { get; set; }
        public DateTime? LastBackupUtc { get; set; }

        // Restores (not a workflow step: restoring a test copy is optional)
        public string LastRestoreServer { get; set; }
        public string LastRestoreDatabase { get; set; }
        public RestoreStatus? LastRestoreStatus { get; set; }
        public DateTime? LastRestoreUtc { get; set; }

        // Step 10
        public ExecutionOverallStatus? LastExecutionStatus { get; set; }
        public Guid? LastExecutionSessionId { get; set; }
        public DateTime? LastExecutionUtc { get; set; }
        public int LastExecutionPassed { get; set; }
        public int LastExecutionFailed { get; set; }

        // Step 11
        public ExecutionOverallStatus? LastTestRunStatus { get; set; }

        // Step 12
        public bool ReportViewed { get; set; }

        public SessionState Clone()
        {
            return (SessionState)MemberwiseClone();
        }
    }
}
