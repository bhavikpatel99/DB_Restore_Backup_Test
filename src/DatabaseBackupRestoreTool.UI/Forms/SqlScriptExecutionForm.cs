using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.UI.Controls;
using DatabaseBackupRestoreTool.UI.Infrastructure;
using DatabaseBackupRestoreTool.UI.Models;
using DatabaseBackupRestoreTool.UI.Navigation;
using DatabaseBackupRestoreTool.UI.Services;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Forms
{
    /// <summary>
    /// SQL Scripts module.
    /// Phase 4: local script folder management (download / refresh, change detection, search, preview, compare, selection).
    /// Phase 5: execution dashboard - Run Selected / Run All against the active connection with a review and explicit
    /// confirmation, live status per script, progress, Stop Execution, execution order and the execution log.
    /// Downloaded scripts are never executed automatically.
    /// </summary>
    public partial class SqlScriptExecutionForm : Form, IModulePage, IApplicationCloseGuard
    {
        /// <summary>Entries shown in the live log; the complete log is in View Logs.</summary>
        private const int MaxLiveLogEntries = 2000;

        private readonly IScriptWorkspaceService _workspaceService;
        private readonly IActiveRepositoryContext _activeRepository;
        private readonly IActiveConnectionContext _activeConnection;
        private readonly IScriptExecutionService _execution;
        private readonly AppSettings _settings;
        private readonly INavigationService _navigation;
        private readonly IDialogService _dialogs;
        private readonly IStatusService _status;
        private readonly IAppLogger _logger;
        private readonly HashSet<string> _checked = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, ScriptRunResult> _results = new Dictionary<string, ScriptRunResult>(StringComparer.Ordinal);
        private readonly List<ExecutionLogRecord> _liveLog = new List<ExecutionLogRecord>();
        private readonly System.Windows.Forms.Timer _logTimer = new System.Windows.Forms.Timer { Interval = 300 };

        private ScriptWorkspace _workspace;
        private bool _isBusy;
        private bool _isExecuting;
        private bool _logDirty;
        private bool _needsRescan = true;
        private bool _suppressGridEvents;
        private CancellationTokenSource _operation;
        private ScriptFileInfo _shownFile;
        private ExecutionSessionResult _lastSession;
        private string _resultsRoot;

        private readonly RoleGate _gate;

        public SqlScriptExecutionForm(
            IScriptWorkspaceService workspaceService,
            IActiveRepositoryContext activeRepository,
            IActiveConnectionContext activeConnection,
            IScriptExecutionService execution,
            AppSettings settings,
            INavigationService navigation,
            IDialogService dialogs,
            IStatusService status,
            IAppLogger logger,
            IAuthorizationService authorization)
        {
            _workspaceService = workspaceService;
            _activeRepository = activeRepository;
            _activeConnection = activeConnection;
            _execution = execution;
            _settings = settings;
            _navigation = navigation;
            _dialogs = dialogs;
            _status = status;
            _logger = logger.ForContext<SqlScriptExecutionForm>();

            _gate = new RoleGate(authorization, this, UpdateButtons);
            InitializeComponent();
            _gate.ToolTip = toolTip;
            Disposed += (sender, e) => _gate.Dispose();
            ApplyTheme();
            ShowFileDetails(null);
            UpdateTarget();
            RenderLog();

            _logTimer.Tick += LogTimer_Tick;
            _activeRepository.Changed += ActiveRepository_Changed;
            _activeConnection.Changed += ActiveConnection_Changed;
            Disposed += (sender, e) =>
            {
                _activeRepository.Changed -= ActiveRepository_Changed;
                _activeConnection.Changed -= ActiveConnection_Changed;
                _logTimer.Dispose();
                CancelOperation();
            };
        }

        // ------------------------------------------------------------------ IModulePage

        public void OnNavigatedTo()
        {
            UpdateTarget();
            if (_isExecuting)
            {
                UpdateButtons();
                return;
            }

            if (_needsRescan || _workspace == null)
            {
                Rescan(false);
            }
            else
            {
                UpdateBanner();
                UpdateButtons();
            }
        }

        public bool CanNavigateAway()
        {
            if (!_isBusy || _isExecuting)
            {
                // An execution keeps running in the background; its progress stays on this page.
                return true;
            }

            if (_dialogs.Confirm("SQL Scripts", "A download is in progress. Cancel it and leave this page?"))
            {
                CancelOperation();
                return true;
            }

            return false;
        }

        public bool CanCloseApplication()
        {
            if (!_isExecuting)
            {
                return true;
            }

            _dialogs.ShowWarning("SQL Scripts", "Scripts are being executed. Use Stop Execution on the SQL Scripts page and wait until the "
                                                + "execution has stopped before closing the application.");
            return false;
        }

        // ------------------------------------------------------------------ setup

        private void SqlScriptExecutionForm_Load(object sender, EventArgs e)
        {
            NativeMethods.SetCueBanner(txtSearch, "Search scripts by name or folder");
        }

        private void ApplyTheme()
        {
            AutoScrollMinSize = new Size(UiScale.Px(1000), UiScale.Px(700));
            BackColor = AppTheme.ContentBackground;
            tlpRoot.BackColor = AppTheme.ContentBackground;
            splitMain.BackColor = AppTheme.ContentBackground;
            splitMain.Panel1.BackColor = splitMain.Panel2.BackColor = AppTheme.ContentBackground;
            tlpBottom.BackColor = AppTheme.ContentBackground;
            lblScriptsTitle.Font = lblPreviewTitle.Font = lblLogTitle.Font = AppTheme.HeadingFont;
            lblScriptsTitle.ForeColor = lblPreviewTitle.ForeColor = lblLogTitle.ForeColor = AppTheme.TextPrimary;
            lblTarget.ForeColor = AppTheme.TextPrimary;
            lblPolicy.ForeColor = lblTransaction.ForeColor = lblTimeout.ForeColor = AppTheme.TextSecondary;
            lblRunHint.ForeColor = AppTheme.TextMuted;
            lblRunHint.Font = AppTheme.SmallFont;
            lblBannerTitle.Font = AppTheme.SemiboldFont;
            lblBannerTitle.ForeColor = AppTheme.TextPrimary;
            lblBannerDetail.ForeColor = AppTheme.TextSecondary;
            lblSummary.ForeColor = AppTheme.TextSecondary;
            lblProgress.ForeColor = AppTheme.TextSecondary;

            ThemeHelper.StyleGrid(dgvScripts);
            dgvScripts.ReadOnly = false;
            dgvScripts.MultiSelect = false;
            colSelect.ReadOnly = false;
            colOrder.DefaultCellStyle.ForeColor = AppTheme.TextMuted;
            colFilePath.DefaultCellStyle.ForeColor = AppTheme.TextSecondary;
            colTime.DefaultCellStyle.ForeColor = colRows.DefaultCellStyle.ForeColor = AppTheme.TextSecondary;

            ThemeHelper.StylePrimaryButton(btnDownload);
            ThemeHelper.StylePrimaryButton(btnRunSelected);
            foreach (Button button in new[] { btnStop, btnRescan, btnOpenFolder, btnSelectAll, btnDeselectAll, btnPreview, btnCompare, btnOpenFile, btnCancelProgress,
                                              btnRunAll, btnClearResults, btnViewLogs, btnMoveUp, btnMoveDown, btnResetOrder })
            {
                ThemeHelper.StyleSecondaryButton(button);
            }

            btnStop.ForeColor = AppTheme.Danger;
            btnStop.Font = AppTheme.SemiboldFont;
            cboFailurePolicy.Items.AddRange(new object[] { "Stop on first failure", "Continue on failure" });
            cboFailurePolicy.SelectedIndex = 0;
            cboTransactionMode.Items.AddRange(new object[] { "No transaction (as in SSMS)", "Transaction per script" });
            cboTransactionMode.SelectedIndex = 0;
            nudTimeout.Value = Math.Max(nudTimeout.Minimum, Math.Min(nudTimeout.Maximum, _settings.DefaultCommandTimeoutSeconds));

            rtbPreview.BackColor = AppTheme.Surface;
            rtbLog.BackColor = AppTheme.Surface;
            toolTip.SetToolTip(btnDownload, "Download new and changed scripts from the selected repository folder (local edits are never overwritten without confirmation)");
            toolTip.SetToolTip(btnRescan, "Read the local scripts folder again and compare it with the repository");
            toolTip.SetToolTip(btnRunSelected, "Review and execute the ticked scripts against the connected database, in execution order");
            toolTip.SetToolTip(btnRunAll, "Review and execute every downloaded script against the connected database, in execution order");
            toolTip.SetToolTip(btnStop, "Cancel the running batch on the server and skip the remaining scripts");
            toolTip.SetToolTip(btnClearResults, "Clear the execution results and the log shown on this page (the execution history is kept)");
            toolTip.SetToolTip(btnViewLogs, "Show the complete log of the last execution");
            toolTip.SetToolTip(cboFailurePolicy, "Stop on first failure skips the remaining scripts after a failure; Continue on failure runs them anyway");
            toolTip.SetToolTip(cboTransactionMode, "Transaction per script rolls back a failing script completely. Some statements (CREATE DATABASE, BACKUP...) cannot run in a transaction");
            toolTip.SetToolTip(nudTimeout, "Maximum duration of one batch in seconds (0 = no limit)");
            toolTip.SetToolTip(btnMoveUp, "Execute the selected script earlier (the order is saved with the local scripts)");
            toolTip.SetToolTip(btnMoveDown, "Execute the selected script later");
            toolTip.SetToolTip(btnResetOrder, "Return to the natural order of the file names");
            toolTip.SetToolTip(chkOnlyDifferences, "Show only scripts that are missing locally or differ from the repository");
            toolTip.SetToolTip(btnCompare, "Show the line differences between the repository version and the local copy");
        }

        // ------------------------------------------------------------------ scanning

        private async void Rescan(bool userRequested)
        {
            if (_isBusy)
            {
                return;
            }

            if (!_activeRepository.HasRepository)
            {
                _workspace = null;
                _needsRescan = false;
                BindGrid();
                UpdateBanner();
                UpdateButtons();
                return;
            }

            try
            {
                OperationResult<ScriptWorkspace> result;
                using (BeginOperation("Comparing the local folder with the repository..."))
                {
                    result = await _workspaceService.ScanAsync(_operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                _needsRescan = false;
                if (!result.Succeeded)
                {
                    _dialogs.ShowWarning("SQL Scripts", result.Message);
                    return;
                }

                _workspace = result.Value;
                ResetResultsIfFolderChanged();
                foreach (string path in _workspaceService.SelectedPaths)
                {
                    _checked.Add(path);
                }

                PruneChecked();
                BindGrid();
                UpdateBanner();
                if (userRequested || !_workspace.IsInSync)
                {
                    _status.SetStatus(DescribeSync(_workspace), _workspace.IsInSync ? BadgeKind.Success : BadgeKind.Warning);
                }

                if (_workspace.Problems.Count > 0)
                {
                    _logger.Warning("Scan problems: {Problems}", string.Join("; ", _workspace.Problems));
                }
            }
            catch (Exception ex)
            {
                HandleUnexpected("Rescan", ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        private void PruneChecked()
        {
            var available = new HashSet<string>(_workspace == null ? Enumerable.Empty<string>() : _workspace.Files.Where(f => f.LocalExists).Select(f => f.RelativePath), StringComparer.Ordinal);
            _checked.RemoveWhere(p => !available.Contains(p));
            _workspaceService.SetSelection(_checked);
        }

        // ------------------------------------------------------------------ download

        private async void BtnDownload_Click(object sender, EventArgs e)
        {
            if (!_activeRepository.HasRepository)
            {
                _navigation.NavigateTo(AppModule.RepositoryManagement);
                return;
            }

            try
            {
                OperationResult<ScriptWorkspace> scan;
                using (BeginOperation("Checking what needs to be downloaded..."))
                {
                    scan = await _workspaceService.ScanAsync(_operation.Token);
                }

                if (!scan.Succeeded)
                {
                    _dialogs.ShowWarning("Download scripts", scan.Message);
                    return;
                }

                _workspace = scan.Value;
                BindGrid();
                UpdateBanner();

                SyncPlan plan = _workspaceService.BuildPlan(_workspace);
                if (plan.IsEmpty)
                {
                    _status.SetStatus("All scripts are up to date with commit " + FormatHelper.ShortSha(_workspace.Repository.CommitSha) + ". Nothing to download.", BadgeKind.Success);
                    return;
                }

                var decisions = new SyncDecisions();
                if (plan.RequiresArchive)
                {
                    if (!_dialogs.Confirm("Download scripts", _workspace.MismatchReason + "\r\n\r\nThe existing local folder will be renamed (archived) - nothing is deleted - "
                                                             + "and the scripts of the selected folder are downloaded fresh.\r\n\r\n" + _workspace.LocalRoot + "\r\n\r\nContinue?"))
                    {
                        return;
                    }

                    decisions.ArchiveExistingFolder = true;
                }

                if (plan.LocalChanges.Count > 0)
                {
                    ISet<string> overwrite = ConfirmFilesDialog.Ask(this, "Local changes",
                        plan.LocalChanges.Count + " local script(s) were changed after they were downloaded. Tick the scripts whose local changes may be "
                        + "OVERWRITTEN with the repository version. Unticked scripts keep their local content.",
                        plan.LocalChanges.Select(f => f.RelativePath), "Continue");
                    if (overwrite == null)
                    {
                        return;
                    }

                    decisions.OverwriteLocalChanges = overwrite;
                }

                if (plan.RemovedFromRepository.Count > 0)
                {
                    ISet<string> delete = ConfirmFilesDialog.Ask(this, "Scripts removed from the repository",
                        plan.RemovedFromRepository.Count + " script(s) were removed from the repository folder but still exist locally. Tick the local copies to DELETE. "
                        + "Unticked scripts are kept.", plan.RemovedFromRepository.Select(f => f.RelativePath), "Continue");
                    if (delete == null)
                    {
                        return;
                    }

                    decisions.DeleteRemovedFiles = delete;
                }

                int total = plan.Downloads.Count + decisions.OverwriteLocalChanges.Count;
                SyncResult result;
                using (BeginOperation("Downloading " + total + " script(s)..."))
                {
                    ShowProgress(0, total, null);
                    var progress = new Progress<SyncProgress>(p => ShowProgress(p.Completed, p.Total, p.CurrentFile));
                    result = await _workspaceService.DownloadAsync(plan, decisions, progress, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                _workspace = _workspaceService.Current;
                PruneChecked();
                BindGrid();
                UpdateBanner();
                ReportResult(result);
            }
            catch (Exception ex)
            {
                HandleUnexpected("Download scripts", ex);
            }
            finally
            {
                pnlProgress.Visible = false;
                UpdateButtons();
            }
        }

        private void ShowProgress(int completed, int total, string file)
        {
            pnlProgress.Visible = true;
            pbProgress.Maximum = Math.Max(1, total);
            pbProgress.Value = Math.Min(pbProgress.Maximum, completed);
            lblProgress.Text = total == 0 ? "Preparing..." : string.Format(CultureInfo.CurrentCulture, "{0} of {1}{2}", completed, total, file == null ? string.Empty : "  ·  " + file);
        }

        private void ReportResult(SyncResult result)
        {
            BadgeKind kind = result.Cancelled ? BadgeKind.Neutral : result.Failed.Count > 0 ? BadgeKind.Danger : result.KeptLocal.Count > 0 ? BadgeKind.Warning : BadgeKind.Success;
            _status.SetStatus((result.Cancelled ? "Download cancelled: " : "Download finished: ") + result.Message, kind);
            if (result.Failed.Count > 0)
            {
                var text = new StringBuilder();
                text.AppendLine(result.Failed.Count + " script(s) could not be downloaded:").AppendLine();
                foreach (KeyValuePair<string, string> failure in result.Failed.Take(12))
                {
                    text.Append("• ").Append(failure.Key).Append(": ").AppendLine(failure.Value);
                }

                if (result.Failed.Count > 12)
                {
                    text.AppendLine("• …and " + (result.Failed.Count - 12) + " more (see the log).");
                }

                _dialogs.ShowWarning("Download scripts", text.ToString());
            }
            else if (!string.IsNullOrEmpty(result.ArchivedTo))
            {
                _dialogs.ShowInfo("Download scripts", "The previous local folder was archived to:\r\n" + result.ArchivedTo);
            }
        }

        private void BtnCancelProgress_Click(object sender, EventArgs e)
        {
            CancelOperation();
        }

        private void BtnRescan_Click(object sender, EventArgs e)
        {
            Rescan(true);
        }

        private void BtnOpenFolder_Click(object sender, EventArgs e)
        {
            string root = _workspace != null ? _workspace.LocalRoot : _workspaceService.GetLocalRoot();
            if (string.IsNullOrEmpty(root))
            {
                return;
            }

            try
            {
                PathHelper.EnsureDirectory(root);
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + root + "\"") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                _dialogs.ShowError("Open folder", "The folder could not be opened:\r\n" + root, ex.Message);
            }
        }

        // ------------------------------------------------------------------ execution

        private void BtnRunSelected_Click(object sender, EventArgs e)
        {
            RunScripts(ExecutionRunMode.RunSelected);
        }

        private void BtnRunAll_Click(object sender, EventArgs e)
        {
            RunScripts(ExecutionRunMode.RunAll);
        }

        private async void RunScripts(ExecutionRunMode mode)
        {
            if (_isBusy)
            {
                return;
            }

            if (!_activeConnection.IsConnected)
            {
                if (_dialogs.Confirm("Run scripts", "No database connection is active. Scripts run against the connection established in Database Connections.\r\n\r\nOpen Database Connections now?"))
                {
                    _navigation.NavigateTo(AppModule.DatabaseConnections);
                }

                return;
            }

            if (mode == ExecutionRunMode.RunSelected && _checked.Count == 0)
            {
                _dialogs.ShowInfo("Run Selected", "Tick the scripts to run first, or use Run All.");
                return;
            }

            var request = new ExecutionRequest
            {
                Mode = mode,
                RelativePaths = _checked.ToList(),
                FailurePolicy = cboFailurePolicy.SelectedIndex == 1 ? ExecutionFailurePolicy.ContinueOnFailure : ExecutionFailurePolicy.StopOnFirstFailure,
                TransactionMode = cboTransactionMode.SelectedIndex == 1 ? ExecutionTransactionMode.PerScript : ExecutionTransactionMode.None,
                CommandTimeoutSeconds = (int)nudTimeout.Value
            };

            try
            {
                // 1. Review: re-read the local folder, read and validate the scripts, list the warnings.
                OperationResult<ExecutionPlan> prepared;
                using (BeginOperation("Reviewing the scripts..."))
                {
                    OperationResult<ScriptWorkspace> scan = await _workspaceService.ScanAsync(_operation.Token);
                    if (scan.Succeeded)
                    {
                        _workspace = scan.Value;
                        PruneChecked();
                        BindGrid();
                        UpdateBanner();
                        request.RelativePaths = _checked.ToList();
                    }

                    prepared = await _execution.PrepareAsync(request, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!prepared.Succeeded)
                {
                    _status.SetStatus(prepared.Message, BadgeKind.Warning);
                    _dialogs.ShowWarning(mode == ExecutionRunMode.RunAll ? "Run All" : "Run Selected", prepared.Message);
                    return;
                }

                // 2. Explicit confirmation.
                ExecutionPlan plan = prepared.Value;
                ExecutionConfirmation confirmation = ExecutionReviewDialog.Ask(this, plan);
                if (confirmation == null)
                {
                    _status.SetStatus("Execution cancelled in the review. Nothing was executed.");
                    return;
                }

                // 3. Execute.
                await ExecuteAsync(plan, confirmation);
            }
            catch (Exception ex)
            {
                HandleUnexpected(mode == ExecutionRunMode.RunAll ? "Run All" : "Run Selected", ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        private async System.Threading.Tasks.Task ExecuteAsync(ExecutionPlan plan, ExecutionConfirmation confirmation)
        {
            foreach (PlannedScript script in plan.Scripts)
            {
                _results[script.RelativePath] = new ScriptRunResult { Sequence = script.Sequence, RelativePath = script.RelativePath, ScriptName = script.ScriptName, Status = ScriptExecutionStatus.Pending, BatchCount = script.BatchCount };
            }

            _resultsRoot = plan.LocalRoot;
            _liveLog.Clear();
            _lastSession = null;
            badgeRun.Visible = true;
            badgeRun.SetStatus(new StatusDisplay("Running", BadgeKind.Info));
            lblLogTitle.Text = "Execution log  ·  " + plan.DatabaseName;
            RenderLog();
            BindGrid();

            ExecutionSessionResult result;
            using (BeginOperation("Executing " + plan.Scripts.Count + " script(s) on " + plan.ServerName + " / " + plan.DatabaseName + "..."))
            {
                _isExecuting = true;
                _logTimer.Start();
                UpdateButtons();
                ShowExecutionProgress(0, plan.Scripts.Count, 0, Math.Max(1, plan.TotalBatches), null);
                var progress = new Progress<ExecutionProgress>(OnExecutionProgress);
                try
                {
                    result = await _execution.ExecuteAsync(plan, confirmation, progress, _operation.Token);
                }
                finally
                {
                    _isExecuting = false;
                    _logTimer.Stop();
                }
            }

            if (IsDisposed)
            {
                return;
            }

            pnlProgress.Visible = false;
            _lastSession = result;
            foreach (ScriptRunResult script in result.Scripts)
            {
                _results[script.RelativePath] = script;
            }

            if (!result.Started)
            {
                foreach (PlannedScript script in plan.Scripts)
                {
                    _results.Remove(script.RelativePath);
                }

                badgeRun.SetStatus(new StatusDisplay("Not started", BadgeKind.Warning));
                _liveLog.Add(new ExecutionLogRecord { LoggedUtc = DateTime.UtcNow, Level = ExecutionLogLevel.Warning, Message = "Not started: " + result.Message });
                RenderLog();
                BindGrid();
                _status.SetStatus("Nothing was executed: " + result.Message, BadgeKind.Warning);
                _dialogs.ShowWarning("Execute scripts", result.Message);
                return;
            }

            _liveLog.Clear();
            _liveLog.AddRange(result.Log);
            RenderLog();
            BindGrid();
            StatusDisplay display = OverallDisplay(result.OverallStatus);
            badgeRun.SetStatus(display);
            _status.SetStatus(result.Message + (result.HistorySaved ? string.Empty : " Not saved to the execution history."), display.Kind);
            if (result.HistoryError != null)
            {
                _dialogs.ShowWarning("Execution history", result.HistoryError + "\r\n\r\nThe execution itself is complete; its log is in the application log.");
            }
            else if (result.Failed > 0)
            {
                ScriptRunResult first = result.Scripts.First(s => s.Status == ScriptExecutionStatus.Failed);
                SelectRow(first.RelativePath);
            }
        }

        private void OnExecutionProgress(ExecutionProgress progress)
        {
            if (IsDisposed)
            {
                return;
            }

            switch (progress.Kind)
            {
                case ExecutionProgressKind.Log:
                    _liveLog.Add(progress.Log);
                    _logDirty = true;
                    break;
                case ExecutionProgressKind.ScriptStarted:
                case ExecutionProgressKind.BatchCompleted:
                case ExecutionProgressKind.ScriptCompleted:
                    if (progress.Script != null)
                    {
                        _results[progress.Script.RelativePath] = progress.Script;
                        UpdateResultRow(progress.Script);
                        ShowExecutionProgress(progress.CompletedScripts, progress.TotalScripts, progress.CompletedBatches, progress.TotalBatches, progress.Script);
                    }

                    break;
            }
        }

        private void ShowExecutionProgress(int completedScripts, int totalScripts, int completedBatches, int totalBatches, ScriptRunResult current)
        {
            pnlProgress.Visible = true;
            pbProgress.Maximum = Math.Max(1, totalBatches);
            pbProgress.Value = Math.Min(pbProgress.Maximum, completedBatches);
            lblProgress.Text = current == null
                ? "Starting..."
                : string.Format(CultureInfo.CurrentCulture, "Script {0} of {1}  ·  {2}  ·  {3}{4}", Math.Min(totalScripts, current.Sequence), totalScripts, current.RelativePath,
                    RunStatusText(current.Status), current.Status == ScriptExecutionStatus.Running && current.BatchCount > 0
                        ? string.Format(CultureInfo.CurrentCulture, " (batch {0} of {1})", Math.Min(current.BatchCount, current.BatchesExecuted + 1), current.BatchCount)
                        : string.Empty);
        }

        private void BtnStop_Click(object sender, EventArgs e)
        {
            if (!_isExecuting)
            {
                return;
            }

            if (_dialogs.Confirm("Stop Execution", "Stop the execution?\r\n\r\nThe running batch is cancelled on the server and the remaining scripts are skipped. "
                                                   + "With a transaction per script, the current script is rolled back; otherwise batches that already completed stay applied.")
                && _isExecuting)
            {
                // Re-checked after the question: the execution may have finished while the dialog was open.
                _status.SetStatus("Stopping the execution...", BadgeKind.Warning);
                CancelOperation();
                btnStop.Enabled = false;
            }
        }

        private void BtnClearResults_Click(object sender, EventArgs e)
        {
            if (_isExecuting)
            {
                return;
            }

            _results.Clear();
            _liveLog.Clear();
            badgeRun.Visible = false;
            lblLogTitle.Text = "Execution log";
            RenderLog();
            BindGrid();
            UpdateButtons();
            _status.SetStatus("Results cleared. The execution history is not affected.");
        }

        private void BtnViewLogs_Click(object sender, EventArgs e)
        {
            ExecutionSessionResult session = _lastSession != null && _lastSession.Started ? _lastSession : null;
            IReadOnlyList<ExecutionLogRecord> entries = session != null && !_isExecuting ? session.Log : _liveLog.ToList();
            string detail;
            if (session != null && !_isExecuting)
            {
                ExecutionPlan plan = session.Plan;
                detail = string.Format(CultureInfo.CurrentCulture, "Session {0}  ·  {1} / {2}  ·  {3:g} - {4:T}  ·  {5}\r\n{6}",
                    session.ExecutionSessionId, plan.ServerName, plan.DatabaseName, session.StartedUtc.ToLocalTime(), session.CompletedUtc.ToLocalTime(),
                    OverallDisplay(session.OverallStatus).Text, session.Message);
            }
            else
            {
                detail = _isExecuting ? "The execution is still running; this is the log so far." : "No script has been executed on this page in this session. "
                                                                                                     + "Earlier activity is in the application log.";
            }

            ExecutionLogDialog.ShowLog(this, "Execution log", detail, entries, _settings.LogsFolder,
                session == null ? "ExecutionLog.txt" : ExecutionLogDialog.SuggestFileName(session.ExecutionSessionId, session.StartedUtc));
        }

        private void LogTimer_Tick(object sender, EventArgs e)
        {
            if (_logDirty)
            {
                RenderLog();
            }
        }

        private void RenderLog()
        {
            _logDirty = false;
            if (_liveLog.Count == 0)
            {
                rtbLog.Clear();
                rtbLog.Text = "The log of the next execution appears here: each script, its batches, PRINT output and errors.";
                return;
            }

            IEnumerable<ExecutionLogRecord> shown = _liveLog.Count > MaxLiveLogEntries ? _liveLog.Skip(_liveLog.Count - MaxLiveLogEntries) : _liveLog;
            try
            {
                rtbLog.Rtf = SqlRtfRenderer.Log(shown);
            }
            catch (ArgumentException)
            {
                rtbLog.Text = SqlRtfRenderer.LogText(shown);
            }

            rtbLog.SelectionStart = rtbLog.TextLength;
            rtbLog.ScrollToCaret();
        }

        private void UpdateResultRow(ScriptRunResult result)
        {
            foreach (DataGridViewRow row in dgvScripts.Rows)
            {
                var file = row.Tag as ScriptFileInfo;
                if (file != null && file.RelativePath == result.RelativePath)
                {
                    SetResultCells(row, result);
                    if (result.Status == ScriptExecutionStatus.Running)
                    {
                        dgvScripts.FirstDisplayedScrollingRowIndex = Math.Max(0, Math.Min(row.Index, dgvScripts.RowCount - 1));
                    }

                    break;
                }
            }
        }

        private void SetResultCells(DataGridViewRow row, ScriptRunResult result)
        {
            if (result == null)
            {
                row.Cells[colStatus.Index].Value = string.Empty;
                row.Cells[colTime.Index].Value = string.Empty;
                row.Cells[colRows.Index].Value = string.Empty;
                row.Cells[colError.Index].Value = string.Empty;
                row.Cells[colError.Index].ToolTipText = string.Empty;
                return;
            }

            row.Cells[colStatus.Index].Value = RunStatusText(result.Status);
            row.Cells[colTime.Index].Value = result.Duration.HasValue ? FormatHelper.FormatDuration(result.Duration.Value) : string.Empty;
            row.Cells[colRows.Index].Value = result.RowsAffected.HasValue
                ? result.RowsAffected.Value.ToString("N0", CultureInfo.CurrentCulture)
                : result.Status == ScriptExecutionStatus.Passed ? "-" : string.Empty;
            string error = result.ErrorSummary ?? result.SkipReason ?? string.Empty;
            row.Cells[colError.Index].Value = error;
            row.Cells[colError.Index].ToolTipText = result.Error != null && !string.IsNullOrEmpty(result.Error.Message) ? result.Error.Message : error;
        }

        private void ResetResultsIfFolderChanged()
        {
            if (_workspace != null && _resultsRoot != null && !string.Equals(_resultsRoot, _workspace.LocalRoot, StringComparison.OrdinalIgnoreCase) && !_isExecuting)
            {
                _results.Clear();
                _resultsRoot = null;
                badgeRun.Visible = false;
            }
        }

        private void SelectRow(string relativePath)
        {
            foreach (DataGridViewRow row in dgvScripts.Rows)
            {
                var file = row.Tag as ScriptFileInfo;
                if (file != null && file.RelativePath == relativePath)
                {
                    dgvScripts.CurrentCell = row.Cells[colScriptName.Index];
                    return;
                }
            }
        }

        private string DescribeResults()
        {
            if (_results.Count == 0)
            {
                return string.Empty;
            }

            int passed = _results.Values.Count(r => r.Status == ScriptExecutionStatus.Passed);
            int failed = _results.Values.Count(r => r.Status == ScriptExecutionStatus.Failed);
            int skipped = _results.Values.Count(r => r.Status == ScriptExecutionStatus.Skipped);
            return string.Format(CultureInfo.CurrentCulture, "  ·  last run: {0} passed, {1} failed, {2} skipped", passed, failed, skipped);
        }

        private static string DescribeRun(ScriptRunResult run)
        {
            var text = new StringBuilder(RunStatusText(run.Status));
            if (run.Duration.HasValue)
            {
                text.Append("  ·  ").Append(FormatHelper.FormatDuration(run.Duration.Value));
            }

            if (run.BatchCount > 0)
            {
                text.Append("  ·  ").Append(run.BatchesExecuted).Append('/').Append(run.BatchCount).Append(" batches");
            }

            if (run.RowsAffected.HasValue)
            {
                text.Append("  ·  ").Append(run.RowsAffected.Value.ToString("N0", CultureInfo.CurrentCulture)).Append(" rows");
            }

            if (run.TransactionOutcome == ScriptTransactionOutcome.Committed || run.TransactionOutcome == ScriptTransactionOutcome.RolledBack)
            {
                text.Append("  ·  ").Append(run.TransactionOutcome == ScriptTransactionOutcome.Committed ? "committed" : "rolled back");
            }

            string detail = run.ErrorSummary ?? run.SkipReason;
            if (!string.IsNullOrEmpty(detail))
            {
                text.Append("  ·  ").Append(detail);
            }

            return text.ToString();
        }

        internal static string RunStatusText(ScriptExecutionStatus status)
        {
            switch (status)
            {
                case ScriptExecutionStatus.Running: return "Running";
                case ScriptExecutionStatus.Passed: return "Passed";
                case ScriptExecutionStatus.Failed: return "Failed";
                case ScriptExecutionStatus.Skipped: return "Skipped";
                default: return "Pending";
            }
        }

        internal static BadgeKind RunStatusKind(ScriptExecutionStatus status)
        {
            switch (status)
            {
                case ScriptExecutionStatus.Running: return BadgeKind.Info;
                case ScriptExecutionStatus.Passed: return BadgeKind.Success;
                case ScriptExecutionStatus.Failed: return BadgeKind.Danger;
                case ScriptExecutionStatus.Skipped: return BadgeKind.Warning;
                default: return BadgeKind.Neutral;
            }
        }

        internal static StatusDisplay OverallDisplay(ExecutionOverallStatus status)
        {
            switch (status)
            {
                case ExecutionOverallStatus.Success: return new StatusDisplay("SUCCESS", BadgeKind.Success);
                case ExecutionOverallStatus.PartialSuccess: return new StatusDisplay("PARTIAL SUCCESS", BadgeKind.Warning);
                case ExecutionOverallStatus.Failed: return new StatusDisplay("FAILED", BadgeKind.Danger);
                case ExecutionOverallStatus.Cancelled: return new StatusDisplay("CANCELLED", BadgeKind.Warning);
                case ExecutionOverallStatus.Running: return new StatusDisplay("RUNNING", BadgeKind.Info);
                case ExecutionOverallStatus.Interrupted: return new StatusDisplay("INTERRUPTED", BadgeKind.Danger);
                default: return new StatusDisplay("NO SCRIPTS", BadgeKind.Neutral);
            }
        }

        private void UpdateTarget()
        {
            ActiveConnection connection = _activeConnection.Current;
            if (connection == null)
            {
                badgeTarget.SetStatus(new StatusDisplay("Not connected", BadgeKind.Neutral));
                lblTarget.Text = "No database connection. Scripts run against the connection established in Database Connections.";
                cardRun.AccentColor = AppTheme.Neutral;
                return;
            }

            bool production = connection.IsProduction;
            badgeTarget.SetStatus(production ? new StatusDisplay("PRODUCTION", BadgeKind.Danger) : new StatusDisplay(connection.Settings.Environment.ToString(), BadgeKind.Success));
            lblTarget.Text = string.Format(CultureInfo.CurrentCulture, "{0} / {1}{2}{3}",
                connection.ServerInfo != null && !string.IsNullOrEmpty(connection.ServerInfo.ServerName) ? connection.ServerInfo.ServerName : connection.Settings.DisplayServer,
                connection.DatabaseName,
                string.IsNullOrEmpty(connection.ProfileName) ? string.Empty : "  ·  " + connection.ProfileName,
                connection.ServerInfo == null ? string.Empty : "  ·  " + connection.ServerInfo.DisplayVersion);
            toolTip.SetToolTip(lblTarget, lblTarget.Text);
            cardRun.AccentColor = production ? AppTheme.Danger : AppTheme.Success;
        }

        // ------------------------------------------------------------------ execution order

        private void BtnMoveUp_Click(object sender, EventArgs e)
        {
            MoveSelected(-1);
        }

        private void BtnMoveDown_Click(object sender, EventArgs e)
        {
            MoveSelected(1);
        }

        private void MoveSelected(int offset)
        {
            ScriptFileInfo file = SelectedFile();
            if (file == null || _workspace == null)
            {
                return;
            }

            List<string> order = _workspace.Files.Select(f => f.RelativePath).ToList();
            int index = order.IndexOf(file.RelativePath);
            int target = index + offset;
            if (index < 0 || target < 0 || target >= order.Count)
            {
                return;
            }

            order.RemoveAt(index);
            order.Insert(target, file.RelativePath);
            ChangeOrder(order, file.RelativePath);
        }

        private void BtnResetOrder_Click(object sender, EventArgs e)
        {
            ScriptFileInfo file = SelectedFile();
            ChangeOrder(null, file == null ? null : file.RelativePath);
        }

        private async void ChangeOrder(IReadOnlyList<string> order, string keepSelected)
        {
            try
            {
                OperationResult<ScriptWorkspace> result;
                using (BeginOperation(order == null ? "Restoring the natural order..." : "Changing the execution order..."))
                {
                    result = await _workspaceService.SetExecutionOrderAsync(order, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    _dialogs.ShowWarning("Execution order", result.Message);
                    return;
                }

                _workspace = result.Value;
                BindGrid();
                if (keepSelected != null)
                {
                    SelectRow(keepSelected);
                }

                _status.SetStatus(_workspace.HasCustomOrder ? "Execution order changed. It is saved with the local scripts." : "Natural execution order restored.");
            }
            catch (Exception ex)
            {
                HandleUnexpected("Execution order", ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        // ------------------------------------------------------------------ grid

        private void BindGrid()
        {
            ScriptFileInfo previous = SelectedFile();
            _suppressGridEvents = true;
            try
            {
                dgvScripts.Rows.Clear();
                if (_workspace != null)
                {
                    string search = txtSearch.Text.Trim();
                    foreach (ScriptFileInfo file in _workspace.Files)
                    {
                        if (search.Length > 0 && file.RelativePath.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            continue;
                        }

                        if (chkOnlyDifferences.Checked && file.State == ScriptSyncState.UpToDate)
                        {
                            continue;
                        }

                        int index = dgvScripts.Rows.Add(
                            _checked.Contains(file.RelativePath),
                            file.Order,
                            file.FileName,
                            file.RelativePath.Replace('/', Path.DirectorySeparatorChar),
                            StateText(file.State));
                        DataGridViewRow row = dgvScripts.Rows[index];
                        row.Tag = file;
                        row.Cells[colSelect.Index].ReadOnly = !file.LocalExists;
                        row.Cells[colLocal.Index].ToolTipText = StateDescription(file.State);
                        row.Cells[colScriptName.Index].ToolTipText = file.RelativePath;
                        row.Cells[colFilePath.Index].ToolTipText = file.LocalFullPath ?? file.RelativePath;
                        ScriptRunResult result;
                        SetResultCells(row, _results.TryGetValue(file.RelativePath, out result) ? result : null);
                        if (previous != null && previous.RelativePath == file.RelativePath)
                        {
                            row.Selected = true;
                            dgvScripts.CurrentCell = row.Cells[colScriptName.Index];
                        }
                    }
                }
            }
            finally
            {
                _suppressGridEvents = false;
            }

            UpdateSummary();
            ScriptFileInfo current = SelectedFile();
            if (current == null || _shownFile == null || current.RelativePath != _shownFile.RelativePath || current.State != _shownFile.State)
            {
                ShowFileDetails(current);
            }
        }

        private void DgvScripts_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0)
            {
                return;
            }

            var file = dgvScripts.Rows[e.RowIndex].Tag as ScriptFileInfo;
            if (file == null)
            {
                return;
            }

            if (e.ColumnIndex == colLocal.Index)
            {
                BadgeKind kind = StateKind(file.State);
                e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = kind == BadgeKind.Neutral ? AppTheme.TextSecondary : AppTheme.GetBadgeForeColor(kind);
            }
            else if (e.ColumnIndex == colStatus.Index || e.ColumnIndex == colError.Index)
            {
                ScriptRunResult result;
                if (_results.TryGetValue(file.RelativePath, out result))
                {
                    BadgeKind kind = RunStatusKind(result.Status);
                    e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = kind == BadgeKind.Neutral ? AppTheme.TextMuted : AppTheme.GetBadgeForeColor(kind);
                    if (e.ColumnIndex == colStatus.Index)
                    {
                        e.CellStyle.Font = AppTheme.SemiboldFont;
                    }
                }
            }
            else if (!file.LocalExists && e.ColumnIndex != colOrder.Index)
            {
                e.CellStyle.ForeColor = AppTheme.TextMuted;
            }
        }

        private void DgvScripts_CurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            if (dgvScripts.IsCurrentCellDirty && dgvScripts.CurrentCell != null && dgvScripts.CurrentCell.ColumnIndex == colSelect.Index)
            {
                dgvScripts.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        }

        private void DgvScripts_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (_suppressGridEvents || e.RowIndex < 0 || e.ColumnIndex != colSelect.Index)
            {
                return;
            }

            DataGridViewRow row = dgvScripts.Rows[e.RowIndex];
            var file = row.Tag as ScriptFileInfo;
            if (file == null)
            {
                return;
            }

            bool isChecked = Convert.ToBoolean(row.Cells[colSelect.Index].Value, CultureInfo.InvariantCulture);
            if (isChecked && file.LocalExists)
            {
                _checked.Add(file.RelativePath);
            }
            else
            {
                _checked.Remove(file.RelativePath);
            }

            _workspaceService.SetSelection(_checked);
            UpdateSummary();
            UpdateButtons();
        }

        private void DgvScripts_SelectionChanged(object sender, EventArgs e)
        {
            if (!_suppressGridEvents)
            {
                ShowFileDetails(SelectedFile());
            }
        }

        private void DgvScripts_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex != colSelect.Index)
            {
                LoadPreview(SelectedFile());
            }
        }

        private void DgvScripts_KeyDown(object sender, KeyEventArgs e)
        {
            ScriptFileInfo file = SelectedFile();
            if (e.KeyCode == Keys.Space && file != null && file.LocalExists && dgvScripts.CurrentCell != null && dgvScripts.CurrentCell.ColumnIndex != colSelect.Index)
            {
                e.Handled = true;
                DataGridViewRow row = dgvScripts.CurrentRow;
                row.Cells[colSelect.Index].Value = !Convert.ToBoolean(row.Cells[colSelect.Index].Value, CultureInfo.InvariantCulture);
            }
            else if (e.KeyCode == Keys.Enter && file != null)
            {
                e.Handled = true;
                LoadPreview(file);
            }
        }

        private void TxtSearch_TextChanged(object sender, EventArgs e)
        {
            BindGrid();
        }

        private void ChkOnlyDifferences_CheckedChanged(object sender, EventArgs e)
        {
            BindGrid();
        }

        private void BtnSelectAll_Click(object sender, EventArgs e)
        {
            // Selects the visible (filtered) scripts that exist locally.
            foreach (DataGridViewRow row in dgvScripts.Rows)
            {
                var file = row.Tag as ScriptFileInfo;
                if (file != null && file.LocalExists)
                {
                    _checked.Add(file.RelativePath);
                }
            }

            _workspaceService.SetSelection(_checked);
            BindGrid();
            UpdateButtons();
        }

        private void BtnDeselectAll_Click(object sender, EventArgs e)
        {
            _checked.Clear();
            _workspaceService.SetSelection(_checked);
            BindGrid();
            UpdateButtons();
        }

        private ScriptFileInfo SelectedFile()
        {
            return dgvScripts.CurrentRow == null ? null : dgvScripts.CurrentRow.Tag as ScriptFileInfo;
        }

        private void UpdateSummary()
        {
            if (_workspace == null)
            {
                lblSummary.Text = _activeRepository.HasRepository ? string.Empty : "Select a repository, branch and script folder in Repository Management first.";
                return;
            }

            int differ = _workspace.Files.Count(f => f.LocalExists && f.DiffersFromRepository);
            int notLocal = _workspace.Files.Count(f => !f.LocalExists);
            lblSummary.Text = string.Format(CultureInfo.CurrentCulture, "{0} script(s)  ·  {1} downloaded  ·  {2} selected{3}{4}{5}{6}{7}",
                _workspace.Files.Count, _workspace.LocalCount, _checked.Count,
                notLocal > 0 ? "  ·  " + notLocal + " not downloaded" : string.Empty,
                differ > 0 ? "  ·  " + differ + " differ from the repository" : string.Empty,
                dgvScripts.Rows.Count < _workspace.Files.Count ? "  ·  showing " + dgvScripts.Rows.Count : string.Empty,
                _workspace.HasCustomOrder ? "  ·  custom execution order" : string.Empty,
                DescribeResults());
            lblSummary.ForeColor = differ > 0 || notLocal > 0 ? AppTheme.GetBadgeForeColor(BadgeKind.Warning) : AppTheme.TextSecondary;
        }

        // ------------------------------------------------------------------ details, preview and compare

        private void ShowFileDetails(ScriptFileInfo file)
        {
            _shownFile = file;
            var rows = new List<KeyValuePair<string, string>>();
            if (file == null)
            {
                lblPreviewTitle.Text = "Script details";
                badgeFileState.Visible = false;
                rtbPreview.Clear();
                rtbPreview.Text = _workspace == null
                    ? "Select a repository, branch and script folder, then download the scripts."
                    : "Select a script to see its details. Double-click (or Enter) to preview it.";
                SetInfoRows(rows);
                UpdateButtons();
                return;
            }

            lblPreviewTitle.Text = file.FileName;
            badgeFileState.Visible = true;
            badgeFileState.SetStatus(new StatusDisplay(StateText(file.State), StateKind(file.State)));
            toolTip.SetToolTip(badgeFileState, StateDescription(file.State));
            rows.Add(Row("Local file", file.LocalExists
                ? "#" + file.Order.ToString(CultureInfo.CurrentCulture) + "  ·  " + FormatHelper.FormatBytes(file.LocalSize ?? 0) + "  ·  modified "
                  + file.LocalModifiedUtc.Value.ToLocalTime().ToString("g", CultureInfo.CurrentCulture) + "  ·  blob " + FormatHelper.ShortSha(file.LocalBlobSha)
                  + (file.LocalReadOnly ? "  ·  read-only" : string.Empty) + "  ·  " + file.LocalFullPath
                : "not downloaded"));
            rows.Add(Row("Repository", file.InRepository
                ? FormatHelper.FormatBytes(file.RepositorySize ?? 0) + "  ·  blob " + FormatHelper.ShortSha(file.RepositoryBlobSha)
                  + (file.ManifestBlobSha != null ? "  ·  downloaded blob " + FormatHelper.ShortSha(file.ManifestBlobSha) : string.Empty)
                  + "  ·  " + file.RepositoryPath
                : "not in the repository folder"));
            ScriptRunResult run;
            rows.Add(Row("Last run", _results.TryGetValue(file.RelativePath, out run) ? DescribeRun(run) : "not executed on this page"));
            SetInfoRows(rows);

            rtbPreview.Clear();
            rtbPreview.Text = StateDescription(file.State) + Environment.NewLine + Environment.NewLine
                              + (file.LocalExists ? "Double-click the script or press Preview to show its content." : "Press Preview to load the repository version.");
            UpdateButtons();
            if (file.LocalExists && (file.LocalSize ?? 0) < 512 * 1024)
            {
                LoadPreview(file);
            }
        }

        private async void LoadPreview(ScriptFileInfo file)
        {
            if (file == null)
            {
                return;
            }

            try
            {
                OperationResult<ScriptPreview> result = await _workspaceService.PreviewAsync(file, CancellationToken.None);
                if (IsDisposed || _shownFile == null || _shownFile.RelativePath != file.RelativePath)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    rtbPreview.Text = result.Message + (result.ErrorDetails == null ? string.Empty : Environment.NewLine + result.ErrorDetails);
                    return;
                }

                ScriptPreview preview = result.Value;
                SetRtf(preview.Text.Length <= SqlRtfRenderer.MaxHighlightChars ? SqlRtfRenderer.Sql(preview.Text) : SqlRtfRenderer.Plain(preview.Text));
                _status.SetStatus(string.Format(CultureInfo.CurrentCulture, "{0}: {1}, {2:N0} lines, {3}, {4}{5}", file.FileName, preview.Source, preview.LineCount,
                    preview.EncodingName, FormatHelper.FormatBytes(preview.Size), preview.Truncated ? " (preview truncated)" : string.Empty));
            }
            catch (Exception ex)
            {
                HandleUnexpected("Preview", ex);
            }
        }

        private void BtnPreview_Click(object sender, EventArgs e)
        {
            LoadPreview(SelectedFile());
        }

        private async void BtnCompare_Click(object sender, EventArgs e)
        {
            ScriptFileInfo file = SelectedFile();
            if (file == null)
            {
                return;
            }

            try
            {
                OperationResult<ScriptComparison> result;
                using (BeginOperation("Comparing " + file.FileName + " with the repository..."))
                {
                    result = await _workspaceService.CompareAsync(file, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    _dialogs.ShowWarning("Compare", result.Message);
                    return;
                }

                ScriptComparison comparison = result.Value;
                if (comparison.Identical)
                {
                    rtbPreview.Text = "The local copy is identical to the repository version (commit " + FormatHelper.ShortSha(_workspace.Repository.CommitSha) + ").";
                }
                else if (comparison.LineEndingsOnly)
                {
                    rtbPreview.Text = "The local copy differs from the repository version only in line endings (CRLF / LF). The SQL is the same.";
                }
                else if (comparison.TooLargeForDiff)
                {
                    rtbPreview.Text = "The files differ, but they are too large for a line-by-line comparison. Use an external diff tool.";
                }
                else
                {
                    SetRtf(SqlRtfRenderer.Diff(comparison.UnifiedDiff));
                }

                _status.SetStatus(comparison.Identical || comparison.LineEndingsOnly
                    ? file.FileName + ": no SQL differences."
                    : string.Format(CultureInfo.CurrentCulture, "{0}: {1} line(s) added and {2} removed locally compared with the repository.", file.FileName, comparison.AddedLines, comparison.RemovedLines),
                    comparison.Identical || comparison.LineEndingsOnly ? BadgeKind.Success : BadgeKind.Warning);
            }
            catch (Exception ex)
            {
                HandleUnexpected("Compare", ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        private void BtnOpenFile_Click(object sender, EventArgs e)
        {
            ScriptFileInfo file = SelectedFile();
            if (file == null || !file.LocalExists)
            {
                return;
            }

            try
            {
                // Opens the folder with the file selected; the tool never opens scripts in an editor that could run them.
                Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + file.LocalFullPath + "\"") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                _dialogs.ShowError("Open file", "The file could not be shown:\r\n" + file.LocalFullPath, ex.Message);
            }
        }

        private void SetRtf(string rtf)
        {
            try
            {
                rtbPreview.Rtf = rtf;
            }
            catch (ArgumentException)
            {
                rtbPreview.Text = "(The content could not be formatted.)";
            }
        }

        private void SetInfoRows(IList<KeyValuePair<string, string>> rows)
        {
            tlpFileInfo.SuspendLayout();
            foreach (Control old in tlpFileInfo.Controls.Cast<Control>().ToList())
            {
                old.Dispose();
            }

            tlpFileInfo.Controls.Clear();
            tlpFileInfo.RowStyles.Clear();
            tlpFileInfo.RowCount = Math.Max(1, rows.Count);
            int height = UiScale.Px(22);
            for (int i = 0; i < rows.Count; i++)
            {
                tlpFileInfo.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
                tlpFileInfo.Controls.Add(new Label { Text = rows[i].Key, Dock = DockStyle.Fill, ForeColor = AppTheme.TextMuted, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0), UseMnemonic = false }, 0, i);
                var value = new Label { Text = rows[i].Value, Dock = DockStyle.Fill, ForeColor = AppTheme.TextPrimary, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Margin = new Padding(0), UseMnemonic = false };
                toolTip.SetToolTip(value, rows[i].Value);
                tlpFileInfo.Controls.Add(value, 1, i);
            }

            tlpFileInfo.Height = rows.Count * height + UiScale.Px(4);
            tlpFileInfo.ResumeLayout(true);
        }

        private static KeyValuePair<string, string> Row(string key, string value)
        {
            return new KeyValuePair<string, string>(key, string.IsNullOrWhiteSpace(value) ? "-" : value);
        }

        // ------------------------------------------------------------------ banner and state text

        private void UpdateBanner()
        {
            ActiveRepository active = _activeRepository.Current;
            if (active == null)
            {
                badgeSync.SetStatus(new StatusDisplay("No repository", BadgeKind.Neutral));
                lblBannerTitle.Text = "No repository selected";
                lblBannerDetail.Text = "Select a GitHub repository, branch and script folder first. Downloaded scripts are stored in the local DatabaseScripts folder.";
                btnDownload.Text = "Select repository...";
                cardBanner.AccentColor = AppTheme.Neutral;
                return;
            }

            btnDownload.Text = "&Download scripts";
            lblBannerTitle.Text = string.Format(CultureInfo.CurrentCulture, "{0} @ {1}  ·  folder '{2}'  ·  repository commit {3}",
                active.FullName, active.Settings.BranchName, RepositoryService.DisplayFolder(active.Settings.ScriptFolderPath), FormatHelper.ShortSha(active.CommitSha));
            if (_workspace == null)
            {
                badgeSync.SetStatus(new StatusDisplay("Not scanned", BadgeKind.Neutral));
                lblBannerDetail.Text = _workspaceService.GetLocalRoot();
                return;
            }

            StatusDisplay badge = SyncBadge(_workspace);
            badgeSync.SetStatus(badge);
            cardBanner.AccentColor = AppTheme.GetSolidColor(badge.Kind);
            string local = _workspace.Manifest == null || _workspace.ManifestMismatch
                ? "No local copy of this folder yet"
                : string.Format(CultureInfo.CurrentCulture, "Local copy from commit {0} (downloaded {1:g} by {2})", FormatHelper.ShortSha(_workspace.Manifest.CommitSha),
                    _workspace.Manifest.DownloadedUtc.ToLocalTime(), _workspace.Manifest.DownloadedBy);
            if (_workspace.ManifestMismatch)
            {
                local = _workspace.MismatchReason;
            }
            else if (_workspace.Manifest != null && !string.Equals(_workspace.Manifest.CommitSha, active.CommitSha, StringComparison.OrdinalIgnoreCase))
            {
                local += "  ·  the repository has newer commits";
            }

            lblBannerDetail.Text = local + "   ·   " + _workspace.LocalRoot;
            toolTip.SetToolTip(lblBannerDetail, lblBannerDetail.Text);
        }

        private static StatusDisplay SyncBadge(ScriptWorkspace workspace)
        {
            if (workspace.ManifestMismatch)
            {
                return new StatusDisplay("Different folder", BadgeKind.Warning);
            }

            if (workspace.Files.Count == 0)
            {
                return new StatusDisplay("No scripts", BadgeKind.Neutral);
            }

            if (workspace.Count(ScriptSyncState.Conflict) > 0 || workspace.Count(ScriptSyncState.ModifiedLocally) > 0)
            {
                return new StatusDisplay("Local changes", BadgeKind.Danger);
            }

            if (workspace.LocalCount == 0)
            {
                return new StatusDisplay("Not downloaded", BadgeKind.Warning);
            }

            return workspace.IsInSync ? new StatusDisplay("Up to date", BadgeKind.Success) : new StatusDisplay("Update available", BadgeKind.Warning);
        }

        private static string DescribeSync(ScriptWorkspace workspace)
        {
            if (workspace.IsInSync)
            {
                return "All " + workspace.LocalCount + " script(s) are up to date with commit " + FormatHelper.ShortSha(workspace.Repository.CommitSha) + ".";
            }

            var parts = new List<string>();
            AddPart(parts, workspace.Count(ScriptSyncState.NotDownloaded), "not downloaded");
            AddPart(parts, workspace.Count(ScriptSyncState.ChangedInRepository), "changed in the repository");
            AddPart(parts, workspace.Count(ScriptSyncState.MissingLocally), "missing locally");
            AddPart(parts, workspace.Count(ScriptSyncState.ModifiedLocally), "modified locally");
            AddPart(parts, workspace.Count(ScriptSyncState.Conflict), "changed on both sides");
            AddPart(parts, workspace.Count(ScriptSyncState.DeletedInRepository), "removed from the repository");
            return (workspace.ManifestMismatch ? workspace.MismatchReason + " " : string.Empty) + string.Join(", ", parts) + (parts.Count > 0 ? "." : string.Empty);
        }

        private static void AddPart(List<string> parts, int count, string text)
        {
            if (count > 0)
            {
                parts.Add(count + " " + text);
            }
        }

        internal static string StateText(ScriptSyncState state)
        {
            switch (state)
            {
                case ScriptSyncState.UpToDate: return "Up to date";
                case ScriptSyncState.ChangedInRepository: return "Newer in repository";
                case ScriptSyncState.ModifiedLocally: return "Modified locally";
                case ScriptSyncState.Conflict: return "Changed on both sides";
                case ScriptSyncState.MissingLocally: return "Missing locally";
                case ScriptSyncState.DeletedInRepository: return "Removed from repository";
                case ScriptSyncState.LocalOnly: return "Local only";
                default: return "Not downloaded";
            }
        }

        internal static string StateDescription(ScriptSyncState state)
        {
            switch (state)
            {
                case ScriptSyncState.UpToDate: return "The local copy is identical to the repository version.";
                case ScriptSyncState.ChangedInRepository: return "The repository has a newer version. The local copy is unchanged since download; Download updates it.";
                case ScriptSyncState.ModifiedLocally: return "The local copy was edited after download. It differs from the repository version and is only overwritten if you confirm.";
                case ScriptSyncState.Conflict: return "Both the local copy and the repository version changed since download. Compare before deciding which to keep.";
                case ScriptSyncState.MissingLocally: return "The script was downloaded before, but the local file was deleted. Download restores it.";
                case ScriptSyncState.DeletedInRepository: return "The script was removed from the repository folder. The local copy is kept unless you confirm its deletion.";
                case ScriptSyncState.LocalOnly: return "A local .sql file that does not come from the repository. It is never changed by downloads.";
                default: return "In the repository but not downloaded yet.";
            }
        }

        internal static BadgeKind StateKind(ScriptSyncState state)
        {
            switch (state)
            {
                case ScriptSyncState.UpToDate: return BadgeKind.Success;
                case ScriptSyncState.ChangedInRepository:
                case ScriptSyncState.MissingLocally:
                case ScriptSyncState.DeletedInRepository: return BadgeKind.Warning;
                case ScriptSyncState.ModifiedLocally:
                case ScriptSyncState.Conflict: return BadgeKind.Danger;
                case ScriptSyncState.LocalOnly: return BadgeKind.Info;
                default: return BadgeKind.Neutral;
            }
        }

        // ------------------------------------------------------------------ helpers

        private void ActiveConnection_Changed(object sender, EventArgs e)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            try
            {
                BeginInvoke(new Action(UpdateTarget));
            }
            catch (InvalidOperationException)
            {
                // Window handle destroyed.
            }
        }

        private void ActiveRepository_Changed(object sender, EventArgs e)
        {
            _needsRescan = true;
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            try
            {
                BeginInvoke(new Action(() =>
                {
                    if (Visible)
                    {
                        Rescan(false);
                    }
                }));
            }
            catch (InvalidOperationException)
            {
                // Window handle destroyed.
            }
        }

        private void UpdateButtons()
        {
            bool hasRepository = _activeRepository.HasRepository;
            ScriptFileInfo file = SelectedFile();
            bool hasLocal = _workspace != null && !_workspace.ManifestMismatch && _workspace.LocalCount > 0;
            bool canReorder = !_isBusy && hasLocal && _workspace.Manifest != null && txtSearch.Text.Trim().Length == 0 && !chkOnlyDifferences.Checked;
            int position = file == null || _workspace == null ? -1 : _workspace.Files.ToList().FindIndex(f => f.RelativePath == file.RelativePath);
            _gate.Apply(btnRunSelected, AppPermission.ExecuteScripts, !_isBusy && hasLocal && _checked.Count > 0);
            _gate.Apply(btnRunAll, AppPermission.ExecuteScripts, !_isBusy && hasLocal);
            btnStop.Enabled = _isExecuting;
            btnClearResults.Enabled = !_isExecuting && (_results.Count > 0 || _liveLog.Count > 0);
            btnViewLogs.Enabled = true;
            cboFailurePolicy.Enabled = cboTransactionMode.Enabled = nudTimeout.Enabled = !_isExecuting;
            _gate.Apply(btnMoveUp, AppPermission.DownloadScripts, canReorder && position > 0);
            _gate.Apply(btnMoveDown, AppPermission.DownloadScripts, canReorder && position >= 0 && position < _workspace.Files.Count - 1);
            _gate.Apply(btnResetOrder, AppPermission.DownloadScripts, !_isBusy && _workspace != null && _workspace.HasCustomOrder);
            btnCancelProgress.Visible = !_isExecuting;
            _gate.Apply(btnDownload, AppPermission.DownloadScripts, !_isBusy);
            btnRescan.Enabled = !_isBusy && hasRepository;
            btnOpenFolder.Enabled = hasRepository;
            btnSelectAll.Enabled = !_isBusy && _workspace != null && _workspace.LocalCount > 0;
            btnDeselectAll.Enabled = !_isBusy && _checked.Count > 0;
            btnPreview.Enabled = file != null && (file.LocalExists || file.InRepository);
            btnCompare.Enabled = !_isBusy && file != null && file.LocalExists && file.InRepository && file.State != ScriptSyncState.UpToDate;
            btnOpenFile.Enabled = file != null && file.LocalExists;
            btnCancelProgress.Enabled = _isBusy;
        }

        private IDisposable BeginOperation(string status)
        {
            CancelOperation();
            _operation = new CancellationTokenSource();
            _isBusy = true;
            Cursor = Cursors.AppStarting;
            _status.SetStatus(status);
            UpdateButtons();
            return new OperationScope(this);
        }

        private void EndOperation()
        {
            _isBusy = false;
            if (!IsDisposed)
            {
                Cursor = Cursors.Default;
                UpdateButtons();
            }
        }

        private void CancelOperation()
        {
            CancellationTokenSource operation = _operation;
            if (operation != null && !operation.IsCancellationRequested)
            {
                operation.Cancel();
            }
        }

        private void HandleUnexpected(string action, Exception ex)
        {
            _logger.Error(ex, "{Action} failed unexpectedly", action);
            _status.SetStatus(action + " failed - see the log for details.", BadgeKind.Danger);
            if (!IsDisposed)
            {
                _dialogs.ShowError(action, action + " could not be completed.", ex.Message);
            }
        }

        private sealed class OperationScope : IDisposable
        {
            private SqlScriptExecutionForm _owner;

            public OperationScope(SqlScriptExecutionForm owner)
            {
                _owner = owner;
            }

            public void Dispose()
            {
                if (_owner != null)
                {
                    _owner.EndOperation();
                    _owner = null;
                }
            }
        }
    }
}
