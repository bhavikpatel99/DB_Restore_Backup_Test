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
using DatabaseBackupRestoreTool.UI.Controls;
using DatabaseBackupRestoreTool.UI.Infrastructure;
using DatabaseBackupRestoreTool.UI.Models;
using DatabaseBackupRestoreTool.UI.Navigation;
using DatabaseBackupRestoreTool.UI.Services;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Forms
{
    /// <summary>
    /// Execution History and Reports modules (Phase 9). The history list searches earlier script executions and test
    /// runs (application database, plus this session's runs that were not saved); the report pane shows the summary,
    /// the script or test results and the detailed log, and exports them to PDF, Excel, CSV and TXT.
    /// <list type="bullet">
    /// <item>Execution History: opens on the history list; a report is shown when one is chosen.</item>
    /// <item>Reports: opens on the latest execution or test run of this session (or the newest in the history).</item>
    /// </list>
    /// </summary>
    public partial class ExecutionReportForm : Form, IModulePage
    {
        private const int MaxShownLogLines = 20000;

        private readonly IReportService _reports;
        private readonly INavigationService _navigation;
        private readonly IDialogService _dialogs;
        private readonly IStatusService _status;
        private readonly IAppLogger _logger;

        private AppModule _module = AppModule.ExecutionHistory;
        private ExecutionReport _report;
        private IReadOnlyList<HistoryEntry> _entries = new HistoryEntry[0];
        private bool _filtersLoaded;
        private bool _followLatest = true;
        private bool _isBusy;

        /// <summary>The log is rendered when its tab is shown (it can be long; hidden controls also lose RTF colours on some runtimes).</summary>
        private bool _logPending;
        private bool _suppressEvents;
        private CancellationTokenSource _operation;

        private readonly RoleGate _gate;

        public ExecutionReportForm(IReportService reports, INavigationService navigation, IDialogService dialogs, IStatusService status, IAppLogger logger, IAuthorizationService authorization)
        {
            _reports = reports;
            _navigation = navigation;
            _dialogs = dialogs;
            _status = status;
            _logger = logger.ForContext<ExecutionReportForm>();

            _gate = new RoleGate(authorization, this, UpdateButtons);
            InitializeComponent();
            _gate.ToolTip = toolTip;
            Disposed += (sender, e) => _gate.Dispose();
            ApplyTheme();
            FillFixedLists();
            ShowNoReport();
            Disposed += (sender, e) => CancelOperation();
        }

        /// <summary>Selects the module this page serves (both modules use this form).</summary>
        public void ConfigureFor(AppModule module)
        {
            _module = module;
            Text = module == AppModule.Reports ? "Reports" : "Execution History";
            _followLatest = module == AppModule.Reports;
            ShowNoReport();
        }

        public AppModule Module => _module;

        // ------------------------------------------------------------------ IModulePage

        public void OnNavigatedTo()
        {
            if (_isBusy)
            {
                return;
            }

            LoadPage();
        }

        public bool CanNavigateAway()
        {
            return true;
        }

        // ------------------------------------------------------------------ setup

        private void ApplyTheme()
        {
            AutoScrollMinSize = new Size(UiScale.Px(1000), UiScale.Px(660));
            BackColor = tlpRoot.BackColor = tlpMain.BackColor = AppTheme.ContentBackground;
            lblHistoryTitle.Font = lblReportTitle.Font = AppTheme.HeadingFont;
            lblHistoryTitle.ForeColor = lblReportTitle.ForeColor = lblReportSummary.ForeColor = AppTheme.TextPrimary;
            lblBannerTitle.Font = AppTheme.SemiboldFont;
            lblBannerTitle.ForeColor = AppTheme.TextPrimary;
            lblBannerDetail.ForeColor = lblReportInfo.ForeColor = lblCount.ForeColor = lblLogCount.ForeColor = AppTheme.TextSecondary;
            lblHistoryNote.ForeColor = chkOpenAfterExport.ForeColor = AppTheme.TextMuted;
            foreach (Label caption in new[] { lblKind, lblServer, lblDatabase, lblStatus, lblText, lblFrom, lblTo, lblLogLevel })
            {
                caption.ForeColor = AppTheme.TextSecondary;
            }

            ThemeHelper.StylePrimaryButton(btnSearch);
            ThemeHelper.StylePrimaryButton(btnViewReport);
            foreach (Button button in new[] { btnPrevious, btnRefresh, btnClear, btnExportPdf, btnExportExcel, btnExportCsv, btnExportLogs })
            {
                ThemeHelper.StyleSecondaryButton(button);
            }

            foreach (DataGridView grid in new[] { dgvHistory, dgvItems })
            {
                ThemeHelper.StyleGrid(grid);
                grid.RowTemplate.Height = UiScale.Px(26);
            }

            colRunStatus.DefaultCellStyle.Font = AppTheme.SmallBoldFont;
            colCounts.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            colStarted.DefaultCellStyle.ForeColor = colCommit.DefaultCellStyle.ForeColor = AppTheme.TextSecondary;
            colCommit.DefaultCellStyle.Font = AppTheme.SmallFont;
            dgvItems.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            dgvItems.ScrollBars = ScrollBars.Both;
            rtbSummary.BackColor = rtbItemDetail.BackColor = rtbLog.BackColor = AppTheme.Surface;
            tabSummary.BackColor = tabItems.BackColor = tabLog.BackColor = AppTheme.Surface;
            cardHistory.BackColor = cardReport.BackColor = AppTheme.Surface;
            splitItems.BackColor = AppTheme.Border;
            splitItems.Panel1.BackColor = splitItems.Panel2.BackColor = AppTheme.Surface;
            tabReport.SelectedIndexChanged += TabReport_SelectedIndexChanged;

            toolTip.SetToolTip(btnPrevious, "Browse and search all earlier script executions and test runs");
            toolTip.SetToolTip(cboServer, "Server name exactly as recorded (leave empty for all servers)");
            toolTip.SetToolTip(cboDatabase, "Database name exactly as recorded (leave empty for all databases)");
            toolTip.SetToolTip(txtSearch, "Part of the repository, branch, commit SHA, user, session ID, message, or a script or test name");
            toolTip.SetToolTip(dtpFrom, "Tick to show only runs started on or after this day");
            toolTip.SetToolTip(dtpTo, "Tick to show only runs started on or before this day");
            toolTip.SetToolTip(btnViewReport, "Show the report of the execution selected in the list (or double-click it)");
            toolTip.SetToolTip(btnExportPdf, "Save the report as a PDF document (summary, results and log)");
            toolTip.SetToolTip(btnExportExcel, "Save the report as an Excel workbook: summary, results and log sheets");
            toolTip.SetToolTip(btnExportCsv, "Save the script or test results as CSV (one row each)");
            toolTip.SetToolTip(btnExportLogs, "Save the detailed log as a text file");
            toolTip.SetToolTip(chkOpenAfterExport, "Open the file with its default program after exporting");
        }

        private void FillFixedLists()
        {
            _suppressEvents = true;
            cboStatus.Items.Clear();
            cboStatus.Items.Add(new ComboItem<ExecutionOverallStatus?>("Any status", null));
            foreach (ExecutionOverallStatus status in new[]
                     {
                         ExecutionOverallStatus.Success, ExecutionOverallStatus.PartialSuccess, ExecutionOverallStatus.Failed, ExecutionOverallStatus.Cancelled,
                         ExecutionOverallStatus.NoScripts, ExecutionOverallStatus.Interrupted, ExecutionOverallStatus.Running
                     })
            {
                cboStatus.Items.Add(new ComboItem<ExecutionOverallStatus?>(ReportBuilder.StatusLabel(status), status));
            }

            cboStatus.SelectedIndex = 0;
            cboLogLevel.Items.Clear();
            cboLogLevel.Items.Add(new ComboItem<int>("All entries", 0));
            cboLogLevel.Items.Add(new ComboItem<int>("Warnings and errors", 1));
            cboLogLevel.Items.Add(new ComboItem<int>("Errors only", 2));
            cboLogLevel.SelectedIndex = 0;
            dtpFrom.Value = dtpTo.Value = DateTime.Today;
            dtpFrom.Checked = dtpTo.Checked = false;
            _suppressEvents = false;
        }

        // ------------------------------------------------------------------ loading

        private async void LoadPage()
        {
            try
            {
                using (BeginOperation(null))
                {
                    if (!_filtersLoaded)
                    {
                        OperationResult<HistoryFilterValues> values = await _reports.GetFilterValuesAsync(_operation.Token);
                        if (IsDisposed)
                        {
                            return;
                        }

                        if (values.Succeeded)
                        {
                            FillFilterLists(values.Value);
                            _filtersLoaded = true;
                        }
                    }
                }

                await SearchAsync(false);
                if (_module == AppModule.Reports && _followLatest)
                {
                    await ShowLatestAsync();
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Loading the history", ex);
            }
        }

        private void FillFilterLists(HistoryFilterValues values)
        {
            string server = cboServer.Text;
            string database = cboDatabase.Text;
            cboServer.Items.Clear();
            cboServer.Items.AddRange(values.Servers.Cast<object>().ToArray());
            cboDatabase.Items.Clear();
            cboDatabase.Items.AddRange(values.Databases.Cast<object>().ToArray());
            cboServer.Text = server;
            cboDatabase.Text = database;
        }

        private HistoryQuery BuildQuery()
        {
            var status = cboStatus.SelectedItem as ComboItem<ExecutionOverallStatus?>;
            return new HistoryQuery
            {
                Kind = rbTestRuns.Checked ? HistoryKind.TestRun : HistoryKind.Execution,
                ServerName = cboServer.Text,
                DatabaseName = cboDatabase.Text,
                Status = status == null ? null : status.Value,
                FromDate = dtpFrom.Checked ? dtpFrom.Value.Date : (DateTime?)null,
                ToDate = dtpTo.Checked ? dtpTo.Value.Date : (DateTime?)null,
                Text = txtSearch.Text,
                Top = _module == AppModule.Reports ? 50 : HistorySearchCriteria.DefaultTop
            };
        }

        private async System.Threading.Tasks.Task SearchAsync(bool announce)
        {
            HistoryQuery query = BuildQuery();
            OperationResult<HistorySearchResult> result;
            using (BeginOperation(announce ? "Searching the history..." : null))
            {
                result = await _reports.SearchAsync(query, _operation.Token);
            }

            if (IsDisposed)
            {
                return;
            }

            if (!result.Succeeded)
            {
                _entries = new HistoryEntry[0];
                FillHistory(null);
                lblHistoryNote.Text = result.Message;
                lblHistoryNote.ForeColor = AppTheme.Danger;
                lblCount.Text = string.Empty;
                if (announce)
                {
                    _status.SetStatus(result.Message, BadgeKind.Danger);
                }

                return;
            }

            HistorySearchResult found = result.Value;
            _entries = found.Entries;
            FillHistory(_report == null ? (Guid?)null : _report.Entry.Id);
            string noun = query.Kind == HistoryKind.Execution ? "execution session" : "test run";
            lblCount.Text = found.Entries.Count == 0 ? "No " + noun + "s found." : found.Entries.Count.ToString("N0", CultureInfo.CurrentCulture) + " " + noun + (found.Entries.Count == 1 ? string.Empty : "s")
                                                                                     + (found.Truncated ? " (newest shown; narrow the search for older ones)" : string.Empty);
            lblHistoryNote.ForeColor = found.HistoryAvailable ? AppTheme.TextMuted : AppTheme.Warning;
            lblHistoryNote.Text = found.Notice ?? (found.Entries.Any(e => e.NotSaved)
                ? "Runs marked \"not saved\" are from this session and are not in the application database."
                : "Double-click a row, or select it and click View Report.");
            if (announce)
            {
                _status.SetStatus(lblCount.Text);
            }
        }

        private void FillHistory(Guid? select)
        {
            _suppressEvents = true;
            try
            {
                dgvHistory.Rows.Clear();
                foreach (HistoryEntry entry in _entries)
                {
                    int index = dgvHistory.Rows.Add(
                        entry.StartedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.CurrentCulture),
                        entry.ServerName + " / " + entry.DatabaseName + (entry.IsProduction ? "  [PROD]" : string.Empty) + (entry.NotSaved ? "  (not saved)" : string.Empty),
                        StatusPresentation.ForExecution(entry.OverallStatus).Text,
                        entry.Passed.ToString(CultureInfo.CurrentCulture) + "/" + entry.Total.ToString(CultureInfo.CurrentCulture),
                        entry.ShortCommit);
                    DataGridViewRow row = dgvHistory.Rows[index];
                    row.Tag = entry;
                    row.Cells[colTarget.Index].ToolTipText = Describe(entry);
                    if (select.HasValue && entry.Id == select.Value)
                    {
                        row.Selected = true;
                        dgvHistory.CurrentCell = row.Cells[0];
                    }
                }

                if (!select.HasValue || dgvHistory.SelectedRows.Count == 0)
                {
                    dgvHistory.ClearSelection();
                    dgvHistory.CurrentCell = null;
                }
            }
            finally
            {
                _suppressEvents = false;
            }

            UpdateButtons();
        }

        private static string Describe(HistoryEntry entry)
        {
            var text = new StringBuilder();
            text.AppendLine(ReportBuilder.StatusLabel(entry.OverallStatus) + ": " + entry.Passed + " passed, " + entry.Failed + " failed, "
                            + (entry.Kind == HistoryKind.TestRun ? entry.Warnings + " warning(s), " : string.Empty) + entry.Skipped + " skipped of " + entry.Total);
            if (!string.IsNullOrEmpty(entry.RepositoryFullName))
            {
                text.AppendLine(entry.RepositoryFullName + (string.IsNullOrEmpty(entry.BranchName) ? string.Empty : " @ " + entry.BranchName) + " " + entry.ShortCommit);
            }

            if (entry.Kind == HistoryKind.Execution)
            {
                text.AppendLine("Backup: " + ReportBuilder.StateLabel(entry.BackupStatus) + "; restore: " + ReportBuilder.StateLabel(entry.RestoreStatus));
            }

            text.Append("By " + entry.ExecutedBy);
            return text.ToString();
        }

        private async System.Threading.Tasks.Task ShowLatestAsync()
        {
            OperationResult<ExecutionReport> result;
            using (BeginOperation(null))
            {
                result = await _reports.GetLatestAsync(null, _operation.Token);
            }

            if (IsDisposed)
            {
                return;
            }

            if (!result.Succeeded)
            {
                ShowNoReport(result.Message);
                return;
            }

            if (_report == null || _report.Entry.Id != result.Value.Entry.Id || _report.Entry.NotSaved != result.Value.Entry.NotSaved)
            {
                await ShowReportAsync(result.Value);
            }
        }

        private async void OpenSelected()
        {
            HistoryEntry entry = SelectedEntry();
            if (entry == null || _isBusy)
            {
                return;
            }

            try
            {
                OperationResult<ExecutionReport> result;
                using (BeginOperation("Reading the report..."))
                {
                    result = await _reports.GetReportAsync(entry.Kind, entry.Id, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    _status.SetStatus(result.Message, BadgeKind.Danger);
                    _dialogs.ShowWarning("View Report", result.Message);
                    return;
                }

                _followLatest = false;
                await ShowReportAsync(result.Value);
                _status.SetStatus("Showing the report of " + (entry.Kind == HistoryKind.Execution ? "execution session " : "test run ") + entry.Id.ToString("D") + ".");
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Reading the report", ex);
            }
        }

        // ------------------------------------------------------------------ report pane

        private void ShowNoReport(string message = null)
        {
            _report = null;
            badgeStatus.SetStatus(new StatusDisplay("No report", BadgeKind.Neutral));
            bool reports = _module == AppModule.Reports;
            lblBannerTitle.Text = reports ? "Reports" : "Execution History";
            lblBannerDetail.Text = message ?? (reports
                ? "The report of the latest script execution or test run appears here."
                : "Search earlier script executions and test runs, then open a report.");
            lblReportTitle.Text = "Report";
            lblReportInfo.Text = message ?? "Select an execution in the list and click View Report.";
            lblReportSummary.Text = string.Empty;
            rtbSummary.Clear();
            rtbSummary.Text = message ?? "No report selected.";
            dgvItems.Rows.Clear();
            dgvItems.Columns.Clear();
            rtbItemDetail.Clear();
            rtbLog.Clear();
            lblLogCount.Text = string.Empty;
            tabItems.Text = "Scripts";
            UpdateButtons();
        }

        private async System.Threading.Tasks.Task ShowReportAsync(ExecutionReport report)
        {
            _report = report;
            ReportDocument document = report.Document;
            HistoryEntry entry = report.Entry;
            StatusDisplay status = StatusPresentation.ForExecution(entry.OverallStatus);
            badgeStatus.SetStatus(status);
            string kind = entry.Kind == HistoryKind.Execution ? "Execution session" : "Test run";
            lblBannerTitle.Text = kind + " on " + entry.ServerName + " / " + entry.DatabaseName + (entry.IsProduction ? " (PRODUCTION)" : string.Empty);
            lblBannerDetail.Text = "Started " + entry.StartedUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)
                                   + (entry.Duration.HasValue ? ", took " + FormatHelper.FormatDuration(entry.Duration.Value) : string.Empty)
                                   + " by " + entry.ExecutedBy
                                   + (entry.NotSaved ? ". Not saved in the application database." : ".");
            lblReportTitle.Text = document.Title;
            lblReportInfo.Text = kind + " " + entry.Id.ToString("D") + (string.IsNullOrEmpty(entry.RepositoryFullName) ? string.Empty
                                     : "  ·  " + entry.RepositoryFullName + (string.IsNullOrEmpty(entry.BranchName) ? string.Empty : " @ " + entry.BranchName) + " " + entry.ShortCommit);
            lblReportSummary.Text = Summary(entry);
            lblReportSummary.ForeColor = status.Kind == BadgeKind.Neutral ? AppTheme.TextPrimary : AppTheme.GetSolidColor(status.Kind);

            try
            {
                rtbSummary.Rtf = SqlRtfRenderer.ReportSummary(document);
            }
            catch (ArgumentException)
            {
                rtbSummary.Text = Encoding.UTF8.GetString(ReportService.Render(document, ReportFormat.Text));
            }

            FillItems(document.PrimaryTable);
            ShowLog();
            UpdateButtons();
            await _reports.MarkViewedAsync(report);
        }

        private static string Summary(HistoryEntry entry)
        {
            string text = entry.Kind == HistoryKind.Execution
                ? string.Format(CultureInfo.CurrentCulture, "{0} script(s): {1} passed, {2} failed, {3} skipped", entry.Total, entry.Passed, entry.Failed, entry.Skipped)
                : string.Format(CultureInfo.CurrentCulture, "{0} test(s): {1} passed, {2} failed, {3} warning(s), {4} skipped", entry.Total, entry.Passed, entry.Failed, entry.Warnings, entry.Skipped);
            if (entry.Kind == HistoryKind.Execution)
            {
                text += "  ·  Backup: " + ReportBuilder.StateLabel(entry.BackupStatus) + "  ·  Restore: " + ReportBuilder.StateLabel(entry.RestoreStatus);
            }

            return text;
        }

        private void FillItems(ReportTableSection table)
        {
            dgvItems.SuspendLayout();
            try
            {
                dgvItems.Rows.Clear();
                dgvItems.Columns.Clear();
                rtbItemDetail.Clear();
                if (table == null)
                {
                    tabItems.Text = "Results";
                    return;
                }

                tabItems.Text = table.Title + " (" + table.Rows.Count.ToString(CultureInfo.CurrentCulture) + ")";
                for (int i = 0; i < table.Columns.Count; i++)
                {
                    ReportColumn column = table.Columns[i];
                    var gridColumn = new DataGridViewTextBoxColumn
                    {
                        HeaderText = column.Header,
                        Name = "colItem" + i.ToString(CultureInfo.InvariantCulture),
                        SortMode = DataGridViewColumnSortMode.NotSortable,
                        Width = UiScale.Px(ColumnWidth(column)),
                        ReadOnly = true
                    };
                    if (column.Kind == ReportColumnKind.Number || column.Kind == ReportColumnKind.Duration)
                    {
                        gridColumn.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    }

                    if (column.ShowsTone)
                    {
                        gridColumn.DefaultCellStyle.Font = AppTheme.SmallBoldFont;
                    }

                    dgvItems.Columns.Add(gridColumn);
                }

                var rows = new List<DataGridViewRow>(table.Rows.Count);
                foreach (ReportRow reportRow in table.Rows)
                {
                    var row = new DataGridViewRow();
                    row.CreateCells(dgvItems);
                    for (int i = 0; i < table.Columns.Count; i++)
                    {
                        object value = i < reportRow.Values.Length ? reportRow.Values[i] : null;
                        string text = ReportFormatting.Display(value, table.Columns[i].Kind, _report.Document.TimeZone);
                        row.Cells[i].Value = FirstLine(text);
                        if (text.Length > 0 && (text.IndexOf('\n') >= 0 || text.Length > 60))
                        {
                            row.Cells[i].ToolTipText = text.Length > 1000 ? text.Substring(0, 1000) + "..." : text;
                        }
                    }

                    row.Tag = reportRow;
                    rows.Add(row);
                }

                dgvItems.Rows.AddRange(rows.ToArray());
                dgvItems.ClearSelection();
                ShowItemDetail(null);
            }
            finally
            {
                dgvItems.ResumeLayout();
            }
        }

        private static int ColumnWidth(ReportColumn column)
        {
            switch (column.Kind)
            {
                case ReportColumnKind.DateTime: return 128;
                case ReportColumnKind.Duration: return 70;
                case ReportColumnKind.Number: return Math.Max(44, Math.Min(90, column.Header.Length * 8 + 12));
                default: return (int)Math.Max(70, Math.Min(320, column.Weight * 110));
            }
        }

        private void ShowItemDetail(ReportRow row)
        {
            ReportTableSection table = _report == null ? null : _report.Document.PrimaryTable;
            if (row == null || table == null)
            {
                rtbItemDetail.Text = table == null || table.Rows.Count == 0 ? string.Empty : "Select a row to see all its details here.";
                return;
            }

            var text = new StringBuilder();
            for (int i = 0; i < table.Columns.Count; i++)
            {
                object value = i < row.Values.Length ? row.Values[i] : null;
                string display = ReportFormatting.Display(value, table.Columns[i].Kind, _report.Document.TimeZone);
                if (display.Length == 0)
                {
                    continue;
                }

                string label = (table.Columns[i].Header + ":").PadRight(15);
                text.Append(label).AppendLine(display.Replace("\r\n", "\n").Replace("\n", Environment.NewLine + new string(' ', 15)));
            }

            rtbItemDetail.Text = text.ToString();
        }

        private void ShowLog()
        {
            ReportLogSection log = _report == null ? null : _report.Document.Log;
            if (log == null)
            {
                rtbLog.Clear();
                lblLogCount.Text = string.Empty;
                _logPending = false;
                return;
            }

            if (tabReport.SelectedTab != tabLog)
            {
                _logPending = true;
                return;
            }

            _logPending = false;

            var level = cboLogLevel.SelectedItem as ComboItem<int>;
            int minimum = level == null ? 0 : level.Value;
            List<ReportLogLine> shown = log.Lines.Where(l => minimum == 0
                                                            || (minimum == 1 && (l.Tone == ReportTone.Danger || l.Tone == ReportTone.Warning))
                                                            || (minimum == 2 && l.Tone == ReportTone.Danger)).ToList();
            lblLogCount.Text = shown.Count.ToString("N0", CultureInfo.CurrentCulture) + " of " + log.Lines.Count.ToString("N0", CultureInfo.CurrentCulture) + " entries"
                               + (shown.Count > MaxShownLogLines ? "; the last " + MaxShownLogLines.ToString("N0", CultureInfo.CurrentCulture) + " are shown (export for all)" : string.Empty)
                               + ". Times are " + ReportFormatting.ZoneLabel(_report.Document.TimeZone, _report.Document.GeneratedUtc) + ".";
            if (shown.Count > MaxShownLogLines)
            {
                shown = shown.Skip(shown.Count - MaxShownLogLines).ToList();
            }

            if (shown.Count == 0)
            {
                rtbLog.Text = log.Lines.Count == 0 ? "The log is empty." : "No entries at this level.";
                return;
            }

            try
            {
                rtbLog.Rtf = SqlRtfRenderer.ReportLog(shown, _report.Document.TimeZone);
            }
            catch (ArgumentException)
            {
                rtbLog.Text = SqlRtfRenderer.ReportLogText(shown, _report.Document.TimeZone);
            }
        }

        // ------------------------------------------------------------------ export

        private async void Export(ReportFormat format)
        {
            if (_report == null || _isBusy)
            {
                return;
            }

            string path = AskExportPath(format);
            if (path == null)
            {
                return;
            }

            try
            {
                OperationResult<string> result;
                using (BeginOperation("Exporting the report..."))
                {
                    result = await _reports.ExportAsync(_report, format, path, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    _status.SetStatus("Export failed.", BadgeKind.Danger);
                    _dialogs.ShowError("Export", result.Message);
                    return;
                }

                _status.SetStatus(result.Message, BadgeKind.Success);
                if (chkOpenAfterExport.Checked)
                {
                    OpenFile(result.Value);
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

        private string AskExportPath(ReportFormat format)
        {
            string suggested = _reports.DefaultExportPath(_report, format);
            using (var dialog = new SaveFileDialog
            {
                Title = format == ReportFormat.LogText ? "Export logs to TXT" : "Export report",
                Filter = FileFilter(format),
                FileName = Path.GetFileName(suggested),
                InitialDirectory = Directory.Exists(Path.GetDirectoryName(suggested)) ? Path.GetDirectoryName(suggested) : string.Empty,
                OverwritePrompt = true,
                AddExtension = true,
                DefaultExt = ReportFormatting.Extension(format).TrimStart('.')
            })
            {
                return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
            }
        }

        private static string FileFilter(ReportFormat format)
        {
            switch (format)
            {
                case ReportFormat.Pdf: return "PDF document (*.pdf)|*.pdf";
                case ReportFormat.Excel: return "Excel workbook (*.xlsx)|*.xlsx";
                case ReportFormat.Csv: return "CSV file (*.csv)|*.csv";
                default: return "Text file (*.txt)|*.txt";
            }
        }

        private void OpenFile(string path)
        {
            try
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Opening the exported report failed");
                _dialogs.ShowWarning("Export", "The report was saved, but no program could open it: " + ex.Message);
            }
        }

        // ------------------------------------------------------------------ events

        private async void BtnSearch_Click(object sender, EventArgs e)
        {
            if (_isBusy)
            {
                return;
            }

            try
            {
                await SearchAsync(true);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Searching the history", ex);
            }
        }

        private void BtnClear_Click(object sender, EventArgs e)
        {
            _suppressEvents = true;
            cboServer.Text = cboDatabase.Text = txtSearch.Text = string.Empty;
            cboStatus.SelectedIndex = 0;
            dtpFrom.Checked = dtpTo.Checked = false;
            _suppressEvents = false;
            BtnSearch_Click(sender, e);
        }

        private void BtnRefresh_Click(object sender, EventArgs e)
        {
            _filtersLoaded = false;
            if (_module == AppModule.Reports)
            {
                _followLatest = true;
            }

            LoadPage();
        }

        private void BtnPrevious_Click(object sender, EventArgs e)
        {
            if (_module == AppModule.Reports)
            {
                _navigation.NavigateTo(AppModule.ExecutionHistory);
                return;
            }

            BtnClear_Click(sender, e);
            dgvHistory.Focus();
        }

        private void BtnViewReport_Click(object sender, EventArgs e)
        {
            OpenSelected();
        }

        private void BtnExportPdf_Click(object sender, EventArgs e)
        {
            Export(ReportFormat.Pdf);
        }

        private void BtnExportExcel_Click(object sender, EventArgs e)
        {
            Export(ReportFormat.Excel);
        }

        private void BtnExportCsv_Click(object sender, EventArgs e)
        {
            Export(ReportFormat.Csv);
        }

        private void BtnExportLogs_Click(object sender, EventArgs e)
        {
            Export(ReportFormat.LogText);
        }

        private void Kind_CheckedChanged(object sender, EventArgs e)
        {
            var radio = sender as RadioButton;
            if (_suppressEvents || radio == null || !radio.Checked)
            {
                return;
            }

            lblHistoryTitle.Text = rbTestRuns.Checked ? "Previous test runs" : "Previous executions";
            BtnSearch_Click(sender, e);
        }

        private void Filter_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                BtnSearch_Click(sender, e);
            }
        }

        private void DgvHistory_SelectionChanged(object sender, EventArgs e)
        {
            if (!_suppressEvents)
            {
                UpdateButtons();
            }
        }

        private void DgvHistory_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                OpenSelected();
            }
        }

        private void DgvHistory_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                OpenSelected();
            }
        }

        private void DgvHistory_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != colRunStatus.Index)
            {
                return;
            }

            var entry = dgvHistory.Rows[e.RowIndex].Tag as HistoryEntry;
            if (entry != null)
            {
                e.CellStyle.ForeColor = ToneColor(ReportBuilder.StatusTone(entry.OverallStatus));
            }
        }

        private void DgvItems_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || _report == null || _report.Document.PrimaryTable == null || e.ColumnIndex >= _report.Document.PrimaryTable.Columns.Count)
            {
                return;
            }

            if (_report.Document.PrimaryTable.Columns[e.ColumnIndex].ShowsTone)
            {
                var row = dgvItems.Rows[e.RowIndex].Tag as ReportRow;
                if (row != null)
                {
                    e.CellStyle.ForeColor = ToneColor(row.Tone);
                }
            }
        }

        private void DgvItems_SelectionChanged(object sender, EventArgs e)
        {
            ShowItemDetail(dgvItems.SelectedRows.Count == 0 ? null : dgvItems.SelectedRows[0].Tag as ReportRow);
        }

        private void TabReport_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_logPending && tabReport.SelectedTab == tabLog)
            {
                ShowLog();
            }
        }

        private void CboLogLevel_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!_suppressEvents)
            {
                ShowLog();
            }
        }

        // ------------------------------------------------------------------ helpers

        private HistoryEntry SelectedEntry()
        {
            return dgvHistory.SelectedRows.Count == 0 ? null : dgvHistory.SelectedRows[0].Tag as HistoryEntry;
        }

        private static Color ToneColor(ReportTone tone)
        {
            switch (tone)
            {
                case ReportTone.Success: return AppTheme.Success;
                case ReportTone.Danger: return AppTheme.Danger;
                case ReportTone.Warning: return AppTheme.Warning;
                case ReportTone.Info: return AppTheme.Info;
                case ReportTone.Muted: return AppTheme.TextMuted;
                default: return AppTheme.TextPrimary;
            }
        }

        private static string FirstLine(string text)
        {
            int newLine = text.IndexOfAny(new[] { '\r', '\n' });
            return newLine < 0 ? text : text.Substring(0, newLine) + " ...";
        }

        private void UpdateButtons()
        {
            bool hasReport = _report != null;
            btnViewReport.Enabled = !_isBusy && SelectedEntry() != null;
            _gate.Apply(btnExportPdf, AppPermission.ExportReports, !_isBusy && hasReport);
            _gate.Apply(btnExportExcel, AppPermission.ExportReports, !_isBusy && hasReport);
            _gate.Apply(btnExportCsv, AppPermission.ExportReports, !_isBusy && hasReport);
            _gate.Apply(btnExportLogs, AppPermission.ExportReports, !_isBusy && hasReport);
            btnSearch.Enabled = btnClear.Enabled = btnRefresh.Enabled = !_isBusy;
            btnPrevious.Text = _module == AppModule.Reports ? "View &Previous Executions" : "Show &All Executions";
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
            private ExecutionReportForm _owner;

            public OperationScope(ExecutionReportForm owner)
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
