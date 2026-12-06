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
    /// Exports tables of a database on the active connection's server to Excel, CSV, JSON, XML or SQL INSERT files,
    /// optionally with a CREATE TABLE script. Workflow: database and tables, columns, filters and sorting per table,
    /// preview, format and folder, plan (checks everything, writes nothing), export, completion report.
    /// The export only reads: it runs SELECT statements and catalog queries.
    /// </summary>
    public interface IDataExportService
    {
        /// <summary>Raised when an export starts or ends (any thread).</summary>
        event EventHandler RunningChanged;

        bool IsRunning { get; }

        /// <summary>The connected server and its databases (system databases and the tool's own database are marked).</summary>
        Task<OperationResult<ExportTarget>> LoadTargetAsync(CancellationToken cancellationToken);

        Task<OperationResult<IReadOnlyList<ImportTableItem>>> ListTablesAsync(string databaseName, CancellationToken cancellationToken);

        Task<OperationResult<ExportTableDetails>> GetTableAsync(string databaseName, string schema, string table, CancellationToken cancellationToken);

        /// <summary>Problems with the columns, filters or sorting of a table (empty when they can be used).</summary>
        IReadOnlyList<string> CheckSelection(TableSchemaInfo table, ExportTableSelection selection);

        /// <summary>Column names and operators of the filters (never the values), or null when there is no filter.</summary>
        string DescribeFilter(ExportTableSelection selection);

        /// <summary>The first <paramref name="rows"/> rows (at most 1000) with the chosen columns, filters and sorting.</summary>
        Task<OperationResult<ExportPreviewResult>> PreviewAsync(string databaseName, TableSchemaInfo table, ExportTableSelection selection, int rows, CancellationToken cancellationToken);

        /// <summary>The number of rows the filters select.</summary>
        Task<OperationResult<long>> CountAsync(string databaseName, TableSchemaInfo table, ExportTableSelection selection, CancellationToken cancellationToken);

        /// <summary>
        /// Checks the request (permissions, tables, columns, filters, options, folder) and lists the files the export would
        /// write and which of them exist. Writes nothing. Fills <see cref="ExportRequest.FileStamp"/> when it is empty.
        /// </summary>
        Task<OperationResult<ExportPlan>> PlanAsync(ExportRequest request, CancellationToken cancellationToken);

        /// <summary>
        /// Runs the export: plans again, refuses when the plan has problems or files exist without
        /// <see cref="ExportFileOptions.OverwriteExisting"/>, then writes each file to a temporary .partial file and renames it
        /// when complete. Records one history entry per table. Never throws for SQL or file errors.
        /// </summary>
        Task<ExportResult> ExportAsync(ExportRequest request, IProgress<ExportProgress> progress, CancellationToken cancellationToken);

        ReportDocument BuildReport(ExportResult result);

        /// <summary>Writes a report as PDF, Excel, CSV or text.</summary>
        Task<OperationResult<string>> ExportReportAsync(ReportDocument document, ReportFormat format, string filePath, CancellationToken cancellationToken);

        /// <summary>Export history (dbo.DataOperation, operation type Export unless the criteria say otherwise).</summary>
        Task<OperationResult<IReadOnlyList<DataOperationRecord>>> SearchHistoryAsync(DataOperationSearchCriteria criteria, CancellationToken cancellationToken);
    }
}
