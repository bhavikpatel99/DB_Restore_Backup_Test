using System;
using System.Collections.Generic;

namespace DatabaseBackupRestoreTool.Common.Models
{
    /// <summary>How the scripts of a session were chosen.</summary>
    public enum ExecutionRunMode
    {
        RunSelected,
        RunAll
    }

    /// <summary>What happens to the remaining scripts after a script fails.</summary>
    public enum ExecutionFailurePolicy
    {
        StopOnFirstFailure,
        ContinueOnFailure
    }

    /// <summary>Transaction handling around each script.</summary>
    public enum ExecutionTransactionMode
    {
        /// <summary>Each batch commits on its own (as in SSMS or sqlcmd).</summary>
        None,

        /// <summary>All batches of a script run in one transaction that is rolled back if the script fails.</summary>
        PerScript
    }

    /// <summary>What happened to the transaction of a script.</summary>
    public enum ScriptTransactionOutcome
    {
        None,
        Committed,
        RolledBack
    }

    public enum ExecutionLogLevel
    {
        Information,
        Warning,
        Error,

        /// <summary>Messages from the server: PRINT, RAISERROR with severity 10 or lower.</summary>
        Output
    }

    public enum SqlScriptIssueKind
    {
        /// <summary>The parser reported a syntax error.</summary>
        Syntax,

        /// <summary>The script could not be tokenized (for example an unclosed comment or string).</summary>
        Lexical,

        /// <summary>A statement that can destroy data or objects (DROP TABLE, TRUNCATE, DELETE without WHERE...).</summary>
        Destructive,

        /// <summary>A SQLCMD command such as :setvar or :r, which plain T-SQL execution does not support.</summary>
        SqlCmdCommand,

        /// <summary>Invalid text after a GO separator.</summary>
        InvalidSeparator,

        /// <summary>USE changes the database context away from the connected database.</summary>
        DatabaseContextChange,

        /// <summary>The script has no executable statements.</summary>
        Empty,

        /// <summary>The script is too large for statement analysis.</summary>
        NotAnalyzed
    }

    public enum SqlScriptIssueSeverity
    {
        Information,
        Warning,
        Error
    }

    /// <summary>One batch of a script: the text between GO separators.</summary>
    public sealed class SqlBatch
    {
        /// <summary>1-based number of the batch within the script.</summary>
        public int Number { get; set; }

        /// <summary>Line of the script file where the batch starts (1-based).</summary>
        public int StartLine { get; set; }

        public int EndLine { get; set; }

        public string Text { get; set; }

        /// <summary>"GO 5" executes the batch five times.</summary>
        public int RepeatCount { get; set; } = 1;

        /// <summary>Converts a line number reported by SQL Server for this batch into a line of the script file.</summary>
        public int ToScriptLine(int batchLine)
        {
            return batchLine <= 0 ? StartLine : StartLine + batchLine - 1;
        }
    }

    public sealed class SqlScriptIssue
    {
        public SqlScriptIssueKind Kind { get; set; }

        public SqlScriptIssueSeverity Severity { get; set; }

        /// <summary>Line of the script file (0 when not line-specific).</summary>
        public int Line { get; set; }

        public string Message { get; set; }

        public override string ToString()
        {
            return Line > 0 ? "Line " + Line + ": " + Message : Message;
        }
    }

    /// <summary>Result of splitting and validating a script before execution.</summary>
    public sealed class SqlScriptAnalysis
    {
        public IReadOnlyList<SqlBatch> Batches { get; set; } = new SqlBatch[0];

        public IReadOnlyList<SqlScriptIssue> Issues { get; set; } = new SqlScriptIssue[0];

        /// <summary>Objects created or dropped by the script, in order (tables, views, procedures, functions...).</summary>
        public IReadOnlyList<ScriptObjectChange> Objects { get; set; } = new ScriptObjectChange[0];

        /// <summary>Name of the parser used for validation, for example "SQL Server 2022 (TSql160)".</summary>
        public string ParserName { get; set; }

        public int CountIssues(SqlScriptIssueKind kind)
        {
            int count = 0;
            foreach (SqlScriptIssue issue in Issues)
            {
                if (issue.Kind == kind)
                {
                    count++;
                }
            }

            return count;
        }
    }

    /// <summary>An error or message returned by SQL Server.</summary>
    public sealed class SqlServerMessage
    {
        public int Number { get; set; }

        /// <summary>Severity (class). 10 or lower is informational.</summary>
        public byte Severity { get; set; }

        public byte State { get; set; }

        /// <summary>Line within the batch (or procedure) reported by the server.</summary>
        public int LineNumber { get; set; }

        public string Procedure { get; set; }

        public string Message { get; set; }
    }

    /// <summary>Outcome of executing one batch.</summary>
    public sealed class SqlBatchOutcome
    {
        public bool Succeeded { get; set; }

        public bool Cancelled { get; set; }

        public bool TimedOut { get; set; }

