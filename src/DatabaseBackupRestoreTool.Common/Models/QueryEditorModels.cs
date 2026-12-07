using System;
using System.Collections.Generic;

namespace DatabaseBackupRestoreTool.Common.Models
{
    /// <summary>Kinds of database objects offered by code completion.</summary>
    public enum SqlCatalogObjectKind
    {
        Table,
        View,
        Procedure,
        Function,
        TableFunction,
        Synonym
    }

    /// <summary>A database object for code completion (the names only).</summary>
    public sealed class SqlCatalogObject
    {
        public string Schema { get; set; }

        public string Name { get; set; }

        public SqlCatalogObjectKind Kind { get; set; }

        /// <summary>Column names in column order (tables, views and table-valued functions).</summary>
        public IList<string> Columns { get; set; } = new List<string>();
    }

    /// <summary>
    /// The names of one database (schemas, objects and their columns) for code completion. Read once per database and
    /// cached; refreshed on request.
    /// </summary>
    public sealed class SqlCompletionCatalog
    {
        public static readonly SqlCompletionCatalog Empty = new SqlCompletionCatalog();

        public string DatabaseName { get; set; }

        public DateTime LoadedUtc { get; set; }

        public IList<string> Schemas { get; set; } = new List<string>();

        public IList<SqlCatalogObject> Objects { get; set; } = new List<SqlCatalogObject>();

        /// <summary>True when the database has more objects than the catalog keeps (the rest are not offered).</summary>
        public bool Truncated { get; set; }
    }

    /// <summary>Which part of the editor text an execution runs.</summary>
    public enum QueryExecutionScope
    {
        /// <summary>F5: the selection when there is one, otherwise the whole text.</summary>
        Default,

        /// <summary>The selected text only (refused when nothing is selected).</summary>
        Selection,

        /// <summary>The GO-separated batch that contains the caret.</summary>
        CurrentBatch,

        /// <summary>The whole text.</summary>
        All
    }

    public enum QueryWarningKind
    {
        /// <summary>UPDATE or DELETE without a WHERE clause.</summary>
        NoWhereClause,

        /// <summary>DROP, TRUNCATE, ALTER DATABASE, RESTORE, KILL, SHUTDOWN and other destructive statements.</summary>
        Destructive,

        /// <summary>USE switches to another database.</summary>
        DatabaseChange,

        /// <summary>The text could not be parsed, so it could not be checked for destructive statements.</summary>
        NotParsed,

        /// <summary>A selection contains more than one statement, and at least one of them changes something.</summary>
        MultipleStatements,

        /// <summary>A statement that read-only mode does not allow.</summary>
        ReadOnlyViolation,

        /// <summary>Text that cannot be executed (SQLCMD commands, invalid GO lines, unclosed strings or comments).</summary>
        Invalid
    }

    /// <summary>A finding of the query analysis. Lines are 1-based editor lines (0 when unknown).</summary>
    public sealed class QueryWarning
    {
        public QueryWarningKind Kind { get; set; }

        public int Line { get; set; }

        public string Message { get; set; }

        public override string ToString()
        {
            return Line > 0 ? "Line " + Line + ": " + Message : Message;
        }
    }

    /// <summary>One top-level statement of the analyzed text.</summary>
    public sealed class QueryStatementInfo
    {
        public int BatchNumber { get; set; }

        /// <summary>1-based editor line where the statement starts.</summary>
        public int Line { get; set; }

        /// <summary>SELECT, INSERT, UPDATE, CREATE TABLE, EXEC, ...</summary>
        public string Kind { get; set; }

        /// <summary>True when the statement can only read (allowed in read-only mode).</summary>
        public bool ReadOnlySafe { get; set; }
    }

    /// <summary>One GO-separated batch of the text to execute.</summary>
    public sealed class QueryBatch
    {
        public int Number { get; set; }

        /// <summary>1-based editor line where the batch starts.</summary>
        public int StartLine { get; set; }

        public string Text { get; set; }

        /// <summary>GO n runs the batch n times.</summary>
        public int RepeatCount { get; set; } = 1;
    }

    /// <summary>What a piece of query text does, found by the SQL Server parser before anything runs.</summary>
    public sealed class SqlQueryAnalysis
    {
        public IReadOnlyList<QueryBatch> Batches { get; set; } = new QueryBatch[0];

        public IReadOnlyList<QueryStatementInfo> Statements { get; set; } = new QueryStatementInfo[0];

        /// <summary>Findings the user must confirm before the text runs.</summary>
        public IReadOnlyList<QueryWarning> Warnings { get; set; } = new QueryWarning[0];

        /// <summary>Findings that stop the text from running.</summary>
        public IReadOnlyList<QueryWarning> Errors { get; set; } = new QueryWarning[0];

        /// <summary>Statements that read-only mode refuses.</summary>
        public IReadOnlyList<QueryWarning> ReadOnlyViolations { get; set; } = new QueryWarning[0];

        /// <summary>Databases named by USE statements.</summary>
        public IReadOnlyList<string> UseDatabases { get; set; } = new string[0];

        /// <summary>Objects the text creates, alters, drops or writes to (schema.name), for the history.</summary>
        public IReadOnlyList<string> ModifiedObjects { get; set; } = new string[0];

        /// <summary>False when the parser reported syntax errors (statements could not be classified).</summary>
        public bool Parsed { get; set; }

        /// <summary>True when any statement can change something (or the text could not be parsed).</summary>
        public bool CanModify
        {
            get
            {
                if (!Parsed)
                {
                    return true;
                }

                foreach (QueryStatementInfo statement in Statements)
                {
                    if (!statement.ReadOnlySafe)
                    {
                        return true;
                    }
                }

                return false;
            }
        }
    }

