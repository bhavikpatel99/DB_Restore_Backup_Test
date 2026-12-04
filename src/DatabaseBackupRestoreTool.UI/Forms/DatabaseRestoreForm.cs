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
    /// Database Restore module (Phase 7): choose and validate a backup file on the SQL Server computer, inspect its
    /// backup sets, choose the destination (a new test database by default), check everything, confirm explicitly
    /// before an existing database is replaced, restore with progress and verify the restored database.
    /// </summary>
    public partial class DatabaseRestoreForm : Form, IModulePage, IApplicationCloseGuard
    {
        private readonly IRestoreService _restore;
        private readonly IBackupService _backup;
        private readonly IActiveConnectionContext _activeConnection;
        private readonly INavigationService _navigation;
        private readonly IDialogService _dialogs;
        private readonly IStatusService _status;
        private readonly IAppLogger _logger;
        private readonly Dictionary<string, string> _filePaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private RestoreServer _server;
        private RestoreSource _source;
        private RestoreAssessment _assessment;
        private string _assessmentKey;
        private string _loadedFingerprint;
        private int? _pendingPosition;
        private bool _isBusy;
        private bool _isRunning;
        private bool _suppressEvents;
        private bool _startIsDanger;
        private int _checkVersion;
        private CancellationTokenSource _operation;

        private readonly RoleGate _gate;

        public DatabaseRestoreForm(
            IRestoreService restore,
            IBackupService backup,
            IActiveConnectionContext activeConnection,
            INavigationService navigation,
            IDialogService dialogs,
            IStatusService status,
            IAppLogger logger,
            IAuthorizationService authorization)
        {
            _restore = restore;
            _backup = backup;
            _activeConnection = activeConnection;
            _navigation = navigation;
            _dialogs = dialogs;
            _status = status;
            _logger = logger.ForContext<DatabaseRestoreForm>();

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
            else if (_server == null || fingerprint != _loadedFingerprint)
            {
                LoadServer(true);
            }
        }

        public bool CanNavigateAway()
        {
            // A running restore continues in the background; its progress stays on this page.
            return true;
        }

        public bool CanCloseApplication()
        {
            if (!_isRunning)
            {
                return true;
            }

            _dialogs.ShowWarning("Database Restore", "A restore is running. Wait until it has finished before closing the application: "
                                                     + "a restore that is interrupted leaves the database in the RESTORING state.");
            return false;
        }

        // ------------------------------------------------------------------ setup

        private void ApplyTheme()
        {
            AutoScrollMinSize = new Size(UiScale.Px(1020), UiScale.Px(700));
            BackColor = tlpRoot.BackColor = tlpMain.BackColor = tlpLeft.BackColor = AppTheme.ContentBackground;
            lblSourceTitle.Font = lblTargetTitle.Font = AppTheme.HeadingFont;
            lblSourceTitle.ForeColor = lblTargetTitle.ForeColor = AppTheme.TextPrimary;
            lblBannerTitle.Font = AppTheme.SemiboldFont;
            lblBannerTitle.ForeColor = AppTheme.TextPrimary;
            lblBannerDetail.ForeColor = lblSetDetails.ForeColor = lblHistoryNote.ForeColor = lblVerifyResult.ForeColor = AppTheme.TextSecondary;
            lblProgress.ForeColor = AppTheme.TextSecondary;
            foreach (Label caption in new[] { lblFile, lblTarget, lblOptions, lblSafetyFolder, lblTypeName })
            {
                caption.ForeColor = AppTheme.TextSecondary;
            }

            ThemeHelper.StylePrimaryButton(btnStart);
            btnStart.EnabledChanged += ApplyStartColors;
            foreach (Button button in new[] { btnRefresh, btnRead, btnChoose, btnBrowse, btnVerify, btnTestName, btnCancel })
            {
                ThemeHelper.StyleSecondaryButton(button);
            }

            foreach (DataGridView grid in new[] { dgvSets, dgvFiles, dgvHistory })
            {
                ThemeHelper.StyleGrid(grid);
            }

            dgvFiles.RowTemplate.Height = UiScale.Px(26);
            dgvFiles.ReadOnly = false;
            colFilePath.ReadOnly = false;
            colFilePath.DefaultCellStyle.Font = AppTheme.SmallFont;
            colSetFinished.DefaultCellStyle.ForeColor = colHistStarted.DefaultCellStyle.ForeColor = colHistBy.DefaultCellStyle.ForeColor = AppTheme.TextSecondary;
            colSetSize.DefaultCellStyle.Alignment = colFileSize.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            colSetPosition.DefaultCellStyle.ForeColor = colFileType.DefaultCellStyle.ForeColor = AppTheme.TextMuted;
            rtbChecks.BackColor = rtbLog.BackColor = tabLog.BackColor = tabHistory.BackColor = AppTheme.Surface;

            toolTip.SetToolTip(txtBackupFile, "The backup file as a path on the SQL Server computer (for example D:\\Backups\\RecruitmentDB.bak or /var/opt/mssql/backup/RecruitmentDB.bak). "
                                              + "SQL Server reads the file, not this application. Press Enter to read it.");
            toolTip.SetToolTip(btnChoose, "Pick a backup from SQL Server's backup history (msdb) and this tool's records");
            toolTip.SetToolTip(btnBrowse, "Only available when SQL Server runs on this computer");
            toolTip.SetToolTip(btnVerify, "Check the selected backup set with RESTORE VERIFYONLY (WITH CHECKSUM when the backup has checksums)");
            toolTip.SetToolTip(cboTarget, "Select an existing database to replace it, or type a new name. Restoring into a separate test database is recommended.");
            toolTip.SetToolTip(btnTestName, "Use a separate test database: <Source>_Test (for example RecruitmentDB_Test)");
            toolTip.SetToolTip(chkRecovery, "Ticked: the database is usable afterwards. Unticked (NORECOVERY): it stays RESTORING so that differential or log backups can be applied next.");
            toolTip.SetToolTip(chkChecksum, "Verify the backup checksums while restoring (only when the backup has checksums)");
            toolTip.SetToolTip(chkCheckDb, "Run DBCC CHECKDB on the restored database (after a restore WITH RECOVERY)");
            toolTip.SetToolTip(chkDisconnect, "SINGLE_USER WITH ROLLBACK IMMEDIATE before replacing the database: other sessions are disconnected and their open transactions are rolled back");
            toolTip.SetToolTip(chkSafetyBackup, "A full, copy-only, verified backup of the database being replaced, taken first. If it fails, nothing is restored. Always taken for production databases.");
            toolTip.SetToolTip(txtSafetyFolder, "Folder on the SQL Server computer for the safety backup");
            toolTip.SetToolTip(colFilePath.DataGridView, "Double-click a path to change where SQL Server creates the file");
        }

        // ------------------------------------------------------------------ loading

        private async void LoadServer(bool announce)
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
                OperationResult<RestoreServer> result;
                using (BeginOperation(announce ? "Reading restore information from the server..." : null))
                {
                    result = await _restore.LoadAsync(_operation.Token);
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
                    _status.SetStatus("Restore information read from " + result.Value.Server.ServerName + ".");
                }

                LoadHistory();
                if (_source != null && _source.IsReadable)
                {
                    RequestCheck(true);
                }
            }
            catch (OperationCanceledException)
            {
                // Page closed or reloaded.
            }
            catch (Exception ex)
            {
                HandleUnexpected("Load restore information", ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        private void Bind(RestoreServer server)
        {
            bool serverChanged = _server == null || !string.Equals(_server.Server.ServerName, server.Server.ServerName, StringComparison.OrdinalIgnoreCase);
            _server = server;
            _loadedFingerprint = CurrentFingerprint();
            BackupServerInfo info = server.Server;

            badgeTarget.SetStatus(server.IsProductionServer ? new StatusDisplay("PRODUCTION", BadgeKind.Danger) : new StatusDisplay("Connected", BadgeKind.Success));
            cardBanner.AccentColor = server.IsProductionServer ? AppTheme.Danger : AppTheme.Success;
            lblBannerTitle.Text = "Restore on " + info.ServerName + (server.IsProductionServer ? "  -  " + server.ProductionReason : string.Empty);
            lblBannerDetail.Text = string.Format(CultureInfo.CurrentCulture, "SQL Server runs on {0} ({1}){2}  ·  new files go to {3}  ·  backup files are read by {4}",
                info.HostName ?? "?", info.Platform, server.SameComputer ? ", this computer" : ", another computer: paths are on that computer",
                server.DefaultDataFolder ?? "an unknown folder", info.ServiceAccount ?? "the SQL Server service account");
            toolTip.SetToolTip(lblBannerDetail, lblBannerDetail.Text);
            btnRefresh.Text = "&Refresh";

            _suppressEvents = true;
            try
            {
                string target = cboTarget.Text;
                cboTarget.Items.Clear();
                foreach (BackupDatabaseItem database in server.Databases.Where(d => !d.IsSystem))
                {
                    cboTarget.Items.Add(database.Name);
                }

                cboTarget.Text = serverChanged ? string.Empty : target;
                if (serverChanged || txtSafetyFolder.Text.Trim().Length == 0)
                {
                    txtSafetyFolder.Text = server.BackupFolder ?? string.Empty;
                }

                if (serverChanged)
                {
                    txtBackupFile.Text = string.Empty;
                    ClearSource("Enter the path of a backup file on " + (info.HostName ?? "the SQL Server computer") + ", or choose one from the backup list.");
                }
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private void ShowNotConnected()
        {
            _server = null;
            _assessment = null;
            badgeTarget.SetStatus(new StatusDisplay("Not connected", BadgeKind.Neutral));
            cardBanner.AccentColor = AppTheme.Neutral;
            lblBannerTitle.Text = "No database connection";
            lblBannerDetail.Text = "Restores run on the server of the active connection. Connect in Database Connections first.";
            btnRefresh.Text = "Connect...";
            cboTarget.Items.Clear();
            ClearSource(string.Empty);
            dgvFiles.Rows.Clear();
            lblTargetInfo.Text = string.Empty;
            SetChecks(new[] { new CheckItem(CheckLevel.Information, "Connect to a SQL Server in Database Connections to restore backups.") });
            dgvHistory.Rows.Clear();
            lblHistoryNote.Text = string.Empty;
            UpdateButtons();
        }

        // ------------------------------------------------------------------ backup file

        private void TxtBackupFile_TextChanged(object sender, EventArgs e)
        {
            if (_suppressEvents)
            {
                return;
            }

            if (_source != null && !string.Equals(_source.FilePath, txtBackupFile.Text.Trim(), StringComparison.Ordinal))
            {
                ClearSource("Click Read to read the backup file.");
            }

            UpdateButtons();
        }

        private void TxtBackupFile_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && btnRead.Enabled)
            {
                e.SuppressKeyPress = true;
                ReadBackup();
            }
        }

        private void BtnRead_Click(object sender, EventArgs e)
        {
            ReadBackup();
        }

        private void BtnChoose_Click(object sender, EventArgs e)
        {
            if (_server == null)
            {
                return;
            }

            string path;
            int position;
            string database = _source != null && SelectedSet() != null ? SelectedSet().DatabaseName : _server.ConnectedDatabase;
            if (BackupPickerDialog.Ask(this, _backup, _server.Databases, database, out path, out position))
            {
                _suppressEvents = true;
                txtBackupFile.Text = path;
                _suppressEvents = false;
                _pendingPosition = position;
                ReadBackup();
            }
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog
            {
                Title = "Backup file (SQL Server runs on this computer)",
                Filter = "SQL Server backups (*.bak;*.trn)|*.bak;*.trn|All files (*.*)|*.*",
                CheckFileExists = true
            })
            {
                string folder = _server == null ? null : _server.BackupFolder;
                if (!string.IsNullOrEmpty(folder) && System.IO.Directory.Exists(folder))
                {
                    dialog.InitialDirectory = folder;
                }

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _suppressEvents = true;
                    txtBackupFile.Text = dialog.FileName;
                    _suppressEvents = false;
                    ReadBackup();
                }
            }
        }

        private async void ReadBackup()
        {
            string path = txtBackupFile.Text.Trim();
            if (_isBusy || _server == null || path.Length == 0)
            {
                return;
            }

            int? position = _pendingPosition;
            _pendingPosition = null;
            try
            {
                RestoreSource source;
                using (BeginOperation("Reading the backup file (RESTORE HEADERONLY)..."))
                {
                    source = await _restore.ReadBackupAsync(path, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                BindSource(source, position);
                _status.SetStatus(source.IsReadable
                        ? string.Format(CultureInfo.CurrentCulture, "{0} backup set(s) in {1}.", source.Sets.Count, source.FilePath)
                        : source.Problem,
                    source.IsReadable ? BadgeKind.Neutral : BadgeKind.Danger);
            }
            catch (OperationCanceledException)
            {
                // Page closed.
            }
            catch (Exception ex)
            {
                HandleUnexpected("Read backup file", ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        private void BindSource(RestoreSource source, int? position)
        {
            _source = source;
            _suppressEvents = true;
            try
            {
                dgvSets.Rows.Clear();
                lblVerifyResult.Text = string.Empty;
                if (!source.IsReadable)
                {
                    lblSetDetails.Text = source.Problem + (string.IsNullOrEmpty(source.Hint) ? string.Empty : "\r\n" + source.Hint);
                    lblSetDetails.ForeColor = AppTheme.Danger;
                    toolTip.SetToolTip(lblSetDetails, lblSetDetails.Text);
                    _assessment = null;
                    SetChecks(new[] { new CheckItem(CheckLevel.Error, source.Problem) });
                    return;
                }

                foreach (BackupSetHeader set in source.Sets)
                {
                    int index = dgvSets.Rows.Add(
                        set.Position,
                        set.Type.HasValue ? BackupService.Describe(set.Type.Value) + (set.IsCopyOnly ? " (copy-only)" : string.Empty) : set.TypeDescription ?? "Other",
                        set.DatabaseName,
                        set.FinishDate.HasValue ? set.FinishDate.Value.ToString("g", CultureInfo.CurrentCulture) : "-",
                        set.SizeBytes.HasValue ? FormatHelper.FormatBytes(set.CompressedSizeBytes ?? set.SizeBytes.Value) : "-");
                    dgvSets.Rows[index].Tag = set;
                    if (set.IsDamaged || !set.Type.HasValue)
                    {
                        dgvSets.Rows[index].DefaultCellStyle.ForeColor = dgvSets.Rows[index].DefaultCellStyle.SelectionForeColor = AppTheme.Danger;
                    }
                }

                DataGridViewRow selected = dgvSets.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => ((BackupSetHeader)r.Tag).Position == position)
                                           ?? dgvSets.Rows.Cast<DataGridViewRow>().FirstOrDefault();
                if (selected != null)
                {
                    dgvSets.CurrentCell = selected.Cells[0];
                    selected.Selected = true;
                }
            }
            finally
            {
                _suppressEvents = false;
            }

            ShowSelectedSet(true);
        }

        private void ClearSource(string message)
        {
            _source = null;
            _assessment = null;
            dgvSets.Rows.Clear();
            dgvFiles.Rows.Clear();
            lblSetDetails.Text = message;
            lblSetDetails.ForeColor = AppTheme.TextSecondary;
            lblVerifyResult.Text = string.Empty;
            lblTargetInfo.Text = string.Empty;
            if (_server != null)
            {
                SetChecks(new[] { new CheckItem(CheckLevel.Information, "Read a backup file to check the restore.") });
            }
        }

        private void DgvSets_SelectionChanged(object sender, EventArgs e)
        {
            if (!_suppressEvents)
            {
                ShowSelectedSet(false);
            }
        }

        private void ShowSelectedSet(bool newFile)
        {
            BackupSetHeader set = SelectedSet();
            lblVerifyResult.Text = string.Empty;
            if (set == null)
            {
                UpdateButtons();
                return;
            }

            lblSetDetails.ForeColor = AppTheme.TextSecondary;
            lblSetDetails.Text = string.Format(CultureInfo.CurrentCulture,
                "From {0} ({1}), {2}  ·  {3} recovery  ·  compatibility {4}  ·  {5}\r\nTaken {6} by {7}{8}{9}",
                set.ServerName ?? "?", RestorePathRules.VersionName(set.SoftwareVersionMajor) + (set.SoftwareVersion == null ? string.Empty : " " + set.SoftwareVersion),
                set.Collation ?? "collation unknown", set.RecoveryModel ?? "?", set.CompatibilityLevel, set.HasChecksums ? "with checksums" : "no checksums",
                set.StartDate.HasValue ? set.StartDate.Value.ToString("g", CultureInfo.CurrentCulture) : "?", set.UserName ?? "?",
                string.IsNullOrEmpty(set.BackupName) ? string.Empty : "  ·  " + set.BackupName,
                set.IsEncrypted ? "  ·  ENCRYPTED" : string.Empty);
            toolTip.SetToolTip(lblSetDetails, lblSetDetails.Text + (string.IsNullOrEmpty(set.Description) ? string.Empty : "\r\n" + set.Description));

            // A separate test database is the default destination for a full backup.
            if (newFile && set.Type == BackupType.Full && cboTarget.Text.Trim().Length == 0)
            {
                SuggestTestName();
            }

            _filePaths.Clear();
            RequestCheck(true);
        }

        private async void BtnVerify_Click(object sender, EventArgs e)
        {
            BackupSetHeader set = SelectedSet();
            if (_isBusy || set == null || _source == null)
            {
                return;
            }

            try
            {
                BackupFileVerification verification;
                using (BeginOperation("Verifying backup set " + set.Position + "..."))
                {
                    _isRunning = true;
                    ShowProgress(true);
                    try
                    {
                        verification = await _restore.VerifyBackupAsync(_source.FilePath, set, new Progress<RestoreProgress>(OnProgress), _operation.Token);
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

                ShowProgress(false);
                lblVerifyResult.Text = verification.Message + (string.IsNullOrEmpty(verification.Hint) ? string.Empty : " " + verification.Hint);
                lblVerifyResult.ForeColor = verification.Status == BackupVerificationStatus.Verified ? AppTheme.Success
                    : verification.Status == BackupVerificationStatus.Failed ? AppTheme.Danger : AppTheme.Warning;
                toolTip.SetToolTip(lblVerifyResult, lblVerifyResult.Text);
                _status.SetStatus(verification.Message, verification.Status == BackupVerificationStatus.Verified ? BadgeKind.Success
                    : verification.Status == BackupVerificationStatus.Failed ? BadgeKind.Danger : BadgeKind.Warning);
            }
            catch (Exception ex)
            {
                HandleUnexpected("Verify backup", ex);
            }
            finally
            {
                ShowProgress(false);
                UpdateButtons();
            }
        }

        // ------------------------------------------------------------------ destination and checks

        private void BtnTestName_Click(object sender, EventArgs e)
        {
            SuggestTestName();
        }

        private void SuggestTestName()
        {
            BackupSetHeader set = SelectedSet();
            if (set == null || _server == null)
            {
                return;
            }

            cboTarget.Text = RestorePathRules.SuggestTestName(set.DatabaseName, _server.Databases.Select(d => d.Name));
        }

        private void Target_Changed(object sender, EventArgs e)
        {
            if (_suppressEvents)
            {
                return;
            }

            // File paths are named after the destination; the confirmation belongs to one destination.
            _filePaths.Clear();
            ResetConfirmation();
            RequestCheck(false);
        }

        private void Option_Changed(object sender, EventArgs e)
        {
            if (!_suppressEvents)
            {
                RequestCheck(false);
            }
        }

        private void Confirmation_Changed(object sender, EventArgs e)
        {
            UpdateButtons();
        }

        private void DgvFiles_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != colFilePath.Index)
            {
                return;
            }

            var move = dgvFiles.Rows[e.RowIndex].Tag as RestoreFileMove;
            string value = Convert.ToString(dgvFiles.Rows[e.RowIndex].Cells[e.ColumnIndex].Value, CultureInfo.CurrentCulture);
            if (move == null || string.Equals(value, move.TargetPath, StringComparison.Ordinal))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(value))
            {
                _filePaths.Remove(move.LogicalName);
            }
            else
            {
                _filePaths[move.LogicalName] = value.Trim();
            }

            RequestCheck(false);
        }

        private void RequestCheck(bool immediate)
        {
            _assessment = null;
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
            if (_server == null || _isRunning || _source == null || !_source.IsReadable || SelectedSet() == null)
            {
                return;
            }

            RestoreRequest request = BuildRequest();
            string key = Key(request);
            int version = ++_checkVersion;
            try
            {
                SetChecks(new[] { new CheckItem(CheckLevel.Information, "Checking...") });
                RestoreAssessment assessment = await _restore.AssessAsync(request, CancellationToken.None);
                if (IsDisposed || version != _checkVersion)
                {
                    return;
                }

                _assessment = assessment;
                _assessmentKey = key;
                BindAssessment(assessment);
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Checking the restore failed");
                SetChecks(new[] { new CheckItem(CheckLevel.Warning, "The restore could not be checked: " + ex.Message) });
            }
            finally
            {
                UpdateButtons();
            }
        }

        private void BindAssessment(RestoreAssessment assessment)
        {
            string target = assessment.TargetDatabase;
            if (assessment.Set == null || string.IsNullOrEmpty(target))
            {
                lblTargetInfo.Text = string.Empty;
            }
            else if (assessment.ReplacesExisting)
            {
                lblTargetInfo.Text = (assessment.IsProductionTarget ? "REPLACES the PRODUCTION database " : "REPLACES the existing database ") + target
                                     + " (" + (assessment.TargetState ?? "?").ToLowerInvariant() + "). Its current data is overwritten.";
                lblTargetInfo.ForeColor = AppTheme.Danger;
            }
            else if (assessment.AppliesToRestoring)
            {
                lblTargetInfo.Text = "Applies the backup to " + target + ", which is waiting for more backups (RESTORING).";
                lblTargetInfo.ForeColor = AppTheme.Info;
            }
            else if (assessment.Set.Type == BackupType.Full && !assessment.TargetExists)
            {
                lblTargetInfo.Text = "Creates the new database " + target + ". No existing database is changed.";
                lblTargetInfo.ForeColor = AppTheme.Success;
            }
            else
            {
                lblTargetInfo.Text = string.Empty;
            }

            toolTip.SetToolTip(lblTargetInfo, lblTargetInfo.Text);

            if (!dgvFiles.IsCurrentCellInEditMode)
            {
                dgvFiles.Rows.Clear();
                foreach (RestoreFileMove move in assessment.Files)
                {
                    int index = dgvFiles.Rows.Add(move.LogicalName, move.FileTypeText, move.TargetPath, FormatHelper.FormatBytes(move.SizeBytes));
                    DataGridViewRow row = dgvFiles.Rows[index];
                    row.Tag = move;
                    row.Cells[colFilePath.Index].ToolTipText = (move.Problem ?? (move.ReusesTargetFile ? "A file of the database being replaced (overwritten)." : "A new file."))
                                                               + "\r\nIn the backup: " + move.OriginalPath;
                    if (move.Problem != null)
                    {
                        row.Cells[colFilePath.Index].Style.ForeColor = row.Cells[colFilePath.Index].Style.SelectionForeColor = AppTheme.Danger;
                    }
                }
            }

            _suppressEvents = true;
            try
            {
                if (assessment.SafetyBackupForced)
                {
                    chkSafetyBackup.Checked = true;
                }
            }
            finally
            {
                _suppressEvents = false;
            }

            chkConfirmReplace.Text = assessment.ReplacesExisting
                ? "I understand that the existing database " + target + " is &replaced"
                : "I understand that the existing database is &replaced";
            lblTypeName.Text = assessment.ReplacesExisting ? "Type " + target + " to confirm:" : "Type the database name to confirm:";
            chkAuthorizeProduction.Text = assessment.RequiresProductionAuthorization
                ? "I am &authorised to replace the PRODUCTION database " + target
                : "I am &authorised to replace this PRODUCTION database";
            chkConfirmReplace.ForeColor = lblTypeName.ForeColor = assessment.ReplacesExisting ? AppTheme.Danger : AppTheme.TextMuted;
            chkAuthorizeProduction.ForeColor = assessment.RequiresProductionAuthorization ? AppTheme.Danger : AppTheme.TextMuted;
            SetChecks(assessment.Items);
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

        private RestoreRequest BuildRequest()
        {
            BackupSetHeader set = SelectedSet();
            return new RestoreRequest
            {
                FilePath = _source == null ? null : _source.FilePath,
                Position = set == null ? 1 : set.Position,
                TargetDatabase = cboTarget.Text.Trim(),
                Recovery = chkRecovery.Checked,
                Checksum = chkChecksum.Checked,
                CheckIntegrity = chkCheckDb.Checked,
                DisconnectUsers = chkDisconnect.Checked,
                SafetyBackup = chkSafetyBackup.Checked,
                SafetyBackupFolder = txtSafetyFolder.Text.Trim(),
                FilePaths = new Dictionary<string, string>(_filePaths, StringComparer.OrdinalIgnoreCase)
            };
        }

        private static string Key(RestoreRequest request)
        {
            return string.Join("|", request.FilePath, request.Position, request.TargetDatabase, request.Recovery, request.Checksum, request.CheckIntegrity,
                request.DisconnectUsers, request.SafetyBackup, request.SafetyBackupFolder,
                string.Join(";", request.FilePaths.OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase).Select(p => p.Key + "=" + p.Value)));
        }

        private RestoreConfirmation BuildConfirmation()
        {
            return new RestoreConfirmation
            {
                ConfirmReplace = chkConfirmReplace.Checked,
                TypedDatabaseName = txtTypedName.Text,
                AuthorizeProduction = chkAuthorizeProduction.Checked
            };
        }

        private void ResetConfirmation()
        {
            chkConfirmReplace.Checked = false;
            chkAuthorizeProduction.Checked = false;
            txtTypedName.Text = string.Empty;
        }

        // ------------------------------------------------------------------ restore

        private async void BtnStart_Click(object sender, EventArgs e)
        {
            RestoreAssessment assessment = _assessment;
            if (_isBusy || _server == null || assessment == null || assessment.Set == null)
            {
                return;
            }

            RestoreRequest request = BuildRequest();
            RestoreConfirmation confirmation = BuildConfirmation();
            string missing = _restore.ValidateConfirmation(assessment, confirmation);
            if (missing != null || _assessmentKey != Key(request))
            {
                _dialogs.ShowWarning("Database Restore", missing ?? "The settings changed since they were checked. Wait for the checks to complete.");
                return;
            }

            if (!_dialogs.Confirm("Database Restore", BuildFinalQuestion(assessment, request)))
            {
                return;
            }

            rtbLog.Clear();
            tabActivity.SelectedTab = tabLog;
            RestoreResult result;
            try
            {
                using (BeginOperation("Restoring " + assessment.TargetDatabase + "..."))
                {
                    _isRunning = true;
                    UpdateButtons();
                    ShowProgress(true);
                    lblProgress.Text = "Starting...";
                    try
                    {
                        result = await _restore.RestoreAsync(request, confirmation, new Progress<RestoreProgress>(OnProgress), _operation.Token);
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

                ShowProgress(false);
                ResetConfirmation();
                ReportResult(result);
                LoadServer(false);
            }
            catch (Exception ex)
            {
                HandleUnexpected("Restore", ex);
            }
            finally
            {
                ShowProgress(false);
                UpdateButtons();
            }
        }

        private string BuildFinalQuestion(RestoreAssessment assessment, RestoreRequest request)
        {
            BackupSetHeader set = assessment.Set;
            string what = string.Format(CultureInfo.CurrentCulture, "Restore the {0} backup of {1} (taken {2})\r\nfrom {3}\r\ninto {4} on {5}{6}?",
                BackupService.Describe(set.Type ?? BackupType.Full).ToLowerInvariant(), set.DatabaseName,
                set.FinishDate.HasValue ? set.FinishDate.Value.ToString("g", CultureInfo.CurrentCulture) : "?",
                assessment.FilePath, assessment.TargetDatabase, _server.Server.ServerName, request.Recovery ? string.Empty : " WITH NORECOVERY");
            if (!assessment.ReplacesExisting)
            {
                return what;
            }

            return what + "\r\n\r\n" + (assessment.IsProductionTarget ? "THIS IS A PRODUCTION DATABASE. " : string.Empty)
                   + "The current contents of " + assessment.TargetDatabase + " are overwritten"
                   + (assessment.SafetyBackupPlanned ? "; a safety backup is taken first to " + assessment.SafetyBackupFolder + "." : " and NO safety backup is taken.")
                   + (request.DisconnectUsers ? "\r\nOther users are disconnected and their open transactions are rolled back." : string.Empty);
        }

        private void OnProgress(RestoreProgress progress)
        {
            if (IsDisposed)
            {
                return;
            }

            if (progress.Percent.HasValue)
            {
                pbRestore.Value = Math.Max(0, Math.Min(100, progress.Percent.Value));
                lblProgress.Text = progress.Stage + " " + progress.Percent.Value + " %";
            }
            else if (!string.IsNullOrEmpty(progress.Stage) && !lblProgress.Text.StartsWith(progress.Stage, StringComparison.Ordinal))
            {
                lblProgress.Text = progress.Stage + "...";
            }

            AppendLog(progress.Message);
        }

        private void ReportResult(RestoreResult result)
        {
            BadgeKind kind = result.Succeeded
                ? (result.Verification == BackupVerificationStatus.Failed ? BadgeKind.Danger : result.Verification == BackupVerificationStatus.Verified ? BadgeKind.Success : BadgeKind.Warning)
                : result.Status == RestoreStatus.Cancelled ? BadgeKind.Warning : BadgeKind.Danger;
            _status.SetStatus(result.Message, kind);
            if (result.HistoryError != null)
            {
                AppendLog(result.HistoryError);
            }

            if (result.Succeeded && result.Summary != null && result.Summary.OrphanedUsers.Count > 0)
            {
                AppendLog("Note: users without a login on this server: " + string.Join(", ", result.Summary.OrphanedUsers) + ".");
            }

            if (!result.Succeeded)
            {
                _dialogs.ShowWarning("Database Restore", result.Message + (string.IsNullOrEmpty(result.Hint) ? string.Empty : "\r\n\r\n" + result.Hint));
            }
            else if (result.Verification == BackupVerificationStatus.Failed)
            {
                _dialogs.ShowWarning("Database Restore", "The restore completed, but the verification of the restored database FAILED.\r\n\r\n" + result.VerificationMessage);
            }
            else
            {
                _dialogs.ShowInfo("Database Restore", result.Message
                    + (result.SafetyBackup != null && result.SafetyBackup.Succeeded ? "\r\n\r\nSafety backup of the replaced database: " + result.SafetyBackup.FilePath : string.Empty));
            }
        }

        private void BtnCancel_Click(object sender, EventArgs e)
        {
            if (!_isRunning)
            {
                return;
            }

            if (!_dialogs.Confirm("Database Restore", "Cancel the running operation?\r\n\r\nA restore that is stopped part-way leaves the database in the RESTORING state (not usable) "
                                                      + "until it is restored again."))
            {
                return;
            }

            if (_isRunning)
            {
                _status.SetStatus("Cancelling...", BadgeKind.Warning);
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

            LoadServer(true);
        }

        private void ShowProgress(bool visible)
        {
            pbRestore.Visible = visible;
            if (visible)
            {
                pbRestore.Value = 0;
            }
            else
            {
                lblProgress.Text = string.Empty;
            }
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

        // ------------------------------------------------------------------ history

        private void TabActivity_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (tabActivity.SelectedTab == tabHistory && _server != null)
            {
                LoadHistory();
            }
        }

        private async void LoadHistory()
        {
            if (_server == null)
            {
                return;
            }

            try
            {
                lblHistoryNote.Text = "Loading...";
                OperationResult<IReadOnlyList<RestoreHistoryRecord>> result = await _restore.ListHistoryAsync(null, CancellationToken.None);
                if (IsDisposed)
                {
                    return;
                }

                dgvHistory.Rows.Clear();
                if (!result.Succeeded)
                {
                    lblHistoryNote.Text = result.Message;
                    return;
                }

                foreach (RestoreHistoryRecord record in result.Value)
                {
                    int index = dgvHistory.Rows.Add(
                        record.StartedUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture),
                        record.TargetDatabaseName + (record.ReplacedExisting ? " (replaced)" : string.Empty),
                        record.BackupType == BackupType.Log ? "Log" : BackupService.Describe(record.BackupType),
                        record.Status.ToString(),
                        record.VerificationStatus == BackupVerificationStatus.Verified ? "Yes" : record.VerificationStatus == BackupVerificationStatus.Failed ? "FAILED" : "-",
                        record.SourceFilePath,
                        record.ExecutedBy);
                    DataGridViewRow row = dgvHistory.Rows[index];
                    row.Tag = record;
                    row.Cells[colHistSource.Index].ToolTipText = record.SourceFilePath + (record.BackupSetPosition > 1 ? " (set " + record.BackupSetPosition + ")" : string.Empty)
                                                                 + (string.IsNullOrEmpty(record.SafetyBackupFile) ? string.Empty : "\r\nSafety backup: " + record.SafetyBackupFile);
                    row.Cells[colHistStatus.Index].ToolTipText = record.ErrorMessage ?? record.VerificationMessage;
                }

                lblHistoryNote.Text = string.Format(CultureInfo.CurrentCulture, "{0} restore(s) on {1} recorded by this tool.", result.Value.Count, _server.Server.ServerName);
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Listing restores failed");
                lblHistoryNote.Text = "The restore history could not be read: " + ex.Message;
            }
        }

        private void DgvHistory_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || (e.ColumnIndex != colHistStatus.Index && e.ColumnIndex != colHistVerified.Index))
            {
                return;
            }

            var record = dgvHistory.Rows[e.RowIndex].Tag as RestoreHistoryRecord;
            if (record == null)
            {
                return;
            }

            Color color = e.ColumnIndex == colHistStatus.Index
                ? (record.Status == RestoreStatus.Succeeded ? AppTheme.Success : record.Status == RestoreStatus.Running ? AppTheme.Info : record.Status == RestoreStatus.Cancelled ? AppTheme.Warning : AppTheme.Danger)
                : (record.VerificationStatus == BackupVerificationStatus.Verified ? AppTheme.Success : record.VerificationStatus == BackupVerificationStatus.Failed ? AppTheme.Danger : AppTheme.TextSecondary);
            e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = color;
        }

        // ------------------------------------------------------------------ helpers

        private BackupSetHeader SelectedSet()
        {
            return dgvSets.CurrentRow == null ? null : dgvSets.CurrentRow.Tag as BackupSetHeader;
        }

        private string CurrentFingerprint()
        {
            ActiveConnection connection = _activeConnection.Current;
            return connection == null ? null : connection.Settings.GetConnectionFingerprint();
        }

        private void UpdateButtons()
        {
            bool ready = _server != null && _activeConnection.IsConnected;
            bool inputs = ready && !_isRunning && !_isBusy;
            bool readable = _source != null && _source.IsReadable;
            RestoreAssessment assessment = _assessment;
            bool current = assessment != null && _assessmentKey == Key(BuildRequest());
            bool replaces = current && assessment.ReplacesExisting;

            btnRefresh.Enabled = !_isBusy;
            txtBackupFile.Enabled = btnChoose.Enabled = inputs;
            btnRead.Enabled = inputs && txtBackupFile.Text.Trim().Length > 0;
            btnBrowse.Enabled = inputs && _server.SameComputer && _server.Server.Platform == ServerHostPlatform.Windows;
            btnVerify.Enabled = inputs && readable && SelectedSet() != null;
            dgvSets.Enabled = !_isRunning;
            cboTarget.Enabled = btnTestName.Enabled = inputs && readable;
            dgvFiles.Enabled = flpOptions.Enabled = inputs && readable;
            chkDisconnect.Enabled = inputs && replaces && string.Equals(assessment.TargetState, "ONLINE", StringComparison.OrdinalIgnoreCase);
            chkSafetyBackup.Enabled = inputs && replaces && !assessment.SafetyBackupForced;
            txtSafetyFolder.Enabled = inputs && replaces && assessment.SafetyBackupPlanned;
            chkConfirmReplace.Enabled = txtTypedName.Enabled = inputs && replaces;
            chkAuthorizeProduction.Enabled = inputs && current && assessment.RequiresProductionAuthorization;

            bool confirmed = current && assessment.CanStart && _restore.ValidateConfirmation(assessment, BuildConfirmation()) == null;
            _gate.Apply(btnStart, AppPermission.RestoreDatabase, inputs && confirmed);
            btnStart.Text = replaces ? "&Replace Database" : "&Start Restore";
            if (_startIsDanger != replaces)
            {
                _startIsDanger = replaces;
                ApplyStartColors(btnStart, EventArgs.Empty);
            }

            btnCancel.Enabled = _isRunning;
        }

        /// <summary>Red when the restore replaces an existing database, blue otherwise (runs after the theme's own handler).</summary>
        private void ApplyStartColors(object sender, EventArgs e)
        {
            Color color = _startIsDanger
                ? (btnStart.Enabled ? AppTheme.Danger : Color.FromArgb(252, 165, 165))
                : (btnStart.Enabled ? AppTheme.Accent : AppTheme.AccentDisabled);
            btnStart.BackColor = btnStart.FlatAppearance.BorderColor = color;
            // A disabled button keeps its colour on hover (Mono paints the hover colour of a disabled flat button).
            btnStart.FlatAppearance.MouseOverBackColor = btnStart.FlatAppearance.MouseDownBackColor = !btnStart.Enabled ? color
                : _startIsDanger ? Color.FromArgb(185, 28, 28) : AppTheme.AccentHover;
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
            private DatabaseRestoreForm _owner;

            public OperationScope(DatabaseRestoreForm owner)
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
