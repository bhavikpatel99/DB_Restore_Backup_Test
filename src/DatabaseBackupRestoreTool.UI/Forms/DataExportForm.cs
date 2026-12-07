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
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Reporting;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.Export;
using DatabaseBackupRestoreTool.UI.Controls;
using DatabaseBackupRestoreTool.UI.Infrastructure;
using DatabaseBackupRestoreTool.UI.Models;
using DatabaseBackupRestoreTool.UI.Navigation;
using DatabaseBackupRestoreTool.UI.Services;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Forms
{
    /// <summary>
    /// Data Export module (Phase 11): choose a database of the connected server and one or more tables; per table choose
    /// the columns, filters and sorting and preview the records; choose the format (Excel, CSV, JSON, XML or SQL INSERT),
    /// what to export (data, structure or both) and the folder; check the plan, export, and review or save the report.
    /// Filter values stay in this window: they are sent to SQL Server as parameters and never logged.
    /// </summary>
    public partial class DataExportForm : Form, IModulePage, IApplicationCloseGuard, IModuleRequestTarget
    {
        private const int PreviewRows = 100;
        private const int MaxCellText = 500;
        private const string AllSchemas = "(all schemas)";
        private const string Ascending = "Ascending";
        private const string Descending = "Descending";

        private static readonly ExportFilterOperator[] Operators = (ExportFilterOperator[])Enum.GetValues(typeof(ExportFilterOperator));

        private readonly IDataExportService _export;
        private readonly IActiveConnectionContext _activeConnection;
        private readonly INavigationService _navigation;
        private readonly IDialogService _dialogs;
        private readonly IStatusService _status;
        private readonly IAppLogger _logger;
        private readonly RoleGate _gate;

        private readonly List<ImportTableItem> _tables = new List<ImportTableItem>();
        private readonly HashSet<string> _checked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, TableState> _states = new Dictionary<string, TableState>(StringComparer.OrdinalIgnoreCase);
        private ExportTarget _target;
        private string _loadedFingerprint;
        private TableState _current;
        private ExportPlan _plan;
        private ExportRequest _planRequest;
        private string _planKey;
        private ExportResult _lastResult;
        private string _lastProgressMessage;
        private bool _isBusy;
        private bool _isRunning;
        private bool _suppressEvents;
        private CancellationTokenSource _operation;

        public DataExportForm(
            IDataExportService export,
            IActiveConnectionContext activeConnection,
            INavigationService navigation,
            IDialogService dialogs,
            IStatusService status,
            IAppLogger logger,
            IAuthorizationService authorization)
        {
            _export = export;
            _activeConnection = activeConnection;
            _navigation = navigation;
            _dialogs = dialogs;
            _status = status;
            _logger = logger.ForContext<DataExportForm>();

            _gate = new RoleGate(authorization, this, UpdateButtons);
            InitializeComponent();
            _gate.ToolTip = toolTip;
            Disposed += (sender, e) => _gate.Dispose();
            FillChoices();
            ApplyTheme();
            UpdateFormatControls();
            ShowNotConnected();

            _activeConnection.Changed += ActiveConnection_Changed;
            Disposed += (sender, e) =>
            {
                _activeConnection.Changed -= ActiveConnection_Changed;
                CancelOperation();
            };
        }

        // ------------------------------------------------------------------ IModulePage / close guard

        // Set by a request from another page; applied once the databases and tables are loaded.
        private string _requestedDatabase;
        private string _requestedTable;

        public void OnNavigatedTo()
        {
            if (_isRunning)
            {
                return;
            }

            string fingerprint = CurrentFingerprint();
            if (fingerprint == null)
            {
                _requestedDatabase = _requestedTable = null;
                ShowNotConnected();
            }
            else if (_target == null || fingerprint != _loadedFingerprint)
            {
                LoadTarget(true);
            }
            else if (_requestedDatabase != null)
            {
                ApplyRequest();
            }
        }

        /// <summary>Another page (the Database Explorer) asks to export a table: it is ticked and selected, nothing is written.</summary>
        public void Accept(ModuleRequest request)
        {
            var table = request as OpenTableRequest;
            if (table == null)
            {
                return;
            }

            if (_isRunning)
            {
                _status.SetStatus("An export is running; tick " + table.FullName + " when it has finished.", BadgeKind.Warning);
                return;
            }

            _requestedDatabase = table.DatabaseName;
            _requestedTable = table.FullName;
        }

        private void ApplyRequest()
        {
            string database = _requestedDatabase;
            _requestedDatabase = null;
            ExportDatabaseItem item = cboDatabase.Items.Cast<ExportDatabaseItem>().FirstOrDefault(d => string.Equals(d.Name, database, StringComparison.OrdinalIgnoreCase));
            if (item == null)
            {
                _requestedTable = null;
                _status.SetStatus("Data cannot be exported from " + database + " here (system database, the tool's database, or not available).", BadgeKind.Warning);
                return;
            }

            if (SelectedDatabase() == item && _tables.Count > 0)
            {
                ApplyRequestedTable();
            }
            else if (SelectedDatabase() == item)
            {
                LoadTables(true);
            }
            else
            {
                cboDatabase.SelectedItem = item;
            }
        }

        /// <summary>Ticks and selects the requested table (clearing the list filters so it is visible).</summary>
        private void ApplyRequestedTable()
        {
            string name = _requestedTable;
            _requestedTable = null;
            if (name == null)
            {
                return;
            }

            ImportTableItem table = _tables.FirstOrDefault(t => string.Equals(t.FullName, name, StringComparison.OrdinalIgnoreCase));
            if (table == null)
            {
                _status.SetStatus(name + " was not found in " + (SelectedDatabase() == null ? "the database" : SelectedDatabase().Name) + ".", BadgeKind.Warning);
                return;
            }

            _suppressEvents = true;
            try
            {
                txtSearch.Text = string.Empty;
                if (cboSchema.Items.Contains(AllSchemas))
                {
                    cboSchema.SelectedItem = AllSchemas;
                }
            }
            finally
            {
                _suppressEvents = false;
            }

            _checked.Add(table.FullName);
            InvalidatePlan();
            FillTableList();
            for (int i = 0; i < clbTables.Items.Count; i++)
            {
                if (((ComboItem<ImportTableItem>)clbTables.Items[i]).Value.FullName == table.FullName)
                {
                    clbTables.SelectedIndex = i;
                    break;
                }
            }

            _status.SetStatus(table.FullName + " is ticked. Choose the columns, filters and file options, then export.");
        }

        public bool CanNavigateAway()
        {
            // A running export continues; its progress stays on this page.
            return true;
        }

        public bool CanCloseApplication()
        {
            if (!_isRunning)
            {
                return true;
            }

            _dialogs.ShowWarning("Data Export", "An export is running. Cancel it (the incomplete file is deleted) or wait until it has finished before closing the application.");
            return false;
        }

        // ------------------------------------------------------------------ setup

        private void FillChoices()
        {
            _suppressEvents = true;
            try
            {
                foreach (ExportFileFormat format in new[] { ExportFileFormat.Excel, ExportFileFormat.Csv, ExportFileFormat.Json, ExportFileFormat.Xml, ExportFileFormat.SqlInsert })
                {
                    cboFormat.Items.Add(new ComboItem<ExportFileFormat>(ExportFileOptions.Describe(format), format));
                }

                foreach (ExportContent content in new[] { ExportContent.DataOnly, ExportContent.StructureAndData, ExportContent.StructureOnly })
                {
                    cboContent.Items.Add(new ComboItem<ExportContent>(ExportFileOptions.Describe(content), content));
                }

                cboDelimiter.Items.AddRange(new object[]
                {
                    new ComboItem<char>("Comma ,", ','), new ComboItem<char>("Semicolon ;", ';'), new ComboItem<char>("Tab", '\t'), new ComboItem<char>("Pipe |", '|')
                });
                cboEncoding.Items.AddRange(new object[]
                {
                    new ComboItem<string>("UTF-8", "utf-8"), new ComboItem<string>("UTF-8 without BOM", "utf-8-nobom"),
                    new ComboItem<string>("UTF-16", "utf-16"), new ComboItem<string>("Windows-1252", "windows-1252")
                });
                cboMatch.Items.AddRange(new object[] { new ComboItem<bool>("all filters (AND)", true), new ComboItem<bool>("any filter (OR)", false) });
                foreach (ComboBox combo in new[] { cboFormat, cboContent, cboDelimiter, cboEncoding, cboMatch })
                {
                    combo.SelectedIndex = 0;
                }

                colFilterOperator.Items.AddRange(Operators.Select(o => (object)ExportFilter.Describe(o)).ToArray());
                colSortDirection.Items.AddRange(Ascending, Descending);
                txtFolder.Text = DefaultFolder();
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private static string DefaultFolder()
        {
            try
            {
                string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                return string.IsNullOrEmpty(documents) ? string.Empty : Path.Combine(documents, "Database Exports");
            }
            catch (PlatformNotSupportedException)
            {
                return string.Empty;
            }
        }

        private void ApplyTheme()
        {
            AutoScrollMinSize = new Size(UiScale.Px(1020), UiScale.Px(700));
            BackColor = tlpRoot.BackColor = tlpMain.BackColor = tlpLeft.BackColor = AppTheme.ContentBackground;
            lblSourceTitle.Font = lblOptionsTitle.Font = lblWorkTitle.Font = AppTheme.HeadingFont;
            lblSourceTitle.ForeColor = lblOptionsTitle.ForeColor = lblWorkTitle.ForeColor = AppTheme.TextPrimary;
            lblBannerTitle.Font = lblCurrentTable.Font = AppTheme.SemiboldFont;
            lblBannerTitle.ForeColor = lblCurrentTable.ForeColor = AppTheme.TextPrimary;
            foreach (Label label in new[] { lblBannerDetail, lblTablesInfo, lblOptionsNote, lblColumnsNote, lblFilterNote, lblPreviewNote, lblResultSummary, lblHistoryNote, lblProgress })
            {
                label.ForeColor = AppTheme.TextSecondary;
            }

            foreach (Label caption in new[] { lblDatabase, lblSchema, lblFormat, lblContent, lblFolder, lblFiles, lblFormatOptions, lblDelimiter, lblEncoding, lblNullText,
                         lblRowsPerInsert, lblStatements, lblMatch, lblSort, lblHistoryFilter })
            {
                caption.ForeColor = AppTheme.TextSecondary;
            }

            ThemeHelper.StylePrimaryButton(btnExport);
            foreach (Button button in new[] { btnRefresh, btnSelectAll, btnSelectNone, btnFolder, btnColumnsAll, btnColumnsNone, btnClearFilters, btnPreview, btnCount, btnCheck,
                         btnCancel, btnReport, btnOpenFolder, btnHistoryRefresh })
            {
                ThemeHelper.StyleSecondaryButton(button);
            }

            foreach (DataGridView grid in new[] { dgvColumns, dgvFilters, dgvSort, dgvPreview, dgvFiles, dgvResults, dgvHistory })
            {
                ThemeHelper.StyleGrid(grid);
            }

            foreach (DataGridView grid in new[] { dgvColumns, dgvFilters, dgvSort })
            {
                grid.ReadOnly = false;
                grid.RowTemplate.Height = UiScale.Px(26);
            }

            dgvFilters.AllowUserToAddRows = dgvSort.AllowUserToAddRows = true;
            dgvFilters.AllowUserToDeleteRows = dgvSort.AllowUserToDeleteRows = true;
            colColType.DefaultCellStyle.ForeColor = colColNotes.DefaultCellStyle.ForeColor = AppTheme.TextSecondary;
            colColNotes.DefaultCellStyle.Font = colResMessage.DefaultCellStyle.Font = colResFilter.DefaultCellStyle.Font = AppTheme.SmallFont;
            colResRows.DefaultCellStyle.Alignment = colHistRows.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            colHistStarted.DefaultCellStyle.ForeColor = colFileTables.DefaultCellStyle.ForeColor = AppTheme.TextSecondary;
            rtbPlan.BackColor = rtbLog.BackColor = rtbPreviewSql.BackColor = AppTheme.Surface;
            rtbPreviewSql.ForeColor = AppTheme.TextSecondary;
            clbTables.BorderStyle = BorderStyle.FixedSingle;
            foreach (TabPage page in tabWork.TabPages)
            {
                page.BackColor = AppTheme.Surface;
            }

            lblPreviewNote.Text = "Select a table and choose Preview to see its first " + PreviewRows + " records with the chosen columns, filters and sorting.";
            lblFilterNote.Text = "Values are sent as parameters and never logged.";
            toolTip.SetToolTip(cboDatabase, "Databases of the connected server. System databases and the tool's own database are not offered.");
            toolTip.SetToolTip(clbTables, "Tick the tables to export. Select a table to choose its columns, filters and sorting.");
            toolTip.SetToolTip(txtSearch, "Show only tables whose name contains this text");
            toolTip.SetToolTip(cboContent, "Structure: a CREATE TABLE script (columns, keys, constraints, indexes, foreign keys) that creates the table only if it does not exist");
            toolTip.SetToolTip(chkSingleFile, "Excel: one workbook with a sheet per table. SQL: one script. CSV, JSON and XML always write one file per table.");
            toolTip.SetToolTip(chkOverwrite, "Without this, the export stops when a file of the same name already exists");
            toolTip.SetToolTip(chkProtectFormulas, "Text that starts with =, +, - or @ is written with a leading apostrophe so spreadsheet programs do not run it as a formula");
            toolTip.SetToolTip(chkKeepIdentity, "Ticked: identity values are written with SET IDENTITY_INSERT. Cleared: the identity column is left out and SQL Server generates new values.");
            toolTip.SetToolTip(txtNullText, "What is written for NULL values (empty by default). An empty text value is written as \"\".");
            toolTip.SetToolTip(nudRowsPerInsert, "Rows per INSERT ... VALUES statement (1 to 1,000)");
            toolTip.SetToolTip(nudStatements, "A GO separator is written after this many INSERT statements");
            toolTip.SetToolTip(btnPreview, "Read the first " + PreviewRows + " records of the selected table with its columns, filters and sorting");
            toolTip.SetToolTip(btnCount, "Count the records the filters select");
            toolTip.SetToolTip(btnCheck, "Check the tables, filters, options and folder and list the files the export writes. Nothing is written.");
            toolTip.SetToolTip(btnExport, "Write the files. Each file is written under a temporary name and renamed when complete.");
            toolTip.SetToolTip(btnReport, "Save the export report as PDF, Excel, CSV or text");
        }

        // ------------------------------------------------------------------ target and tables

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
                OperationResult<ExportTarget> result;
                using (BeginOperation(announce ? "Reading the databases of the server..." : null))
                {
                    result = await _export.LoadTargetAsync(_operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    badgeTarget.SetStatus(new StatusDisplay("Error", BadgeKind.Danger));
                    lblBannerDetail.Text = result.Message;
                    _status.SetStatus(result.Message, BadgeKind.Danger);
                    return;
                }

                ShowTarget(result.Value);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Reading the databases", ex);
            }
        }

        private void ShowTarget(ExportTarget target)
        {
            _target = target;
            _loadedFingerprint = CurrentFingerprint();
            string previous = _requestedDatabase ?? (SelectedDatabase() == null ? target.ConnectedDatabase : SelectedDatabase().Name);
            _requestedDatabase = null;
            _suppressEvents = true;
            try
            {
                cboDatabase.Items.Clear();
                foreach (ExportDatabaseItem database in target.Databases.Where(d => d.CanExport))
                {
                    cboDatabase.Items.Add(database);
                }

                cboDatabase.SelectedItem = cboDatabase.Items.Cast<ExportDatabaseItem>().FirstOrDefault(d => string.Equals(d.Name, previous, StringComparison.OrdinalIgnoreCase));
            }
            finally
            {
                _suppressEvents = false;
            }

            UpdateBanner();
            if (SelectedDatabase() != null)
            {
                LoadTables(false);
            }
            else
            {
                ClearTables();
                _status.SetStatus("Select the database to export from.");
            }
        }

        private void ShowNotConnected()
        {
            _target = null;
            _loadedFingerprint = null;
            badgeTarget.SetStatus(new StatusDisplay("Not connected", BadgeKind.Neutral));
            lblBannerTitle.Text = "No database connection";
            lblBannerDetail.Text = "Connect to the server in Database Connections, then choose the database and tables to export.";
            cboDatabase.Items.Clear();
            ClearTables();
            UpdateButtons();
        }

        private void UpdateBanner()
        {
            if (_target == null)
            {
                return;
            }

            ExportDatabaseItem database = SelectedDatabase();
            bool production = database != null && database.IsProduction;
            badgeTarget.SetStatus(production ? new StatusDisplay("PRODUCTION", BadgeKind.Danger) : new StatusDisplay("Connected", BadgeKind.Success));
            lblBannerTitle.Text = _target.ServerName + (database == null ? string.Empty : " / " + database.Name);
            lblBannerDetail.Text = production
                ? "PRODUCTION database: exports need the DBA role. Exported files may contain sensitive data; store them securely."
                : "Exports only read: SELECT statements through the active connection. Filter values are parameters and are never logged.";
        }

        private void CboDatabase_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_suppressEvents)
            {
                return;
            }

            ClearTables();
            UpdateBanner();
            LoadTables(true);
        }

        private async void LoadTables(bool announce)
        {
            ExportDatabaseItem database = SelectedDatabase();
            if (database == null || _isBusy)
            {
                return;
            }

            try
            {
                OperationResult<IReadOnlyList<ImportTableItem>> result;
                using (BeginOperation(announce ? "Reading the tables of " + database.Name + "..." : null))
                {
                    result = await _export.ListTablesAsync(database.Name, _operation.Token);
                }

                if (IsDisposed || SelectedDatabase() != database)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    ClearTables();
                    lblTablesInfo.Text = result.Message;
                    _status.SetStatus(result.Message, BadgeKind.Danger);
                    return;
                }

                _tables.Clear();
                _tables.AddRange(result.Value);
                var present = new HashSet<string>(_tables.Select(t => t.FullName), StringComparer.OrdinalIgnoreCase);
                _checked.RemoveWhere(name => !present.Contains(name));
                foreach (string gone in _states.Keys.Where(name => !present.Contains(name)).ToList())
                {
                    _states.Remove(gone);
                }

                _suppressEvents = true;
                try
                {
                    string schema = cboSchema.SelectedItem as string;
                    cboSchema.Items.Clear();
                    cboSchema.Items.Add(AllSchemas);
                    foreach (string name in _tables.Select(t => t.Schema).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(s => s, StringComparer.OrdinalIgnoreCase))
                    {
                        cboSchema.Items.Add(name);
                    }

                    cboSchema.SelectedItem = schema != null && cboSchema.Items.Contains(schema) ? schema : AllSchemas;
                }
                finally
                {
                    _suppressEvents = false;
                }

                FillTableList();
                _status.SetStatus(_tables.Count == 0 ? database.Name + " has no user tables." : _tables.Count + " table(s) in " + database.Name + ". Tick the tables to export.");
                ApplyRequestedTable();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Reading the tables", ex);
            }
        }

        private void ClearTables()
        {
            _tables.Clear();
            _checked.Clear();
            _states.Clear();
            _current = null;
            _suppressEvents = true;
            try
            {
                cboSchema.Items.Clear();
                clbTables.Items.Clear();
            }
            finally
            {
                _suppressEvents = false;
            }

            lblTablesInfo.Text = string.Empty;
            ShowEditor(null);
            InvalidatePlan();
        }

        /// <summary>The tables that pass the schema and name filter; ticks come from the selection, not from the list.</summary>
        private void FillTableList()
        {
            string schema = cboSchema.SelectedItem as string;
            string search = txtSearch.Text.Trim();
            string selected = _current == null ? null : _current.FullName;
            _suppressEvents = true;
            try
            {
                clbTables.BeginUpdate();
                clbTables.Items.Clear();
                foreach (ImportTableItem table in _tables)
                {
                    if (schema != null && schema != AllSchemas && !string.Equals(table.Schema, schema, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (search.Length > 0 && table.FullName.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    var item = new ComboItem<ImportTableItem>(table.FullName + (table.RowCount.HasValue ? "   (" + table.RowCount.Value.ToString("N0", CultureInfo.CurrentCulture) + " rows)" : string.Empty), table);
                    int index = clbTables.Items.Add(item, _checked.Contains(table.FullName));
                    if (selected != null && string.Equals(table.FullName, selected, StringComparison.OrdinalIgnoreCase))
                    {
                        clbTables.SelectedIndex = index;
                    }
                }
            }
            finally
            {
                clbTables.EndUpdate();
                _suppressEvents = false;
            }

            UpdateTablesInfo();
            UpdateButtons();
        }

        private void TableFilter_Changed(object sender, EventArgs e)
        {
            if (!_suppressEvents)
            {
                FillTableList();
            }
        }

        private void ClbTables_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (_suppressEvents)
            {
                return;
            }

            var item = clbTables.Items[e.Index] as ComboItem<ImportTableItem>;
            if (item == null)
            {
                return;
            }

            if (e.NewValue == CheckState.Checked)
            {
                _checked.Add(item.Value.FullName);
            }
            else
            {
                _checked.Remove(item.Value.FullName);
            }

            InvalidatePlan();
            BeginInvoke(new Action(() =>
            {
                if (!IsDisposed)
                {
                    UpdateTablesInfo();
                    UpdateButtons();
                }
            }));
        }

        private void BtnSelectAll_Click(object sender, EventArgs e)
        {
            SetVisibleChecked(true);
        }

        private void BtnSelectNone_Click(object sender, EventArgs e)
        {
            SetVisibleChecked(false);
        }

        private void SetVisibleChecked(bool value)
        {
            _suppressEvents = true;
            try
            {
                for (int i = 0; i < clbTables.Items.Count; i++)
                {
                    var item = (ComboItem<ImportTableItem>)clbTables.Items[i];
                    clbTables.SetItemChecked(i, value);
                    if (value)
                    {
                        _checked.Add(item.Value.FullName);
                    }
                    else
                    {
                        _checked.Remove(item.Value.FullName);
                    }
                }
            }
            finally
            {
                _suppressEvents = false;
            }

            InvalidatePlan();
            UpdateTablesInfo();
            UpdateButtons();
        }

        private void UpdateTablesInfo()
        {
            if (_tables.Count == 0)
            {
                lblTablesInfo.Text = SelectedDatabase() == null ? string.Empty : "No user tables.";
                return;
            }

            int filtered = _checked.Count(name => _states.ContainsKey(name) && _states[name].Selection.IsFiltered);
            lblTablesInfo.Text = _checked.Count + " of " + _tables.Count + " table(s) ticked" + (filtered > 0 ? ", " + filtered + " filtered" : string.Empty)
                                 + (clbTables.Items.Count < _tables.Count ? "; " + clbTables.Items.Count + " shown" : string.Empty);
        }

        // ------------------------------------------------------------------ table editor (columns, filters, sorting)

        private void ClbTables_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_suppressEvents)
            {
                return;
            }

            var item = clbTables.SelectedItem as ComboItem<ImportTableItem>;
            if (item == null || (_current != null && _current.FullName == item.Value.FullName))
            {
                return;
            }

            SaveEditor();
            TableState state = StateOf(item.Value);
            if (state.Details != null)
            {
                ShowEditor(state);
            }
            else
            {
                LoadTableDetails(state);
            }
        }

        private TableState StateOf(ImportTableItem table)
        {
            TableState state;
            if (!_states.TryGetValue(table.FullName, out state))
            {
                state = new TableState { Item = table, Selection = new ExportTableSelection { Schema = table.Schema, Name = table.Name } };
                _states.Add(table.FullName, state);
            }

            return state;
        }

        private async void LoadTableDetails(TableState state)
        {
            ExportDatabaseItem database = SelectedDatabase();
            if (database == null || _isBusy)
            {
                return;
            }

            try
            {
                OperationResult<ExportTableDetails> result;
                using (BeginOperation("Reading the columns of " + state.FullName + "..."))
                {
                    result = await _export.GetTableAsync(database.Name, state.Item.Schema, state.Item.Name, _operation.Token);
                }

                if (IsDisposed || SelectedDatabase() != database)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    _status.SetStatus(result.Message, BadgeKind.Danger);
                    ShowEditor(null);
                    lblCurrentTable.Text = result.Message;
                    return;
                }

                state.Details = result.Value;
                ShowEditor(state);
                _status.SetStatus(state.FullName + ": " + string.Join(" ", result.Value.Notes.Take(1)));
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Reading the table", ex);
            }
        }

        private void ShowEditor(TableState state)
        {
            _current = state;
            _suppressEvents = true;
            try
            {
                dgvColumns.Rows.Clear();
                dgvFilters.Rows.Clear();
                dgvSort.Rows.Clear();
                colFilterColumn.Items.Clear();
                colSortColumn.Items.Clear();
                ClearPreview();
                if (state == null || state.Details == null)
                {
                    lblCurrentTable.Text = "Select a table in the list to choose its columns, filters and sorting.";
                    lblColumnsNote.Text = string.Empty;
                    toolTip.SetToolTip(lblCurrentTable, null);
                    return;
                }

                TableSchemaInfo table = state.Details.Table;
                ExportTableSelection selection = state.Selection;
                bool all = selection.Columns == null || selection.Columns.Count == 0;
                foreach (TableColumnInfo column in table.Columns)
                {
                    bool export = all || selection.Columns.Contains(column.Name, StringComparer.OrdinalIgnoreCase);
                    int index = dgvColumns.Rows.Add(export, column.Name, column.DisplayType, ColumnNotes(column));
                    dgvColumns.Rows[index].Tag = column;
                }

                string[] names = table.Columns.Select(c => c.Name).ToArray();
                colFilterColumn.Items.AddRange(names.Cast<object>().ToArray());
                colSortColumn.Items.AddRange(names.Cast<object>().ToArray());
                foreach (ExportFilter filter in selection.Filters)
                {
                    if (names.Contains(filter.Column))
                    {
                        dgvFilters.Rows.Add(filter.Column, ExportFilter.Describe(filter.Operator), filter.Value, filter.Value2);
                    }
                }

                foreach (ExportSort sort in selection.Sort)
                {
                    if (names.Contains(sort.Column))
                    {
                        dgvSort.Rows.Add(sort.Column, sort.Descending ? Descending : Ascending);
                    }
                }

                cboMatch.SelectedIndex = selection.MatchAllFilters ? 0 : 1;
                toolTip.SetToolTip(lblCurrentTable, string.Join("\r\n", state.Details.Notes));
            }
            finally
            {
                _suppressEvents = false;
            }

            UpdateEditorTexts();
            UpdateButtons();
        }

        private static string ColumnNotes(TableColumnInfo column)
        {
            var notes = new List<string>();
            if (column.IsIdentity)
            {
                notes.Add("identity");
            }

            if (!column.CanImport && !column.IsIdentity)
            {
                notes.Add((column.NotImportableReason ?? "generated") + "; not in INSERT scripts");
            }

            if (ExportQueryBuilder.IsClrType(column.TypeName))
            {
                notes.Add("exported as text");
            }

            if (!column.IsNullable)
            {
                notes.Add("required");
            }

            return string.Join(", ", notes);
        }

        /// <summary>Copies the grids into the selection of the table being edited.</summary>
        private void SaveEditor()
        {
            TableState state = _current;
            if (state == null || state.Details == null)
            {
                return;
            }

            dgvColumns.EndEdit();
            dgvFilters.EndEdit();
            dgvSort.EndEdit();
            ExportTableSelection selection = state.Selection;
            var columns = new List<string>();
            foreach (DataGridViewRow row in dgvColumns.Rows)
            {
                if (Equals(row.Cells[colColExport.Index].Value, true))
                {
                    columns.Add(((TableColumnInfo)row.Tag).Name);
                }
            }

            // All columns in table order are stored as "all" (also picks up columns added to the table later).
            selection.Columns = columns.Count == dgvColumns.Rows.Count ? new List<string>() : columns;
            state.NoColumns = columns.Count == 0;

            selection.Filters = new List<ExportFilter>();
            foreach (DataGridViewRow row in dgvFilters.Rows)
            {
                if (row.IsNewRow)
                {
                    continue;
                }

                string column = row.Cells[colFilterColumn.Index].Value as string;
                string op = row.Cells[colFilterOperator.Index].Value as string;
                if (string.IsNullOrEmpty(column) && string.IsNullOrEmpty(op))
                {
                    continue;
                }

                selection.Filters.Add(new ExportFilter
                {
                    Column = column,
                    Operator = OperatorOf(op),
                    Value = row.Cells[colFilterValue.Index].Value as string,
                    Value2 = row.Cells[colFilterValue2.Index].Value as string
                });
            }

            var item = cboMatch.SelectedItem as ComboItem<bool>;
            selection.MatchAllFilters = item == null || item.Value;
            selection.Sort = new List<ExportSort>();
            foreach (DataGridViewRow row in dgvSort.Rows)
            {
                string column = row.IsNewRow ? null : row.Cells[colSortColumn.Index].Value as string;
                if (!string.IsNullOrEmpty(column))
                {
                    selection.Sort.Add(new ExportSort { Column = column, Descending = Equals(row.Cells[colSortDirection.Index].Value, Descending) });
                }
            }
        }

        private static ExportFilterOperator OperatorOf(string text)
        {
            foreach (ExportFilterOperator op in Operators)
            {
                if (ExportFilter.Describe(op) == text)
                {
                    return op;
                }
            }

            return ExportFilterOperator.EqualTo;
        }

        private void EditorChanged()
        {
            if (_suppressEvents || _current == null)
            {
                return;
            }

            SaveEditor();
            if (!_checked.Contains(_current.FullName))
            {
                // Choosing columns or filters for a table means exporting it.
                _checked.Add(_current.FullName);
                _suppressEvents = true;
                try
                {
                    for (int i = 0; i < clbTables.Items.Count; i++)
                    {
                        if (((ComboItem<ImportTableItem>)clbTables.Items[i]).Value.FullName == _current.FullName)
                        {
                            clbTables.SetItemChecked(i, true);
                        }
                    }
                }
                finally
                {
                    _suppressEvents = false;
                }
            }

            InvalidatePlan();
            ClearPreview();
            UpdateEditorTexts();
            UpdateTablesInfo();
            UpdateButtons();
        }

        private void UpdateEditorTexts()
        {
            TableState state = _current;
            if (state == null || state.Details == null)
            {
                return;
            }

            TableSchemaInfo table = state.Details.Table;
            ExportTableSelection selection = state.Selection;
            int columns = state.NoColumns ? 0 : selection.Columns.Count == 0 ? table.Columns.Count : selection.Columns.Count;
            lblCurrentTable.Text = state.FullName + (state.Details.IsProduction ? " (PRODUCTION)" : string.Empty) + ":  " + columns + " of " + table.Columns.Count + " column(s), "
                                   + (selection.IsFiltered ? selection.Filters.Count + " filter(s)" : "all rows")
                                   + (selection.Sort.Count > 0 ? ", sorted by " + string.Join(", ", selection.Sort.Select(s => s.Column + (s.Descending ? " desc" : string.Empty))) : string.Empty)
                                   + (table.RowCount.HasValue ? "  ·  about " + table.RowCount.Value.ToString("N0", CultureInfo.CurrentCulture) + " rows" : string.Empty);
            lblColumnsNote.Text = columns == 0 ? "Tick at least one column." : columns + " column(s) exported in this order.";
            lblColumnsNote.ForeColor = columns == 0 ? AppTheme.Danger : AppTheme.TextSecondary;
            IReadOnlyList<string> problems = _export.CheckSelection(table, selection);
            if (problems.Count > 0)
            {
                lblFilterNote.Text = problems[0];
                lblFilterNote.ForeColor = AppTheme.Danger;
                toolTip.SetToolTip(lblFilterNote, string.Join("\r\n", problems));
            }
            else
            {
                lblFilterNote.Text = "Values are sent as parameters and never logged.";
                lblFilterNote.ForeColor = AppTheme.TextSecondary;
                toolTip.SetToolTip(lblFilterNote, null);
            }

            foreach (DataGridViewRow row in dgvFilters.Rows)
            {
                if (row.IsNewRow)
                {
                    continue;
                }

                ExportFilterOperator op = OperatorOf(row.Cells[colFilterOperator.Index].Value as string);
                row.Cells[colFilterValue.Index].ReadOnly = ExportFilter.TakesNoValue(op);
                row.Cells[colFilterValue2.Index].ReadOnly = op != ExportFilterOperator.Between;
                row.Cells[colFilterValue.Index].Style.BackColor = ExportFilter.TakesNoValue(op) ? AppTheme.ContentBackground : Color.Empty;
                row.Cells[colFilterValue2.Index].Style.BackColor = op != ExportFilterOperator.Between ? AppTheme.ContentBackground : Color.Empty;
            }
        }

        /// <summary>A copy of the selection for the service (refused here when no column is ticked).</summary>
        private ExportTableSelection ForService(TableState state)
        {
            if (state.NoColumns)
            {
                _dialogs.ShowWarning("Data Export", state.FullName + ": tick at least one column to export.");
                tabWork.SelectedTab = tabColumns;
                return null;
            }

            return state.Selection.Clone();
        }

        private void Grid_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                if (sender == dgvFilters && e.ColumnIndex == colFilterColumn.Index)
                {
                    DataGridViewRow row = dgvFilters.Rows[e.RowIndex];
                    if (row.Cells[colFilterOperator.Index].Value == null)
                    {
                        _suppressEvents = true;
                        row.Cells[colFilterOperator.Index].Value = ExportFilter.Describe(ExportFilterOperator.EqualTo);
                        _suppressEvents = false;
                    }
                }
                else if (sender == dgvSort && e.ColumnIndex == colSortColumn.Index)
                {
                    DataGridViewRow row = dgvSort.Rows[e.RowIndex];
                    if (row.Cells[colSortDirection.Index].Value == null)
                    {
                        _suppressEvents = true;
                        row.Cells[colSortDirection.Index].Value = Ascending;
                        _suppressEvents = false;
                    }
                }
            }

            EditorChanged();
        }

        private void Grid_CurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            var grid = (DataGridView)sender;
            if (grid.IsCurrentCellDirty && (grid.CurrentCell is DataGridViewCheckBoxCell || grid.CurrentCell is DataGridViewComboBoxCell))
            {
                grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        }

        private void Grid_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            // A value that is not in a list (for example after the table changed): clear it instead of showing an error.
            e.ThrowException = false;
            var grid = (DataGridView)sender;
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && e.RowIndex < grid.Rows.Count)
            {
                grid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value = null;
            }
        }

        private void Grid_UserDeletedRow(object sender, DataGridViewRowEventArgs e)
        {
            EditorChanged();
        }

        private void Filters_Changed(object sender, EventArgs e)
        {
            EditorChanged();
        }

        private void BtnColumnsAll_Click(object sender, EventArgs e)
        {
            SetAllColumns(true);
        }

        private void BtnColumnsNone_Click(object sender, EventArgs e)
        {
            SetAllColumns(false);
        }

        private void SetAllColumns(bool value)
        {
            _suppressEvents = true;
            try
            {
                foreach (DataGridViewRow row in dgvColumns.Rows)
                {
                    row.Cells[colColExport.Index].Value = value;
                }
            }
            finally
            {
                _suppressEvents = false;
            }

            EditorChanged();
        }

        private void BtnClearFilters_Click(object sender, EventArgs e)
        {
            _suppressEvents = true;
            try
            {
                dgvFilters.Rows.Clear();
                dgvSort.Rows.Clear();
            }
            finally
            {
                _suppressEvents = false;
            }

            EditorChanged();
        }

        // ------------------------------------------------------------------ preview and count

        private async void BtnPreview_Click(object sender, EventArgs e)
        {
            TableState state = _current;
            ExportDatabaseItem database = SelectedDatabase();
            if (state == null || state.Details == null || database == null || _isBusy)
            {
                return;
            }

            SaveEditor();
            ExportTableSelection selection = ForService(state);
            if (selection == null)
            {
                return;
            }

            try
            {
                OperationResult<ExportPreviewResult> result;
                using (BeginOperation("Reading the first " + PreviewRows + " records of " + state.FullName + "..."))
                {
                    result = await _export.PreviewAsync(database.Name, state.Details.Table, selection, PreviewRows, _operation.Token);
                }

                if (IsDisposed || _current != state)
                {
                    return;
                }

                tabWork.SelectedTab = tabPreview;
                if (!result.Succeeded)
                {
                    ClearPreview();
                    lblPreviewNote.Text = result.Message;
                    lblPreviewNote.ForeColor = AppTheme.Danger;
                    _status.SetStatus(result.Message, BadgeKind.Danger);
                    return;
                }

                ShowPreview(result.Value);
                _status.SetStatus(lblPreviewNote.Text);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Preview", ex);
            }
        }

        private void ShowPreview(ExportPreviewResult preview)
        {
            dgvPreview.SuspendLayout();
            try
            {
                dgvPreview.Rows.Clear();
                dgvPreview.Columns.Clear();
                ExportColumn[] columns = preview.Columns.Select(DataExportService.ToExportColumn).ToArray();
                foreach (TableColumnInfo column in preview.Columns)
                {
                    var gridColumn = new DataGridViewTextBoxColumn
                    {
                        HeaderText = column.Name,
                        Name = "p" + dgvPreview.Columns.Count.ToString(CultureInfo.InvariantCulture),
                        SortMode = DataGridViewColumnSortMode.NotSortable,
                        ToolTipText = column.Name + " (" + column.DisplayType + ")",
                        Width = UiScale.Px(110)
                    };
                    dgvPreview.Columns.Add(gridColumn);
                }

                foreach (object[] values in preview.Rows)
                {
                    var cells = new object[values.Length];
                    for (int i = 0; i < values.Length; i++)
                    {
                        cells[i] = DisplayText(values[i], columns[i]);
                    }

                    int index = dgvPreview.Rows.Add(cells);
                    for (int i = 0; i < values.Length; i++)
                    {
                        if (values[i] == null || values[i] is DBNull)
                        {
                            dgvPreview.Rows[index].Cells[i].Style.ForeColor = AppTheme.TextMuted;
                        }
                    }
                }
            }
            finally
            {
                dgvPreview.ResumeLayout();
            }

            string text = preview.HasMoreRows ? "The first " + preview.Rows.Count + " records." : preview.Rows.Count + " record(s): all records that match.";
            if (preview.Notes.Count > 0)
            {
                text += " " + string.Join(" ", preview.Notes);
            }

            lblPreviewNote.Text = text;
            lblPreviewNote.ForeColor = AppTheme.TextSecondary;
            rtbPreviewSql.Text = "-- The SELECT statement that is run (values are parameters):\r\n" + preview.Sql;
        }

        private static string DisplayText(object value, ExportColumn column)
        {
            if (value == null || value is DBNull)
            {
                return "NULL";
            }

            string text = ExportValueText.ToText(value, column, ' ');
            return text.Length > MaxCellText ? text.Substring(0, MaxCellText) + "..." : text;
        }

        private void ClearPreview()
        {
            dgvPreview.Rows.Clear();
            dgvPreview.Columns.Clear();
            rtbPreviewSql.Text = string.Empty;
            lblPreviewNote.Text = "Choose Preview to see the first " + PreviewRows + " records with the chosen columns, filters and sorting.";
            lblPreviewNote.ForeColor = AppTheme.TextSecondary;
        }

        private async void BtnCount_Click(object sender, EventArgs e)
        {
            TableState state = _current;
            ExportDatabaseItem database = SelectedDatabase();
            if (state == null || state.Details == null || database == null || _isBusy)
            {
                return;
            }

            SaveEditor();
            ExportTableSelection selection = ForService(state);
            if (selection == null)
            {
                return;
            }

            try
            {
                OperationResult<long> result;
                using (BeginOperation("Counting the records of " + state.FullName + "..."))
                {
                    result = await _export.CountAsync(database.Name, state.Details.Table, selection, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                string message = state.FullName + ": " + result.Message;
                _status.SetStatus(message, result.Succeeded ? BadgeKind.Info : BadgeKind.Danger);
                if (result.Succeeded)
                {
                    _dialogs.ShowInfo("Data Export", message);
                }
                else
                {
                    _dialogs.ShowWarning("Data Export", message);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Counting the records", ex);
            }
        }

        // ------------------------------------------------------------------ options

        private void Options_Changed(object sender, EventArgs e)
        {
            if (_suppressEvents)
            {
                return;
            }

            if (sender == cboFormat || sender == cboContent)
            {
                UpdateFormatControls();
            }

            InvalidatePlan();
            UpdateButtons();
        }

        private void UpdateFormatControls()
        {
            ExportFileFormat format = Selected<ExportFileFormat>(cboFormat);
            ExportContent content = Selected<ExportContent>(cboContent);
            bool data = content != ExportContent.StructureOnly;
            bool csv = data && format == ExportFileFormat.Csv;
            bool sql = data && format == ExportFileFormat.SqlInsert;
            flpFormatOptions.SuspendLayout();
            chkHeaders.Visible = data && (format == ExportFileFormat.Excel || format == ExportFileFormat.Csv);
            chkIndented.Visible = data && (format == ExportFileFormat.Json || format == ExportFileFormat.Xml);
            chkProtectFormulas.Visible = csv;
            chkKeepIdentity.Visible = sql;
            lblDelimiter.Visible = cboDelimiter.Visible = lblEncoding.Visible = cboEncoding.Visible = lblNullText.Visible = txtNullText.Visible = csv;
            lblRowsPerInsert.Visible = nudRowsPerInsert.Visible = lblStatements.Visible = nudStatements.Visible = sql;
            flpFormatOptions.SetFlowBreak(chkProtectFormulas, csv);
            flpFormatOptions.SetFlowBreak(cboDelimiter, csv);
            flpFormatOptions.SetFlowBreak(cboEncoding, csv);
            flpFormatOptions.SetFlowBreak(chkKeepIdentity, sql);
            flpFormatOptions.SetFlowBreak(nudRowsPerInsert, sql);
            flpFormatOptions.ResumeLayout();
            lblFormatOptions.Visible = chkHeaders.Visible || chkIndented.Visible || csv || sql;
            chkSingleFile.Enabled = format == ExportFileFormat.Excel || format == ExportFileFormat.SqlInsert || !data;
            chkSingleFile.Text = !data ? "One &script for all tables" : "One &file for all tables (Excel, SQL)";

            string note;
            if (!data)
            {
                note = "Writes a CREATE TABLE script (.schema.sql) per table: columns, keys, constraints, indexes and foreign keys. No rows.";
            }
            else
            {
                switch (format)
                {
                    case ExportFileFormat.Excel:
                        note = "One sheet per table; more than 1,048,575 rows continue on further sheets. Numbers with more than 15 digits are written as text.";
                        break;
                    case ExportFileFormat.Csv:
                        note = "One file per table (RFC 4180). NULL is written as the text above; an empty text value as \"\".";
                        break;
                    case ExportFileFormat.Json:
                        note = "One file per table: an array of objects. NULL is null; numbers keep their exact value.";
                        break;
                    case ExportFileFormat.Xml:
                        note = "One file per table: one element per row. NULL is written as xsi:nil=\"true\".";
                        break;
                    default:
                        note = "INSERT statements with escaped values; review the script before running it. Computed and rowversion columns are left out.";
                        break;
                }

                if (content == ExportContent.StructureAndData)
                {
                    note += format == ExportFileFormat.SqlInsert ? " CREATE TABLE statements come first." : " The CREATE TABLE script is a separate .schema.sql file.";
                }
            }

            lblOptionsNote.Text = note;
        }

        private ExportFileOptions BuildOptions()
        {
            var delimiter = cboDelimiter.SelectedItem as ComboItem<char>;
            var encoding = cboEncoding.SelectedItem as ComboItem<string>;
            return new ExportFileOptions
            {
                Format = Selected<ExportFileFormat>(cboFormat),
                Content = Selected<ExportContent>(cboContent),
                DestinationFolder = txtFolder.Text.Trim(),
                SingleFile = chkSingleFile.Enabled && chkSingleFile.Checked,
                OverwriteExisting = chkOverwrite.Checked,
                IncludeHeaders = chkHeaders.Checked,
                Indented = chkIndented.Checked,
                ProtectFormulas = chkProtectFormulas.Checked,
                KeepIdentityValues = chkKeepIdentity.Checked,
                Delimiter = delimiter == null ? ',' : delimiter.Value,
                EncodingName = encoding == null ? "utf-8" : encoding.Value,
                NullText = txtNullText.Text,
                RowsPerInsert = (int)nudRowsPerInsert.Value,
                StatementsPerBatch = (int)nudStatements.Value
            };
        }

        private void BtnFolder_Click(object sender, EventArgs e)
        {
            string folder = txtFolder.Text.Trim();
            try
            {
                if (folder.Length > 0 && Directory.Exists(folder))
                {
                    folderDialog.SelectedPath = folder;
                }
            }
            catch (ArgumentException)
            {
            }

            if (folderDialog.ShowDialog(this) == DialogResult.OK)
            {
                txtFolder.Text = folderDialog.SelectedPath;
            }
        }

        // ------------------------------------------------------------------ plan

        /// <summary>The request for the ticked tables, in list order; null (after telling the user why) when it cannot be built.</summary>
        private ExportRequest BuildRequest()
        {
            ExportDatabaseItem database = SelectedDatabase();
            if (database == null || _checked.Count == 0)
            {
                _dialogs.ShowWarning("Data Export", "Tick at least one table to export.");
                return null;
            }

            SaveEditor();
            var request = new ExportRequest { DatabaseName = database.Name, Options = BuildOptions() };
            foreach (ImportTableItem table in _tables.Where(t => _checked.Contains(t.FullName)))
            {
                TableState state;
                if (!_states.TryGetValue(table.FullName, out state))
                {
                    request.Tables.Add(new ExportTableSelection { Schema = table.Schema, Name = table.Name });
                    continue;
                }

                ExportTableSelection selection = ForService(state);
                if (selection == null)
                {
                    return null;
                }

                request.Tables.Add(selection);
            }

            return request;
        }

        /// <summary>Everything that decides the files and their content; filter values included (kept in memory only).</summary>
        private static string KeyOf(ExportRequest request)
        {
            var key = new StringBuilder();
            ExportFileOptions o = request.Options;
            key.Append(request.DatabaseName).Append('|').Append(o.Format).Append('|').Append(o.Content).Append('|').Append(o.DestinationFolder).Append('|').Append(o.SingleFile)
                .Append('|').Append(o.OverwriteExisting).Append('|').Append(o.IncludeHeaders).Append('|').Append(o.Indented).Append('|').Append(o.ProtectFormulas).Append('|')
                .Append(o.KeepIdentityValues).Append('|').Append((int)o.Delimiter).Append('|').Append(o.EncodingName).Append('|').Append(o.NullText).Append('|').Append(o.RowsPerInsert)
                .Append('|').Append(o.StatementsPerBatch);
            foreach (ExportTableSelection t in request.Tables)
            {
                key.Append("\u0002").Append(t.FullName).Append('|').Append(string.Join("\u0003", t.Columns)).Append('|').Append(t.MatchAllFilters);
                foreach (ExportFilter f in t.Filters)
                {
                    key.Append("\u0003").Append(f.Column).Append('\u0004').Append(f.Operator).Append('\u0004').Append(f.Value).Append('\u0004').Append(f.Value2);
                }

                foreach (ExportSort s in t.Sort)
                {
                    key.Append("\u0005").Append(s.Column).Append(s.Descending);
                }
            }

            return key.ToString();
        }

        private async void BtnCheck_Click(object sender, EventArgs e)
        {
            await RunPlanAsync(true);
        }

        /// <returns>The plan, or null when it could not be made.</returns>
        private async System.Threading.Tasks.Task<ExportPlan> RunPlanAsync(bool announce)
        {
            if (_isBusy)
            {
                return null;
            }

            ExportRequest request = BuildRequest();
            if (request == null)
            {
                return null;
            }

            try
            {
                OperationResult<ExportPlan> result;
                using (BeginOperation("Checking the export..."))
                {
                    result = await _export.PlanAsync(request, _operation.Token);
                }

                if (IsDisposed)
                {
                    return null;
                }

                if (!result.Succeeded)
                {
                    _status.SetStatus(result.Message, BadgeKind.Danger);
                    return null;
                }

                _plan = result.Value;
                _planRequest = request;
                _planKey = KeyOf(request);
                ShowPlan(result.Value);
                if (announce)
                {
                    tabWork.SelectedTab = tabPlan;
                }

                UpdateButtons();
                return result.Value;
            }
            catch (OperationCanceledException)
            {
                return null;
            }
            catch (Exception ex)
            {
                HandleUnexpected("Checking the export", ex);
                return null;
            }
        }

        private void ShowPlan(ExportPlan plan)
        {
            rtbPlan.Clear();
            int existing = plan.ExistingFiles.Count();
            if (!plan.CanExport)
            {
                AppendRich(rtbPlan, "The export cannot run:", AppTheme.Danger, true);
                foreach (string problem in plan.Problems)
                {
                    AppendRich(rtbPlan, "•  " + problem, AppTheme.Danger, false);
                }
            }
            else if (existing > 0 && !_planRequest.Options.OverwriteExisting)
            {
                AppendRich(rtbPlan, existing + " file(s) already exist. Tick \"Replace existing files\" or choose another folder.", AppTheme.Danger, true);
            }
            else
            {
                AppendRich(rtbPlan, "Ready: " + plan.Files.Count + " file(s) to " + plan.DestinationFolder + (existing > 0 ? " (" + existing + " replaced)." : "."), AppTheme.Success, true);
            }

            if (plan.CanExport && plan.CreatesFolder)
            {
                AppendRich(rtbPlan, "•  The folder does not exist yet; it is created.", AppTheme.TextSecondary, false);
            }

            foreach (string warning in plan.Warnings)
            {
                AppendRich(rtbPlan, "•  " + warning, AppTheme.Warning, false);
            }

            if (plan.IsProduction)
            {
                AppendRich(rtbPlan, "PRODUCTION database: store the exported files securely.", AppTheme.Danger, false);
            }

            dgvFiles.Rows.Clear();
            foreach (ExportPlannedFile file in plan.Files)
            {
                int index = dgvFiles.Rows.Add(file.FileName, DataExportService.DescribeKind(file.Kind), string.Join(", ", file.Tables), file.Exists ? "yes" : string.Empty);
                dgvFiles.Rows[index].Tag = file;
                dgvFiles.Rows[index].Cells[colFileName.Index].ToolTipText = file.FullPath;
            }

            string status = plan.CanExport ? "Checked: " + plan.Files.Count + " file(s) planned." : "The export cannot run: " + plan.Problems[0];
            _status.SetStatus(status, plan.CanExport ? (plan.Warnings.Count > 0 || existing > 0 ? BadgeKind.Warning : BadgeKind.Success) : BadgeKind.Danger);
        }

        private void InvalidatePlan()
        {
            if (_plan == null)
            {
                return;
            }

            _plan = null;
            _planRequest = null;
            _planKey = null;
            rtbPlan.Clear();
            AppendRich(rtbPlan, "The selection changed. Choose Check to list the files again.", AppTheme.TextSecondary, false);
            foreach (DataGridViewRow row in dgvFiles.Rows)
            {
                row.DefaultCellStyle.ForeColor = AppTheme.TextMuted;
            }
        }

        private void DgvFiles_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != colFileExists.Index)
            {
                return;
            }

            var file = dgvFiles.Rows[e.RowIndex].Tag as ExportPlannedFile;
            if (file != null && file.Exists)
            {
                e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = AppTheme.Warning;
            }
        }

        // ------------------------------------------------------------------ export

        private async void BtnExport_Click(object sender, EventArgs e)
        {
            if (_isBusy)
            {
                return;
            }

            ExportRequest request = BuildRequest();
            if (request == null)
            {
                return;
            }

            // The plan decides the file names (with its time stamp); a new one is made when anything changed.
            ExportPlan plan = _plan != null && _planKey == KeyOf(request) ? _plan : await RunPlanAsync(false);
            if (plan == null || IsDisposed)
            {
                return;
            }

            if (!plan.CanExport)
            {
                tabWork.SelectedTab = tabPlan;
                _dialogs.ShowWarning("Data Export", "The export cannot run:\r\n\r\n" + string.Join("\r\n", plan.Problems.Take(8)));
                return;
            }

            int existing = plan.ExistingFiles.Count();
            if (existing > 0 && !_planRequest.Options.OverwriteExisting)
            {
                tabWork.SelectedTab = tabPlan;
                _dialogs.ShowWarning("Data Export", existing + " file(s) already exist in " + plan.DestinationFolder + ". Tick \"Replace existing files\" or choose another folder.");
                return;
            }

            if (!_dialogs.Confirm("Data Export", BuildQuestion(plan, _planRequest)))
            {
                return;
            }

            ExportRequest run = _planRequest;
            rtbLog.Clear();
            tabWork.SelectedTab = tabLog;
            _lastProgressMessage = null;
            AppendLog("Export of " + run.Tables.Count + " table(s) from " + plan.ServerName + " / " + plan.DatabaseName + " started.");
            try
            {
                ExportResult result;
                using (BeginOperation("Exporting " + run.Tables.Count + " table(s)..."))
                {
                    _isRunning = true;
                    UpdateButtons();
                    ShowProgress(true);
                    lblProgress.Text = "Starting...";
                    try
                    {
                        result = await _export.ExportAsync(run, new Progress<ExportProgress>(OnProgress), _operation.Token);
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

                _lastResult = result;
                _plan = null;
                _planRequest = null;
                _planKey = null;
                ShowProgress(false);
                ShowResult(result);
            }
            catch (Exception ex)
            {
                HandleUnexpected("Export", ex);
            }
            finally
            {
                ShowProgress(false);
                UpdateButtons();
            }
        }

        private static string BuildQuestion(ExportPlan plan, ExportRequest request)
        {
            ExportFileOptions options = request.Options;
            var text = new StringBuilder();
            text.AppendFormat(CultureInfo.CurrentCulture, "Export {0} table(s) from {1} on {2}\r\nas {3} ({4})\r\nto {5}?", request.Tables.Count, plan.DatabaseName, plan.ServerName,
                ExportFileOptions.Describe(options.Format), ExportFileOptions.Describe(options.Content).ToLowerInvariant(), plan.DestinationFolder);
            text.AppendLine().AppendLine();
            text.AppendFormat(CultureInfo.CurrentCulture, "{0} file(s) are written.", plan.Files.Count);
            int filtered = request.Tables.Count(t => t.IsFiltered);
            if (filtered > 0)
            {
                text.AppendLine().AppendFormat(CultureInfo.CurrentCulture, "{0} table(s) are filtered.", filtered);
            }

            int existing = plan.ExistingFiles.Count();
            if (existing > 0)
            {
                text.AppendLine().AppendFormat(CultureInfo.CurrentCulture, "{0} existing file(s) are replaced.", existing);
            }

            if (plan.IsProduction)
            {
                text.AppendLine().AppendLine().Append("THIS IS A PRODUCTION DATABASE. Store the exported files securely.");
            }

            return text.ToString();
        }

        private void OnProgress(ExportProgress progress)
        {
            if (IsDisposed)
            {
                return;
            }

            if (progress.TableCount > 0)
            {
                double part = progress.TableRowsEstimate.HasValue && progress.TableRowsEstimate.Value > 0
                    ? Math.Min(1.0, progress.TableRows / (double)progress.TableRowsEstimate.Value)
                    : 0;
                int percent = (int)(((progress.TableNumber - 1) + part) * 100 / progress.TableCount);
                pbExport.Value = Math.Max(0, Math.Min(100, percent));
            }

            lblProgress.Text = "Table " + progress.TableNumber + " of " + progress.TableCount + ": " + progress.Table + "  ·  "
                               + progress.TableRows.ToString("N0", CultureInfo.CurrentCulture) + " row(s)"
                               + (progress.TableRowsEstimate.HasValue ? " of about " + progress.TableRowsEstimate.Value.ToString("N0", CultureInfo.CurrentCulture) : string.Empty)
                               + "  ·  " + progress.TotalRows.ToString("N0", CultureInfo.CurrentCulture) + " in total";
            if (!string.IsNullOrEmpty(progress.Message) && progress.Message != _lastProgressMessage)
            {
                _lastProgressMessage = progress.Message;
                AppendLog(progress.Message);
            }
        }

        private static BadgeKind ResultKind(ExportResult result)
        {
            return result.Status == DataOperationStatus.Succeeded ? BadgeKind.Success
                : result.Status == DataOperationStatus.CompletedWithWarnings || result.Status == DataOperationStatus.Cancelled || result.Status == DataOperationStatus.PartiallyCompleted ? BadgeKind.Warning
                : BadgeKind.Danger;
        }

        private void ShowResult(ExportResult result)
        {
            BadgeKind kind = ResultKind(result);
            _status.SetStatus(result.Message, kind);

            rtbLog.Clear();
            foreach (ExportLogLine line in result.Log)
            {
                rtbLog.AppendText(line.TimeUtc.ToLocalTime().ToString("HH:mm:ss", CultureInfo.CurrentCulture) + "  " + (line.Level == "Information" ? string.Empty : line.Level.ToUpperInvariant() + ": ")
                                  + line.Message + Environment.NewLine);
            }

            if (!string.IsNullOrEmpty(result.HistoryError))
            {
                AppendLog(result.HistoryError);
            }

            dgvResults.Rows.Clear();
            foreach (ExportTableResult table in result.Tables)
            {
                int index = dgvResults.Rows.Add(table.Table, ImportReportBuilder.StatusLabel(table.Status), table.Rows.ToString("N0", CultureInfo.CurrentCulture),
                    table.FilterDescription ?? "(all rows)", string.Join(", ", table.Files), table.Message);
                dgvResults.Rows[index].Tag = table;
                dgvResults.Rows[index].Cells[colResMessage.Index].ToolTipText = table.Message;
            }

            lblResultSummary.Text = ImportReportBuilder.StatusLabel(result.Status) + ": " + result.TotalRows.ToString("N0", CultureInfo.CurrentCulture) + " row(s), "
                                    + result.Files.Count + " file(s), " + FormatHelper.FormatBytes(result.Files.Sum(f => f.SizeBytes)) + " in " + FormatHelper.FormatDuration(result.Duration) + ".";
            if (!result.Refused)
            {
                tabWork.SelectedTab = tabResults;
            }

            string message = result.Message;
            if (result.Files.Count > 0)
            {
                message += "\r\n\r\nFolder: " + result.DestinationFolder;
            }

            if (result.Warnings.Count > 0)
            {
                message += "\r\n\r\n" + result.Warnings.Count + " warning(s): " + string.Join("\r\n", result.Warnings.Take(5));
            }

            if (kind == BadgeKind.Success)
            {
                _dialogs.ShowInfo("Data Export", message);
            }
            else
            {
                _dialogs.ShowWarning("Data Export", message);
            }
        }

        private void DgvResults_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != colResStatus.Index)
            {
                return;
            }

            var table = dgvResults.Rows[e.RowIndex].Tag as ExportTableResult;
            if (table != null)
            {
                e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = ToneColor(ImportReportBuilder.StatusTone(table.Status));
            }
        }

        private void BtnCancel_Click(object sender, EventArgs e)
        {
            if (!_isBusy)
            {
                return;
            }

            if (_isRunning && !_dialogs.Confirm("Data Export", "Cancel the running export?\r\n\r\nThe file being written is deleted. Files that were already completed are kept."))
            {
                return;
            }

            if (_isBusy)
            {
                _status.SetStatus("Cancelling...", BadgeKind.Warning);
                CancelOperation();
                btnCancel.Enabled = false;
            }
        }

        private void BtnOpenFolder_Click(object sender, EventArgs e)
        {
            ExportResult result = _lastResult;
            if (result == null || string.IsNullOrEmpty(result.DestinationFolder))
            {
                return;
            }

            try
            {
                if (result.Files.Count > 0)
                {
                    Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + result.Files[0].FullPath + "\"") { UseShellExecute = true });
                }
                else
                {
                    Process.Start(new ProcessStartInfo("explorer.exe", "\"" + result.DestinationFolder + "\"") { UseShellExecute = true });
                }
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is InvalidOperationException || ex is FileNotFoundException)
            {
                _logger.Warning(ex, "Opening the export folder failed");
                _dialogs.ShowWarning("Data Export", "The folder could not be opened: " + ex.Message);
            }
        }

        // ------------------------------------------------------------------ report

        private async void BtnReport_Click(object sender, EventArgs e)
        {
            if (_lastResult == null || _isBusy)
            {
                return;
            }

            ReportDocument document = _export.BuildReport(_lastResult);
            saveFileDialog.FileName = document.FileStem + ".pdf";
            saveFileDialog.FilterIndex = 1;
            if (saveFileDialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            ReportFormat format = saveFileDialog.FilterIndex == 2 ? ReportFormat.Excel : saveFileDialog.FilterIndex == 3 ? ReportFormat.Csv
                : saveFileDialog.FilterIndex == 4 ? ReportFormat.Text : ReportFormat.Pdf;
            string path = saveFileDialog.FileName;
            string extension = ReportFormatting.Extension(format);
            if (!path.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
            {
                path = Path.ChangeExtension(path, extension);
            }

            try
            {
                OperationResult<string> result;
                using (BeginOperation("Exporting the report..."))
                {
                    result = await _export.ExportReportAsync(document, format, path, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                _status.SetStatus(result.Message, result.Succeeded ? BadgeKind.Success : BadgeKind.Danger);
                if (!result.Succeeded)
                {
                    _dialogs.ShowWarning("Data Export", result.Message);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Exporting the report", ex);
            }
        }

        // ------------------------------------------------------------------ history

        private void TabWork_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (tabWork.SelectedTab == tabHistory && _target != null)
            {
                LoadHistory();
            }
        }

        private void BtnHistoryRefresh_Click(object sender, EventArgs e)
        {
            LoadHistory();
        }

        private void TxtHistoryFilter_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                LoadHistory();
            }
        }

        private async void LoadHistory()
        {
            if (_target == null)
            {
                return;
            }

            try
            {
                lblHistoryNote.Text = "Loading...";
                var criteria = new DataOperationSearchCriteria
                {
                    OperationType = DataOperationTypes.Export,
                    ServerName = _target.ServerName,
                    Text = string.IsNullOrWhiteSpace(txtHistoryFilter.Text) ? null : txtHistoryFilter.Text.Trim()
                };
                OperationResult<IReadOnlyList<DataOperationRecord>> result = await _export.SearchHistoryAsync(criteria, CancellationToken.None);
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

                foreach (DataOperationRecord record in result.Value)
                {
                    int index = dgvHistory.Rows.Add(
                        record.StartedUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture),
                        record.ObjectName,
                        record.SourceName,
                        ShortFormat(record.SourceFormat),
                        ShortContent(record.Mode),
                        ImportReportBuilder.StatusLabel(record.Status),
                        record.RowsReturned.HasValue ? record.RowsReturned.Value.ToString("N0", CultureInfo.CurrentCulture) : string.Empty);
                    DataGridViewRow row = dgvHistory.Rows[index];
                    row.Tag = record;
                    row.Cells[colHistTable.Index].ToolTipText = record.DatabaseName + " / " + record.ObjectName + (record.IsProduction ? " (PRODUCTION)" : string.Empty);
                    row.Cells[colHistFile.Index].ToolTipText = record.SourceName + (record.FileSizeBytes.HasValue ? " (" + FormatHelper.FormatBytes(record.FileSizeBytes.Value) + ")" : string.Empty)
                                                               + "\r\nby " + record.ExecutedBy;
                    row.Cells[colHistStatus.Index].ToolTipText = record.StatusMessage ?? record.ErrorMessage;
                }

                lblHistoryNote.Text = string.Format(CultureInfo.CurrentCulture, "{0} exported table(s) on {1}. Double-click an entry for its details.", result.Value.Count, _target.ServerName);
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Listing exports failed");
                lblHistoryNote.Text = "The export history could not be read: " + ex.Message;
            }
        }

        private void DgvHistory_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
            {
                return;
            }

            var r = dgvHistory.Rows[e.RowIndex].Tag as DataOperationRecord;
            if (r == null)
            {
                return;
            }

            var text = new StringBuilder();
            text.AppendLine(r.DatabaseName + " / " + r.ObjectName + (r.IsProduction ? " (PRODUCTION)" : string.Empty));
            text.AppendLine("File: " + r.SourceName + " (" + DescribeFormat(r.SourceFormat) + (r.FileSizeBytes.HasValue ? ", " + FormatHelper.FormatBytes(r.FileSizeBytes.Value) : string.Empty) + ")");
            if (!string.IsNullOrEmpty(r.FileSha256))
            {
                text.AppendLine("SHA-256: " + r.FileSha256);
            }

            text.AppendLine("Content: " + DescribeContent(r.Mode));
            text.AppendLine("Started: " + r.StartedUtc.ToLocalTime().ToString("G", CultureInfo.CurrentCulture) + " by " + r.ExecutedBy + " on " + r.MachineName);
            text.AppendLine("Status: " + ImportReportBuilder.StatusLabel(r.Status) + (r.DurationMs.HasValue ? " in " + FormatHelper.FormatDuration(TimeSpan.FromMilliseconds(r.DurationMs.Value)) : string.Empty)
                            + (r.RowsReturned.HasValue ? ", " + r.RowsReturned.Value.ToString("N0", CultureInfo.CurrentCulture) + " row(s)" : string.Empty));
            if (!string.IsNullOrEmpty(r.StatusMessage))
            {
                text.AppendLine(r.StatusMessage);
            }

            if (!string.IsNullOrEmpty(r.Details))
            {
                text.AppendLine().AppendLine(r.Details.Replace("; ", "\r\n"));
            }

            _dialogs.ShowInfo("Export history", text.ToString());
        }

        private void DgvHistory_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != colHistStatus.Index)
            {
                return;
            }

            var record = dgvHistory.Rows[e.RowIndex].Tag as DataOperationRecord;
            if (record != null)
            {
                e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = ToneColor(ImportReportBuilder.StatusTone(record.Status));
            }
        }

        private static string DescribeFormat(string format)
        {
            ExportFileFormat parsed;
            return Enum.TryParse(format, out parsed) ? ExportFileOptions.Describe(parsed) : format;
        }

        private static string ShortFormat(string format)
        {
            ExportFileFormat parsed;
            if (!Enum.TryParse(format, out parsed))
            {
                return format;
            }

            return parsed == ExportFileFormat.SqlInsert ? "SQL" : parsed == ExportFileFormat.Excel ? "Excel" : parsed.ToString().ToUpperInvariant();
        }

        private static string ShortContent(string content)
        {
            ExportContent parsed;
            if (!Enum.TryParse(content, out parsed))
            {
                return content;
            }

            return parsed == ExportContent.DataOnly ? "Data" : parsed == ExportContent.StructureOnly ? "Structure" : "Structure + data";
        }

        private static string DescribeContent(string content)
        {
            ExportContent parsed;
            return Enum.TryParse(content, out parsed) ? ExportFileOptions.Describe(parsed) : content;
        }

        // ------------------------------------------------------------------ helpers

        private void UpdateButtons()
        {
            bool connected = _target != null && _activeConnection.IsConnected;
            bool inputs = connected && !_isBusy;
            bool editing = inputs && _current != null && _current.Details != null;
            bool any = _checked.Count > 0;

            btnRefresh.Enabled = !_isBusy;
            cboDatabase.Enabled = tlpFind.Enabled = clbTables.Enabled = inputs;
            btnSelectAll.Enabled = btnSelectNone.Enabled = inputs && clbTables.Items.Count > 0;
            dgvColumns.Enabled = dgvFilters.Enabled = dgvSort.Enabled = cboMatch.Enabled = editing;
            btnColumnsAll.Enabled = btnColumnsNone.Enabled = btnClearFilters.Enabled = editing;
            tlpOptions.Enabled = inputs;
            _gate.Apply(btnPreview, AppPermission.ExportData, editing);
            _gate.Apply(btnCount, AppPermission.ExportData, editing);
            _gate.Apply(btnCheck, AppPermission.ExportData, inputs && any);
            _gate.Apply(btnExport, AppPermission.ExportData, inputs && any && txtFolder.Text.Trim().Length > 0);
            btnCancel.Enabled = _isBusy && _operation != null && !_operation.IsCancellationRequested;
            btnReport.Enabled = !_isBusy && _lastResult != null;
            btnOpenFolder.Enabled = _lastResult != null && !string.IsNullOrEmpty(_lastResult.DestinationFolder) && Directory.Exists(_lastResult.DestinationFolder);
            btnHistoryRefresh.Enabled = connected;
        }

        private ExportDatabaseItem SelectedDatabase()
        {
            return cboDatabase.SelectedItem as ExportDatabaseItem;
        }

        private static T Selected<T>(ComboBox combo)
        {
            var item = combo.SelectedItem as ComboItem<T>;
            return item == null ? default(T) : item.Value;
        }

        private string CurrentFingerprint()
        {
            ActiveConnection connection = _activeConnection.Current;
            return connection == null ? null : connection.Settings.GetConnectionFingerprint();
        }

        private static Color ToneColor(ReportTone tone)
        {
            switch (tone)
            {
                case ReportTone.Success: return AppTheme.Success;
                case ReportTone.Warning: return AppTheme.Warning;
                case ReportTone.Danger: return AppTheme.Danger;
                case ReportTone.Info: return AppTheme.Info;
                default: return AppTheme.TextSecondary;
            }
        }

        private static void AppendRich(RichTextBox box, string text, Color color, bool bold)
        {
            box.SelectionStart = box.TextLength;
            box.SelectionLength = 0;
            box.SelectionColor = color;
            box.SelectionFont = bold ? AppTheme.SemiboldFont : AppTheme.SmallFont;
            box.AppendText(text + Environment.NewLine);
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

        private void ShowProgress(bool visible)
        {
            pbExport.Visible = visible;
            if (visible)
            {
                pbExport.Value = 0;
            }
            else
            {
                lblProgress.Text = string.Empty;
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

        /// <summary>The columns, filters and sorting chosen for one table, and its catalog details once read.</summary>
        private sealed class TableState
        {
            public ImportTableItem Item;
            public ExportTableDetails Details;
            public ExportTableSelection Selection;

            /// <summary>The user cleared every column (the export check reports it).</summary>
            public bool NoColumns;

            public string FullName => Item.FullName;
        }

        private sealed class OperationScope : IDisposable
        {
            private DataExportForm _owner;

            public OperationScope(DataExportForm owner)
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
