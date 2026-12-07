using System;
using System.Collections.Generic;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.Explorer;

namespace DatabaseBackupRestoreTool.Business.Models
{
    /// <summary>A database of the active server as the explorer tree shows it.</summary>
    public sealed class ExplorerDatabaseItem
    {
        public string Name { get; set; }

        /// <summary>ONLINE, OFFLINE, RESTORING, ...</summary>
        public string State { get; set; }

        public bool IsOnline => string.Equals(State, "ONLINE", StringComparison.OrdinalIgnoreCase);

        public bool IsSystem { get; set; }

        /// <summary>The tool's own application database.</summary>
        public bool IsToolDatabase { get; set; }

        public bool IsProduction { get; set; }

        /// <summary>Why the rows of its tables cannot be viewed, or null.</summary>
        public string DataRefusal { get; set; }

        /// <summary>Why the rows of its tables cannot be changed, or null.</summary>
        public string EditRefusal { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }

    /// <summary>The server of the active connection and its databases.</summary>
    public sealed class ExplorerServer
    {
        public string ServerName { get; set; }

        public string ProfileName { get; set; }

        public string ConnectedDatabase { get; set; }

        public string ProductVersion { get; set; }

        public IReadOnlyList<ExplorerDatabaseItem> Databases { get; set; } = new ExplorerDatabaseItem[0];
    }

    /// <summary>Everything the table tabs show, plus what the user may do with the rows.</summary>
    public sealed class ExplorerTableInfo
    {
        public string ServerName { get; set; }

        public string DatabaseName { get; set; }

        public bool IsProduction { get; set; }

        /// <summary>Columns, keys and row count (as the importer and exporter read them).</summary>
        public TableSchemaInfo Table { get; set; }

        /// <summary>Indexes, check constraints, foreign keys and column details; null when it could not be read.</summary>
        public TableDefinition Definition { get; set; }

        /// <summary>Properties, dependencies, incoming foreign keys and triggers; null when it could not be read.</summary>
        public ExplorerObjectDetails Details { get; set; }

        /// <summary>The columns that identify a row: the primary key, or else a unique key; empty when there is none.</summary>
        public IReadOnlyList<TableColumnInfo> KeyColumns { get; set; } = new TableColumnInfo[0];

        /// <summary>For example "Primary key PK_Customers (CustomerId)".</summary>
        public string KeyDescription { get; set; }

        /// <summary>The rowversion column, used to detect rows changed by someone else.</summary>
        public TableColumnInfo RowVersionColumn { get; set; }

        /// <summary>Why the rows cannot be viewed (permission, system or tool database), or null.</summary>
        public string DataRefusal { get; set; }

        /// <summary>Why the rows cannot be changed, or null.</summary>
        public string EditRefusal { get; set; }

        public bool CanViewData => DataRefusal == null;

        public bool CanEdit => DataRefusal == null && EditRefusal == null;

        /// <summary>Things to know before changing rows (triggers, cascades, temporal history).</summary>
        public IReadOnlyList<string> EditNotes { get; set; } = new string[0];

        public string FullName => Table == null ? null : Table.FullName;
    }

    /// <summary>One page of rows to read.</summary>
    public sealed class TableDataRequest
    {
        public ExplorerTableInfo Table { get; set; }

        /// <summary>Text looked for in every text column. Never logged.</summary>
        public string SearchText { get; set; }

        /// <summary>Filters as typed by the user (converted to the column types and sent as parameters). Values are never logged.</summary>
        public IList<ExportFilter> Filters { get; set; } = new List<ExportFilter>();

        public bool MatchAllFilters { get; set; } = true;

        public IList<ExportSort> Sort { get; set; } = new List<ExportSort>();

        public long Offset { get; set; }

        public int PageSize { get; set; } = TableDataPage.DefaultPageSize;

        public bool CountRows { get; set; } = true;

        public bool IsFiltered => !string.IsNullOrEmpty(SearchText) || (Filters != null && Filters.Count > 0);
    }

    public enum TableRowEditKind
    {
        Insert,
        Update,
        Delete
    }

    /// <summary>A pending change to one row of the grid.</summary>
    public sealed class TableRowEdit
    {
        public TableRowEditKind Kind { get; set; }

        /// <summary>The number the grid shows for the row (for messages).</summary>
        public int RowNumber { get; set; }

        /// <summary>Update and Delete: the values as read (one per table column).</summary>
        public object[] OriginalValues { get; set; }

