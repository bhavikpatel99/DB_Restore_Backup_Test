using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Interfaces
{
    /// <summary>The Custom SQL Query Editor: tabs with their own connection, checked execution, transactions, history.</summary>
    public interface IQueryEditorService
    {
        /// <summary>Raised when a tab's connection, database or transaction state changed outside an execution (any thread).</summary>
        event EventHandler TabsChanged;

        IReadOnlyList<QueryTab> Tabs { get; }

        QueryEditorSettings LoadSettings();

        void SaveSettings(QueryEditorSettings settings);

        /// <summary>The active connection's server and its databases (with production and read-only flags).</summary>
        Task<OperationResult<QueryEditorTarget>> LoadTargetAsync(CancellationToken cancellationToken);

        /// <summary>A new tab in the database of the active connection (no connection is opened yet).</summary>
        QueryTab CreateTab();

        /// <summary>Switches a tab to another database of the same server (the explicit choice in the database list).</summary>
        Task<OperationResult> ChangeDatabaseAsync(QueryTab tab, string databaseName, CancellationToken cancellationToken);

        /// <summary>Checks a request: what would run, where, what is refused and what must be confirmed. Runs nothing.</summary>
        Task<QueryExecutionPlan> PlanAsync(QueryTab tab, QueryExecutionRequest request, CancellationToken cancellationToken);

        /// <summary>Runs a plan returned by <see cref="PlanAsync"/> for the same tab (the latest one).</summary>
        /// <param name="confirmed">The user confirmed the plan's confirmations (and typed the confirmation text, if any).</param>
        Task<QueryExecutionResult> ExecuteAsync(QueryExecutionPlan plan, bool confirmed, IProgress<QueryExecutionProgress> progress, CancellationToken cancellationToken);

        /// <summary>Re-reads @@TRANCOUNT of the tab's session.</summary>
        Task<int> RefreshTransactionStateAsync(QueryTab tab);

        Task<OperationResult> CommitAsync(QueryTab tab);

        Task<OperationResult> RollbackAsync(QueryTab tab);

        /// <summary>Closes the tab's connection (an open transaction is rolled back) and forgets the tab.</summary>
        Task CloseTabAsync(QueryTab tab);

        /// <summary>Names for code completion in the tab's database (cached; <paramref name="refresh"/> re-reads).</summary>
        Task<OperationResult<SqlCompletionCatalog>> GetCatalogAsync(QueryTab tab, bool refresh, CancellationToken cancellationToken);

        /// <summary>This user's recent queries on this computer (text with secrets masked), newest first.</summary>
        IReadOnlyList<LocalQueryHistoryEntry> GetLocalHistory();

        void ClearLocalHistory();

        /// <summary>Recorded query executions on the active server (metadata only), newest first.</summary>
        Task<OperationResult<IReadOnlyList<DataOperationRecord>>> GetHistoryAsync(CancellationToken cancellationToken);
    }
}
