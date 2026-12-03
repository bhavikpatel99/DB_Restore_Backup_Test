namespace DatabaseBackupRestoreTool.UI.Forms
{
    partial class ExecutionReportForm
    {
        /// <summary>Required designer variable.</summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>Clean up any resources being used.</summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.tlpRoot = new System.Windows.Forms.TableLayoutPanel();
            this.cardBanner = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpBanner = new System.Windows.Forms.TableLayoutPanel();
            this.badgeStatus = new DatabaseBackupRestoreTool.UI.Controls.StatusBadge();
            this.pnlBannerText = new System.Windows.Forms.Panel();
            this.lblBannerDetail = new System.Windows.Forms.Label();
            this.lblBannerTitle = new System.Windows.Forms.Label();
            this.flpBannerActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnPrevious = new System.Windows.Forms.Button();
            this.btnRefresh = new System.Windows.Forms.Button();
            this.tlpMain = new System.Windows.Forms.TableLayoutPanel();
            this.cardHistory = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpHistory = new System.Windows.Forms.TableLayoutPanel();
            this.lblHistoryTitle = new System.Windows.Forms.Label();
            this.tlpFilters = new System.Windows.Forms.TableLayoutPanel();
            this.lblKind = new System.Windows.Forms.Label();
            this.flpKind = new System.Windows.Forms.FlowLayoutPanel();
            this.rbExecutions = new System.Windows.Forms.RadioButton();
            this.rbTestRuns = new System.Windows.Forms.RadioButton();
            this.lblServer = new System.Windows.Forms.Label();
            this.cboServer = new System.Windows.Forms.ComboBox();
            this.lblDatabase = new System.Windows.Forms.Label();
            this.cboDatabase = new System.Windows.Forms.ComboBox();
            this.lblStatus = new System.Windows.Forms.Label();
            this.cboStatus = new System.Windows.Forms.ComboBox();
            this.lblText = new System.Windows.Forms.Label();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.lblFrom = new System.Windows.Forms.Label();
            this.dtpFrom = new System.Windows.Forms.DateTimePicker();
            this.lblTo = new System.Windows.Forms.Label();
            this.dtpTo = new System.Windows.Forms.DateTimePicker();
            this.flpSearch = new System.Windows.Forms.FlowLayoutPanel();
            this.btnSearch = new System.Windows.Forms.Button();
            this.btnClear = new System.Windows.Forms.Button();
            this.lblCount = new System.Windows.Forms.Label();
            this.dgvHistory = new System.Windows.Forms.DataGridView();
            this.colStarted = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colTarget = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colRunStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colCounts = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colCommit = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.lblHistoryNote = new System.Windows.Forms.Label();
            this.cardReport = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpReport = new System.Windows.Forms.TableLayoutPanel();
            this.pnlReportHeader = new System.Windows.Forms.Panel();
            this.lblReportInfo = new System.Windows.Forms.Label();
            this.lblReportTitle = new System.Windows.Forms.Label();
            this.chkOpenAfterExport = new System.Windows.Forms.CheckBox();
            this.lblReportSummary = new System.Windows.Forms.Label();
            this.tabReport = new System.Windows.Forms.TabControl();
            this.tabSummary = new System.Windows.Forms.TabPage();
            this.rtbSummary = new System.Windows.Forms.RichTextBox();
            this.tabItems = new System.Windows.Forms.TabPage();
            this.splitItems = new System.Windows.Forms.SplitContainer();
            this.dgvItems = new System.Windows.Forms.DataGridView();
            this.rtbItemDetail = new System.Windows.Forms.RichTextBox();
            this.tabLog = new System.Windows.Forms.TabPage();
            this.flpLogFilter = new System.Windows.Forms.FlowLayoutPanel();
            this.lblLogLevel = new System.Windows.Forms.Label();
            this.cboLogLevel = new System.Windows.Forms.ComboBox();
            this.lblLogCount = new System.Windows.Forms.Label();
            this.rtbLog = new System.Windows.Forms.RichTextBox();
            this.flpExport = new System.Windows.Forms.FlowLayoutPanel();
            this.btnViewReport = new System.Windows.Forms.Button();
            this.btnExportPdf = new System.Windows.Forms.Button();
            this.btnExportExcel = new System.Windows.Forms.Button();
            this.btnExportCsv = new System.Windows.Forms.Button();
            this.btnExportLogs = new System.Windows.Forms.Button();
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.tlpRoot.SuspendLayout();
            this.cardBanner.SuspendLayout();
            this.tlpBanner.SuspendLayout();
            this.pnlBannerText.SuspendLayout();
            this.flpBannerActions.SuspendLayout();
            this.tlpMain.SuspendLayout();
            this.cardHistory.SuspendLayout();
            this.tlpHistory.SuspendLayout();
            this.tlpFilters.SuspendLayout();
            this.flpKind.SuspendLayout();
            this.flpSearch.SuspendLayout();
            this.cardReport.SuspendLayout();
            this.tlpReport.SuspendLayout();
            this.pnlReportHeader.SuspendLayout();
            this.tabReport.SuspendLayout();
            this.tabSummary.SuspendLayout();
            this.tabItems.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitItems)).BeginInit();
            this.splitItems.Panel1.SuspendLayout();
            this.splitItems.Panel2.SuspendLayout();
            this.splitItems.SuspendLayout();
            this.tabLog.SuspendLayout();
            this.flpLogFilter.SuspendLayout();
            this.flpExport.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvHistory)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvItems)).BeginInit();
            this.SuspendLayout();
            //
            // tlpRoot
            //
            this.tlpRoot.ColumnCount = 1;
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRoot.Controls.Add(this.cardBanner, 0, 0);
            this.tlpRoot.Controls.Add(this.tlpMain, 0, 1);
            this.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpRoot.Margin = new System.Windows.Forms.Padding(0);
            this.tlpRoot.Name = "tlpRoot";
            this.tlpRoot.RowCount = 2;
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 78F));
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRoot.Size = new System.Drawing.Size(1108, 760);
            this.tlpRoot.TabIndex = 0;
            this.tlpRoot.Padding = new System.Windows.Forms.Padding(24, 16, 24, 20);
            //
            // cardBanner
            //
            this.cardBanner.Controls.Add(this.tlpBanner);
            this.cardBanner.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardBanner.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this.cardBanner.Name = "cardBanner";
            this.cardBanner.Padding = new System.Windows.Forms.Padding(16, 8, 12, 8);
            this.cardBanner.Size = new System.Drawing.Size(1060, 66);
            this.cardBanner.TabIndex = 0;
            //
            // tlpBanner
            //
            this.tlpBanner.BackColor = System.Drawing.Color.White;
            this.tlpBanner.ColumnCount = 3;
            this.tlpBanner.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpBanner.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpBanner.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpBanner.Controls.Add(this.badgeStatus, 0, 0);
            this.tlpBanner.Controls.Add(this.pnlBannerText, 1, 0);
            this.tlpBanner.Controls.Add(this.flpBannerActions, 2, 0);
            this.tlpBanner.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpBanner.Margin = new System.Windows.Forms.Padding(0);
            this.tlpBanner.Name = "tlpBanner";
            this.tlpBanner.RowCount = 1;
            this.tlpBanner.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpBanner.Size = new System.Drawing.Size(1032, 50);
            this.tlpBanner.TabIndex = 0;
            //
            // badgeStatus
            //
            this.badgeStatus.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.badgeStatus.Margin = new System.Windows.Forms.Padding(0, 3, 12, 3);
            this.badgeStatus.Name = "badgeStatus";
            this.badgeStatus.TabIndex = 0;
            this.badgeStatus.Text = "No report";
            //
            // pnlBannerText
            //
            this.pnlBannerText.Controls.Add(this.lblBannerDetail);
            this.pnlBannerText.Controls.Add(this.lblBannerTitle);
            this.pnlBannerText.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlBannerText.Margin = new System.Windows.Forms.Padding(0);
            this.pnlBannerText.Name = "pnlBannerText";
            this.pnlBannerText.Size = new System.Drawing.Size(640, 50);
            this.pnlBannerText.TabIndex = 1;
            //
            // lblBannerDetail
            //
            this.lblBannerDetail.AutoEllipsis = true;
            this.lblBannerDetail.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblBannerDetail.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblBannerDetail.Name = "lblBannerDetail";
            this.lblBannerDetail.Size = new System.Drawing.Size(400, 28);
            this.lblBannerDetail.TabIndex = 1;
            this.lblBannerDetail.UseMnemonic = false;
            //
            // lblBannerTitle
            //
            this.lblBannerTitle.AutoEllipsis = true;
            this.lblBannerTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblBannerTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.lblBannerTitle.Name = "lblBannerTitle";
            this.lblBannerTitle.Size = new System.Drawing.Size(640, 22);
            this.lblBannerTitle.TabIndex = 0;
            this.lblBannerTitle.Text = "Execution History";
            this.lblBannerTitle.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            this.lblBannerTitle.UseMnemonic = false;
            //
            // flpBannerActions
            //
            this.flpBannerActions.Controls.Add(this.btnPrevious);
            this.flpBannerActions.Controls.Add(this.btnRefresh);
            this.flpBannerActions.Dock = System.Windows.Forms.DockStyle.None;
            this.flpBannerActions.Margin = new System.Windows.Forms.Padding(0);
            this.flpBannerActions.Name = "flpBannerActions";
            this.flpBannerActions.Size = new System.Drawing.Size(320, 36);
            this.flpBannerActions.TabIndex = 2;
            this.flpBannerActions.AutoSize = true;
            this.flpBannerActions.WrapContents = false;
            this.flpBannerActions.Anchor = System.Windows.Forms.AnchorStyles.Right;
            //
            // btnPrevious
            //
            this.btnPrevious.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnPrevious.Name = "btnPrevious";
            this.btnPrevious.Size = new System.Drawing.Size(186, 34);
            this.btnPrevious.TabIndex = 0;
            this.btnPrevious.Text = "View &Previous Executions";
            this.btnPrevious.Click += new System.EventHandler(this.BtnPrevious_Click);
            //
            // btnRefresh
            //
            this.btnRefresh.Margin = new System.Windows.Forms.Padding(0);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(100, 34);
            this.btnRefresh.TabIndex = 1;
            this.btnRefresh.Text = "&Refresh";
            this.btnRefresh.Click += new System.EventHandler(this.BtnRefresh_Click);
            //
            // tlpMain
            //
            this.tlpMain.ColumnCount = 2;
            this.tlpMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 44F));
            this.tlpMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 56F));
            this.tlpMain.Controls.Add(this.cardHistory, 0, 0);
            this.tlpMain.Controls.Add(this.cardReport, 1, 0);
            this.tlpMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpMain.Margin = new System.Windows.Forms.Padding(0);
            this.tlpMain.Name = "tlpMain";
            this.tlpMain.RowCount = 1;
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpMain.Size = new System.Drawing.Size(1060, 646);
            this.tlpMain.TabIndex = 1;
            //
            // cardHistory
            //
            this.cardHistory.Controls.Add(this.tlpHistory);
            this.cardHistory.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardHistory.Margin = new System.Windows.Forms.Padding(0, 0, 12, 0);
            this.cardHistory.Name = "cardHistory";
            this.cardHistory.Padding = new System.Windows.Forms.Padding(16, 10, 16, 10);
            this.cardHistory.Size = new System.Drawing.Size(422, 646);
            this.cardHistory.TabIndex = 0;
            //
            // tlpHistory
            //
            this.tlpHistory.BackColor = System.Drawing.Color.White;
            this.tlpHistory.ColumnCount = 1;
            this.tlpHistory.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpHistory.Controls.Add(this.lblHistoryTitle, 0, 0);
            this.tlpHistory.Controls.Add(this.tlpFilters, 0, 1);
            this.tlpHistory.Controls.Add(this.flpSearch, 0, 2);
            this.tlpHistory.Controls.Add(this.dgvHistory, 0, 3);
            this.tlpHistory.Controls.Add(this.lblHistoryNote, 0, 4);
            this.tlpHistory.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpHistory.Margin = new System.Windows.Forms.Padding(0);
            this.tlpHistory.Name = "tlpHistory";
            this.tlpHistory.RowCount = 5;
            this.tlpHistory.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.tlpHistory.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 134F));
            this.tlpHistory.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 40F));
            this.tlpHistory.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpHistory.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.tlpHistory.Size = new System.Drawing.Size(390, 626);
            this.tlpHistory.TabIndex = 0;
            //
            // lblHistoryTitle
            //
            this.lblHistoryTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblHistoryTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblHistoryTitle.Name = "lblHistoryTitle";
            this.lblHistoryTitle.Size = new System.Drawing.Size(390, 34);
            this.lblHistoryTitle.TabIndex = 0;
            this.lblHistoryTitle.Text = "Previous executions";
            this.lblHistoryTitle.UseMnemonic = false;
            //
            // tlpFilters
            //
            this.tlpFilters.BackColor = System.Drawing.Color.White;
            this.tlpFilters.ColumnCount = 4;
            this.tlpFilters.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 58F));
            this.tlpFilters.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpFilters.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 62F));
            this.tlpFilters.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpFilters.Controls.Add(this.lblKind, 0, 0);
            this.tlpFilters.Controls.Add(this.flpKind, 1, 0);
            this.tlpFilters.SetColumnSpan(this.flpKind, 3);
            this.tlpFilters.Controls.Add(this.lblServer, 0, 1);
            this.tlpFilters.Controls.Add(this.cboServer, 1, 1);
            this.tlpFilters.Controls.Add(this.lblDatabase, 2, 1);
            this.tlpFilters.Controls.Add(this.cboDatabase, 3, 1);
            this.tlpFilters.Controls.Add(this.lblStatus, 0, 2);
            this.tlpFilters.Controls.Add(this.cboStatus, 1, 2);
            this.tlpFilters.Controls.Add(this.lblText, 2, 2);
            this.tlpFilters.Controls.Add(this.txtSearch, 3, 2);
            this.tlpFilters.Controls.Add(this.lblFrom, 0, 3);
            this.tlpFilters.Controls.Add(this.dtpFrom, 1, 3);
            this.tlpFilters.Controls.Add(this.lblTo, 2, 3);
            this.tlpFilters.Controls.Add(this.dtpTo, 3, 3);
            this.tlpFilters.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpFilters.Margin = new System.Windows.Forms.Padding(0);
            this.tlpFilters.Name = "tlpFilters";
            this.tlpFilters.RowCount = 4;
            this.tlpFilters.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpFilters.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.tlpFilters.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.tlpFilters.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.tlpFilters.Size = new System.Drawing.Size(390, 134);
            this.tlpFilters.TabIndex = 1;
            //
            // lblKind
            //
            this.lblKind.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblKind.AutoSize = true;
            this.lblKind.Name = "lblKind";
            this.lblKind.TabIndex = 0;
            this.lblKind.Text = "Show";
            //
            // flpKind
            //
            this.flpKind.Controls.Add(this.rbExecutions);
            this.flpKind.Controls.Add(this.rbTestRuns);
            this.flpKind.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpKind.Margin = new System.Windows.Forms.Padding(0);
            this.flpKind.Name = "flpKind";
            this.flpKind.Size = new System.Drawing.Size(330, 30);
            this.flpKind.TabIndex = 1;
            this.flpKind.WrapContents = false;
            //
            // rbExecutions
            //
            this.rbExecutions.AutoSize = true;
            this.rbExecutions.Checked = true;
            this.rbExecutions.Margin = new System.Windows.Forms.Padding(0, 5, 14, 0);
            this.rbExecutions.Name = "rbExecutions";
            this.rbExecutions.TabIndex = 0;
            this.rbExecutions.TabStop = true;
            this.rbExecutions.Text = "Script &executions";
            this.rbExecutions.UseVisualStyleBackColor = true;
            this.rbExecutions.CheckedChanged += new System.EventHandler(this.Kind_CheckedChanged);
            //
            // rbTestRuns
            //
            this.rbTestRuns.AutoSize = true;
            this.rbTestRuns.Margin = new System.Windows.Forms.Padding(0, 5, 0, 0);
            this.rbTestRuns.Name = "rbTestRuns";
            this.rbTestRuns.TabIndex = 1;
            this.rbTestRuns.Text = "&Test runs";
            this.rbTestRuns.UseVisualStyleBackColor = true;
            this.rbTestRuns.CheckedChanged += new System.EventHandler(this.Kind_CheckedChanged);
            //
            // lblServer
            //
            this.lblServer.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblServer.AutoSize = true;
            this.lblServer.Name = "lblServer";
            this.lblServer.TabIndex = 2;
            this.lblServer.Text = "Server";
            //
            // cboServer
            //
            this.cboServer.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.cboServer.Margin = new System.Windows.Forms.Padding(3, 3, 8, 3);
            this.cboServer.Name = "cboServer";
            this.cboServer.Size = new System.Drawing.Size(120, 23);
            this.cboServer.TabIndex = 3;
            //
            // lblDatabase
            //
            this.lblDatabase.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblDatabase.AutoSize = true;
            this.lblDatabase.Name = "lblDatabase";
            this.lblDatabase.TabIndex = 4;
            this.lblDatabase.Text = "Database";
            //
            // cboDatabase
            //
            this.cboDatabase.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.cboDatabase.Name = "cboDatabase";
            this.cboDatabase.Size = new System.Drawing.Size(120, 23);
            this.cboDatabase.TabIndex = 5;
            //
            // lblStatus
            //
            this.lblStatus.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblStatus.AutoSize = true;
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.TabIndex = 6;
            this.lblStatus.Text = "Status";
            //
            // cboStatus
            //
            this.cboStatus.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.cboStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboStatus.Margin = new System.Windows.Forms.Padding(3, 3, 8, 3);
            this.cboStatus.Name = "cboStatus";
            this.cboStatus.Size = new System.Drawing.Size(120, 23);
            this.cboStatus.TabIndex = 7;
            //
            // lblText
            //
            this.lblText.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblText.AutoSize = true;
            this.lblText.Name = "lblText";
            this.lblText.TabIndex = 8;
            this.lblText.Text = "Contains";
            //
            // txtSearch
            //
            this.txtSearch.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.txtSearch.MaxLength = 200;
            this.txtSearch.Name = "txtSearch";
            this.txtSearch.Size = new System.Drawing.Size(120, 23);
            this.txtSearch.TabIndex = 9;
            this.txtSearch.KeyDown += new System.Windows.Forms.KeyEventHandler(this.Filter_KeyDown);
            //
            // lblFrom
            //
            this.lblFrom.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblFrom.AutoSize = true;
            this.lblFrom.Name = "lblFrom";
            this.lblFrom.TabIndex = 10;
            this.lblFrom.Text = "From";
            //
            // dtpFrom
            //
            this.dtpFrom.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.dtpFrom.Checked = false;
            this.dtpFrom.CustomFormat = "yyyy-MM-dd";
            this.dtpFrom.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpFrom.Margin = new System.Windows.Forms.Padding(3, 3, 8, 3);
            this.dtpFrom.Name = "dtpFrom";
            this.dtpFrom.ShowCheckBox = true;
            this.dtpFrom.Size = new System.Drawing.Size(120, 23);
            this.dtpFrom.TabIndex = 11;
            //
            // lblTo
            //
            this.lblTo.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblTo.AutoSize = true;
            this.lblTo.Name = "lblTo";
            this.lblTo.TabIndex = 12;
            this.lblTo.Text = "To";
            //
            // dtpTo
            //
            this.dtpTo.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.dtpTo.Checked = false;
            this.dtpTo.CustomFormat = "yyyy-MM-dd";
            this.dtpTo.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpTo.Name = "dtpTo";
            this.dtpTo.ShowCheckBox = true;
            this.dtpTo.Size = new System.Drawing.Size(120, 23);
            this.dtpTo.TabIndex = 13;
            //
            // flpSearch
            //
            this.flpSearch.Controls.Add(this.btnSearch);
            this.flpSearch.Controls.Add(this.btnClear);
            this.flpSearch.Controls.Add(this.lblCount);
            this.flpSearch.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpSearch.Margin = new System.Windows.Forms.Padding(0, 2, 0, 0);
            this.flpSearch.Name = "flpSearch";
            this.flpSearch.Size = new System.Drawing.Size(390, 40);
            this.flpSearch.TabIndex = 2;
            this.flpSearch.WrapContents = false;
            //
            // btnSearch
            //
            this.btnSearch.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnSearch.Name = "btnSearch";
            this.btnSearch.Size = new System.Drawing.Size(90, 30);
            this.btnSearch.TabIndex = 0;
            this.btnSearch.Text = "&Search";
            this.btnSearch.Click += new System.EventHandler(this.BtnSearch_Click);
            //
            // btnClear
            //
            this.btnClear.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnClear.Name = "btnClear";
            this.btnClear.Size = new System.Drawing.Size(76, 30);
            this.btnClear.TabIndex = 1;
            this.btnClear.Text = "C&lear";
            this.btnClear.Click += new System.EventHandler(this.BtnClear_Click);
            //
            // lblCount
            //
            this.lblCount.AutoSize = true;
            this.lblCount.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblCount.Margin = new System.Windows.Forms.Padding(4, 8, 0, 0);
            this.lblCount.Name = "lblCount";
            this.lblCount.TabIndex = 2;
            this.lblCount.UseMnemonic = false;
            //
            // dgvHistory
            //
            this.dgvHistory.AllowUserToAddRows = false;
            this.dgvHistory.AllowUserToDeleteRows = false;
            this.dgvHistory.AllowUserToResizeRows = false;
            this.dgvHistory.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvHistory.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colStarted,
            this.colTarget,
            this.colRunStatus,
            this.colCounts,
            this.colCommit});
            this.dgvHistory.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvHistory.Margin = new System.Windows.Forms.Padding(0);
            this.dgvHistory.MultiSelect = false;
            this.dgvHistory.Name = "dgvHistory";
            this.dgvHistory.RowHeadersVisible = false;
            this.dgvHistory.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvHistory.Size = new System.Drawing.Size(390, 384);
            this.dgvHistory.TabIndex = 3;
            this.dgvHistory.ReadOnly = true;
            this.dgvHistory.SelectionChanged += new System.EventHandler(this.DgvHistory_SelectionChanged);
            this.dgvHistory.CellDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.DgvHistory_CellDoubleClick);
            this.dgvHistory.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.DgvHistory_CellFormatting);
            this.dgvHistory.KeyDown += new System.Windows.Forms.KeyEventHandler(this.DgvHistory_KeyDown);
            //
            // colStarted
            //
            this.colStarted.HeaderText = "Started";
            this.colStarted.Name = "colStarted";
            this.colStarted.ReadOnly = true;
            this.colStarted.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colStarted.Width = 116;
            //
            // colTarget
            //
            this.colTarget.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colTarget.FillWeight = 100F;
            this.colTarget.MinimumWidth = 60;
            this.colTarget.HeaderText = "Server / database";
            this.colTarget.Name = "colTarget";
            this.colTarget.ReadOnly = true;
            this.colTarget.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colRunStatus
            //
            this.colRunStatus.HeaderText = "Status";
            this.colRunStatus.Name = "colRunStatus";
            this.colRunStatus.ReadOnly = true;
            this.colRunStatus.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colRunStatus.Width = 104;
            //
            // colCounts
            //
            this.colCounts.HeaderText = "Passed";
            this.colCounts.Name = "colCounts";
            this.colCounts.ReadOnly = true;
            this.colCounts.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colCounts.Width = 48;
            //
            // colCommit
            //
            this.colCommit.HeaderText = "Commit";
            this.colCommit.Name = "colCommit";
            this.colCommit.ReadOnly = true;
            this.colCommit.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colCommit.Width = 60;
            //
            // lblHistoryNote
            //
            this.lblHistoryNote.AutoEllipsis = true;
            this.lblHistoryNote.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblHistoryNote.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblHistoryNote.Name = "lblHistoryNote";
            this.lblHistoryNote.Size = new System.Drawing.Size(400, 34);
            this.lblHistoryNote.TabIndex = 4;
            this.lblHistoryNote.UseMnemonic = false;
            this.lblHistoryNote.AutoEllipsis = false;
            //
            // cardReport
            //
            this.cardReport.Controls.Add(this.tlpReport);
            this.cardReport.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardReport.Margin = new System.Windows.Forms.Padding(0);
            this.cardReport.Name = "cardReport";
            this.cardReport.Padding = new System.Windows.Forms.Padding(16, 10, 16, 10);
            this.cardReport.Size = new System.Drawing.Size(638, 646);
            this.cardReport.TabIndex = 1;
            //
            // tlpReport
            //
            this.tlpReport.BackColor = System.Drawing.Color.White;
            this.tlpReport.ColumnCount = 1;
            this.tlpReport.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpReport.Controls.Add(this.pnlReportHeader, 0, 0);
            this.tlpReport.Controls.Add(this.lblReportSummary, 0, 1);
            this.tlpReport.Controls.Add(this.tabReport, 0, 2);
            this.tlpReport.Controls.Add(this.flpExport, 0, 3);
            this.tlpReport.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpReport.Margin = new System.Windows.Forms.Padding(0);
            this.tlpReport.Name = "tlpReport";
            this.tlpReport.RowCount = 4;
            this.tlpReport.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 54F));
            this.tlpReport.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 28F));
            this.tlpReport.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpReport.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpReport.Size = new System.Drawing.Size(606, 626);
            this.tlpReport.TabIndex = 0;
            //
            // pnlReportHeader
            //
            this.pnlReportHeader.Controls.Add(this.lblReportInfo);
            this.pnlReportHeader.Controls.Add(this.chkOpenAfterExport);
            this.pnlReportHeader.Controls.Add(this.lblReportTitle);
            this.pnlReportHeader.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlReportHeader.Margin = new System.Windows.Forms.Padding(0);
            this.pnlReportHeader.Name = "pnlReportHeader";
            this.pnlReportHeader.Size = new System.Drawing.Size(606, 54);
            this.pnlReportHeader.TabIndex = 0;
            //
            // lblReportTitle
            //
            this.lblReportTitle.AutoEllipsis = true;
            this.lblReportTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblReportTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblReportTitle.Name = "lblReportTitle";
            this.lblReportTitle.Size = new System.Drawing.Size(606, 28);
            this.lblReportTitle.TabIndex = 0;
            this.lblReportTitle.Text = "Report";
            this.lblReportTitle.UseMnemonic = false;
            //
            // chkOpenAfterExport
            //
            this.chkOpenAfterExport.AutoSize = true;
            this.chkOpenAfterExport.Dock = System.Windows.Forms.DockStyle.Right;
            this.chkOpenAfterExport.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.chkOpenAfterExport.Name = "chkOpenAfterExport";
            this.chkOpenAfterExport.Padding = new System.Windows.Forms.Padding(8, 0, 0, 0);
            this.chkOpenAfterExport.TabIndex = 2;
            this.chkOpenAfterExport.Text = "&Open after export";
            this.chkOpenAfterExport.UseVisualStyleBackColor = true;
            this.chkOpenAfterExport.CheckAlign = System.Drawing.ContentAlignment.TopLeft;
            this.chkOpenAfterExport.TextAlign = System.Drawing.ContentAlignment.TopLeft;
            //
            // lblReportInfo
            //
            this.lblReportInfo.AutoEllipsis = true;
            this.lblReportInfo.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblReportInfo.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblReportInfo.Name = "lblReportInfo";
            this.lblReportInfo.Size = new System.Drawing.Size(480, 26);
            this.lblReportInfo.TabIndex = 1;
            this.lblReportInfo.UseMnemonic = false;
            //
            // lblReportSummary
            //
            this.lblReportSummary.AutoEllipsis = true;
            this.lblReportSummary.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblReportSummary.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.lblReportSummary.Name = "lblReportSummary";
            this.lblReportSummary.Size = new System.Drawing.Size(606, 28);
            this.lblReportSummary.TabIndex = 1;
            this.lblReportSummary.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblReportSummary.UseMnemonic = false;
            //
            // tabReport
            //
            this.tabReport.Controls.Add(this.tabSummary);
            this.tabReport.Controls.Add(this.tabItems);
            this.tabReport.Controls.Add(this.tabLog);
            this.tabReport.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabReport.Name = "tabReport";
            this.tabReport.SelectedIndex = 0;
            this.tabReport.Size = new System.Drawing.Size(606, 498);
            this.tabReport.TabIndex = 2;
            //
            // tabSummary
            //
            this.tabSummary.Controls.Add(this.rtbSummary);
            this.tabSummary.Name = "tabSummary";
            this.tabSummary.Padding = new System.Windows.Forms.Padding(6);
            this.tabSummary.Size = new System.Drawing.Size(598, 470);
            this.tabSummary.TabIndex = 0;
            this.tabSummary.Text = "Summary";
            this.tabSummary.UseVisualStyleBackColor = true;
            //
            // rtbSummary
            //
            this.rtbSummary.BackColor = System.Drawing.Color.White;
            this.rtbSummary.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.rtbSummary.DetectUrls = false;
            this.rtbSummary.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rtbSummary.Name = "rtbSummary";
            this.rtbSummary.ReadOnly = true;
            this.rtbSummary.Size = new System.Drawing.Size(586, 458);
            this.rtbSummary.TabIndex = 0;
            this.rtbSummary.Text = "";
            //
            // tabItems
            //
            this.tabItems.Controls.Add(this.splitItems);
            this.tabItems.Name = "tabItems";
            this.tabItems.Padding = new System.Windows.Forms.Padding(6);
            this.tabItems.Size = new System.Drawing.Size(598, 470);
            this.tabItems.TabIndex = 1;
            this.tabItems.Text = "Scripts";
            this.tabItems.UseVisualStyleBackColor = true;
            //
            // splitItems
            //
            this.splitItems.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitItems.Name = "splitItems";
            this.splitItems.Orientation = System.Windows.Forms.Orientation.Horizontal;
            this.splitItems.Panel1.Controls.Add(this.dgvItems);
            this.splitItems.Panel2.Controls.Add(this.rtbItemDetail);
            this.splitItems.Size = new System.Drawing.Size(586, 458);
            this.splitItems.SplitterDistance = 320;
            this.splitItems.SplitterWidth = 6;
            this.splitItems.TabIndex = 0;
            //
            // dgvItems
            //
            this.dgvItems.AllowUserToAddRows = false;
            this.dgvItems.AllowUserToDeleteRows = false;
            this.dgvItems.AllowUserToResizeRows = false;
            this.dgvItems.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvItems.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvItems.Margin = new System.Windows.Forms.Padding(0);
            this.dgvItems.MultiSelect = false;
            this.dgvItems.Name = "dgvItems";
            this.dgvItems.ReadOnly = true;
            this.dgvItems.RowHeadersVisible = false;
            this.dgvItems.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvItems.Size = new System.Drawing.Size(586, 320);
            this.dgvItems.TabIndex = 0;
            this.dgvItems.SelectionChanged += new System.EventHandler(this.DgvItems_SelectionChanged);
            this.dgvItems.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.DgvItems_CellFormatting);
            //
            // rtbItemDetail
            //
            this.rtbItemDetail.BackColor = System.Drawing.Color.White;
            this.rtbItemDetail.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.rtbItemDetail.DetectUrls = false;
            this.rtbItemDetail.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rtbItemDetail.Font = new System.Drawing.Font("Consolas", 8.25F);
            this.rtbItemDetail.Name = "rtbItemDetail";
            this.rtbItemDetail.ReadOnly = true;
            this.rtbItemDetail.Size = new System.Drawing.Size(586, 132);
            this.rtbItemDetail.TabIndex = 0;
            this.rtbItemDetail.Text = "";
            //
            // tabLog
            //
            this.tabLog.Controls.Add(this.rtbLog);
            this.tabLog.Controls.Add(this.flpLogFilter);
            this.tabLog.Name = "tabLog";
            this.tabLog.Padding = new System.Windows.Forms.Padding(6);
            this.tabLog.Size = new System.Drawing.Size(598, 470);
            this.tabLog.TabIndex = 2;
            this.tabLog.Text = "Log";
            this.tabLog.UseVisualStyleBackColor = true;
            //
            // flpLogFilter
            //
            this.flpLogFilter.Controls.Add(this.lblLogLevel);
            this.flpLogFilter.Controls.Add(this.cboLogLevel);
            this.flpLogFilter.Controls.Add(this.lblLogCount);
            this.flpLogFilter.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpLogFilter.Margin = new System.Windows.Forms.Padding(0);
            this.flpLogFilter.Name = "flpLogFilter";
            this.flpLogFilter.Size = new System.Drawing.Size(586, 34);
            this.flpLogFilter.TabIndex = 0;
            this.flpLogFilter.WrapContents = false;
            //
            // lblLogLevel
            //
            this.lblLogLevel.AutoSize = true;
            this.lblLogLevel.Margin = new System.Windows.Forms.Padding(0, 8, 6, 0);
            this.lblLogLevel.Name = "lblLogLevel";
            this.lblLogLevel.TabIndex = 0;
            this.lblLogLevel.Text = "Show";
            //
            // cboLogLevel
            //
            this.cboLogLevel.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboLogLevel.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.cboLogLevel.Name = "cboLogLevel";
            this.cboLogLevel.Size = new System.Drawing.Size(170, 23);
            this.cboLogLevel.TabIndex = 1;
            this.cboLogLevel.SelectedIndexChanged += new System.EventHandler(this.CboLogLevel_SelectedIndexChanged);
            //
            // lblLogCount
            //
            this.lblLogCount.AutoSize = true;
            this.lblLogCount.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblLogCount.Margin = new System.Windows.Forms.Padding(0, 9, 0, 0);
            this.lblLogCount.Name = "lblLogCount";
            this.lblLogCount.TabIndex = 2;
            this.lblLogCount.UseMnemonic = false;
            //
            // rtbLog
            //
            this.rtbLog.BackColor = System.Drawing.Color.White;
            this.rtbLog.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.rtbLog.DetectUrls = false;
            this.rtbLog.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rtbLog.Font = new System.Drawing.Font("Consolas", 8.25F);
            this.rtbLog.Name = "rtbLog";
            this.rtbLog.ReadOnly = true;
            this.rtbLog.Size = new System.Drawing.Size(586, 424);
            this.rtbLog.TabIndex = 1;
            this.rtbLog.Text = "";
            this.rtbLog.WordWrap = false;
            //
            // flpExport
            //
            this.flpExport.Controls.Add(this.btnViewReport);
            this.flpExport.Controls.Add(this.btnExportPdf);
            this.flpExport.Controls.Add(this.btnExportExcel);
            this.flpExport.Controls.Add(this.btnExportCsv);
            this.flpExport.Controls.Add(this.btnExportLogs);
            this.flpExport.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpExport.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            this.flpExport.Name = "flpExport";
            this.flpExport.Size = new System.Drawing.Size(606, 46);
            this.flpExport.TabIndex = 3;
            this.flpExport.AutoSize = true;
            //
            // btnViewReport
            //
            this.btnViewReport.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnViewReport.Name = "btnViewReport";
            this.btnViewReport.Size = new System.Drawing.Size(96, 34);
            this.btnViewReport.TabIndex = 0;
            this.btnViewReport.Text = "&View Report";
            this.btnViewReport.Click += new System.EventHandler(this.BtnViewReport_Click);
            //
            // btnExportPdf
            //
            this.btnExportPdf.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnExportPdf.Name = "btnExportPdf";
            this.btnExportPdf.Size = new System.Drawing.Size(100, 34);
            this.btnExportPdf.TabIndex = 1;
            this.btnExportPdf.Text = "Export to P&DF";
            this.btnExportPdf.Click += new System.EventHandler(this.BtnExportPdf_Click);
            //
            // btnExportExcel
            //
            this.btnExportExcel.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnExportExcel.Name = "btnExportExcel";
            this.btnExportExcel.Size = new System.Drawing.Size(106, 34);
            this.btnExportExcel.TabIndex = 2;
            this.btnExportExcel.Text = "Export to E&xcel";
            this.btnExportExcel.Click += new System.EventHandler(this.BtnExportExcel_Click);
            //
            // btnExportCsv
            //
            this.btnExportCsv.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnExportCsv.Name = "btnExportCsv";
            this.btnExportCsv.Size = new System.Drawing.Size(98, 34);
            this.btnExportCsv.TabIndex = 3;
            this.btnExportCsv.Text = "Export to &CSV";
            this.btnExportCsv.Click += new System.EventHandler(this.BtnExportCsv_Click);
            //
            // btnExportLogs
            //
            this.btnExportLogs.Margin = new System.Windows.Forms.Padding(0);
            this.btnExportLogs.Name = "btnExportLogs";
            this.btnExportLogs.Size = new System.Drawing.Size(128, 34);
            this.btnExportLogs.TabIndex = 4;
            this.btnExportLogs.Text = "Export &Logs to TXT";
            this.btnExportLogs.Click += new System.EventHandler(this.BtnExportLogs_Click);
            //
            // ExecutionReportForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.ClientSize = new System.Drawing.Size(1108, 760);
            this.Controls.Add(this.tlpRoot);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "ExecutionReportForm";
            this.Text = "Execution History";
            ((System.ComponentModel.ISupportInitialize)(this.dgvHistory)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvItems)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvItems)).EndInit();
            this.flpExport.ResumeLayout(false);
            this.flpExport.PerformLayout();
            this.flpLogFilter.ResumeLayout(false);
            this.flpLogFilter.PerformLayout();
            this.tabLog.ResumeLayout(false);
            this.tabLog.PerformLayout();
            this.splitItems.Panel1.ResumeLayout(false);
            this.splitItems.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitItems)).EndInit();
            this.splitItems.ResumeLayout(false);
            this.splitItems.PerformLayout();
            this.tabItems.ResumeLayout(false);
            this.tabItems.PerformLayout();
            this.tabSummary.ResumeLayout(false);
            this.tabSummary.PerformLayout();
            this.tabReport.ResumeLayout(false);
            this.tabReport.PerformLayout();
            this.pnlReportHeader.ResumeLayout(false);
            this.pnlReportHeader.PerformLayout();
            this.tlpReport.ResumeLayout(false);
            this.tlpReport.PerformLayout();
            this.cardReport.ResumeLayout(false);
            this.cardReport.PerformLayout();
            this.flpSearch.ResumeLayout(false);
            this.flpSearch.PerformLayout();
            this.flpKind.ResumeLayout(false);
            this.flpKind.PerformLayout();
            this.tlpFilters.ResumeLayout(false);
            this.tlpFilters.PerformLayout();
            this.tlpHistory.ResumeLayout(false);
            this.tlpHistory.PerformLayout();
            this.cardHistory.ResumeLayout(false);
            this.cardHistory.PerformLayout();
            this.tlpMain.ResumeLayout(false);
            this.tlpMain.PerformLayout();
            this.flpBannerActions.ResumeLayout(false);
            this.flpBannerActions.PerformLayout();
            this.pnlBannerText.ResumeLayout(false);
            this.pnlBannerText.PerformLayout();
            this.tlpBanner.ResumeLayout(false);
            this.tlpBanner.PerformLayout();
            this.cardBanner.ResumeLayout(false);
            this.cardBanner.PerformLayout();
            this.tlpRoot.ResumeLayout(false);
            this.tlpRoot.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlpRoot;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardBanner;
        private System.Windows.Forms.TableLayoutPanel tlpBanner;
        private DatabaseBackupRestoreTool.UI.Controls.StatusBadge badgeStatus;
        private System.Windows.Forms.Panel pnlBannerText;
        private System.Windows.Forms.Label lblBannerDetail;
        private System.Windows.Forms.Label lblBannerTitle;
        private System.Windows.Forms.FlowLayoutPanel flpBannerActions;
        private System.Windows.Forms.Button btnPrevious;
        private System.Windows.Forms.Button btnRefresh;
        private System.Windows.Forms.TableLayoutPanel tlpMain;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardHistory;
        private System.Windows.Forms.TableLayoutPanel tlpHistory;
        private System.Windows.Forms.Label lblHistoryTitle;
        private System.Windows.Forms.TableLayoutPanel tlpFilters;
        private System.Windows.Forms.Label lblKind;
        private System.Windows.Forms.FlowLayoutPanel flpKind;
        private System.Windows.Forms.RadioButton rbExecutions;
        private System.Windows.Forms.RadioButton rbTestRuns;
        private System.Windows.Forms.Label lblServer;
        private System.Windows.Forms.ComboBox cboServer;
        private System.Windows.Forms.Label lblDatabase;
        private System.Windows.Forms.ComboBox cboDatabase;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.ComboBox cboStatus;
        private System.Windows.Forms.Label lblText;
        private System.Windows.Forms.TextBox txtSearch;
        private System.Windows.Forms.Label lblFrom;
        private System.Windows.Forms.DateTimePicker dtpFrom;
        private System.Windows.Forms.Label lblTo;
        private System.Windows.Forms.DateTimePicker dtpTo;
        private System.Windows.Forms.FlowLayoutPanel flpSearch;
        private System.Windows.Forms.Button btnSearch;
        private System.Windows.Forms.Button btnClear;
        private System.Windows.Forms.Label lblCount;
        private System.Windows.Forms.DataGridView dgvHistory;
        private System.Windows.Forms.DataGridViewTextBoxColumn colStarted;
        private System.Windows.Forms.DataGridViewTextBoxColumn colTarget;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRunStatus;
        private System.Windows.Forms.DataGridViewTextBoxColumn colCounts;
        private System.Windows.Forms.DataGridViewTextBoxColumn colCommit;
        private System.Windows.Forms.Label lblHistoryNote;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardReport;
        private System.Windows.Forms.TableLayoutPanel tlpReport;
        private System.Windows.Forms.Panel pnlReportHeader;
        private System.Windows.Forms.Label lblReportInfo;
        private System.Windows.Forms.Label lblReportTitle;
        private System.Windows.Forms.CheckBox chkOpenAfterExport;
        private System.Windows.Forms.Label lblReportSummary;
        private System.Windows.Forms.TabControl tabReport;
        private System.Windows.Forms.TabPage tabSummary;
        private System.Windows.Forms.RichTextBox rtbSummary;
        private System.Windows.Forms.TabPage tabItems;
        private System.Windows.Forms.SplitContainer splitItems;
        private System.Windows.Forms.DataGridView dgvItems;
        private System.Windows.Forms.RichTextBox rtbItemDetail;
        private System.Windows.Forms.TabPage tabLog;
        private System.Windows.Forms.FlowLayoutPanel flpLogFilter;
        private System.Windows.Forms.Label lblLogLevel;
        private System.Windows.Forms.ComboBox cboLogLevel;
        private System.Windows.Forms.Label lblLogCount;
        private System.Windows.Forms.RichTextBox rtbLog;
        private System.Windows.Forms.FlowLayoutPanel flpExport;
        private System.Windows.Forms.Button btnViewReport;
        private System.Windows.Forms.Button btnExportPdf;
        private System.Windows.Forms.Button btnExportExcel;
        private System.Windows.Forms.Button btnExportCsv;
        private System.Windows.Forms.Button btnExportLogs;
        private System.Windows.Forms.ToolTip toolTip;
    }
}
