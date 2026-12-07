using System;
using System.Collections.Generic;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.SqlServer;

namespace DatabaseBackupRestoreTool.Business.Models
{
    /// <summary>Query editor options kept between sessions.</summary>
    public sealed class QueryEditorSettings
    {
        /// <summary>Command timeout in seconds; 0 = no timeout.</summary>
        public int TimeoutSeconds { get; set; } = SqlQueryLimits.DefaultTimeoutSeconds;

        /// <summary>Rows kept per result set.</summary>
        public int MaxRows { get; set; } = SqlQueryLimits.DefaultMaxRows;

        /// <summary>Read-only mode for non-production databases (production databases always start read-only).</summary>
        public bool ReadOnly { get; set; }
    }

    /// <summary>The server of the active connection and its databases.</summary>
    public sealed class QueryEditorTarget
    {
        public string ServerName { get; set; }

        public string ProfileName { get; set; }

        /// <summary>The database of the active connection: new tabs start there.</summary>
        public string ConnectedDatabase { get; set; }

        public IReadOnlyList<QueryDatabaseItem> Databases { get; set; } = new QueryDatabaseItem[0];
    }

    public sealed class QueryDatabaseItem
    {
        public string Name { get; set; }

        public string State { get; set; }

        public bool IsProduction { get; set; }

        /// <summary>Why only read-only queries may run there (system databases, the tool's own database); null otherwise.</summary>
        public string ForcedReadOnlyReason { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }

    /// <summary>
    /// One query editor tab: its own connection (opened on the first execution and kept open), the database it runs
    /// in, and its transaction state. Created and managed by the query editor service.
    /// </summary>
    public sealed class QueryTab
    {
        internal QueryTab(int number)
        {
            Number = number;
        }

        public Guid Id { get; } = Guid.NewGuid();

        public int Number { get; }

        public string ServerName { get; internal set; }

        /// <summary>The database queries of this tab run in (changes only by an explicit choice or by a confirmed USE).</summary>
        public string DatabaseName { get; internal set; }

        public bool IsProduction { get; internal set; }

        /// <summary>Why this database allows only read-only queries; null when it allows changes.</summary>
        public string ForcedReadOnlyReason { get; internal set; }

        /// <summary>@@TRANCOUNT after the last execution (0 = no open transaction).</summary>
        public int TransactionCount { get; internal set; }

        public bool HasOpenTransaction => TransactionCount > 0;

        public bool IsExecuting { get; internal set; }

        /// <summary>
        /// The active connection changed while this tab had an open transaction: it must be committed or rolled back
        /// before the tab can run queries against the new connection.
        /// </summary>
        public bool ConnectionChangePending { get; internal set; }

        /// <summary>The server process id of the tab's session, or null before the first execution.</summary>
        public int? ServerProcessId => Session == null ? (int?)null : Session.ServerProcessId;

        internal ISqlQuerySession Session { get; set; }

        /// <summary>The active connection the session was opened for.</summary>
        internal ActiveConnection Connection { get; set; }

        internal Guid? LastPlanId { get; set; }

        internal int? ServerMajorVersion { get; set; }
    }

    /// <summary>What the user asked to run.</summary>
    public sealed class QueryExecutionRequest
    {
        /// <summary>The whole editor text.</summary>
        public string Text { get; set; }

        public int SelectionStart { get; set; }

        public int SelectionLength { get; set; }

        public int CaretPosition { get; set; }

        public QueryExecutionScope Scope { get; set; }

        public bool ReadOnly { get; set; }

        public int TimeoutSeconds { get; set; } = SqlQueryLimits.DefaultTimeoutSeconds;

        public int MaxRows { get; set; } = SqlQueryLimits.DefaultMaxRows;

        /// <summary>File name (without folder) the text was opened from or saved to; null for a new query.</summary>
        public string FileName { get; set; }
    }

    /// <summary>The checked execution: what runs, where, and what the user must confirm first.</summary>
    public sealed class QueryExecutionPlan
    {
        public Guid Id { get; } = Guid.NewGuid();