    /// <summary>A column of a query result set.</summary>
    public sealed class QueryResultColumn
    {
        public string Name { get; set; }

        /// <summary>SQL Server type name (int, nvarchar, ...).</summary>
        public string DataTypeName { get; set; }
    }

    /// <summary>
    /// One result set of a query. Values are the .NET values of the columns (DBNull for NULL); long text and binary
    /// values are cut to <see cref="SqlQueryLimits.MaxValueLength"/>; values that cannot be read in .NET (CLR types
    /// without their assembly) are shown as text.
    /// </summary>
    public sealed class QueryResultSet
    {
        public int BatchNumber { get; set; }

        /// <summary>1-based number of the result set within the execution.</summary>
        public int Number { get; set; }

        public IList<QueryResultColumn> Columns { get; set; } = new List<QueryResultColumn>();

        public IList<object[]> Rows { get; set; } = new List<object[]>();

        /// <summary>Rows the query returned (also those beyond the row limit, which are counted but not kept).</summary>
        public long TotalRows { get; set; }

        public bool Truncated => TotalRows > Rows.Count;

        /// <summary>Number of values that were cut to the display limit.</summary>
        public int TruncatedValues { get; set; }
    }

    public enum QueryMessageKind
    {
        /// <summary>PRINT and other informational server messages.</summary>
        Information,

        /// <summary>"(n rows affected)".</summary>
        RowsAffected,

        /// <summary>A server error (severity 11 or higher).</summary>
        Error,

        /// <summary>A message of the tool itself (batch started, cancelled, ...).</summary>
        Tool
    }

    /// <summary>A line of the Messages tab.</summary>
    public sealed class QueryMessage
    {
        public QueryMessageKind Kind { get; set; }

        public int BatchNumber { get; set; }

        public int Number { get; set; }

        public byte Severity { get; set; }

        public byte State { get; set; }

        /// <summary>1-based editor line (0 when unknown or inside a procedure).</summary>
        public int Line { get; set; }

        /// <summary>Line reported by the server, within the batch or procedure.</summary>
        public int ServerLine { get; set; }

        public string Procedure { get; set; }

        public string Text { get; set; }

        public override string ToString()
        {
            if (Kind != QueryMessageKind.Error)
            {
                return Text;
            }

            // Number 0: not a SQL Server error (the tool's own message, or a client-side failure).
            if (Number == 0)
            {
                return Line > 0 ? "Line " + Line + ": " + Text : Text;
            }

            string where = !string.IsNullOrEmpty(Procedure)
                ? ", Procedure " + Procedure + ", Line " + ServerLine
                : Line > 0 ? ", Line " + Line : string.Empty;
            return "Msg " + Number + ", Level " + Severity + ", State " + State + where + Environment.NewLine + Text;
        }
    }

    /// <summary>The outcome of executing one batch on a query session.</summary>
    public sealed class QueryBatchOutcome
    {
        /// <summary>True when the batch ran without an error of severity 11 or higher.</summary>
        public bool Succeeded { get; set; }

        public bool Cancelled { get; set; }

        public bool TimedOut { get; set; }

        /// <summary>The connection can no longer be used (severity 20 or higher, KILL, network error).</summary>
        public bool ConnectionBroken { get; set; }

        public TimeSpan Duration { get; set; }

        public long RowsReturned { get; set; }

        /// <summary>Rows inserted, updated, deleted or merged; null when no such statement ran.</summary>
        public long? RowsAffected { get; set; }

        public IList<QueryResultSet> ResultSets { get; set; } = new List<QueryResultSet>();

        /// <summary>Messages in the order the server sent them (line numbers are batch lines; the service maps them).</summary>
        public IList<QueryMessage> Messages { get; set; } = new List<QueryMessage>();

        /// <summary>The first error, or null.</summary>
        public QueryMessage FirstError { get; set; }
    }

    /// <summary>Limits of the query editor.</summary>
    public static class SqlQueryLimits
    {
        public const int DefaultTimeoutSeconds = 60;
        public const int MaxTimeoutSeconds = 3600;
        public const int DefaultMaxRows = 50000;
        public const int MinMaxRows = 100;
        public const int MaxMaxRows = 1000000;

        /// <summary>Characters of text (bytes of binary) kept per value.</summary>
        public const int MaxValueLength = 65535;

        /// <summary>Result sets kept per execution (later ones are counted, not kept).</summary>
        public const int MaxResultSets = 100;

        /// <summary>Messages kept per batch.</summary>
        public const int MaxMessages = 10000;
    }

    /// <summary>
    /// An entry of the query editor's local history (this user, this computer). The SQL text is kept with passwords and
    /// other secrets masked, and the whole history file is encrypted for the Windows user (DPAPI).
    /// </summary>
    public sealed class LocalQueryHistoryEntry
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public DateTime ExecutedUtc { get; set; }

        public string ServerName { get; set; }

        public string DatabaseName { get; set; }

        /// <summary>The SQL text with secrets masked (cut to <see cref="MaxTextLength"/> characters).</summary>
        public string Text { get; set; }

        public string FileName { get; set; }

        public bool ReadOnly { get; set; }

        /// <summary>Succeeded, Failed, Cancelled or Refused.</summary>
        public string Status { get; set; }

        public long DurationMs { get; set; }

        public long RowsReturned { get; set; }

        public long? RowsAffected { get; set; }

        public int? ErrorNumber { get; set; }

        public const int MaxTextLength = 100000;
    }
}
