using System;
using System.Collections.Generic;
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
    /// SQL Query Editor module (Phase 12): query tabs with syntax colouring, line numbers, formatting, find and replace,
    /// comment and uncomment, completion, query history and .sql files. Queries run through the query editor service
    /// on the active connection's server, in the tab's database (shown in the banner), after the service's checks and
    /// the user's confirmation where one is needed. Results appear in a grid per result set; messages show errors with
    /// their editor line. Nothing runs automatically: opening a file or a history entry only loads its text.
    /// </summary>
    public partial class SqlQueryEditorForm : Form, IModulePage, IApplicationCloseGuard, IModuleRequestTarget
    {
        private const string Title = "SQL Query Editor";
        private const int MaxFileBytes = 20 * 1024 * 1024;
        private const int MaxDisplayChars = 4000;
        private const int HistoryLocal = 0;
        private const int HistoryRecorded = 1;

        private readonly IQueryEditorService _queries;
        private readonly IActiveConnectionContext _activeConnection;
        private readonly INavigationService _navigation;
        private readonly IDialogService _dialogs;
        private readonly IStatusService _status;
        private readonly IAppLogger _logger;
        private readonly RoleGate _gate;
        private readonly List<EditorTab> _tabs = new List<EditorTab>();
        private readonly System.Windows.Forms.Timer _elapsedTimer = new System.Windows.Forms.Timer { Interval = 500 };
        private readonly FindReplaceDialog _find = new FindReplaceDialog();
        private readonly List<HistoryRow> _historyRows = new List<HistoryRow>();

        private QueryEditorTarget _target;
        private string _loadedFingerprint;
        private bool _loadingTarget;
        private bool _suppressEvents;
        private bool _closed;
        private int _untitled;
        private QueryResultSet _shownSet;
        private CancellationTokenSource _historyLoad;

        public SqlQueryEditorForm(
            IQueryEditorService queries,
            IActiveConnectionContext activeConnection,
            INavigationService navigation,
            IDialogService dialogs,
            IStatusService status,
            IAppLogger logger,
            IAuthorizationService authorization)
        {
            _queries = queries;
            _activeConnection = activeConnection;
            _navigation = navigation;
            _dialogs = dialogs;
            _status = status;
            _logger = logger.ForContext<SqlQueryEditorForm>();

            _gate = new RoleGate(authorization, this, UpdateButtons);
            InitializeComponent();
            _gate.ToolTip = toolTip;
            _find.EditorProvider = () => Current == null ? null : Current.Editor;
            _elapsedTimer.Tick += (sender, e) => UpdateExecStatusWhileRunning();
            ApplyTheme();
            LoadSettings();
            cboHistorySource.Items.AddRange(new object[] { "My recent queries on this computer (with text)", "Recorded executions on this server (metadata only)" });
            cboHistorySource.SelectedIndex = HistoryLocal;

            NewTab(null, null);
            ShowTarget();

            _activeConnection.Changed += ActiveConnection_Changed;
            _queries.TabsChanged += Queries_TabsChanged;
            Disposed += (sender, e) => Cleanup();
        }

        private EditorTab Current
        {
            get
            {
                // Read through the index: SelectedTab throws on Mono while the index is stale (no pages yet).
                int index = tabEditors.SelectedIndex;
                if (index < 0 || index >= tabEditors.TabPages.Count)
                {
                    return null;
                }

                TabPage page = tabEditors.TabPages[index];
                return _tabs.FirstOrDefault(t => t.Page == page);
            }
        }

        // ------------------------------------------------------------------ IModulePage / close guard

        public void OnNavigatedTo()
        {
            string fingerprint = CurrentFingerprint();
            if (fingerprint == null)
            {
                _target = null;
                _loadedFingerprint = null;
                ShowTarget();
            }
            else if (_target == null || fingerprint != _loadedFingerprint)
            {
                LoadTarget();
            }
            else
            {
                ShowTarget();
            }

            Current?.Editor.Focus();
        }

        /// <summary>Opens a script from another page (the Database Explorer) in a new tab. It is never run automatically.</summary>
        public void Accept(ModuleRequest request)
        {
            var query = request as OpenQueryRequest;
            if (query != null)
            {
                OpenScript(query);
            }
        }

        private async void OpenScript(OpenQueryRequest request)
        {
            try
            {
                EditorTab tab = NewTab(request.Script, null);
                if (!string.IsNullOrEmpty(request.DatabaseName) && !string.Equals(tab.Query.DatabaseName, request.DatabaseName, StringComparison.OrdinalIgnoreCase))
                {
                    OperationResult result = await _queries.ChangeDatabaseAsync(tab.Query, request.DatabaseName, CancellationToken.None);
                    if (IsDisposed)
                    {
                        return;
                    }

                    if (!result.Succeeded)
                    {
                        _dialogs.ShowWarning(Title, result.Message);
                    }
                    else
                    {
                        ApplyDefaultReadOnly(tab);
                        tab.Editor.Catalog = null;
                        LoadCatalog(tab, false);
                    }
                }

                ShowTarget();
                SetExecStatus("Script opened from the Database Explorer in " + tab.Query.DatabaseName + ". It has not been run: review it, then press Execute.", AppTheme.TextSecondary);
            }
            catch (Exception ex)
            {
                HandleUnexpected("Opening the script", ex);
            }
        }

        public bool CanNavigateAway()
        {
            // Queries keep running and transactions stay open while other pages are used.
            return true;
        }

        public bool CanCloseApplication()
        {
            if (_tabs.Any(t => t.Running))
            {
                _dialogs.ShowWarning(Title, "A query is running. Cancel it (Cancel Execution) or wait until it has finished before closing the application.");
                return false;
            }

            List<EditorTab> open = _tabs.Where(t => t.Query.HasOpenTransaction).ToList();
            if (open.Count > 0 && !_dialogs.Confirm(Title, open.Count + " query tab(s) have an open transaction (" + string.Join(", ", open.Select(t => t.Name)) + ").\r\n\r\n"
                                                           + "Closing the application ROLLS BACK their uncommitted changes. Close anyway?"))
            {
                Select(open[0]);
                return false;
            }

            List<EditorTab> unsaved = _tabs.Where(t => t.Editor.Modified && t.Editor.SqlText.Trim().Length > 0).ToList();
            if (unsaved.Count > 0 && !_dialogs.Confirm(Title, unsaved.Count + " query tab(s) have unsaved changes (" + string.Join(", ", unsaved.Select(t => t.Name)) + ").\r\n\r\n"
                                                              + "Close the application and lose them?"))
            {
                Select(unsaved[0]);
                return false;
            }

            return true;
        }

        private void Cleanup()
        {
            if (_closed)
            {
                return;
            }

            _closed = true;
            _activeConnection.Changed -= ActiveConnection_Changed;
            _queries.TabsChanged -= Queries_TabsChanged;
            _elapsedTimer.Dispose();
            _find.Dispose();
            _gate.Dispose();
            foreach (EditorTab tab in _tabs)
            {
                tab.Run?.Cancel();
                QueryTab query = tab.Query;

                // Closes the tab's connection (an open transaction is rolled back) without blocking the UI thread.
                Task.Run(() => _queries.CloseTabAsync(query));
            }
        }

        // ------------------------------------------------------------------ setup

        private void ApplyTheme()
        {
            AutoScrollMinSize = new Size(UiScale.Px(980), UiScale.Px(640));
            BackColor = tlpRoot.BackColor = AppTheme.ContentBackground;
            splitMain.BackColor = AppTheme.ContentBackground;
            splitMain.Panel1.BackColor = splitMain.Panel2.BackColor = AppTheme.ContentBackground;
            lblBannerTitle.Font = AppTheme.HeadingFont;
            lblBannerTitle.ForeColor = AppTheme.TextPrimary;
            foreach (Label label in new[] { lblBannerDetail, lblResultInfo, lblMessagesNote, lblHistoryNote, lblPosition, lblDatabase, lblTimeout, lblMaxRows })
            {
                label.ForeColor = AppTheme.TextSecondary;
            }

            ThemeHelper.StylePrimaryButton(btnExecute);
            foreach (Button button in new[] { btnRefresh, btnExecuteSelected, btnExecuteBatch, btnExecuteAll, btnCancel, btnNewTab, btnOpen, btnSave, btnSaveAs, btnCloseTab,
                         btnFormat, btnComment, btnUncomment, btnFind, btnClear, btnHistoryRefresh, btnHistoryOpen, btnHistoryClear, btnCommit, btnRollback })
            {
                ThemeHelper.StyleSecondaryButton(button);
            }

            ThemeHelper.StyleGrid(dgvResults);
            ThemeHelper.StyleGrid(dgvHistory);
            dgvResults.SelectionMode = DataGridViewSelectionMode.CellSelect;
            dgvResults.MultiSelect = true;
            dgvResults.RowHeadersVisible = true;
            dgvResults.RowHeadersWidth = UiScale.Px(56);
            dgvResults.RowTemplate.Height = UiScale.Px(24);
            dgvResults.CellBorderStyle = DataGridViewCellBorderStyle.Single;
            dgvResults.AllowUserToResizeColumns = true;
            dgvResults.DefaultCellStyle.Font = AppTheme.MonospaceFont;
            dgvResults.ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableWithAutoHeaderText;
            dgvHistory.RowTemplate.Height = UiScale.Px(26);
            colHistQuery.DefaultCellStyle.Font = AppTheme.MonospaceFont;
            colHistTime.DefaultCellStyle.ForeColor = AppTheme.TextSecondary;
            foreach (DataGridViewColumn column in new DataGridViewColumn[] { colHistDuration, colHistRows, colHistAffected, colHistError })
            {
                column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }

            rtbMessages.BackColor = AppTheme.Surface;
            lstResultSets.BorderStyle = BorderStyle.FixedSingle;
            foreach (TabPage page in tabResults.TabPages)
            {
                page.BackColor = AppTheme.Surface;
            }

            tabEditors.Padding = new Point(UiScale.Px(12), UiScale.Px(4));
            lblHistoryNote.Text = "Your recent queries are kept on this computer only, encrypted for your Windows account, with passwords and secrets masked. "
                                  + "The application database records metadata only (never the SQL text).";
            NativeMethods.SetCueBanner(txtHistoryFilter, "Filter history");

            toolTip.SetToolTip(cboDatabase, "The database this tab runs queries in. Queries never run anywhere else unless you choose another database here or confirm a USE statement.");
            toolTip.SetToolTip(btnExecute, "Run the selected text, or the whole editor when nothing is selected (F5 or Ctrl+E)");
            toolTip.SetToolTip(btnExecuteSelected, "Run only the selected text (Ctrl+Shift+E). Nothing runs when nothing is selected.");
            toolTip.SetToolTip(btnExecuteBatch, "Run only the batch at the cursor: the text between the GO lines around it (Ctrl+F5)");
            toolTip.SetToolTip(btnExecuteAll, "Run the whole editor, every batch, whatever is selected (Shift+F5)");
            toolTip.SetToolTip(btnCancel, "Ask SQL Server to stop the running query (Alt+Break). The connection and any open transaction are kept.");
            toolTip.SetToolTip(chkReadOnly, "Read-only: only statements that read are allowed, and they run in a transaction that is always rolled back. "
                                            + "Production databases start read-only; system databases and the tool's own database are always read-only.");
            toolTip.SetToolTip(nudTimeout, "Seconds a batch may run before it is stopped (0 = no limit)");
            toolTip.SetToolTip(nudMaxRows, "Rows kept per result set; the rest are counted but not shown");
            toolTip.SetToolTip(btnNewTab, "A new query tab with its own connection (Ctrl+N)");
            toolTip.SetToolTip(btnOpen, "Open a .sql file in a tab (Ctrl+O). It is only loaded: nothing runs until you choose Execute.");
            toolTip.SetToolTip(btnSave, "Save the query to its file (Ctrl+S)");
            toolTip.SetToolTip(btnCloseTab, "Close this tab (Ctrl+W). An open transaction is rolled back.");
            toolTip.SetToolTip(btnFormat, "Format the selection, or the whole query (Ctrl+Shift+F). Only spacing, line breaks and keyword case change.");
            toolTip.SetToolTip(btnComment, "Comment out the selected lines (Ctrl+K, Ctrl+C)");
            toolTip.SetToolTip(btnUncomment, "Remove -- from the selected lines (Ctrl+K, Ctrl+U)");
            toolTip.SetToolTip(btnFind, "Find (Ctrl+F) and replace (Ctrl+H); F3 finds the next match");
            toolTip.SetToolTip(btnClear, "Remove all text from the editor (Ctrl+Z brings it back)");
            toolTip.SetToolTip(btnCommit, "COMMIT the open transaction of this tab");
            toolTip.SetToolTip(btnRollback, "ROLLBACK the open transaction of this tab");
            toolTip.SetToolTip(btnHistoryOpen, "Open the selected query in a new tab. It is not run.");
        }

        private void LoadSettings()
        {
            QueryEditorSettings settings = _queries.LoadSettings();
            _suppressEvents = true;
            try
            {
                nudTimeout.Value = Math.Max(nudTimeout.Minimum, Math.Min(nudTimeout.Maximum, settings.TimeoutSeconds));
                nudMaxRows.Value = Math.Max(nudMaxRows.Minimum, Math.Min(nudMaxRows.Maximum, settings.MaxRows));
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private void SaveSettings()
        {
            _queries.SaveSettings(new QueryEditorSettings
            {
                TimeoutSeconds = (int)nudTimeout.Value,
                MaxRows = (int)nudMaxRows.Value,
                ReadOnly = _queries.LoadSettings().ReadOnly
            });
        }

        private void Options_Changed(object sender, EventArgs e)
        {
            if (!_suppressEvents)
            {
                SaveSettings();
            }
        }

        // ------------------------------------------------------------------ target and database

        private async void LoadTarget()
        {
            if (_loadingTarget)
            {
                return;
            }

            if (!_activeConnection.IsConnected)
            {
                _target = null;
                ShowTarget();
                return;
            }

            _loadingTarget = true;
            try
            {
                _status.SetStatus("Reading the databases of the server...");
                OperationResult<QueryEditorTarget> result = await _queries.LoadTargetAsync(CancellationToken.None);
                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    _target = null;
                    ShowTarget();
                    lblBannerDetail.Text = result.Message;
                    _status.SetStatus(result.Message, BadgeKind.Danger);
                    return;
                }

                _target = result.Value;
                _loadedFingerprint = CurrentFingerprint();
                _status.SetStatus("Connected to " + _target.ServerName + ". Queries run only in the database shown for each tab.");
                ShowTarget();
            }
            catch (Exception ex)
            {
                HandleUnexpected("Reading the databases", ex);
            }
            finally
            {
                _loadingTarget = false;
            }
        }

        /// <summary>Shows the server and the current tab's database prominently, and fills the database list.</summary>
        private void ShowTarget()
        {
            EditorTab tab = Current;
            _suppressEvents = true;
            try
            {
                cboDatabase.Items.Clear();
                if (_target != null)
                {
                    foreach (QueryDatabaseItem database in _target.Databases)
                    {
                        cboDatabase.Items.Add(database);
                    }
                }

                if (tab != null && tab.Query.DatabaseName != null)
                {
                    object item = cboDatabase.Items.Cast<QueryDatabaseItem>().FirstOrDefault(d => string.Equals(d.Name, tab.Query.DatabaseName, StringComparison.OrdinalIgnoreCase));
                    if (item == null)
                    {
                        item = new QueryDatabaseItem { Name = tab.Query.DatabaseName };
                        cboDatabase.Items.Add(item);
                    }

                    cboDatabase.SelectedItem = item;
                }
            }
            finally
            {
                _suppressEvents = false;
            }

            UpdateBanner();
            UpdateButtons();
        }

        private void UpdateBanner()
        {
            EditorTab tab = Current;
            if (!_activeConnection.IsConnected || tab == null || tab.Query.ServerName == null)
            {
                badgeTarget.SetStatus(new StatusDisplay("Not connected", BadgeKind.Neutral));
                lblBannerTitle.Text = "No database connection";
                lblBannerTitle.ForeColor = AppTheme.TextPrimary;
                lblBannerDetail.Text = "Connect to a server in Database Connections. Queries run only against the connected server.";
                return;
            }

            QueryTab query = tab.Query;
            lblBannerTitle.Text = query.ServerName + "  /  " + query.DatabaseName;
            lblBannerTitle.ForeColor = query.IsProduction ? AppTheme.Danger : AppTheme.TextPrimary;
            if (query.ConnectionChangePending)
            {
                badgeTarget.SetStatus(new StatusDisplay("CONNECTION CHANGED", BadgeKind.Danger));
                lblBannerDetail.Text = "The active connection changed while this tab had an open transaction on " + query.ServerName + ". Commit or roll it back first.";
            }
            else if (query.IsProduction)
            {
                badgeTarget.SetStatus(new StatusDisplay("PRODUCTION", BadgeKind.Danger));
                lblBannerDetail.Text = "PRODUCTION database: queries need the DBA role; changes need the security policy, a typed confirmation"
                                       + " and, when the policy requires it, a verified backup first." + SessionText(query);
            }
            else if (query.ForcedReadOnlyReason != null)
            {
                badgeTarget.SetStatus(new StatusDisplay("READ-ONLY", BadgeKind.Warning));
                lblBannerDetail.Text = query.ForcedReadOnlyReason + SessionText(query);
            }
            else
            {
                badgeTarget.SetStatus(tab.ReadOnly ? new StatusDisplay("READ-ONLY", BadgeKind.Warning) : new StatusDisplay("Connected", BadgeKind.Success));
                lblBannerDetail.Text = (tab.ReadOnly ? "Read-only mode: only statements that read run, in a transaction that is rolled back."
                                           : "Queries run only in this database. Choose another one in the list; a USE statement must be confirmed.")
                                       + SessionText(query);
            }
        }

        private static string SessionText(QueryTab query)
        {
            return query.ServerProcessId.HasValue ? "  Session " + query.ServerProcessId.Value.ToString(CultureInfo.InvariantCulture) + "." : string.Empty;
        }

        private async void CboDatabase_SelectedIndexChanged(object sender, EventArgs e)
        {
            EditorTab tab = Current;
            var database = cboDatabase.SelectedItem as QueryDatabaseItem;
            if (_suppressEvents || tab == null || database == null || string.Equals(database.Name, tab.Query.DatabaseName, StringComparison.Ordinal))
            {
                return;
            }

            try
            {
                OperationResult result = await _queries.ChangeDatabaseAsync(tab.Query, database.Name, CancellationToken.None);
                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    ShowTarget();
                    _dialogs.ShowWarning(Title, result.Message);
                    return;
                }

                ApplyDefaultReadOnly(tab);
                tab.Editor.Catalog = null;
                LoadCatalog(tab, false);
                ShowTarget();
                SetExecStatus("This tab now runs queries in " + tab.Query.DatabaseName + ".", AppTheme.TextSecondary);
            }
            catch (Exception ex)
            {
                HandleUnexpected("Changing the database", ex);
            }
        }

        private void BtnRefresh_Click(object sender, EventArgs e)
        {
            if (!_activeConnection.IsConnected)
            {
                _navigation.NavigateTo(AppModule.DatabaseConnections);
                return;
            }

            LoadTarget();
            EditorTab tab = Current;
            if (tab != null)
            {
                LoadCatalog(tab, true);
            }
        }

        private void ActiveConnection_Changed(object sender, EventArgs e)
        {
            InvokeOnUi(() =>
            {
                _target = null;
                _loadedFingerprint = null;
                foreach (EditorTab tab in _tabs)
                {
                    tab.Editor.Catalog = null;
                    ApplyDefaultReadOnly(tab);
                }

                if (_activeConnection.IsConnected && Visible)
                {
                    LoadTarget();
                }
                else
                {
                    ShowTarget();
                }

                UpdateTransaction();
            });
        }

        private void Queries_TabsChanged(object sender, EventArgs e)
        {
            InvokeOnUi(() =>
            {
                ShowTarget();
                UpdateTransaction();
            });
        }

        private void InvokeOnUi(Action action)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            try
            {
                BeginInvoke(new Action(() =>
                {
                    if (!IsDisposed)
                    {
                        action();
                    }
                }));
            }
            catch (InvalidOperationException)
            {
                // Window handle destroyed.
            }
        }

        // ------------------------------------------------------------------ tabs

        private EditorTab NewTab(string text, string filePath)
        {
            QueryTab query = _queries.CreateTab();
            var editor = new SqlEditorControl { Dock = DockStyle.Fill };
            var page = new TabPage { BackColor = AppTheme.Surface, Padding = new Padding(0) };
            page.Controls.Add(editor);
            var tab = new EditorTab
            {
                Query = query,
                Page = page,
                Editor = editor,
                FilePath = filePath,
                DefaultName = "SQLQuery" + (++_untitled).ToString(CultureInfo.InvariantCulture) + ".sql"
            };
            _tabs.Add(tab);
            editor.LoadText(text ?? string.Empty);
            editor.EditorTextChanged += (sender, e) =>
            {
                UpdateTabTitle(tab);
                if (tab == Current)
                {
                    UpdateButtons();
                }
            };
            editor.CaretMoved += (sender, e) =>
            {
                if (tab == Current)
                {
                    UpdatePosition();
                }
            };
            editor.CatalogNeeded += (sender, e) => LoadCatalog(tab, false);
            ApplyDefaultReadOnly(tab);
            UpdateTabTitle(tab);
            tabEditors.TabPages.Add(page);
            tabEditors.SelectedTab = page;
            ShowTab(tab);
            return tab;
        }

        /// <summary>Production, system and the tool's databases start read-only; others follow the saved preference.</summary>
        private void ApplyDefaultReadOnly(EditorTab tab)
        {
            QueryTab query = tab.Query;
            tab.ReadOnly = query.ForcedReadOnlyReason != null || query.IsProduction || _queries.LoadSettings().ReadOnly;
            if (tab == Current)
            {
                ShowReadOnly(tab);
            }
        }

        private void ShowReadOnly(EditorTab tab)
        {
            _suppressEvents = true;
            try
            {
                chkReadOnly.Checked = tab.ReadOnly;
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private void ChkReadOnly_CheckedChanged(object sender, EventArgs e)
        {
            EditorTab tab = Current;
            if (_suppressEvents || tab == null)
            {
                return;
            }

            if (!chkReadOnly.Checked && tab.Query.ForcedReadOnlyReason != null)
            {
                ShowReadOnly(tab);
                _dialogs.ShowInfo(Title, tab.Query.ForcedReadOnlyReason);
                return;
            }

            tab.ReadOnly = chkReadOnly.Checked;
            if (!tab.Query.IsProduction)
            {
                // The choice for ordinary databases is remembered; production always starts read-only.
                _queries.SaveSettings(new QueryEditorSettings { TimeoutSeconds = (int)nudTimeout.Value, MaxRows = (int)nudMaxRows.Value, ReadOnly = tab.ReadOnly });
            }

            UpdateBanner();
            SetExecStatus(tab.ReadOnly ? "Read-only mode: statements that change something are refused." : "Read-write mode: statements that change something need the checks and confirmations.",
                AppTheme.TextSecondary);
        }

        private void UpdateTabTitle(EditorTab tab)
        {
            string text = tab.Name + (tab.Editor.Modified ? " *" : string.Empty) + (tab.Running ? "  (running)" : string.Empty);
            if (tab.Page.Text != text)
            {
                tab.Page.Text = text;
            }

            tab.Page.ToolTipText = tab.FilePath ?? tab.DefaultName;
        }

        private void TabEditors_SelectedIndexChanged(object sender, EventArgs e)
        {
            EditorTab tab = Current;
            if (tab != null)
            {
                ShowTab(tab);
            }
        }

        private void ShowTab(EditorTab tab)
        {
            ShowReadOnly(tab);
            ShowTarget();
            RenderResults(tab);
            UpdateTransaction();
            UpdatePosition();
            if (tab.Running)
            {
                UpdateExecStatusWhileRunning();
            }
            else
            {
                SetExecStatus(tab.StatusText ?? "Ready.", tab.StatusColor);
            }

            tab.Editor.Focus();
        }

        private void Select(EditorTab tab)
        {
            tabEditors.SelectedTab = tab.Page;
        }

        private void TabEditors_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Middle)
            {
                return;
            }

            for (int i = 0; i < tabEditors.TabCount; i++)
            {
                if (tabEditors.GetTabRect(i).Contains(e.Location))
                {
                    EditorTab tab = _tabs.FirstOrDefault(t => t.Page == tabEditors.TabPages[i]);
                    if (tab != null)
                    {
                        CloseTab(tab);
                    }

                    return;
                }
            }
        }

        private void BtnNewTab_Click(object sender, EventArgs e)
        {
            NewTab(null, null);
        }

        private void BtnCloseTab_Click(object sender, EventArgs e)
        {
            EditorTab tab = Current;
            if (tab != null)
            {
                CloseTab(tab);
            }
        }

        private async void CloseTab(EditorTab tab)
        {
            if (tab.Running)
            {
                _dialogs.ShowWarning(Title, "A query is running in " + tab.Name + ". Cancel it or wait until it has finished.");
                return;
            }

            if (tab.Query.HasOpenTransaction && !_dialogs.Confirm(Title, tab.Name + " has an open transaction (@@TRANCOUNT " + tab.Query.TransactionCount + ").\r\n\r\n"
                                                                        + "Closing the tab ROLLS BACK its uncommitted changes. Close it?"))
            {
                return;
            }

            if (tab.Editor.Modified && tab.Editor.SqlText.Trim().Length > 0 && !_dialogs.Confirm(Title, tab.Name + " has unsaved changes. Close it and lose them?"))
            {
                return;
            }

            _tabs.Remove(tab);
            tabEditors.TabPages.Remove(tab.Page);
            tab.Page.Dispose();
            try
            {
                await _queries.CloseTabAsync(tab.Query);
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Closing query tab {Tab} failed", tab.Query.Number);
            }

            if (IsDisposed)
            {
                return;
            }

            if (_tabs.Count == 0)
            {
                NewTab(null, null);
            }
            else if (Current != null)
            {
                ShowTab(Current);
            }
        }

        // ------------------------------------------------------------------ editing commands

        private void BtnFormat_Click(object sender, EventArgs e)
        {
            Current?.Editor.FormatSql();
            Current?.Editor.Focus();
        }

        private void BtnComment_Click(object sender, EventArgs e)
        {
            Current?.Editor.CommentSelection();
            Current?.Editor.Focus();
        }

        private void BtnUncomment_Click(object sender, EventArgs e)
        {
            Current?.Editor.UncommentSelection();
            Current?.Editor.Focus();
        }

        private void BtnFind_Click(object sender, EventArgs e)
        {
            ShowFind(false);
        }

        private void ShowFind(bool replace)
        {
            EditorTab tab = Current;
            if (tab != null)
            {
                _find.ShowFor(FindForm() ?? this, tab.Editor.SelectedText, replace);
            }
        }

        private void BtnClear_Click(object sender, EventArgs e)
        {
            EditorTab tab = Current;
            if (tab == null || tab.Editor.SqlText.Length == 0)
            {
                return;
            }

            tab.Editor.ApplyText(string.Empty, 0, 0);
            tab.Editor.Focus();
            SetExecStatus("Editor cleared. Ctrl+Z brings the text back.", AppTheme.TextSecondary);
        }

        // ------------------------------------------------------------------ files

        private void BtnOpen_Click(object sender, EventArgs e)
        {
            if (openFileDialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            string path = openFileDialog.FileName;
            EditorTab existing = _tabs.FirstOrDefault(t => t.FilePath != null && string.Equals(t.FilePath, path, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                Select(existing);
                SetExecStatus(Path.GetFileName(path) + " is already open in this tab.", AppTheme.TextSecondary);
                return;
            }

            string text;
            try
            {
                var info = new FileInfo(path);
                if (info.Length > MaxFileBytes)
                {
                    _dialogs.ShowWarning(Title, Path.GetFileName(path) + " is larger than " + (MaxFileBytes / (1024 * 1024)) + " MB; the query editor does not open files that large.");
                    return;
                }

                // UTF-8 unless the file starts with a byte order mark of another encoding.
                text = File.ReadAllText(path, Encoding.UTF8);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is System.Security.SecurityException)
            {
                _dialogs.ShowWarning(Title, "The file could not be opened: " + ex.Message);
                return;
            }

            EditorTab tab = Current;
            if (tab != null && !tab.Running && tab.FilePath == null && tab.Editor.SqlText.Length == 0 && !tab.Editor.CanUndo)
            {
                tab.FilePath = path;
                tab.Editor.LoadText(text);
                UpdateTabTitle(tab);
            }
            else
            {
                tab = NewTab(text, path);
            }

            _logger.Information("Query file {File} opened in tab {Tab}", Path.GetFileName(path), tab.Query.Number);
            SetExecStatus("Opened " + Path.GetFileName(path) + ". Nothing was run: review it, then choose Execute.", AppTheme.TextSecondary);
            tab.Editor.Focus();
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            EditorTab tab = Current;
            if (tab != null)
            {
                Save(tab, tab.FilePath == null);
            }
        }

        private void BtnSaveAs_Click(object sender, EventArgs e)
        {
            EditorTab tab = Current;
            if (tab != null)
            {
                Save(tab, true);
            }
        }

        private bool Save(EditorTab tab, bool chooseFile)
        {
            string path = tab.FilePath;
            if (chooseFile || path == null)
            {
                saveFileDialog.FileName = Path.GetFileName(path ?? tab.DefaultName);
                if (path != null)
                {
                    saveFileDialog.InitialDirectory = Path.GetDirectoryName(path);
                }

                if (saveFileDialog.ShowDialog(this) != DialogResult.OK)
                {
                    return false;
                }

                path = saveFileDialog.FileName;
            }

            try
            {
                string temp = path + ".tmp";
                File.WriteAllText(temp, tab.Editor.SqlText.Replace("\n", "\r\n"), new UTF8Encoding(true));
                if (File.Exists(path))
                {
                    File.Replace(temp, path, null);
                }
                else
                {
                    File.Move(temp, path);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is System.Security.SecurityException)
            {
                _dialogs.ShowWarning(Title, "The query could not be saved: " + ex.Message);
                return false;
            }

            tab.FilePath = path;
            tab.Editor.MarkSaved();
            UpdateTabTitle(tab);
            _logger.Information("Query tab {Tab} saved to {File}", tab.Query.Number, Path.GetFileName(path));
            SetExecStatus("Saved " + Path.GetFileName(path) + ".", AppTheme.TextSecondary);
            return true;
        }

        // ------------------------------------------------------------------ execution

        private void BtnExecute_Click(object sender, EventArgs e)
        {
            Run(QueryExecutionScope.Default);
        }

        private void BtnExecuteSelected_Click(object sender, EventArgs e)
        {
            Run(QueryExecutionScope.Selection);
        }

        private void BtnExecuteBatch_Click(object sender, EventArgs e)
        {
            Run(QueryExecutionScope.CurrentBatch);
        }

        private void BtnExecuteAll_Click(object sender, EventArgs e)
        {
            Run(QueryExecutionScope.All);
        }

        private async void Run(QueryExecutionScope scope)
        {
            EditorTab tab = Current;
            if (tab == null || tab.Running)
            {
                return;
            }

            if (!_gate.Allows(AppPermission.RunQueries))
            {
                return;
            }

            if (!_activeConnection.IsConnected)
            {
                _dialogs.ShowWarning(Title, "No database connection is active. Connect to the server in Database Connections first.");
                return;
            }

            tab.Editor.HideCompletion();
            var request = new QueryExecutionRequest
            {
                Text = tab.Editor.SqlText,
                SelectionStart = tab.Editor.SelectionStart,
                SelectionLength = tab.Editor.SelectionLength,
                CaretPosition = tab.Editor.SelectionStart,
                Scope = scope,
                ReadOnly = tab.ReadOnly,
                TimeoutSeconds = (int)nudTimeout.Value,
                MaxRows = (int)nudMaxRows.Value,
                FileName = tab.FilePath == null ? null : Path.GetFileName(tab.FilePath)
            };

            tab.Running = true;
            tab.Run = new CancellationTokenSource();
            tab.RunStartedUtc = DateTime.UtcNow;
            UpdateTabTitle(tab);
            UpdateButtons();
            SetTabStatus(tab, "Checking the query...", AppTheme.TextSecondary);
            try
            {
                QueryExecutionPlan plan = await _queries.PlanAsync(tab.Query, request, tab.Run.Token);
                if (IsDisposed)
                {
                    return;
                }

                if (!plan.CanExecute)
                {
                    ShowRefusal(tab, plan.BlockingErrors);
                    return;
                }

                bool confirmed = false;
                if (plan.RequiresConfirmation)
                {
                    if (!QueryConfirmDialog.Ask(FindForm() ?? this, plan))
                    {
                        SetTabStatus(tab, "Not run: the confirmation was cancelled.", AppTheme.TextSecondary);
                        return;
                    }

                    confirmed = true;
                }

                BeginResults(tab, plan);
                tab.RunStartedUtc = DateTime.UtcNow;
                _elapsedTimer.Start();
                UpdateExecStatusWhileRunning();
                var progress = new Progress<QueryExecutionProgress>(p => OnProgress(tab, p));
                QueryExecutionResult result = await _queries.ExecuteAsync(plan, confirmed, progress, tab.Run.Token);
                if (IsDisposed)
                {
                    return;
                }

                ShowResult(tab, result);
            }
            catch (OperationCanceledException)
            {
                SetTabStatus(tab, "Cancelled before the query ran.", AppTheme.TextSecondary);
            }
            catch (Exception ex)
            {
                HandleUnexpected("Running the query", ex);
                SetTabStatus(tab, "The query could not be run - see the log for details.", AppTheme.Danger);
            }
            finally
            {
                tab.Running = false;
                tab.Run?.Dispose();
                tab.Run = null;
                if (!_tabs.Any(t => t.Running))
                {
                    _elapsedTimer.Stop();
                }

                if (!IsDisposed)
                {
                    UpdateTabTitle(tab);
                    UpdateButtons();
                    UpdateTransaction();
                    if (tab == Current)
                    {
                        UpdateBanner();
                    }
                }
            }
        }

        private void ShowRefusal(EditorTab tab, IList<string> errors)
        {
            tab.ResultSets.Clear();
            tab.Messages.Clear();
            tab.Messages.Add(new QueryMessage { Kind = QueryMessageKind.Error, Text = "The query was not run:" });
            foreach (string error in errors)
            {
                tab.Messages.Add(new QueryMessage { Kind = QueryMessageKind.Tool, Text = "  - " + error });
            }

            tab.LastResult = null;
            SetTabStatus(tab, errors.Count == 1 ? "Not run: " + FirstLine(errors[0]) : "Not run: " + errors.Count + " problems - see Messages.", AppTheme.Danger);
            _status.SetStatus("The query was not run - see the Messages tab.", BadgeKind.Warning);
            if (tab == Current)
            {
                RenderResults(tab);
                tabResults.SelectedTab = tabPageMessages;
            }

            _dialogs.ShowWarning(Title, "The query was not run:\r\n\r\n" + string.Join("\r\n\r\n", errors.Take(6)) + (errors.Count > 6 ? "\r\n\r\n..." : string.Empty));
        }

        private void BeginResults(EditorTab tab, QueryExecutionPlan plan)
        {
            tab.ResultSets.Clear();
            tab.Messages.Clear();
            tab.LastResult = null;
            tab.RunningText = (plan.ReadOnly ? "Executing (read-only) on " : "Executing on ") + plan.ServerName + " / " + plan.DatabaseName;
            if (tab == Current)
            {
                RenderResults(tab);
            }
        }

        private void OnProgress(EditorTab tab, QueryExecutionProgress progress)
        {
            if (IsDisposed || tab.LastResult != null)
            {
                return;
            }

            if (progress.BatchCount > 1 && progress.BatchNumber > 0)
            {
                tab.RunningText = "Executing batch " + Math.Min(progress.BatchNumber + 1, progress.BatchCount) + " of " + progress.BatchCount + " on " + tab.Query.DatabaseName;
            }
            else if (progress.BatchNumber == 0 && !string.IsNullOrEmpty(progress.Message))
            {
                tab.RunningText = progress.Message;
            }

            bool current = tab == Current;
            foreach (QueryResultSet set in progress.ResultSets)
            {
                if (tab.ResultSets.Count < SqlQueryLimits.MaxResultSets)
                {
                    tab.ResultSets.Add(set);
                    if (current)
                    {
                        lstResultSets.Items.Add(new ResultSetItem(set, tab.ResultSets.Count));
                        if (lstResultSets.Items.Count == 1)
                        {
                            lstResultSets.SelectedIndex = 0;
                        }
                    }
                }
            }

            foreach (QueryMessage message in progress.Messages)
            {
                tab.Messages.Add(message);
                if (current)
                {
                    AppendMessage(tab, message);
                }
            }

            UpdateExecStatusWhileRunning();
        }

        private void ShowResult(EditorTab tab, QueryExecutionResult result)
        {
            tab.LastResult = result;
            tab.ResultSets.Clear();
            foreach (QueryResultSet set in result.ResultSets)
            {
                tab.ResultSets.Add(set);
            }

            tab.Messages.Clear();
            foreach (QueryMessage message in result.Messages)
            {
                tab.Messages.Add(message);
            }

            if (!string.IsNullOrEmpty(result.HistoryError))
            {
                tab.Messages.Add(new QueryMessage { Kind = QueryMessageKind.Tool, Text = result.HistoryError });
            }

            Color color = result.Status == QueryExecutionStatus.Succeeded ? AppTheme.Success
                : result.Status == QueryExecutionStatus.Cancelled ? AppTheme.Warning
                : AppTheme.Danger;
            SetTabStatus(tab, Summary(result), color);
            if (tab == Current)
            {
                RenderResults(tab);
                bool problems = result.Status != QueryExecutionStatus.Succeeded || result.FirstError != null;
                tabResults.SelectedTab = problems || tab.ResultSets.Count == 0 ? tabPageMessages : tabPageResults;
                if (tabResults.SelectedTab == tabPageHistory)
                {
                    LoadHistory();
                }
            }

            _status.SetStatus(Summary(result), result.Status == QueryExecutionStatus.Succeeded ? BadgeKind.Success : BadgeKind.Warning);
        }

        private static string Summary(QueryExecutionResult result)
        {
            var text = new StringBuilder();
            switch (result.Status)
            {
                case QueryExecutionStatus.Succeeded:
                    text.Append(result.FirstError == null ? "Query executed successfully" : "Query completed with errors");
                    break;
                case QueryExecutionStatus.Cancelled:
                    text.Append("Query cancelled");
                    break;
                case QueryExecutionStatus.Refused:
                    text.Append("Not run: ").Append(FirstLine(result.Message));
                    return text.ToString();
                default:
                    text.Append("Query completed with errors");
                    break;
            }

            text.Append("  ·  ").Append(FormatDuration(result.Duration));
            text.Append("  ·  ").Append(result.RowsReturned.ToString("N0", CultureInfo.CurrentCulture)).Append(" row(s) returned");
            if (result.RowsAffected.HasValue)
            {
                text.Append("  ·  ").Append(result.RowsAffected.Value.ToString("N0", CultureInfo.CurrentCulture)).Append(" row(s) affected");
            }

            if (result.BatchCount > 1)
            {
                text.Append("  ·  batches ").Append(result.BatchesRun).Append('/').Append(result.BatchCount);
            }

            if (result.FirstError != null)
            {
                text.Append("  ·  Msg ").Append(result.FirstError.Number.ToString(CultureInfo.InvariantCulture));
                if (result.FirstError.Line > 0)
                {
                    text.Append(" at line ").Append(result.FirstError.Line.ToString(CultureInfo.InvariantCulture));
                }
            }

            if (result.ReadOnly)
            {
                text.Append("  ·  read-only");
            }

            return text.ToString();
        }

        private void BtnCancel_Click(object sender, EventArgs e)
        {
            CancelCurrent();
        }

        private void CancelCurrent()
        {
            EditorTab tab = Current;
            CancellationTokenSource run = tab == null ? null : tab.Run;
            if (run != null && !run.IsCancellationRequested)
            {
                run.Cancel();
                tab.RunningText = "Cancelling...";
                UpdateExecStatusWhileRunning();
                UpdateButtons();
            }
        }

        private void UpdateExecStatusWhileRunning()
        {
            EditorTab tab = Current;
            if (tab == null || !tab.Running || tab.RunStartedUtc == null)
            {
                return;
            }

            TimeSpan elapsed = DateTime.UtcNow - tab.RunStartedUtc.Value;
            string text = (tab.RunningText ?? "Checking the query") + "...  " + FormatDuration(elapsed)
                          + (tab.ResultSets.Count > 0 ? "  ·  " + tab.ResultSets.Sum(r => r.TotalRows).ToString("N0", CultureInfo.CurrentCulture) + " row(s) so far" : string.Empty);
            // One line only (AutoEllipsis); the full text is in the tooltip.
            lblExecStatus.Text = (text ?? string.Empty).Replace("\r", " ").Replace("\n", " ");
            toolTip.SetToolTip(lblExecStatus, text);
            lblExecStatus.ForeColor = AppTheme.Info;
        }

        private void SetTabStatus(EditorTab tab, string text, Color color)
        {
            tab.StatusText = text;
            tab.StatusColor = color;
            if (tab == Current)
            {
                SetExecStatus(text, color);
            }
        }

        private void SetExecStatus(string text, Color color)
        {
            lblExecStatus.Text = text;
            lblExecStatus.ForeColor = color == Color.Empty ? AppTheme.TextSecondary : color;
        }

        // ------------------------------------------------------------------ transactions

        private async void BtnCommit_Click(object sender, EventArgs e)
        {
            await EndTransaction(true);
        }

        private async void BtnRollback_Click(object sender, EventArgs e)
        {
            await EndTransaction(false);
        }

        private async Task EndTransaction(bool commit)
        {
            EditorTab tab = Current;
            if (tab == null || tab.Running)
            {
                return;
            }

            if (commit && tab.Query.IsProduction && !_dialogs.Confirm(Title, "Commit the open transaction on the PRODUCTION database " + tab.Query.DatabaseName + "?"))
            {
                return;
            }

            try
            {
                btnCommit.Enabled = btnRollback.Enabled = false;
                OperationResult result = commit ? await _queries.CommitAsync(tab.Query) : await _queries.RollbackAsync(tab.Query);
                if (IsDisposed)
                {
                    return;
                }

                SetTabStatus(tab, result.Message, result.Succeeded ? AppTheme.Success : AppTheme.Danger);
                if (!result.Succeeded)
                {
                    _dialogs.ShowWarning(Title, result.Message);
                }

                tab.Messages.Add(new QueryMessage { Kind = QueryMessageKind.Tool, Text = result.Message });
                if (tab == Current)
                {
                    AppendMessage(tab, tab.Messages[tab.Messages.Count - 1]);
                }
            }
            catch (Exception ex)
            {
                HandleUnexpected(commit ? "Commit" : "Rollback", ex);
            }
            finally
            {
                if (!IsDisposed)
                {
                    ShowTarget();
                    UpdateTransaction();
                }
            }
        }

        private void UpdateTransaction()
        {
            EditorTab tab = Current;
            if (tab == null)
            {
                return;
            }

            QueryTab query = tab.Query;
            if (query.ConnectionChangePending)
            {
                lblTransaction.Text = "Connection changed: commit or roll back this tab's transaction";
                lblTransaction.ForeColor = AppTheme.Danger;
            }
            else if (query.HasOpenTransaction)
            {
                lblTransaction.Text = "Open transaction (@@TRANCOUNT " + query.TransactionCount.ToString(CultureInfo.InvariantCulture) + ")";
                lblTransaction.ForeColor = AppTheme.Warning;
            }
            else
            {
                lblTransaction.Text = "No open transaction";
                lblTransaction.ForeColor = AppTheme.TextMuted;
            }

            lblTransaction.Font = query.HasOpenTransaction ? AppTheme.SemiboldFont : AppTheme.BaseFont;
            btnCommit.Enabled = btnRollback.Enabled = query.HasOpenTransaction && !tab.Running;
            UpdateTabTitle(tab);
        }

        // ------------------------------------------------------------------ results and messages

        private void RenderResults(EditorTab tab)
        {
            lstResultSets.BeginUpdate();
            try
            {
                lstResultSets.Items.Clear();
                for (int i = 0; i < tab.ResultSets.Count; i++)
                {
                    lstResultSets.Items.Add(new ResultSetItem(tab.ResultSets[i], i + 1));
                }
            }
            finally
            {
                lstResultSets.EndUpdate();
            }

            if (lstResultSets.Items.Count > 0)
            {
                lstResultSets.SelectedIndex = 0;
            }
            else
            {
                ShowResultSet(null);
            }

            rtbMessages.Clear();
            tab.MessageLines.Clear();
            foreach (QueryMessage message in tab.Messages)
            {
                AppendMessage(tab, message);
            }

            tabPageResults.Text = tab.ResultSets.Count > 1 ? "Results (" + tab.ResultSets.Count + ")" : "Results";
            int errors = tab.Messages.Count(m => m.Kind == QueryMessageKind.Error);
            tabPageMessages.Text = errors > 0 ? "Messages (" + errors + " error" + (errors == 1 ? ")" : "s)") : "Messages";
        }

        private void LstResultSets_SelectedIndexChanged(object sender, EventArgs e)
        {
            var item = lstResultSets.SelectedItem as ResultSetItem;
            ShowResultSet(item == null ? null : item.Set);
        }

        private void ShowResultSet(QueryResultSet set)
        {
            if (ReferenceEquals(set, _shownSet) && set != null)
            {
                return;
            }

            _shownSet = set;
            dgvResults.SuspendLayout();
            try
            {
                dgvResults.RowCount = 0;
                dgvResults.Columns.Clear();
                if (set == null)
                {
                    lblResultInfo.Text = Current != null && Current.Running ? "Waiting for results..." : "No result sets. Statements that return rows (SELECT, some EXEC) show their rows here.";
                    return;
                }

                var widths = new int[set.Columns.Count];
                for (int c = 0; c < set.Columns.Count; c++)
                {
                    QueryResultColumn column = set.Columns[c];
                    var gridColumn = new DataGridViewTextBoxColumn
                    {
                        HeaderText = string.IsNullOrEmpty(column.Name) ? "(No column name)" : column.Name,
                        ToolTipText = column.DataTypeName,
                        SortMode = DataGridViewColumnSortMode.NotSortable,
                        MinimumWidth = UiScale.Px(40),
                        Width = UiScale.Px(Math.Max(70, Math.Min(320, 9 * Math.Max(HeaderLength(column), SampleLength(set, c)) + 24))),
                        ReadOnly = true
                    };
                    if (IsNumeric(column.DataTypeName))
                    {
                        gridColumn.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    }

                    dgvResults.Columns.Add(gridColumn);
                }

                dgvResults.RowCount = set.Rows.Count;
                string info = set.Rows.Count.ToString("N0", CultureInfo.CurrentCulture) + " row(s) · " + set.Columns.Count + " column(s) · batch " + set.BatchNumber;
                if (set.Truncated)
                {
                    info = "Showing the first " + set.Rows.Count.ToString("N0", CultureInfo.CurrentCulture) + " of " + set.TotalRows.ToString("N0", CultureInfo.CurrentCulture)
                           + " rows (Max rows) · " + set.Columns.Count + " column(s) · batch " + set.BatchNumber;
                }

                if (set.TruncatedValues > 0)
                {
                    info += " · " + set.TruncatedValues.ToString("N0", CultureInfo.CurrentCulture) + " long value(s) cut at "
                            + SqlQueryLimits.MaxValueLength.ToString("N0", CultureInfo.CurrentCulture) + " characters";
                }

                lblResultInfo.Text = info + ".  Select cells and press Ctrl+C to copy them with their headers.";
            }
            finally
            {
                dgvResults.ResumeLayout();
            }
        }

        private static int HeaderLength(QueryResultColumn column)
        {
            return string.IsNullOrEmpty(column.Name) ? 16 : column.Name.Length;
        }

        private static int SampleLength(QueryResultSet set, int column)
        {
            int longest = 4;
            foreach (object[] row in set.Rows.Take(30))
            {
                longest = Math.Max(longest, Math.Min(40, Display(row[column]).Length));
            }

            return longest;
        }

        private static bool IsNumeric(string type)
        {
            switch ((type ?? string.Empty).ToLowerInvariant())
            {
                case "int":
                case "bigint":
                case "smallint":
                case "tinyint":
                case "decimal":
                case "numeric":
                case "money":
                case "smallmoney":
                case "float":
                case "real":
                    return true;
                default:
                    return false;
            }
        }

        private void DgvResults_CellValueNeeded(object sender, DataGridViewCellValueEventArgs e)
        {
            QueryResultSet set = _shownSet;
            if (set == null || e.RowIndex < 0 || e.RowIndex >= set.Rows.Count)
            {
                return;
            }

            object[] row = set.Rows[e.RowIndex];
            e.Value = e.ColumnIndex < row.Length ? Display(row[e.ColumnIndex]) : string.Empty;
        }

        private void DgvResults_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            QueryResultSet set = _shownSet;
            if (set == null || e.RowIndex < 0 || e.RowIndex >= set.Rows.Count)
            {
                return;
            }

            object[] row = set.Rows[e.RowIndex];
            if (e.ColumnIndex < row.Length && (row[e.ColumnIndex] == null || row[e.ColumnIndex] is DBNull))
            {
                e.CellStyle.ForeColor = AppTheme.TextMuted;
                e.CellStyle.BackColor = Color.FromArgb(255, 251, 235);
            }
        }

        /// <summary>The cell text the way SSMS shows it: NULL, 0x hex, ISO dates, invariant numbers.</summary>
        private static string Display(object value)
        {
            if (value == null || value is DBNull)
            {
                return "NULL";
            }

            string text;
            if (value is byte[])
            {
                var bytes = (byte[])value;
                var hex = new StringBuilder(2 + Math.Min(bytes.Length, MaxDisplayChars / 2) * 2).Append("0x");
                for (int i = 0; i < bytes.Length && hex.Length < MaxDisplayChars; i++)
                {
                    hex.Append(bytes[i].ToString("X2", CultureInfo.InvariantCulture));
                }

                text = hex.ToString();
            }
            else if (value is DateTime)
            {
                var date = (DateTime)value;
                text = date.TimeOfDay == TimeSpan.Zero && date.Kind == DateTimeKind.Unspecified && date.Millisecond == 0
                    ? date.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture)
                    : date.ToString("yyyy-MM-dd HH:mm:ss.fffffff", CultureInfo.InvariantCulture).TrimEnd('0').TrimEnd('.');
            }
            else if (value is DateTimeOffset)
            {
                text = ((DateTimeOffset)value).ToString("yyyy-MM-dd HH:mm:ss.fffffff zzz", CultureInfo.InvariantCulture);
            }
            else if (value is bool)
            {
                text = (bool)value ? "1" : "0";
            }
            else if (value is IFormattable)
            {
                text = ((IFormattable)value).ToString(null, CultureInfo.InvariantCulture);
            }
            else
            {
                text = value.ToString();
            }

            if (text.Length > MaxDisplayChars)
            {
                text = text.Substring(0, MaxDisplayChars) + "…";
            }

            return text.IndexOf('\n') >= 0 || text.IndexOf('\r') >= 0 ? text.Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ') : text;
        }

        private void AppendMessage(EditorTab tab, QueryMessage message)
        {
            Color color;
            bool bold = false;
            switch (message.Kind)
            {
                case QueryMessageKind.Error:
                    color = AppTheme.Danger;
                    bold = true;
                    break;
                case QueryMessageKind.Tool:
                    color = AppTheme.Info;
                    break;
                case QueryMessageKind.RowsAffected:
                    color = AppTheme.TextSecondary;
                    break;
                default:
                    color = AppTheme.TextPrimary;
                    break;
            }

            int line = rtbMessages.GetLineFromCharIndex(rtbMessages.TextLength);
            string text = message.ToString().Replace("\r\n", "\n");
            if (message.Kind == QueryMessageKind.Error && message.Line > 0)
            {
                int lines = text.Count(c => c == '\n') + 1;
                for (int i = 0; i < lines; i++)
                {
                    tab.MessageLines[line + i] = message.Line;
                }
            }

            rtbMessages.SelectionStart = rtbMessages.TextLength;
            rtbMessages.SelectionLength = 0;
            rtbMessages.SelectionColor = color;
            rtbMessages.SelectionFont = bold ? new Font(rtbMessages.Font, FontStyle.Bold) : rtbMessages.Font;
            rtbMessages.AppendText(text + "\n");
        }

        private void RtbMessages_DoubleClick(object sender, EventArgs e)
        {
            EditorTab tab = Current;
            if (tab == null)
            {
                return;
            }

            int line = rtbMessages.GetLineFromCharIndex(rtbMessages.SelectionStart);
            int editorLine;
            if (tab.MessageLines.TryGetValue(line, out editorLine))
            {
                tab.Editor.GoToLine(editorLine);
            }
        }

        private void TabResults_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (tabResults.SelectedTab == tabPageHistory)
            {
                LoadHistory();
            }
        }

        // ------------------------------------------------------------------ history

        private void CboHistorySource_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadHistory();
        }

        private void BtnHistoryRefresh_Click(object sender, EventArgs e)
        {
            LoadHistory();
        }

        private void TxtHistoryFilter_TextChanged(object sender, EventArgs e)
        {
            FillHistory();
        }

        private async void LoadHistory()
        {
            _historyLoad?.Cancel();
            var load = new CancellationTokenSource();
            _historyLoad = load;
            _historyRows.Clear();
            try
            {
                if (cboHistorySource.SelectedIndex == HistoryRecorded)
                {
                    lblHistoryNote.Text = "Reading the recorded query executions...";
                    OperationResult<IReadOnlyList<DataOperationRecord>> result = await _queries.GetHistoryAsync(load.Token);
                    if (IsDisposed || load.IsCancellationRequested)
                    {
                        return;
                    }

                    if (!result.Succeeded)
                    {
                        FillHistory();
                        lblHistoryNote.Text = result.Message;
                        return;
                    }

                    foreach (DataOperationRecord record in result.Value)
                    {
                        _historyRows.Add(HistoryRow.From(record));
                    }

                    lblHistoryNote.Text = "Query executions recorded in the application database for this server: who, where, what kind of statements, "
                                          + "results and the SHA-256 of the text - never the SQL text or values.";
                }
                else
                {
                    foreach (LocalQueryHistoryEntry entry in _queries.GetLocalHistory())
                    {
                        _historyRows.Add(HistoryRow.From(entry));
                    }

                    lblHistoryNote.Text = "Your recent queries are kept on this computer only, encrypted for your Windows account, with passwords and secrets masked. "
                                          + "Double-click one to open it in a new tab (it is not run).";
                }

                FillHistory();
            }
            catch (Exception ex)
            {
                HandleUnexpected("Reading the query history", ex);
            }
        }

        private void FillHistory()
        {
            string filter = txtHistoryFilter.Text.Trim();
            dgvHistory.SuspendLayout();
            try
            {
                dgvHistory.Rows.Clear();
                foreach (HistoryRow row in _historyRows)
                {
                    if (filter.Length > 0 && row.SearchText.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    int index = dgvHistory.Rows.Add(row.ExecutedLocal.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.CurrentCulture), row.Where, row.Status,
                        row.DurationMs.HasValue ? FormatDuration(TimeSpan.FromMilliseconds(row.DurationMs.Value)) : string.Empty,
                        row.RowsReturned.HasValue ? row.RowsReturned.Value.ToString("N0", CultureInfo.CurrentCulture) : string.Empty,
                        row.RowsAffected.HasValue ? row.RowsAffected.Value.ToString("N0", CultureInfo.CurrentCulture) : string.Empty,
                        row.ErrorNumber.HasValue ? row.ErrorNumber.Value.ToString(CultureInfo.InvariantCulture) : string.Empty,
                        row.Preview);
                    dgvHistory.Rows[index].Tag = row;
                }
            }
            finally
            {
                dgvHistory.ResumeLayout();
            }

            UpdateButtons();
        }

        private void DgvHistory_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != colHistStatus.Index)
            {
                return;
            }

            string status = Convert.ToString(e.Value, CultureInfo.InvariantCulture);
            e.CellStyle.ForeColor = status == "Succeeded" ? AppTheme.Success : status == "Cancelled" || status == "Refused" ? AppTheme.Warning : AppTheme.Danger;
        }

        private void DgvHistory_SelectionChanged(object sender, EventArgs e)
        {
            UpdateButtons();
        }

        private void DgvHistory_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                OpenHistory();
            }
        }

        private void BtnHistoryOpen_Click(object sender, EventArgs e)
        {
            OpenHistory();
        }

        private HistoryRow SelectedHistory()
        {
            return dgvHistory.CurrentRow == null ? null : dgvHistory.CurrentRow.Tag as HistoryRow;
        }

        private void OpenHistory()
        {
            HistoryRow row = SelectedHistory();
            if (row == null || row.Text == null)
            {
                return;
            }

            EditorTab tab = NewTab(row.Text, null);
            SetTabStatus(tab, "Opened from the history (run on " + row.Where + "). Nothing was run: this tab runs in " + tab.Query.DatabaseName + ".", AppTheme.TextSecondary);
        }

        private void BtnHistoryClear_Click(object sender, EventArgs e)
        {
            if (!_dialogs.Confirm(Title, "Remove all your recent queries from this computer? The recorded executions in the application database are not affected."))
            {
                return;
            }

            _queries.ClearLocalHistory();
            LoadHistory();
        }

        // ------------------------------------------------------------------ completion

        private async void LoadCatalog(EditorTab tab, bool refresh)
        {
            if (tab.LoadingCatalog || !_activeConnection.IsConnected || tab.Query.DatabaseName == null)
            {
                return;
            }

            tab.LoadingCatalog = true;
            try
            {
                OperationResult<SqlCompletionCatalog> result = await _queries.GetCatalogAsync(tab.Query, refresh, CancellationToken.None);
                if (!IsDisposed && result.Succeeded && string.Equals(result.Value.DatabaseName, tab.Query.DatabaseName, StringComparison.OrdinalIgnoreCase))
                {
                    tab.Editor.Catalog = result.Value;
                }
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Loading the completion names failed");
            }
            finally
            {
                tab.LoadingCatalog = false;
            }
        }

        // ------------------------------------------------------------------ keys, buttons, helpers

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.F5:
                case Keys.Control | Keys.E:
                    Run(QueryExecutionScope.Default);
                    return true;
                case Keys.Control | Keys.Shift | Keys.E:
                    Run(QueryExecutionScope.Selection);
                    return true;
                case Keys.Control | Keys.F5:
                    Run(QueryExecutionScope.CurrentBatch);
                    return true;
                case Keys.Shift | Keys.F5:
                    Run(QueryExecutionScope.All);
                    return true;
                case Keys.Alt | Keys.Pause:
                case Keys.Control | Keys.Cancel:
                    CancelCurrent();
                    return true;
                case Keys.Control | Keys.N:
                    NewTab(null, null);
                    return true;
                case Keys.Control | Keys.O:
                    BtnOpen_Click(this, EventArgs.Empty);
                    return true;
                case Keys.Control | Keys.S:
                    BtnSave_Click(this, EventArgs.Empty);
                    return true;
                case Keys.Control | Keys.W:
                case Keys.Control | Keys.F4:
                    BtnCloseTab_Click(this, EventArgs.Empty);
                    return true;
                case Keys.Control | Keys.F:
                    ShowFind(false);
                    return true;
                case Keys.Control | Keys.H:
                    ShowFind(true);
                    return true;
                case Keys.F3:
                    if (!_find.FindAgain())
                    {
                        ShowFind(false);
                    }

                    return true;
                case Keys.Control | Keys.Shift | Keys.F:
                    BtnFormat_Click(this, EventArgs.Empty);
                    return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void UpdateButtons()
        {
            EditorTab tab = Current;
            bool connected = _activeConnection.IsConnected && tab != null && tab.Query.ServerName != null;
            bool running = tab != null && tab.Running;
            bool hasText = tab != null && tab.Editor.SqlText.Trim().Length > 0;
            bool ready = connected && !running && hasText && !tab.Query.ConnectionChangePending;
            _gate.Apply(btnExecute, AppPermission.RunQueries, ready);
            _gate.Apply(btnExecuteSelected, AppPermission.RunQueries, ready && tab.Editor.SelectionLength > 0);
            _gate.Apply(btnExecuteBatch, AppPermission.RunQueries, ready);
            _gate.Apply(btnExecuteAll, AppPermission.RunQueries, ready);
            btnCancel.Enabled = running && tab.Run != null && !tab.Run.IsCancellationRequested;
            cboDatabase.Enabled = connected && !running && !tab.Query.HasOpenTransaction && _target != null;
            chkReadOnly.Enabled = tab != null && !running && tab.Query.ForcedReadOnlyReason == null;
            btnFormat.Enabled = btnComment.Enabled = btnUncomment.Enabled = btnClear.Enabled = tab != null && !running && hasText;
            btnSave.Enabled = btnSaveAs.Enabled = tab != null && hasText;
            btnCloseTab.Enabled = tab != null && !running;
            btnRefresh.Text = _activeConnection.IsConnected ? "&Refresh" : "&Connect...";
            HistoryRow history = SelectedHistory();
            btnHistoryOpen.Enabled = history != null && history.Text != null;
            btnHistoryClear.Enabled = cboHistorySource.SelectedIndex == HistoryLocal && _historyRows.Count > 0;
            if (tab != null && tab.Editor.Focused)
            {
                UpdatePosition();
            }
        }

        private void UpdatePosition()
        {
            EditorTab tab = Current;
            if (tab == null)
            {
                lblPosition.Text = string.Empty;
                return;
            }

            lblPosition.Text = "Ln " + tab.Editor.CaretLine.ToString(CultureInfo.CurrentCulture) + ", Col " + tab.Editor.CaretColumn.ToString(CultureInfo.CurrentCulture)
                               + (tab.Editor.SelectionLength > 0 ? "  (" + tab.Editor.SelectionLength.ToString(CultureInfo.CurrentCulture) + " sel)" : string.Empty);
            bool selected = tab.Editor.SelectionLength > 0;
            if (btnExecuteSelected.Enabled != selected && !tab.Running)
            {
                UpdateButtonsLight(tab);
            }
        }

        private void UpdateButtonsLight(EditorTab tab)
        {
            bool ready = _activeConnection.IsConnected && tab.Query.ServerName != null && !tab.Running && !tab.Query.ConnectionChangePending
                         && tab.Editor.SqlText.Trim().Length > 0;
            _gate.Apply(btnExecuteSelected, AppPermission.RunQueries, ready && tab.Editor.SelectionLength > 0);
        }

        private string CurrentFingerprint()
        {
            ActiveConnection connection = _activeConnection.Current;
            return connection == null ? null : connection.Settings.GetConnectionFingerprint();
        }

        private static string FormatDuration(TimeSpan duration)
        {
            return duration.TotalHours >= 1
                ? duration.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture)
                : duration.ToString(@"mm\:ss\.fff", CultureInfo.InvariantCulture);
        }

        private static string FirstLine(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            int newline = text.IndexOfAny(new[] { '\r', '\n' });
            return newline < 0 ? text : text.Substring(0, newline);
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

        /// <summary>One query tab of the window: the service's tab, its editor and its last results.</summary>
        private sealed class EditorTab
        {
            public QueryTab Query;
            public TabPage Page;
            public SqlEditorControl Editor;
            public string FilePath;
            public string DefaultName;
            public bool ReadOnly;
            public bool Running;
            public bool LoadingCatalog;
            public CancellationTokenSource Run;
            public DateTime? RunStartedUtc;
            public string RunningText;
            public string StatusText;
            public Color StatusColor;
            public QueryExecutionResult LastResult;
            public readonly List<QueryResultSet> ResultSets = new List<QueryResultSet>();
            public readonly List<QueryMessage> Messages = new List<QueryMessage>();

            /// <summary>Line of the Messages box -> editor line of the error shown there.</summary>
            public readonly Dictionary<int, int> MessageLines = new Dictionary<int, int>();

            public string Name => FilePath == null ? DefaultName : Path.GetFileName(FilePath);
        }

        private sealed class ResultSetItem
        {
            public ResultSetItem(QueryResultSet set, int number)
            {
                Set = set;
                Number = number;
            }

            public QueryResultSet Set { get; }

            public int Number { get; }

            public override string ToString()
            {
                return "Result " + Number + "  ·  " + Set.TotalRows.ToString("N0", CultureInfo.CurrentCulture) + " row(s)" + (Set.Truncated ? " (cut)" : string.Empty);
            }
        }

        /// <summary>A row of the history grid, from the local history (with text) or the recorded executions (metadata only).</summary>
        private sealed class HistoryRow
        {
            public DateTime ExecutedLocal;
            public string Where;
            public string Status;
            public long? DurationMs;
            public long? RowsReturned;
            public long? RowsAffected;
            public int? ErrorNumber;
            public string Text;
            public string Preview;
            public string SearchText;

            public static HistoryRow From(LocalQueryHistoryEntry entry)
            {
                string preview = Collapse(entry.Text);
                return new HistoryRow
                {
                    ExecutedLocal = entry.ExecutedUtc.ToLocalTime(),
                    Where = entry.ServerName + " / " + entry.DatabaseName + (entry.ReadOnly ? " (read-only)" : string.Empty),
                    Status = entry.Status,
                    DurationMs = entry.DurationMs,
                    RowsReturned = entry.RowsReturned,
                    RowsAffected = entry.RowsAffected,
                    ErrorNumber = entry.ErrorNumber,
                    Text = entry.Text,
                    Preview = preview,
                    SearchText = entry.ServerName + " " + entry.DatabaseName + " " + entry.Status + " " + entry.FileName + " " + entry.Text
                };
            }

            public static HistoryRow From(DataOperationRecord record)
            {
                string details = record.ExecutedBy + (string.IsNullOrEmpty(record.SourceName) ? string.Empty : " · " + record.SourceName) + " · " + record.Details;
                return new HistoryRow
                {
                    ExecutedLocal = record.StartedUtc.ToLocalTime(),
                    Where = record.DatabaseName + (record.IsProduction ? " (production)" : string.Empty),
                    Status = record.Status.ToString(),
                    DurationMs = record.DurationMs,
                    RowsReturned = record.RowsReturned,
                    RowsAffected = record.RowsAffected,
                    ErrorNumber = record.ErrorNumber,
                    Preview = details,
                    SearchText = record.DatabaseName + " " + record.Status + " " + details + " " + record.ObjectName
                };
            }

            private static string Collapse(string text)
            {
                if (string.IsNullOrEmpty(text))
                {
                    return string.Empty;
                }

                var builder = new StringBuilder(Math.Min(text.Length, 300));
                bool space = false;
                foreach (char c in text)
                {
                    if (char.IsWhiteSpace(c))
                    {
                        space = builder.Length > 0;
                        continue;
                    }

                    if (space)
                    {
                        builder.Append(' ');
                        space = false;
                    }

                    builder.Append(c);
                    if (builder.Length >= 300)
                    {
                        builder.Append('…');
                        break;
                    }
                }

                return builder.ToString();
            }
        }
    }
}
