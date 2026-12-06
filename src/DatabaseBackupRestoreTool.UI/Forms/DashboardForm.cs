using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.UI.Controls;
using DatabaseBackupRestoreTool.UI.Models;
using DatabaseBackupRestoreTool.UI.Navigation;
using DatabaseBackupRestoreTool.UI.Services;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Forms
{
    /// <summary>
    /// Home page: key figures, the 12-step workflow with progress, system / application-database status
    /// and a live activity feed from the application log.
    /// </summary>
    public partial class DashboardForm : Form, IModulePage
    {
        private const int MaxActivityRows = 200;
        private static readonly TimeSpan AppDatabaseCheckInterval = TimeSpan.FromSeconds(30);

        private readonly IDashboardService _dashboard;
        private readonly IAppSessionContext _session;
        private readonly INavigationService _navigation;
        private readonly ILogEntryStore _logStore;
        private readonly IDialogService _dialogs;
        private readonly IStatusService _status;
        private readonly IAppLogger _logger;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private readonly List<WorkflowStepItem> _stepItems = new List<WorkflowStepItem>();

        private DashboardSnapshot _snapshot;
        private DateTime _lastAppDatabaseCheckUtc = DateTime.MinValue;
        private bool _isRefreshing;
        private bool _refreshPending;
        private bool _cleanedUp;

        public DashboardForm(
            IDashboardService dashboard,
            IAppSessionContext session,
            INavigationService navigation,
            ILogEntryStore logStore,
            IDialogService dialogs,
            IStatusService status,
            IAppLogger logger)
        {
            _dashboard = dashboard;
            _session = session;
            _navigation = navigation;
            _logStore = logStore;
            _dialogs = dialogs;
            _status = status;
            _logger = logger.ForContext<DashboardForm>();

            InitializeComponent();
            ApplyTheme();

            _session.Changed += Session_Changed;
            _logStore.EntryAdded += LogStore_EntryAdded;
            Disposed += DashboardForm_Disposed;
        }

        public void OnNavigatedTo()
        {
            bool checkAppDatabase = DateTime.UtcNow - _lastAppDatabaseCheckUtc > AppDatabaseCheckInterval;
            BeginRefresh(checkAppDatabase);
        }

        public bool CanNavigateAway()
        {
            return true;
        }

        private void DashboardForm_Load(object sender, EventArgs e)
        {
            foreach (LogEntry entry in _logStore.GetEntries())
            {
                AddActivity(entry);
            }
        }

        private void ApplyTheme()
        {
            AutoScrollMinSize = new Size(UiScale.Px(1000), UiScale.Px(720));
            BackColor = AppTheme.ContentBackground;
            tlpRoot.BackColor = AppTheme.ContentBackground;
            lblWelcome.Font = AppTheme.HeadingFont;
            lblWelcome.ForeColor = AppTheme.TextPrimary;
            lblWelcomeSubtitle.ForeColor = AppTheme.TextSecondary;
            lblWorkflowTitle.Font = AppTheme.HeadingFont;
            lblSystemTitle.Font = AppTheme.HeadingFont;
            lblActivityTitle.Font = AppTheme.HeadingFont;
            lblWorkflowTitle.ForeColor = lblSystemTitle.ForeColor = lblActivityTitle.ForeColor = AppTheme.TextPrimary;

            ThemeHelper.StyleSecondaryButton(btnRefresh);
            ThemeHelper.StylePrimaryButton(btnContinue);
            ThemeHelper.StyleSecondaryButton(btnOpenScriptsFolder);
            ThemeHelper.StyleSecondaryButton(btnOpenLogsFolder);
            ThemeHelper.StyleSecondaryButton(btnOpenLogFile);
            ThemeHelper.StyleGrid(dgvActivity);
            colTime.DefaultCellStyle.ForeColor = AppTheme.TextMuted;
            colSource.DefaultCellStyle.ForeColor = AppTheme.TextSecondary;

            kpiConnection.IconGlyph = Glyphs.Link;
            kpiRepository.IconGlyph = Glyphs.Library;
            kpiScripts.IconGlyph = Glyphs.Code;
            kpiExecution.IconGlyph = Glyphs.Play;

            toolTip.SetToolTip(btnRefresh, "Refresh the dashboard and re-check the application database (F5)");
            toolTip.SetToolTip(btnOpenLogFile, "Open today's application log file");
        }

        // ------------------------------------------------------------------ refresh

        private async void BeginRefresh(bool checkAppDatabase)
        {
            if (IsDisposed || _cleanedUp)
            {
                return;
            }

            if (_isRefreshing)
            {
                _refreshPending = true;
                return;
            }

            _isRefreshing = true;
            btnRefresh.Enabled = false;
            Cursor = checkAppDatabase ? Cursors.AppStarting : Cursors.Default;
            // A hidden dashboard refreshes when the session changes. It must not overwrite the status
            // message of the page the user is working on.
            if (checkAppDatabase && Visible)
            {
                _status.SetStatus("Checking application database...");
            }

            try
            {
                DashboardSnapshot snapshot = await _dashboard.GetSnapshotAsync(checkAppDatabase, _lifetime.Token);
                if (IsDisposed)
                {
                    return;
                }

                if (checkAppDatabase)
                {
                    _lastAppDatabaseCheckUtc = DateTime.UtcNow;
                }

                Bind(snapshot);
                if (Visible)
                {
                    _status.SetStatus(string.Format(CultureInfo.CurrentCulture, "Dashboard updated at {0:HH:mm:ss}", snapshot.GeneratedAt));
                }
            }
            catch (OperationCanceledException)
            {
                // Form is closing.
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Dashboard refresh failed");
                _status.SetStatus("Dashboard refresh failed - see the log for details.", BadgeKind.Danger);
                _dialogs.ShowError("Dashboard", "The dashboard could not be refreshed.", ex.Message);
            }
            finally
            {
                _isRefreshing = false;
                if (!IsDisposed)
                {
                    btnRefresh.Enabled = true;
                    Cursor = Cursors.Default;
                }
            }

            if (_refreshPending && !IsDisposed)
            {
                _refreshPending = false;
                BeginRefresh(false);
            }
        }

        private void Bind(DashboardSnapshot snapshot)
        {
            _snapshot = snapshot;
            SuspendLayout();
            try
            {
                BindWelcome(snapshot);
                BindKpis(snapshot.Session);
                BindWorkflow(snapshot);
                BindSystem(snapshot);
            }
            finally
            {
                ResumeLayout(true);
            }
        }

        private void BindWelcome(DashboardSnapshot snapshot)
        {
            lblWelcome.Text = "Welcome, " + snapshot.Host.DisplayName;
            WorkflowStepStatus current = snapshot.CurrentStep;
            if (current != null)
            {
                lblWelcomeSubtitle.Text = string.Format(CultureInfo.CurrentCulture, "Next: step {0} of {1} - {2}. {3}",
                    current.Number, snapshot.TotalStepCount, current.Title, current.Description);
                btnContinue.Text = "Continue: " + current.Title;
            }
            else
            {
                lblWelcomeSubtitle.Text = "All workflow steps are complete. Review the report or start a new run.";
                btnContinue.Text = "Open reports";
            }

            toolTip.SetToolTip(lblWelcomeSubtitle, lblWelcomeSubtitle.Text);
        }

        private void BindKpis(SessionState s)
        {
            if (s.IsConnected)
            {
                kpiConnection.Value = s.DatabaseName;
                kpiConnection.Detail = s.ServerName + (s.IsProductionDatabase ? "  ·  PRODUCTION" : string.Empty)
                    + (string.IsNullOrEmpty(s.ConnectionProfileName) ? string.Empty : Environment.NewLine + "Profile: " + s.ConnectionProfileName);
                kpiConnection.AccentColor = s.IsProductionDatabase ? AppTheme.Danger : AppTheme.Success;
            }
            else
            {
                kpiConnection.Value = "Not connected";
                kpiConnection.Detail = "Configure and test a SQL Server connection to begin.";
                kpiConnection.AccentColor = AppTheme.Neutral;
            }

            if (!string.IsNullOrEmpty(s.RepositoryFullName))
            {
                kpiRepository.Value = s.RepositoryFullName;
                kpiRepository.Detail = string.IsNullOrEmpty(s.BranchName)
                    ? "No branch selected"
                    : "Branch " + s.BranchName + "  ·  commit " + FormatHelper.ShortSha(s.CommitSha);
                kpiRepository.AccentColor = AppTheme.Accent;
            }
            else
            {
                kpiRepository.Value = "Not selected";
                kpiRepository.Detail = "Select a GitHub repository, branch and script folder.";
                kpiRepository.AccentColor = AppTheme.Neutral;
            }

            kpiScripts.Value = s.DownloadedScriptCount.ToString(CultureInfo.CurrentCulture);
            kpiScripts.Detail = s.DownloadedScriptCount == 0
                ? "No scripts downloaded yet."
                : string.Format(CultureInfo.CurrentCulture, "{0} selected  ·  synced {1}", s.SelectedScriptCount,
                    s.LastSyncUtc.HasValue ? s.LastSyncUtc.Value.ToLocalTime().ToString("g", CultureInfo.CurrentCulture) : "-");
            kpiScripts.AccentColor = s.DownloadedScriptCount > 0 ? AppTheme.Accent : AppTheme.Neutral;

            StatusDisplay execution = StatusPresentation.ForExecution(s.LastExecutionStatus);
            kpiExecution.Value = execution.Text;
            kpiExecution.ValueColor = s.LastExecutionStatus.HasValue ? AppTheme.GetBadgeForeColor(execution.Kind) : AppTheme.TextPrimary;
            kpiExecution.Detail = s.LastExecutionUtc.HasValue
                ? string.Format(CultureInfo.CurrentCulture, "{0:g}  ·  {1} passed, {2} failed", s.LastExecutionUtc.Value.ToLocalTime(), s.LastExecutionPassed, s.LastExecutionFailed)
                : "No scripts have been executed in this session.";
            kpiExecution.AccentColor = s.LastExecutionStatus.HasValue ? AppTheme.GetSolidColor(execution.Kind) : AppTheme.Neutral;
        }

        private void BindWorkflow(DashboardSnapshot snapshot)
        {
            EnsureStepItems(snapshot.Steps.Count);
            for (int i = 0; i < snapshot.Steps.Count; i++)
            {
                WorkflowStepStatus step = snapshot.Steps[i];
                WorkflowStepItem item = _stepItems[i];
                item.StepNumber = step.Number;
                item.Title = step.Title + (step.IsOptional ? " (optional)" : string.Empty);
                item.Hint = step.Hint;
                item.State = step.State;
                item.IsCurrent = step.IsCurrent;
                item.IsOptional = step.IsOptional;
                item.Tag = step.StepId;
                toolTip.SetToolTip(item, step.Description + Environment.NewLine + "Opens: " + ModuleCatalog.Get(ModuleCatalog.GetModuleForStep(step.StepId)).Title);
            }

            pbWorkflow.Maximum = Math.Max(1, snapshot.TotalStepCount);
            pbWorkflow.Value = snapshot.CompletedStepCount;
            lblWorkflowTitle.Text = "Workflow";
            lblWorkflowProgress.Text = string.Format(CultureInfo.CurrentCulture, "{0} of {1} steps completed  ·  click a step to open its module",
                snapshot.CompletedStepCount, snapshot.TotalStepCount);
        }

        /// <summary>
        /// Creates the step items once, laid out in two columns (steps 1-6 and 7-12) so the whole workflow
        /// is visible without scrolling on typical screens. Later refreshes only update their properties.
        /// </summary>
        private void EnsureStepItems(int count)
        {
            if (_stepItems.Count == count)
            {
                return;
            }

            int rows = (count + 1) / 2;
            tlpWorkflowSteps.SuspendLayout();
            tlpWorkflowSteps.Controls.Clear();
            foreach (WorkflowStepItem old in _stepItems)
            {
                old.Dispose();
            }

            _stepItems.Clear();
            tlpWorkflowSteps.RowStyles.Clear();
            tlpWorkflowSteps.RowCount = rows + 1;
            for (int r = 0; r < rows; r++)
            {
                tlpWorkflowSteps.RowStyles.Add(new RowStyle(SizeType.Absolute, UiScale.Px(38)));
            }

            // Empty filler row absorbs any extra height so the step rows stay evenly spaced.
            tlpWorkflowSteps.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            for (int i = 0; i < count; i++)
            {
                int column = i / rows;
                int row = i % rows;
                var item = new WorkflowStepItem
                {
                    Dock = DockStyle.Fill,
                    Margin = new Padding(0, 0, column == 0 ? UiScale.Px(8) : 0, 0),
                    IsFirst = row == 0,
                    IsLast = row == rows - 1 || i == count - 1,
                    TabIndex = i
                };
                item.StepActivated += StepItem_StepActivated;
                _stepItems.Add(item);
                tlpWorkflowSteps.Controls.Add(item, column, row);
            }

            tlpWorkflowSteps.ResumeLayout(true);
        }

        private void BindSystem(DashboardSnapshot snapshot)
        {
            AppDatabaseStatus db = snapshot.AppDatabase;
            HostInformation sys = snapshot.Host;

            lblAppDbMessage.Visible = !db.IsReady;
            lblAppDbMessage.Text = db.Message;
            toolTip.SetToolTip(lblAppDbMessage, db.Message);

            var badge = new StatusBadge();
            badge.SetStatus(StatusPresentation.ForAppDatabase(db.State));
            badge.Anchor = AnchorStyles.Left;
            badge.Margin = new Padding(0, UiScale.Px(2), 0, 0);
            toolTip.SetToolTip(badge, db.Message);

            var rows = new List<KeyValuePair<string, Control>>
            {
                Row("Application DB", badge),
                Row("Target", ValueLabel(db.Target)),
                Row("Schema", ValueLabel(db.SchemaVersion.HasValue
                    ? string.Format(CultureInfo.CurrentCulture, "Version {0}  ·  SQL Server {1} {2}", db.SchemaVersion, db.SqlServerVersion, db.SqlServerEdition)
                    : "-")),
                Row("Windows user", ValueLabel(sys.UserName)),
                Row("Machine", ValueLabel(sys.MachineName)),
                Row(".NET Framework", ValueLabel(sys.DotNetVersion + "  ·  " + sys.ProcessArchitecture)),
                Row("Scripts folder", ValueLabel(sys.ScriptsFolder)),
                Row("Logs folder", ValueLabel(sys.LogsFolder)),
                Row("Reports folder", ValueLabel(sys.ReportsFolder)),
                Row("Started", ValueLabel(sys.ApplicationStartedUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)))
            };

            tlpSystemInfo.SuspendLayout();
            foreach (Control old in tlpSystemInfo.Controls.Cast<Control>().ToList())
            {
                old.Dispose();
            }

            tlpSystemInfo.Controls.Clear();
            tlpSystemInfo.RowStyles.Clear();
            tlpSystemInfo.RowCount = rows.Count;
            for (int i = 0; i < rows.Count; i++)
            {
                tlpSystemInfo.RowStyles.Add(new RowStyle(SizeType.Absolute, UiScale.Px(26)));
                tlpSystemInfo.Controls.Add(KeyLabel(rows[i].Key), 0, i);
                tlpSystemInfo.Controls.Add(rows[i].Value, 1, i);
            }

            tlpSystemInfo.ResumeLayout(true);
        }

        private static KeyValuePair<string, Control> Row(string key, Control value)
        {
            return new KeyValuePair<string, Control>(key, value);
        }

        private static Label KeyLabel(string text)
        {
            return new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                ForeColor = AppTheme.TextMuted,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0),
                UseMnemonic = false
            };
        }

        private Label ValueLabel(string text)
        {
            var label = new Label
            {
                Text = string.IsNullOrEmpty(text) ? "-" : text,
                Dock = DockStyle.Fill,
                ForeColor = AppTheme.TextPrimary,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                Margin = new Padding(0),
                UseMnemonic = false
            };
            toolTip.SetToolTip(label, label.Text);
            return label;
        }

        // ------------------------------------------------------------------ activity feed

        private void LogStore_EntryAdded(object sender, LogEntry entry)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            try
            {
                BeginInvoke(new Action(() => AddActivity(entry)));
            }
            catch (InvalidOperationException)
            {
                // Window handle destroyed while the entry was being written.
            }
        }

        private void AddActivity(LogEntry entry)
        {
            if (IsDisposed || entry.Level == "Debug" || entry.Level == "Verbose")
            {
                return;
            }

            dgvActivity.Rows.Insert(0,
                entry.Timestamp.ToString("HH:mm:ss", CultureInfo.CurrentCulture),
                entry.Level,
                entry.Source,
                entry.Message);
            DataGridViewRow row = dgvActivity.Rows[0];
            row.Cells[colMessage.Index].ToolTipText = string.IsNullOrEmpty(entry.Exception)
                ? entry.Message
                : entry.Message + Environment.NewLine + entry.Exception;

            while (dgvActivity.Rows.Count > MaxActivityRows)
            {
                dgvActivity.Rows.RemoveAt(dgvActivity.Rows.Count - 1);
            }
        }

        private void DgvActivity_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.ColumnIndex != colLevel.Index || e.Value == null)
            {
                return;
            }

            switch (e.Value.ToString())
            {
                case "Warning":
                    e.CellStyle.ForeColor = AppTheme.GetBadgeForeColor(BadgeKind.Warning);
                    break;
                case "Error":
                case "Fatal":
                    e.CellStyle.ForeColor = AppTheme.GetBadgeForeColor(BadgeKind.Danger);
                    break;
                default:
                    e.CellStyle.ForeColor = AppTheme.GetBadgeForeColor(BadgeKind.Info);
                    break;
            }
        }

        // ------------------------------------------------------------------ actions

        private void BtnRefresh_Click(object sender, EventArgs e)
        {
            BeginRefresh(true);
        }

        private void BtnContinue_Click(object sender, EventArgs e)
        {
            WorkflowStepStatus current = _snapshot == null ? null : _snapshot.CurrentStep;
            _navigation.NavigateTo(current != null ? ModuleCatalog.GetModuleForStep(current.StepId) : AppModule.Reports);
        }

        private void StepItem_StepActivated(object sender, EventArgs e)
        {
            var item = (WorkflowStepItem)sender;
            if (item.Tag is WorkflowStepId)
            {
                _navigation.NavigateTo(ModuleCatalog.GetModuleForStep((WorkflowStepId)item.Tag));
            }
        }

        private void BtnOpenScriptsFolder_Click(object sender, EventArgs e)
        {
            OpenFolder(_snapshot == null ? null : _snapshot.Host.ScriptsFolder);
        }

        private void BtnOpenLogsFolder_Click(object sender, EventArgs e)
        {
            OpenFolder(_snapshot == null ? null : _snapshot.Host.LogsFolder);
        }

        private void BtnOpenLogFile_Click(object sender, EventArgs e)
        {
            string folder = _snapshot == null ? null : _snapshot.Host.LogsFolder;
            try
            {
                FileInfo latest = string.IsNullOrEmpty(folder) || !Directory.Exists(folder)
                    ? null
                    : new DirectoryInfo(folder).GetFiles("app-*.log").OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault();
                if (latest == null)
                {
                    _dialogs.ShowInfo("Logs", "No log file has been written yet.");
                    return;
                }

                Process.Start(new ProcessStartInfo(latest.FullName) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Could not open the log file");
                _dialogs.ShowError("Logs", "The log file could not be opened.", ex.Message);
            }
        }

        private void OpenFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder))
            {
                return;
            }

            try
            {
                PathHelper.EnsureDirectory(folder);
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + folder + "\"") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Could not open folder {Folder}", folder);
                _dialogs.ShowError("Open folder", "The folder could not be opened:\r\n" + folder, ex.Message);
            }
        }

        // ------------------------------------------------------------------ lifetime

        private void Session_Changed(object sender, EventArgs e)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            try
            {
                BeginInvoke(new Action(() => BeginRefresh(false)));
            }
            catch (InvalidOperationException)
            {
                // Window handle destroyed.
            }
        }

        /// <summary>
        /// Runs once. The Disposed event can be raised more than once: the page is disposed with the main window
        /// (it is one of its child controls) and again by the service container that created it, when the
        /// application exits. Cancelling the token a second time, after it was disposed, would throw
        /// ObjectDisposedException during shutdown.
        /// </summary>
        private void DashboardForm_Disposed(object sender, EventArgs e)
        {
            if (_cleanedUp)
            {
                return;
            }

            _cleanedUp = true;
            _session.Changed -= Session_Changed;
            _logStore.EntryAdded -= LogStore_EntryAdded;
            try
            {
                _lifetime.Cancel();
            }
            catch (AggregateException ex)
            {
                // A callback registered on the token failed; the form is closing, so it is logged only.
                _logger.Warning(ex, "Cancelling the dashboard refresh raised an error during shutdown");
            }
            finally
            {
                _lifetime.Dispose();
            }
        }
    }
}
