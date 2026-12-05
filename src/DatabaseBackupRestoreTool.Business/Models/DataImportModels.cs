using System;
using System.Collections.Generic;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.Import;

namespace DatabaseBackupRestoreTool.Business.Models
{
    /// <summary>A database of the connected server, as offered for an import.</summary>
    public sealed class ImportDatabaseItem
    {
        public string Name { get; set; }

        public string State { get; set; }

        public bool IsProduction { get; set; }

        /// <summary>Why the tool never imports into this database (system or the tool's own database), or null.</summary>
        public string Refusal { get; set; }

        public bool CanImport => Refusal == null && string.Equals(State, "ONLINE", StringComparison.OrdinalIgnoreCase);

        public override string ToString()
        {
            return Name;
        }
    }

    /// <summary>The connected server and its databases.</summary>
    public sealed class ImportTarget
    {
        public string ServerName { get; set; }

        public string ProfileName { get; set; }

        /// <summary>The database of the active connection (selected first).</summary>
        public string ConnectedDatabase { get; set; }

        public IReadOnlyList<ImportDatabaseItem> Databases { get; set; } = new ImportDatabaseItem[0];
    }

    /// <summary>A destination table with what the user should know before importing into it.</summary>
    public sealed class ImportTableDetails
    {
        public TableSchemaInfo Table { get; set; }

        public bool IsProduction { get; set; }

        /// <summary>Notes about the table (triggers, references, temporal, columns that cannot be imported).</summary>
        public IReadOnlyList<string> Notes { get; set; } = new string[0];
    }

    /// <summary>Everything the user chose for one import.</summary>
    public sealed class ImportRequest
    {
        public const int MinBatchSize = 100;
        public const int MaxBatchSize = 100000;
        public const int DefaultBatchSize = 5000;

        public string DatabaseName { get; set; }

        /// <summary>The table as read when it was selected (the import refuses to run if it changed since).</summary>
        public TableSchemaInfo Table { get; set; }

        public ImportFileOptions File { get; set; }

        /// <summary>One entry per destination column (unmapped columns may be left out).</summary>
        public IList<ImportColumnMapping> Mappings { get; set; } = new List<ImportColumnMapping>();

        public ImportMode Mode { get; set; }

        public ImportTransactionMode TransactionMode { get; set; }

        public ImportExistingRowHandling ExistingRows { get; set; }

        public ImportInvalidRowHandling InvalidRows { get; set; }

        public ImportIdentityHandling Identity { get; set; }

        public int BatchSize { get; set; } = DefaultBatchSize;

        /// <summary>Seconds each statement may run (bulk copy of a batch, apply of a batch).</summary>
        public int CommandTimeoutSeconds { get; set; } = 300;

        public ImportRequest Clone()
        {
            var copy = (ImportRequest)MemberwiseClone();
            copy.File = File == null ? null : File.Clone();
            copy.Mappings = Mappings == null ? new List<ImportColumnMapping>() : Mappings.Select(m => m.Clone()).ToList();
            return copy;
        }
    }

    /// <summary>Rows with the same problem in the same column, counted.</summary>
    public sealed class ImportIssueSummary
    {
        public string Column { get; set; }

        public ImportIssueSeverity Severity { get; set; }

        public string Message { get; set; }

        public long Count { get; set; }

        public long FirstRowNumber { get; set; }

        public string FirstLocation { get; set; }
    }

    /// <summary>
    /// The result of validating an import, and the plan to run it. Nothing in the database is changed by validation.
    /// The import refuses to run when the file, the table or the request changed since.
    /// </summary>
    public sealed class ImportValidationReport
    {
        public const int MaxListedIssues = 1000;

        public Guid Id { get; set; }

        public DateTime ValidatedUtc { get; set; }

        public ImportRequest Request { get; set; }

        public string ServerName { get; set; }

        public string ProfileName { get; set; }

        public string DatabaseName { get; set; }

        public string TableName { get; set; }

        public bool IsProduction { get; set; }

        public string FileName { get; set; }

        public long FileSizeBytes { get; set; }

        public DateTime FileLastWriteUtc { get; set; }

        public string FileSha256 { get; set; }

        public IReadOnlyList<ImportSourceColumn> SourceColumns { get; set; } = new ImportSourceColumn[0];

        // ---- counts

        public long RowsRead { get; set; }

        public long ValidRows { get; set; }

        public long InvalidRows { get; set; }

        /// <summary>Rows with a warning but valid (rounded values, dropped time of day, ...).</summary>
        public long RowsWithWarnings { get; set; }

        public long DuplicateKeyRows { get; set; }

        public long ErrorCount { get; set; }

        public long WarningCount { get; set; }

        /// <summary>The first <see cref="MaxListedIssues"/> issues (with the offending value for display; never stored).</summary>
        public IList<ImportIssue> Issues { get; } = new List<ImportIssue>();

        public IList<ImportIssueSummary> IssueSummary { get; } = new List<ImportIssueSummary>();

        /// <summary>Problems that prevent the import (mapping, table, permissions). Rows are not the subject here.</summary>
        public IList<string> BlockingErrors { get; } = new List<string>();

        /// <summary>General warnings shown before the import (key is not unique, triggers, replace deletes N rows, ...).</summary>
        public IList<string> Warnings { get; } = new List<string>();

