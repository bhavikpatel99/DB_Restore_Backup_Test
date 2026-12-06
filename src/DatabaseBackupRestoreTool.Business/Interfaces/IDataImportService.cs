using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Reporting;

namespace DatabaseBackupRestoreTool.Business.Interfaces
{
    /// <summary>
    /// Imports Excel, CSV, JSON, XML and SQL INSERT files into a table of a database on the active connection's server.
    /// Workflow: target and table, file and preview, mapping, validation (changes nothing), confirmation, import, report.
    /// </summary>
    public interface IDataImportService
    {
        /// <summary>Raised when an import starts or ends (any thread).</summary>
        event EventHandler RunningChanged;

        bool IsRunning { get; }

        /// <summary>The format implied by the file extension, or null.</summary>
        ImportFileFormat? DetectFormat(string filePath);

        /// <summary>The connected server and its databases (system databases and the tool's own database are marked).</summary>
        Task<OperationResult<ImportTarget>> LoadTargetAsync(CancellationToken cancellationToken);

        Task<OperationResult<IReadOnlyList<ImportTableItem>>> ListTablesAsync(string databaseName, CancellationToken cancellationToken);

        Task<OperationResult<ImportTableDetails>> GetTableAsync(string databaseName, string schema, string table, CancellationToken cancellationToken);

        /// <summary>Columns, the first rows (preview) and the choices of a file. Reads at most the preview rows.</summary>
        Task<OperationResult<ImportFileInfo>> InspectFileAsync(ImportFileOptions options, CancellationToken cancellationToken);

        /// <summary>
        /// Matches file columns to table columns by name (exact, then ignoring case, spaces, underscores and dashes), marks
        /// the primary key (or a unique key) as key columns and picks the empty-value handling from the column definition.
        /// Returns one mapping per importable column.
        /// </summary>
        IList<ImportColumnMapping> AutoMap(TableSchemaInfo table, IReadOnlyList<ImportSourceColumn> sourceColumns, ImportMode mode, ImportIdentityHandling identity);

        /// <summary>
        /// Reads the whole file, converts and checks every value (types, lengths, required values, duplicate keys in the file),
        /// compares the keys with the table and returns the plan. Nothing is changed in the database.
        /// </summary>
        Task<OperationResult<ImportValidationReport>> ValidateAsync(ImportRequest request, IProgress<ImportProgress> progress, CancellationToken cancellationToken);

        /// <summary>
        /// Runs a validated import after the user confirmed it. Refuses when the file, the table or the connection changed
        /// since the validation, or when the confirmation or a required backup is missing. Never throws for SQL errors.
        /// </summary>
        Task<ImportResult> ImportAsync(ImportValidationReport plan, ImportConfirmation confirmation, IProgress<ImportProgress> progress, CancellationToken cancellationToken);

        ReportDocument BuildValidationReport(ImportValidationReport report);

        ReportDocument BuildResultReport(ImportResult result);

        /// <summary>Writes a report as PDF, Excel, CSV or text.</summary>
        Task<OperationResult<string>> ExportReportAsync(ReportDocument document, ReportFormat format, string filePath, CancellationToken cancellationToken);

        /// <summary>Import history (dbo.DataOperation, operation type Import unless the criteria say otherwise).</summary>
        Task<OperationResult<IReadOnlyList<DataOperationRecord>>> SearchHistoryAsync(DataOperationSearchCriteria criteria, CancellationToken cancellationToken);

        Task<OperationResult<DataOperationDetail>> GetHistoryAsync(Guid dataOperationId, CancellationToken cancellationToken);
    }
}
