using System;
using System.Collections.Generic;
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
using DatabaseBackupRestoreTool.Data.Import;
using DatabaseBackupRestoreTool.UI.Controls;
using DatabaseBackupRestoreTool.UI.Infrastructure;
using DatabaseBackupRestoreTool.UI.Models;
using DatabaseBackupRestoreTool.UI.Navigation;
using DatabaseBackupRestoreTool.UI.Services;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Forms
{
    /// <summary>
    /// Data Import module (Phase 10): choose the destination database and table on the connected server, choose an Excel,
    /// CSV, JSON, XML or SQL INSERT file and preview its first 100 records, map file columns to table columns, validate
    /// every row (nothing is changed), confirm, import in batches inside transactions, and review or export the report.
    /// </summary>
    public partial class DataImportForm : Form, IModulePage, IApplicationCloseGuard, IModuleRequestTarget
    {
        private const string NotMapped = "(not imported)";
        private const string EmptyNull = "NULL";
        private const string EmptyDefault = "Default";
        private const string EmptyKeep = "Keep current";
        private const string EmptyError = "Error";
        private const string Invariant = "(invariant)";

        private readonly IDataImportService _import;
        private readonly IActiveConnectionContext _activeConnection;
        private readonly INavigationService _navigation;
        private readonly IDialogService _dialogs;
        private readonly IStatusService _status;
        private readonly IAppLogger _logger;
        private readonly RoleGate _gate;

        private ImportTarget _target;
        private ImportTableDetails _table;
        private ImportFileInfo _file;
        private string _filePath;
        private ImportFileFormat? _format;
        private string _columnsSignature;
        private ImportValidationReport _plan;
        private string _planKey;
        private ImportResult _lastResult;
        private string _loadedFingerprint;
        private string _lastProgressMessage;
        private bool _isBusy;
        private bool _isRunning;
        private bool _suppressEvents;
        private bool _importIsDanger;
        private CancellationTokenSource _operation;

        public DataImportForm(
            IDataImportService import,
            IActiveConnectionContext activeConnection,
            INavigationService navigation,
            IDialogService dialogs,
            IStatusService status,
            IAppLogger logger,
            IAuthorizationService authorization)
        {
            _import = import;
            _activeConnection = activeConnection;
            _navigation = navigation;
            _dialogs = dialogs;
            _status = status;
            _logger = logger.ForContext<DataImportForm>();

            _gate = new RoleGate(authorization, this, UpdateButtons);
            InitializeComponent();
            _gate.ToolTip = toolTip;
            Disposed += (sender, e) => _gate.Dispose();
            FillChoices();
            ApplyTheme();
            ShowNotConnected();

            _activeConnection.Changed += ActiveConnection_Changed;
            Disposed += (sender, e) =>
            {
                _activeConnection.Changed -= ActiveConnection_Changed;
                CancelOperation();
            };
        }

        // Set by a request from another page; applied once the databases and tables are loaded.
        private string _requestedDatabase;
        private string _requestedTable;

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

        /// <summary>Another page (the Database Explorer) asks to import into a table: it is selected, nothing more.</summary>
        public void Accept(ModuleRequest request)
        {
            var table = request as OpenTableRequest;
            if (table == null)
            {
                return;
            }

            if (_isRunning)
            {
                _status.SetStatus("An import is running; choose " + table.FullName + " when it has finished.", BadgeKind.Warning);
                return;
            }

            _requestedDatabase = table.DatabaseName;
            _requestedTable = table.FullName;
        }

        private void ApplyRequest()
        {
            string database = _requestedDatabase;
            _requestedDatabase = null;
            ImportDatabaseItem item = cboDatabase.Items.Cast<ImportDatabaseItem>().FirstOrDefault(d => string.Equals(d.Name, database, StringComparison.OrdinalIgnoreCase));
            if (item == null)
            {
                _requestedTable = null;
                _status.SetStatus("Data cannot be imported into " + database + " (system database, the tool's database, or not available).", BadgeKind.Warning);
                return;
            }

            if (SelectedDatabase() == item)
            {
                LoadTables(true);
            }
            else
            {
                cboDatabase.SelectedItem = item;
            }
        }

        public bool CanNavigateAway()
        {
            // A running import continues; its progress stays on this page.
            return true;
        }

        public bool CanCloseApplication()
        {
            if (!_isRunning)
            {
                return true;
            }

            _dialogs.ShowWarning("Data Import", "An import is running. Cancel it (the open transaction is rolled back) or wait until it has finished before closing the application.");
            return false;
        }

        // ------------------------------------------------------------------ setup

        private void FillChoices()
        {
            _suppressEvents = true;
            try
            {
                cboDelimiter.Items.AddRange(new object[]
                {
                    new ComboItem<char?>("Detect", null), new ComboItem<char?>("Comma ,", ','), new ComboItem<char?>("Semicolon ;", ';'),
                    new ComboItem<char?>("Tab", '\t'), new ComboItem<char?>("Pipe |", '|')
                });
                cboEncoding.Items.AddRange(new object[]
                {
                    new ComboItem<string>("Detect", null), new ComboItem<string>("UTF-8", "utf-8"), new ComboItem<string>("Windows-1252", "windows-1252"),
                    new ComboItem<string>("UTF-16", "utf-16"), new ComboItem<string>("ISO-8859-1", "iso-8859-1")
                });
                var cultures = new List<string> { Invariant, CultureInfo.CurrentCulture.Name, "en-US", "en-GB", "de-DE", "fr-FR", "nl-NL", "es-ES", "it-IT", "en-IN" };
                cboCulture.Items.AddRange(cultures.Where(c => !string.IsNullOrEmpty(c)).Distinct(StringComparer.OrdinalIgnoreCase).Cast<object>().ToArray());
                cboMode.Items.AddRange(new object[]
                {
                    new ComboItem<ImportMode>("Insert only", ImportMode.InsertOnly),
                    new ComboItem<ImportMode>("Update existing records", ImportMode.UpdateExisting),
                    new ComboItem<ImportMode>("Insert or update (upsert)", ImportMode.Upsert),
                    new ComboItem<ImportMode>("Replace data (delete all, then insert)", ImportMode.ReplaceData)
                });
                cboTransaction.Items.AddRange(new object[]
                {
                    new ComboItem<ImportTransactionMode>("One transaction (all or nothing)", ImportTransactionMode.AllOrNothing),
                    new ComboItem<ImportTransactionMode>("Commit each batch", ImportTransactionMode.PerBatch)
                });
                cboExisting.Items.AddRange(new object[]
                {
                    new ComboItem<ImportExistingRowHandling>("Skip rows whose key exists", ImportExistingRowHandling.Skip),
                    new ComboItem<ImportExistingRowHandling>("Stop when a key exists", ImportExistingRowHandling.Fail)
                });
                cboInvalid.Items.AddRange(new object[]
                {
                    new ComboItem<ImportInvalidRowHandling>("Stop: import nothing", ImportInvalidRowHandling.StopImport),
                    new ComboItem<ImportInvalidRowHandling>("Skip invalid rows", ImportInvalidRowHandling.SkipRow)
                });
                cboIdentity.Items.AddRange(new object[]
                {
                    new ComboItem<ImportIdentityHandling>("SQL Server generates new values", ImportIdentityHandling.GenerateNew),
                    new ComboItem<ImportIdentityHandling>("Keep the file's values", ImportIdentityHandling.KeepSourceValues)
                });
                foreach (ComboBox combo in new[] { cboDelimiter, cboEncoding, cboMode, cboTransaction, cboExisting, cboInvalid, cboIdentity })
                {
                    combo.SelectedIndex = 0;
                }

                cboCulture.Text = Invariant;
                colMapEmpty.Items.AddRange(EmptyNull, EmptyDefault, EmptyKeep, EmptyError);
                colMapSource.Items.Add(NotMapped);
                openFileDialog.Filter = ImportFileReaderFactory.FileDialogFilter;
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private void ApplyTheme()
        {
            AutoScrollMinSize = new Size(UiScale.Px(1020), UiScale.Px(700));
            BackColor = tlpRoot.BackColor = tlpMain.BackColor = tlpLeft.BackColor = AppTheme.ContentBackground;
            lblSourceTitle.Font = lblOptionsTitle.Font = lblWorkTitle.Font = AppTheme.HeadingFont;
            lblSourceTitle.ForeColor = lblOptionsTitle.ForeColor = lblWorkTitle.ForeColor = AppTheme.TextPrimary;
            lblBannerTitle.Font = AppTheme.SemiboldFont;
            lblBannerTitle.ForeColor = AppTheme.TextPrimary;
            foreach (Label label in new[] { lblBannerDetail, lblTableInfo, lblFileInfo, lblOptionsNote, lblPreviewNote, lblMappingNote, lblHistoryNote, lblProgress })
            {
                label.ForeColor = AppTheme.TextSecondary;
            }

            foreach (Label caption in new[] { lblDatabase, lblTable, lblFile, lblChoice, lblDelimiter, lblEncoding, lblReading, lblCulture, lblDateFormat, lblMode, lblTransaction,
                         lblExisting, lblInvalid, lblIdentity, lblBatch, lblTimeout, lblConfirm, lblHistoryFilter })
            {
                caption.ForeColor = AppTheme.TextSecondary;
            }

            ThemeHelper.StylePrimaryButton(btnImport);
            btnImport.EnabledChanged += ApplyImportColors;
            foreach (Button button in new[] { btnRefresh, btnBrowse, btnAutoMap, btnClearMapping, btnValidate, btnCancel, btnExport, btnHistoryRefresh })
            {
                ThemeHelper.StyleSecondaryButton(button);
            }

            foreach (DataGridView grid in new[] { dgvPreview, dgvMapping, dgvIssues, dgvHistory })
            {
                ThemeHelper.StyleGrid(grid);
            }

            dgvMapping.ReadOnly = false;
            dgvMapping.RowTemplate.Height = UiScale.Px(26);
            colMapType.DefaultCellStyle.ForeColor = colMapInfo.DefaultCellStyle.ForeColor = AppTheme.TextSecondary;
            colMapInfo.DefaultCellStyle.Font = colIssueValue.DefaultCellStyle.Font = AppTheme.SmallFont;
            colIssueRow.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            foreach (DataGridViewColumn column in new DataGridViewColumn[] { colHistInserted, colHistUpdated, colHistDeleted, colHistSkipped, colHistRejected })
            {
                column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }

            colHistStarted.DefaultCellStyle.ForeColor = colHistBy.DefaultCellStyle.ForeColor = colIssueLocation.DefaultCellStyle.ForeColor = AppTheme.TextSecondary;
            rtbValidation.BackColor = rtbLog.BackColor = AppTheme.Surface;
            foreach (TabPage page in tabWork.TabPages)
            {
                page.BackColor = AppTheme.Surface;
            }

            lblOptionsNote.Text = "Validation reads the whole file and changes nothing. The import runs only what was validated.";
            lblPreviewNote.Text = "Choose a file to see its first " + ImportFileOptions.DefaultPreviewRows + " records.";
            toolTip.SetToolTip(cboDatabase, "Databases of the connected server. System databases and the tool's own database are not offered.");
            toolTip.SetToolTip(btnBrowse, "Excel (.xlsx, .xls), CSV, JSON, XML, or a SQL script of INSERT statements (parsed for its values, never executed)");
            toolTip.SetToolTip(cboChoice, "The worksheet (Excel), record element (XML), array (JSON) or table (SQL INSERT script) to read");
            toolTip.SetToolTip(cboCulture, "How numbers and dates written as text are read (for example de-DE: 1.234,5 and 31.12.2024). ISO dates (2024-12-31) are always accepted.");
            toolTip.SetToolTip(txtDateFormat, "Optional exact date format of the file, for example dd/MM/yyyy");
            toolTip.SetToolTip(chkEmptyNull, "Ticked: empty text counts as an empty value (NULL or the column default) for text columns too");
            toolTip.SetToolTip(cboMode, "Insert only: new records. Update: change records whose key matches. Upsert: update matches, insert the rest. Replace: delete every record first (one transaction).");
            toolTip.SetToolTip(cboTransaction, "All or nothing: any failure rolls back the whole import. Commit each batch: earlier batches stay if a later one fails.");
            toolTip.SetToolTip(cboExisting, "Insert only: what happens to rows whose key columns already exist in the table");
            toolTip.SetToolTip(cboInvalid, "Rows that fail validation (wrong type, too long, missing required value, duplicate key in the file)");
            toolTip.SetToolTip(cboIdentity, "Keeping the file's identity values uses SET IDENTITY_INSERT and needs ALTER permission on the table");
            toolTip.SetToolTip(nudBatchSize, "Rows sent to SQL Server per batch (SqlBulkCopy into a staging table, then one set-based statement per batch)");
            toolTip.SetToolTip(btnAutoMap, "Match file columns to table columns by name and mark the primary key as key columns");
            toolTip.SetToolTip(btnValidate, "Read the whole file, check every value and compare the keys with the table. Nothing is changed.");
            toolTip.SetToolTip(chkBackup, "A full, copy-only, verified backup of the database before the import. If it fails, nothing is imported.");
            toolTip.SetToolTip(btnExport, "Export the validation report, or the import report after an import, as PDF, Excel, CSV or text");
        }

        // ------------------------------------------------------------------ target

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
                OperationResult<ImportTarget> result;
                using (BeginOperation(announce ? "Reading the databases of the server..." : null))
                {
                    result = await _import.LoadTargetAsync(_operation.Token);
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

        private void ShowTarget(ImportTarget target)
        {
            _target = target;
            _loadedFingerprint = CurrentFingerprint();
            string previous = _requestedDatabase ?? (SelectedDatabase() == null ? target.ConnectedDatabase : SelectedDatabase().Name);
            _requestedDatabase = null;
            _suppressEvents = true;
            try
            {
                cboDatabase.Items.Clear();
                foreach (ImportDatabaseItem database in target.Databases.Where(d => d.CanImport))
                {
                    cboDatabase.Items.Add(database);
                }

                ImportDatabaseItem selected = cboDatabase.Items.Cast<ImportDatabaseItem>().FirstOrDefault(d => string.Equals(d.Name, previous, StringComparison.OrdinalIgnoreCase));
                cboDatabase.SelectedItem = selected;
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
                ClearTable();
                _status.SetStatus("Select the database to import into.");
            }
        }

        private void ShowNotConnected()
        {
            _target = null;
            _loadedFingerprint = null;
            badgeTarget.SetStatus(new StatusDisplay("Not connected", BadgeKind.Neutral));
            lblBannerTitle.Text = "No database connection";
            lblBannerDetail.Text = "Connect to the server in Database Connections, then choose the database and table to import into.";
            cboDatabase.Items.Clear();
            ClearTable();
            UpdateButtons();
        }

        private void UpdateBanner()
        {
            if (_target == null)
            {
                return;
            }

            ImportDatabaseItem database = SelectedDatabase();
            bool production = database != null && database.IsProduction;
            badgeTarget.SetStatus(production ? new StatusDisplay("PRODUCTION", BadgeKind.Danger) : new StatusDisplay("Connected", BadgeKind.Success));
            lblBannerTitle.Text = _target.ServerName + (database == null ? string.Empty : " / " + database.Name)
                                  + (_table == null ? string.Empty : " / " + _table.Table.FullName);
            lblBannerDetail.Text = production
                ? "PRODUCTION database: imports need the DBA role and the security policy, and typed confirmation."
                : "Imports run through the active connection. SQL INSERT files are parsed for their values, never executed.";
        }

        private void CboDatabase_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_suppressEvents)
            {
                return;
            }

            ClearTable();
            UpdateBanner();
            LoadTables(true);
        }

        private async void LoadTables(bool announce)
        {
            ImportDatabaseItem database = SelectedDatabase();
            if (database == null || _isBusy)
            {
                return;
            }

            try
            {
                OperationResult<IReadOnlyList<ImportTableItem>> result;
                using (BeginOperation(announce ? "Reading the tables of " + database.Name + "..." : null))
                {
                    result = await _import.ListTablesAsync(database.Name, _operation.Token);
                }

                if (IsDisposed || SelectedDatabase() != database)
                {
                    return;
                }

                string previous = _requestedTable ?? (_table == null ? null : _table.Table.FullName);
                _requestedTable = null;
                _suppressEvents = true;
                try
                {
                    cboTable.Items.Clear();
                    if (result.Succeeded)
                    {
                        foreach (ImportTableItem table in result.Value)
                        {
                            cboTable.Items.Add(table);
                        }

                        cboTable.SelectedItem = cboTable.Items.Cast<ImportTableItem>().FirstOrDefault(t => t.FullName == previous);
                    }
                }
                finally
                {
                    _suppressEvents = false;
                }

                if (!result.Succeeded)
                {
                    lblTableInfo.Text = result.Message;
                    _status.SetStatus(result.Message, BadgeKind.Danger);
                    return;
                }

                lblTableInfo.Text = result.Value.Count == 0 ? database.Name + " has no user tables." : result.Value.Count + " table(s). Select the destination table.";
                if (cboTable.SelectedItem != null)
                {
                    LoadTable();
                }
                else
                {
                    _status.SetStatus(result.Value.Count + " table(s) in " + database.Name + ".");
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Reading the tables", ex);
            }
        }

        private void CboTable_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!_suppressEvents)
            {
                LoadTable();
            }
        }

        /// <param name="afterImport">After an import: the status bar shows its result again once the table is re-read.</param>
        private async void LoadTable(ImportResult afterImport = null)
        {
            ImportDatabaseItem database = SelectedDatabase();
            var item = cboTable.SelectedItem as ImportTableItem;
            if (database == null || item == null || _isBusy)
            {
                return;
            }

            try
            {
                OperationResult<ImportTableDetails> result;
                using (BeginOperation("Reading the columns of " + item.FullName + "..."))
                {
                    result = await _import.GetTableAsync(database.Name, item.Schema, item.Name, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    _table = null;
                    lblTableInfo.Text = result.Message;
                    _status.SetStatus(result.Message, BadgeKind.Danger);
                    ShowMapping(null);
                    return;
                }

                ImportTableDetails previous = _table;
                _table = result.Value;
                TableSchemaInfo table = _table.Table;
                bool sameTable = previous != null && previous.Table.ObjectId == table.ObjectId
                                 && previous.Table.Columns.Select(c => c.Name).SequenceEqual(table.Columns.Select(c => c.Name));
                lblTableInfo.Text = table.Columns.Count + " columns" + (table.RowCount.HasValue ? ", " + table.RowCount.Value.ToString("N0", CultureInfo.CurrentCulture) + " rows" : string.Empty)
                                    + ". " + string.Join(" ", _table.Notes);
                toolTip.SetToolTip(lblTableInfo, string.Join("\r\n", _table.Notes));
                if (afterImport != null)
                {
                    _status.SetStatus(afterImport.Message, ResultKind(afterImport));
                }
                else
                {
                    _status.SetStatus(table.FullName + " selected.");
                }

                UpdateBanner();
                if (sameTable && dgvMapping.Rows.Count > 0)
                {
                    // Re-read (for example after an import): keep the user's mapping.
                    ShowMapping(BuildMappings());
                }
                else
                {
                    AutoMap();
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Reading the table", ex);
            }
        }

        private void ClearTable()
        {
            _table = null;
            _suppressEvents = true;
            try
            {
                cboTable.Items.Clear();
            }
            finally
            {
                _suppressEvents = false;
            }

            lblTableInfo.Text = string.Empty;
            ShowMapping(null);
            InvalidatePlan();
        }

        // ------------------------------------------------------------------ file

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(_filePath))
            {
                try
                {
                    openFileDialog.InitialDirectory = Path.GetDirectoryName(_filePath);
                }
                catch (ArgumentException)
                {
                }
            }

            if (openFileDialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            ImportFileFormat? format = _import.DetectFormat(openFileDialog.FileName);
            if (format == null)
            {
                _dialogs.ShowWarning("Data Import", "The file type is not supported. Choose an Excel, CSV, JSON, XML or SQL file.");
                return;
            }

            _filePath = openFileDialog.FileName;
            _format = format;
            _file = null;
            _columnsSignature = null;
            txtFile.Text = Path.GetFileName(_filePath);
            toolTip.SetToolTip(txtFile, _filePath);
            _suppressEvents = true;
            try
            {
                cboChoice.Items.Clear();
                cboDelimiter.SelectedIndex = 0;
                cboEncoding.SelectedIndex = 0;
                chkHeader.Checked = true;
            }
            finally
            {
                _suppressEvents = false;
            }

            UpdateFormatControls();
            InspectFile();
        }

        private void FileOption_Changed(object sender, EventArgs e)
        {
            if (_suppressEvents || _filePath == null)
            {
                return;
            }

            InspectFile();
        }

        private async void InspectFile()
        {
            ImportFileOptions options = BuildFileOptions();
            if (options == null || _isBusy)
            {
                return;
            }

            InvalidatePlan();
            try
            {
                OperationResult<ImportFileInfo> result;
                using (BeginOperation("Reading " + Path.GetFileName(options.FilePath) + "..."))
                {
                    result = await _import.InspectFileAsync(options, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    _file = null;
                    lblFileInfo.Text = result.Message;
                    lblFileInfo.ForeColor = AppTheme.Danger;
                    ShowPreview(null);
                    _status.SetStatus(result.Message, BadgeKind.Danger);
                    UpdateButtons();
                    return;
                }

                ShowFile(result.Value);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Reading the file", ex);
            }
        }

        private void ShowFile(ImportFileInfo file)
        {
            _file = file;
            ImportFileOptions effective = file.EffectiveOptions;
            IReadOnlyList<string> choices = file.Format == ImportFileFormat.Excel ? file.Sheets
                : file.Format == ImportFileFormat.Xml ? file.XmlRowElements
                : file.Format == ImportFileFormat.Json ? file.JsonArrayPaths
                : file.Format == ImportFileFormat.SqlInsert ? file.SqlTables
                : new string[0];
            string chosen = file.Format == ImportFileFormat.Excel ? effective.SheetName
                : file.Format == ImportFileFormat.Xml ? effective.XmlRowElement
                : file.Format == ImportFileFormat.Json ? effective.JsonArrayPath
                : file.Format == ImportFileFormat.SqlInsert ? effective.SqlSourceTable
                : null;
            _suppressEvents = true;
            try
            {
                cboChoice.Items.Clear();
                foreach (string choice in choices)
                {
                    cboChoice.Items.Add(choice);
                }

                if (chosen != null && !cboChoice.Items.Contains(chosen))
                {
                    cboChoice.Items.Add(chosen);
                }

                cboChoice.SelectedItem = chosen;
            }
            finally
            {
                _suppressEvents = false;
            }

            var info = new StringBuilder();
            info.Append(FormatName(file.Format)).Append(", ").Append(FormatHelper.FormatBytes(file.SizeBytes)).Append(", ")
                .Append(file.Columns.Count).Append(" column(s)");
            if (file.Format == ImportFileFormat.Csv)
            {
                info.Append(", ").Append(DelimiterName(effective.Delimiter)).Append(", ").Append(effective.EncodingName);
            }

            info.Append(". ");
            info.Append(file.HasMoreRows ? "Preview: first " + file.PreviewRows.Count + " records." : file.PreviewRows.Count + " record(s).");
            foreach (string warning in file.Warnings.Take(3))
            {
                info.Append(' ').Append(warning);
            }

            lblFileInfo.Text = info.ToString();
            lblFileInfo.ForeColor = file.Warnings.Count > 0 ? AppTheme.Warning : AppTheme.TextSecondary;
            toolTip.SetToolTip(lblFileInfo, string.Join("\r\n", file.Warnings));
            ShowPreview(file);

            string signature = string.Join("\u001F", file.Columns.Select(c => c.Name));
            bool columnsChanged = signature != _columnsSignature;
            _columnsSignature = signature;
            RefreshSourceItems();
            if (columnsChanged)
            {
                AutoMap();
            }

            _status.SetStatus(file.FileName + " read: " + file.Columns.Count + " column(s).");
            UpdateButtons();
        }

        private void ShowPreview(ImportFileInfo file)
        {
            dgvPreview.SuspendLayout();
            try
            {
                dgvPreview.Rows.Clear();
                dgvPreview.Columns.Clear();
                if (file == null)
                {
                    lblPreviewNote.Text = "Choose a file to see its first " + ImportFileOptions.DefaultPreviewRows + " records.";
                    return;
                }

                var number = new DataGridViewTextBoxColumn { HeaderText = "#", Width = UiScale.Px(48), SortMode = DataGridViewColumnSortMode.NotSortable };
                number.DefaultCellStyle.ForeColor = AppTheme.TextMuted;
                number.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                dgvPreview.Columns.Add(number);
                foreach (ImportSourceColumn column in file.Columns)
                {
                    dgvPreview.Columns.Add(new DataGridViewTextBoxColumn
                    {
                        HeaderText = column.Name,
                        Width = UiScale.Px(110),
                        SortMode = DataGridViewColumnSortMode.NotSortable
                    });
                }

                int rowNumber = 0;
                foreach (object[] values in file.PreviewRows)
                {
                    var cells = new object[file.Columns.Count + 1];
                    cells[0] = ++rowNumber;
                    for (int i = 0; i < file.Columns.Count; i++)
                    {
                        object value = i < values.Length ? values[i] : null;
                        cells[i + 1] = value == null ? "NULL" : ImportValueConverter.Display(value);
                    }

                    dgvPreview.Rows.Add(cells);
                }

                lblPreviewNote.Text = file.HasMoreRows
                    ? "The first " + file.PreviewRows.Count + " records of " + file.FileName + ". Validation reads all of them."
                    : file.PreviewRows.Count + " record(s) in " + file.FileName + ".";
            }
            finally
            {
                dgvPreview.ResumeLayout();
            }
        }

        private ImportFileOptions BuildFileOptions()
        {
            if (_filePath == null || _format == null)
            {
                return null;
            }

            string choice = cboChoice.SelectedItem as string;
            string culture = (cboCulture.Text ?? string.Empty).Trim();
            return new ImportFileOptions
            {
                FilePath = _filePath,
                Format = _format.Value,
                SheetName = _format == ImportFileFormat.Excel ? choice : null,
                XmlRowElement = _format == ImportFileFormat.Xml ? choice : null,
                JsonArrayPath = _format == ImportFileFormat.Json ? choice : null,
                SqlSourceTable = _format == ImportFileFormat.SqlInsert ? choice : null,
                HasHeaderRow = chkHeader.Checked,
                Delimiter = Selected<char?>(cboDelimiter),
                EncodingName = Selected<string>(cboEncoding),
                CultureName = culture == Invariant ? string.Empty : culture,
                DateFormat = string.IsNullOrWhiteSpace(txtDateFormat.Text) ? null : txtDateFormat.Text.Trim(),
                TrimValues = chkTrim.Checked,
                EmptyTextIsNull = chkEmptyNull.Checked
            };
        }

        private void UpdateFormatControls()
        {
            ImportFileFormat? format = _format;
            lblChoice.Text = format == ImportFileFormat.Excel ? "Sheet"
                : format == ImportFileFormat.Xml ? "Record element"
                : format == ImportFileFormat.Json ? "Records array"
                : format == ImportFileFormat.SqlInsert ? "INSERT table"
                : "Sheet";
            bool csv = format == ImportFileFormat.Csv;
            lblDelimiter.Enabled = flpCsv.Enabled = csv;
            chkHeader.Enabled = csv || format == ImportFileFormat.Excel;
        }

        // ------------------------------------------------------------------ mapping

        private void AutoMap()
        {
            if (_table == null || _file == null)
            {
                ShowMapping(_table == null ? null : _import.AutoMap(_table.Table, new ImportSourceColumn[0], SelectedMode(), Selected<ImportIdentityHandling>(cboIdentity)));
                return;
            }

            ShowMapping(_import.AutoMap(_table.Table, _file.Columns, SelectedMode(), Selected<ImportIdentityHandling>(cboIdentity)));
        }

        private void BtnAutoMap_Click(object sender, EventArgs e)
        {
            AutoMap();
            _status.SetStatus("Columns mapped by name.");
        }

        private void BtnClearMapping_Click(object sender, EventArgs e)
        {
            foreach (DataGridViewRow row in dgvMapping.Rows)
            {
                if (!row.ReadOnly)
                {
                    row.Cells[colMapSource.Index].Value = NotMapped;
                    row.Cells[colMapKey.Index].Value = false;
                }
            }

            InvalidatePlan();
        }

        private void ShowMapping(IList<ImportColumnMapping> mappings)
        {
            _suppressEvents = true;
            try
            {
                dgvMapping.Rows.Clear();
                if (_table == null)
                {
                    lblMappingNote.Text = "Select the destination table.";
                    return;
                }

                RefreshSourceItems();
                bool update = SelectedMode() == ImportMode.UpdateExisting;
                foreach (TableColumnInfo column in _table.Table.Columns)
                {
                    ImportColumnMapping mapping = mappings == null ? null : mappings.FirstOrDefault(m => string.Equals(m.TargetColumn, column.Name, StringComparison.OrdinalIgnoreCase));
                    string source = mapping != null && mapping.IsMapped && colMapSource.Items.Contains(mapping.SourceColumn) ? mapping.SourceColumn : NotMapped;
                    string empty = mapping == null ? (column.IsNullable ? EmptyNull : EmptyError) : EmptyText(mapping.EmptyValues, update);
                    int index = dgvMapping.Rows.Add(column.Name, column.DisplayType, source, mapping != null && mapping.IsKey, empty, ColumnNotes(column));
                    DataGridViewRow row = dgvMapping.Rows[index];
                    row.Tag = column;
                    if (!column.CanImport)
                    {
                        row.ReadOnly = true;
                        row.DefaultCellStyle.ForeColor = AppTheme.TextMuted;
                        row.Cells[colMapSource.Index].Value = NotMapped;
                    }
                }

                UpdateMappingNote();
            }
            finally
            {
                _suppressEvents = false;
            }

            InvalidatePlan();
        }

        private void RefreshSourceItems()
        {
            var wanted = new List<string> { NotMapped };
            if (_file != null)
            {
                wanted.AddRange(_file.Columns.Select(c => c.Name));
            }

            if (colMapSource.Items.Cast<string>().SequenceEqual(wanted))
            {
                return;
            }

            // Cells must hold an item of the list: reset values that no longer exist before replacing the items.
            foreach (DataGridViewRow row in dgvMapping.Rows)
            {
                var value = row.Cells[colMapSource.Index].Value as string;
                if (value == null || !wanted.Contains(value))
                {
                    row.Cells[colMapSource.Index].Value = NotMapped;
                }
            }

            colMapSource.Items.Clear();
            colMapSource.Items.AddRange(wanted.Cast<object>().ToArray());
        }

        private static string ColumnNotes(TableColumnInfo column)
        {
            if (!column.CanImport)
            {
                return column.NotImportableReason + "; not imported";
            }

            var notes = new List<string>();
            if (column.IsPrimaryKey)
            {
                notes.Add("primary key");
            }

            if (column.IsIdentity)
            {
                notes.Add("identity");
            }

            if (column.IsRequired)
            {
                notes.Add("required");
            }
            else if (!column.IsNullable && !column.IsIdentity)
            {
                notes.Add("NOT NULL");
            }

            if (column.HasDefault)
            {
                notes.Add("default " + column.DefaultDefinition);
            }

            return string.Join(", ", notes);
        }

        private static string EmptyText(ImportEmptyValueHandling handling, bool update)
        {
            switch (handling)
            {
                case ImportEmptyValueHandling.Null: return EmptyNull;
                case ImportEmptyValueHandling.ColumnDefault: return update ? EmptyKeep : EmptyDefault;
                default: return EmptyError;
            }
        }

        private IList<ImportColumnMapping> BuildMappings()
        {
            var mappings = new List<ImportColumnMapping>();
            foreach (DataGridViewRow row in dgvMapping.Rows)
            {
                var column = row.Tag as TableColumnInfo;
                if (column == null || !column.CanImport)
                {
                    continue;
                }

                var source = row.Cells[colMapSource.Index].Value as string;
                var empty = row.Cells[colMapEmpty.Index].Value as string;
                mappings.Add(new ImportColumnMapping
                {
                    TargetColumn = column.Name,
                    SourceColumn = source == null || source == NotMapped ? null : source,
                    IsKey = row.Cells[colMapKey.Index].Value is bool && (bool)row.Cells[colMapKey.Index].Value,
                    EmptyValues = empty == EmptyNull ? ImportEmptyValueHandling.Null : empty == EmptyDefault || empty == EmptyKeep ? ImportEmptyValueHandling.ColumnDefault : ImportEmptyValueHandling.Error
                });
            }

            return mappings;
        }

        private void UpdateMappingNote()
        {
            if (_table == null)
            {
                lblMappingNote.Text = string.Empty;
                return;
            }

            IList<ImportColumnMapping> mappings = BuildMappings();
            int mapped = mappings.Count(m => m.IsMapped);
            int keys = mappings.Count(m => m.IsKey);
            int requiredMissing = _table.Table.Columns.Count(c => c.IsRequired && !mappings.Any(m => m.IsMapped && string.Equals(m.TargetColumn, c.Name, StringComparison.OrdinalIgnoreCase)));
            lblMappingNote.Text = mapped + " of " + mappings.Count + " column(s) mapped, " + keys + " key column(s)"
                                  + (requiredMissing > 0 ? "; " + requiredMissing + " required column(s) not mapped" : string.Empty) + ".";
            lblMappingNote.ForeColor = requiredMissing > 0 && SelectedMode() != ImportMode.UpdateExisting ? AppTheme.Warning : AppTheme.TextSecondary;
        }

        private void DgvMapping_CurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            // Combo and check box cells commit at once, so the mapping is current when Validate is clicked.
            if (dgvMapping.IsCurrentCellDirty)
            {
                dgvMapping.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        }

        private void DgvMapping_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (_suppressEvents || e.RowIndex < 0)
            {
                return;
            }

            DataGridViewRow row = dgvMapping.Rows[e.RowIndex];
            if (e.ColumnIndex == colMapKey.Index && row.Cells[colMapKey.Index].Value is bool && (bool)row.Cells[colMapKey.Index].Value
                && NotMapped.Equals(row.Cells[colMapSource.Index].Value))
            {
                _status.SetStatus("A key column needs a file column. Choose its file column first.", BadgeKind.Warning);
            }

            UpdateMappingNote();
            InvalidatePlan();
        }

        private void DgvMapping_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            // A value that is no longer in the list (for example after another file was read).
            e.ThrowException = false;
            if (e.RowIndex >= 0 && e.ColumnIndex == colMapSource.Index)
            {
                dgvMapping.Rows[e.RowIndex].Cells[e.ColumnIndex].Value = NotMapped;
            }
        }

        // ------------------------------------------------------------------ options

        private void Options_Changed(object sender, EventArgs e)
        {
            if (_suppressEvents)
            {
                return;
            }

            if (sender == cboMode && _table != null)
            {
                // "Default" means "keep the current value" when updating.
                bool update = SelectedMode() == ImportMode.UpdateExisting;
                _suppressEvents = true;
                try
                {
                    foreach (DataGridViewRow row in dgvMapping.Rows)
                    {
                        var empty = row.Cells[colMapEmpty.Index].Value as string;
                        if (empty == EmptyDefault || empty == EmptyKeep)
                        {
                            row.Cells[colMapEmpty.Index].Value = update ? EmptyKeep : EmptyDefault;
                        }
                    }
                }
                finally
                {
                    _suppressEvents = false;
                }
            }

            if (sender == cboIdentity && _table != null && _table.Table.IdentityColumn != null)
            {
                _status.SetStatus("Click Auto map (Column mapping tab) to map the identity column for the new setting.", BadgeKind.Info);
            }

            bool insertOnly = SelectedMode() == ImportMode.InsertOnly;
            cboExisting.Enabled = lblExisting.Enabled = insertOnly;
            cboTransaction.Enabled = SelectedMode() != ImportMode.ReplaceData;
            InvalidatePlan();
        }

        private ImportRequest BuildRequest()
        {
            ImportDatabaseItem database = SelectedDatabase();
            ImportFileOptions file = BuildFileOptions();
            if (database == null || _table == null || file == null || _file == null)
            {
                return null;
            }

            return new ImportRequest
            {
                DatabaseName = database.Name,
                Table = _table.Table,
                File = file,
                Mappings = BuildMappings(),
                Mode = SelectedMode(),
                TransactionMode = Selected<ImportTransactionMode>(cboTransaction),
                ExistingRows = Selected<ImportExistingRowHandling>(cboExisting),
                InvalidRows = Selected<ImportInvalidRowHandling>(cboInvalid),
                Identity = Selected<ImportIdentityHandling>(cboIdentity),
                BatchSize = (int)nudBatchSize.Value,
                CommandTimeoutSeconds = (int)nudTimeout.Value
            };
        }

        // ------------------------------------------------------------------ validation

        private async void BtnValidate_Click(object sender, EventArgs e)
        {
            ImportRequest request = BuildRequest();
            if (request == null || _isBusy)
            {
                return;
            }

            string key = DataImportService.Fingerprint(request);
            _lastProgressMessage = null;
            try
            {
                OperationResult<ImportValidationReport> result;
                using (BeginOperation("Validating " + _file.FileName + "..."))
                {
                    ShowProgress(true);
                    lblProgress.Text = "Reading...";
                    result = await _import.ValidateAsync(request, new Progress<ImportProgress>(OnProgress), _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                ShowProgress(false);
                if (!result.Succeeded)
                {
                    InvalidatePlan();
                    _status.SetStatus(result.Message, BadgeKind.Danger);
                    _dialogs.ShowWarning("Data Import", result.Message);
                    return;
                }

                _plan = result.Value;
                _planKey = key;
                _lastResult = null;
                ShowValidation(_plan);
                tabWork.SelectedTab = tabValidation;
                string reason = _plan.CannotImportReason;
                _status.SetStatus(reason == null
                        ? "Validation complete: " + _plan.ValidRows.ToString("N0", CultureInfo.CurrentCulture) + " row(s) ready to import."
                        : "Validation complete: " + reason,
                    reason == null ? (_plan.InvalidRows > 0 || _plan.WarningCount > 0 ? BadgeKind.Warning : BadgeKind.Success) : BadgeKind.Danger);
            }
            catch (OperationCanceledException)
            {
                _status.SetStatus("Validation cancelled.", BadgeKind.Warning);
            }
            catch (Exception ex)
            {
                HandleUnexpected("Validation", ex);
            }
            finally
            {
                ShowProgress(false);
                UpdateButtons();
            }
        }

        private void ShowValidation(ImportValidationReport plan)
        {
            rtbValidation.Clear();
            string reason = plan.CannotImportReason;
            AppendRich(rtbValidation, reason == null ? "Ready to import" : "Cannot import", reason == null ? AppTheme.Success : AppTheme.Danger, true);
            AppendRich(rtbValidation, string.Format(CultureInfo.CurrentCulture,
                "{0:N0} row(s) read: {1:N0} valid, {2:N0} invalid ({3:N0} duplicate key(s) in the file), {4:N0} with warnings.",
                plan.RowsRead, plan.ValidRows, plan.InvalidRows, plan.DuplicateKeyRows, plan.RowsWithWarnings), AppTheme.TextPrimary, false);
            var expected = new List<string>();
            if (plan.ExpectedDeletes > 0)
            {
                expected.Add(plan.ExpectedDeletes.ToString("N0", CultureInfo.CurrentCulture) + " deleted first");
            }

            expected.Add(plan.ExpectedInserts.ToString("N0", CultureInfo.CurrentCulture) + " inserted");
            if (plan.Request.Mode == ImportMode.UpdateExisting || plan.Request.Mode == ImportMode.Upsert)
            {
                expected.Add(plan.ExpectedUpdates.ToString("N0", CultureInfo.CurrentCulture) + " updated");
            }

            if (plan.ExpectedSkips > 0)
            {
                expected.Add(plan.ExpectedSkips.ToString("N0", CultureInfo.CurrentCulture) + " skipped");
            }

            AppendRich(rtbValidation, "Expected: " + string.Join(", ", expected) + (plan.KeysChecked ? " (keys compared with the table)." : "."), AppTheme.TextPrimary, false);
            foreach (string error in plan.BlockingErrors)
            {
                AppendRich(rtbValidation, "✖ " + error, AppTheme.Danger, false);
            }

            if (reason != null && plan.BlockingErrors.Count == 0)
            {
                AppendRich(rtbValidation, "✖ " + reason, AppTheme.Danger, false);
            }

            foreach (string warning in plan.Warnings.Concat(plan.FileWarnings))
            {
                AppendRich(rtbValidation, "⚠ " + warning, AppTheme.Warning, false);
            }

            foreach (ImportIssueSummary summary in plan.IssueSummary.Take(8))
            {
                AppendRich(rtbValidation, string.Format(CultureInfo.CurrentCulture, "{0} {1}: {2} ({3:N0} row(s), first at {4})",
                    summary.Severity == ImportIssueSeverity.Error ? "✖" : "⚠", summary.Column ?? "Row", summary.Message, summary.Count, summary.FirstLocation),
                    summary.Severity == ImportIssueSeverity.Error ? AppTheme.Danger : AppTheme.Warning, false);
            }

            if (plan.IsProduction)
            {
                AppendRich(rtbValidation, "PRODUCTION database" + (plan.BackupRequired ? ": a verified backup is required first." : "."), AppTheme.Danger, false);
            }

            rtbValidation.SelectionStart = 0;
            rtbValidation.ScrollToCaret();

            dgvIssues.SuspendLayout();
            try
            {
                dgvIssues.Rows.Clear();
                foreach (ImportIssue issue in plan.Issues)
                {
                    int index = dgvIssues.Rows.Add(issue.RowNumber > 0 ? (object)issue.RowNumber : string.Empty, issue.Location, issue.Severity.ToString(), issue.Column, issue.Message, issue.Value);
                    dgvIssues.Rows[index].Tag = issue;
                }
            }
            finally
            {
                dgvIssues.ResumeLayout();
            }

            tabValidation.Text = plan.ErrorCount + plan.WarningCount > 0
                ? string.Format(CultureInfo.CurrentCulture, "Validation ({0:N0})", plan.ErrorCount + plan.WarningCount)
                : "Validation";
            ResetConfirmation(plan);
        }

        private void ResetConfirmation(ImportValidationReport plan)
        {
            _suppressEvents = true;
            try
            {
                txtConfirm.Text = string.Empty;
                chkBackup.Checked = plan != null && plan.BackupAvailable && (plan.BackupRequired || plan.BackupRecommended);
                lblConfirm.Text = plan == null
                    ? "Confirmation follows the validation."
                    : plan.RequiresTypedConfirmation ? "Type " + plan.ConfirmationText + " to confirm:" : "No typed confirmation is needed.";
                chkBackup.Text = plan == null || plan.BackupAvailable
                    ? "Back up the database first (full, copy-only, &verified)" + (plan != null && plan.BackupRequired ? " - required by the security policy" : string.Empty)
                    : "No backup possible: " + plan.BackupUnavailableReason;
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private void InvalidatePlan()
        {
            if (_plan == null && _planKey == null)
            {
                UpdateButtons();
                return;
            }

            _plan = null;
            _planKey = null;
            tabValidation.Text = "Validation";
            rtbValidation.Clear();
            AppendRich(rtbValidation, "The settings changed since the last validation. Validate again before importing.", AppTheme.TextSecondary, false);
            dgvIssues.Rows.Clear();
            ResetConfirmation(null);
            UpdateButtons();
        }

        private bool PlanIsCurrent()
        {
            if (_plan == null || _planKey == null)
            {
                return false;
            }

            ImportRequest request = BuildRequest();
            return request != null && DataImportService.Fingerprint(request) == _planKey;
        }

        private void Confirmation_Changed(object sender, EventArgs e)
        {
            if (!_suppressEvents)
            {
                UpdateButtons();
            }
        }

        private bool ConfirmationComplete(ImportValidationReport plan)
        {
            if (plan.RequiresTypedConfirmation && !string.Equals(txtConfirm.Text.Trim(), plan.ConfirmationText, StringComparison.Ordinal))
            {
                return false;
            }

            return !plan.BackupRequired || chkBackup.Checked;
        }

        // ------------------------------------------------------------------ import

        private async void BtnImport_Click(object sender, EventArgs e)
        {
            ImportValidationReport plan = _plan;
            if (_isBusy || plan == null || !PlanIsCurrent() || !plan.CanImport)
            {
                _dialogs.ShowWarning("Data Import", "Validate the import first: the settings changed since the last validation.");
                return;
            }

            if (!ConfirmationComplete(plan))
            {
                _dialogs.ShowWarning("Data Import", plan.RequiresTypedConfirmation ? "Type " + plan.ConfirmationText + " exactly to confirm." : "A backup is required first.");
                return;
            }

            if (!_dialogs.Confirm("Data Import", BuildFinalQuestion(plan)))
            {
                return;
            }

            var confirmation = new ImportConfirmation { CreateBackup = chkBackup.Checked, TypedConfirmation = txtConfirm.Text };
            rtbLog.Clear();
            tabWork.SelectedTab = tabLog;
            _lastProgressMessage = null;
            ImportResult result;
            try
            {
                using (BeginOperation("Importing into " + plan.TableName + "..."))
                {
                    _isRunning = true;
                    UpdateButtons();
                    ShowProgress(true);
                    lblProgress.Text = "Starting...";
                    try
                    {
                        result = await _import.ImportAsync(plan, confirmation, new Progress<ImportProgress>(OnProgress), _operation.Token);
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
                _planKey = null;
                ResetConfirmation(null);
                ShowProgress(false);
                ShowResult(result);
                if (result.ChangedData && _table != null)
                {
                    // Refresh the row count; the status bar keeps the import result.
                    LoadTable(result);
                }
            }
            catch (Exception ex)
            {
                HandleUnexpected("Import", ex);
            }
            finally
            {
                ShowProgress(false);
                UpdateButtons();
            }
        }

        private static string BuildFinalQuestion(ImportValidationReport plan)
        {
            var text = new StringBuilder();
            text.AppendFormat(CultureInfo.CurrentCulture, "Import {0:N0} row(s) from {1}\r\ninto {2} in {3} on {4} ({5})?", plan.ValidRows, plan.FileName, plan.TableName,
                plan.DatabaseName, plan.ServerName, DataImportService.Describe(plan.Request.Mode));
            text.AppendLine().AppendLine();
            if (plan.ExpectedDeletes > 0 || plan.Request.Mode == ImportMode.ReplaceData)
            {
                text.AppendLine("ALL " + plan.ExpectedDeletes.ToString("N0", CultureInfo.CurrentCulture) + " existing row(s) of " + plan.TableName + " are deleted first.");
            }

            text.AppendFormat(CultureInfo.CurrentCulture, "Expected: {0:N0} inserted, {1:N0} updated, {2:N0} skipped.", plan.ExpectedInserts, plan.ExpectedUpdates, plan.ExpectedSkips);
            if (plan.InvalidRows > 0)
            {
                text.AppendLine().AppendFormat(CultureInfo.CurrentCulture, "{0:N0} invalid row(s) are left out.", plan.InvalidRows);
            }

            bool oneTransaction = plan.Request.Mode == ImportMode.ReplaceData || plan.Request.TransactionMode == ImportTransactionMode.AllOrNothing;
            text.AppendLine().Append(oneTransaction
                ? "Everything runs in one transaction: if anything fails, the whole import is rolled back."
                : "Each batch of " + plan.Request.BatchSize.ToString("N0", CultureInfo.CurrentCulture) + " rows is committed: if a batch fails, earlier batches stay.");
            if (plan.Request.Mode == ImportMode.InsertOnly && plan.ExpectedSkips > 0)
            {
                text.AppendLine().Append("Rows whose key already exists are skipped.");
            }
            if (plan.IsProduction)
            {
                text.AppendLine().AppendLine().Append("THIS IS A PRODUCTION DATABASE.");
            }

            return text.ToString();
        }

        private static BadgeKind ResultKind(ImportResult result)
        {
            return result.Status == DataOperationStatus.Succeeded ? BadgeKind.Success
                : result.Status == DataOperationStatus.CompletedWithWarnings || result.Status == DataOperationStatus.Cancelled ? BadgeKind.Warning
                : BadgeKind.Danger;
        }

        private void ShowResult(ImportResult result)
        {
            BadgeKind kind = ResultKind(result);
            _status.SetStatus(result.Message, kind);
            AppendLog(result.Message);
            AppendLog(result.Hint);
            if (!string.IsNullOrEmpty(result.HistoryError))
            {
                AppendLog(result.HistoryError);
            }

            string message = result.Message + (string.IsNullOrEmpty(result.Hint) ? string.Empty : "\r\n\r\n" + result.Hint)
                             + (result.Backup != null && result.Backup.Succeeded ? "\r\n\r\nBackup before the import: " + result.Backup.FilePath : string.Empty);
            if (kind == BadgeKind.Success)
            {
                _dialogs.ShowInfo("Data Import", message);
            }
            else
            {
                _dialogs.ShowWarning("Data Import", message);
            }
        }

        private void OnProgress(ImportProgress progress)
        {
            if (IsDisposed)
            {
                return;
            }

            if (progress.Percent.HasValue)
            {
                pbImport.Value = Math.Max(0, Math.Min(100, progress.Percent.Value));
            }

            switch (progress.Stage)
            {
                case ImportStage.Validating:
                    lblProgress.Text = progress.RowsRead > 0 ? progress.RowsRead.ToString("N0", CultureInfo.CurrentCulture) + " rows read" : "Reading...";
                    break;
                case ImportStage.CheckingKeys:
                    lblProgress.Text = "Comparing keys...";
                    break;
                case ImportStage.BackingUp:
                    lblProgress.Text = "Backup" + (progress.Percent.HasValue ? " " + progress.Percent.Value + " %" : "...");
                    break;
                default:
                    lblProgress.Text = progress.RowsSent.ToString("N0", CultureInfo.CurrentCulture) + " rows sent" + (progress.Percent.HasValue ? " (" + progress.Percent.Value + " %)" : string.Empty);
                    break;
            }

            if (_isRunning && !string.IsNullOrEmpty(progress.Message) && progress.Message != _lastProgressMessage
                && (progress.Stage == ImportStage.Importing || progress.Stage == ImportStage.Validating && progress.RowsRead == 0))
            {
                _lastProgressMessage = progress.Message;
                AppendLog(progress.Message);
            }
        }

        private void BtnCancel_Click(object sender, EventArgs e)
        {
            if (!_isBusy)
            {
                return;
            }

            if (_isRunning && !_dialogs.Confirm("Data Import", "Cancel the running import?\r\n\r\nThe open transaction is rolled back. With \"commit each batch\", batches that were already committed stay in the table."))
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

        // ------------------------------------------------------------------ report

        private async void BtnExport_Click(object sender, EventArgs e)
        {
            ReportDocument document = _lastResult != null ? _import.BuildResultReport(_lastResult) : _plan != null ? _import.BuildValidationReport(_plan) : null;
            if (document == null || _isBusy)
            {
                return;
            }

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
                    result = await _import.ExportReportAsync(document, format, path, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                _status.SetStatus(result.Message, result.Succeeded ? BadgeKind.Success : BadgeKind.Danger);
                if (!result.Succeeded)
                {
                    _dialogs.ShowWarning("Data Import", result.Message);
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
                    OperationType = DataOperationTypes.Import,
                    ServerName = _target.ServerName,
                    Text = string.IsNullOrWhiteSpace(txtHistoryFilter.Text) ? null : txtHistoryFilter.Text.Trim()
                };
                OperationResult<IReadOnlyList<DataOperationRecord>> result = await _import.SearchHistoryAsync(criteria, CancellationToken.None);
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
                        record.DatabaseName + " / " + record.ObjectName,
                        record.SourceName,
                        DescribeMode(record.Mode),
                        ImportReportBuilder.StatusLabel(record.Status),
                        Number(record.RowsInserted), Number(record.RowsUpdated), Number(record.RowsDeleted), Number(record.RowsSkipped), Number(record.RowsRejected),
                        record.ExecutedBy);
                    DataGridViewRow row = dgvHistory.Rows[index];
                    row.Tag = record;
                    row.Cells[colHistStatus.Index].ToolTipText = record.StatusMessage ?? record.ErrorMessage;
                }

                lblHistoryNote.Text = string.Format(CultureInfo.CurrentCulture, "{0} import(s) on {1}. Double-click an entry for its details.", result.Value.Count, _target.ServerName);
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Listing imports failed");
                lblHistoryNote.Text = "The import history could not be read: " + ex.Message;
            }
        }

        private async void DgvHistory_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
            {
                return;
            }

            var record = dgvHistory.Rows[e.RowIndex].Tag as DataOperationRecord;
            if (record == null)
            {
                return;
            }

            try
            {
                OperationResult<DataOperationDetail> result = await _import.GetHistoryAsync(record.DataOperationId, CancellationToken.None);
                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    _dialogs.ShowWarning("Import history", result.Message);
                    return;
                }

                DataOperationRecord r = result.Value.Operation;
                var text = new StringBuilder();
                text.AppendLine(r.DatabaseName + " / " + r.ObjectName + (r.IsProduction ? " (PRODUCTION)" : string.Empty));
                text.AppendLine("File: " + r.SourceName + " (" + r.SourceFormat + (r.FileSizeBytes.HasValue ? ", " + FormatHelper.FormatBytes(r.FileSizeBytes.Value) : string.Empty) + ")");
                text.AppendLine("Mode: " + r.Mode + ", " + r.TransactionMode + ", batches of " + r.BatchSize);
                text.AppendLine("Started: " + r.StartedUtc.ToLocalTime().ToString("G", CultureInfo.CurrentCulture) + " by " + r.ExecutedBy + " on " + r.MachineName);
                text.AppendLine("Status: " + ImportReportBuilder.StatusLabel(r.Status) + (r.DurationMs.HasValue ? " in " + FormatHelper.FormatDuration(TimeSpan.FromMilliseconds(r.DurationMs.Value)) : string.Empty));
                if (!string.IsNullOrEmpty(r.StatusMessage))
                {
                    text.AppendLine(r.StatusMessage);
                }

                IReadOnlyList<ImportIssue> issues = result.Value.Issues;
                if (issues.Count > 0)
                {
                    text.AppendLine().AppendLine(issues.Count + " issue(s) recorded" + (issues.Count > 15 ? "; the first 15:" : ":"));
                    foreach (ImportIssue issue in issues.Take(15))
                    {
                        text.AppendLine("  " + (issue.RowNumber > 0 ? "Row " + issue.RowNumber + " " : string.Empty) + (string.IsNullOrEmpty(issue.Column) ? string.Empty : "[" + issue.Column + "] ") + issue.Message);
                    }
                }

                _dialogs.ShowInfo("Import history", text.ToString());
            }
            catch (Exception ex)
            {
                HandleUnexpected("Reading the import history", ex);
            }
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

        private void DgvIssues_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || (e.ColumnIndex != colIssueSeverity.Index && e.ColumnIndex != colIssueMessage.Index))
            {
                return;
            }

            var issue = dgvIssues.Rows[e.RowIndex].Tag as ImportIssue;
            if (issue != null)
            {
                e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = issue.Severity == ImportIssueSeverity.Error ? AppTheme.Danger : AppTheme.Warning;
            }
        }

        // ------------------------------------------------------------------ helpers

        private void UpdateButtons()
        {
            bool connected = _target != null && _activeConnection.IsConnected;
            bool inputs = connected && !_isBusy;
            ImportValidationReport plan = _plan;
            bool current = plan != null && PlanIsCurrent();

            btnRefresh.Enabled = !_isBusy;
            cboDatabase.Enabled = cboTable.Enabled = inputs;
            btnBrowse.Enabled = inputs;
            cboChoice.Enabled = inputs && _file != null && _format != ImportFileFormat.Csv && cboChoice.Items.Count > 0;
            flpReading.Enabled = flpCulture.Enabled = inputs;
            flpCsv.Enabled = inputs && _format == ImportFileFormat.Csv;
            tlpOptions.Enabled = inputs;
            dgvMapping.Enabled = btnAutoMap.Enabled = btnClearMapping.Enabled = inputs && _table != null;
            _gate.Apply(btnValidate, AppPermission.ImportData, inputs && _table != null && _file != null);

            bool needsTyping = current && plan.RequiresTypedConfirmation;
            txtConfirm.Enabled = inputs && needsTyping;
            lblConfirm.Enabled = needsTyping;
            chkBackup.Enabled = inputs && current && plan.BackupAvailable && !plan.BackupRequired;
            bool ready = inputs && current && plan.CanImport && ConfirmationComplete(plan);
            _gate.Apply(btnImport, AppPermission.ImportData, ready);

            bool replace = SelectedMode() == ImportMode.ReplaceData;
            btnImport.Text = replace ? "&Replace Data" : "&Import";
            if (_importIsDanger != replace)
            {
                _importIsDanger = replace;
                ApplyImportColors(btnImport, EventArgs.Empty);
            }

            btnCancel.Enabled = _isBusy && _operation != null && !_operation.IsCancellationRequested;
            btnExport.Enabled = !_isBusy && (_lastResult != null || plan != null);
            btnHistoryRefresh.Enabled = connected;
        }

        /// <summary>Red when the import replaces all data, blue otherwise (runs after the theme's own handler).</summary>
        private void ApplyImportColors(object sender, EventArgs e)
        {
            Color color = _importIsDanger
                ? (btnImport.Enabled ? AppTheme.Danger : Color.FromArgb(252, 165, 165))
                : (btnImport.Enabled ? AppTheme.Accent : AppTheme.AccentDisabled);
            btnImport.BackColor = btnImport.FlatAppearance.BorderColor = color;
            btnImport.FlatAppearance.MouseOverBackColor = btnImport.FlatAppearance.MouseDownBackColor = !btnImport.Enabled ? color
                : _importIsDanger ? Color.FromArgb(185, 28, 28) : AppTheme.AccentHover;
        }

        private ImportDatabaseItem SelectedDatabase()
        {
            return cboDatabase.SelectedItem as ImportDatabaseItem;
        }

        private ImportMode SelectedMode()
        {
            return Selected<ImportMode>(cboMode);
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

        private static string FormatName(ImportFileFormat format)
        {
            switch (format)
            {
                case ImportFileFormat.Excel: return "Excel workbook";
                case ImportFileFormat.Csv: return "CSV";
                case ImportFileFormat.Json: return "JSON";
                case ImportFileFormat.Xml: return "XML";
                default: return "SQL INSERT script (parsed, never executed)";
            }
        }

        private static string DelimiterName(char? delimiter)
        {
            switch (delimiter)
            {
                case ',': return "comma";
                case ';': return "semicolon";
                case '\t': return "tab";
                case '|': return "pipe";
                default: return delimiter.HasValue ? "'" + delimiter.Value + "'" : "comma";
            }
        }

        private static object Number(long? value)
        {
            return value.HasValue ? value.Value.ToString("N0", CultureInfo.CurrentCulture) : string.Empty;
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

        /// <summary>The mode as the options list shows it; the history stores the enum name.</summary>
        private static string DescribeMode(string mode)
        {
            ImportMode parsed;
            if (!Enum.TryParse(mode, out parsed))
            {
                return mode;
            }

            string text = DataImportService.Describe(parsed);
            return char.ToUpper(text[0], CultureInfo.CurrentCulture) + text.Substring(1);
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
            pbImport.Visible = visible;
            if (visible)
            {
                pbImport.Value = 0;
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

        private sealed class OperationScope : IDisposable
        {
            private DataImportForm _owner;

            public OperationScope(DataImportForm owner)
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
