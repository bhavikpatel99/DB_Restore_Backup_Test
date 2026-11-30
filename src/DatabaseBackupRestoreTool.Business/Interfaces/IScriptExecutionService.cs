using System;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;

namespace DatabaseBackupRestoreTool.Business.Interfaces
{
    /// <summary>
    /// Executes downloaded SQL scripts against the active connection. Execution always takes two explicit
    /// steps: <see cref="PrepareAsync"/> reads, hashes, splits and validates the scripts and lists the warnings;
    /// <see cref="ExecuteAsync"/> runs exactly the reviewed content after the user confirmed.
    /// </summary>
    public interface IScriptExecutionService
    {
        /// <summary>Raised when an execution starts or ends.</summary>
        event EventHandler RunningChanged;

        bool IsRunning { get; }

        /// <summary>The last completed session of this application session, or null.</summary>
        ExecutionSessionResult LastResult { get; }

        Task<OperationResult<ExecutionPlan>> PrepareAsync(ExecutionRequest request, CancellationToken cancellationToken);

        /// <summary>
        /// Runs a prepared plan. Cancelling the token stops the running batch (the server is asked to cancel it) and
        /// skips the remaining scripts. Never throws for script errors; the result describes every script.
        /// </summary>
        Task<ExecutionSessionResult> ExecuteAsync(ExecutionPlan plan, ExecutionConfirmation confirmation, IProgress<ExecutionProgress> progress, CancellationToken cancellationToken);
    }
}
