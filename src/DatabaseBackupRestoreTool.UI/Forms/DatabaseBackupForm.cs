using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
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
    /// Database Backup module (Phase 6): Full, Differential and Transaction log backups of a database on the connected
    /// server, to a folder on the SQL Server computer, with destination checks, progress, verification, the list of
    /// existing backups and the "backup before SQL execution" option.
    /// </summary>
    public partial class DatabaseBackupForm : Form, IModulePage, IApplicationCloseGuard
    {
        private readonly IBackupService _backup;
        private readonly IActiveConnectionContext _activeConnection;
        private readonly INavigationService _navigation;
        private readonly IDialogService _dialogs;
        private readonly IStatusService _status;
        private readonly IAppLogger _logger;

        private BackupTarget _target;
        private DestinationAssessment _assessment;
        private string _assessmentKey;
        private string _loadedFingerprint;
        private string _loadedServer;
        private bool _isBusy;
        private bool _isRunning;
        private bool _autoFileName = true;
        private bool _suppressEvents;
        private int _checkVersion;
        private CancellationTokenSource _operation;

        private readonly RoleGate _gate;

        public DatabaseBackupForm(
            IBackupService backup,
            IActiveConnectionContext activeConnection,
            INavigationService navigation,
            IDialogService dialogs,
            IStatusService status,
            IAppLogger logger,
            IAuthorizationService authorization)
        {
            _backup = backup;
            _activeConnection = activeConnection;
            _navigation = navigation;
            _dialogs = dialogs;
            _status = status;
            _logger = logger.ForContext<DatabaseBackupForm>();

            _gate = new RoleGate(authorization, this, UpdateButtons);
            InitializeComponent();
            _gate.ToolTip = toolTip;
            Disposed += (sender, e) => _gate.Dispose();
            ApplyTheme();
            ShowNotConnected();

            _activeConnection.Changed += ActiveConnection_Changed;
            Disposed += (sender, e) =>
            {
                _activeConnection.Changed -= ActiveConnection_Changed;
                CancelOperation();
            };
        }

        // ------------------------------------------------------------------ IModulePage / close guard

        public void OnNavigatedTo()
        {
            if (_isRunning)
            {
                return;
            }

            string fingerprint = CurrentFingerprint();
            if (fingerprint == null)
            {
                ShowNotConnected();
            }
            else if (_target == null || fingerprint != _loadedFingerprint)
            {
                LoadTarget(null);
            }
            else
            {
                LoadTarget(SelectedDatabase());
            }
        }

        public bool CanNavigateAway()
        {
            // A running backup continues in the background; its progress stays on this page.
            return true;
        }

        public bool CanCloseApplication()
        {
            if (!_isRunning)
            {
                return true;
            }

            _dialogs.ShowWarning("Database Backup", "A backup is running. Cancel it on the Database Backup page, or wait until it has finished, before closing the application.");
            return false;
        }

        // ------------------------------------------------------------------ setup

        private void ApplyTheme()
        {
            AutoScrollMinSize = new Size(UiScale.Px(1000), UiScale.Px(660));
            BackColor = tlpRoot.BackColor = tlpMain.BackColor = tlpRight.BackColor = AppTheme.ContentBackground;
            lblNewTitle.Font = lblHistoryTitle.Font = lblLogTitle.Font = AppTheme.HeadingFont;
            lblNewTitle.ForeColor = lblHistoryTitle.ForeColor = lblLogTitle.ForeColor = AppTheme.TextPrimary;
            lblBannerTitle.Font = AppTheme.SemiboldFont;
            lblBannerTitle.ForeColor = AppTheme.TextPrimary;
            lblBannerDetail.ForeColor = lblDbInfo.ForeColor = lblHistoryNote.ForeColor = AppTheme.TextSecondary;
            lblTypeHint.ForeColor = AppTheme.TextMuted;
            txtFullPath.ForeColor = AppTheme.TextPrimary;
            lblProgress.ForeColor = AppTheme.TextSecondary;
            foreach (Label caption in new[] { lblDatabase, lblType, lblOptions, lblFolder, lblFileName, lblPathCaption })
            {
                caption.ForeColor = AppTheme.TextSecondary;
            }

            ThemeHelper.StylePrimaryButton(btnStart);
            foreach (Button button in new[] { btnRefresh, btnCancel, btnDefaultFolder, btnBrowse, btnNewName, btnRefreshHistory, btnCopyPath })
            {
                ThemeHelper.StyleSecondaryButton(button);
            }

            ThemeHelper.StyleGrid(dgvHistory);
            colFinished.DefaultCellStyle.ForeColor = colBy.DefaultCellStyle.ForeColor = AppTheme.TextSecondary;
            rtbChecks.BackColor = rtbLog.BackColor = AppTheme.Surface;
            rbFull.Checked = true;

            toolTip.SetToolTip(txtFolder, "A folder on the SQL Server computer (for example D:\\Backups, \\\\fileserver\\backups or /var/opt/mssql/backup). SQL Server writes the file, not this application.");
            toolTip.SetToolTip(btnDefaultFolder, "Use the default backup folder of the SQL Server instance");
            toolTip.SetToolTip(btnBrowse, "Only available when SQL Server runs on this computer");
            toolTip.SetToolTip(btnNewName, "Generate a new name: <Database>_<yyyyMMdd_HHmmss>_<Type>.bak");
            toolTip.SetToolTip(chkCopyOnly, "A copy-only backup does not affect the differential base or the log chain");
            toolTip.SetToolTip(chkCompression, "Smaller files, more CPU (Standard, Enterprise and Developer editions)");
            toolTip.SetToolTip(chkChecksum, "Verify page checksums while backing up and store a backup checksum");
            toolTip.SetToolTip(chkVerify, "Check the backup with RESTORE VERIFYONLY after it was written");
            toolTip.SetToolTip(chkBackupBeforeExecution, "Pre-ticks 'Back up the database before executing' in the review before scripts run: a full, copy-only, verified backup "
                                                         + "to the last folder used on that server. If it fails, no script runs. Production databases are always pre-ticked.");
        }

        // ------------------------------------------------------------------ loading

        private async void LoadTarget(string databaseName, bool announce = true)
        {
            if (_isBusy)
            {
                return;
            }

            if (!_activeConnection.IsConnected)
            {
                ShowNotConnected();
                return;
            }

            try
            {
                OperationResult<BackupTarget> result;
                using (BeginOperation(announce ? "Reading backup information from the server..." : null))
                {
                    result = await _backup.LoadTargetAsync(databaseName, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    lblBannerTitle.Text = "The server could not be queried";
                    lblBannerDetail.Text = result.Message;
                    badgeTarget.SetStatus(new StatusDisplay("Error", BadgeKind.Danger));
                    _status.SetStatus(result.Message, BadgeKind.Danger);
                    return;
                }

                Bind(result.Value);
                if (announce)
                {
                    _status.SetStatus("Backup information read from " + result.Value.Server.ServerName + ".");
                }

                LoadHistory();
                RequestCheck(true);
            }
            catch (OperationCanceledException)
            {
                // Page closed or reloaded.
            }
            catch (Exception ex)
            {
                HandleUnexpected("Load backup information", ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        private void Bind(BackupTarget target)
        {
            bool serverChanged = _target == null || !string.Equals(_loadedServer, target.Server.ServerName, StringComparison.OrdinalIgnoreCase);
            _target = target;
            _loadedFingerprint = CurrentFingerprint();
            _loadedServer = target.Server.ServerName;
            BackupServerInfo server = target.Server;
            DatabaseBackupInfo database = target.Database;
            ActiveConnection connection = _activeConnection.Current;

            bool production = connection != null && connection.IsProduction && database != null
                              && string.Equals(database.Name, connection.DatabaseName, StringComparison.OrdinalIgnoreCase);
            badgeTarget.SetStatus(production ? new StatusDisplay("PRODUCTION", BadgeKind.Danger) : new StatusDisplay("Connected", BadgeKind.Success));
            cardBanner.AccentColor = production ? AppTheme.Danger : AppTheme.Success;
            lblBannerTitle.Text = server.ServerName + " / " + (database == null ? "-" : database.Name);
            lblBannerDetail.Text = string.Format(CultureInfo.CurrentCulture, "SQL Server runs on {0} ({1}){2}  ·  service account {3}  ·  default backup folder {4}{5}",
                server.HostName ?? "?", server.Platform, target.SameComputer ? ", this computer" : ", another computer",
                server.ServiceAccount ?? "not visible", server.DefaultBackupFolder ?? "unknown",
                server.SupportsDiskBackups ? string.Empty : "  ·  this server cannot back up to disk");
            toolTip.SetToolTip(lblBannerDetail, lblBannerDetail.Text);
            btnRefresh.Text = "&Refresh";

            _suppressEvents = true;
            try
            {
                cboDatabase.Items.Clear();
                foreach (BackupDatabaseItem item in target.Databases)
                {
                    cboDatabase.Items.Add(item);
                }

                cboDatabase.SelectedItem = target.Databases.FirstOrDefault(d => database != null && string.Equals(d.Name, database.Name, StringComparison.OrdinalIgnoreCase));
                lblDbInfo.Text = DescribeDatabase(database);
                toolTip.SetToolTip(lblDbInfo, lblDbInfo.Text);

                BindType(rbFull, target.Option(BackupType.Full));
                BindType(rbDifferential, target.Option(BackupType.Differential));
                BindType(rbLog, target.Option(BackupType.Log));
                RadioButton selected = new[] { rbFull, rbDifferential, rbLog }.FirstOrDefault(r => r.Checked && r.Enabled)
                                       ?? new[] { rbFull, rbDifferential, rbLog }.FirstOrDefault(r => r.Enabled) ?? rbFull;
                selected.Checked = true;
                lblTypeHint.Text = string.Join("  ", target.Types.Where(t => !t.Available).Select(t => BackupService.Describe(t.Type) + ": " + t.Reason));
                toolTip.SetToolTip(lblTypeHint, lblTypeHint.Text);

                chkCompression.Enabled = server.SupportsCompression;
                if (serverChanged)
                {
                    chkCompression.Checked = server.SupportsCompression && server.CompressionDefault;
                    txtFolder.Text = target.PreferredFolder ?? string.Empty;
                }
                else if (txtFolder.Text.Trim().Length == 0)
                {
                    txtFolder.Text = target.PreferredFolder ?? string.Empty;
                }

                chkCopyOnly.Enabled = SelectedType() != BackupType.Differential;
                if (!chkCopyOnly.Enabled)
                {
                    chkCopyOnly.Checked = false;
                }

                chkBackupBeforeExecution.Checked = _backup.BackupBeforeExecution;
                if (_autoFileName || txtFileName.Text.Trim().Length == 0)
                {
                    SuggestFileName();
                }
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private static void BindType(RadioButton button, BackupTypeOption option)
        {
            button.Enabled = option.Available;
            if (!option.Available && button.Checked)
            {
                button.Checked = false;
            }
        }

        private string DescribeDatabase(DatabaseBackupInfo database)
        {
            if (database == null)
            {
                return "Select a database.";
            }

            var parts = new List<string>
            {
                (database.RecoveryModel ?? "?") + " recovery",
                "data " + FormatSize(database.DataUsedBytes, database.DataAllocatedBytes),
                "log " + FormatSize(database.LogUsedBytes, database.LogAllocatedBytes)
            };
            if (database.HistoryVisible)
            {
                parts.Add("last full " + Ago(database.LastFullUtc));
                parts.Add("differential " + Ago(database.LastDifferentialUtc));
                if (!string.Equals(database.RecoveryModel, "SIMPLE", StringComparison.OrdinalIgnoreCase))
                {
                    parts.Add("log " + Ago(database.LastLogUtc));
                }
            }
            else
            {
                parts.Add("backup history not visible to this login");
            }

            if (!string.Equals(database.State, "ONLINE", StringComparison.OrdinalIgnoreCase))
            {
                parts.Insert(0, (database.State ?? "?").ToUpperInvariant());
            }

            return string.Join("  ·  ", parts);
        }

        private static string FormatSize(long? used, long? allocated)
        {
            if (used.HasValue && allocated.HasValue)
            {
                return FormatHelper.FormatBytes(used.Value) + " used of " + FormatHelper.FormatBytes(allocated.Value);
            }

            return allocated.HasValue ? FormatHelper.FormatBytes(allocated.Value) : "?";
        }

        private string Ago(DateTime? utc)
        {
            if (!utc.HasValue)
            {
                return "never";
            }

            TimeSpan age = DateTime.UtcNow - utc.Value;
            string text = age.TotalMinutes < 1 ? "just now"
                : age.TotalHours < 1 ? (int)age.TotalMinutes + " min ago"
                : age.TotalDays < 2 ? (int)age.TotalHours + " h ago"
                : (int)age.TotalDays + " days ago";
            return text;
        }

        private void ShowNotConnected()
        {
            _target = null;
            _assessment = null;
            badgeTarget.SetStatus(new StatusDisplay("Not connected", BadgeKind.Neutral));
            cardBanner.AccentColor = AppTheme.Neutral;
            lblBannerTitle.Text = "No database connection";
            lblBannerDetail.Text = "Backups are taken on the server of the active connection. Connect in Database Connections first.";
            btnRefresh.Text = "Connect...";
            cboDatabase.Items.Clear();
            lblDbInfo.Text = string.Empty;
            lblTypeHint.Text = string.Empty;
            txtFullPath.Text = "-";
            SetChecks(new[] { new CheckItem(CheckLevel.Information, "Connect to a SQL Server in Database Connections to take backups.") });
            dgvHistory.Rows.Clear();
            lblHistoryNote.Text = string.Empty;
            UpdateButtons();
        }

        // ------------------------------------------------------------------ inputs and checks

        private void CboDatabase_SelectionChangeCommitted(object sender, EventArgs e)
        {
            if (!_suppressEvents)
            {
                _autoFileName = true;
                LoadTarget(SelectedDatabase());
            }
        }

        private void Type_CheckedChanged(object sender, EventArgs e)
        {
            var button = sender as RadioButton;
            if (_suppressEvents || button == null || !button.Checked)
            {
                return;
            }

            chkCopyOnly.Enabled = SelectedType() != BackupType.Differential;
            if (!chkCopyOnly.Enabled)
            {
                chkCopyOnly.Checked = false;
            }

            if (_autoFileName)
            {
                SuggestFileName();
            }

            RequestCheck(false);
        }

        private void Option_Changed(object sender, EventArgs e)
        {
            UpdateButtons();
        }

        private void Destination_TextChanged(object sender, EventArgs e)
        {
            if (_suppressEvents)
            {
                return;
            }

            if (sender == txtFileName)
            {
                _autoFileName = false;
            }

            RequestCheck(false);
        }

        private void BtnNewName_Click(object sender, EventArgs e)
        {
            _autoFileName = true;
            SuggestFileName();
        }

        private void BtnDefaultFolder_Click(object sender, EventArgs e)
        {
            if (_target != null && !string.IsNullOrEmpty(_target.Server.DefaultBackupFolder))
            {
                txtFolder.Text = _target.Server.DefaultBackupFolder;
            }
            else
            {
                _dialogs.ShowInfo("Default folder", "The default backup folder of this SQL Server instance could not be read. Enter a folder on the SQL Server computer.");
            }
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog { Description = "Backup folder (SQL Server runs on this computer)", SelectedPath = txtFolder.Text })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    txtFolder.Text = dialog.SelectedPath;
                }
            }
        }

        private void SuggestFileName()
        {
            string database = SelectedDatabase();
            if (string.IsNullOrEmpty(database))
            {
                return;
            }

            bool suppress = _suppressEvents;
            _suppressEvents = true;
            txtFileName.Text = _backup.SuggestFileName(database, SelectedType(), BackupPurpose.Manual);
            _suppressEvents = suppress;
            RequestCheck(false);
        }

        private void RequestCheck(bool immediate)
        {
            _assessment = null;
            txtFullPath.Text = "-";
            UpdateButtons();
            checkTimer.Stop();
            if (immediate)
            {
                RunCheck();
            }
            else
            {
                checkTimer.Start();
            }
        }

        private void CheckTimer_Tick(object sender, EventArgs e)
        {
            checkTimer.Stop();
            RunCheck();
        }

        private async void RunCheck()
        {
            if (_target == null || _isRunning)
            {
                return;
            }

            BackupRequest request = BuildRequest();
            string key = Key(request);
            int version = ++_checkVersion;
            try
            {
                DestinationAssessment assessment = await _backup.CheckDestinationAsync(request, CancellationToken.None);
                if (IsDisposed || version != _checkVersion)
                {
                    return;
                }

                _assessment = assessment;
                _assessmentKey = key;
                txtFullPath.Text = assessment.FilePath ?? "-";
                toolTip.SetToolTip(txtFullPath, assessment.FilePath);
                SetChecks(assessment.Items);
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Checking the backup destination failed");
                SetChecks(new[] { new CheckItem(CheckLevel.Warning, "The destination could not be checked: " + ex.Message) });
            }
            finally
            {
                UpdateButtons();
            }
        }

        private void SetChecks(IEnumerable<CheckItem> items)
        {
            try
            {
                rtbChecks.Rtf = SqlRtfRenderer.Checks(items.Select(i => new KeyValuePair<int, string>((int)i.Level, i.Text)));
            }
            catch (ArgumentException)
            {
                rtbChecks.Text = string.Join(Environment.NewLine, items.Select(i => i.Text));
            }
        }

        private BackupRequest BuildRequest()
        {
            return new BackupRequest
            {
                DatabaseName = SelectedDatabase(),
                Type = SelectedType(),
                Purpose = BackupPurpose.Manual,
                Folder = txtFolder.Text.Trim(),
                FileName = txtFileName.Text.Trim(),
                CopyOnly = chkCopyOnly.Enabled && chkCopyOnly.Checked,
                Compression = chkCompression.Enabled ? chkCompression.Checked : (bool?)null,
                Checksum = chkChecksum.Checked,
                Verify = chkVerify.Checked
            };
        }

        private static string Key(BackupRequest request)
        {
            return string.Join("|", request.DatabaseName, request.Type, request.Folder, request.FileName);
        }

        // ------------------------------------------------------------------ backup

        private async void BtnStart_Click(object sender, EventArgs e)
        {
            if (_isBusy || _target == null)
            {
                return;
            }

            BackupRequest request = BuildRequest();
            ActiveConnection connection = _activeConnection.Current;
            if (connection != null && connection.IsProduction && string.Equals(request.DatabaseName, connection.DatabaseName, StringComparison.OrdinalIgnoreCase)
                && !_dialogs.Confirm("Database Backup", "Back up the PRODUCTION database " + request.DatabaseName + " now?\r\n\r\nA backup reads the whole database and adds I/O load on the server while it runs."))
            {
                return;
            }

            rtbLog.Clear();
            BackupResult result;
            try
            {
                using (BeginOperation("Backing up " + request.DatabaseName + "..."))
                {
                    _isRunning = true;
                    UpdateButtons();
                    pbBackup.Visible = true;
                    pbBackup.Value = 0;
                    lblProgress.Text = "Starting...";
                    var progress = new Progress<BackupProgress>(OnProgress);
                    try
                    {
                        result = await _backup.BackupAsync(request, progress, _operation.Token);
                    }
                    finally
                    {
                        _isRunning = false;
                    }
                }

                if (IsDisposed)
                {
                    return;
                }

                pbBackup.Visible = false;
                lblProgress.Text = string.Empty;
                ReportResult(result);
                _autoFileName = true;
                LoadTarget(request.DatabaseName, false);
            }
            catch (Exception ex)
            {
                HandleUnexpected("Backup", ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        private void OnProgress(BackupProgress progress)
        {
            if (IsDisposed)
            {
                return;
            }

            if (progress.Percent.HasValue)
            {
                pbBackup.Value = Math.Max(0, Math.Min(100, progress.Percent.Value));
                lblProgress.Text = progress.Stage + " " + progress.Percent.Value + " %";
            }

            AppendLog(progress.Message);
        }

        private void ReportResult(BackupResult result)
        {
            BadgeKind kind = result.Succeeded
                ? (result.Verification == BackupVerificationStatus.Failed ? BadgeKind.Danger : result.Verification == BackupVerificationStatus.Verified ? BadgeKind.Success : BadgeKind.Warning)
                : result.Status == BackupStatus.Cancelled ? BadgeKind.Warning : BadgeKind.Danger;
            _status.SetStatus(result.Message, kind);
            if (result.HistoryError != null)
            {
                AppendLog(result.HistoryError);
            }

            if (result.Status == BackupStatus.Failed)
            {
                _dialogs.ShowWarning("Database Backup", result.Message + (string.IsNullOrEmpty(result.Hint) ? string.Empty : "\r\n\r\n" + result.Hint));
            }
            else if (result.Succeeded && result.Verification == BackupVerificationStatus.Failed)
            {
                _dialogs.ShowWarning("Database Backup", "The backup was written, but its verification FAILED. Do not rely on this file.\r\n\r\n" + result.VerificationMessage);
            }
        }

        private void BtnCancel_Click(object sender, EventArgs e)
        {
            if (_isRunning)
            {
                _status.SetStatus("Cancelling the backup...", BadgeKind.Warning);
                CancelOperation();
                btnCancel.Enabled = false;
            }
        }

        private void BtnRefresh_Click(object sender, EventArgs e)
        {
            if (!_activeConnection.IsConnected)
            {
                _navigation.NavigateTo(AppModule.DatabaseConnections);
                return;
            }

            LoadTarget(SelectedDatabase());
        }

        private void ChkBackupBeforeExecution_CheckedChanged(object sender, EventArgs e)
        {
            if (_suppressEvents)
            {
                return;
            }

            _backup.BackupBeforeExecution = chkBackupBeforeExecution.Checked;
            _status.SetStatus(chkBackupBeforeExecution.Checked
                ? "A backup before SQL execution will be pre-selected in the execution review."
                : "No backup before SQL execution will be pre-selected (production databases still are).");
        }

        private void AppendLog(string line)
        {
            if (string.IsNullOrEmpty(line))
            {
                return;
            }

            rtbLog.AppendText(DateTime.Now.ToString("HH:mm:ss", CultureInfo.CurrentCulture) + "  " + line + Environment.NewLine);
            rtbLog.SelectionStart = rtbLog.TextLength;
            rtbLog.ScrollToCaret();
        }

        // ------------------------------------------------------------------ existing backups

        private async void LoadHistory()
        {
            string database = SelectedDatabase();
            if (string.IsNullOrEmpty(database))
            {
                return;
            }

            try
            {
                lblHistoryNote.Text = "Loading...";
                BackupList list = await _backup.ListBackupsAsync(database, CancellationToken.None);
                if (IsDisposed || database != SelectedDatabase())
                {
                    return;
                }

                dgvHistory.Rows.Clear();
                foreach (BackupListItem item in list.Items)
                {
                    int index = dgvHistory.Rows.Add(
                        item.FinishedUtc.HasValue ? item.FinishedUtc.Value.ToLocalTime().ToString("g", CultureInfo.CurrentCulture) : "-",
                        (item.Type == BackupType.Log ? "Log" : BackupService.Describe(item.Type)) + (item.IsCopyOnly ? " (copy-only)" : string.Empty),
                        item.SizeBytes.HasValue ? FormatHelper.FormatBytes(item.CompressedSizeBytes ?? item.SizeBytes.Value) : "-",
                        VerifiedText(item),
                        item.DeviceType == 2 ? item.FilePath : item.FilePath + " (device type " + item.DeviceType + ")",
                        (item.TakenBy ?? "-") + (item.Purpose == BackupPurpose.PreExecution ? " · before execution" : string.Empty));
                    DataGridViewRow row = dgvHistory.Rows[index];
                    row.Tag = item;
                    row.Cells[colFile.Index].ToolTipText = item.FilePath;
                    row.Cells[colType.Index].ToolTipText = BackupService.Describe(item.Type) + (item.IsCopyOnly ? ", copy-only" : string.Empty);
                    row.Cells[colVerified.Index].ToolTipText = item.Verification == null
                        ? (item.HasChecksums ? "Not verified by this tool; the backup contains checksums." : "Not verified by this tool.")
                        : item.Verification == BackupVerificationStatus.Verified ? "Verified with RESTORE VERIFYONLY after the backup." : null;
                    row.Cells[colSize.Index].ToolTipText = item.SizeBytes.HasValue && item.CompressedSizeBytes.HasValue && item.CompressedSizeBytes < item.SizeBytes
                        ? FormatHelper.FormatBytes(item.SizeBytes.Value) + " before compression" : null;
                }

                lblHistoryNote.Text = list.Notes.Count > 0
                    ? string.Join("  ", list.Notes)
                    : string.Format(CultureInfo.CurrentCulture, "{0} backup(s) of {1}, from SQL Server's history (msdb) and this tool's records. Paths are on the SQL Server computer.", list.Items.Count, database);
                lblHistoryNote.ForeColor = list.Notes.Count > 0 ? AppTheme.GetBadgeForeColor(BadgeKind.Warning) : AppTheme.TextSecondary;
                toolTip.SetToolTip(lblHistoryNote, lblHistoryNote.Text);
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Listing backups failed");
                lblHistoryNote.Text = "The existing backups could not be listed: " + ex.Message;
            }
            finally
            {
                UpdateButtons();
            }
        }

        private static string VerifiedText(BackupListItem item)
        {
            if (item.Status != null && item.Status != "Succeeded")
            {
                return item.Status;
            }

            switch (item.Verification)
            {
                case BackupVerificationStatus.Verified: return "Yes";
                case BackupVerificationStatus.Failed: return "FAILED";
                case BackupVerificationStatus.NotVerified: return "No";
                default: return "-";
            }
        }

        private void DgvHistory_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != colVerified.Index)
            {
                return;
            }

            var item = dgvHistory.Rows[e.RowIndex].Tag as BackupListItem;
            if (item == null)
            {
                return;
            }

            bool bad = item.IsDamaged || item.Verification == BackupVerificationStatus.Failed || (item.Status != null && item.Status != "Succeeded");
            Color color = bad ? AppTheme.Danger : item.Verification == BackupVerificationStatus.Verified ? AppTheme.Success : AppTheme.TextSecondary;
            e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = color;
        }

        private void DgvHistory_SelectionChanged(object sender, EventArgs e)
        {
            UpdateButtons();
        }

        private void BtnRefreshHistory_Click(object sender, EventArgs e)
        {
            LoadHistory();
        }

        private void BtnCopyPath_Click(object sender, EventArgs e)
        {
            var item = dgvHistory.CurrentRow == null ? null : dgvHistory.CurrentRow.Tag as BackupListItem;
            if (item == null || string.IsNullOrEmpty(item.FilePath))
            {
                return;
            }

            try
            {
                Clipboard.SetText(item.FilePath);
                _status.SetStatus("Copied: " + item.FilePath + " (a path on the SQL Server computer).");
            }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException || ex is InvalidOperationException)
            {
                _dialogs.ShowWarning("Copy path", "The path could not be copied: " + ex.Message);
            }
        }

        // ------------------------------------------------------------------ helpers

        private string SelectedDatabase()
        {
            var item = cboDatabase.SelectedItem as BackupDatabaseItem;
            return item != null ? item.Name : (_target != null && _target.Database != null ? _target.Database.Name : null);
        }

        private BackupType SelectedType()
        {
            return rbDifferential.Checked ? BackupType.Differential : rbLog.Checked ? BackupType.Log : BackupType.Full;
        }

        private string CurrentFingerprint()
        {
            ActiveConnection connection = _activeConnection.Current;
            return connection == null ? null : connection.Settings.GetConnectionFingerprint();
        }

        private void UpdateButtons()
        {
            bool ready = _target != null && _activeConnection.IsConnected;
            bool inputs = ready && !_isRunning;
            BackupTypeOption option = _target == null ? null : _target.Option(SelectedType());
            bool checkedOk = _assessment != null && _assessment.CanStart && _assessmentKey == Key(BuildRequest());
            _gate.Apply(btnStart, AppPermission.CreateBackup, inputs && !_isBusy && option != null && option.Available && checkedOk);
            btnCancel.Enabled = _isRunning;
            btnRefresh.Enabled = !_isBusy;
            cboDatabase.Enabled = txtFolder.Enabled = txtFileName.Enabled = btnNewName.Enabled = btnDefaultFolder.Enabled = inputs && !_isBusy;
            flpTypes.Enabled = flpOptions.Enabled = inputs;
            btnBrowse.Enabled = inputs && _target.SameComputer && _target.Server.Platform == ServerHostPlatform.Windows;
            chkBackupBeforeExecution.Enabled = ready;
            btnRefreshHistory.Enabled = ready;
            btnCopyPath.Enabled = dgvHistory.CurrentRow != null && dgvHistory.CurrentRow.Tag is BackupListItem;
        }

        private void ActiveConnection_Changed(object sender, EventArgs e)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            try
            {
                BeginInvoke(new Action(() =>
                {
                    if (Visible && !_isRunning)
                    {
                        OnNavigatedTo();
                    }
                }));
            }
            catch (InvalidOperationException)
            {
                // Window handle destroyed.
            }
        }

        private IDisposable BeginOperation(string status)
        {
            CancelOperation();
            _operation = new CancellationTokenSource();
            _isBusy = true;
            Cursor = Cursors.AppStarting;
            if (status != null)
            {
                // Null keeps the current status (for example the result of the operation that triggered a reload).
                _status.SetStatus(status);
            }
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
            private DatabaseBackupForm _owner;

            public OperationScope(DatabaseBackupForm owner)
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
