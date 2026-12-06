using System;
using System.Collections.Generic;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Models
{
    /// <summary>A database of the connected server, as offered for an export.</summary>
    public sealed class ExportDatabaseItem
    {
        public string Name { get; set; }

        public string State { get; set; }

        public bool IsProduction { get; set; }

        /// <summary>Why the tool does not export from this database (system or the tool's own database), or null.</summary>
        public string Refusal { get; set; }

        public bool CanExport => Refusal == null && string.Equals(State, "ONLINE", StringComparison.OrdinalIgnoreCase);

        public override string ToString()
        {
            return Name;
        }
    }

    /// <summary>The connected server and its databases.</summary>
    public sealed class ExportTarget
    {
        public string ServerName { get; set; }

        public string ProfileName { get; set; }

        public string ConnectedDatabase { get; set; }

        public IReadOnlyList<ExportDatabaseItem> Databases { get; set; } = new ExportDatabaseItem[0];
    }

    /// <summary>A table with what the user should know before exporting it.</summary>
    public sealed class ExportTableDetails
    {
        public TableSchemaInfo Table { get; set; }

        public bool IsProduction { get; set; }

        public IReadOnlyList<string> Notes { get; set; } = new string[0];
    }

    /// <summary>The first rows of a table with the chosen columns, filters and sorting.</summary>
    public sealed class ExportPreviewResult
    {
        public IReadOnlyList<TableColumnInfo> Columns { get; set; } = new TableColumnInfo[0];

        public IList<object[]> Rows { get; set; } = new List<object[]>();

        public bool HasMoreRows { get; set; }

        /// <summary>The SELECT statement that is run (values are parameters, shown as @p0, @p1, ...).</summary>
        public string Sql { get; set; }

        /// <summary>Notes about the filter values (for example a value rounded to the column's scale).</summary>
        public IReadOnlyList<string> Notes { get; set; } = new string[0];
    }

    /// <summary>Everything the user chose for one export.</summary>
    public sealed class ExportRequest
    {
        public const int MaxTables = 500;

        public string DatabaseName { get; set; }

        /// <summary>The tables in export order, each with its columns, filters and sorting.</summary>
        public IList<ExportTableSelection> Tables { get; set; } = new List<ExportTableSelection>();

        public ExportFileOptions Options { get; set; } = new ExportFileOptions();

        /// <summary>Local time used in the file names; filled when the plan is made, so the plan and the export agree.</summary>
        public DateTime? FileStamp { get; set; }

        /// <summary>Command timeout per table read, in seconds (0 = no limit).</summary>
        public int CommandTimeoutSeconds { get; set; } = 600;

        public ExportRequest Clone()
        {
            return new ExportRequest
            {
                DatabaseName = DatabaseName,
                Tables = (Tables ?? new List<ExportTableSelection>()).Select(t => t.Clone()).ToList(),
                Options = (Options ?? new ExportFileOptions()).Clone(),
                FileStamp = FileStamp,
                CommandTimeoutSeconds = CommandTimeoutSeconds
            };
        }
    }

    /// <summary>What a planned file holds.</summary>
    public enum ExportFileKind
    {
        Data,

        /// <summary>A SQL script with CREATE statements only.</summary>
        Structure,

        /// <summary>A SQL script with CREATE statements and INSERT statements.</summary>
        StructureAndData
    }

    /// <summary>One file the export writes.</summary>
    public sealed class ExportPlannedFile
    {
        public string FileName { get; set; }

        public string FullPath { get; set; }

        public ExportFileFormat Format { get; set; }

        public ExportFileKind Kind { get; set; }

        /// <summary>The tables written to the file (schema.name), in order.</summary>
        public IList<string> Tables { get; set; } = new List<string>();

        public bool Exists { get; set; }

        public bool HasData => Kind != ExportFileKind.Structure;

        public bool HasStructure => Kind != ExportFileKind.Data;
    }

    /// <summary>The files an export would write and what prevents it.</summary>
    public sealed class ExportPlan
    {
        public string ServerName { get; set; }

        public string DatabaseName { get; set; }

        public bool IsProduction { get; set; }

        public string DestinationFolder { get; set; }

        /// <summary>The destination folder does not exist yet; the export creates it.</summary>
        public bool CreatesFolder { get; set; }

        public IList<ExportPlannedFile> Files { get; set; } = new List<ExportPlannedFile>();

        /// <summary>Problems that prevent the export (nothing is written while there are any).</summary>
        public IList<string> Problems { get; set; } = new List<string>();

        public IList<string> Warnings { get; set; } = new List<string>();

        public bool CanExport => Problems.Count == 0;

        /// <summary>Files that exist and would be replaced (only allowed with "Replace existing files").</summary>
        public IEnumerable<ExportPlannedFile> ExistingFiles => Files.Where(f => f.Exists);
    }

    /// <summary>The outcome for one table.</summary>
    public sealed class ExportTableResult
    {
        public Guid HistoryId { get; set; }

        public string Table { get; set; }

        public int ColumnCount { get; set; }

        public bool Filtered { get; set; }

        /// <summary>Column names and operators of the filter (never values), or null.</summary>
        public string FilterDescription { get; set; }

        public long Rows { get; set; }

        /// <summary>The files the table was written to (data file first).</summary>
        public IList<string> Files { get; set; } = new List<string>();

        public DataOperationStatus Status { get; set; } = DataOperationStatus.Running;

        public string Message { get; set; }

        public int? ErrorNumber { get; set; }

        public TimeSpan Duration { get; set; }
    }

    /// <summary>A file that was written completely.</summary>
    public sealed class ExportFileResult
    {
        public string FileName { get; set; }

        public string FullPath { get; set; }

        public ExportFileFormat Format { get; set; }

        public ExportFileKind Kind { get; set; }

        public long SizeBytes { get; set; }

        public string Sha256 { get; set; }

        public IList<string> Tables { get; set; } = new List<string>();
    }

    public sealed class ExportLogLine
    {
        public DateTime TimeUtc { get; set; }

        public string Level { get; set; }

        public string Message { get; set; }
    }

    /// <summary>The outcome of an export.</summary>
    public sealed class ExportResult
    {
        public Guid Id { get; set; }

        public DataOperationStatus Status { get; set; }

        public string Message { get; set; }

        public string ServerName { get; set; }

        public string DatabaseName { get; set; }

        public bool IsProduction { get; set; }

        public ExportFileOptions Options { get; set; }

        public string DestinationFolder { get; set; }

        public DateTime StartedUtc { get; set; }

        public TimeSpan Duration { get; set; }

        public string ExecutedBy { get; set; }

        public long TotalRows => Tables.Sum(t => t.Rows);

        public IList<ExportTableResult> Tables { get; } = new List<ExportTableResult>();

        public IList<ExportFileResult> Files { get; } = new List<ExportFileResult>();

        public IList<string> Warnings { get; } = new List<string>();

        public IList<ExportLogLine> Log { get; } = new List<ExportLogLine>();

        /// <summary>Why the export was not recorded in the history, or null.</summary>
        public string HistoryError { get; set; }

        /// <summary>True when the export did not start (refused before anything was written).</summary>
        public bool Refused { get; set; }
    }
}
