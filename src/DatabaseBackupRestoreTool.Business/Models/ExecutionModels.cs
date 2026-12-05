using System;
using System.Collections.Generic;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Models
{
    /// <summary>What the user asked to run.</summary>
    public sealed class ExecutionRequest
    {
        public ExecutionRunMode Mode { get; set; }

        /// <summary>Scripts to run for <see cref="ExecutionRunMode.RunSelected"/> (relative paths). Ignored for Run All.</summary>
        public IReadOnlyList<string> RelativePaths { get; set; } = new string[0];

        public ExecutionFailurePolicy FailurePolicy { get; set; } = ExecutionFailurePolicy.StopOnFirstFailure;

        public ExecutionTransactionMode TransactionMode { get; set; } = ExecutionTransactionMode.None;

        /// <summary>Command timeout per batch in seconds; 0 waits indefinitely.</summary>
        public int CommandTimeoutSeconds { get; set; } = 300;
    }

    public enum ExecutionWarningLevel
    {
        /// <summary>For information; no confirmation needed.</summary>
        Information,

        /// <summary>Must be acknowledged before the scripts can run.</summary>
        Attention
    }

    /// <summary>Something the user should know before running the scripts.</summary>
    public sealed class ExecutionWarning
    {
        public ExecutionWarningLevel Level { get; set; }
        public string Title { get; set; }
        public string Detail { get; set; }

        /// <summary>The script concerned, or null for the whole session.</summary>
        public string RelativePath { get; set; }
    }

    /// <summary>A script as it will be executed: the exact content that was reviewed, split into batches.</summary>
    public sealed class PlannedScript
    {
        public int Sequence { get; set; }
        public string RelativePath { get; set; }
        public string ScriptName { get; set; }
        public string LocalPath { get; set; }

        /// <summary>Content read and hashed during review. This text is executed, so later edits of the file do not change what runs.</summary>
        public string Text { get; set; }

        public string EncodingName { get; set; }
        public long Size { get; set; }
        public string Sha256 { get; set; }
        public string GitBlobSha { get; set; }
        public ScriptSyncState LocalState { get; set; }
        public SqlScriptAnalysis Analysis { get; set; }

        /// <summary>Earlier successful execution of the same content on the same database, if any.</summary>
        public PreviousScriptExecution PreviousRun { get; set; }

        public int BatchCount => Analysis == null ? 0 : Analysis.Batches.Count;
    }

    /// <summary>The reviewed execution: target, scripts and warnings. Execute it with a matching confirmation.</summary>
    public sealed class ExecutionPlan
    {
        public Guid PlanId { get; set; } = Guid.NewGuid();
        public ExecutionRequest Request { get; set; }
        public DateTime PreparedUtc { get; set; }

        public string ServerName { get; set; }
        public string DataSource { get; set; }
        public string DatabaseName { get; set; }
        public string ProfileName { get; set; }
        public DatabaseEnvironment Environment { get; set; }
        public bool IsProduction { get; set; }
        public string ProductionReason { get; set; }
        public string ServerVersion { get; set; }
        public int? ServerMajorVersion { get; set; }
        public string ConnectionFingerprint { get; set; }

        public string RepositoryFullName { get; set; }
        public string BranchName { get; set; }
        public string CommitSha { get; set; }
        public string ScriptFolderPath { get; set; }
        public string LocalRoot { get; set; }

        public IReadOnlyList<PlannedScript> Scripts { get; set; } = new PlannedScript[0];
        public IReadOnlyList<ExecutionWarning> Warnings { get; set; } = new ExecutionWarning[0];

        /// <summary>Results can be saved to the application database (and earlier runs were checked).</summary>
        public bool HistoryAvailable { get; set; }

        /// <summary>A full, copy-only backup can be taken before the scripts run.</summary>
        public bool BackupAvailable { get; set; }

        /// <summary>Why no backup can be taken before the scripts run.</summary>
        public string BackupUnavailableReason { get; set; }

        /// <summary>Folder on the SQL Server computer for the backup before execution.</summary>
        public string BackupFolder { get; set; }

        /// <summary>Example file name, for example RecruitmentDB_20261129_131500_PreExecution.bak.</summary>
        public string BackupFileName { get; set; }

        /// <summary>Pre-tick the backup: the user's preference, or always for production.</summary>
        public bool BackupRecommended { get; set; }

        /// <summary>The security policy requires a backup first (production): the scripts only run with the backup.</summary>
        public bool BackupRequired { get; set; }

        public bool RequiresAcknowledgement => Warnings.Any(w => w.Level == ExecutionWarningLevel.Attention);

        /// <summary>For a production database the user must type the database name.</summary>
        public string RequiredConfirmationText => IsProduction ? DatabaseName : null;

        public int PreviouslyExecutedCount => Scripts.Count(s => s.PreviousRun != null);

        public int TotalBatches => Scripts.Sum(s => s.BatchCount);
    }

    /// <summary>The user's answers in the review dialog.</summary>
    public sealed class ExecutionConfirmation
    {
        public bool WarningsAcknowledged { get; set; }

        /// <summary>The database name typed by the user (production databases only).</summary>
        public string TypedConfirmation { get; set; }

        /// <summary>Skip scripts whose exact content already ran successfully on this database.</summary>
        public bool SkipPreviouslyExecuted { get; set; } = true;

        /// <summary>Take a full, copy-only, verified backup before the first script; no script runs if it fails.</summary>
        public bool CreateBackup { get; set; }
    }

    /// <summary>Live result of one script.</summary>
    public sealed class ScriptRunResult
    {
        public int Sequence { get; set; }
        public string RelativePath { get; set; }
        public string ScriptName { get; set; }
        public string LocalPath { get; set; }
        public string Sha256 { get; set; }
        public string GitBlobSha { get; set; }
        public ScriptSyncState LocalState { get; set; }
        public ScriptExecutionStatus Status { get; set; } = ScriptExecutionStatus.Pending;
        public DateTime? StartedUtc { get; set; }
        public DateTime? CompletedUtc { get; set; }
        public TimeSpan? Duration { get; set; }
        public int BatchCount { get; set; }
        public int BatchesExecuted { get; set; }
        public long? RowsAffected { get; set; }
        public SqlServerMessage Error { get; set; }

        /// <summary>Line of the script file where the error occurred, when known.</summary>
        public int? ErrorLine { get; set; }

        public int? ErrorBatchNumber { get; set; }

        /// <summary>One-line error for the grid.</summary>
        public string ErrorSummary { get; set; }

        public ScriptTransactionOutcome? TransactionOutcome { get; set; }
        public string SkipReason { get; set; }

        public ScriptRunResult Clone()
        {
            return (ScriptRunResult)MemberwiseClone();
        }
    }

    public enum ExecutionProgressKind
    {
        SessionStarted,
        ScriptStarted,
        BatchCompleted,
        ScriptCompleted,
        Log,
        SessionCompleted
    }

    public sealed class ExecutionProgress
    {
        public ExecutionProgressKind Kind { get; set; }

        /// <summary>Snapshot of the script concerned (ScriptStarted, BatchCompleted, ScriptCompleted).</summary>
        public ScriptRunResult Script { get; set; }

        public ExecutionLogRecord Log { get; set; }
        public int CompletedScripts { get; set; }
        public int TotalScripts { get; set; }
        public int CompletedBatches { get; set; }
        public int TotalBatches { get; set; }
        public Guid ExecutionSessionId { get; set; }
    }

    /// <summary>Outcome of an execution session.</summary>
    public sealed class ExecutionSessionResult
    {
        public Guid ExecutionSessionId { get; set; }
        public ExecutionPlan Plan { get; set; }

        /// <summary>False when the session could not start (nothing was executed); see <see cref="Message"/>.</summary>
        public bool Started { get; set; }

        public ExecutionOverallStatus OverallStatus { get; set; }
        public DateTime StartedUtc { get; set; }
        public DateTime CompletedUtc { get; set; }
        public TimeSpan Duration => CompletedUtc - StartedUtc;
        public IReadOnlyList<ScriptRunResult> Scripts { get; set; } = new ScriptRunResult[0];
        public IReadOnlyList<ExecutionLogRecord> Log { get; set; } = new ExecutionLogRecord[0];

        public int Passed => Scripts.Count(s => s.Status == ScriptExecutionStatus.Passed);
        public int Failed => Scripts.Count(s => s.Status == ScriptExecutionStatus.Failed);
        public int Skipped => Scripts.Count(s => s.Status == ScriptExecutionStatus.Skipped);

        /// <summary>The session and its results were saved to the application database.</summary>
        public bool HistorySaved { get; set; }

        /// <summary>The backup before execution, when one was requested.</summary>
        public BackupResult Backup { get; set; }

        public string HistoryError { get; set; }
        public string Message { get; set; }

        /// <summary>NotRequested, Succeeded or Failed (as stored in the history).</summary>
        public string BackupStatus { get; set; } = "NotRequested";

        /// <summary>NotApplicable, Succeeded or Failed: whether the scripts ran against a database restored with the tool.</summary>
        public string RestoreStatus { get; set; } = "NotApplicable";

        public string ExecutedBy { get; set; }
        public string MachineName { get; set; }
        public string AppVersion { get; set; }
    }
}
