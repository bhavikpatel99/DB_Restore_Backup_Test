using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Interfaces
{
    /// <summary>
    /// The Database Explorer: the structure of the active server's databases (catalog only), paged table data, and an
    /// explicit edit mode whose changes are validated, confirmed and saved in one transaction.
    /// </summary>
    public interface IDatabaseExplorerService
    {
        /// <summary>The server of the active connection and its databases.</summary>
        Task<OperationResult<ExplorerServer>> LoadServerAsync(CancellationToken cancellationToken);

        /// <summary>The user objects and schemas of a database.</summary>
        Task<OperationResult<DatabaseContents>> LoadDatabaseAsync(string databaseName, CancellationToken cancellationToken);

        /// <summary>Definition, parameters, columns, properties and dependencies of a view, procedure, function or trigger.</summary>
        Task<OperationResult<ExplorerObjectDetails>> LoadObjectAsync(string databaseName, ExplorerObject obj, CancellationToken cancellationToken);

        /// <summary>Columns, keys, indexes, constraints, dependencies and properties of a table, and what may be done with its rows.</summary>
        Task<OperationResult<ExplorerTableInfo>> LoadTableAsync(string databaseName, string schema, string table, CancellationToken cancellationToken);

        /// <summary>Reads one page of rows (never the whole table).</summary>
        Task<OperationResult<TableDataPage>> ReadPageAsync(TableDataRequest request, CancellationToken cancellationToken);

        /// <summary>Checks text typed into a cell; null text means NULL. Values are read in the invariant format the grid shows.</summary>
        CellValidation ValidateCell(TableColumnInfo column, string text);

        /// <summary>Why a cell cannot be edited, or null.</summary>
        string ReadOnlyReason(ExplorerTableInfo table, TableColumnInfo column, bool inserting, bool truncated);

        /// <summary>The text a grid shows for a value (invariant, exact: dates as yyyy-MM-dd HH:mm:ss.fffffff, binary as 0x...).</summary>
        string CellText(object value, TableColumnInfo column);

        /// <summary>Checks the pending edits and describes what saving does. Changes nothing.</summary>
        Task<TableSavePlan> PlanSaveAsync(TableSaveRequest request, CancellationToken cancellationToken);

        /// <summary>
        /// Saves the planned edits in one transaction (after the backup the policy requires on production). Production
        /// needs <paramref name="confirmationText"/> equal to the database name.
        /// </summary>
        Task<TableSaveResult> SaveAsync(TableSavePlan plan, string confirmationText, IProgress<string> progress, CancellationToken cancellationToken);

        /// <summary>Writes selected rows to a CSV, Excel, JSON, XML or SQL INSERT file.</summary>
        Task<OperationResult<TableRowsExportResult>> ExportRowsAsync(TableRowsExportRequest request, CancellationToken cancellationToken);

        /// <summary>Tab-separated text of cells for the clipboard (NULL as empty text).</summary>
        string CopyText(IReadOnlyList<TableColumnInfo> columns, IEnumerable<object[]> rows, bool includeHeaders);

        /// <summary>A SELECT TOP script for the Query Editor (opened, never run automatically).</summary>
        string BuildSelectScript(ExplorerTableInfo table, int top);

        /// <summary>Whether the current user may view or edit rows (for enabling buttons; the service checks again).</summary>
        bool CanViewData { get; }

        bool CanEditData { get; }
    }
}
