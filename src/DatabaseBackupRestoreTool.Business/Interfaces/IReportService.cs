using System;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Reporting;

namespace DatabaseBackupRestoreTool.Business.Interfaces
{
    /// <summary>
    /// Execution history and reports (Execution History and Reports pages): searching earlier script executions and
    /// test runs, building their reports and exporting them to PDF, Excel, CSV and text.
    /// <list type="bullet">
    /// <item>The history comes from the application database; runs of this application session that were not saved
    /// there are listed as well.</item>
    /// <item>Search values are passed to stored procedures as parameters only.</item>
    /// <item>Reports contain no passwords, tokens or connection strings.</item>
    /// </list>
    /// </summary>
    public interface IReportService
    {
        /// <summary>The application database is configured, so earlier sessions can be searched.</summary>
        bool HistoryAvailable { get; }

        /// <summary>The Reports folder from the settings (default export location).</summary>
        string ReportsFolder { get; }

        Task<OperationResult<HistoryFilterValues>> GetFilterValuesAsync(CancellationToken cancellationToken);

        Task<OperationResult<HistorySearchResult>> SearchAsync(HistoryQuery query, CancellationToken cancellationToken);

        Task<OperationResult<ExecutionReport>> GetReportAsync(HistoryKind kind, Guid id, CancellationToken cancellationToken);

        /// <summary>
        /// The most recent run: this application session's last execution or test run (of the given kind, or whichever
        /// finished last), else the newest one in the history. Fails when there is none.
        /// </summary>
        Task<OperationResult<ExecutionReport>> GetLatestAsync(HistoryKind? kind, CancellationToken cancellationToken);

        /// <summary>A file path in the Reports folder for the report in the format, for example Execution_SalesDb_20261203_101500_6f1d3c52.pdf.</summary>
        string DefaultExportPath(ExecutionReport report, ReportFormat format);

        /// <summary>Writes the report (or only its log, for <see cref="ReportFormat.LogText"/>) to the file. Returns the path.</summary>
        Task<OperationResult<string>> ExportAsync(ExecutionReport report, ReportFormat format, string filePath, CancellationToken cancellationToken);

        /// <summary>Records that the report was viewed (workflow step "Report viewed").</summary>
        Task MarkViewedAsync(ExecutionReport report);
    }
}