        public IList<string> FileWarnings { get; } = new List<string>();

        // ---- comparison with the table

        /// <summary>True when the key values were compared with the table.</summary>
        public bool KeysChecked { get; set; }

        public long KeysMatched { get; set; }

        public long KeysNotMatched { get; set; }

        public long KeysAmbiguous { get; set; }

        public long? TableRowCount { get; set; }

        public long ExpectedInserts { get; set; }

        public long ExpectedUpdates { get; set; }

        public long ExpectedSkips { get; set; }

        public long ExpectedDeletes { get; set; }

        /// <summary>The same file was imported into the same table before (by SHA-256).</summary>
        public DataOperationRecord PreviousImport { get; set; }

        // ---- safety

        public bool BackupAvailable { get; set; }

        public string BackupUnavailableReason { get; set; }

        /// <summary>The security policy requires a backup (production).</summary>
        public bool BackupRequired { get; set; }

        /// <summary>A backup is suggested (production, Replace, Update, or the user's preference).</summary>
        public bool BackupRecommended { get; set; }

        public string BackupFolder { get; set; }

        public string BackupFileName { get; set; }

        /// <summary>The text the user must type to confirm (Replace Data or production), or null.</summary>
        public string ConfirmationText { get; set; }

        public bool RequiresTypedConfirmation => !string.IsNullOrEmpty(ConfirmationText);

        public bool CanImport => BlockingErrors.Count == 0 && ValidRows > 0 && (InvalidRows == 0 || Request.InvalidRows == ImportInvalidRowHandling.SkipRow);

        /// <summary>Why the import cannot start, or null.</summary>
        public string CannotImportReason
        {
            get
            {
                if (BlockingErrors.Count > 0)
                {
                    return BlockingErrors[0];
                }

                if (ValidRows == 0)
                {
                    return RowsRead == 0 ? "The file has no data rows." : "No row is valid.";
                }

                if (InvalidRows > 0 && Request.InvalidRows == ImportInvalidRowHandling.StopImport)
                {
                    return InvalidRows.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)
                           + " row(s) are invalid. Correct the file, change the mapping, or choose to skip invalid rows.";
                }

                return null;
            }
        }

        /// <summary>The engine's plan (columns, keys, defaults). Internal to the business layer.</summary>
        internal SqlImportPlan EnginePlan { get; set; }

        /// <summary>Source ordinal for each column of <see cref="EnginePlan"/>.</summary>
        internal int[] SourceOrdinals { get; set; }

        internal string TableSignature { get; set; }

        internal string RequestFingerprint { get; set; }
    }

    /// <summary>The user's answer to the confirmation before an import.</summary>
    public sealed class ImportConfirmation
    {
        public bool CreateBackup { get; set; }

        /// <summary>What the user typed (Replace Data or production).</summary>
        public string TypedConfirmation { get; set; }
    }

    public enum ImportStage
    {
        Validating,
        CheckingKeys,
        BackingUp,
        Importing,
        Finishing
    }

    public sealed class ImportProgress
    {
        public ImportStage Stage { get; set; }

        public string Message { get; set; }

        /// <summary>0..100 when known.</summary>
        public int? Percent { get; set; }

        public long RowsRead { get; set; }

        public long RowsSent { get; set; }

        public long Inserted { get; set; }

        public long Updated { get; set; }

        public long Deleted { get; set; }

        public long Skipped { get; set; }

        public int Batch { get; set; }
    }

    public sealed class ImportLogLine
    {
        public DateTime TimeUtc { get; set; }

        /// <summary>Information, Warning or Error.</summary>
        public string Level { get; set; }

        public string Message { get; set; }
    }

    /// <summary>The final report of an import.</summary>
    public sealed class ImportResult
    {
        public Guid Id { get; set; }

        public DataOperationStatus Status { get; set; }

        public string Message { get; set; }

        public ImportValidationReport Plan { get; set; }

        public DateTime StartedUtc { get; set; }

        public TimeSpan Duration { get; set; }

        public long RowsRead { get; set; }

        public long RowsSent { get; set; }

        public long Inserted { get; set; }

        public long Updated { get; set; }

        public long Deleted { get; set; }

        /// <summary>Insert Only: keys that already existed (skipped).</summary>
        public long SkippedExisting { get; set; }

        /// <summary>Update Existing: keys without a match (skipped).</summary>
        public long NotFound { get; set; }

        /// <summary>Invalid rows left out.</summary>
        public long Rejected { get; set; }

        public int Batches { get; set; }

        public int BatchesCommitted { get; set; }

        public long RowsCommitted { get; set; }

        public bool RolledBack { get; set; }

        public int? ErrorNumber { get; set; }

        public string ErrorMessage { get; set; }

        public string Hint { get; set; }

        public long? FailedFirstRow { get; set; }

        public long? FailedLastRow { get; set; }

        public long? ConflictRowNumber { get; set; }

        public BackupResult Backup { get; set; }

        /// <summary>The history could not be written (the import itself is not affected).</summary>
        public string HistoryError { get; set; }

        public string ExecutedBy { get; set; }

        public IList<ImportLogLine> Log { get; } = new List<ImportLogLine>();

        /// <summary>Committed changes (counts of a rolled-back transaction are already zero).</summary>
        public bool ChangedData => Inserted + Updated + Deleted > 0;
    }
}