        /// <summary>Update and Delete: which original values were cut at <see cref="TableDataPage.MaxCellLength"/>.</summary>
        public bool[] OriginalTruncated { get; set; }

        /// <summary>Insert and Update: the new typed values (one per table column; null is SQL NULL).</summary>
        public object[] Values { get; set; }

        /// <summary>Update: the columns changed. Insert: the columns given a value (the others get their defaults).</summary>
        public bool[] Changed { get; set; }
    }

    public sealed class TableSaveRequest
    {
        public ExplorerTableInfo Table { get; set; }

        public IList<TableRowEdit> Rows { get; set; } = new List<TableRowEdit>();
    }

    /// <summary>What saving the edits would do, checked before anything is changed.</summary>
    public sealed class TableSavePlan
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string ServerName { get; set; }

        public string DatabaseName { get; set; }

        public string TableName { get; set; }

        public bool IsProduction { get; set; }

        public int Inserts { get; set; }

        public int Updates { get; set; }

        public int Deletes { get; set; }

        public int Total => Inserts + Updates + Deletes;

        /// <summary>More than one row, or any delete: the user confirms the summary first.</summary>
        public bool NeedsConfirmation => Total > 1 || Deletes > 0 || IsProduction;

        /// <summary>Production: the database name the user must type to confirm; null otherwise.</summary>
        public string ConfirmationText { get; set; }

        public bool BackupRequired { get; set; }

        public string BackupFolder { get; set; }

        /// <summary>Plain-language lines: "Change 3 row(s): Name, Email".</summary>
        public IList<string> Summary { get; set; } = new List<string>();

        public IList<string> Warnings { get; set; } = new List<string>();

        /// <summary>Problems that prevent saving (row numbers and column names, never values).</summary>
        public IList<string> BlockingErrors { get; set; } = new List<string>();

        public bool CanSave => BlockingErrors.Count == 0 && Total > 0;

        /// <summary>The names of the changed columns (for history and audit).</summary>
        public IList<string> ChangedColumns { get; set; } = new List<string>();

        /// <summary>How rows are matched: "PrimaryKey+RowVersion", "UniqueKey+OriginalValues", ...</summary>
        public string MatchDescription { get; set; }

        internal TableSchemaInfo Table { get; set; }

        internal IReadOnlyList<TableRowChange> Changes { get; set; } = new TableRowChange[0];
    }

    public enum TableSaveStatus
    {
        Succeeded,

        /// <summary>A row was changed or deleted by someone else since it was read; nothing was saved.</summary>
        Conflict,

        Failed,
        Cancelled,

        /// <summary>Not started (permission, policy, confirmation, backup).</summary>
        Refused
    }

    public sealed class TableSaveResult
    {
        public Guid Id { get; set; }

        public TableSaveStatus Status { get; set; }

        public string Message { get; set; }

        public int Inserted { get; set; }

        public int Updated { get; set; }

        public int Deleted { get; set; }

        /// <summary>The grid row that failed or conflicted.</summary>
        public int? FailedRowNumber { get; set; }

        public int? ErrorNumber { get; set; }

        public BackupResult Backup { get; set; }

        public string HistoryError { get; set; }

        public TimeSpan Duration { get; set; }

        public bool Succeeded => Status == TableSaveStatus.Succeeded;
    }

    /// <summary>The result of checking a value typed into a cell.</summary>
    public sealed class CellValidation
    {
        /// <summary>The typed value (null for NULL).</summary>
        public object Value { get; set; }

        public string Error { get; set; }

        public string Warning { get; set; }

        public bool IsValid => Error == null;
    }

    /// <summary>Selected grid rows to write to a file.</summary>
    public sealed class TableRowsExportRequest
    {
        public ExplorerTableInfo Table { get; set; }

        /// <summary>The columns to write, in output order.</summary>
        public IList<string> Columns { get; set; } = new List<string>();

        /// <summary>Values in <see cref="Columns"/> order.</summary>
        public IList<object[]> Rows { get; set; } = new List<object[]>();

        /// <summary>Selected cells that were cut at <see cref="TableDataPage.MaxCellLength"/> characters.</summary>
        public int TruncatedCells { get; set; }

        public string FilePath { get; set; }

        public ExportFileOptions Options { get; set; } = new ExportFileOptions();
    }

    public sealed class TableRowsExportResult
    {
        public string FilePath { get; set; }

        public long Rows { get; set; }

        public long SizeBytes { get; set; }

        public string Sha256 { get; set; }

        public IList<string> Warnings { get; set; } = new List<string>();

        public string HistoryError { get; set; }
    }
}