        /// <summary>True when the connection can no longer be used (severity 20 or higher, network failure).</summary>
        public bool ConnectionBroken { get; set; }

        /// <summary>Rows changed by INSERT, UPDATE, DELETE or MERGE; null when not reported (for example SET NOCOUNT ON).</summary>
        public long? RowsAffected { get; set; }

        public int ResultSets { get; set; }

        public long RowsReturned { get; set; }

        /// <summary>The first rows of each result set (at most 20 sets of 20 rows); used to compare expected and actual results.</summary>
        public IReadOnlyList<SqlResultSetSample> ResultSetSamples { get; set; } = new SqlResultSetSample[0];

        public TimeSpan Duration { get; set; }

        /// <summary>The first error (severity 11 or higher), or null.</summary>
        public SqlServerMessage Error { get; set; }

        public IReadOnlyList<SqlServerMessage> Errors { get; set; } = new SqlServerMessage[0];
    }

    /// <summary>The persisted record of an execution session (dbo.ExecutionSession).</summary>
    public sealed class ExecutionSessionRecord
    {
        public Guid ExecutionSessionId { get; set; }
        public string ServerName { get; set; }
        public string DataSource { get; set; }
        public string DatabaseName { get; set; }
        public string ConnectionProfileName { get; set; }
        public bool IsProduction { get; set; }
        public string Environment { get; set; }
        public string RepositoryFullName { get; set; }
        public string BranchName { get; set; }
        public string CommitSha { get; set; }
        public string ScriptFolderPath { get; set; }
        public string LocalFolder { get; set; }
        public ExecutionRunMode RunMode { get; set; }
        public ExecutionFailurePolicy FailurePolicy { get; set; }
        public ExecutionTransactionMode TransactionMode { get; set; }
        public int CommandTimeoutSeconds { get; set; }
        public int TotalScripts { get; set; }
        public int PassedScripts { get; set; }
        public int FailedScripts { get; set; }
        public int SkippedScripts { get; set; }
        public string BackupStatus { get; set; } = "NotRequested";
        public string BackupFile { get; set; }
        public string RestoreStatus { get; set; } = "NotApplicable";
        public ExecutionOverallStatus OverallStatus { get; set; }
        public string StatusMessage { get; set; }
        public string ExecutedBy { get; set; }
        public string MachineName { get; set; }
        public string AppVersion { get; set; }
        public DateTime StartedUtc { get; set; }
        public DateTime? CompletedUtc { get; set; }
        public long? DurationMs { get; set; }
    }

    /// <summary>The persisted result of one script (dbo.ScriptExecution).</summary>
    public sealed class ScriptExecutionRecord
    {
        public int Sequence { get; set; }
        public string ScriptName { get; set; }
        public string RelativePath { get; set; }
        public string LocalPath { get; set; }
        public string FileSha256 { get; set; }
        public string GitBlobSha { get; set; }
        public string LocalState { get; set; }
        public ScriptExecutionStatus Status { get; set; }
        public DateTime? StartedUtc { get; set; }
        public DateTime? CompletedUtc { get; set; }
        public long? DurationMs { get; set; }
        public int BatchCount { get; set; }
        public int BatchesExecuted { get; set; }
        public long? RowsAffected { get; set; }
        public int? ErrorNumber { get; set; }
        public byte? ErrorSeverity { get; set; }
        public byte? ErrorState { get; set; }
        public int? ErrorLine { get; set; }
        public int? ErrorBatchNumber { get; set; }
        public string ErrorProcedure { get; set; }
        public string ErrorMessage { get; set; }
        public ScriptTransactionOutcome? TransactionOutcome { get; set; }
        public string SkipReason { get; set; }
    }

    /// <summary>One line of an execution log (dbo.ExecutionLogEntry).</summary>
    public sealed class ExecutionLogRecord
    {
        public DateTime LoggedUtc { get; set; }
        public ExecutionLogLevel Level { get; set; }

        /// <summary>Sequence of the script the entry belongs to, or null for session-level entries.</summary>
        public int? ScriptSequence { get; set; }

        public string Message { get; set; }
    }

    /// <summary>A successful earlier execution of the same script content on the same database.</summary>
    public sealed class PreviousScriptExecution
    {
        public string FileSha256 { get; set; }
        public string ScriptName { get; set; }
        public string RelativePath { get; set; }
        public Guid ExecutionSessionId { get; set; }
        public DateTime StartedUtc { get; set; }
        public string ExecutedBy { get; set; }
        public string CommitSha { get; set; }
        public string BranchName { get; set; }
    }

    /// <summary>A session with its scripts and log, as returned by usp_ExecutionSession_Get.</summary>
    public sealed class ExecutionSessionDetail
    {
        public ExecutionSessionRecord Session { get; set; }
        public IReadOnlyList<ScriptExecutionRecord> Scripts { get; set; } = new ScriptExecutionRecord[0];
        public IReadOnlyList<ExecutionLogRecord> Log { get; set; } = new ExecutionLogRecord[0];
    }
}
