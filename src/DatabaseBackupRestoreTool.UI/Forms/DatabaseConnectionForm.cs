using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Validators;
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
    /// Database connection module (workflow steps 1-3): enter connection details, Test Connection
    /// (nothing is saved), Make Connection (establish and save a profile), switch between saved profiles.
    /// Make Connection is only enabled after a successful test of exactly the values on screen.
    /// </summary>
    public partial class DatabaseConnectionForm : Form, IModulePage
    {
        private readonly IConnectionService _connection;
        private readonly IActiveConnectionContext _activeConnection;
        private readonly IDialogService _dialogs;
        private readonly IStatusService _status;
        private readonly ICurrentUserService _currentUser;
        private readonly AppSettings _settings;
        private readonly IAppLogger _logger;

        private ConnectionProfile _loadedProfile;
        private string _testedFingerprint;
        private bool _passwordChangedSinceTest;
        private bool _isDirty;
        private bool _isBusy;
        private bool _suppressEvents;
        private bool _profilesLoaded;
        private string _lastSqlUserName = string.Empty;
        private CancellationTokenSource _operation;
        private readonly HashSet<Control> _fieldsWithErrors = new HashSet<Control>();

        private readonly RoleGate _gate;

        public DatabaseConnectionForm(
            IConnectionService connection,
            IActiveConnectionContext activeConnection,
            IDialogService dialogs,
            IStatusService status,
            ICurrentUserService currentUser,
            AppSettings settings,
            IAppLogger logger,
            IAuthorizationService authorization)
        {
            _connection = connection;
            _activeConnection = activeConnection;
            _dialogs = dialogs;
            _status = status;
            _currentUser = currentUser;
            _settings = settings;
            _logger = logger.ForContext<DatabaseConnectionForm>();

            _gate = new RoleGate(authorization, this, UpdateButtons);
            InitializeComponent();
            _gate.ToolTip = toolTip;
            Disposed += (sender, e) => _gate.Dispose();
            ApplyTheme();
            InitializeChoices();
            ResetForm();

            _activeConnection.Changed += ActiveConnection_Changed;
            Disposed += DatabaseConnectionForm_Disposed;
        }

        // ------------------------------------------------------------------ IModulePage

        public void OnNavigatedTo()
        {
            UpdateActiveBanner();
            UpdateButtons();
            if (!_profilesLoaded)
            {
                LoadProfilesSafe(null);
            }
        }

        public bool CanNavigateAway()
        {
            if (!_isBusy)
            {
                return true;
            }

            if (_dialogs.Confirm("Database Connections", "A connection test is still running. Cancel it and leave this page?"))
            {
                CancelOperation();
                return true;
            }

            return false;
        }

        // ------------------------------------------------------------------ setup

        private void DatabaseConnectionForm_Load(object sender, EventArgs e)
        {
            NativeMethods.SetCueBanner(txtProfileName, "e.g. Recruitment - Test");
            NativeMethods.SetCueBanner(txtServer, "e.g. SQL01, sql01.contoso.com or 10.0.0.5");
            NativeMethods.SetCueBanner(txtInstance, "default instance");
            UpdatePasswordCue();
            UpdateActiveBanner();
        }

        private void ApplyTheme()
        {
            AutoScrollMinSize = new Size(UiScale.Px(1020), UiScale.Px(660));
            BackColor = AppTheme.ContentBackground;
            tlpRoot.BackColor = AppTheme.ContentBackground;
            foreach (Label title in new[] { lblProfilesTitle, lblDetailsTitle, lblResultTitle })
            {
                title.Font = AppTheme.HeadingFont;
                title.ForeColor = AppTheme.TextPrimary;
            }

            lblAdvanced.Font = AppTheme.SemiboldFont;
            lblAdvanced.ForeColor = AppTheme.TextSecondary;
            lblActiveText.ForeColor = AppTheme.TextSecondary;
            lblProfilesMessage.ForeColor = AppTheme.TextMuted;
            foreach (Control label in tlpFields.Controls.OfType<Label>().Where(l => l != lblAdvanced))
            {
                label.ForeColor = AppTheme.TextSecondary;
            }

            lblPort.ForeColor = AppTheme.TextSecondary;
            lstProfiles.ItemHeight = UiScale.Px(54);
            txtResultDetails.ForeColor = AppTheme.TextPrimary;

            ThemeHelper.StylePrimaryButton(btnMakeConnection);
            ThemeHelper.StyleSecondaryButton(btnTestConnection);
            ThemeHelper.StyleSecondaryButton(btnCancelTest);
            ThemeHelper.StyleSecondaryButton(btnDisconnect);
            ThemeHelper.StyleSecondaryButton(btnNewProfile);
            ThemeHelper.StyleSecondaryButton(btnConnectProfile);
            ThemeHelper.StyleSecondaryButton(btnDeleteProfile);
            ThemeHelper.StyleSecondaryButton(btnListDatabases);
            ThemeHelper.StyleSecondaryButton(btnCopyDetails);
            btnTestConnection.Font = AppTheme.SemiboldFont;

            toolTip.SetToolTip(btnTestConnection, "Check the connection without saving anything");
            toolTip.SetToolTip(btnMakeConnection, "Connect and save these settings as a profile (test the connection first)");
            toolTip.SetToolTip(btnListDatabases, "List the databases you can access on this server");
            toolTip.SetToolTip(btnConnectProfile, "Connect using the selected saved profile (or double-click it)");
            toolTip.SetToolTip(chkRememberPassword, "The password is encrypted with Windows DPAPI: only your Windows account on this computer can decrypt it.");
            toolTip.SetToolTip(chkTrustServerCertificate, "Skips certificate validation. Only for development servers with self-signed certificates.");
            toolTip.SetToolTip(cboEncrypt, "Optional: encrypt only if the server requires it\r\nMandatory: always encrypt (recommended)\r\nStrict: TDS 8.0, SQL Server 2022 or later");
            toolTip.SetToolTip(chkMultiSubnetFailover, "Faster failover when connecting to an Always On availability group listener that spans subnets.");
            toolTip.SetToolTip(txtPort, "Leave empty for the default instance port or when using an instance name");
        }

        private void InitializeChoices()
        {
            cboEnvironment.Items.AddRange(new object[]
            {
                new ComboItem<DatabaseEnvironment>("Development", DatabaseEnvironment.Development),
                new ComboItem<DatabaseEnvironment>("Test", DatabaseEnvironment.Test),
                new ComboItem<DatabaseEnvironment>("UAT", DatabaseEnvironment.UAT),
                new ComboItem<DatabaseEnvironment>("Production", DatabaseEnvironment.Production)
            });
            cboAuthentication.Items.AddRange(new object[]
            {
                new ComboItem<SqlAuthenticationType>(ConnectionSettings.FormatAuthentication(SqlAuthenticationType.Windows), SqlAuthenticationType.Windows),
                new ComboItem<SqlAuthenticationType>(ConnectionSettings.FormatAuthentication(SqlAuthenticationType.SqlServer), SqlAuthenticationType.SqlServer)
            });
            cboEncrypt.Items.AddRange(new object[]
            {
                new ComboItem<ConnectionEncryptMode>("Mandatory (recommended)", ConnectionEncryptMode.Mandatory),
                new ComboItem<ConnectionEncryptMode>("Strict (TDS 8.0, SQL Server 2022+)", ConnectionEncryptMode.Strict),
                new ComboItem<ConnectionEncryptMode>("Optional", ConnectionEncryptMode.Optional)
            });
            cboApplicationIntent.Items.AddRange(new object[]
            {
                new ComboItem<ConnectionApplicationIntent>("Read / write", ConnectionApplicationIntent.ReadWrite),
                new ComboItem<ConnectionApplicationIntent>("Read only", ConnectionApplicationIntent.ReadOnly)
            });
        }

        // ------------------------------------------------------------------ form <-> settings

        private ConnectionSettings GatherSettings()
        {
            int port;
            string portText = txtPort.Text.Trim();
            return new ConnectionSettings
            {
                ProfileName = txtProfileName.Text,
                Environment = SelectedValue<DatabaseEnvironment>(cboEnvironment),
                ServerName = txtServer.Text,
                InstanceName = txtInstance.Text,
                Port = portText.Length == 0 ? (int?)null : (int.TryParse(portText, NumberStyles.None, CultureInfo.InvariantCulture, out port) ? port : 0),
                DatabaseName = cboDatabase.Text,
                AuthenticationType = SelectedValue<SqlAuthenticationType>(cboAuthentication),
                UserName = SelectedValue<SqlAuthenticationType>(cboAuthentication) == SqlAuthenticationType.SqlServer ? txtUserName.Text : null,
                EncryptMode = SelectedValue<ConnectionEncryptMode>(cboEncrypt),
                TrustServerCertificate = chkTrustServerCertificate.Checked,
                ConnectTimeoutSeconds = (int)numConnectTimeout.Value,
                ApplicationIntent = SelectedValue<ConnectionApplicationIntent>(cboApplicationIntent),
                MultiSubnetFailover = chkMultiSubnetFailover.Checked
            };
        }

        private ConnectionRequest GatherRequest()
        {
            return new ConnectionRequest
            {
                Settings = GatherSettings(),
                Password = txtPassword.Text,
                ExistingProfile = _loadedProfile,
                RememberPassword = chkRememberPassword.Checked
            };
        }

        private void ApplySettings(ConnectionSettings s)
        {
            _suppressEvents = true;
            try
            {
                txtProfileName.Text = s.ProfileName ?? string.Empty;
                SelectValue(cboEnvironment, s.Environment);
                txtServer.Text = s.ServerName ?? string.Empty;
                txtInstance.Text = s.InstanceName ?? string.Empty;
                txtPort.Text = s.Port.HasValue ? s.Port.Value.ToString(CultureInfo.InvariantCulture) : string.Empty;
                cboDatabase.Items.Clear();
                cboDatabase.Text = s.DatabaseName ?? string.Empty;
                SelectValue(cboAuthentication, s.AuthenticationType);
                _lastSqlUserName = s.UserName ?? string.Empty;
                txtUserName.Text = s.AuthenticationType == SqlAuthenticationType.SqlServer ? _lastSqlUserName : _currentUser.UserName;
                txtPassword.Clear();
                SelectValue(cboEncrypt, s.EncryptMode);
                chkTrustServerCertificate.Checked = s.TrustServerCertificate;
                numConnectTimeout.Value = Math.Max(numConnectTimeout.Minimum, Math.Min(numConnectTimeout.Maximum, s.ConnectTimeoutSeconds));
                SelectValue(cboApplicationIntent, s.ApplicationIntent);
                chkMultiSubnetFailover.Checked = s.MultiSubnetFailover;
            }
            finally
            {
                _suppressEvents = false;
            }

            _passwordChangedSinceTest = false;
            _isDirty = false;
            ClearFieldErrors();
            lblValidation.Text = string.Empty;
            UpdateDependentFields();
            UpdateLiveHints();
            UpdateButtons();
        }

        private void ResetForm()
        {
            _loadedProfile = null;
            _testedFingerprint = null;
            chkRememberPassword.Checked = true;
            ApplySettings(new ConnectionSettings
            {
                ConnectTimeoutSeconds = Math.Max(1, Math.Min(300, _settings.ConnectionTimeoutSeconds)),
                EncryptMode = ConnectionEncryptMode.Mandatory,
                AuthenticationType = SqlAuthenticationType.Windows,
                Environment = DatabaseEnvironment.Development
            });
            lblDetailsTitle.Text = "New connection";
            ShowResultPlaceholder();
        }

        private void LoadProfileIntoForm(ConnectionProfile profile)
        {
            _loadedProfile = profile;
            _testedFingerprint = null;
            chkRememberPassword.Checked = profile.Settings.AuthenticationType == SqlAuthenticationType.Windows || profile.HasSavedPassword;
            ApplySettings(profile.Settings);
            lblDetailsTitle.Text = "Profile: " + profile.ProfileName;
            ShowResultPlaceholder();
        }

        // ------------------------------------------------------------------ input handling

        private void Input_Changed(object sender, EventArgs e)
        {
            if (_suppressEvents)
            {
                return;
            }

            _isDirty = true;
            if (sender == txtPassword)
            {
                _passwordChangedSinceTest = true;
            }

            if (sender == cboAuthentication || sender == cboEncrypt)
            {
                UpdateDependentFields();
            }

            Control target = ErrorTargetFor(sender as Control);
            if (target != null)
            {
                SetFieldError(target, null);
            }

            UpdateLiveHints();
            UpdateButtons();
        }

        private void TxtPort_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        /// <summary>Enables or disables fields that depend on the authentication type and encryption mode.</summary>
        private void UpdateDependentFields()
        {
            bool sqlAuth = SelectedValue<SqlAuthenticationType>(cboAuthentication) == SqlAuthenticationType.SqlServer;
            _suppressEvents = true;
            try
            {
                if (sqlAuth && !txtUserName.Enabled)
                {
                    txtUserName.Text = _lastSqlUserName;
                }
                else if (!sqlAuth && txtUserName.Enabled)
                {
                    _lastSqlUserName = txtUserName.Text;
                    txtUserName.Text = _currentUser.UserName;
                    txtPassword.Clear();
                }
            }
            finally
            {
                _suppressEvents = false;
            }

            txtUserName.Enabled = sqlAuth;
            txtPassword.Enabled = sqlAuth;
            chkRememberPassword.Enabled = sqlAuth && _connection.CanSaveProfiles;
            lblUserName.Text = sqlAuth ? "User name" : "Windows account";
            chkTrustServerCertificate.Enabled = SelectedValue<ConnectionEncryptMode>(cboEncrypt) != ConnectionEncryptMode.Strict;
            UpdatePasswordCue();
        }

        private void UpdatePasswordCue()
        {
            bool saved = _loadedProfile != null && _loadedProfile.HasSavedPassword
                         && SelectedValue<SqlAuthenticationType>(cboAuthentication) == SqlAuthenticationType.SqlServer;
            NativeMethods.SetCueBanner(txtPassword, saved ? "saved password - leave empty to keep it" : string.Empty);
            toolTip.SetToolTip(txtPassword, saved ? "A password is saved for this profile. Type a new one only to replace it." : "The password is never shown or logged.");
        }

        /// <summary>Production badge and non-blocking warnings, updated as the user types.</summary>
        private void UpdateLiveHints()
        {
            ConnectionSettings settings = GatherSettings();
            ProductionAssessment production = _connection.AssessProduction(settings);
            badgeProduction.Visible = production.IsProduction;
            toolTip.SetToolTip(badgeProduction, production.Describe());

            if (_fieldsWithErrors.Count > 0)
            {
                return;
            }

            ValidationResult validation = _connection.Validate(GatherRequest(), forSave: false);
            var lines = new List<string>();
            if (production.IsProduction)
            {
                lines.Add("Production: " + production.Describe());
            }

            lines.AddRange(validation.Warnings);
            lblValidation.ForeColor = production.IsProduction ? AppTheme.GetBadgeForeColor(BadgeKind.Danger) : AppTheme.GetBadgeForeColor(BadgeKind.Warning);
            lblValidation.Text = string.Join(Environment.NewLine, lines.Take(3));
        }

        private void ShowValidation(ValidationResult validation)
        {
            ClearFieldErrors();
            foreach (KeyValuePair<string, string> error in validation.FieldErrors)
            {
                Control target = ControlForField(error.Key);
                if (target != null)
                {
                    SetFieldError(target, error.Value);
                }
            }

            if (!validation.IsValid)
            {
                lblValidation.ForeColor = AppTheme.GetBadgeForeColor(BadgeKind.Danger);
                lblValidation.Text = string.Join(Environment.NewLine, validation.Errors.Take(3))
                    + (validation.Errors.Count > 3 ? Environment.NewLine + "…and " + (validation.Errors.Count - 3) + " more" : string.Empty);
                Control first = validation.FieldErrors.Keys.Select(ControlForField).FirstOrDefault(c => c != null);
                if (first != null)
                {
                    FocusField(first);
                }
            }
            else
            {
                UpdateLiveHints();
            }
        }

        /// <summary>
        /// Shows or clears the error icon of one field. Only fields that have (or had) an error are touched;
        /// errorProvider.Clear() and GetError() on every control are avoided on purpose.
        /// </summary>
        private void SetFieldError(Control target, string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                if (_fieldsWithErrors.Remove(target))
                {
                    errorProvider.SetError(target, string.Empty);
                }

                return;
            }

            errorProvider.SetIconAlignment(target, ErrorIconAlignment.MiddleRight);
            errorProvider.SetIconPadding(target, 2);
            errorProvider.SetError(target, message);
            _fieldsWithErrors.Add(target);
        }

        private void ClearFieldErrors()
        {
            foreach (Control control in _fieldsWithErrors.ToList())
            {
                SetFieldError(control, null);
            }
        }

        private Control ControlForField(string field)
        {
            switch (field)
            {
                case ConnectionFields.ProfileName: return txtProfileName;
                case ConnectionFields.ServerName: return txtServer;
                case ConnectionFields.InstanceName:
                case ConnectionFields.Port: return pnlInstancePort;
                case ConnectionFields.DatabaseName: return pnlDatabase;
                case ConnectionFields.UserName: return txtUserName;
                case ConnectionFields.Password: return txtPassword;
                case ConnectionFields.Encryption: return cboEncrypt;
                case ConnectionFields.ConnectTimeout: return numConnectTimeout;
                default: return null;
            }
        }

        private Control ErrorTargetFor(Control control)
        {
            if (control == txtInstance || control == txtPort)
            {
                return pnlInstancePort;
            }

            return control == cboDatabase ? pnlDatabase : control;
        }

        private void FocusField(Control target)
        {
            if (target == pnlInstancePort)
            {
                target = txtInstance;
            }
            else if (target == pnlDatabase)
            {
                target = cboDatabase;
            }

            if (target.CanFocus)
            {
                target.Focus();
            }
        }

        private bool IsCurrentSettingsTested()
        {
            return _testedFingerprint != null && !_passwordChangedSinceTest
                   && string.Equals(_testedFingerprint, GatherSettings().GetConnectionFingerprint(), StringComparison.Ordinal);
        }

        private void UpdateButtons()
        {
            bool tested = IsCurrentSettingsTested();
            ConnectionProfile selected = lstProfiles.SelectedItem as ConnectionProfile;
            tlpFields.Enabled = !_isBusy;
            _gate.Apply(btnTestConnection, AppPermission.ConnectToDatabase, !_isBusy);
            _gate.Apply(btnMakeConnection, AppPermission.ConnectToDatabase, !_isBusy && tested);
            btnCancelTest.Visible = _isBusy;
            pbBusy.Visible = _isBusy;
            btnNewProfile.Enabled = !_isBusy;
            _gate.Apply(btnConnectProfile, AppPermission.ConnectToDatabase, !_isBusy && selected != null);
            _gate.Apply(btnDeleteProfile, AppPermission.ManageConnectionProfiles, !_isBusy && selected != null);
            btnDisconnect.Enabled = !_isBusy && _activeConnection.IsConnected;
            lstProfiles.Enabled = !_isBusy;
            toolTip.SetToolTip(btnMakeConnection, tested
                ? "Connect and save these settings as a profile"
                : "Test the connection first: Make Connection is enabled after a successful test of the current values.");
        }

        // ------------------------------------------------------------------ actions

        private async void BtnTestConnection_Click(object sender, EventArgs e)
        {
            ConnectionRequest request = GatherRequest();
            ValidationResult validation = _connection.Validate(request, forSave: false);
            ShowValidation(validation);
            if (!validation.IsValid)
            {
                _status.SetStatus("Correct the highlighted fields before testing.", BadgeKind.Warning);
                return;
            }

            string fingerprint = request.Settings.GetConnectionFingerprint();
            ShowTesting(request.Settings);
            try
            {
                ConnectionTestResult result;
                using (BeginOperation())
                {
                    result = await _connection.TestConnectionAsync(request, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                ShowTestResult(result, request.Settings);
                if (result.Succeeded)
                {
                    _testedFingerprint = fingerprint;
                    _passwordChangedSinceTest = false;
                    SuggestProfileName(result);
                    _status.SetStatus(string.Format(CultureInfo.CurrentCulture, "Connection successful ({0}). Click Make Connection to connect and save the profile.",
                        FormatHelper.FormatDuration(result.Duration)), BadgeKind.Success);
                }
                else
                {
                    _testedFingerprint = null;
                    _status.SetStatus(result.WasCancelled ? "Connection test cancelled." : "Connection failed: " + result.ErrorMessage,
                        result.WasCancelled ? BadgeKind.Neutral : BadgeKind.Danger);
                }
            }
            catch (Exception ex)
            {
                HandleUnexpected("Test Connection", ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        private async void BtnMakeConnection_Click(object sender, EventArgs e)
        {
            ConnectionRequest request = GatherRequest();
            ValidationResult validation = _connection.Validate(request, forSave: true);
            ShowValidation(validation);
            if (!validation.IsValid)
            {
                _status.SetStatus("Correct the highlighted fields.", BadgeKind.Warning);
                return;
            }

            if (!ConfirmProduction(request.Settings))
            {
                return;
            }

            ShowTesting(request.Settings);
            try
            {
                MakeConnectionResult result;
                using (BeginOperation())
                {
                    result = await _connection.MakeConnectionAsync(request, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (result.Test != null)
                {
                    ShowTestResult(result.Test, request.Settings);
                }

                if (!result.Succeeded)
                {
                    if (result.Validation != null && !result.Validation.IsValid)
                    {
                        ShowValidation(result.Validation);
                    }

                    if (result.Test == null || result.Test.Succeeded)
                    {
                        _dialogs.ShowWarning("Make Connection", result.Message);
                    }

                    _status.SetStatus(result.Message, BadgeKind.Danger);
                    return;
                }

                AfterConnected(result);
                await LoadProfilesAsync(result.Profile == null ? (int?)null : result.Profile.ConnectionProfileId);
                if (!string.IsNullOrEmpty(result.ProfileWarning))
                {
                    _dialogs.ShowWarning("Make Connection", result.ProfileWarning);
                }
            }
            catch (Exception ex)
            {
                HandleUnexpected("Make Connection", ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        private async void ConnectSelectedProfile()
        {
            var profile = lstProfiles.SelectedItem as ConnectionProfile;
            if (profile == null || _isBusy)
            {
                return;
            }

            if (_isDirty && _loadedProfile != null && _loadedProfile.ConnectionProfileId == profile.ConnectionProfileId
                && !_dialogs.Confirm("Connect", "You have unsaved changes to this profile. Connect with the saved settings instead?"))
            {
                return;
            }

            if (!ConfirmProduction(profile.Settings))
            {
                return;
            }

            LoadProfileIntoForm(profile);
            ShowTesting(profile.Settings);
            try
            {
                MakeConnectionResult result;
                using (BeginOperation())
                {
                    result = await _connection.ConnectProfileAsync(profile.ConnectionProfileId, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (result.PasswordRequired)
                {
                    if (result.Profile != null)
                    {
                        LoadProfileIntoForm(result.Profile);
                    }

                    _dialogs.ShowInfo("Connect", result.Message);
                    txtPassword.Focus();
                    return;
                }

                if (result.Test != null)
                {
                    ShowTestResult(result.Test, profile.Settings);
                }
                else
                {
                    ShowResultPlaceholder();
                }

                if (!result.Succeeded)
                {
                    if (result.Test == null)
                    {
                        _dialogs.ShowWarning("Connect", result.Message);
                        LoadProfilesSafe(null);
                    }

                    _status.SetStatus(result.Message, BadgeKind.Danger);
                    return;
                }

                AfterConnected(result);
                lstProfiles.Invalidate();
            }
            catch (Exception ex)
            {
                HandleUnexpected("Connect", ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        private void AfterConnected(MakeConnectionResult result)
        {
            _suppressEvents = true;
            try
            {
                txtPassword.Clear();
            }
            finally
            {
                _suppressEvents = false;
            }

            if (result.Profile != null)
            {
                _loadedProfile = result.Profile;
                lblDetailsTitle.Text = "Profile: " + result.Profile.ProfileName;
            }

            _testedFingerprint = GatherSettings().GetConnectionFingerprint();
            _passwordChangedSinceTest = false;
            _isDirty = false;
            UpdatePasswordCue();
            UpdateActiveBanner();
            _status.SetStatus(result.Message + (result.ProfileSaved ? " Profile saved." : string.Empty),
                result.Connection != null && result.Connection.IsProduction ? BadgeKind.Danger : BadgeKind.Success);
        }

        private async void BtnListDatabases_Click(object sender, EventArgs e)
        {
            ConnectionRequest request = GatherRequest();
            try
            {
                OperationResult<IReadOnlyList<string>> result;
                using (BeginOperation())
                {
                    _status.SetStatus("Retrieving databases from " + request.Settings.DisplayServer + "...");
                    result = await _connection.ListDatabasesAsync(request, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    _dialogs.ShowWarning("List databases", result.Message);
                    _status.SetStatus("Could not list databases.", BadgeKind.Warning);
                    return;
                }

                string current = cboDatabase.Text;
                cboDatabase.BeginUpdate();
                cboDatabase.Items.Clear();
                cboDatabase.Items.AddRange(result.Value.Cast<object>().ToArray());
                cboDatabase.EndUpdate();
                cboDatabase.Text = current;
                _status.SetStatus(result.Value.Count + " database(s) available. Pick one from the list.", BadgeKind.Info);
                if (result.Value.Count > 0)
                {
                    cboDatabase.Focus();
                    cboDatabase.DroppedDown = true;
                }
            }
            catch (OperationCanceledException)
            {
                _status.SetStatus("Cancelled.");
            }
            catch (Exception ex)
            {
                HandleUnexpected("List databases", ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        private void BtnCancelTest_Click(object sender, EventArgs e)
        {
            CancelOperation();
        }

        private void BtnDisconnect_Click(object sender, EventArgs e)
        {
            ActiveConnection active = _activeConnection.Current;
            if (active == null)
            {
                return;
            }

            _connection.Disconnect();
            UpdateActiveBanner();
            UpdateButtons();
            lstProfiles.Invalidate();
            _status.SetStatus("Disconnected from " + active.Settings.DisplayServer + " / " + active.DatabaseName + ".");
        }

        private void BtnNewProfile_Click(object sender, EventArgs e)
        {
            if (_isDirty && !_dialogs.Confirm("New connection", "Discard the changes you made to the current connection details?"))
            {
                return;
            }

            _suppressEvents = true;
            lstProfiles.ClearSelected();
            _suppressEvents = false;
            ResetForm();
            txtProfileName.Focus();
        }

        private async void BtnDeleteProfile_Click(object sender, EventArgs e)
        {
            var profile = lstProfiles.SelectedItem as ConnectionProfile;
            if (profile == null)
            {
                return;
            }

            if (!_dialogs.Confirm("Delete profile", "Delete the connection profile '" + profile.ProfileName + "'?\r\n\r\n"
                                                   + "Its saved password is deleted too. An active connection that uses it stays open until you disconnect."))
            {
                return;
            }

            try
            {
                OperationResult result;
                using (BeginOperation())
                {
                    result = await _connection.DeleteProfileAsync(profile.ConnectionProfileId, _operation.Token);
                }

                if (!result.Succeeded)
                {
                    _dialogs.ShowWarning("Delete profile", result.Message);
                }
                else
                {
                    _status.SetStatus("Profile '" + profile.ProfileName + "' deleted.");
                    if (_loadedProfile != null && _loadedProfile.ConnectionProfileId == profile.ConnectionProfileId)
                    {
                        ResetForm();
                    }
                }

                await LoadProfilesAsync(null);
            }
            catch (Exception ex)
            {
                HandleUnexpected("Delete profile", ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        private void BtnConnectProfile_Click(object sender, EventArgs e)
        {
            ConnectSelectedProfile();
        }

        private void LstProfiles_DoubleClick(object sender, EventArgs e)
        {
            ConnectSelectedProfile();
        }

        private void LstProfiles_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                ConnectSelectedProfile();
            }
            else if (e.KeyCode == Keys.Delete)
            {
                e.Handled = true;
                BtnDeleteProfile_Click(sender, EventArgs.Empty);
            }
        }

        private void LstProfiles_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_suppressEvents)
            {
                return;
            }

            var profile = lstProfiles.SelectedItem as ConnectionProfile;
            if (profile != null && (_loadedProfile == null || _loadedProfile.ConnectionProfileId != profile.ConnectionProfileId))
            {
                if (_isDirty && !_dialogs.Confirm("Switch profile", "Discard the changes you made to the current connection details?"))
                {
                    _suppressEvents = true;
                    SelectProfileInList(_loadedProfile == null ? (int?)null : _loadedProfile.ConnectionProfileId);
                    _suppressEvents = false;
                    return;
                }

                LoadProfileIntoForm(profile);
            }

            UpdateButtons();
        }

        private void BtnCopyDetails_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtResultDetails.Text))
            {
                return;
            }

            try
            {
                Clipboard.SetText(txtResultDetails.Text);
                _status.SetStatus("Details copied to the clipboard (passwords are never included).");
            }
            catch (System.Runtime.InteropServices.ExternalException ex)
            {
                _dialogs.ShowWarning("Copy details", "The clipboard is in use by another application: " + ex.Message);
            }
        }

        // ------------------------------------------------------------------ profiles list

        private async void LoadProfilesSafe(int? selectId)
        {
            try
            {
                await LoadProfilesAsync(selectId);
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Profiles could not be loaded");
            }
        }

        private async Task LoadProfilesAsync(int? selectId)
        {
            if (!_connection.CanSaveProfiles)
            {
                _profilesLoaded = true;
                lstProfiles.Items.Clear();
                SetProfilesMessage("Profiles cannot be saved because the application database is not configured. You can still test and connect for this session.", BadgeKind.Warning);
                return;
            }

            SetProfilesMessage("Loading profiles...", BadgeKind.Neutral);
            OperationResult<IReadOnlyList<ConnectionProfile>> result = await _connection.GetProfilesAsync(CancellationToken.None);
            if (IsDisposed)
            {
                return;
            }

            _profilesLoaded = true;
            _suppressEvents = true;
            try
            {
                lstProfiles.BeginUpdate();
                lstProfiles.Items.Clear();
                if (result.Succeeded)
                {
                    foreach (ConnectionProfile profile in result.Value)
                    {
                        lstProfiles.Items.Add(profile);
                    }
                }

                lstProfiles.EndUpdate();
                SelectProfileInList(selectId ?? (_loadedProfile == null ? (int?)null : _loadedProfile.ConnectionProfileId));
            }
            finally
            {
                _suppressEvents = false;
            }

            if (!result.Succeeded)
            {
                SetProfilesMessage(result.Message, BadgeKind.Danger);
            }
            else if (result.Value.Count == 0)
            {
                SetProfilesMessage("No saved profiles yet. Test a connection, then click Make Connection to save it.", BadgeKind.Neutral);
            }
            else
            {
                SetProfilesMessage("Select a profile to edit it. Double-click (or Enter) to connect.", BadgeKind.Neutral);
            }

            UpdateButtons();
        }

        private void SelectProfileInList(int? profileId)
        {
            if (!profileId.HasValue)
            {
                lstProfiles.ClearSelected();
                return;
            }

            for (int i = 0; i < lstProfiles.Items.Count; i++)
            {
                if (((ConnectionProfile)lstProfiles.Items[i]).ConnectionProfileId == profileId.Value)
                {
                    lstProfiles.SelectedIndex = i;
                    return;
                }
            }

            lstProfiles.ClearSelected();
        }

        private void SetProfilesMessage(string text, BadgeKind kind)
        {
            lblProfilesMessage.Text = text;
            lblProfilesMessage.ForeColor = kind == BadgeKind.Neutral ? AppTheme.TextMuted : AppTheme.GetBadgeForeColor(kind);
        }

        private void LstProfiles_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= lstProfiles.Items.Count)
            {
                return;
            }

            var profile = (ConnectionProfile)lstProfiles.Items[e.Index];
            Graphics g = e.Graphics;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Rectangle bounds = e.Bounds;

            using (var background = new SolidBrush(selected ? AppTheme.AccentSoft : AppTheme.Surface))
            {
                g.FillRectangle(background, bounds);
            }

            if (selected)
            {
                using (var accent = new SolidBrush(AppTheme.Accent))
                {
                    g.FillRectangle(accent, bounds.Left, bounds.Top, UiScale.Px(3), bounds.Height);
                }
            }

            ActiveConnection active = _activeConnection.Current;
            bool isActive = active != null && active.ConnectionProfileId == profile.ConnectionProfileId;
            int left = bounds.Left + UiScale.Px(12);
            if (isActive)
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var dot = new SolidBrush(AppTheme.Success))
                {
                    g.FillEllipse(dot, left, bounds.Top + UiScale.Px(12), UiScale.Px(8), UiScale.Px(8));
                }

                left += UiScale.Px(14);
            }

            StatusDisplay environment = EnvironmentBadge(profile.Settings.Environment);
            Size badgeText = TextRenderer.MeasureText(environment.Text, AppTheme.SmallBoldFont, Size.Empty, TextFormatFlags.NoPadding);
            var badge = new Rectangle(bounds.Right - badgeText.Width - UiScale.Px(18), bounds.Top + UiScale.Px(7), badgeText.Width + UiScale.Px(10), badgeText.Height + UiScale.Px(4));
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.FillRoundedRectangle(AppTheme.GetBadgeBackColor(environment.Kind), badge, badge.Height / 2F);
            TextRenderer.DrawText(g, environment.Text, AppTheme.SmallBoldFont, badge, AppTheme.GetBadgeForeColor(environment.Kind),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            var nameBounds = new Rectangle(left, bounds.Top + UiScale.Px(6), badge.Left - left - UiScale.Px(6), UiScale.Px(18));
            TextRenderer.DrawText(g, profile.ProfileName, AppTheme.SemiboldFont, nameBounds, AppTheme.TextPrimary, flags);

            int textLeft = bounds.Left + UiScale.Px(12);
            var serverBounds = new Rectangle(textLeft, bounds.Top + UiScale.Px(24), bounds.Width - textLeft - UiScale.Px(8), UiScale.Px(14));
            TextRenderer.DrawText(g, profile.Settings.DisplayServer + " / " + profile.Settings.DatabaseName, AppTheme.SmallFont, serverBounds, AppTheme.TextSecondary, flags);

            string detail = (profile.Settings.AuthenticationType == SqlAuthenticationType.Windows ? "Windows auth" : "SQL login " + profile.Settings.UserName)
                            + (profile.LastUsedUtc.HasValue ? "  ·  used " + profile.LastUsedUtc.Value.ToLocalTime().ToString("d MMM HH:mm", CultureInfo.CurrentCulture) : string.Empty);
            var detailBounds = new Rectangle(textLeft, bounds.Top + UiScale.Px(38), serverBounds.Width, UiScale.Px(14));
            TextRenderer.DrawText(g, detail, AppTheme.SmallFont, detailBounds, AppTheme.TextMuted, flags);

            using (var line = new Pen(AppTheme.Border))
            {
                g.DrawLine(line, bounds.Left, bounds.Bottom - 1, bounds.Right, bounds.Bottom - 1);
            }

            if ((e.State & DrawItemState.Focus) == DrawItemState.Focus && lstProfiles.Focused)
            {
                e.DrawFocusRectangle();
            }
        }

        private static StatusDisplay EnvironmentBadge(DatabaseEnvironment environment)
        {
            switch (environment)
            {
                case DatabaseEnvironment.Production: return new StatusDisplay("PROD", BadgeKind.Danger);
                case DatabaseEnvironment.UAT: return new StatusDisplay("UAT", BadgeKind.Warning);
                case DatabaseEnvironment.Test: return new StatusDisplay("TEST", BadgeKind.Info);
                default: return new StatusDisplay("DEV", BadgeKind.Neutral);
            }
        }

        // ------------------------------------------------------------------ result panel

        private void ShowResultPlaceholder()
        {
            badgeResult.SetStatus(new StatusDisplay("Not tested", BadgeKind.Neutral));
            SetResultRows(new List<KeyValuePair<string, string>>());
            txtResultDetails.Text = "Fill in the connection details and click Test Connection." + Environment.NewLine + Environment.NewLine
                + "Testing never saves anything. After a successful test, Make Connection connects and saves the profile.";
        }

        private void ShowTesting(ConnectionSettings settings)
        {
            badgeResult.SetStatus(new StatusDisplay("Testing...", BadgeKind.Accent));
            SetResultRows(new List<KeyValuePair<string, string>>
            {
                Row("Server", settings.DisplayServer),
                Row("Database", settings.DatabaseName),
                Row("Authentication", ConnectionSettings.FormatAuthentication(settings.AuthenticationType))
            });
            txtResultDetails.Text = string.Format(CultureInfo.CurrentCulture, "Connecting to {0} (timeout {1} s)...",
                settings.DisplayServer, settings.ConnectTimeoutSeconds);
            _status.SetStatus("Connecting to " + settings.DisplayServer + "...");
        }

        private void ShowTestResult(ConnectionTestResult result, ConnectionSettings settings)
        {
            var rows = new List<KeyValuePair<string, string>>();
            var details = new StringBuilder();
            if (result.Succeeded)
            {
                ServerConnectionInfo info = result.ServerInfo ?? new ServerConnectionInfo();
                badgeResult.SetStatus(new StatusDisplay("Connection successful", BadgeKind.Success));
                rows.Add(Row("Server", info.ServerName + (string.Equals(info.ServerName, result.RequestedServer, StringComparison.OrdinalIgnoreCase) ? string.Empty : "  (requested " + result.RequestedServer + ")")));
                rows.Add(Row("Database", info.DatabaseName + (info.IsReadOnlyDatabase ? "  (read-only)" : string.Empty)));
                rows.Add(Row("SQL Server", info.DisplayVersion));
                rows.Add(Row("Edition", info.Edition));
                rows.Add(Row("Authentication", ConnectionSettings.FormatAuthentication(result.AuthenticationType) + (string.IsNullOrEmpty(info.AuthScheme) ? string.Empty : "  (" + info.AuthScheme + ")")));
                rows.Add(Row("Login", info.LoginName));
                rows.Add(Row("Encryption", result.EncryptMode + (info.EncryptOption == null ? string.Empty : "  ·  encrypted: " + info.EncryptOption.ToLowerInvariant())));
                rows.Add(Row("Transport", info.NetTransport));
                rows.Add(Row("Permissions", DescribePermissions(info)));
                rows.Add(Row("Duration", FormatHelper.FormatDuration(result.Duration)));
                rows.Add(Row("Tested at", result.TestedAtUtc.ToLocalTime().ToString("T", CultureInfo.CurrentCulture)));

                ProductionAssessment production = _connection.AssessProduction(settings);
                if (production.IsProduction)
                {
                    details.AppendLine("PRODUCTION DATABASE: " + production.Describe());
                    details.AppendLine("Script execution and restores will require explicit confirmation.");
                    details.AppendLine();
                }

                if (!info.CanBackupDatabase)
                {
                    details.AppendLine("Note: this login cannot back up the database (needs db_owner, db_backupoperator or sysadmin).");
                    details.AppendLine();
                }

                details.AppendLine("Connection string (password hidden):");
                details.AppendLine(_connection.DescribeConnectionString(settings));
            }
            else if (result.WasCancelled)
            {
                badgeResult.SetStatus(new StatusDisplay("Cancelled", BadgeKind.Neutral));
                rows.Add(Row("Server", result.RequestedServer));
                rows.Add(Row("Duration", FormatHelper.FormatDuration(result.Duration)));
                details.AppendLine(result.ErrorMessage);
            }
            else
            {
                badgeResult.SetStatus(new StatusDisplay("Connection failed", BadgeKind.Danger));
                rows.Add(Row("Server", result.RequestedServer));
                rows.Add(Row("Database", result.RequestedDatabase));
                rows.Add(Row("Authentication", ConnectionSettings.FormatAuthentication(result.AuthenticationType)));
                rows.Add(Row("Error number", result.ErrorNumber == 0 ? "-" : result.ErrorNumber.ToString(CultureInfo.InvariantCulture)));
                rows.Add(Row("Duration", FormatHelper.FormatDuration(result.Duration)));
                details.AppendLine(result.ErrorMessage);
                if (!string.IsNullOrEmpty(result.ErrorHint))
                {
                    details.AppendLine();
                    details.AppendLine("What to check:");
                    details.AppendLine(result.ErrorHint);
                }

                if (!string.IsNullOrEmpty(result.ErrorDetails))
                {
                    details.AppendLine();
                    details.AppendLine("Technical details:");
                    details.AppendLine(result.ErrorDetails);
                }
            }

            SetResultRows(rows);
            txtResultDetails.Text = details.ToString().Replace("\r\n", "\n").Replace("\n", Environment.NewLine).TrimEnd();
        }

        private static string DescribePermissions(ServerConnectionInfo info)
        {
            var parts = new List<string>();
            if (info.IsSysAdmin)
            {
                parts.Add("sysadmin");
            }

            if (info.IsDbOwner)
            {
                parts.Add("db_owner");
            }

            parts.Add(info.CanBackupDatabase ? "can back up" : "cannot back up");
            return string.Join(", ", parts);
        }

        private static KeyValuePair<string, string> Row(string key, string value)
        {
            return new KeyValuePair<string, string>(key, string.IsNullOrWhiteSpace(value) ? "-" : value);
        }

        private void SetResultRows(IList<KeyValuePair<string, string>> rows)
        {
            tlpResult.SuspendLayout();
            foreach (Control old in tlpResult.Controls.Cast<Control>().ToList())
            {
                old.Dispose();
            }

            tlpResult.Controls.Clear();
            tlpResult.RowStyles.Clear();
            tlpResult.RowCount = Math.Max(1, rows.Count);
            int rowHeight = UiScale.Px(24);
            for (int i = 0; i < rows.Count; i++)
            {
                tlpResult.RowStyles.Add(new RowStyle(SizeType.Absolute, rowHeight));
                tlpResult.Controls.Add(new Label
                {
                    Text = rows[i].Key,
                    Dock = DockStyle.Fill,
                    ForeColor = AppTheme.TextMuted,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Margin = new Padding(0),
                    UseMnemonic = false
                }, 0, i);
                var value = new Label
                {
                    Text = rows[i].Value,
                    Dock = DockStyle.Fill,
                    ForeColor = AppTheme.TextPrimary,
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = true,
                    Margin = new Padding(0),
                    UseMnemonic = false
                };
                toolTip.SetToolTip(value, rows[i].Value);
                tlpResult.Controls.Add(value, 1, i);
            }

            tlpResult.Height = rows.Count * rowHeight + tlpResult.Padding.Vertical;
            tlpResult.ResumeLayout(true);
        }

        // ------------------------------------------------------------------ active connection banner

        private void UpdateActiveBanner()
        {
            ActiveConnection active = _activeConnection.Current;
            if (active == null)
            {
                badgeActive.SetStatus(new StatusDisplay("Not connected", BadgeKind.Neutral));
                lblActiveText.Text = "No active database connection. Enter the details below, test them, then click Make Connection - or connect with a saved profile.";
                cardBanner.AccentColor = AppTheme.Neutral;
            }
            else
            {
                badgeActive.SetStatus(active.IsProduction
                    ? new StatusDisplay("PRODUCTION", BadgeKind.Danger)
                    : new StatusDisplay("Connected", BadgeKind.Success));
                lblActiveText.Text = string.Format(CultureInfo.CurrentCulture, "{0} / {1}   ·   {2}   ·   {3}   ·   since {4:t}",
                    active.Settings.DisplayServer,
                    active.DatabaseName,
                    active.ServerInfo == null ? "-" : active.ServerInfo.DisplayVersion,
                    string.IsNullOrEmpty(active.ProfileName) ? "unsaved connection" : "profile '" + active.ProfileName + "'",
                    active.ConnectedAtUtc.ToLocalTime());
                cardBanner.AccentColor = active.IsProduction ? AppTheme.Danger : AppTheme.Success;
            }

            toolTip.SetToolTip(lblActiveText, lblActiveText.Text);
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
                    UpdateActiveBanner();
                    UpdateButtons();
                    lstProfiles.Invalidate();
                }));
            }
            catch (InvalidOperationException)
            {
                // Window handle destroyed.
            }
        }

        // ------------------------------------------------------------------ helpers

        private bool ConfirmProduction(ConnectionSettings settings)
        {
            ProductionAssessment production = _connection.AssessProduction(settings);
            if (!production.IsProduction)
            {
                return true;
            }

            return _dialogs.Confirm("Production database",
                "You are connecting to a PRODUCTION database:\r\n\r\n    " + settings.DisplayServer + " / " + settings.DatabaseName + "\r\n\r\n"
                + production.Describe() + "\r\n\r\nScripts, backups and restores you run next will affect production. Continue?");
        }

        private void SuggestProfileName(ConnectionTestResult result)
        {
            if (!string.IsNullOrWhiteSpace(txtProfileName.Text))
            {
                return;
            }

            string database = result.ServerInfo != null && !string.IsNullOrEmpty(result.ServerInfo.DatabaseName)
                ? result.ServerInfo.DatabaseName
                : result.RequestedDatabase;
            _suppressEvents = true;
            try
            {
                txtProfileName.Text = PathHelper.SanitizeFileName(result.RequestedServer, "Server").Replace('_', ' ') + " - " + database;
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private IDisposable BeginOperation()
        {
            CancelOperation();
            _operation = new CancellationTokenSource();
            _isBusy = true;
            UpdateButtons();
            Cursor = Cursors.AppStarting;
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

        private static T SelectedValue<T>(ComboBox comboBox)
        {
            var item = comboBox.SelectedItem as ComboItem<T>;
            return item == null ? default(T) : item.Value;
        }

        private static void SelectValue<T>(ComboBox comboBox, T value)
        {
            for (int i = 0; i < comboBox.Items.Count; i++)
            {
                var item = comboBox.Items[i] as ComboItem<T>;
                if (item != null && Equals(item.Value, value))
                {
                    comboBox.SelectedIndex = i;
                    return;
                }
            }

            comboBox.SelectedIndex = comboBox.Items.Count > 0 ? 0 : -1;
        }

        private void DatabaseConnectionForm_Disposed(object sender, EventArgs e)
        {
            _activeConnection.Changed -= ActiveConnection_Changed;
            CancelOperation();
        }

        private sealed class OperationScope : IDisposable
        {
            private DatabaseConnectionForm _owner;

            public OperationScope(DatabaseConnectionForm owner)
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
