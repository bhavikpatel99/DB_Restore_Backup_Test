using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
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
    /// Script Testing module (Phase 8): choose a test database (by default the copy restored with the tool), run test
    /// scripts with expected results, check the database objects and test stored procedures, and review detailed
    /// pass/fail results. Nothing runs without the user's click and confirmation.
    /// </summary>
    public partial class SqlScriptTestingForm : Form, IModulePage, IApplicationCloseGuard
    {
        private readonly ITestingService _testing;
        private readonly IActiveConnectionContext _activeConnection;
        private readonly INavigationService _navigation;
        private readonly IDialogService _dialogs;
        private readonly IStatusService _status;
        private readonly IAppLogger _logger;
        private readonly int _timeoutSeconds;
        private readonly HashSet<string> _checkedScripts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, ProcedureInputs> _procedureInputs = new Dictionary<string, ProcedureInputs>(StringComparer.OrdinalIgnoreCase);
        private readonly List<TestCaseOutcome> _results = new List<TestCaseOutcome>();

        private TestingTarget _target;
        private TestRunResult _currentRun;
        private IReadOnlyList<TestScriptItem> _scripts = new TestScriptItem[0];
        private IReadOnlyList<ProcedureInfo> _procedures = new ProcedureInfo[0];
        private string _proceduresDatabase;
        private string _loadedFingerprint;
        private bool _isBusy;
        private bool _isRunning;
        private bool _suppressEvents;
        private CancellationTokenSource _operation;

        private readonly RoleGate _gate;

        public SqlScriptTestingForm(
            ITestingService testing,
            IActiveConnectionContext activeConnection,
            INavigationService navigation,
            IDialogService dialogs,
            IStatusService status,
            IAppLogger logger,
            AppSettings settings,
            IAuthorizationService authorization)
        {
            _testing = testing;
            _activeConnection = activeConnection;
            _navigation = navigation;
            _dialogs = dialogs;
            _status = status;
            _logger = logger.ForContext<SqlScriptTestingForm>();
            _timeoutSeconds = settings == null || settings.DefaultCommandTimeoutSeconds <= 0 ? 300 : settings.DefaultCommandTimeoutSeconds;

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
                return;
            }

            if (_target == null || fingerprint != _loadedFingerprint)
            {
                LoadTarget(true);
            }
            else
            {
                LoadScripts();
            }
        }

        public bool CanNavigateAway()
        {
            // A running test continues in the background; its results stay on this page.
            return true;
        }

        public bool CanCloseApplication()
        {
            if (!_isRunning)
            {
                return true;
            }

            _dialogs.ShowWarning("Script Testing", "Tests are running. Stop them on the Script Testing page, or wait until they have finished, before closing the application.");
            return false;
        }

        // ------------------------------------------------------------------ setup

        private void ApplyTheme()
        {
            AutoScrollMinSize = new Size(UiScale.Px(1000), UiScale.Px(680));
            BackColor = tlpRoot.BackColor = tlpMain.BackColor = tlpLeft.BackColor = flpRun.BackColor = AppTheme.ContentBackground;
            lblTargetTitle.Font = lblResultsTitle.Font = AppTheme.HeadingFont;
            lblTargetTitle.ForeColor = lblResultsTitle.ForeColor = lblSummary.ForeColor = AppTheme.TextPrimary;
            lblBannerTitle.Font = AppTheme.SemiboldFont;
            lblBannerTitle.ForeColor = AppTheme.TextPrimary;
            lblBannerDetail.ForeColor = lblDbInfo.ForeColor = lblProgress.ForeColor = lblResultsNote.ForeColor = lblProcedureNote.ForeColor = AppTheme.TextSecondary;
            lblObjectsHint.ForeColor = lblModulesHint.ForeColor = lblReferencesHint.ForeColor = lblProcedureHelp.ForeColor = AppTheme.TextMuted;
            foreach (Label caption in new[] { lblDatabase, lblIsolation, lblRuns })
            {
                caption.ForeColor = AppTheme.TextSecondary;
            }

            ThemeHelper.StylePrimaryButton(btnRunSelected);
            ThemeHelper.StylePrimaryButton(btnRunAll);
            foreach (Button button in new[] { btnRefresh, btnSelectAll, btnAddFiles, btnReloadScripts, btnLoadProcedures, btnStop })
            {
                ThemeHelper.StyleSecondaryButton(button);
            }

            foreach (DataGridView grid in new[] { dgvScripts, dgvProcedures, dgvResults })
            {
                ThemeHelper.StyleGrid(grid);
            }

            dgvScripts.ReadOnly = dgvProcedures.ReadOnly = false;
            dgvScripts.RowTemplate.Height = dgvProcedures.RowTemplate.Height = UiScale.Px(26);
            dgvResults.RowTemplate.Height = UiScale.Px(26);
            colScriptNotes.DefaultCellStyle.ForeColor = colCategory.DefaultCellStyle.ForeColor = AppTheme.TextSecondary;
            colScriptNotes.DefaultCellStyle.Font = colProcArgs.DefaultCellStyle.Font = AppTheme.SmallFont;
            colCases.DefaultCellStyle.Alignment = colDuration.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            colProcRows.DefaultCellStyle.Alignment = colProcReturn.DefaultCellStyle.Alignment = colProcError.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            colStatus.DefaultCellStyle.Font = AppTheme.SmallBoldFont;
            rtbDetails.BackColor = AppTheme.Surface;
            tabScripts.BackColor = tabObjects.BackColor = tabProcedures.BackColor = AppTheme.Surface;
            cardResults.BackColor = AppTheme.Surface;

            toolTip.SetToolTip(cboDatabase, "The database the tests run against. A copy restored with the tool (Database Restore) is proposed first.");
            toolTip.SetToolTip(rbRollBack, "Each test script and procedure test runs in a transaction that is rolled back afterwards: the test database is not changed.");
            toolTip.SetToolTip(rbCommit, "Test scripts keep their changes (needs an extra confirmation; never for production databases). Procedure tests are always rolled back.");
            toolTip.SetToolTip(chkTestOnly, "Show only test scripts: files in a test/tests folder, with \"test\" in the name, or with -- @test / -- @expect lines");
            toolTip.SetToolTip(btnAddFiles, "Add .sql test files from this computer (kept until the application is closed)");
            toolTip.SetToolTip(btnRunSelected, "Run the ticked test scripts, the ticked database checks and the ticked procedure tests");
            toolTip.SetToolTip(btnRunAll, "Run every test script, all database object checks and the ticked procedure tests");
            toolTip.SetToolTip(colScript.DataGridView, "In a test script, \"-- @test name\" starts a test and \"-- @expect ...\" states the expected result:\r\n" + TestScriptParser.Syntax);
            toolTip.SetToolTip(cboRuns, "Show the results of an earlier test run (recorded in the application database)");
        }

        // ------------------------------------------------------------------ loading

        private async void LoadTarget(bool announce)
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
                OperationResult<TestingTarget> result;
                using (BeginOperation(announce ? "Reading the databases of the server..." : null))
                {
                    result = await _testing.LoadAsync(_operation.Token);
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
                    _status.SetStatus(string.Format(CultureInfo.CurrentCulture, "{0} database(s) on {1} can be tested{2}.", result.Value.Databases.Count, result.Value.ServerName,
                        SelectedDatabase() == null ? string.Empty : "; proposed: " + SelectedDatabase().Name));
                }

                LoadScripts();
                LoadRuns(null);
            }
            catch (OperationCanceledException)
            {
                // Page closed or reloaded.
            }
            catch (Exception ex)
            {
                HandleUnexpected("Load test databases", ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        private void Bind(TestingTarget target)
        {
            string previous = SelectedDatabase() == null ? null : SelectedDatabase().Name;
            bool serverChanged = _target == null || !string.Equals(_target.ServerName, target.ServerName, StringComparison.OrdinalIgnoreCase);
            _target = target;
            _loadedFingerprint = CurrentFingerprint();
            btnRefresh.Text = "&Refresh";
            _suppressEvents = true;
            try
            {
                cboDatabase.Items.Clear();
                foreach (TestDatabaseItem database in target.Databases)
                {
                    cboDatabase.Items.Add(database);
                }

                string wanted = !serverChanged && previous != null ? previous : target.DefaultDatabase;
                cboDatabase.SelectedItem = target.Databases.FirstOrDefault(d => string.Equals(d.Name, wanted, StringComparison.OrdinalIgnoreCase))
                                           ?? target.Databases.FirstOrDefault(d => string.Equals(d.Name, target.DefaultDatabase, StringComparison.OrdinalIgnoreCase));
            }
            finally
            {
                _suppressEvents = false;
            }

            ShowDatabase();
            if (serverChanged)
            {
                _currentRun = null;
                _results.Clear();
                ShowResults(null);
            }
        }

        private void ShowDatabase()
        {
            TestDatabaseItem database = SelectedDatabase();
            string server = _target == null ? "?" : _target.ServerName;
            if (database == null)
            {
                badgeTarget.SetStatus(new StatusDisplay("No database", BadgeKind.Neutral));
                cardBanner.AccentColor = AppTheme.Neutral;
                lblBannerTitle.Text = "Testing on " + server;
                lblBannerDetail.Text = "No database that tests can run against is visible on this server.";
                lblDbInfo.Text = string.Empty;
                return;
            }

            bool restored = database.LastRestore != null || database.RestoredThisSession;
            BadgeKind kind = database.IsProduction ? BadgeKind.Danger : restored ? BadgeKind.Success : BadgeKind.Warning;
            badgeTarget.SetStatus(new StatusDisplay(database.IsProduction ? "PRODUCTION" : restored ? "Test copy" : "Test database", kind));
            cardBanner.AccentColor = AppTheme.GetSolidColor(kind);
            lblBannerTitle.Text = "Testing " + server + " / " + database.Name;
            lblBannerDetail.Text = database.IsProduction
                ? "Production database: destructive test scripts and procedure tests are not run, and every change is rolled back. Restore a test copy to test freely."
                : "Test scripts and procedure tests run in transactions that are rolled back unless you choose to keep the changes. Database checks only read metadata.";
            toolTip.SetToolTip(lblBannerDetail, lblBannerDetail.Text);

            var info = new List<string>();
            if (database.IsProduction)
            {
                info.Add("PRODUCTION: " + database.ProductionReason);
            }

            if (database.LastRestore != null)
            {
                info.Add(string.Format(CultureInfo.CurrentCulture, "Restored with the tool{0} on {1:g} from {2}{3}.",
                    database.RestoredThisSession ? " in this session" : string.Empty, database.LastRestore.StartedUtc.ToLocalTime(),
                    database.LastRestore.SourceDatabaseName ?? "a backup", database.LastRestore.SourceServerName == null ? string.Empty : " (" + database.LastRestore.SourceServerName + ")"));
            }
            else if (database.RestoredThisSession)
            {
                info.Add("Restored with the tool in this session.");
            }
            else if (!database.IsProduction)
            {
                info.Add("Not restored with this tool" + (_target.RestoreHistoryNote == null ? "." : " (" + _target.RestoreHistoryNote + ")"));
            }

            if (database.IsConnected)
            {
                info.Add("The database of the active connection.");
            }

            if (!database.IsOnline)
            {
                info.Insert(0, (database.State ?? "?").ToUpperInvariant() + ": tests need an online database.");
            }

            lblDbInfo.Text = string.Join("  ", info);
            lblDbInfo.ForeColor = database.IsProduction || !database.IsOnline ? AppTheme.Danger : AppTheme.TextSecondary;
            toolTip.SetToolTip(lblDbInfo, lblDbInfo.Text);

            _suppressEvents = true;
            if (database.IsProduction)
            {
                rbRollBack.Checked = true;
            }

            rbCommit.Enabled = !database.IsProduction;
            _suppressEvents = false;

            if (!string.Equals(_proceduresDatabase, database.Name, StringComparison.OrdinalIgnoreCase))
            {
                dgvProcedures.Rows.Clear();
                _procedures = new ProcedureInfo[0];
                _proceduresDatabase = null;
                lblProcedureNote.Text = "Load the procedures of " + database.Name + ".";
                if (tabTests.SelectedTab == tabProcedures)
                {
                    LoadProcedures();
                }
            }
        }

        private void ShowNotConnected()
        {
            _target = null;
            badgeTarget.SetStatus(new StatusDisplay("Not connected", BadgeKind.Neutral));
            cardBanner.AccentColor = AppTheme.Neutral;
            lblBannerTitle.Text = "No database connection";
            lblBannerDetail.Text = "Tests run on the server of the active connection. Connect in Database Connections first.";
            btnRefresh.Text = "Connect...";
            cboDatabase.Items.Clear();
            lblDbInfo.Text = string.Empty;
            dgvProcedures.Rows.Clear();
            _procedures = new ProcedureInfo[0];
            _proceduresDatabase = null;
            cboRuns.Items.Clear();
            UpdateButtons();
        }

        private async void LoadScripts()
        {
            try
            {
                _scripts = await _testing.ListScriptsAsync(CancellationToken.None);
                if (IsDisposed)
                {
                    return;
                }

                BindScripts();
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Listing the test scripts failed");
                _status.SetStatus("The test scripts could not be listed: " + ex.Message, BadgeKind.Warning);
            }
        }

        private void BindScripts()
        {
            _suppressEvents = true;
            try
            {
                dgvScripts.Rows.Clear();
                foreach (TestScriptItem script in _scripts.Where(s => !chkTestOnly.Checked || s.IsTestScript))
                {
                    string notes = script.Problem
                                   ?? (script.Source == TestScriptSource.Local ? "Local file" : script.IsTestScript ? null : "Not a test script")
                                   ?? (script.ExpectationCount > 0 ? script.ExpectationCount + " expectation(s)" : "No @expect: must complete without errors");
                    int index = dgvScripts.Rows.Add(_checkedScripts.Contains(script.Path), script.Source == TestScriptSource.Local ? script.FileName : script.Path,
                        Math.Max(1, script.CaseCount).ToString(CultureInfo.CurrentCulture), notes);
                    DataGridViewRow row = dgvScripts.Rows[index];
                    row.Tag = script;
                    row.Cells[colScript.Index].ToolTipText = script.LocalPath;
                    if (script.Problem != null)
                    {
                        row.Cells[colScriptNotes.Index].Style.ForeColor = row.Cells[colScriptNotes.Index].Style.SelectionForeColor = AppTheme.Danger;
                    }
                }
            }
            finally
            {
                _suppressEvents = false;
            }

            int tests = _scripts.Count(s => s.IsTestScript);
            tabScripts.Text = string.Format(CultureInfo.CurrentCulture, "Test scripts ({0})", tests);
            UpdateButtons();
        }

        private async void LoadRuns(Guid? select)
        {
            try
            {
                string database = SelectedDatabase() == null ? null : SelectedDatabase().Name;
                OperationResult<IReadOnlyList<TestRunRecord>> runs = await _testing.ListRunsAsync(database, CancellationToken.None);
                if (IsDisposed)
                {
                    return;
                }

                cboRuns.Items.Clear();
                if (!runs.Succeeded)
                {
                    cboRuns.Enabled = false;
                    toolTip.SetToolTip(cboRuns, runs.Message);
                    return;
                }

                foreach (TestRunRecord run in runs.Value)
                {
                    cboRuns.Items.Add(new RunItem(run));
                }

                cboRuns.Enabled = cboRuns.Items.Count > 0;
                if (select.HasValue)
                {
                    cboRuns.SelectedItem = cboRuns.Items.Cast<RunItem>().FirstOrDefault(i => i.Run.TestRunId == select.Value);
                }
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Listing test runs failed");
            }
        }

        // ------------------------------------------------------------------ inputs

        private void CboDatabase_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!_suppressEvents)
            {
                ShowDatabase();
                LoadRuns(null);
                UpdateButtons();
            }
        }

        private void Isolation_CheckedChanged(object sender, EventArgs e)
        {
            UpdateButtons();
        }

        private void ChkTestOnly_CheckedChanged(object sender, EventArgs e)
        {
            if (!_suppressEvents)
            {
                BindScripts();
            }
        }

        private void Objects_CheckedChanged(object sender, EventArgs e)
        {
            UpdateButtons();
        }

        private void Grid_CurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            var grid = (DataGridView)sender;
            if (grid.IsCurrentCellDirty && grid.CurrentCell is DataGridViewCheckBoxCell)
            {
                grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        }

        private void DgvScripts_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (_suppressEvents || e.RowIndex < 0 || e.ColumnIndex != colRun.Index)
            {
                return;
            }

            var script = dgvScripts.Rows[e.RowIndex].Tag as TestScriptItem;
            if (script == null)
            {
                return;
            }

            if (true.Equals(dgvScripts.Rows[e.RowIndex].Cells[colRun.Index].Value))
            {
                _checkedScripts.Add(script.Path);
            }
            else
            {
                _checkedScripts.Remove(script.Path);
            }

            UpdateButtons();
        }

        private void BtnSelectAll_Click(object sender, EventArgs e)
        {
            List<TestScriptItem> visible = dgvScripts.Rows.Cast<DataGridViewRow>().Select(r => r.Tag as TestScriptItem).Where(s => s != null).ToList();
            bool all = visible.All(s => _checkedScripts.Contains(s.Path));
            foreach (TestScriptItem script in visible)
            {
                if (all)
                {
                    _checkedScripts.Remove(script.Path);
                }
                else
                {
                    _checkedScripts.Add(script.Path);
                }
            }

            BindScripts();
        }

        private void BtnAddFiles_Click(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog { Title = "Add test scripts", Filter = "SQL scripts (*.sql)|*.sql", Multiselect = true, CheckFileExists = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                IReadOnlyList<string> problems = _testing.AddLocalScripts(dialog.FileNames);
                foreach (string file in dialog.FileNames)
                {
                    _checkedScripts.Add(System.IO.Path.GetFullPath(file));
                }

                if (problems.Count > 0)
                {
                    _dialogs.ShowWarning("Add test scripts", string.Join(Environment.NewLine, problems));
                }

                LoadScripts();
            }
        }

        private void BtnReloadScripts_Click(object sender, EventArgs e)
        {
            LoadScripts();
        }

        private void TabTests_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (tabTests.SelectedTab == tabProcedures && _proceduresDatabase == null && SelectedDatabase() != null && !_isBusy)
            {
                LoadProcedures();
            }
        }

        private void BtnLoadProcedures_Click(object sender, EventArgs e)
        {
            LoadProcedures();
        }

        private async void LoadProcedures()
        {
            TestDatabaseItem database = SelectedDatabase();
            if (database == null || _isBusy)
            {
                return;
            }

            try
            {
                OperationResult<IReadOnlyList<ProcedureInfo>> result;
                using (BeginOperation("Reading the stored procedures of " + database.Name + "..."))
                {
                    result = await _testing.ListProceduresAsync(database.Name, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    lblProcedureNote.Text = result.Message;
                    return;
                }

                _procedures = result.Value;
                _proceduresDatabase = database.Name;
                BindProcedures();
                _status.SetStatus(_procedures.Count + " stored procedure(s) in " + database.Name + ".");
            }
            catch (OperationCanceledException)
            {
                // Reloaded.
            }
            catch (Exception ex)
            {
                HandleUnexpected("Load stored procedures", ex);
            }
        }

        private void BindProcedures()
        {
            _suppressEvents = true;
            try
            {
                dgvProcedures.Rows.Clear();
                foreach (ProcedureInfo procedure in _procedures)
                {
                    ProcedureInputs inputs;
                    if (!_procedureInputs.TryGetValue(Key(procedure), out inputs))
                    {
                        inputs = new ProcedureInputs();
                    }

                    string parameters = procedure.Parameters.Count == 0 ? "(none)"
                        : string.Join(", ", procedure.Parameters.Select(p => p.Name + " " + p.TypeName + (p.IsOutput ? " OUTPUT" : string.Empty)
                                                                             + (p.IsReadOnly ? " READONLY" : string.Empty) + (p.IsRequired ? " *" : string.Empty)));
                    int index = dgvProcedures.Rows.Add(inputs.Run, procedure.FullName, inputs.Arguments, inputs.Rows, inputs.ReturnValue, inputs.Error);
                    DataGridViewRow row = dgvProcedures.Rows[index];
                    row.Tag = procedure;
                    row.Cells[colProcName.Index].ToolTipText = parameters + (procedure.Parameters.Any(p => p.IsRequired) ? "\r\n* needs a value" : string.Empty)
                                                                 + (procedure.DefinitionHidden ? "\r\nThe definition is not readable: defaults are unknown." : string.Empty);
                }
            }
            finally
            {
                _suppressEvents = false;
            }

            lblProcedureNote.Text = _procedures.Count == 0 ? "No stored procedures in " + _proceduresDatabase + "." : _procedures.Count + " procedure(s) in " + _proceduresDatabase + "; * = needs a value.";
            tabProcedures.Text = string.Format(CultureInfo.CurrentCulture, "Stored procedures ({0})", _procedureInputs.Count(p => p.Value.Run && _procedures.Any(x => Key(x) == p.Key)));
            ShowProcedureHelp();
            UpdateButtons();
        }

        private const string ProcedureSyntax = "Arguments: @Id = 5, @Name = N'Ann', @Day = '2026-01-01', @Flag = NULL. Optional: expected rows of the last result set, "
                                               + "RETURN value, or the error number the call must raise (0 = any). Each call runs in a transaction that is rolled back.";

        private void DgvProcedures_SelectionChanged(object sender, EventArgs e)
        {
            ShowProcedureHelp();
        }

        private void ShowProcedureHelp()
        {
            var procedure = dgvProcedures.CurrentRow == null ? null : dgvProcedures.CurrentRow.Tag as ProcedureInfo;
            if (procedure == null)
            {
                lblProcedureHelp.Text = ProcedureSyntax;
                return;
            }

            string parameters = procedure.Parameters.Count == 0 ? "no parameters"
                : string.Join(", ", procedure.Parameters.Select(p => p.Name + " " + p.TypeName + (p.IsOutput ? " OUTPUT" : string.Empty) + (p.IsReadOnly ? " READONLY" : string.Empty)
                                                                     + (p.HasDefault == true ? " = default" : string.Empty) + (p.IsRequired ? " (required)" : string.Empty)));
            lblProcedureHelp.Text = procedure.FullName + ": " + parameters + (procedure.DefinitionHidden ? ". The definition is not readable: defaults are unknown." : ".")
                                    + Environment.NewLine + ProcedureSyntax;
        }

        private void DgvProcedures_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (_suppressEvents || e.RowIndex < 0)
            {
                return;
            }

            DataGridViewRow row = dgvProcedures.Rows[e.RowIndex];
            var procedure = row.Tag as ProcedureInfo;
            if (procedure == null)
            {
                return;
            }

            _procedureInputs[Key(procedure)] = new ProcedureInputs
            {
                Run = true.Equals(row.Cells[colProcRun.Index].Value),
                Arguments = CellText(row.Cells[colProcArgs.Index].Value),
                Rows = CellText(row.Cells[colProcRows.Index].Value),
                ReturnValue = CellText(row.Cells[colProcReturn.Index].Value),
                Error = CellText(row.Cells[colProcError.Index].Value)
            };
            if (e.ColumnIndex != colProcRun.Index && !true.Equals(row.Cells[colProcRun.Index].Value) && !string.IsNullOrWhiteSpace(CellText(row.Cells[e.ColumnIndex].Value)))
            {
                _suppressEvents = true;
                row.Cells[colProcRun.Index].Value = true;
                _suppressEvents = false;
                _procedureInputs[Key(procedure)].Run = true;
            }

            tabProcedures.Text = string.Format(CultureInfo.CurrentCulture, "Stored procedures ({0})", _procedureInputs.Count(p => p.Value.Run && _procedures.Any(x => Key(x) == p.Key)));
            UpdateButtons();
        }

        private static string Key(ProcedureInfo procedure)
        {
            return procedure.FullName;
        }

        private static string CellText(object value)
        {
            string text = Convert.ToString(value, CultureInfo.CurrentCulture);
            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }

        // ------------------------------------------------------------------ run

        private void BtnRunSelected_Click(object sender, EventArgs e)
        {
            Run(ExecutionRunMode.RunSelected);
        }

        private void BtnRunAll_Click(object sender, EventArgs e)
        {
            Run(ExecutionRunMode.RunAll);
        }

        private async void Run(ExecutionRunMode mode)
        {
            TestDatabaseItem database = SelectedDatabase();
            if (_isBusy || database == null)
            {
                return;
            }

            dgvProcedures.EndEdit();
            string problem;
            List<ProcedureTestDefinition> procedureTests = BuildProcedureTests(out problem);
            if (problem != null)
            {
                _dialogs.ShowWarning("Script Testing", problem);
                return;
            }

            var request = new TestRunRequest
            {
                DatabaseName = database.Name,
                Mode = mode,
                ScriptPaths = _checkedScripts.ToList(),
                CheckObjects = mode == ExecutionRunMode.RunAll || chkObjects.Checked,
                CheckModules = mode == ExecutionRunMode.RunAll || chkModules.Checked,
                CheckReferences = mode == ExecutionRunMode.RunAll || chkReferences.Checked,
                ProcedureTests = procedureTests,
                Isolation = rbCommit.Checked ? TestIsolationMode.Commit : TestIsolationMode.RollBack,
                CommandTimeoutSeconds = _timeoutSeconds
            };

            try
            {
                OperationResult<TestPlan> prepared;
                using (BeginOperation("Reading and checking the tests..."))
                {
                    prepared = await _testing.PrepareAsync(request, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!prepared.Succeeded)
                {
                    _status.SetStatus(prepared.Message, BadgeKind.Warning);
                    _dialogs.ShowWarning("Script Testing", prepared.Message);
                    return;
                }

                TestPlan plan = prepared.Value;
                if (!_dialogs.Confirm("Script Testing", BuildQuestion(plan)))
                {
                    _status.SetStatus("Test run not started.");
                    return;
                }

                var confirmation = new TestConfirmation();
                if (plan.RequiresCommitConfirmation)
                {
                    confirmation.ConfirmCommit = _dialogs.Confirm("Script Testing", "Keep the changes made by the test scripts in " + plan.DatabaseName + "?\r\n\r\n"
                                                                                       + "They are not rolled back afterwards. Choose No to cancel, or select \"Roll back all changes\".");
                    if (!confirmation.ConfirmCommit)
                    {
                        _status.SetStatus("Test run not started.");
                        return;
                    }
                }

                await RunPlanAsync(plan, confirmation);
            }
            catch (OperationCanceledException)
            {
                // Page closed.
            }
            catch (Exception ex)
            {
                HandleUnexpected("Run tests", ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        private List<ProcedureTestDefinition> BuildProcedureTests(out string problem)
        {
            problem = null;
            var tests = new List<ProcedureTestDefinition>();
            foreach (ProcedureInfo procedure in _procedures)
            {
                ProcedureInputs inputs;
                if (!_procedureInputs.TryGetValue(Key(procedure), out inputs) || !inputs.Run)
                {
                    continue;
                }

                long rows;
                int returnValue, error;
                if (inputs.Rows != null && !long.TryParse(inputs.Rows, NumberStyles.None, CultureInfo.InvariantCulture, out rows)
                    || inputs.ReturnValue != null && !int.TryParse(inputs.ReturnValue, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out returnValue)
                    || inputs.Error != null && !int.TryParse(inputs.Error, NumberStyles.None, CultureInfo.InvariantCulture, out error))
                {
                    problem = procedure.FullName + ": Rows, Return and Error must be whole numbers (or empty).";
                    return null;
                }

                tests.Add(new ProcedureTestDefinition
                {
                    Procedure = procedure,
                    Arguments = inputs.Arguments,
                    ExpectedRows = inputs.Rows == null ? (long?)null : long.Parse(inputs.Rows, CultureInfo.InvariantCulture),
                    ExpectedReturnValue = inputs.ReturnValue == null ? (int?)null : int.Parse(inputs.ReturnValue, CultureInfo.InvariantCulture),
                    ExpectedError = inputs.Error == null ? (int?)null : int.Parse(inputs.Error, CultureInfo.InvariantCulture)
                });
            }

            return tests;
        }

        private static string BuildQuestion(TestPlan plan)
        {
            var text = new StringBuilder();
            text.AppendFormat(CultureInfo.CurrentCulture, "Run tests against {0} / {1}{2}?", plan.ServerName, plan.DatabaseName, plan.IsProduction ? " (PRODUCTION)" : string.Empty).AppendLine().AppendLine();
            int runnable = plan.Scripts.Count(s => s.SkipReason == null);
            text.AppendFormat(CultureInfo.CurrentCulture, "  Test scripts: {0} ({1} test(s)){2}", runnable, plan.Scripts.Where(s => s.SkipReason == null).Sum(s => s.TestCount),
                plan.Scripts.Count > runnable ? ", " + (plan.Scripts.Count - runnable) + " skipped" : string.Empty).AppendLine();
            var checks = new List<string>();
            if (plan.Request.CheckObjects)
            {
                checks.Add(plan.ExpectedObjects.Count + " expected object(s)");
            }

            if (plan.Request.CheckModules)
            {
                checks.Add("modules compile");
            }

            if (plan.Request.CheckReferences)
            {
                checks.Add("references");
            }

            text.Append("  Database checks: ").AppendLine(checks.Count == 0 ? "none" : string.Join(", ", checks));
            int procedures = plan.ProcedureTests.Count(p => p.SkipReason == null);
            text.AppendFormat(CultureInfo.CurrentCulture, "  Procedure tests: {0}{1}", procedures, plan.ProcedureTests.Count > procedures ? " (" + (plan.ProcedureTests.Count - procedures) + " skipped)" : string.Empty).AppendLine();
            text.Append("  Changes: ").AppendLine(plan.Isolation == TestIsolationMode.RollBack ? "rolled back" : "KEPT (test scripts)");
            if (plan.RestoreDescription != null)
            {
                text.Append("  Database: ").AppendLine(plan.RestoreDescription);
            }

            foreach (string warning in plan.Warnings.Concat(plan.Scripts.SelectMany(s => s.Warnings.Select(w => s.Item.FileName + ": " + w))).Take(6))
            {
                text.AppendLine().Append("! ").Append(warning);
            }

            return text.ToString();
        }

        private async System.Threading.Tasks.Task RunPlanAsync(TestPlan plan, TestConfirmation confirmation)
        {
            _currentRun = null;
            _results.Clear();
            ShowResults(null);
            cboRuns.SelectedItem = null;
            TestRunResult result;
            using (BeginOperation("Testing " + plan.DatabaseName + "..."))
            {
                _isRunning = true;
                UpdateButtons();
                pbTests.Visible = true;
                pbTests.Value = 0;
                lblSummary.Text = "Running...";
                lblSummary.ForeColor = AppTheme.TextPrimary;
                try
                {
                    result = await _testing.RunAsync(plan, confirmation, new Progress<TestProgress>(OnProgress), _operation.Token);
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

            pbTests.Visible = false;
            lblProgress.Text = string.Empty;
            if (result.Results.Count == 0 && result.Log.Count <= 1)
            {
                _status.SetStatus(result.Message, BadgeKind.Warning);
                _dialogs.ShowWarning("Script Testing", result.Message);
                lblSummary.Text = "Not started: " + result.Message;
                return;
            }

            _results.Clear();
            _results.AddRange(result.Results);
            _currentRun = result;
            ShowResults(result);
            BadgeKind kind = KindOf(result.Status);
            _status.SetStatus(result.Message, kind);
            if (result.HistoryError != null)
            {
                lblResultsNote.Text = result.HistoryError;
            }

            LoadRuns(result.HistorySaved ? result.TestRunId : (Guid?)null);
        }

        private void OnProgress(TestProgress progress)
        {
            if (IsDisposed)
            {
                return;
            }

            if (progress.Total > 0)
            {
                pbTests.Value = Math.Max(0, Math.Min(100, progress.Completed * 100 / progress.Total));
            }

            if (progress.Message != null)
            {
                lblProgress.Text = progress.Message;
            }

            if (progress.Result != null)
            {
                _results.Add(progress.Result);
                if (chkShowPassed.Checked || progress.Result.Status != TestStatus.Passed)
                {
                    AddResultRow(progress.Result);
                }

                ShowCounts(null);
            }
        }

        private void BtnStop_Click(object sender, EventArgs e)
        {
            if (_isRunning && _dialogs.Confirm("Script Testing", "Stop the tests?\r\n\r\nThe running test is cancelled and its transaction rolled back; the remaining tests are skipped."))
            {
                if (_isRunning)
                {
                    _status.SetStatus("Stopping the tests...", BadgeKind.Warning);
                    CancelOperation();
                    btnStop.Enabled = false;
                }
            }
        }

        private void BtnRefresh_Click(object sender, EventArgs e)
        {
            if (!_activeConnection.IsConnected)
            {
                _navigation.NavigateTo(AppModule.DatabaseConnections);
                return;
            }

            LoadTarget(true);
        }

        // ------------------------------------------------------------------ results

        private void ShowResults(TestRunResult run)
        {
            dgvResults.Rows.Clear();
            foreach (TestCaseOutcome outcome in _results.Where(r => chkShowPassed.Checked || r.Status != TestStatus.Passed))
            {
                AddResultRow(outcome);
            }

            ShowCounts(run);
            ShowDetails();
        }

        private void AddResultRow(TestCaseOutcome outcome)
        {
            int index = dgvResults.Rows.Add(StatusText(outcome.Status), CategoryText(outcome.Category), outcome.Name, outcome.Expected, outcome.Actual,
                outcome.Duration > TimeSpan.Zero ? FormatHelper.FormatDuration(outcome.Duration) : string.Empty);
            DataGridViewRow row = dgvResults.Rows[index];
            row.Tag = outcome;
            row.Cells[colTest.Index].ToolTipText = outcome.Name + (outcome.ScriptPath == null ? string.Empty : "\r\n" + outcome.ScriptPath);
            row.Cells[colActual.Index].ToolTipText = outcome.Actual;
        }

        private void ShowCounts(TestRunResult run)
        {
            int passed = _results.Count(r => r.Status == TestStatus.Passed);
            int failed = _results.Count(r => r.Status == TestStatus.Failed);
            int warnings = _results.Count(r => r.Status == TestStatus.Warning);
            int skipped = _results.Count(r => r.Status == TestStatus.Skipped);
            string counts = string.Format(CultureInfo.CurrentCulture, "{0} passed  ·  {1} failed  ·  {2} warning(s)  ·  {3} skipped", passed, failed, warnings, skipped);
            if (run != null)
            {
                lblSummary.Text = TestingService.Describe(run.Status) + "   " + counts + "   (" + FormatHelper.FormatDuration(run.Duration) + ")";
                lblSummary.ForeColor = AppTheme.GetBadgeForeColor(KindOf(run.Status));
            }
            else if (_results.Count == 0)
            {
                lblSummary.Text = _isRunning ? "Running..." : "No tests run yet.";
                lblSummary.ForeColor = AppTheme.TextSecondary;
            }
            else
            {
                lblSummary.Text = (_isRunning ? "Running...   " : string.Empty) + counts;
            }

            int hidden = chkShowPassed.Checked ? 0 : passed;
            lblResultsNote.Text = hidden > 0 ? hidden + " passed test(s) hidden." : string.Empty;
        }

        private void ChkShowPassed_CheckedChanged(object sender, EventArgs e)
        {
            ShowResults(_currentRun);
            RunItem selected = cboRuns.SelectedItem as RunItem;
            if (selected != null)
            {
                ShowRunSummary(selected.Run);
            }
        }

        private void DgvResults_SelectionChanged(object sender, EventArgs e)
        {
            ShowDetails();
        }

        private void ShowDetails()
        {
            var outcome = dgvResults.CurrentRow == null ? null : dgvResults.CurrentRow.Tag as TestCaseOutcome;
            if (outcome == null)
            {
                rtbDetails.Text = _results.Count == 0
                    ? "Select a test database, tick the tests and click Run Selected, or Run All.\r\n\r\nIn a test script:\r\n  -- @test Open vacancies are returned\r\n  -- @expect rows >= 1\r\n  EXEC dbo.usp_GetOpenVacancies;\r\n\r\n"
                      + TestScriptParser.Syntax.Replace(" | ", "\r\n          ")
                    : "Select a result to see its details.";
                return;
            }

            rtbDetails.Text = DescribeOutcome(outcome);
        }

        internal static string DescribeOutcome(TestCaseOutcome outcome)
        {
            var text = new StringBuilder();
            text.Append(StatusText(outcome.Status)).Append("  ").AppendLine(outcome.Name);
            text.Append("Kind:     ").Append(CategoryText(outcome.Category));
            if (outcome.ScriptPath != null)
            {
                text.Append("  ·  ").Append(outcome.ScriptPath);
            }

            if (outcome.ErrorLine.HasValue)
            {
                text.Append(" (line ").Append(outcome.ErrorLine.Value.ToString(CultureInfo.InvariantCulture)).Append(')');
            }

            text.AppendLine();
            if (outcome.Expected != null || outcome.Actual != null)
            {
                text.Append("Expected: ").AppendLine(outcome.Expected ?? "-");
                text.Append("Actual:   ").AppendLine(outcome.Actual ?? "-");
            }

            if (outcome.Error != null)
            {
                text.Append("Error:    ").Append(outcome.Error.Number != 0 ? "Msg " + outcome.Error.Number.ToString(CultureInfo.InvariantCulture) + ", " : string.Empty)
                    .Append(outcome.Error.LineNumber > 0 ? "line " + outcome.Error.LineNumber.ToString(CultureInfo.InvariantCulture) + " of the batch: " : string.Empty)
                    .AppendLine(outcome.Error.Message);
            }

            if (!string.IsNullOrEmpty(outcome.Details))
            {
                text.AppendLine().AppendLine(outcome.Details);
            }

            SqlResultSetSample sample = outcome.LastResultSet;
            if (sample != null && sample.Columns.Count > 0)
            {
                text.AppendLine().AppendFormat(CultureInfo.CurrentCulture, "Last result set: {0} row(s){1}", sample.RowCount, sample.Truncated ? ", first " + sample.Rows.Count + " shown" : string.Empty).AppendLine();
                text.AppendLine(string.Join(" | ", sample.Columns.Select(c => string.IsNullOrEmpty(c) ? "(no name)" : c)));
                foreach (string[] row in sample.Rows)
                {
                    text.AppendLine(string.Join(" | ", row.Select(v => v ?? "NULL")));
                }
            }

            return text.ToString().TrimEnd();
        }

        private void DgvResults_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != colStatus.Index)
            {
                return;
            }

            var outcome = dgvResults.Rows[e.RowIndex].Tag as TestCaseOutcome;
            if (outcome != null)
            {
                Color color = outcome.Status == TestStatus.Passed ? AppTheme.Success : outcome.Status == TestStatus.Failed ? AppTheme.Danger
                    : outcome.Status == TestStatus.Warning ? AppTheme.Warning : AppTheme.TextMuted;
                e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = color;
            }
        }

        private async void CboRuns_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var item = cboRuns.SelectedItem as RunItem;
            if (item == null || _isRunning)
            {
                return;
            }

            try
            {
                OperationResult<TestRunDetail> detail = await _testing.GetRunAsync(item.Run.TestRunId, CancellationToken.None);
                if (IsDisposed)
                {
                    return;
                }

                if (!detail.Succeeded)
                {
                    _dialogs.ShowWarning("Script Testing", detail.Message);
                    return;
                }

                _currentRun = null;
                _results.Clear();
                _results.AddRange(detail.Value.Results.Select(ToOutcome));
                ShowResults(null);
                ShowRunSummary(detail.Value.Run);
                _status.SetStatus("Showing the test run of " + detail.Value.Run.StartedUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture) + " on " + detail.Value.Run.DatabaseName + ".");
            }
            catch (Exception ex)
            {
                HandleUnexpected("Show test run", ex);
            }
        }

        private void ShowRunSummary(TestRunRecord run)
        {
            lblSummary.Text = string.Format(CultureInfo.CurrentCulture, "{0}   {1} passed  ·  {2} failed  ·  {3} warning(s)  ·  {4} skipped   ({5:g} by {6})",
                TestingService.Describe(run.OverallStatus), run.PassedTests, run.FailedTests, run.WarningTests, run.SkippedTests, run.StartedUtc.ToLocalTime(), run.ExecutedBy);
            lblSummary.ForeColor = AppTheme.GetBadgeForeColor(KindOf(run.OverallStatus));
        }

        private static TestCaseOutcome ToOutcome(TestCaseRecord record)
        {
            return new TestCaseOutcome
            {
                Sequence = record.Sequence,
                Category = record.Category,
                Name = record.TestName,
                ObjectName = record.ObjectName,
                ScriptPath = record.ScriptPath,
                Status = record.Status,
                Expected = record.Expected,
                Actual = record.Actual,
                StartedUtc = record.StartedUtc,
                Duration = record.DurationMs.HasValue ? TimeSpan.FromMilliseconds(record.DurationMs.Value) : TimeSpan.Zero,
                ErrorLine = record.ErrorLine,
                Error = record.ErrorMessage == null ? null : new SqlServerMessage { Number = record.ErrorNumber ?? 0, Severity = 16, Message = record.ErrorMessage },
                Details = record.Details
            };
        }

        private static string StatusText(TestStatus status)
        {
            switch (status)
            {
                case TestStatus.Passed: return "PASSED";
                case TestStatus.Failed: return "FAILED";
                case TestStatus.Warning: return "WARNING";
                default: return "SKIPPED";
            }
        }

        private static string CategoryText(TestCategory category)
        {
            switch (category)
            {
                case TestCategory.Script: return "Test script";
                case TestCategory.Object: return "Object";
                case TestCategory.Module: return "Compiles";
                case TestCategory.Reference: return "Reference";
                default: return "Procedure";
            }
        }

        private static BadgeKind KindOf(ExecutionOverallStatus status)
        {
            switch (status)
            {
                case ExecutionOverallStatus.Success: return BadgeKind.Success;
                case ExecutionOverallStatus.Failed: return BadgeKind.Danger;
                case ExecutionOverallStatus.PartialSuccess:
                case ExecutionOverallStatus.Cancelled: return BadgeKind.Warning;
                default: return BadgeKind.Neutral;
            }
        }

        // ------------------------------------------------------------------ helpers

        private TestDatabaseItem SelectedDatabase()
        {
            return cboDatabase.SelectedItem as TestDatabaseItem;
        }

        private string CurrentFingerprint()
        {
            ActiveConnection connection = _activeConnection.Current;
            return connection == null ? null : connection.Settings.GetConnectionFingerprint();
        }

        private void UpdateButtons()
        {
            TestDatabaseItem database = SelectedDatabase();
            bool ready = _target != null && _activeConnection.IsConnected && database != null && database.IsOnline;
            bool inputs = !_isRunning && !_isBusy;
            bool anySelected = _checkedScripts.Any(p => _scripts.Any(s => string.Equals(s.Path, p, StringComparison.OrdinalIgnoreCase)))
                               || chkObjects.Checked || chkModules.Checked || chkReferences.Checked || _procedureInputs.Values.Any(p => p.Run);
            _gate.Apply(btnRunSelected, AppPermission.RunTests, ready && inputs && anySelected);
            _gate.Apply(btnRunAll, AppPermission.RunTests, ready && inputs);
            btnStop.Enabled = _isRunning;
            btnRefresh.Enabled = inputs;
            cboDatabase.Enabled = flpIsolation.Enabled = inputs && _target != null;
            rbCommit.Enabled = inputs && database != null && !database.IsProduction;
            btnAddFiles.Enabled = btnReloadScripts.Enabled = btnSelectAll.Enabled = !_isRunning;
            dgvScripts.Enabled = dgvProcedures.Enabled = flpObjects.Enabled = !_isRunning;
            btnLoadProcedures.Enabled = inputs && ready;
            cboRuns.Enabled = !_isRunning && cboRuns.Items.Count > 0;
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

        private sealed class ProcedureInputs
        {
            public bool Run { get; set; }
            public string Arguments { get; set; }
            public string Rows { get; set; }
            public string ReturnValue { get; set; }
            public string Error { get; set; }
        }

        private sealed class RunItem
        {
            public RunItem(TestRunRecord run)
            {
                Run = run;
            }

            public TestRunRecord Run { get; }

            public override string ToString()
            {
                return string.Format(CultureInfo.CurrentCulture, "{0:g}  {1}  {2}/{3}", Run.StartedUtc.ToLocalTime(), TestingService.Describe(Run.OverallStatus),
                    Run.PassedTests, Run.TotalTests);
            }
        }

        private sealed class OperationScope : IDisposable
        {
            private SqlScriptTestingForm _owner;

            public OperationScope(SqlScriptTestingForm owner)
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