        public QueryTab Tab { get; set; }

        public string ServerName { get; set; }

        public string DatabaseName { get; set; }

        public bool IsProduction { get; set; }

        /// <summary>The effective read-only mode (the request's, or forced by the database).</summary>
        public bool ReadOnly { get; set; }

        public string ForcedReadOnlyReason { get; set; }

        public QueryExecutionScope Scope { get; set; }

        /// <summary>The text that runs (the selection, the batch at the caret or the whole text).</summary>
        public string ExecutedText { get; set; }

        /// <summary>Offset of <see cref="ExecutedText"/> in the editor text.</summary>
        public int StartOffset { get; set; }

        /// <summary>1-based editor line where <see cref="ExecutedText"/> starts.</summary>
        public int FirstLine { get; set; }

        public SqlQueryAnalysis Analysis { get; set; }

        /// <summary>Reasons the text cannot run. Empty when it can.</summary>
        public IList<string> BlockingErrors { get; } = new List<string>();

        /// <summary>What the user must confirm before it runs.</summary>
        public IList<QueryWarning> Confirmations { get; } = new List<QueryWarning>();

        /// <summary>Text the user must type to confirm (the database name for changes to a production database); null if none.</summary>
        public string ConfirmationText { get; set; }

        public bool BackupRequired { get; set; }

        public string BackupFolder { get; set; }

        public int TimeoutSeconds { get; set; }

        public int MaxRows { get; set; }

        public string FileName { get; set; }

        /// <summary>SHA-256 of the executed text (recorded in the history instead of the text).</summary>
        public string TextSha256 { get; set; }

        public bool CanExecute => BlockingErrors.Count == 0;

        public bool RequiresConfirmation => Confirmations.Count > 0 || ConfirmationText != null || BackupRequired;
    }

    public enum QueryExecutionStatus
    {
        Succeeded,
        Failed,
        Cancelled,

        /// <summary>Nothing ran (refused by a check or not confirmed).</summary>
        Refused
    }

    /// <summary>Reported after each batch (and during a backup), so results appear while later batches run.</summary>
    public sealed class QueryExecutionProgress
    {
        public string Message { get; set; }

        public int BatchNumber { get; set; }

        public int BatchCount { get; set; }

        public IList<QueryResultSet> ResultSets { get; set; } = new List<QueryResultSet>();

        public IList<QueryMessage> Messages { get; set; } = new List<QueryMessage>();
    }

    public sealed class QueryExecutionResult
    {
        public Guid Id { get; set; }

        public QueryExecutionStatus Status { get; set; }

        public string Message { get; set; }

        public string ServerName { get; set; }

        /// <summary>The database the tab is in after the execution (a USE may have changed it).</summary>
        public string DatabaseName { get; set; }

        public bool ReadOnly { get; set; }

        /// <summary>The run stopped because a batch exceeded the timeout.</summary>
        public bool TimedOut { get; set; }

        /// <summary>The run stopped because the connection to the server broke.</summary>
        public bool ConnectionLost { get; set; }

        /// <summary>The timeout the run used (0 = none).</summary>
        public int TimeoutSeconds { get; set; }

        public DateTime StartedUtc { get; set; }

        public TimeSpan Duration { get; set; }

        public int BatchCount { get; set; }

        public int BatchesRun { get; set; }

        public long RowsReturned { get; set; }

        /// <summary>Rows changed by INSERT, UPDATE, DELETE and MERGE; null when none ran.</summary>
        public long? RowsAffected { get; set; }

        public IList<QueryResultSet> ResultSets { get; set; } = new List<QueryResultSet>();

        public IList<QueryMessage> Messages { get; set; } = new List<QueryMessage>();

        public QueryMessage FirstError { get; set; }

        public int TransactionCount { get; set; }

        public BackupResult Backup { get; set; }

        /// <summary>Set when the execution could not be recorded in the application database.</summary>
        public string HistoryError { get; set; }
    }
}
