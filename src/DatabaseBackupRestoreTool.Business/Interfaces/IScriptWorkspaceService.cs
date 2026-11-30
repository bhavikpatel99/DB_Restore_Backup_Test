using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;

namespace DatabaseBackupRestoreTool.Business.Interfaces
{
    /// <summary>
    /// SQL script folder management (workflow steps 7-8): local copies of the active repository selection,
    /// download/refresh, change detection, preview, comparison and script selection. Never executes anything.
    /// </summary>
    public interface IScriptWorkspaceService
    {
        /// <summary>Raised after a scan, a download or a selection change (any thread).</summary>
        event EventHandler WorkspaceChanged;

        /// <summary>The last scanned workspace, or null.</summary>
        ScriptWorkspace Current { get; }

        /// <summary>Relative paths of the selected scripts in execution order.</summary>
        IReadOnlyList<string> SelectedPaths { get; }

        /// <summary>Local folder for the active repository selection (null when none is active).</summary>
        string GetLocalRoot();

        /// <summary>Compares the local folder with the active repository selection. Fails when no repository is active.</summary>
        Task<OperationResult<ScriptWorkspace>> ScanAsync(CancellationToken cancellationToken);

        SyncPlan BuildPlan(ScriptWorkspace workspace);

        /// <summary>Downloads according to the plan and the user's decisions, then rescans.</summary>
        Task<SyncResult> DownloadAsync(SyncPlan plan, SyncDecisions decisions, IProgress<SyncProgress> progress, CancellationToken cancellationToken);

        /// <summary>Local content when downloaded, otherwise the repository version.</summary>
        Task<OperationResult<ScriptPreview>> PreviewAsync(ScriptFileInfo file, CancellationToken cancellationToken);

        /// <summary>Line diff between the repository version and the local copy.</summary>
        Task<OperationResult<ScriptComparison>> CompareAsync(ScriptFileInfo file, CancellationToken cancellationToken);

        /// <summary>Sets the selected scripts (only scripts present locally can be selected); returns the effective selection.</summary>
        IReadOnlyList<string> SetSelection(IEnumerable<string> relativePaths);

        /// <summary>
        /// Stores the execution order (relative paths, first = executed first) in the manifest of the local folder
        /// and rescans. Null restores the natural order. Requires downloaded scripts.
        /// </summary>
        Task<OperationResult<ScriptWorkspace>> SetExecutionOrderAsync(IReadOnlyList<string> orderedPaths, CancellationToken cancellationToken);
    }
}
