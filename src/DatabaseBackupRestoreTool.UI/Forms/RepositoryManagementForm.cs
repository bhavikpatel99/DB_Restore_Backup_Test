using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Business.Validators;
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
    /// Repository module (workflow steps 4-6): connect to GitHub, pick repository and branch, browse the
    /// branch contents and choose the folder with the SQL scripts. Nothing is downloaded or executed here.
    /// </summary>
    public partial class RepositoryManagementForm : Form, IModulePage
    {
        private const string RootFolderText = "/";
        private const int MaxFileRows = 2000;

        private readonly IRepositoryService _repositories;
        private readonly IActiveRepositoryContext _activeRepository;
        private readonly IDialogService _dialogs;
        private readonly IStatusService _status;
        private readonly IAppLogger _logger;
        private readonly HashSet<Control> _fieldsWithErrors = new HashSet<Control>();

        private RepositoryProfile _loadedProfile;
        private RepositorySnapshot _snapshot;
        private bool _isBusy;
        private bool _isDirty;
        private bool _suppressEvents;
        private bool _profilesLoaded;
        private CancellationTokenSource _operation;

        private readonly RoleGate _gate;

        public RepositoryManagementForm(
            IRepositoryService repositories,
            IActiveRepositoryContext activeRepository,
            IDialogService dialogs,
            IStatusService status,
            IAppLogger logger,
            IAuthorizationService authorization)
        {
            _repositories = repositories;
            _activeRepository = activeRepository;
            _dialogs = dialogs;
            _status = status;
            _logger = logger.ForContext<RepositoryManagementForm>();

            _gate = new RoleGate(authorization, this, UpdateButtons);
            InitializeComponent();
            _gate.ToolTip = toolTip;
            Disposed += (sender, e) => _gate.Dispose();
            ApplyTheme();
            cboProvider.Items.Add(new ComboItem<GitProviderType>("GitHub", GitProviderType.GitHub));
            ResetForm();

            _activeRepository.Changed += ActiveRepository_Changed;
            Disposed += (sender, e) =>
            {
                _activeRepository.Changed -= ActiveRepository_Changed;
                CancelOperation();
            };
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

            if (_dialogs.Confirm("Repository Management", "A GitHub request is still running. Cancel it and leave this page?"))
            {
                CancelOperation();
                return true;
            }

            return false;
        }

        // ------------------------------------------------------------------ setup

        private void RepositoryManagementForm_Load(object sender, EventArgs e)
        {
            NativeMethods.SetCueBanner(txtRepositoryUrl, "https://github.com/owner/repo or owner/repo");
            NativeMethods.SetCueBanner(txtProfileName, "e.g. Recruitment scripts (main)");
            NativeMethods.SetCueBanner(txtScriptFolder, "select a folder in the tree");
            UpdateTokenCue();
            UpdateActiveBanner();
        }

        private void ApplyTheme()
        {
            AutoScrollMinSize = new Size(UiScale.Px(1020), UiScale.Px(660));
            BackColor = AppTheme.ContentBackground;
            tlpRoot.BackColor = AppTheme.ContentBackground;
            foreach (Label title in new[] { lblProfilesTitle, lblConfigTitle, lblContentsTitle })
            {
                title.Font = AppTheme.HeadingFont;
                title.ForeColor = AppTheme.TextPrimary;
            }

            foreach (Label label in tlpFields.Controls.OfType<Label>())
            {
                label.ForeColor = AppTheme.TextSecondary;
            }

            lblActiveText.ForeColor = AppTheme.TextSecondary;
            lblProfilesMessage.ForeColor = AppTheme.TextMuted;
            lblFilesSummary.ForeColor = AppTheme.TextSecondary;
            lstProfiles.ItemHeight = UiScale.Px(54);
            tvFolders.ItemHeight = UiScale.Px(22);
            ThemeHelper.StyleGrid(dgvFiles);
            dgvFiles.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgvFiles.BorderStyle = BorderStyle.FixedSingle;
            dgvFiles.RowTemplate.Height = UiScale.Px(24);

            ThemeHelper.StylePrimaryButton(btnUseRepository);
            ThemeHelper.StyleSecondaryButton(btnTestConnection);
            btnTestConnection.Font = AppTheme.SemiboldFont;
            foreach (Button button in new[] { btnCancel, btnNewProfile, btnUseProfile, btnDeleteProfile, btnListRepositories, btnLoadBranches, btnRefreshActive, btnClearSelection })
            {
                ThemeHelper.StyleSecondaryButton(button);
            }

            toolTip.SetToolTip(txtApiUrl, "https://api.github.com for github.com; https://<server>/api/v3 for GitHub Enterprise Server");
            toolTip.SetToolTip(txtRepositoryUrl, "Paste the repository URL (https or git@) or type owner/name, then press Enter");
            toolTip.SetToolTip(txtToken, "Personal access token. Fine-grained: Contents read-only on the repository. Classic: 'repo' scope for private repositories.\r\nEncrypted with Windows DPAPI when remembered; never shown or logged.");
            toolTip.SetToolTip(btnListRepositories, "List repositories you can access (needs a token), or the public repositories of the owner");
            toolTip.SetToolTip(btnLoadBranches, "Load the branches of the repository");
            toolTip.SetToolTip(btnTestConnection, "Check the token and the repository without saving anything");
            toolTip.SetToolTip(btnRefreshActive, "Reload the selected branch to pick up new commits");
            toolTip.SetToolTip(tvFolders, "Select the folder that contains the SQL scripts. Numbers show .sql files in the folder and its sub-folders.");
        }

        // ------------------------------------------------------------------ form <-> settings

        private RepositorySettings GatherSettings()
        {
            string owner = txtOwner.Text.Trim();
            string name = cboRepository.Text.Trim();
            int slash = name.IndexOf('/');
            if (slash > 0)
            {
                owner = name.Substring(0, slash).Trim();
                name = name.Substring(slash + 1).Trim();
            }

            var branch = cboBranch.SelectedItem as GitBranchInfo;
            string folderText = txtScriptFolder.Text.Trim();
            var provider = cboProvider.SelectedItem as ComboItem<GitProviderType>;
            return new RepositorySettings
            {
                ProfileName = txtProfileName.Text,
                Provider = provider == null ? GitProviderType.GitHub : provider.Value,
                ApiBaseUrl = txtApiUrl.Text.Trim(),
                RepositoryOwner = owner,
                RepositoryName = name,
                BranchName = branch == null ? null : branch.Name,
                ScriptFolderPath = folderText.Length == 0 ? null : GitNameRules.NormalizeFolder(folderText)
            };
        }

        private RepositoryRequest GatherRequest()
        {
            return new RepositoryRequest
            {
                Settings = GatherSettings(),
                Token = txtToken.Text,
                ExistingProfile = _loadedProfile,
                RememberToken = chkRememberToken.Checked
            };
        }

        private void ApplySettings(RepositorySettings s)
        {
            _suppressEvents = true;
            try
            {
                txtProfileName.Text = s.ProfileName ?? string.Empty;
                cboProvider.SelectedIndex = 0;
                txtApiUrl.Text = s.ApiBaseUrl ?? GitHubDefaults.ApiBaseUrl;
                txtRepositoryUrl.Clear();
                txtOwner.Text = s.RepositoryOwner ?? string.Empty;
                cboRepository.Items.Clear();
                cboRepository.Text = s.RepositoryName ?? string.Empty;
                txtToken.Clear();
                cboBranch.Items.Clear();
                if (!string.IsNullOrEmpty(s.BranchName))
                {
                    cboBranch.Items.Add(new GitBranchInfo { Name = s.BranchName });
                    cboBranch.SelectedIndex = 0;
                }

                txtScriptFolder.Text = s.ScriptFolderPath == null ? string.Empty : (s.ScriptFolderPath.Length == 0 ? RootFolderText : s.ScriptFolderPath);
            }
            finally
            {
                _suppressEvents = false;
            }

            _isDirty = false;
            ClearFieldErrors();
            lblValidation.Text = string.Empty;
            UpdateTokenCue();
            UpdateLiveHints();
            UpdateButtons();
        }

        private void ResetForm()
        {
            _loadedProfile = null;
            chkRememberToken.Checked = true;
            chkRememberToken.Enabled = _repositories.CanSaveProfiles;
            ApplySettings(new RepositorySettings());
            lblConfigTitle.Text = "New repository selection";
            badgeVisibility.Visible = false;
            ClearContents("Enter a repository and click Test Connection, or pick a branch to browse its folders.");
        }

        private void LoadProfileIntoForm(RepositoryProfile profile)
        {
            _loadedProfile = profile;
            chkRememberToken.Checked = profile.HasSavedToken || !_repositories.CanSaveProfiles ? profile.HasSavedToken : true;
            ApplySettings(profile.Settings);
            lblConfigTitle.Text = "Profile: " + profile.ProfileName;
            ClearContents("Select a branch (Branches) to browse the repository, or click Use to activate this saved selection.");
        }

        // ------------------------------------------------------------------ input handling

        private void Input_Changed(object sender, EventArgs e)
        {
            if (_suppressEvents)
            {
                return;
            }

            _isDirty = true;
            Control target = ErrorTargetFor(sender as Control);
            if (target != null)
            {
                SetFieldError(target, null);
            }

            if ((sender == txtApiUrl || sender == txtOwner || sender == cboRepository || sender == cboProvider) && _snapshot != null && !SnapshotMatchesForm())
            {
                _suppressEvents = true;
                cboBranch.Items.Clear();
                _suppressEvents = false;
                ClearContents("The repository changed. Load its branches to browse the contents.");
            }

            if (sender == txtToken)
            {
                UpdateTokenCue();
            }

            if (sender == txtScriptFolder && _snapshot != null)
            {
                ShowFiles(GatherSettings().ScriptFolderPath);
            }

            UpdateLiveHints();
            UpdateButtons();
        }

        private void TxtRepositoryUrl_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ApplyRepositoryUrl();
            }
        }

        private void TxtRepositoryUrl_Leave(object sender, EventArgs e)
        {
            ApplyRepositoryUrl();
        }

        /// <summary>Fills owner, repository and API URL from a pasted URL or "owner/name".</summary>
        private void ApplyRepositoryUrl()
        {
            string input = txtRepositoryUrl.Text.Trim();
            if (input.Length == 0)
            {
                return;
            }

            ParsedRepositoryLocation location = _repositories.ParseLocation(input);
            if (location == null)
            {
                SetFieldError(txtRepositoryUrl, "Not a recognised repository URL. Use https://github.com/owner/repo, git@github.com:owner/repo.git or owner/repo.");
                return;
            }

            if (location.ContainedCredentials)
            {
                SetFieldError(txtRepositoryUrl, "Remove the user name / token from the URL and paste the token into the Access token field instead.");
            }
            else
            {
                SetFieldError(txtRepositoryUrl, null);
            }

            txtOwner.Text = location.Owner;
            cboRepository.Text = location.Name;
            if (!string.Equals(txtApiUrl.Text.Trim().TrimEnd('/'), location.ApiBaseUrl, StringComparison.OrdinalIgnoreCase))
            {
                txtApiUrl.Text = location.ApiBaseUrl;
            }

            _status.SetStatus("Repository " + location.Owner + "/" + location.Name + " recognised. Click Test Connection or Branches.", BadgeKind.Info);
        }

        private void CboRepository_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var repository = cboRepository.SelectedItem as GitRepositoryInfo;
            if (repository == null)
            {
                return;
            }

            txtOwner.Text = repository.Owner;
            BeginInvoke(new Action(() =>
            {
                cboRepository.Text = repository.Name;
                LoadBranches(repository.DefaultBranch);
            }));
        }

        private void CboBranch_SelectionChangeCommitted(object sender, EventArgs e)
        {
            Input_Changed(cboBranch, e);
            LoadContents();
        }

        private void TvFolders_AfterSelect(object sender, TreeViewEventArgs e)
        {
            var folder = e.Node == null ? null : e.Node.Tag as string;
            if (folder == null)
            {
                return;
            }

            if (e.Action != TreeViewAction.Unknown)
            {
                txtScriptFolder.Text = folder.Length == 0 ? RootFolderText : folder;
            }

            ShowFiles(folder);
        }

        private void UpdateTokenCue()
        {
            bool saved = _loadedProfile != null && _loadedProfile.HasSavedToken;
            NativeMethods.SetCueBanner(txtToken, saved ? "saved token - leave empty to keep it" : "optional for public repositories");
        }

        private void UpdateLiveHints()
        {
            if (_fieldsWithErrors.Count > 0)
            {
                return;
            }

            ValidationResult validation = _repositories.Validate(GatherRequest(), RepositoryOperation.Test);
            lblValidation.ForeColor = AppTheme.GetBadgeForeColor(BadgeKind.Warning);
            lblValidation.Text = string.Join(Environment.NewLine, validation.Warnings.Take(2));
        }

        private void UpdateButtons()
        {
            ConnectionAwareEnable(!_isBusy);
            var selected = lstProfiles.SelectedItem as RepositoryProfile;
            btnUseProfile.Enabled = !_isBusy && selected != null;
            _gate.Apply(btnDeleteProfile, AppPermission.ManageRepositories, !_isBusy && selected != null);
            _gate.Apply(btnUseRepository, AppPermission.ManageRepositories, !_isBusy && _snapshot != null && SnapshotMatchesForm() && GatherSettings().ScriptFolderPath != null);
            btnRefreshActive.Enabled = !_isBusy && _activeRepository.HasRepository;
            btnClearSelection.Enabled = !_isBusy && _activeRepository.HasRepository;
            btnCancel.Visible = _isBusy;
            pbBusy.Visible = _isBusy;
            toolTip.SetToolTip(btnUseRepository, btnUseRepository.Enabled
                ? "Use this repository, branch and folder and save the selection"
                : "Load a branch and select the script folder first");
        }

        private void ConnectionAwareEnable(bool enabled)
        {
            tlpFields.Enabled = enabled;
            btnTestConnection.Enabled = enabled;
            btnNewProfile.Enabled = enabled;
            lstProfiles.Enabled = enabled;
            tvFolders.Enabled = enabled;
        }

        private bool SnapshotMatchesForm()
        {
            if (_snapshot == null)
            {
                return false;
            }

            RepositorySettings s = GatherSettings();
            return string.Equals(_snapshot.Repository.FullName, s.FullName, StringComparison.OrdinalIgnoreCase)
                   && (s.BranchName == null || string.Equals(_snapshot.Branch.Name, s.BranchName, StringComparison.Ordinal));
        }

        // ------------------------------------------------------------------ validation display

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

            if (validation.IsValid)
            {
                UpdateLiveHints();
                return;
            }

            lblValidation.ForeColor = AppTheme.GetBadgeForeColor(BadgeKind.Danger);
            lblValidation.Text = string.Join(Environment.NewLine, validation.Errors.Take(3));
            Control first = validation.FieldErrors.Keys.Select(ControlForField).FirstOrDefault(c => c != null);
            if (first != null)
            {
                Control focus = first == pnlRepository ? (Control)cboRepository : first == pnlBranch ? (Control)cboBranch : first;
                if (focus.CanFocus)
                {
                    focus.Focus();
                }
            }
        }

        private Control ControlForField(string field)
        {
            switch (field)
            {
                case RepositoryFields.ProfileName: return txtProfileName;
                case RepositoryFields.ApiBaseUrl: return txtApiUrl;
                case RepositoryFields.Owner: return txtOwner;
                case RepositoryFields.Repository: return pnlRepository;
                case RepositoryFields.Token: return txtToken;
                case RepositoryFields.Branch: return pnlBranch;
                case RepositoryFields.ScriptFolder: return txtScriptFolder;
                default: return null;
            }
        }

        private Control ErrorTargetFor(Control control)
        {
            if (control == cboRepository)
            {
                return pnlRepository;
            }

            return control == cboBranch ? pnlBranch : control;
        }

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

        // ------------------------------------------------------------------ actions

        private async void BtnTestConnection_Click(object sender, EventArgs e)
        {
            ApplyRepositoryUrl();
            RepositoryRequest request = GatherRequest();
            ValidationResult validation = _repositories.Validate(request, RepositoryOperation.Test);
            ShowValidation(validation);
            if (!validation.IsValid)
            {
                _status.SetStatus("Correct the highlighted fields before testing.", BadgeKind.Warning);
                return;
            }

            ShowBusyStatus("Testing access to " + (request.Settings.FullName ?? request.Settings.ApiBaseUrl) + "...");
            try
            {
                GitConnectionTestResult result;
                using (BeginOperation())
                {
                    result = await _repositories.TestConnectionAsync(request, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                ShowTestResult(result);
                if (result.Succeeded && result.Branches != null)
                {
                    FillBranches(result.Branches, request.Settings.BranchName ?? (result.Repository == null ? null : result.Repository.DefaultBranch));
                }

                _status.SetStatus(result.Succeeded
                        ? "Repository access OK" + (result.Repository != null ? ": " + result.Repository.FullName + ". Select a branch to browse its folders." : ".")
                        : (result.WasCancelled ? "Cancelled." : "Repository test failed: " + result.ErrorMessage),
                    result.Succeeded ? BadgeKind.Success : (result.WasCancelled ? BadgeKind.Neutral : BadgeKind.Danger));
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

        private async void BtnListRepositories_Click(object sender, EventArgs e)
        {
            RepositoryRequest request = GatherRequest();
            ValidationResult validation = _repositories.Validate(request, RepositoryOperation.ListRepositories);
            ShowValidation(validation);
            if (!validation.IsValid)
            {
                return;
            }

            ShowBusyStatus("Retrieving repositories...");
            try
            {
                OperationResult<IReadOnlyList<GitRepositoryInfo>> result;
                using (BeginOperation())
                {
                    result = await _repositories.ListRepositoriesAsync(request, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    ShowError(result.Message, result.ErrorDetails);
                    return;
                }

                string current = cboRepository.Text;
                _suppressEvents = true;
                cboRepository.BeginUpdate();
                cboRepository.Items.Clear();
                cboRepository.Items.AddRange(result.Value.Cast<object>().ToArray());
                cboRepository.EndUpdate();
                cboRepository.Text = current;
                _suppressEvents = false;
                _status.SetStatus(result.Value.Count + " repositor" + (result.Value.Count == 1 ? "y" : "ies") + " found. Pick one from the list.", BadgeKind.Info);
                if (result.Value.Count > 0)
                {
                    cboRepository.Focus();
                    cboRepository.DroppedDown = true;
                }
            }
            catch (OperationCanceledException)
            {
                _status.SetStatus("Cancelled.");
            }
            catch (Exception ex)
            {
                HandleUnexpected("List repositories", ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        private void BtnLoadBranches_Click(object sender, EventArgs e)
        {
            ApplyRepositoryUrl();
            LoadBranches(GatherSettings().BranchName);
        }

        private async void LoadBranches(string preferredBranch)
        {
            RepositoryRequest request = GatherRequest();
            ValidationResult validation = _repositories.Validate(request, RepositoryOperation.ListBranches);
            ShowValidation(validation);
            if (!validation.IsValid)
            {
                return;
            }

            ShowBusyStatus("Loading branches of " + request.Settings.FullName + "...");
            try
            {
                OperationResult<IReadOnlyList<GitBranchInfo>> result;
                using (BeginOperation())
                {
                    result = await _repositories.ListBranchesAsync(request, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    ShowError(result.Message, result.ErrorDetails);
                    return;
                }

                FillBranches(result.Value, preferredBranch);
                _status.SetStatus(result.Value.Count + " branch(es) loaded.", BadgeKind.Info);
            }
            catch (OperationCanceledException)
            {
                _status.SetStatus("Cancelled.");
            }
            catch (Exception ex)
            {
                HandleUnexpected("Load branches", ex);
            }
            finally
            {
                UpdateButtons();
            }

            if (cboBranch.SelectedItem != null)
            {
                LoadContents();
            }
        }

        private void FillBranches(IReadOnlyList<GitBranchInfo> branches, string preferred)
        {
            _suppressEvents = true;
            try
            {
                cboBranch.BeginUpdate();
                cboBranch.Items.Clear();
                cboBranch.Items.AddRange(branches.Cast<object>().ToArray());
                cboBranch.EndUpdate();
                GitBranchInfo select = branches.FirstOrDefault(b => string.Equals(b.Name, preferred, StringComparison.Ordinal))
                                       ?? branches.FirstOrDefault(b => b.IsDefault)
                                       ?? branches.FirstOrDefault();
                cboBranch.SelectedItem = select;
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private async void LoadContents()
        {
            RepositoryRequest request = GatherRequest();
            ValidationResult validation = _repositories.Validate(request, RepositoryOperation.LoadContents);
            if (!validation.IsValid)
            {
                ShowValidation(validation);
                return;
            }

            ShowBusyStatus("Loading " + request.Settings.FullName + " @ " + request.Settings.BranchName + "...");
            badgeStatus.SetStatus(new StatusDisplay("Loading...", BadgeKind.Accent));
            try
            {
                OperationResult<RepositorySnapshot> result;
                using (BeginOperation())
                {
                    result = await _repositories.LoadContentsAsync(request, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    ClearContents(null);
                    ShowError(result.Message, result.ErrorDetails);
                    return;
                }

                ShowSnapshot(result.Value, request.Settings.ScriptFolderPath);
                _status.SetStatus(string.Format(CultureInfo.CurrentCulture, "Loaded {0} @ {1} (commit {2}). Select the folder with the SQL scripts.",
                    result.Value.Repository.FullName, result.Value.Branch.Name, FormatHelper.ShortSha(result.Value.CommitSha)), BadgeKind.Success);
            }
            catch (OperationCanceledException)
            {
                _status.SetStatus("Cancelled.");
            }
            catch (Exception ex)
            {
                HandleUnexpected("Load branch contents", ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        private async void BtnUseRepository_Click(object sender, EventArgs e)
        {
            RepositoryRequest request = GatherRequest();
            if (string.IsNullOrWhiteSpace(request.Settings.ProfileName) && request.Settings.FullName != null)
            {
                _suppressEvents = true;
                txtProfileName.Text = request.Settings.FullName + " (" + request.Settings.BranchName + ")";
                _suppressEvents = false;
                request = GatherRequest();
            }

            ValidationResult validation = _repositories.Validate(request, RepositoryOperation.Save);
            ShowValidation(validation);
            if (!validation.IsValid)
            {
                return;
            }

            RepositoryFolder folder = _snapshot == null ? null : _snapshot.GetFolder(request.Settings.ScriptFolderPath);
            if (folder != null && folder.SqlFileCount == 0
                && !_dialogs.Confirm("Use repository", "The folder '" + RepositoryService.DisplayFolder(folder.Path) + "' contains no .sql files. Use it anyway?"))
            {
                return;
            }

            if (_snapshot != null && _snapshot.Truncated
                && !_dialogs.Confirm("Use repository", "GitHub returned only part of the repository tree (the repository is very large). Some scripts may be missing. Continue?"))
            {
                return;
            }

            try
            {
                UseRepositoryResult result;
                using (BeginOperation())
                {
                    result = await _repositories.UseRepositoryAsync(request, _snapshot, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    if (result.Validation != null)
                    {
                        ShowValidation(result.Validation);
                    }

                    _dialogs.ShowWarning("Use repository", result.Message);
                    return;
                }

                AfterActivated(result);
                await LoadProfilesAsync(result.Profile == null ? (int?)null : result.Profile.RepositoryProfileId);
                if (!string.IsNullOrEmpty(result.ProfileWarning))
                {
                    _dialogs.ShowWarning("Use repository", result.ProfileWarning);
                }
            }
            catch (Exception ex)
            {
                HandleUnexpected("Use repository", ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        private async void UseSelectedProfile()
        {
            var profile = lstProfiles.SelectedItem as RepositoryProfile;
            if (profile == null || _isBusy)
            {
                return;
            }

            LoadProfileIntoForm(profile);
            ShowBusyStatus("Refreshing " + profile.Settings.FullName + " @ " + profile.Settings.BranchName + "...");
            try
            {
                UseRepositoryResult result;
                using (BeginOperation())
                {
                    result = await _repositories.ActivateProfileAsync(profile.RepositoryProfileId, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (result.Succeeded)
                {
                    AfterActivated(result);
                    lstProfiles.Invalidate();
                    return;
                }

                if (result.TokenRequired)
                {
                    _dialogs.ShowInfo("Use repository", result.Message + (result.Hint == null ? string.Empty : "\r\n\r\n" + result.Hint));
                    txtToken.Focus();
                    return;
                }

                if (result.FolderMissing)
                {
                    _dialogs.ShowWarning("Use repository", result.Message);
                    LoadContents();
                    return;
                }

                ShowError(result.Message, result.Hint);
            }
            catch (Exception ex)
            {
                HandleUnexpected("Use repository", ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        private void AfterActivated(UseRepositoryResult result)
        {
            _suppressEvents = true;
            try
            {
                txtToken.Clear();
                if (result.Profile != null)
                {
                    _loadedProfile = result.Profile;
                    lblConfigTitle.Text = "Profile: " + result.Profile.ProfileName;
                }
            }
            finally
            {
                _suppressEvents = false;
            }

            _isDirty = false;
            UpdateTokenCue();
            if (result.Repository != null && result.Repository.Snapshot != null)
            {
                ShowSnapshot(result.Repository.Snapshot, result.Repository.Settings.ScriptFolderPath);
            }

            UpdateActiveBanner();
            _status.SetStatus(result.Message + (result.ProfileSaved ? " Selection saved." : string.Empty), BadgeKind.Success);
        }

        private async void BtnRefreshActive_Click(object sender, EventArgs e)
        {
            ShowBusyStatus("Refreshing the selected repository...");
            try
            {
                UseRepositoryResult result;
                using (BeginOperation())
                {
                    result = await _repositories.RefreshActiveAsync(_operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    if (result.FolderMissing)
                    {
                        _dialogs.ShowWarning("Refresh", result.Message);
                    }
                    else
                    {
                        ShowError(result.Message, result.Hint);
                    }

                    return;
                }

                RepositorySettings form = GatherSettings();
                if (string.Equals(form.FullName, result.Repository.FullName, StringComparison.OrdinalIgnoreCase))
                {
                    ShowSnapshot(result.Repository.Snapshot, result.Repository.Settings.ScriptFolderPath);
                }

                UpdateActiveBanner();
                _status.SetStatus(result.Message, result.CommitChanged ? BadgeKind.Warning : BadgeKind.Success);
                if (result.CommitChanged)
                {
                    _dialogs.ShowInfo("Refresh", "The branch has new commits since the last refresh.\r\n\r\n" + result.Message
                                                 + "\r\n\r\nDownload the scripts again before executing them.");
                }
            }
            catch (Exception ex)
            {
                HandleUnexpected("Refresh", ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        private void BtnClearSelection_Click(object sender, EventArgs e)
        {
            if (!_dialogs.Confirm("Clear selection", "Stop using the selected repository? Saved profiles are kept."))
            {
                return;
            }

            _repositories.ClearSelection();
            UpdateActiveBanner();
            UpdateButtons();
            lstProfiles.Invalidate();
            _status.SetStatus("Repository selection cleared.");
        }

        private void BtnCancel_Click(object sender, EventArgs e)
        {
            CancelOperation();
        }

        private void BtnNewProfile_Click(object sender, EventArgs e)
        {
            if (_isDirty && !_dialogs.Confirm("New selection", "Discard the changes you made to the current repository settings?"))
            {
                return;
            }

            _suppressEvents = true;
            lstProfiles.ClearSelected();
            _suppressEvents = false;
            ResetForm();
            txtRepositoryUrl.Focus();
        }

        private void BtnUseProfile_Click(object sender, EventArgs e)
        {
            UseSelectedProfile();
        }

        private void LstProfiles_DoubleClick(object sender, EventArgs e)
        {
            UseSelectedProfile();
        }

        private void LstProfiles_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                UseSelectedProfile();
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

            var profile = lstProfiles.SelectedItem as RepositoryProfile;
            if (profile != null && (_loadedProfile == null || _loadedProfile.RepositoryProfileId != profile.RepositoryProfileId))
            {
                if (_isDirty && !_dialogs.Confirm("Switch profile", "Discard the changes you made to the current repository settings?"))
                {
                    _suppressEvents = true;
                    SelectProfileInList(_loadedProfile == null ? (int?)null : _loadedProfile.RepositoryProfileId);
                    _suppressEvents = false;
                    return;
                }

                LoadProfileIntoForm(profile);
            }

            UpdateButtons();
        }

        private async void BtnDeleteProfile_Click(object sender, EventArgs e)
        {
            var profile = lstProfiles.SelectedItem as RepositoryProfile;
            if (profile == null || !_dialogs.Confirm("Delete profile", "Delete the saved repository '" + profile.ProfileName + "'? Its saved token is deleted too."))
            {
                return;
            }

            try
            {
                OperationResult result;
                using (BeginOperation())
                {
                    result = await _repositories.DeleteProfileAsync(profile.RepositoryProfileId, _operation.Token);
                }

                if (!result.Succeeded)
                {
                    _dialogs.ShowWarning("Delete profile", result.Message);
                }
                else
                {
                    _status.SetStatus("Repository profile '" + profile.ProfileName + "' deleted.");
                    if (_loadedProfile != null && _loadedProfile.RepositoryProfileId == profile.RepositoryProfileId)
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

        // ------------------------------------------------------------------ results and contents

        private void ShowTestResult(GitConnectionTestResult result)
        {
            var rows = new List<KeyValuePair<string, string>>();
            if (result.Succeeded)
            {
                badgeStatus.SetStatus(new StatusDisplay("Access OK", BadgeKind.Success));
                rows.Add(Row("Authenticated", result.AuthenticatedUser ?? "anonymous (no token)"));
                if (result.AuthenticatedUser != null)
                {
                    rows.Add(Row("Token scopes", string.IsNullOrEmpty(result.TokenScopes) ? "not reported (fine-grained token)" : result.TokenScopes));
                }

                if (result.RateLimit != null)
                {
                    rows.Add(Row("Rate limit", string.Format(CultureInfo.CurrentCulture, "{0:N0} of {1:N0} left{2}", result.RateLimit.Remaining, result.RateLimit.Limit,
                        result.RateLimit.ResetUtc.HasValue ? ", resets " + result.RateLimit.ResetUtc.Value.ToLocalTime().ToString("t", CultureInfo.CurrentCulture) : string.Empty)));
                }

                if (result.Repository != null)
                {
                    GitRepositoryInfo r = result.Repository;
                    rows.Add(Row("Repository", r.FullName + (r.IsArchived ? "  (archived)" : string.Empty)));
                    rows.Add(Row("Visibility", r.IsPrivate ? "Private" : "Public"));
                    rows.Add(Row("Default branch", r.DefaultBranch));
                    rows.Add(Row("Branches", result.Branches == null ? "-" : result.Branches.Count.ToString(CultureInfo.CurrentCulture)));
                    rows.Add(Row("Access", r.CanPush == true ? "read and write" : r.CanPull == true ? "read" : "read (public)"));
                    ShowVisibility(r);
                }

                rows.Add(Row("Duration", FormatHelper.FormatDuration(result.Duration)));
                ShowHint(null, BadgeKind.Neutral);
            }
            else
            {
                badgeStatus.SetStatus(result.WasCancelled ? new StatusDisplay("Cancelled", BadgeKind.Neutral) : new StatusDisplay("Failed", BadgeKind.Danger));
                rows.Add(Row("Problem", result.ErrorKind));
                if (result.StatusCode.HasValue)
                {
                    rows.Add(Row("HTTP status", result.StatusCode.Value.ToString(CultureInfo.InvariantCulture)));
                }

                rows.Add(Row("Duration", FormatHelper.FormatDuration(result.Duration)));
                ShowHint(result.ErrorMessage + (string.IsNullOrEmpty(result.ErrorHint) ? string.Empty : Environment.NewLine + result.ErrorHint), result.WasCancelled ? BadgeKind.Neutral : BadgeKind.Danger);
            }

            SetResultRows(rows);
        }

        private void ShowSnapshot(RepositorySnapshot snapshot, string folderToSelect)
        {
            _snapshot = snapshot;
            ShowVisibility(snapshot.Repository);
            badgeStatus.SetStatus(new StatusDisplay("Commit " + FormatHelper.ShortSha(snapshot.CommitSha), BadgeKind.Success));
            GitCommitInfo commit = snapshot.Commit ?? new GitCommitInfo();
            SetResultRows(new List<KeyValuePair<string, string>>
            {
                Row("Repository", snapshot.Repository.FullName + (snapshot.Repository.IsPrivate ? "  (private)" : "  (public)")),
                Row("Branch", snapshot.Branch.Name + (snapshot.Branch.IsDefault ? "  (default)" : string.Empty) + (snapshot.Branch.IsProtected ? "  · protected" : string.Empty)),
                Row("Commit", FormatHelper.ShortSha(snapshot.CommitSha) + "  " + commit.Title),
                Row("Author", (commit.AuthorName ?? "-") + (commit.AuthoredAtUtc.HasValue ? "  ·  " + commit.AuthoredAtUtc.Value.ToLocalTime().ToString("g", CultureInfo.CurrentCulture) : string.Empty)),
                Row("Contents", string.Format(CultureInfo.CurrentCulture, "{0:N0} entries, {1:N0} folders, {2:N0} .sql files",
                    snapshot.Entries.Count, snapshot.Folders.Count - 1, snapshot.Folders[0].SqlFileCount)),
                Row("Retrieved", snapshot.RetrievedUtc.ToLocalTime().ToString("T", CultureInfo.CurrentCulture))
            });

            var notes = new List<string>();
            if (snapshot.Truncated)
            {
                notes.Add("GitHub returned only part of this very large repository tree; some folders may be missing.");
            }

            if (snapshot.UnsafePaths.Count > 0)
            {
                notes.Add(snapshot.UnsafePaths.Count + " path(s) were ignored because they cannot be stored safely on Windows (e.g. '" + snapshot.UnsafePaths[0] + "').");
            }

            ShowHint(notes.Count == 0 ? null : string.Join(Environment.NewLine, notes), BadgeKind.Warning);
            BuildFolderTree(snapshot, folderToSelect);
        }

        private void BuildFolderTree(RepositorySnapshot snapshot, string folderToSelect)
        {
            tvFolders.BeginUpdate();
            try
            {
                tvFolders.Nodes.Clear();
                var nodes = new Dictionary<string, TreeNode>(StringComparer.Ordinal);
                foreach (RepositoryFolder folder in snapshot.Folders)
                {
                    string text = folder.Path.Length == 0 ? "/ (repository root)" : folder.Name;
                    if (folder.SqlFileCount > 0)
                    {
                        text += "   (" + folder.SqlFileCount.ToString(CultureInfo.CurrentCulture) + " .sql)";
                    }

                    var node = new TreeNode(text)
                    {
                        Tag = folder.Path,
                        ForeColor = folder.SqlFileCount > 0 ? AppTheme.TextPrimary : AppTheme.TextMuted,
                        ToolTipText = RepositoryService.DisplayFolder(folder.Path) + " - " + folder.SqlFileCount + " .sql file(s) including sub-folders, "
                                      + folder.DirectSqlFileCount + " directly in this folder"
                    };
                    nodes[folder.Path] = node;
                    TreeNode parent;
                    if (folder.ParentPath != null && nodes.TryGetValue(folder.ParentPath, out parent))
                    {
                        parent.Nodes.Add(node);
                    }
                    else
                    {
                        tvFolders.Nodes.Add(node);
                    }
                }

                foreach (TreeNode node in nodes.Values)
                {
                    var path = (string)node.Tag;
                    RepositoryFolder folder = snapshot.GetFolder(path);
                    if (folder != null && folder.SqlFileCount > 0 && node.Level < 4)
                    {
                        node.Expand();
                    }
                }

                string select = folderToSelect;
                if (select == null || !nodes.ContainsKey(select))
                {
                    RepositoryFolder suggestion = snapshot.Folders.FirstOrDefault(f => f.DirectSqlFileCount > 0);
                    select = suggestion == null ? string.Empty : suggestion.Path;
                }

                TreeNode selected;
                if (nodes.TryGetValue(select, out selected))
                {
                    tvFolders.SelectedNode = selected;
                    selected.EnsureVisible();
                    if (folderToSelect == null)
                    {
                        _suppressEvents = true;
                        txtScriptFolder.Text = select.Length == 0 ? RootFolderText : select;
                        _suppressEvents = false;
                    }
                }
            }
            finally
            {
                tvFolders.EndUpdate();
            }

            ShowFiles(GatherSettings().ScriptFolderPath);
            UpdateButtons();
        }

        private void ShowFiles(string folder)
        {
            dgvFiles.Rows.Clear();
            if (_snapshot == null || folder == null)
            {
                lblFilesSummary.Text = folder == null ? "Select the folder that contains the SQL scripts." : string.Empty;
                return;
            }

            if (!_snapshot.FolderExists(folder))
            {
                lblFilesSummary.ForeColor = AppTheme.GetBadgeForeColor(BadgeKind.Danger);
                lblFilesSummary.Text = "The folder '" + folder + "' does not exist on this branch.";
                return;
            }

            IReadOnlyList<GitTreeEntry> files = _snapshot.GetSqlFiles(folder);
            string prefix = folder.Length == 0 ? string.Empty : folder + "/";
            foreach (GitTreeEntry file in files.Take(MaxFileRows))
            {
                int row = dgvFiles.Rows.Add(file.Path.Substring(prefix.Length), FormatHelper.FormatBytes(file.Size));
                dgvFiles.Rows[row].Cells[colFilePath.Index].ToolTipText = file.Path + "\r\nBlob " + file.Sha;
            }

            long bytes = files.Sum(f => f.Size);
            lblFilesSummary.ForeColor = files.Count == 0 ? AppTheme.GetBadgeForeColor(BadgeKind.Warning) : AppTheme.TextSecondary;
            lblFilesSummary.Text = files.Count == 0
                ? "No .sql files in '" + RepositoryService.DisplayFolder(folder) + "' or its sub-folders."
                : string.Format(CultureInfo.CurrentCulture, "{0:N0} .sql file(s), {1} in '{2}'{3}", files.Count, FormatHelper.FormatBytes(bytes),
                    RepositoryService.DisplayFolder(folder), files.Count > MaxFileRows ? " (first " + MaxFileRows + " shown)" : string.Empty);
        }

        private void ClearContents(string message)
        {
            _snapshot = null;
            tvFolders.Nodes.Clear();
            dgvFiles.Rows.Clear();
            lblFilesSummary.Text = string.Empty;
            badgeStatus.SetStatus(new StatusDisplay("Not loaded", BadgeKind.Neutral));
            SetResultRows(new List<KeyValuePair<string, string>>());
            ShowHint(message, BadgeKind.Neutral);
            UpdateButtons();
        }

        private void ShowVisibility(GitRepositoryInfo repository)
        {
            badgeVisibility.Visible = repository != null;
            if (repository != null)
            {
                badgeVisibility.SetStatus(repository.IsPrivate ? new StatusDisplay("Private", BadgeKind.Accent) : new StatusDisplay("Public", BadgeKind.Info));
            }
        }

        private void ShowHint(string text, BadgeKind kind)
        {
            lblHint.Visible = !string.IsNullOrEmpty(text);
            lblHint.Text = text ?? string.Empty;
            lblHint.BackColor = kind == BadgeKind.Neutral ? AppTheme.SurfaceHover : AppTheme.GetBadgeBackColor(kind);
            lblHint.ForeColor = kind == BadgeKind.Neutral ? AppTheme.TextSecondary : AppTheme.GetBadgeForeColor(kind);
            lblHint.Height = string.IsNullOrEmpty(text) ? 0 : UiScale.Px(text.Length > 160 ? 92 : 60);
            toolTip.SetToolTip(lblHint, text);
        }

        private void ShowError(string message, string hint)
        {
            badgeStatus.SetStatus(new StatusDisplay("Failed", BadgeKind.Danger));
            ShowHint(message + (string.IsNullOrEmpty(hint) ? string.Empty : Environment.NewLine + hint), BadgeKind.Danger);
            _status.SetStatus(message, BadgeKind.Danger);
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
            int rowHeight = UiScale.Px(22);
            for (int i = 0; i < rows.Count; i++)
            {
                tlpResult.RowStyles.Add(new RowStyle(SizeType.Absolute, rowHeight));
                tlpResult.Controls.Add(new Label { Text = rows[i].Key, Dock = DockStyle.Fill, ForeColor = AppTheme.TextMuted, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0), UseMnemonic = false }, 0, i);
                var value = new Label { Text = rows[i].Value, Dock = DockStyle.Fill, ForeColor = AppTheme.TextPrimary, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Margin = new Padding(0), UseMnemonic = false };
                toolTip.SetToolTip(value, rows[i].Value);
                tlpResult.Controls.Add(value, 1, i);
            }

            tlpResult.Height = rows.Count * rowHeight + tlpResult.Padding.Vertical;
            tlpResult.ResumeLayout(true);
        }

        // ------------------------------------------------------------------ profiles

        private async void LoadProfilesSafe(int? selectId)
        {
            try
            {
                await LoadProfilesAsync(selectId);
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Repository profiles could not be loaded");
            }
        }

        private async Task LoadProfilesAsync(int? selectId)
        {
            _profilesLoaded = true;
            if (!_repositories.CanSaveProfiles)
            {
                lstProfiles.Items.Clear();
                SetProfilesMessage("Repository selections cannot be saved because the application database is not configured. You can still use a repository for this session.", BadgeKind.Warning);
                return;
            }

            OperationResult<IReadOnlyList<RepositoryProfile>> result = await _repositories.GetProfilesAsync(CancellationToken.None);
            if (IsDisposed)
            {
                return;
            }

            _suppressEvents = true;
            try
            {
                lstProfiles.BeginUpdate();
                lstProfiles.Items.Clear();
                if (result.Succeeded)
                {
                    foreach (RepositoryProfile profile in result.Value)
                    {
                        lstProfiles.Items.Add(profile);
                    }
                }

                lstProfiles.EndUpdate();
                SelectProfileInList(selectId ?? (_loadedProfile == null ? (int?)null : _loadedProfile.RepositoryProfileId));
            }
            finally
            {
                _suppressEvents = false;
            }

            if (!result.Succeeded)
            {
                SetProfilesMessage(result.Message, BadgeKind.Danger);
            }
            else
            {
                SetProfilesMessage(result.Value.Count == 0
                    ? "No saved repositories yet. Load a branch, pick the script folder and click Use Repository."
                    : "Select to edit. Double-click (or Enter) to use and refresh.", BadgeKind.Neutral);
            }

            UpdateButtons();
        }

        private void SelectProfileInList(int? profileId)
        {
            for (int i = 0; profileId.HasValue && i < lstProfiles.Items.Count; i++)
            {
                if (((RepositoryProfile)lstProfiles.Items[i]).RepositoryProfileId == profileId.Value)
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

            var profile = (RepositoryProfile)lstProfiles.Items[e.Index];
            Graphics g = e.Graphics;
            Rectangle bounds = e.Bounds;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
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

            ActiveRepository active = _activeRepository.Current;
            int left = bounds.Left + UiScale.Px(12);
            if (active != null && active.RepositoryProfileId == profile.RepositoryProfileId)
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var dot = new SolidBrush(AppTheme.Success))
                {
                    g.FillEllipse(dot, left, bounds.Top + UiScale.Px(12), UiScale.Px(8), UiScale.Px(8));
                }

                left += UiScale.Px(14);
            }

            const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            int width = bounds.Right - left - UiScale.Px(8);
            TextRenderer.DrawText(g, profile.ProfileName, AppTheme.SemiboldFont, new Rectangle(left, bounds.Top + UiScale.Px(6), width, UiScale.Px(18)), AppTheme.TextPrimary, flags);
            int textLeft = bounds.Left + UiScale.Px(12);
            int textWidth = bounds.Right - textLeft - UiScale.Px(8);
            TextRenderer.DrawText(g, profile.Settings.FullName + " @ " + profile.Settings.BranchName, AppTheme.SmallFont,
                new Rectangle(textLeft, bounds.Top + UiScale.Px(24), textWidth, UiScale.Px(14)), AppTheme.TextSecondary, flags);
            string detail = "folder " + RepositoryService.DisplayFolder(profile.Settings.ScriptFolderPath)
                            + (profile.LastCommitSha == null ? string.Empty : "  ·  " + FormatHelper.ShortSha(profile.LastCommitSha))
                            + (profile.HasSavedToken ? "  ·  token" : string.Empty);
            TextRenderer.DrawText(g, detail, AppTheme.SmallFont, new Rectangle(textLeft, bounds.Top + UiScale.Px(38), textWidth, UiScale.Px(14)), AppTheme.TextMuted, flags);
            using (var line = new Pen(AppTheme.Border))
            {
                g.DrawLine(line, bounds.Left, bounds.Bottom - 1, bounds.Right, bounds.Bottom - 1);
            }

            if ((e.State & DrawItemState.Focus) == DrawItemState.Focus && lstProfiles.Focused)
            {
                e.DrawFocusRectangle();
            }
        }

        // ------------------------------------------------------------------ banner

        private void UpdateActiveBanner()
        {
            ActiveRepository active = _activeRepository.Current;
            if (active == null)
            {
                badgeActive.SetStatus(new StatusDisplay("No repository", BadgeKind.Neutral));
                lblActiveText.Text = "No repository selected. Enter a GitHub repository, load a branch, pick the SQL script folder and click Use Repository.";
                cardBanner.AccentColor = AppTheme.Neutral;
            }
            else
            {
                badgeActive.SetStatus(new StatusDisplay("Selected", BadgeKind.Success));
                lblActiveText.Text = string.Format(CultureInfo.CurrentCulture, "{0} @ {1}   ·   folder '{2}'   ·   {3} SQL script(s)   ·   commit {4}   ·   refreshed {5:t}",
                    active.FullName, active.Settings.BranchName, RepositoryService.DisplayFolder(active.Settings.ScriptFolderPath), active.SqlFiles.Count,
                    FormatHelper.ShortSha(active.CommitSha), active.Snapshot.RetrievedUtc.ToLocalTime());
                cardBanner.AccentColor = AppTheme.Success;
            }

            toolTip.SetToolTip(lblActiveText, lblActiveText.Text);
        }

        private void ActiveRepository_Changed(object sender, EventArgs e)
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

        private void ShowBusyStatus(string message)
        {
            _status.SetStatus(message);
        }

        private IDisposable BeginOperation()
        {
            CancelOperation();
            _operation = new CancellationTokenSource();
            _isBusy = true;
            Cursor = Cursors.AppStarting;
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
            private RepositoryManagementForm _owner;

            public OperationScope(RepositoryManagementForm owner)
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
