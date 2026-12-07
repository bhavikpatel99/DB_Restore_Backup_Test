using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Validators;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Constants;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.UI.Models;
using DatabaseBackupRestoreTool.UI.Navigation;
using DatabaseBackupRestoreTool.UI.Services;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Forms
{
    /// <summary>
    /// Settings module (Phase 10): the user's access, the shared security policy, role assignments, the audit log, the
    /// security self-check and the local configuration. Every change is made by a stored procedure that validates and
    /// audits it; the page only disables what the current role cannot do.
    /// </summary>
    public partial class SettingsForm : Form, IModulePage
    {
        private readonly IAuthorizationService _authorization;
        private readonly ISecurityAdministrationService _administration;
        private readonly IDialogService _dialogs;
        private readonly IStatusService _status;
        private readonly ICurrentUserService _currentUser;
        private readonly AppSettings _settings;
        private readonly IAppLogger _logger;

        private SecurityPolicy _storedPolicy;
        private IReadOnlyList<RoleAssignment> _assignments = new RoleAssignment[0];
        private IReadOnlyList<AuditEntry> _auditEntries = new AuditEntry[0];
        private bool _assignmentsLoaded;
        private bool _auditLoaded;
        private bool _checksRun;
        private bool _isBusy;
        private bool _suppressEvents;
        private CancellationTokenSource _operation;

        public SettingsForm(
            IAuthorizationService authorization,
            ISecurityAdministrationService administration,
            IDialogService dialogs,
            IStatusService status,
            ICurrentUserService currentUser,
            AppSettings settings,
            IAppLogger logger)
        {
            _authorization = authorization;
            _administration = administration;
            _dialogs = dialogs;
            _status = status;
            _currentUser = currentUser;
            _settings = settings;
            _logger = logger.ForContext<SettingsForm>();

            InitializeComponent();
            ApplyTheme();
            FillFixedLists();
            ShowAccess();
            ShowPolicy(_authorization.Policy);
            _authorization.Changed += Authorization_Changed;
            Disposed += (sender, e) =>
            {
                _authorization.Changed -= Authorization_Changed;
                CancelOperation();
            };
        }

        // ------------------------------------------------------------------ IModulePage

        public void OnNavigatedTo()
        {
            ShowAccess();
            ShowConfiguration();
            if (!_isBusy)
            {
                LoadPage(refreshAccess: false);
            }
        }

        public bool CanNavigateAway()
        {
            if (!IsPolicyDirty())
            {
                return true;
            }

            if (!_dialogs.Confirm("Unsaved security policy", "The security policy has changes that are not saved.\r\n\r\nLeave the Settings page and discard them?"))
            {
                tabSettings.SelectedTab = tabPolicy;
                return false;
            }

            ShowPolicy(_storedPolicy ?? _authorization.Policy);
            return true;
        }

        // ------------------------------------------------------------------ setup

        private void ApplyTheme()
        {
            AutoScrollMinSize = new Size(UiScale.Px(960), UiScale.Px(620));
            BackColor = tlpRoot.BackColor = AppTheme.ContentBackground;
            cardBanner.BackColor = cardMain.BackColor = AppTheme.Surface;
            foreach (TabPage page in new[] { tabAccess, tabPolicy, tabRoles, tabAudit, tabChecks, tabConfig })
            {
                page.BackColor = AppTheme.Surface;
            }

            lblBannerTitle.Font = AppTheme.SemiboldFont;
            lblBannerTitle.ForeColor = lblAccessSummary.ForeColor = AppTheme.TextPrimary;
            lblBannerDetail.ForeColor = lblRetentionDays.ForeColor = lblAuditCount.ForeColor = lblChecksSummary.ForeColor = lblRoleStatus.ForeColor = AppTheme.TextSecondary;
            lblPolicyNote.ForeColor = lblRolesNote.ForeColor = lblConfigNote.ForeColor = AppTheme.TextMuted;
            lblProduction.Font = AppTheme.SemiboldFont;
            lblProduction.ForeColor = AppTheme.TextPrimary;
            foreach (Label caption in new[] { lblDefaultRole, lblRetention, lblPrincipal, lblNotes, lblAuditCategory, lblAuditOutcome, lblAuditText, lblAuditDays })
            {
                caption.ForeColor = AppTheme.TextSecondary;
            }

            ThemeHelper.StylePrimaryButton(btnSavePolicy);
            ThemeHelper.StylePrimaryButton(btnSaveRole);
            ThemeHelper.StylePrimaryButton(btnAuditSearch);
            ThemeHelper.StylePrimaryButton(btnRunChecks);
            ThemeHelper.StyleDangerButton(btnPurgeAudit);
            ThemeHelper.StyleDangerButton(btnRemoveRole);
            foreach (Button button in new[] { btnRefresh, btnUndoPolicy, btnNewRole, btnOpenDataFolder, btnOpenLogsFolder, btnOpenConfigFolder })
            {
                ThemeHelper.StyleSecondaryButton(button);
            }

            foreach (DataGridView grid in new[] { dgvPermissions, dgvRoles, dgvAudit, dgvChecks, dgvConfig })
            {
                ThemeHelper.StyleGrid(grid);
                grid.RowTemplate.Height = UiScale.Px(26);
            }

            colAllowed.DefaultCellStyle.Font = colCheckStatus.DefaultCellStyle.Font = colAuditOutcome.DefaultCellStyle.Font = AppTheme.SmallBoldFont;
            colMinimumRole.DefaultCellStyle.ForeColor = colGrantedBy.DefaultCellStyle.ForeColor = colGranted.DefaultCellStyle.ForeColor = AppTheme.TextSecondary;
            colAuditTime.DefaultCellStyle.ForeColor = colAuditMachine.DefaultCellStyle.ForeColor = AppTheme.TextSecondary;
            colConfigName.DefaultCellStyle.ForeColor = AppTheme.TextSecondary;
            colCheckDetail.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvChecks.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            txtAuditDetail.BackColor = AppTheme.Surface;
            txtAuditDetail.Font = AppTheme.MonospaceFont;

            lblPolicyNote.Text =
                "The policy is stored in the application database and applies to every user of the tool. Production databases are recognised by "
                + "the production name patterns in App.config and by the production flag of the connection profile.\r\n\r\n"
                + "Downloaded scripts are never executed automatically: every execution needs an explicit review and confirmation, typed database "
                + "names on production, and a verified backup when the policy requires one. Destructive test scripts are never run against "
                + "production databases, whatever the policy says.";
            lblRolesNote.Text =
                "Roles: Viewer (reports and exports), Developer (connections, repositories, scripts, tests and backups), DBA (restores, production "
                + "operations and the audit log), Administrator (policy and roles). The highest role of the account and its groups applies; users "
                + "without an assignment get the default role. Changes need the [DbToolAdministrator] role in the application database.";
            lblConfigNote.Text =
                "These values come from the application's configuration file. Change them in App.config (DatabaseBackupRestoreTool.exe.config) and "
                + "restart the tool. Encrypt the connection strings with \"DatabaseBackupRestoreTool.exe /protect-config\". Passwords and tokens "
                + "are never shown here.";

            toolTip.SetToolTip(btnRefresh, "Read your role and the security policy from the application database again");
            toolTip.SetToolTip(cboDefaultRole, "Role of Windows users that have no assignment of their own or through a group");
            toolTip.SetToolTip(chkAllowProductionExecution, "When cleared, scripts are never executed against a production database");
            toolTip.SetToolTip(chkRequireBackup, "When ticked, script execution on production always takes a verified backup first");
            toolTip.SetToolTip(chkAllowRestoreOverProduction, "When cleared, a restore can never replace an existing production database");
            toolTip.SetToolTip(chkAllowProductionTesting, "When cleared, no tests run against production databases (destructive tests never do)");
            toolTip.SetToolTip(nudRetention, "Audit entries older than this can be purged");
            toolTip.SetToolTip(btnPurgeAudit, "Remove audit entries older than the retention period (the purge itself is audited)");
            toolTip.SetToolTip(txtPrincipal, "DOMAIN\\user or DOMAIN\\group, exactly as Windows reports it (no wildcards)");
            toolTip.SetToolTip(btnNewRole, "Clear the editor to assign a role to another account or group");
            toolTip.SetToolTip(btnSaveRole, "Create the assignment, or change the role of the selected one");
            toolTip.SetToolTip(btnRemoveRole, "Remove the selected assignment (the last Administrator cannot be removed)");
            toolTip.SetToolTip(txtAuditText, "Part of the user, machine, action or details");
            toolTip.SetToolTip(btnRunChecks, "Check the configuration, the application database and the policy for security problems");
        }

        private void FillFixedLists()
        {
            _suppressEvents = true;
            foreach (ComboBox box in new[] { cboDefaultRole, cboRole })
            {
                box.Items.Clear();
                foreach (AppRole role in new[] { AppRole.Viewer, AppRole.Developer, AppRole.Dba, AppRole.Administrator })
                {
                    box.Items.Add(new ComboItem<AppRole>(AppRoleNames.ToName(role), role));
                }
            }

            cboDefaultRole.SelectedIndex = 0;
            cboRole.SelectedIndex = 1;
            cboPrincipalType.Items.Clear();
            cboPrincipalType.Items.Add(new ComboItem<PrincipalType>("User", PrincipalType.User));
            cboPrincipalType.Items.Add(new ComboItem<PrincipalType>("Group", PrincipalType.Group));
            cboPrincipalType.SelectedIndex = 0;

            cboAuditCategory.Items.Clear();
            cboAuditCategory.Items.Add(new ComboItem<string>("All", null));
            foreach (string category in new[]
                     {
                         AuditCategories.Security, AuditCategories.Application, AuditCategories.Connection, AuditCategories.Repository,
                         AuditCategories.Scripts, AuditCategories.Execution, AuditCategories.Backup, AuditCategories.Restore,
                         AuditCategories.Testing, AuditCategories.Report, AuditCategories.DataImport, AuditCategories.DataExport, AuditCategories.Query, AuditCategories.DatabaseExplorer
                     })
            {
                cboAuditCategory.Items.Add(new ComboItem<string>(category, category));
            }

            cboAuditCategory.SelectedIndex = 0;
            cboAuditOutcome.Items.Clear();
            cboAuditOutcome.Items.Add(new ComboItem<string>("All", null));
            cboAuditOutcome.Items.Add(new ComboItem<string>(AuditOutcomes.Failure, AuditOutcomes.Failure));
            cboAuditOutcome.Items.Add(new ComboItem<string>(AuditOutcomes.Success, AuditOutcomes.Success));
            cboAuditOutcome.Items.Add(new ComboItem<string>(AuditOutcomes.Info, AuditOutcomes.Info));
            cboAuditOutcome.SelectedIndex = 0;
            cboAuditPeriod.Items.Clear();
            cboAuditPeriod.Items.Add(new ComboItem<int>("Last 24 hours", 1));
            cboAuditPeriod.Items.Add(new ComboItem<int>("Last 7 days", 7));
            cboAuditPeriod.Items.Add(new ComboItem<int>("Last 30 days", 30));
            cboAuditPeriod.Items.Add(new ComboItem<int>("Last 365 days", 365));
            cboAuditPeriod.Items.Add(new ComboItem<int>("Any time", 0));
            cboAuditPeriod.SelectedIndex = 1;
            nudRetention.Minimum = SecurityPolicy.MinAuditRetentionDays;
            nudRetention.Maximum = SecurityPolicy.MaxAuditRetentionDays;
            _suppressEvents = false;
        }

        // ------------------------------------------------------------------ loading

        private async void LoadPage(bool refreshAccess)
        {
            try
            {
                using (BeginOperation(refreshAccess ? "Checking your access..." : null))
                {
                    if (refreshAccess)
                    {
                        await _authorization.RefreshAsync(_operation.Token);
                        if (IsDisposed)
                        {
                            return;
                        }

                        ShowAccess();
                    }

                    if (!IsPolicyDirty())
                    {
                        await LoadPolicyAsync(_operation.Token);
                    }

                    _assignmentsLoaded = _auditLoaded = false;
                }

                if (IsDisposed)
                {
                    return;
                }

                LoadCurrentTab();
                if (refreshAccess)
                {
                    _status.SetStatus("Your access: " + _authorization.Current.RoleText + ".", BadgeKind.Info);
                }
            }
            catch (OperationCanceledException)
            {
                // Replaced by a newer operation or the page closed.
            }
            catch (Exception ex)
            {
                HandleUnexpected("Loading the settings", ex);
            }
        }

        private async Task LoadPolicyAsync(CancellationToken cancellationToken)
        {
            if (!_administration.IsAvailable)
            {
                _storedPolicy = null;
                ShowPolicy(_authorization.Policy);
                SetPolicyStatus("The application database is not configured: the default policy applies and cannot be changed.", BadgeKind.Warning);
                return;
            }

            OperationResult<SecurityPolicy> result = await _administration.GetPolicyAsync(cancellationToken);
            if (IsDisposed)
            {
                return;
            }

            if (result.Succeeded)
            {
                _storedPolicy = result.Value;
                ShowPolicy(result.Value);
                SetPolicyStatus(_authorization.Has(AppPermission.ManageSettings) ? null : "Only an Administrator can change the policy.", BadgeKind.Neutral);
            }
            else
            {
                _storedPolicy = null;
                ShowPolicy(_authorization.Policy);
                SetPolicyStatus(result.Message, BadgeKind.Danger);
            }
        }

        private void LoadCurrentTab()
        {
            if (_isBusy || IsDisposed)
            {
                return;
            }

            if (tabSettings.SelectedTab == tabRoles && !_assignmentsLoaded)
            {
                LoadAssignments(null);
            }
            else if (tabSettings.SelectedTab == tabAudit && !_auditLoaded)
            {
                SearchAudit(false);
            }
            else if (tabSettings.SelectedTab == tabChecks && !_checksRun)
            {
                RunChecks();
            }
        }

        private void TabSettings_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadCurrentTab();
            UpdateButtons();
        }

        private void Authorization_Changed(object sender, EventArgs e)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            try
            {
                BeginInvoke(new Action(() =>
                {
                    if (IsDisposed)
                    {
                        return;
                    }

                    ShowAccess();
                    if (_storedPolicy == null && !IsPolicyDirty())
                    {
                        ShowPolicy(_authorization.Policy);
                    }
                }));
            }
            catch (InvalidOperationException)
            {
                // The window is closing.
            }
        }

        // ------------------------------------------------------------------ your access

        private void ShowAccess()
        {
            UserAccess access = _authorization.Current;
            badgeRole.SetStatus(new StatusDisplay(access.RoleText, AccessKind(access)));
            lblBannerTitle.Text = "Your access: " + access.RoleText;
            lblBannerDetail.Text = access.Describe();

            var summary = new StringBuilder();
            summary.Append("Signed in as ").Append(_currentUser.UserName).Append(" on ").Append(_currentUser.MachineName).Append(". ");
            summary.Append(access.Describe());
            if (access.Source != AccessSource.Pending && access.Source != AccessSource.Offline)
            {
                summary.Append(access.IsVerifiedIdentity
                    ? " SQL Server verified the Windows identity and groups."
                    : " The application database uses SQL Server authentication, so the Windows identity reported by this computer is used.");
            }

            if (access.ResolvedUtc != default(DateTime))
            {
                summary.Append(" Checked at ").Append(access.ResolvedUtc.ToLocalTime().ToString("HH:mm:ss", CultureInfo.CurrentCulture)).Append('.');
            }

            lblAccessSummary.Text = summary.ToString();

            dgvPermissions.Rows.Clear();
            foreach (AppPermission permission in RolePermissions.All)
            {
                string operation = RolePermissions.Describe(permission);
                operation = operation.Length > 0 ? char.ToUpper(operation[0], CultureInfo.CurrentCulture) + operation.Substring(1) : operation;
                int index = dgvPermissions.Rows.Add(operation, AppRoleNames.ToName(RolePermissions.MinimumRole(permission)) + " or higher", access.Has(permission) ? "Allowed" : "No");
                dgvPermissions.Rows[index].Tag = access.Has(permission);
            }

            UpdateButtons();
        }

        private static BadgeKind AccessKind(UserAccess access)
        {
            switch (access.Source)
            {
                case AccessSource.Pending:
                    return BadgeKind.Neutral;
                case AccessSource.Offline:
                case AccessSource.RolesNotConfigured:
                    return BadgeKind.Warning;
                default:
                    return access.EffectiveRole >= AppRole.Dba ? BadgeKind.Accent : BadgeKind.Info;
            }
        }

        private void DgvPermissions_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != colAllowed.Index)
            {
                return;
            }

            bool allowed = dgvPermissions.Rows[e.RowIndex].Tag is bool && (bool)dgvPermissions.Rows[e.RowIndex].Tag;
            e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = allowed ? AppTheme.Success : AppTheme.TextMuted;
        }

        private void BtnRefresh_Click(object sender, EventArgs e)
        {
            if (IsPolicyDirty() && !_dialogs.Confirm("Unsaved security policy", "Discard the unsaved changes of the security policy?"))
            {
                return;
            }

            _storedPolicy = null;
            ShowPolicy(_authorization.Policy);
            _checksRun = false;
            LoadPage(refreshAccess: true);
        }

        // ------------------------------------------------------------------ policy

        private void ShowPolicy(SecurityPolicy policy)
        {
            policy = policy ?? SecurityPolicy.Defaults;
            _suppressEvents = true;
            SelectRole(cboDefaultRole, policy.DefaultRole);
            chkAllowProductionExecution.Checked = policy.AllowProductionScriptExecution;
            chkRequireBackup.Checked = policy.RequireBackupBeforeProductionExecution;
            chkAllowRestoreOverProduction.Checked = policy.AllowRestoreOverProduction;
            chkAllowProductionTesting.Checked = policy.AllowProductionTesting;
            nudRetention.Value = Math.Max(nudRetention.Minimum, Math.Min(nudRetention.Maximum, policy.AuditRetentionDays));
            _suppressEvents = false;
            UpdateButtons();
        }

        private SecurityPolicy ReadPolicy()
        {
            var item = cboDefaultRole.SelectedItem as ComboItem<AppRole>;
            return new SecurityPolicy
            {
                DefaultRole = item != null ? item.Value : AppRole.Viewer,
                AllowProductionScriptExecution = chkAllowProductionExecution.Checked,
                RequireBackupBeforeProductionExecution = chkRequireBackup.Checked,
                AllowRestoreOverProduction = chkAllowRestoreOverProduction.Checked,
                AllowProductionTesting = chkAllowProductionTesting.Checked,
                AuditRetentionDays = (int)nudRetention.Value
            };
        }

        private bool IsPolicyDirty()
        {
            if (_storedPolicy == null)
            {
                return false;
            }

            IReadOnlyList<KeyValuePair<string, string>> stored = _storedPolicy.ToSettings();
            IReadOnlyList<KeyValuePair<string, string>> edited = ReadPolicy().ToSettings();
            return !stored.SequenceEqual(edited);
        }

        private void Policy_Changed(object sender, EventArgs e)
        {
            if (_suppressEvents)
            {
                return;
            }

            if (IsPolicyDirty())
            {
                SetPolicyStatus("Unsaved changes.", BadgeKind.Warning);
            }
            else
            {
                SetPolicyStatus(null, BadgeKind.Neutral);
            }

            UpdateButtons();
        }

        private void BtnUndoPolicy_Click(object sender, EventArgs e)
        {
            ShowPolicy(_storedPolicy ?? _authorization.Policy);
            SetPolicyStatus(null, BadgeKind.Neutral);
        }

        private async void BtnSavePolicy_Click(object sender, EventArgs e)
        {
            SecurityPolicy policy = ReadPolicy();
            var changes = new List<string>();
            if (_storedPolicy != null)
            {
                if (policy.DefaultRole != _storedPolicy.DefaultRole)
                {
                    changes.Add("Default role: " + AppRoleNames.ToName(_storedPolicy.DefaultRole) + " → " + AppRoleNames.ToName(policy.DefaultRole));
                }

                AddChange(changes, "Script execution and data imports on production", _storedPolicy.AllowProductionScriptExecution, policy.AllowProductionScriptExecution, "allowed", "not allowed");
                AddChange(changes, "Backup before production execution", _storedPolicy.RequireBackupBeforeProductionExecution, policy.RequireBackupBeforeProductionExecution, "required", "not required");
                AddChange(changes, "Restore over a production database", _storedPolicy.AllowRestoreOverProduction, policy.AllowRestoreOverProduction, "allowed", "not allowed");
                AddChange(changes, "Tests on production", _storedPolicy.AllowProductionTesting, policy.AllowProductionTesting, "allowed", "not allowed");
                if (policy.AuditRetentionDays != _storedPolicy.AuditRetentionDays)
                {
                    changes.Add("Audit retention: " + _storedPolicy.AuditRetentionDays + " → " + policy.AuditRetentionDays + " days");
                }
            }

            bool weakens = _storedPolicy != null
                           && ((policy.AllowProductionScriptExecution && !_storedPolicy.AllowProductionScriptExecution)
                               || (!policy.RequireBackupBeforeProductionExecution && _storedPolicy.RequireBackupBeforeProductionExecution)
                               || (policy.AllowRestoreOverProduction && !_storedPolicy.AllowRestoreOverProduction)
                               || (policy.AllowProductionTesting && !_storedPolicy.AllowProductionTesting)
                               || policy.DefaultRole > _storedPolicy.DefaultRole);
            string message = "Save the security policy for every user of the tool?\r\n\r\n" + string.Join("\r\n", changes.Select(c => "•  " + c));
            if (weakens)
            {
                message += "\r\n\r\nThese changes reduce the protection of production databases or widen the default access.";
            }

            if (!_dialogs.Confirm("Save security policy", message))
            {
                return;
            }

            try
            {
                OperationResult result;
                using (BeginOperation("Saving the security policy..."))
                {
                    result = await _administration.SavePolicyAsync(policy, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    SetPolicyStatus(result.Message, BadgeKind.Danger);
                    _status.SetStatus("The security policy was not saved.", BadgeKind.Danger);
                    _dialogs.ShowError("Save security policy", "The security policy was not saved.", result.Message);
                    return;
                }

                _storedPolicy = policy.Clone();
                SetPolicyStatus("Saved. The policy applies to every user from their next action.", BadgeKind.Success);
                _status.SetStatus("Security policy saved.", BadgeKind.Success);
                ShowAccess();
                UpdateButtons();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Saving the security policy", ex);
            }
        }

        private static void AddChange(List<string> changes, string name, bool before, bool after, string yes, string no)
        {
            if (before != after)
            {
                changes.Add(name + ": " + (before ? yes : no) + " → " + (after ? yes : no));
            }
        }

        private async void BtnPurgeAudit_Click(object sender, EventArgs e)
        {
            int days = (_storedPolicy ?? _authorization.Policy).AuditRetentionDays;
            if (!_dialogs.Confirm(
                    "Purge audit log",
                    "Permanently remove the audit entries older than " + days.ToString(CultureInfo.CurrentCulture) + " days ("
                    + DateTime.Now.AddDays(-days).ToString("d", CultureInfo.CurrentCulture) + ")?\r\n\r\nThe purge itself is recorded in the audit log. This cannot be undone."))
            {
                return;
            }

            try
            {
                OperationResult<int> result;
                using (BeginOperation("Purging the audit log..."))
                {
                    result = await _administration.PurgeAuditAsync(_operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    SetPolicyStatus(result.Message, BadgeKind.Danger);
                    _dialogs.ShowError("Purge audit log", "The audit log was not purged.", result.Message);
                    return;
                }

                string done = result.Value.ToString("N0", CultureInfo.CurrentCulture) + " audit entries older than " + days + " days were removed.";
                SetPolicyStatus(done, BadgeKind.Success);
                _status.SetStatus(done, BadgeKind.Success);
                _auditLoaded = false;
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Purging the audit log", ex);
            }
        }

        private void SetPolicyStatus(string text, BadgeKind kind)
        {
            lblPolicyStatus.Text = text ?? string.Empty;
            lblPolicyStatus.ForeColor = kind == BadgeKind.Neutral ? AppTheme.TextSecondary : AppTheme.GetBadgeForeColor(kind);
        }

        // ------------------------------------------------------------------ roles

        private async void LoadAssignments(int? selectId)
        {
            if (!_authorization.Has(AppPermission.ViewAuditLog) && !_authorization.Has(AppPermission.ManageRoles))
            {
                _assignments = new RoleAssignment[0];
                dgvRoles.Rows.Clear();
                SetRoleStatus("Role assignments are shown to DBAs and Administrators.", BadgeKind.Neutral);
                _assignmentsLoaded = true;
                UpdateButtons();
                return;
            }

            try
            {
                OperationResult<IReadOnlyList<RoleAssignment>> result;
                using (BeginOperation(null))
                {
                    result = await _administration.ListAssignmentsAsync(_operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                _assignmentsLoaded = true;
                if (!result.Succeeded)
                {
                    _assignments = new RoleAssignment[0];
                    dgvRoles.Rows.Clear();
                    SetRoleStatus(result.Message, BadgeKind.Danger);
                    UpdateButtons();
                    return;
                }

                _assignments = result.Value;
                _suppressEvents = true;
                dgvRoles.Rows.Clear();
                foreach (RoleAssignment assignment in _assignments)
                {
                    int index = dgvRoles.Rows.Add(
                        assignment.PrincipalName,
                        assignment.PrincipalType.ToString(),
                        AppRoleNames.ToName(assignment.Role),
                        assignment.Notes,
                        assignment.GrantedBy,
                        assignment.GrantedUtc == default(DateTime) ? string.Empty : assignment.GrantedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.CurrentCulture));
                    dgvRoles.Rows[index].Tag = assignment;
                }

                dgvRoles.ClearSelection();
                _suppressEvents = false;
                DataGridViewRow selected = selectId.HasValue
                    ? dgvRoles.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => ((RoleAssignment)r.Tag).AppUserRoleId == selectId.Value)
                    : null;
                if (selected != null)
                {
                    selected.Selected = true;
                    dgvRoles.CurrentCell = selected.Cells[0];
                }
                else
                {
                    ClearRoleEditor();
                }

                int administrators = _assignments.Count(a => a.Role == AppRole.Administrator);
                SetRoleStatus(
                    _assignments.Count == 0
                        ? "No roles are assigned yet: every user has full access until an Administrator is assigned."
                        : _assignments.Count + " assignment(s), " + administrators + " Administrator(s).",
                    administrators == 0 ? BadgeKind.Warning : BadgeKind.Neutral);
                UpdateButtons();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                _suppressEvents = false;
                HandleUnexpected("Reading the role assignments", ex);
            }
        }

        private RoleAssignment SelectedAssignment()
        {
            DataGridViewRow row = dgvRoles.SelectedRows.Count > 0 ? dgvRoles.SelectedRows[0] : dgvRoles.CurrentRow;
            return row != null && row.Selected ? row.Tag as RoleAssignment : null;
        }

        private void DgvRoles_SelectionChanged(object sender, EventArgs e)
        {
            if (_suppressEvents)
            {
                return;
            }

            RoleAssignment assignment = SelectedAssignment();
            if (assignment == null)
            {
                UpdateButtons();
                return;
            }

            _suppressEvents = true;
            txtPrincipal.Text = assignment.PrincipalName;
            cboPrincipalType.SelectedIndex = assignment.PrincipalType == PrincipalType.Group ? 1 : 0;
            SelectRole(cboRole, assignment.Role);
            txtNotes.Text = assignment.Notes ?? string.Empty;
            _suppressEvents = false;
            UpdateButtons();
        }

        private void RoleEditor_Changed(object sender, EventArgs e)
        {
            if (!_suppressEvents)
            {
                UpdateButtons();
            }
        }

        private void BtnNewRole_Click(object sender, EventArgs e)
        {
            _suppressEvents = true;
            dgvRoles.ClearSelection();
            _suppressEvents = false;
            ClearRoleEditor();
            txtPrincipal.Focus();
        }

        private void ClearRoleEditor()
        {
            _suppressEvents = true;
            txtPrincipal.Text = string.Empty;
            txtNotes.Text = string.Empty;
            cboPrincipalType.SelectedIndex = 0;
            SelectRole(cboRole, AppRole.Developer);
            _suppressEvents = false;
            UpdateButtons();
        }

        private RoleAssignment ReadAssignment()
        {
            RoleAssignment selected = SelectedAssignment();
            var type = cboPrincipalType.SelectedItem as ComboItem<PrincipalType>;
            var role = cboRole.SelectedItem as ComboItem<AppRole>;
            string principal = (txtPrincipal.Text ?? string.Empty).Trim();
            bool sameAccount = selected != null && string.Equals(selected.PrincipalName, principal, StringComparison.OrdinalIgnoreCase);
            return new RoleAssignment
            {
                AppUserRoleId = sameAccount ? selected.AppUserRoleId : 0,
                PrincipalName = principal,
                PrincipalType = type != null ? type.Value : PrincipalType.User,
                Role = role != null ? role.Value : AppRole.Viewer,
                Notes = string.IsNullOrWhiteSpace(txtNotes.Text) ? null : txtNotes.Text.Trim()
            };
        }

        private async void BtnSaveRole_Click(object sender, EventArgs e)
        {
            RoleAssignment assignment = ReadAssignment();
            ValidationResult validation = _administration.ValidateAssignment(assignment);
            if (!validation.IsValid)
            {
                SetRoleStatus(validation.Errors.First(), BadgeKind.Danger);
                _dialogs.ShowWarning("Assign role", string.Join("\r\n", validation.Errors));
                txtPrincipal.Focus();
                return;
            }

            RoleAssignment existing = assignment.AppUserRoleId != 0
                ? _assignments.FirstOrDefault(a => a.AppUserRoleId == assignment.AppUserRoleId)
                : _assignments.FirstOrDefault(a => string.Equals(a.PrincipalName, assignment.PrincipalName, StringComparison.OrdinalIgnoreCase));
            string question = existing != null
                ? "Change the role of " + assignment.PrincipalName + " from " + AppRoleNames.ToName(existing.Role) + " to " + AppRoleNames.ToName(assignment.Role) + "?"
                : "Assign the " + AppRoleNames.ToName(assignment.Role) + " role to the " + assignment.PrincipalType.ToString().ToLowerInvariant() + " " + assignment.PrincipalName + "?";
            if (validation.Warnings.Count > 0)
            {
                question += "\r\n\r\n" + string.Join("\r\n", validation.Warnings);
            }

            if (existing != null && existing.Role == AppRole.Administrator && assignment.Role != AppRole.Administrator
                && string.Equals(existing.PrincipalName, _currentUser.UserName, StringComparison.OrdinalIgnoreCase))
            {
                question += "\r\n\r\nThis removes your own Administrator role.";
            }

            if (!_dialogs.Confirm("Assign role", question))
            {
                return;
            }

            if (existing != null)
            {
                assignment.AppUserRoleId = existing.AppUserRoleId;
            }

            try
            {
                OperationResult<int> result;
                using (BeginOperation("Saving the role assignment..."))
                {
                    result = await _administration.SaveAssignmentAsync(assignment, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    SetRoleStatus(result.Message, BadgeKind.Danger);
                    _dialogs.ShowError("Assign role", "The role was not assigned.", result.Message);
                    return;
                }

                _status.SetStatus(AppRoleNames.ToName(assignment.Role) + " role assigned to " + assignment.PrincipalName + ".", BadgeKind.Success);
                LoadAssignments(result.Value);
                RefreshAccessQuietly();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Assigning the role", ex);
            }
        }

        private async void BtnRemoveRole_Click(object sender, EventArgs e)
        {
            RoleAssignment assignment = SelectedAssignment();
            if (assignment == null)
            {
                return;
            }

            string question = "Remove the " + AppRoleNames.ToName(assignment.Role) + " role of " + assignment.PrincipalName + "?\r\n\r\n"
                              + "The account then gets the role of its groups, or the default role (" + AppRoleNames.ToName((_storedPolicy ?? _authorization.Policy).DefaultRole) + ").";
            if (string.Equals(assignment.PrincipalName, _currentUser.UserName, StringComparison.OrdinalIgnoreCase))
            {
                question += "\r\n\r\nThis is your own account.";
            }

            if (!_dialogs.Confirm("Remove role", question))
            {
                return;
            }

            try
            {
                OperationResult result;
                using (BeginOperation("Removing the role assignment..."))
                {
                    result = await _administration.DeleteAssignmentAsync(assignment, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    SetRoleStatus(result.Message, BadgeKind.Danger);
                    _dialogs.ShowError("Remove role", "The role assignment was not removed.", result.Message);
                    return;
                }

                _status.SetStatus("Role of " + assignment.PrincipalName + " removed.", BadgeKind.Success);
                LoadAssignments(null);
                RefreshAccessQuietly();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Removing the role", ex);
            }
        }

        /// <summary>The user's own role may have changed with an assignment.</summary>
        private async void RefreshAccessQuietly()
        {
            try
            {
                await _authorization.RefreshAsync(CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "The access could not be refreshed after a role change");
            }
        }

        private void SetRoleStatus(string text, BadgeKind kind)
        {
            lblRoleStatus.Text = text ?? string.Empty;
            lblRoleStatus.ForeColor = kind == BadgeKind.Neutral ? AppTheme.TextSecondary : AppTheme.GetBadgeForeColor(kind);
        }

        // ------------------------------------------------------------------ audit log

        private void BtnAuditSearch_Click(object sender, EventArgs e)
        {
            SearchAudit(true);
        }

        private void TxtAuditText_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                SearchAudit(true);
            }
        }

        private async void SearchAudit(bool announce)
        {
            if (!_authorization.Has(AppPermission.ViewAuditLog))
            {
                _auditEntries = new AuditEntry[0];
                dgvAudit.Rows.Clear();
                txtAuditDetail.Text = string.Empty;
                lblAuditCount.Text = "The audit log is shown to DBAs and Administrators.";
                _auditLoaded = true;
                UpdateButtons();
                return;
            }

            var period = cboAuditPeriod.SelectedItem as ComboItem<int>;
            var query = new AuditQuery
            {
                Category = (cboAuditCategory.SelectedItem as ComboItem<string>)?.Value,
                Outcome = (cboAuditOutcome.SelectedItem as ComboItem<string>)?.Value,
                FromUtc = period != null && period.Value > 0 ? DateTime.UtcNow.AddDays(-period.Value) : (DateTime?)null,
                Text = string.IsNullOrWhiteSpace(txtAuditText.Text) ? null : txtAuditText.Text.Trim(),
                Top = 1000
            };

            try
            {
                OperationResult<IReadOnlyList<AuditEntry>> result;
                using (BeginOperation(announce ? "Searching the audit log..." : null))
                {
                    result = await _administration.SearchAuditAsync(query, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                _auditLoaded = true;
                if (!result.Succeeded)
                {
                    _auditEntries = new AuditEntry[0];
                    dgvAudit.Rows.Clear();
                    lblAuditCount.Text = result.Message;
                    lblAuditCount.ForeColor = AppTheme.Danger;
                    UpdateButtons();
                    return;
                }

                _auditEntries = result.Value;
                dgvAudit.Rows.Clear();
                foreach (AuditEntry entry in _auditEntries)
                {
                    int index = dgvAudit.Rows.Add(
                        entry.EventTimeUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.CurrentCulture),
                        entry.UserName,
                        entry.MachineName,
                        entry.Category,
                        entry.Action,
                        entry.Outcome,
                        FirstLine(entry.Details));
                    dgvAudit.Rows[index].Tag = entry;
                }

                lblAuditCount.ForeColor = AppTheme.TextSecondary;
                lblAuditCount.Text = _auditEntries.Count >= query.Top
                    ? "Newest " + query.Top.ToString("N0", CultureInfo.CurrentCulture) + " entries - narrow the search to see older ones."
                    : _auditEntries.Count.ToString("N0", CultureInfo.CurrentCulture) + " entr" + (_auditEntries.Count == 1 ? "y" : "ies");
                txtAuditDetail.Text = string.Empty;
                if (dgvAudit.Rows.Count > 0)
                {
                    dgvAudit.CurrentCell = dgvAudit.Rows[0].Cells[0];
                    dgvAudit.Rows[0].Selected = true;
                }

                DgvAudit_SelectionChanged(dgvAudit, EventArgs.Empty);

                if (announce)
                {
                    _status.SetStatus("Audit log: " + lblAuditCount.Text + ".", BadgeKind.Info);
                }

                UpdateButtons();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Searching the audit log", ex);
            }
        }

        private void DgvAudit_SelectionChanged(object sender, EventArgs e)
        {
            AuditEntry entry = dgvAudit.SelectedRows.Count > 0 ? dgvAudit.SelectedRows[0].Tag as AuditEntry : null;
            if (entry == null)
            {
                txtAuditDetail.Text = string.Empty;
                return;
            }

            var text = new StringBuilder();
            text.Append(entry.EventTimeUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.CurrentCulture))
                .Append("   ").Append(entry.Category).Append(" / ").Append(entry.Action).Append("   ").Append(entry.Outcome).Append("\r\n");
            text.Append(entry.UserName).Append(" on ").Append(entry.MachineName);
            if (entry.CorrelationId != Guid.Empty)
            {
                text.Append("   correlation ").Append(entry.CorrelationId.ToString("D"));
            }

            text.Append("\r\n\r\n").Append((entry.Details ?? string.Empty).Replace("\r\n", "\n").Replace("\n", "\r\n"));
            txtAuditDetail.Text = text.ToString();
        }

        private void DgvAudit_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != colAuditOutcome.Index)
            {
                return;
            }

            string outcome = e.Value as string;
            if (string.Equals(outcome, AuditOutcomes.Failure, StringComparison.OrdinalIgnoreCase))
            {
                e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = AppTheme.Danger;
            }
            else if (string.Equals(outcome, AuditOutcomes.Success, StringComparison.OrdinalIgnoreCase))
            {
                e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = AppTheme.Success;
            }
            else
            {
                e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = AppTheme.Info;
            }
        }

        private static string FirstLine(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            int end = text.IndexOfAny(new[] { '\r', '\n' });
            string line = end >= 0 ? text.Substring(0, end) : text;
            return line.Length > 300 ? line.Substring(0, 300) + "..." : line;
        }

        // ------------------------------------------------------------------ security check

        private void BtnRunChecks_Click(object sender, EventArgs e)
        {
            RunChecks();
        }

        private async void RunChecks()
        {
            try
            {
                IReadOnlyList<SecurityCheckResult> results;
                using (BeginOperation("Running the security check..."))
                {
                    results = await _administration.RunSecurityChecksAsync(_operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                _checksRun = true;
                dgvChecks.Rows.Clear();
                foreach (SecurityCheckResult result in results)
                {
                    int index = dgvChecks.Rows.Add(CheckText(result.Status), result.Title, result.Detail);
                    dgvChecks.Rows[index].Tag = result.Status;
                }

                int fails = results.Count(r => r.Status == SecurityCheckStatus.Fail);
                int warnings = results.Count(r => r.Status == SecurityCheckStatus.Warning);
                int passed = results.Count(r => r.Status == SecurityCheckStatus.Pass);
                lblChecksSummary.Text = passed + " passed, " + warnings + " warning(s), " + fails + " problem(s). Checked at "
                                        + DateTime.Now.ToString("HH:mm:ss", CultureInfo.CurrentCulture) + ".";
                lblChecksSummary.ForeColor = fails > 0 ? AppTheme.Danger : warnings > 0 ? AppTheme.Warning : AppTheme.Success;
                _status.SetStatus(
                    "Security check: " + lblChecksSummary.Text,
                    fails > 0 ? BadgeKind.Danger : warnings > 0 ? BadgeKind.Warning : BadgeKind.Success);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("The security check", ex);
            }
        }

        private static string CheckText(SecurityCheckStatus status)
        {
            switch (status)
            {
                case SecurityCheckStatus.Pass:
                    return "Pass";
                case SecurityCheckStatus.Information:
                    return "Info";
                case SecurityCheckStatus.Warning:
                    return "Warning";
                default:
                    return "Problem";
            }
        }

        private void DgvChecks_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != colCheckStatus.Index || !(dgvChecks.Rows[e.RowIndex].Tag is SecurityCheckStatus))
            {
                return;
            }

            switch ((SecurityCheckStatus)dgvChecks.Rows[e.RowIndex].Tag)
            {
                case SecurityCheckStatus.Pass:
                    e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = AppTheme.Success;
                    break;
                case SecurityCheckStatus.Information:
                    e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = AppTheme.Info;
                    break;
                case SecurityCheckStatus.Warning:
                    e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = AppTheme.Warning;
                    break;
                default:
                    e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = AppTheme.Danger;
                    break;
            }
        }

        // ------------------------------------------------------------------ configuration

        private void ShowConfiguration()
        {
            ConfigurationSummary summary = _administration.GetConfigurationSummary();
            dgvConfig.Rows.Clear();
            foreach (KeyValuePair<string, string> item in summary.Items)
            {
                dgvConfig.Rows.Add(item.Key, item.Value);
            }

            if (!string.IsNullOrEmpty(summary.ConfigurationFile))
            {
                dgvConfig.Rows.Add("Configuration file", summary.ConfigurationFile);
            }

            btnOpenConfigFolder.Tag = string.IsNullOrEmpty(summary.ConfigurationFile) ? null : Path.GetDirectoryName(summary.ConfigurationFile);
        }

        private void BtnOpenDataFolder_Click(object sender, EventArgs e)
        {
            OpenFolder(_settings.DataRootFolder);
        }

        private void BtnOpenLogsFolder_Click(object sender, EventArgs e)
        {
            OpenFolder(_settings.LogsFolder);
        }

        private void BtnOpenConfigFolder_Click(object sender, EventArgs e)
        {
            OpenFolder(btnOpenConfigFolder.Tag as string ?? AppDomain.CurrentDomain.BaseDirectory);
        }

        private void OpenFolder(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
            {
                _dialogs.ShowWarning("Open folder", "The folder does not exist:\r\n" + (folder ?? "(not configured)"));
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo { FileName = folder, UseShellExecute = true });
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "The folder {Folder} could not be opened", folder);
                _dialogs.ShowError("Open folder", "The folder could not be opened.", ex.Message);
            }
        }

        // ------------------------------------------------------------------ state

        private static void SelectRole(ComboBox box, AppRole role)
        {
            for (int i = 0; i < box.Items.Count; i++)
            {
                var item = box.Items[i] as ComboItem<AppRole>;
                if (item != null && item.Value == role)
                {
                    box.SelectedIndex = i;
                    return;
                }
            }
        }

        private void UpdateButtons()
        {
            bool available = _administration.IsAvailable;
            bool admin = available && _authorization.Has(AppPermission.ManageSettings);
            bool manageRoles = available && _authorization.Has(AppPermission.ManageRoles);
            bool dirty = IsPolicyDirty();

            btnRefresh.Enabled = !_isBusy;
            foreach (Control control in new Control[] { cboDefaultRole, chkAllowProductionExecution, chkRequireBackup, chkAllowRestoreOverProduction, chkAllowProductionTesting, nudRetention })
            {
                control.Enabled = admin && _storedPolicy != null && !_isBusy;
            }

            btnSavePolicy.Enabled = admin && dirty && !_isBusy;
            btnUndoPolicy.Enabled = dirty && !_isBusy;
            btnPurgeAudit.Enabled = admin && !dirty && !_isBusy;

            RoleAssignment selected = SelectedAssignment();
            txtPrincipal.Enabled = cboPrincipalType.Enabled = cboRole.Enabled = txtNotes.Enabled = manageRoles && !_isBusy;
            btnNewRole.Enabled = manageRoles && !_isBusy;
            btnSaveRole.Enabled = manageRoles && !_isBusy && !string.IsNullOrWhiteSpace(txtPrincipal.Text);
            btnRemoveRole.Enabled = manageRoles && !_isBusy && selected != null;
            btnSaveRole.Text = selected != null && string.Equals(selected.PrincipalName, (txtPrincipal.Text ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase)
                ? "&Change Role"
                : "&Assign Role";

            bool audit = available && _authorization.Has(AppPermission.ViewAuditLog);
            foreach (Control control in new Control[] { cboAuditCategory, cboAuditOutcome, cboAuditPeriod, txtAuditText })
            {
                control.Enabled = audit;
            }

            btnAuditSearch.Enabled = audit && !_isBusy;
            btnRunChecks.Enabled = !_isBusy;

            string settingsDenial = !available ? "The application database is not configured." : _authorization.DescribeDenial(AppPermission.ManageSettings);
            toolTip.SetToolTip(btnSavePolicy, settingsDenial ?? "Save the policy for every user of the tool");
            string rolesDenial = !available ? "The application database is not configured." : _authorization.DescribeDenial(AppPermission.ManageRoles);
            if (rolesDenial != null)
            {
                toolTip.SetToolTip(btnSaveRole, rolesDenial);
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
            private SettingsForm _owner;

            public OperationScope(SettingsForm owner)
            {
                _owner = owner;
            }

            public void Dispose()
            {
                SettingsForm owner = _owner;
                _owner = null;
                if (owner != null)
                {
                    owner.EndOperation();
                }
            }
        }
    }
}
