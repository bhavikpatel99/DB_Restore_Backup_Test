namespace DatabaseBackupRestoreTool.UI.Forms
{
    partial class DataExportForm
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
            this.badgeTarget = new DatabaseBackupRestoreTool.UI.Controls.StatusBadge();
            this.pnlBannerText = new System.Windows.Forms.Panel();
            this.lblBannerDetail = new System.Windows.Forms.Label();
            this.lblBannerTitle = new System.Windows.Forms.Label();
            this.flpBannerActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnRefresh = new System.Windows.Forms.Button();
            this.tlpMain = new System.Windows.Forms.TableLayoutPanel();
            this.tlpLeft = new System.Windows.Forms.TableLayoutPanel();
            this.cardSource = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpSource = new System.Windows.Forms.TableLayoutPanel();
            this.lblSourceTitle = new System.Windows.Forms.Label();
            this.lblDatabase = new System.Windows.Forms.Label();
            this.cboDatabase = new System.Windows.Forms.ComboBox();
            this.lblSchema = new System.Windows.Forms.Label();
            this.tlpFind = new System.Windows.Forms.TableLayoutPanel();
            this.cboSchema = new System.Windows.Forms.ComboBox();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.clbTables = new System.Windows.Forms.CheckedListBox();
            this.flpTableActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnSelectAll = new System.Windows.Forms.Button();
            this.btnSelectNone = new System.Windows.Forms.Button();
            this.lblTablesInfo = new System.Windows.Forms.Label();
            this.cardOptions = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpOptions = new System.Windows.Forms.TableLayoutPanel();
            this.lblOptionsTitle = new System.Windows.Forms.Label();
            this.lblFormat = new System.Windows.Forms.Label();
            this.cboFormat = new System.Windows.Forms.ComboBox();
            this.lblContent = new System.Windows.Forms.Label();
            this.cboContent = new System.Windows.Forms.ComboBox();
            this.lblFolder = new System.Windows.Forms.Label();
            this.tlpFolder = new System.Windows.Forms.TableLayoutPanel();
            this.txtFolder = new System.Windows.Forms.TextBox();
            this.btnFolder = new System.Windows.Forms.Button();
            this.lblFiles = new System.Windows.Forms.Label();
            this.flpFiles = new System.Windows.Forms.FlowLayoutPanel();
            this.chkSingleFile = new System.Windows.Forms.CheckBox();
            this.chkOverwrite = new System.Windows.Forms.CheckBox();
            this.lblFormatOptions = new System.Windows.Forms.Label();
            this.flpFormatOptions = new System.Windows.Forms.FlowLayoutPanel();
            this.chkHeaders = new System.Windows.Forms.CheckBox();
            this.chkIndented = new System.Windows.Forms.CheckBox();
            this.chkProtectFormulas = new System.Windows.Forms.CheckBox();
            this.chkKeepIdentity = new System.Windows.Forms.CheckBox();
            this.lblDelimiter = new System.Windows.Forms.Label();
            this.cboDelimiter = new System.Windows.Forms.ComboBox();
            this.lblEncoding = new System.Windows.Forms.Label();
            this.cboEncoding = new System.Windows.Forms.ComboBox();
            this.lblNullText = new System.Windows.Forms.Label();
            this.txtNullText = new System.Windows.Forms.TextBox();
            this.lblRowsPerInsert = new System.Windows.Forms.Label();
            this.nudRowsPerInsert = new System.Windows.Forms.NumericUpDown();
            this.lblStatements = new System.Windows.Forms.Label();
            this.nudStatements = new System.Windows.Forms.NumericUpDown();
            this.lblOptionsNote = new System.Windows.Forms.Label();
            this.cardWork = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpWork = new System.Windows.Forms.TableLayoutPanel();
            this.lblWorkTitle = new System.Windows.Forms.Label();
            this.lblCurrentTable = new System.Windows.Forms.Label();
            this.tabWork = new System.Windows.Forms.TabControl();
            this.tabColumns = new System.Windows.Forms.TabPage();
            this.dgvColumns = new System.Windows.Forms.DataGridView();
            this.flpColumnActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnColumnsAll = new System.Windows.Forms.Button();
            this.btnColumnsNone = new System.Windows.Forms.Button();
            this.lblColumnsNote = new System.Windows.Forms.Label();
            this.colColExport = new System.Windows.Forms.DataGridViewCheckBoxColumn();
            this.colColName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colColType = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colColNotes = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.tabFilters = new System.Windows.Forms.TabPage();
            this.tlpFilters = new System.Windows.Forms.TableLayoutPanel();
            this.flpFilterActions = new System.Windows.Forms.FlowLayoutPanel();
            this.lblMatch = new System.Windows.Forms.Label();
            this.cboMatch = new System.Windows.Forms.ComboBox();
            this.btnClearFilters = new System.Windows.Forms.Button();
            this.lblFilterNote = new System.Windows.Forms.Label();
            this.dgvFilters = new System.Windows.Forms.DataGridView();
            this.lblSort = new System.Windows.Forms.Label();
            this.dgvSort = new System.Windows.Forms.DataGridView();
            this.colFilterColumn = new System.Windows.Forms.DataGridViewComboBoxColumn();
            this.colFilterOperator = new System.Windows.Forms.DataGridViewComboBoxColumn();
            this.colFilterValue = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colFilterValue2 = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colSortColumn = new System.Windows.Forms.DataGridViewComboBoxColumn();
            this.colSortDirection = new System.Windows.Forms.DataGridViewComboBoxColumn();
            this.tabPreview = new System.Windows.Forms.TabPage();
            this.dgvPreview = new System.Windows.Forms.DataGridView();
            this.lblPreviewNote = new System.Windows.Forms.Label();
            this.rtbPreviewSql = new System.Windows.Forms.RichTextBox();
            this.tabPlan = new System.Windows.Forms.TabPage();
            this.tlpPlan = new System.Windows.Forms.TableLayoutPanel();
            this.rtbPlan = new System.Windows.Forms.RichTextBox();
            this.dgvFiles = new System.Windows.Forms.DataGridView();
            this.colFileName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colFileKind = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colFileTables = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colFileExists = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.tabLog = new System.Windows.Forms.TabPage();
            this.rtbLog = new System.Windows.Forms.RichTextBox();
            this.tabResults = new System.Windows.Forms.TabPage();
            this.dgvResults = new System.Windows.Forms.DataGridView();
            this.flpResultActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnOpenFolder = new System.Windows.Forms.Button();
            this.lblResultSummary = new System.Windows.Forms.Label();
            this.colResTable = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colResStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colResRows = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colResFilter = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colResFiles = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colResMessage = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.tabHistory = new System.Windows.Forms.TabPage();
            this.dgvHistory = new System.Windows.Forms.DataGridView();
            this.flpHistoryActions = new System.Windows.Forms.FlowLayoutPanel();
            this.lblHistoryFilter = new System.Windows.Forms.Label();
            this.txtHistoryFilter = new System.Windows.Forms.TextBox();
            this.btnHistoryRefresh = new System.Windows.Forms.Button();
            this.lblHistoryNote = new System.Windows.Forms.Label();
            this.colHistStarted = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistTable = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistFile = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistFormat = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistContent = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistRows = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.tlpProgress = new System.Windows.Forms.TableLayoutPanel();
            this.pbExport = new System.Windows.Forms.ProgressBar();
            this.lblProgress = new System.Windows.Forms.Label();
            this.flpActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnPreview = new System.Windows.Forms.Button();
            this.btnCount = new System.Windows.Forms.Button();
            this.btnCheck = new System.Windows.Forms.Button();
            this.btnExport = new System.Windows.Forms.Button();
            this.btnCancel = new System.Windows.Forms.Button();
            this.btnReport = new System.Windows.Forms.Button();
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.folderDialog = new System.Windows.Forms.FolderBrowserDialog();
            this.saveFileDialog = new System.Windows.Forms.SaveFileDialog();
            this.tlpRoot.SuspendLayout();
            this.cardBanner.SuspendLayout();
            this.tlpBanner.SuspendLayout();
            this.pnlBannerText.SuspendLayout();
            this.flpBannerActions.SuspendLayout();
            this.tlpMain.SuspendLayout();
            this.tlpLeft.SuspendLayout();
            this.cardSource.SuspendLayout();
            this.tlpSource.SuspendLayout();
            this.tlpFind.SuspendLayout();
            this.flpTableActions.SuspendLayout();
            this.cardOptions.SuspendLayout();
            this.tlpOptions.SuspendLayout();
            this.tlpFolder.SuspendLayout();
            this.flpFiles.SuspendLayout();
            this.flpFormatOptions.SuspendLayout();
            this.cardWork.SuspendLayout();
            this.tlpWork.SuspendLayout();
            this.tabWork.SuspendLayout();
            this.tabColumns.SuspendLayout();
            this.flpColumnActions.SuspendLayout();
            this.tabFilters.SuspendLayout();
            this.tlpFilters.SuspendLayout();
            this.flpFilterActions.SuspendLayout();
            this.tabPreview.SuspendLayout();
            this.tabPlan.SuspendLayout();
            this.tlpPlan.SuspendLayout();
            this.tabLog.SuspendLayout();
            this.tabResults.SuspendLayout();
            this.flpResultActions.SuspendLayout();
            this.tabHistory.SuspendLayout();
            this.flpHistoryActions.SuspendLayout();
            this.tlpProgress.SuspendLayout();
            this.flpActions.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvColumns)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvFilters)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSort)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPreview)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvFiles)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvResults)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvHistory)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudRowsPerInsert)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudStatements)).BeginInit();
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
            this.tlpBanner.Controls.Add(this.badgeTarget, 0, 0);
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
            // badgeTarget
            //
            this.badgeTarget.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.badgeTarget.Margin = new System.Windows.Forms.Padding(0, 3, 12, 3);
            this.badgeTarget.Name = "badgeTarget";
            this.badgeTarget.TabIndex = 0;
            this.badgeTarget.Text = "Not connected";
            //
            // pnlBannerText
            //
            this.pnlBannerText.Controls.Add(this.lblBannerDetail);
            this.pnlBannerText.Controls.Add(this.lblBannerTitle);
            this.pnlBannerText.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlBannerText.Margin = new System.Windows.Forms.Padding(0);
            this.pnlBannerText.Name = "pnlBannerText";
            this.pnlBannerText.Size = new System.Drawing.Size(700, 50);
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
            this.lblBannerTitle.Size = new System.Drawing.Size(700, 22);
            this.lblBannerTitle.TabIndex = 0;
            this.lblBannerTitle.Text = "No database connection";
            this.lblBannerTitle.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            this.lblBannerTitle.UseMnemonic = false;
            //
            // flpBannerActions
            //
            this.flpBannerActions.Controls.Add(this.btnRefresh);
            this.flpBannerActions.Dock = System.Windows.Forms.DockStyle.None;
            this.flpBannerActions.Margin = new System.Windows.Forms.Padding(0);
            this.flpBannerActions.Name = "flpBannerActions";
            this.flpBannerActions.Size = new System.Drawing.Size(130, 36);
            this.flpBannerActions.TabIndex = 2;
            this.flpBannerActions.AutoSize = true;
            this.flpBannerActions.WrapContents = false;
            this.flpBannerActions.Anchor = System.Windows.Forms.AnchorStyles.Right;
            //
            // btnRefresh
            //
            this.btnRefresh.Margin = new System.Windows.Forms.Padding(0);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(120, 34);
            this.btnRefresh.TabIndex = 0;
            this.btnRefresh.Text = "&Refresh";
            this.btnRefresh.Click += new System.EventHandler(this.BtnRefresh_Click);
            //
            // tlpMain
            //
            this.tlpMain.ColumnCount = 2;
            this.tlpMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 38F));
            this.tlpMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 62F));
            this.tlpMain.Controls.Add(this.tlpLeft, 0, 0);
            this.tlpMain.Controls.Add(this.cardWork, 1, 0);
            this.tlpMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpMain.Margin = new System.Windows.Forms.Padding(0);
            this.tlpMain.Name = "tlpMain";
            this.tlpMain.RowCount = 1;
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpMain.Size = new System.Drawing.Size(1060, 646);
            this.tlpMain.TabIndex = 1;
            //
            // tlpLeft
            //
            this.tlpLeft.ColumnCount = 1;
            this.tlpLeft.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpLeft.Controls.Add(this.cardSource, 0, 0);
            this.tlpLeft.Controls.Add(this.cardOptions, 0, 1);
            this.tlpLeft.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpLeft.Margin = new System.Windows.Forms.Padding(0, 0, 12, 0);
            this.tlpLeft.Name = "tlpLeft";
            this.tlpLeft.RowCount = 2;
            this.tlpLeft.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 40F));
            this.tlpLeft.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 60F));
            this.tlpLeft.Size = new System.Drawing.Size(380, 646);
            this.tlpLeft.TabIndex = 0;
            //
            // cardSource
            //
            this.cardSource.Controls.Add(this.tlpSource);
            this.cardSource.Controls.Add(this.lblSourceTitle);
            this.cardSource.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardSource.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this.cardSource.Name = "cardSource";
            this.cardSource.Padding = new System.Windows.Forms.Padding(16, 10, 16, 10);
            this.cardSource.Size = new System.Drawing.Size(380, 300);
            this.cardSource.TabIndex = 0;
            //
            // lblSourceTitle
            //
            this.lblSourceTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblSourceTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblSourceTitle.Name = "lblSourceTitle";
            this.lblSourceTitle.Size = new System.Drawing.Size(348, 30);
            this.lblSourceTitle.TabIndex = 0;
            this.lblSourceTitle.Text = "1. Database and tables";
            this.lblSourceTitle.UseMnemonic = false;
            //
            // tlpSource
            //
            this.tlpSource.BackColor = System.Drawing.Color.White;
            this.tlpSource.ColumnCount = 2;
            this.tlpSource.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 72F));
            this.tlpSource.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpSource.Controls.Add(this.lblDatabase, 0, 0);
            this.tlpSource.Controls.Add(this.cboDatabase, 1, 0);
            this.tlpSource.Controls.Add(this.lblSchema, 0, 1);
            this.tlpSource.Controls.Add(this.tlpFind, 1, 1);
            this.tlpSource.Controls.Add(this.clbTables, 0, 2);
            this.tlpSource.SetColumnSpan(this.clbTables, 2);
            this.tlpSource.Controls.Add(this.flpTableActions, 0, 3);
            this.tlpSource.SetColumnSpan(this.flpTableActions, 2);
            this.tlpSource.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpSource.Margin = new System.Windows.Forms.Padding(0);
            this.tlpSource.Name = "tlpSource";
            this.tlpSource.RowCount = 4;
            this.tlpSource.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpSource.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpSource.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpSource.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this.tlpSource.Size = new System.Drawing.Size(348, 250);
            this.tlpSource.TabIndex = 1;
            //
            // lblDatabase
            //
            this.lblDatabase.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblDatabase.AutoSize = true;
            this.lblDatabase.Name = "lblDatabase";
            this.lblDatabase.TabIndex = 0;
            this.lblDatabase.Text = "&Database";
            //
            // cboDatabase
            //
            this.cboDatabase.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.cboDatabase.Margin = new System.Windows.Forms.Padding(0);
            this.cboDatabase.Name = "cboDatabase";
            this.cboDatabase.Size = new System.Drawing.Size(200, 23);
            this.cboDatabase.TabIndex = 1;
            this.cboDatabase.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboDatabase.SelectedIndexChanged += new System.EventHandler(this.CboDatabase_SelectedIndexChanged);
            //
            // lblSchema
            //
            this.lblSchema.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblSchema.AutoSize = true;
            this.lblSchema.Name = "lblSchema";
            this.lblSchema.TabIndex = 2;
            this.lblSchema.Text = "&Schema";
            //
            // tlpFind
            //
            this.tlpFind.ColumnCount = 2;
            this.tlpFind.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 45F));
            this.tlpFind.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 55F));
            this.tlpFind.Controls.Add(this.cboSchema, 0, 0);
            this.tlpFind.Controls.Add(this.txtSearch, 1, 0);
            this.tlpFind.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpFind.Margin = new System.Windows.Forms.Padding(0);
            this.tlpFind.Name = "tlpFind";
            this.tlpFind.RowCount = 1;
            this.tlpFind.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFind.Size = new System.Drawing.Size(276, 32);
            this.tlpFind.TabIndex = 3;
            //
            // cboSchema
            //
            this.cboSchema.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.cboSchema.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.cboSchema.Name = "cboSchema";
            this.cboSchema.Size = new System.Drawing.Size(200, 23);
            this.cboSchema.TabIndex = 0;
            this.cboSchema.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboSchema.SelectedIndexChanged += new System.EventHandler(this.TableFilter_Changed);
            //
            // txtSearch
            //
            this.txtSearch.Margin = new System.Windows.Forms.Padding(0);
            this.txtSearch.Name = "txtSearch";
            this.txtSearch.Size = new System.Drawing.Size(140, 23);
            this.txtSearch.TabIndex = 1;
            this.txtSearch.MaxLength = 128;
            this.txtSearch.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.txtSearch.TextChanged += new System.EventHandler(this.TableFilter_Changed);
            //
            // clbTables
            //
            this.clbTables.CheckOnClick = false;
            this.clbTables.Dock = System.Windows.Forms.DockStyle.Fill;
            this.clbTables.FormattingEnabled = true;
            this.clbTables.IntegralHeight = false;
            this.clbTables.Margin = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this.clbTables.Name = "clbTables";
            this.clbTables.Size = new System.Drawing.Size(348, 170);
            this.clbTables.TabIndex = 4;
            this.clbTables.ItemCheck += new System.Windows.Forms.ItemCheckEventHandler(this.ClbTables_ItemCheck);
            this.clbTables.SelectedIndexChanged += new System.EventHandler(this.ClbTables_SelectedIndexChanged);
            //
            // flpTableActions
            //
            this.flpTableActions.Controls.Add(this.btnSelectAll);
            this.flpTableActions.Controls.Add(this.btnSelectNone);
            this.flpTableActions.Controls.Add(this.lblTablesInfo);
            this.flpTableActions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpTableActions.Margin = new System.Windows.Forms.Padding(0);
            this.flpTableActions.Name = "flpTableActions";
            this.flpTableActions.Size = new System.Drawing.Size(348, 36);
            this.flpTableActions.TabIndex = 5;
            this.flpTableActions.WrapContents = false;
            //
            // btnSelectAll
            //
            this.btnSelectAll.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnSelectAll.Name = "btnSelectAll";
            this.btnSelectAll.Size = new System.Drawing.Size(56, 28);
            this.btnSelectAll.TabIndex = 0;
            this.btnSelectAll.Text = "All";
            this.btnSelectAll.Click += new System.EventHandler(this.BtnSelectAll_Click);
            //
            // btnSelectNone
            //
            this.btnSelectNone.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnSelectNone.Name = "btnSelectNone";
            this.btnSelectNone.Size = new System.Drawing.Size(60, 28);
            this.btnSelectNone.TabIndex = 1;
            this.btnSelectNone.Text = "None";
            this.btnSelectNone.Click += new System.EventHandler(this.BtnSelectNone_Click);
            //
            // lblTablesInfo
            //
            this.lblTablesInfo.AutoSize = true;
            this.lblTablesInfo.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblTablesInfo.Margin = new System.Windows.Forms.Padding(2, 7, 0, 0);
            this.lblTablesInfo.Name = "lblTablesInfo";
            this.lblTablesInfo.TabIndex = 2;
            this.lblTablesInfo.UseMnemonic = false;
            //
            // cardOptions
            //
            this.cardOptions.Controls.Add(this.tlpOptions);
            this.cardOptions.Controls.Add(this.lblOptionsTitle);
            this.cardOptions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardOptions.Margin = new System.Windows.Forms.Padding(0);
            this.cardOptions.Name = "cardOptions";
            this.cardOptions.Padding = new System.Windows.Forms.Padding(16, 10, 16, 10);
            this.cardOptions.Size = new System.Drawing.Size(380, 334);
            this.cardOptions.TabIndex = 1;
            //
            // lblOptionsTitle
            //
            this.lblOptionsTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblOptionsTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblOptionsTitle.Name = "lblOptionsTitle";
            this.lblOptionsTitle.Size = new System.Drawing.Size(348, 30);
            this.lblOptionsTitle.TabIndex = 0;
            this.lblOptionsTitle.Text = "3. Format and destination";
            this.lblOptionsTitle.UseMnemonic = false;
            //
            // tlpOptions
            //
            this.tlpOptions.BackColor = System.Drawing.Color.White;
            this.tlpOptions.ColumnCount = 2;
            this.tlpOptions.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 72F));
            this.tlpOptions.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpOptions.Controls.Add(this.lblFormat, 0, 0);
            this.tlpOptions.Controls.Add(this.cboFormat, 1, 0);
            this.tlpOptions.Controls.Add(this.lblContent, 0, 1);
            this.tlpOptions.Controls.Add(this.cboContent, 1, 1);
            this.tlpOptions.Controls.Add(this.lblFolder, 0, 2);
            this.tlpOptions.Controls.Add(this.tlpFolder, 1, 2);
            this.tlpOptions.Controls.Add(this.lblFiles, 0, 3);
            this.tlpOptions.Controls.Add(this.flpFiles, 1, 3);
            this.tlpOptions.Controls.Add(this.lblFormatOptions, 0, 4);
            this.tlpOptions.Controls.Add(this.flpFormatOptions, 1, 4);
            this.tlpOptions.Controls.Add(this.lblOptionsNote, 0, 5);
            this.tlpOptions.SetColumnSpan(this.lblOptionsNote, 2);
            this.tlpOptions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpOptions.Margin = new System.Windows.Forms.Padding(0);
            this.tlpOptions.Name = "tlpOptions";
            this.tlpOptions.RowCount = 6;
            this.tlpOptions.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpOptions.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpOptions.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.tlpOptions.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 52F));
            this.tlpOptions.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpOptions.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 46F));
            this.tlpOptions.Size = new System.Drawing.Size(348, 284);
            this.tlpOptions.TabIndex = 1;
            this.lblFormatOptions.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left;
            //
            // lblFormat
            //
            this.lblFormat.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblFormat.AutoSize = true;
            this.lblFormat.Name = "lblFormat";
            this.lblFormat.TabIndex = 0;
            this.lblFormat.Text = "&Format";
            //
            // cboFormat
            //
            this.cboFormat.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.cboFormat.Margin = new System.Windows.Forms.Padding(0);
            this.cboFormat.Name = "cboFormat";
            this.cboFormat.Size = new System.Drawing.Size(200, 23);
            this.cboFormat.TabIndex = 1;
            this.cboFormat.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboFormat.SelectedIndexChanged += new System.EventHandler(this.Options_Changed);
            //
            // lblContent
            //
            this.lblContent.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblContent.AutoSize = true;
            this.lblContent.Name = "lblContent";
            this.lblContent.TabIndex = 2;
            this.lblContent.Text = "C&ontent";
            //
            // cboContent
            //
            this.cboContent.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.cboContent.Margin = new System.Windows.Forms.Padding(0);
            this.cboContent.Name = "cboContent";
            this.cboContent.Size = new System.Drawing.Size(200, 23);
            this.cboContent.TabIndex = 3;
            this.cboContent.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboContent.SelectedIndexChanged += new System.EventHandler(this.Options_Changed);
            //
            // lblFolder
            //
            this.lblFolder.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblFolder.AutoSize = true;
            this.lblFolder.Name = "lblFolder";
            this.lblFolder.TabIndex = 4;
            this.lblFolder.Text = "Fol&der";
            //
            // tlpFolder
            //
            this.tlpFolder.ColumnCount = 2;
            this.tlpFolder.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFolder.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpFolder.Controls.Add(this.txtFolder, 0, 0);
            this.tlpFolder.Controls.Add(this.btnFolder, 1, 0);
            this.tlpFolder.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpFolder.Margin = new System.Windows.Forms.Padding(0);
            this.tlpFolder.Name = "tlpFolder";
            this.tlpFolder.RowCount = 1;
            this.tlpFolder.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFolder.Size = new System.Drawing.Size(276, 34);
            this.tlpFolder.TabIndex = 5;
            //
            // txtFolder
            //
            this.txtFolder.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.txtFolder.Name = "txtFolder";
            this.txtFolder.Size = new System.Drawing.Size(180, 23);
            this.txtFolder.TabIndex = 0;
            this.txtFolder.MaxLength = 260;
            this.txtFolder.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.txtFolder.TextChanged += new System.EventHandler(this.Options_Changed);
            //
            // btnFolder
            //
            this.btnFolder.Margin = new System.Windows.Forms.Padding(0);
            this.btnFolder.Name = "btnFolder";
            this.btnFolder.Size = new System.Drawing.Size(86, 28);
            this.btnFolder.TabIndex = 1;
            this.btnFolder.Text = "&Browse...";
            this.btnFolder.Click += new System.EventHandler(this.BtnFolder_Click);
            //
            // lblFiles
            //
            this.lblFiles.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblFiles.AutoSize = true;
            this.lblFiles.Name = "lblFiles";
            this.lblFiles.TabIndex = 6;
            this.lblFiles.Text = "Files";
            //
            // flpFiles
            //
            this.flpFiles.Controls.Add(this.chkSingleFile);
            this.flpFiles.Controls.Add(this.chkOverwrite);
            this.flpFiles.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpFiles.Margin = new System.Windows.Forms.Padding(0);
            this.flpFiles.Name = "flpFiles";
            this.flpFiles.Size = new System.Drawing.Size(276, 52);
            this.flpFiles.TabIndex = 7;
            //
            // chkSingleFile
            //
            this.chkSingleFile.AutoSize = true;
            this.chkSingleFile.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.chkSingleFile.Name = "chkSingleFile";
            this.chkSingleFile.TabIndex = 0;
            this.chkSingleFile.Text = "One &file for all tables (Excel, SQL)";
            this.chkSingleFile.UseVisualStyleBackColor = true;
            this.chkSingleFile.CheckedChanged += new System.EventHandler(this.Options_Changed);
            this.flpFiles.SetFlowBreak(this.chkSingleFile, true);
            //
            // chkOverwrite
            //
            this.chkOverwrite.AutoSize = true;
            this.chkOverwrite.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.chkOverwrite.Name = "chkOverwrite";
            this.chkOverwrite.TabIndex = 1;
            this.chkOverwrite.Text = "&Replace existing files";
            this.chkOverwrite.UseVisualStyleBackColor = true;
            this.chkOverwrite.CheckedChanged += new System.EventHandler(this.Options_Changed);
            //
            // lblFormatOptions
            //
            this.lblFormatOptions.AutoSize = true;
            this.lblFormatOptions.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            this.lblFormatOptions.Name = "lblFormatOptions";
            this.lblFormatOptions.TabIndex = 8;
            this.lblFormatOptions.Text = "Options";
            //
            // flpFormatOptions
            //
            this.flpFormatOptions.Controls.Add(this.chkHeaders);
            this.flpFormatOptions.Controls.Add(this.chkIndented);
            this.flpFormatOptions.Controls.Add(this.chkProtectFormulas);
            this.flpFormatOptions.Controls.Add(this.chkKeepIdentity);
            this.flpFormatOptions.Controls.Add(this.lblDelimiter);
            this.flpFormatOptions.Controls.Add(this.cboDelimiter);
            this.flpFormatOptions.Controls.Add(this.lblEncoding);
            this.flpFormatOptions.Controls.Add(this.cboEncoding);
            this.flpFormatOptions.Controls.Add(this.lblNullText);
            this.flpFormatOptions.Controls.Add(this.txtNullText);
            this.flpFormatOptions.Controls.Add(this.lblRowsPerInsert);
            this.flpFormatOptions.Controls.Add(this.nudRowsPerInsert);
            this.flpFormatOptions.Controls.Add(this.lblStatements);
            this.flpFormatOptions.Controls.Add(this.nudStatements);
            this.flpFormatOptions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpFormatOptions.Margin = new System.Windows.Forms.Padding(0);
            this.flpFormatOptions.Name = "flpFormatOptions";
            this.flpFormatOptions.Size = new System.Drawing.Size(276, 130);
            this.flpFormatOptions.TabIndex = 9;
            //
            // chkHeaders
            //
            this.chkHeaders.AutoSize = true;
            this.chkHeaders.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.chkHeaders.Name = "chkHeaders";
            this.chkHeaders.TabIndex = 0;
            this.chkHeaders.Text = "Column &headers";
            this.chkHeaders.UseVisualStyleBackColor = true;
            this.chkHeaders.Checked = true;
            this.chkHeaders.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkHeaders.CheckedChanged += new System.EventHandler(this.Options_Changed);
            //
            // chkIndented
            //
            this.chkIndented.AutoSize = true;
            this.chkIndented.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.chkIndented.Name = "chkIndented";
            this.chkIndented.TabIndex = 1;
            this.chkIndented.Text = "&Indented";
            this.chkIndented.UseVisualStyleBackColor = true;
            this.chkIndented.Checked = true;
            this.chkIndented.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkIndented.CheckedChanged += new System.EventHandler(this.Options_Changed);
            //
            // chkProtectFormulas
            //
            this.chkProtectFormulas.AutoSize = true;
            this.chkProtectFormulas.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.chkProtectFormulas.Name = "chkProtectFormulas";
            this.chkProtectFormulas.TabIndex = 2;
            this.chkProtectFormulas.Text = "&Protect formulas";
            this.chkProtectFormulas.UseVisualStyleBackColor = true;
            this.chkProtectFormulas.CheckedChanged += new System.EventHandler(this.Options_Changed);
            //
            // chkKeepIdentity
            //
            this.chkKeepIdentity.AutoSize = true;
            this.chkKeepIdentity.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.chkKeepIdentity.Name = "chkKeepIdentity";
            this.chkKeepIdentity.TabIndex = 3;
            this.chkKeepIdentity.Text = "&Keep identity values";
            this.chkKeepIdentity.UseVisualStyleBackColor = true;
            this.chkKeepIdentity.Checked = true;
            this.chkKeepIdentity.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkKeepIdentity.CheckedChanged += new System.EventHandler(this.Options_Changed);
            //
            // lblDelimiter
            //
            this.lblDelimiter.AutoSize = true;
            this.lblDelimiter.Margin = new System.Windows.Forms.Padding(0, 8, 6, 0);
            this.lblDelimiter.Name = "lblDelimiter";
            this.lblDelimiter.TabIndex = 4;
            this.lblDelimiter.Text = "Delimiter";
            //
            // cboDelimiter
            //
            this.cboDelimiter.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.cboDelimiter.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.cboDelimiter.Name = "cboDelimiter";
            this.cboDelimiter.Size = new System.Drawing.Size(90, 23);
            this.cboDelimiter.TabIndex = 5;
            this.cboDelimiter.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboDelimiter.SelectedIndexChanged += new System.EventHandler(this.Options_Changed);
            //
            // lblEncoding
            //
            this.lblEncoding.AutoSize = true;
            this.lblEncoding.Margin = new System.Windows.Forms.Padding(0, 8, 6, 0);
            this.lblEncoding.Name = "lblEncoding";
            this.lblEncoding.TabIndex = 6;
            this.lblEncoding.Text = "Encoding";
            //
            // cboEncoding
            //
            this.cboEncoding.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.cboEncoding.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.cboEncoding.Name = "cboEncoding";
            this.cboEncoding.Size = new System.Drawing.Size(130, 23);
            this.cboEncoding.TabIndex = 7;
            this.cboEncoding.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboEncoding.SelectedIndexChanged += new System.EventHandler(this.Options_Changed);
            //
            // lblNullText
            //
            this.lblNullText.AutoSize = true;
            this.lblNullText.Margin = new System.Windows.Forms.Padding(0, 8, 6, 0);
            this.lblNullText.Name = "lblNullText";
            this.lblNullText.TabIndex = 8;
            this.lblNullText.Text = "NULL as";
            //
            // txtNullText
            //
            this.txtNullText.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.txtNullText.Name = "txtNullText";
            this.txtNullText.Size = new System.Drawing.Size(80, 23);
            this.txtNullText.TabIndex = 9;
            this.txtNullText.MaxLength = 20;
            this.txtNullText.TextChanged += new System.EventHandler(this.Options_Changed);
            //
            // lblRowsPerInsert
            //
            this.lblRowsPerInsert.AutoSize = true;
            this.lblRowsPerInsert.Margin = new System.Windows.Forms.Padding(0, 8, 6, 0);
            this.lblRowsPerInsert.Name = "lblRowsPerInsert";
            this.lblRowsPerInsert.TabIndex = 10;
            this.lblRowsPerInsert.Text = "Rows per INSERT";
            //
            // nudRowsPerInsert
            //
            this.nudRowsPerInsert.Increment = new decimal(new int[] { 10, 0, 0, 0 });
            this.nudRowsPerInsert.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.nudRowsPerInsert.Maximum = new decimal(new int[] { 1000, 0, 0, 0 });
            this.nudRowsPerInsert.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudRowsPerInsert.Name = "nudRowsPerInsert";
            this.nudRowsPerInsert.Size = new System.Drawing.Size(70, 23);
            this.nudRowsPerInsert.TabIndex = 11;
            this.nudRowsPerInsert.ThousandsSeparator = true;
            this.nudRowsPerInsert.Value = new decimal(new int[] { 100, 0, 0, 0 });
            this.nudRowsPerInsert.ValueChanged += new System.EventHandler(this.Options_Changed);
            //
            // lblStatements
            //
            this.lblStatements.AutoSize = true;
            this.lblStatements.Margin = new System.Windows.Forms.Padding(0, 8, 6, 0);
            this.lblStatements.Name = "lblStatements";
            this.lblStatements.TabIndex = 12;
            this.lblStatements.Text = "INSERTs per batch";
            //
            // nudStatements
            //
            this.nudStatements.Increment = new decimal(new int[] { 10, 0, 0, 0 });
            this.nudStatements.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.nudStatements.Maximum = new decimal(new int[] { 10000, 0, 0, 0 });
            this.nudStatements.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudStatements.Name = "nudStatements";
            this.nudStatements.Size = new System.Drawing.Size(70, 23);
            this.nudStatements.TabIndex = 13;
            this.nudStatements.ThousandsSeparator = true;
            this.nudStatements.Value = new decimal(new int[] { 100, 0, 0, 0 });
            this.nudStatements.ValueChanged += new System.EventHandler(this.Options_Changed);
            //
            // lblOptionsNote
            //
            this.lblOptionsNote.AutoEllipsis = true;
            this.lblOptionsNote.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblOptionsNote.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblOptionsNote.Name = "lblOptionsNote";
            this.lblOptionsNote.Size = new System.Drawing.Size(400, 46);
            this.lblOptionsNote.TabIndex = 10;
            this.lblOptionsNote.UseMnemonic = false;
            this.lblOptionsNote.AutoEllipsis = false;
            //
            // cardWork
            //
            this.cardWork.Controls.Add(this.tlpWork);
            this.cardWork.Controls.Add(this.lblWorkTitle);
            this.cardWork.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardWork.Margin = new System.Windows.Forms.Padding(0);
            this.cardWork.Name = "cardWork";
            this.cardWork.Padding = new System.Windows.Forms.Padding(16, 10, 16, 10);
            this.cardWork.Size = new System.Drawing.Size(668, 646);
            this.cardWork.TabIndex = 1;
            //
            // lblWorkTitle
            //
            this.lblWorkTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblWorkTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblWorkTitle.Name = "lblWorkTitle";
            this.lblWorkTitle.Size = new System.Drawing.Size(636, 30);
            this.lblWorkTitle.TabIndex = 0;
            this.lblWorkTitle.Text = "2. Columns, filters and preview";
            this.lblWorkTitle.UseMnemonic = false;
            //
            // tlpWork
            //
            this.tlpWork.BackColor = System.Drawing.Color.White;
            this.tlpWork.ColumnCount = 1;
            this.tlpWork.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpWork.Controls.Add(this.lblCurrentTable, 0, 0);
            this.tlpWork.Controls.Add(this.tabWork, 0, 1);
            this.tlpWork.Controls.Add(this.tlpProgress, 0, 2);
            this.tlpWork.Controls.Add(this.flpActions, 0, 3);
            this.tlpWork.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpWork.Margin = new System.Windows.Forms.Padding(0);
            this.tlpWork.Name = "tlpWork";
            this.tlpWork.RowCount = 4;
            this.tlpWork.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 26F));
            this.tlpWork.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpWork.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 28F));
            this.tlpWork.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 46F));
            this.tlpWork.Size = new System.Drawing.Size(636, 596);
            this.tlpWork.TabIndex = 1;
            //
            // lblCurrentTable
            //
            this.lblCurrentTable.AutoEllipsis = true;
            this.lblCurrentTable.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblCurrentTable.Margin = new System.Windows.Forms.Padding(0);
            this.lblCurrentTable.Name = "lblCurrentTable";
            this.lblCurrentTable.Size = new System.Drawing.Size(636, 26);
            this.lblCurrentTable.TabIndex = 0;
            this.lblCurrentTable.Text = "Select a table in the list to choose its columns, filters and sorting.";
            this.lblCurrentTable.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblCurrentTable.UseMnemonic = false;
            //
            // tabWork
            //
            this.tabWork.Controls.Add(this.tabColumns);
            this.tabWork.Controls.Add(this.tabFilters);
            this.tabWork.Controls.Add(this.tabPreview);
            this.tabWork.Controls.Add(this.tabPlan);
            this.tabWork.Controls.Add(this.tabLog);
            this.tabWork.Controls.Add(this.tabResults);
            this.tabWork.Controls.Add(this.tabHistory);
            this.tabWork.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabWork.Name = "tabWork";
            this.tabWork.SelectedIndex = 0;
            this.tabWork.Size = new System.Drawing.Size(636, 470);
            this.tabWork.TabIndex = 1;
            this.tabWork.SelectedIndexChanged += new System.EventHandler(this.TabWork_SelectedIndexChanged);
            //
            // tabColumns
            //
            this.tabColumns.Controls.Add(this.dgvColumns);
            this.tabColumns.Controls.Add(this.flpColumnActions);
            this.tabColumns.Name = "tabColumns";
            this.tabColumns.Padding = new System.Windows.Forms.Padding(6);
            this.tabColumns.Size = new System.Drawing.Size(628, 442);
            this.tabColumns.TabIndex = 0;
            this.tabColumns.Text = "Columns";
            this.tabColumns.UseVisualStyleBackColor = true;
            //
            // flpColumnActions
            //
            this.flpColumnActions.Controls.Add(this.btnColumnsAll);
            this.flpColumnActions.Controls.Add(this.btnColumnsNone);
            this.flpColumnActions.Controls.Add(this.lblColumnsNote);
            this.flpColumnActions.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpColumnActions.Margin = new System.Windows.Forms.Padding(0);
            this.flpColumnActions.Name = "flpColumnActions";
            this.flpColumnActions.Size = new System.Drawing.Size(616, 38);
            this.flpColumnActions.TabIndex = 0;
            this.flpColumnActions.WrapContents = false;
            //
            // btnColumnsAll
            //
            this.btnColumnsAll.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnColumnsAll.Name = "btnColumnsAll";
            this.btnColumnsAll.Size = new System.Drawing.Size(100, 30);
            this.btnColumnsAll.TabIndex = 0;
            this.btnColumnsAll.Text = "&All columns";
            this.btnColumnsAll.Click += new System.EventHandler(this.BtnColumnsAll_Click);
            //
            // btnColumnsNone
            //
            this.btnColumnsNone.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnColumnsNone.Name = "btnColumnsNone";
            this.btnColumnsNone.Size = new System.Drawing.Size(96, 30);
            this.btnColumnsNone.TabIndex = 1;
            this.btnColumnsNone.Text = "&No columns";
            this.btnColumnsNone.Click += new System.EventHandler(this.BtnColumnsNone_Click);
            //
            // lblColumnsNote
            //
            this.lblColumnsNote.AutoSize = true;
            this.lblColumnsNote.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblColumnsNote.Margin = new System.Windows.Forms.Padding(6, 8, 0, 0);
            this.lblColumnsNote.Name = "lblColumnsNote";
            this.lblColumnsNote.TabIndex = 2;
            this.lblColumnsNote.UseMnemonic = false;
            //
            // dgvColumns
            //
            this.dgvColumns.AllowUserToAddRows = false;
            this.dgvColumns.AllowUserToDeleteRows = false;
            this.dgvColumns.AllowUserToResizeRows = false;
            this.dgvColumns.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvColumns.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colColExport,
            this.colColName,
            this.colColType,
            this.colColNotes});
            this.dgvColumns.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvColumns.Margin = new System.Windows.Forms.Padding(0);
            this.dgvColumns.MultiSelect = false;
            this.dgvColumns.Name = "dgvColumns";
            this.dgvColumns.RowHeadersVisible = false;
            this.dgvColumns.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvColumns.Size = new System.Drawing.Size(616, 392);
            this.dgvColumns.TabIndex = 1;
            this.dgvColumns.CellValueChanged += new System.Windows.Forms.DataGridViewCellEventHandler(this.Grid_CellValueChanged);
            this.dgvColumns.CurrentCellDirtyStateChanged += new System.EventHandler(this.Grid_CurrentCellDirtyStateChanged);
            this.dgvColumns.DataError += new System.Windows.Forms.DataGridViewDataErrorEventHandler(this.Grid_DataError);
            //
            // colColExport
            //
            this.colColExport.HeaderText = "Export";
            this.colColExport.Name = "colColExport";
            this.colColExport.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colColExport.Width = 54;
            //
            // colColName
            //
            this.colColName.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colColName.FillWeight = 100F;
            this.colColName.MinimumWidth = 60;
            this.colColName.HeaderText = "Column";
            this.colColName.Name = "colColName";
            this.colColName.ReadOnly = true;
            this.colColName.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colColType
            //
            this.colColType.HeaderText = "Type";
            this.colColType.Name = "colColType";
            this.colColType.ReadOnly = true;
            this.colColType.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colColType.Width = 120;
            //
            // colColNotes
            //
            this.colColNotes.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colColNotes.FillWeight = 110F;
            this.colColNotes.MinimumWidth = 60;
            this.colColNotes.HeaderText = "Notes";
            this.colColNotes.Name = "colColNotes";
            this.colColNotes.ReadOnly = true;
            this.colColNotes.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // tabFilters
            //
            this.tabFilters.Controls.Add(this.tlpFilters);
            this.tabFilters.Name = "tabFilters";
            this.tabFilters.Padding = new System.Windows.Forms.Padding(6);
            this.tabFilters.Size = new System.Drawing.Size(628, 442);
            this.tabFilters.TabIndex = 1;
            this.tabFilters.Text = "Filters and sorting";
            this.tabFilters.UseVisualStyleBackColor = true;
            //
            // tlpFilters
            //
            this.tlpFilters.ColumnCount = 1;
            this.tlpFilters.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFilters.Controls.Add(this.flpFilterActions, 0, 0);
            this.tlpFilters.Controls.Add(this.dgvFilters, 0, 1);
            this.tlpFilters.Controls.Add(this.lblSort, 0, 2);
            this.tlpFilters.Controls.Add(this.dgvSort, 0, 3);
            this.tlpFilters.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpFilters.Margin = new System.Windows.Forms.Padding(0);
            this.tlpFilters.Name = "tlpFilters";
            this.tlpFilters.RowCount = 4;
            this.tlpFilters.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 38F));
            this.tlpFilters.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 62F));
            this.tlpFilters.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 26F));
            this.tlpFilters.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 38F));
            this.tlpFilters.Size = new System.Drawing.Size(616, 430);
            this.tlpFilters.TabIndex = 0;
            //
            // flpFilterActions
            //
            this.flpFilterActions.Controls.Add(this.lblMatch);
            this.flpFilterActions.Controls.Add(this.cboMatch);
            this.flpFilterActions.Controls.Add(this.btnClearFilters);
            this.flpFilterActions.Controls.Add(this.lblFilterNote);
            this.flpFilterActions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpFilterActions.Margin = new System.Windows.Forms.Padding(0);
            this.flpFilterActions.Name = "flpFilterActions";
            this.flpFilterActions.Size = new System.Drawing.Size(616, 38);
            this.flpFilterActions.TabIndex = 0;
            this.flpFilterActions.WrapContents = false;
            //
            // lblMatch
            //
            this.lblMatch.AutoSize = true;
            this.lblMatch.Margin = new System.Windows.Forms.Padding(0, 9, 6, 0);
            this.lblMatch.Name = "lblMatch";
            this.lblMatch.TabIndex = 0;
            this.lblMatch.Text = "Rows must match";
            //
            // cboMatch
            //
            this.cboMatch.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.cboMatch.Margin = new System.Windows.Forms.Padding(0, 5, 8, 0);
            this.cboMatch.Name = "cboMatch";
            this.cboMatch.Size = new System.Drawing.Size(140, 23);
            this.cboMatch.TabIndex = 1;
            this.cboMatch.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboMatch.SelectedIndexChanged += new System.EventHandler(this.Filters_Changed);
            //
            // btnClearFilters
            //
            this.btnClearFilters.Margin = new System.Windows.Forms.Padding(0, 2, 6, 0);
            this.btnClearFilters.Name = "btnClearFilters";
            this.btnClearFilters.Size = new System.Drawing.Size(76, 30);
            this.btnClearFilters.TabIndex = 2;
            this.btnClearFilters.Text = "C&lear";
            this.btnClearFilters.Click += new System.EventHandler(this.BtnClearFilters_Click);
            //
            // lblFilterNote
            //
            this.lblFilterNote.AutoSize = true;
            this.lblFilterNote.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblFilterNote.Margin = new System.Windows.Forms.Padding(6, 8, 0, 0);
            this.lblFilterNote.Name = "lblFilterNote";
            this.lblFilterNote.TabIndex = 3;
            this.lblFilterNote.UseMnemonic = false;
            //
            // dgvFilters
            //
            this.dgvFilters.AllowUserToAddRows = false;
            this.dgvFilters.AllowUserToDeleteRows = false;
            this.dgvFilters.AllowUserToResizeRows = false;
            this.dgvFilters.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvFilters.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colFilterColumn,
            this.colFilterOperator,
            this.colFilterValue,
            this.colFilterValue2});
            this.dgvFilters.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvFilters.Margin = new System.Windows.Forms.Padding(0);
            this.dgvFilters.MultiSelect = false;
            this.dgvFilters.Name = "dgvFilters";
            this.dgvFilters.RowHeadersVisible = false;
            this.dgvFilters.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvFilters.Size = new System.Drawing.Size(616, 230);
            this.dgvFilters.TabIndex = 1;
            this.dgvFilters.CellValueChanged += new System.Windows.Forms.DataGridViewCellEventHandler(this.Grid_CellValueChanged);
            this.dgvFilters.CurrentCellDirtyStateChanged += new System.EventHandler(this.Grid_CurrentCellDirtyStateChanged);
            this.dgvFilters.DataError += new System.Windows.Forms.DataGridViewDataErrorEventHandler(this.Grid_DataError);
            this.dgvFilters.UserDeletedRow += new System.Windows.Forms.DataGridViewRowEventHandler(this.Grid_UserDeletedRow);
            //
            // colFilterColumn
            //
            this.colFilterColumn.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colFilterColumn.FillWeight = 90F;
            this.colFilterColumn.MinimumWidth = 60;
            this.colFilterColumn.HeaderText = "Column";
            this.colFilterColumn.Name = "colFilterColumn";
            this.colFilterColumn.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colFilterOperator
            //
            this.colFilterOperator.HeaderText = "Operator";
            this.colFilterOperator.Name = "colFilterOperator";
            this.colFilterOperator.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colFilterOperator.Width = 170;
            //
            // colFilterValue
            //
            this.colFilterValue.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colFilterValue.FillWeight = 80F;
            this.colFilterValue.MinimumWidth = 60;
            this.colFilterValue.HeaderText = "Value";
            this.colFilterValue.Name = "colFilterValue";
            this.colFilterValue.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colFilterValue2
            //
            this.colFilterValue2.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colFilterValue2.FillWeight = 60F;
            this.colFilterValue2.MinimumWidth = 60;
            this.colFilterValue2.HeaderText = "And (between)";
            this.colFilterValue2.Name = "colFilterValue2";
            this.colFilterValue2.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.dgvFilters.AllowUserToAddRows = true;
            this.dgvFilters.AllowUserToDeleteRows = true;
            //
            // lblSort
            //
            this.lblSort.AutoSize = true;
            this.lblSort.Anchor = System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left;
            this.lblSort.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this.lblSort.Name = "lblSort";
            this.lblSort.TabIndex = 2;
            this.lblSort.Text = "Sorting (the first row sorts first)";
            //
            // dgvSort
            //
            this.dgvSort.AllowUserToAddRows = false;
            this.dgvSort.AllowUserToDeleteRows = false;
            this.dgvSort.AllowUserToResizeRows = false;
            this.dgvSort.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvSort.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colSortColumn,
            this.colSortDirection});
            this.dgvSort.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvSort.Margin = new System.Windows.Forms.Padding(0);
            this.dgvSort.MultiSelect = false;
            this.dgvSort.Name = "dgvSort";
            this.dgvSort.RowHeadersVisible = false;
            this.dgvSort.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvSort.Size = new System.Drawing.Size(616, 136);
            this.dgvSort.TabIndex = 3;
            this.dgvSort.CellValueChanged += new System.Windows.Forms.DataGridViewCellEventHandler(this.Grid_CellValueChanged);
            this.dgvSort.CurrentCellDirtyStateChanged += new System.EventHandler(this.Grid_CurrentCellDirtyStateChanged);
            this.dgvSort.DataError += new System.Windows.Forms.DataGridViewDataErrorEventHandler(this.Grid_DataError);
            this.dgvSort.UserDeletedRow += new System.Windows.Forms.DataGridViewRowEventHandler(this.Grid_UserDeletedRow);
            //
            // colSortColumn
            //
            this.colSortColumn.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colSortColumn.FillWeight = 100F;
            this.colSortColumn.MinimumWidth = 60;
            this.colSortColumn.HeaderText = "Sort by column";
            this.colSortColumn.Name = "colSortColumn";
            this.colSortColumn.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colSortDirection
            //
            this.colSortDirection.HeaderText = "Direction";
            this.colSortDirection.Name = "colSortDirection";
            this.colSortDirection.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colSortDirection.Width = 130;
            this.dgvSort.AllowUserToAddRows = true;
            this.dgvSort.AllowUserToDeleteRows = true;
            this.colFilterColumn.DisplayStyle = System.Windows.Forms.DataGridViewComboBoxDisplayStyle.ComboBox;
            this.colFilterColumn.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.colFilterOperator.DisplayStyle = System.Windows.Forms.DataGridViewComboBoxDisplayStyle.ComboBox;
            this.colFilterOperator.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.colSortColumn.DisplayStyle = System.Windows.Forms.DataGridViewComboBoxDisplayStyle.ComboBox;
            this.colSortColumn.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.colSortDirection.DisplayStyle = System.Windows.Forms.DataGridViewComboBoxDisplayStyle.ComboBox;
            this.colSortDirection.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            //
            // tabPreview
            //
            this.tabPreview.Controls.Add(this.dgvPreview);
            this.tabPreview.Controls.Add(this.lblPreviewNote);
            this.tabPreview.Controls.Add(this.rtbPreviewSql);
            this.tabPreview.Name = "tabPreview";
            this.tabPreview.Padding = new System.Windows.Forms.Padding(6);
            this.tabPreview.Size = new System.Drawing.Size(628, 442);
            this.tabPreview.TabIndex = 2;
            this.tabPreview.Text = "Preview";
            this.tabPreview.UseVisualStyleBackColor = true;
            //
            // dgvPreview
            //
            this.dgvPreview.AllowUserToAddRows = false;
            this.dgvPreview.AllowUserToDeleteRows = false;
            this.dgvPreview.AllowUserToResizeRows = false;
            this.dgvPreview.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvPreview.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvPreview.Margin = new System.Windows.Forms.Padding(0);
            this.dgvPreview.Name = "dgvPreview";
            this.dgvPreview.ReadOnly = true;
            this.dgvPreview.RowHeadersVisible = false;
            this.dgvPreview.Size = new System.Drawing.Size(616, 340);
            this.dgvPreview.TabIndex = 0;
            //
            // lblPreviewNote
            //
            this.lblPreviewNote.AutoEllipsis = true;
            this.lblPreviewNote.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.lblPreviewNote.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblPreviewNote.Name = "lblPreviewNote";
            this.lblPreviewNote.Size = new System.Drawing.Size(400, 22);
            this.lblPreviewNote.TabIndex = 1;
            this.lblPreviewNote.UseMnemonic = false;
            //
            // rtbPreviewSql
            //
            this.rtbPreviewSql.BackColor = System.Drawing.Color.White;
            this.rtbPreviewSql.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.rtbPreviewSql.DetectUrls = false;
            this.rtbPreviewSql.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.rtbPreviewSql.Font = new System.Drawing.Font("Consolas", 8.25F);
            this.rtbPreviewSql.Margin = new System.Windows.Forms.Padding(0);
            this.rtbPreviewSql.Name = "rtbPreviewSql";
            this.rtbPreviewSql.ReadOnly = true;
            this.rtbPreviewSql.ScrollBars = System.Windows.Forms.RichTextBoxScrollBars.Vertical;
            this.rtbPreviewSql.Size = new System.Drawing.Size(616, 64);
            this.rtbPreviewSql.TabIndex = 2;
            this.rtbPreviewSql.TabStop = false;
            this.rtbPreviewSql.Text = "";
            //
            // tabPlan
            //
            this.tabPlan.Controls.Add(this.tlpPlan);
            this.tabPlan.Name = "tabPlan";
            this.tabPlan.Padding = new System.Windows.Forms.Padding(6);
            this.tabPlan.Size = new System.Drawing.Size(628, 442);
            this.tabPlan.TabIndex = 3;
            this.tabPlan.Text = "Files";
            this.tabPlan.UseVisualStyleBackColor = true;
            //
            // tlpPlan
            //
            this.tlpPlan.ColumnCount = 1;
            this.tlpPlan.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpPlan.Controls.Add(this.rtbPlan, 0, 0);
            this.tlpPlan.Controls.Add(this.dgvFiles, 0, 1);
            this.tlpPlan.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpPlan.Margin = new System.Windows.Forms.Padding(0);
            this.tlpPlan.Name = "tlpPlan";
            this.tlpPlan.RowCount = 2;
            this.tlpPlan.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 130F));
            this.tlpPlan.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpPlan.Size = new System.Drawing.Size(616, 430);
            this.tlpPlan.TabIndex = 0;
            //
            // rtbPlan
            //
            this.rtbPlan.BackColor = System.Drawing.Color.White;
            this.rtbPlan.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.rtbPlan.DetectUrls = false;
            this.rtbPlan.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rtbPlan.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.rtbPlan.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.rtbPlan.Name = "rtbPlan";
            this.rtbPlan.ReadOnly = true;
            this.rtbPlan.ScrollBars = System.Windows.Forms.RichTextBoxScrollBars.Vertical;
            this.rtbPlan.Size = new System.Drawing.Size(616, 124);
            this.rtbPlan.TabIndex = 0;
            this.rtbPlan.TabStop = false;
            this.rtbPlan.Text = "";
            //
            // dgvFiles
            //
            this.dgvFiles.AllowUserToAddRows = false;
            this.dgvFiles.AllowUserToDeleteRows = false;
            this.dgvFiles.AllowUserToResizeRows = false;
            this.dgvFiles.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvFiles.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colFileName,
            this.colFileKind,
            this.colFileTables,
            this.colFileExists});
            this.dgvFiles.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvFiles.Margin = new System.Windows.Forms.Padding(0);
            this.dgvFiles.MultiSelect = false;
            this.dgvFiles.Name = "dgvFiles";
            this.dgvFiles.RowHeadersVisible = false;
            this.dgvFiles.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvFiles.Size = new System.Drawing.Size(616, 300);
            this.dgvFiles.TabIndex = 1;
            this.dgvFiles.ReadOnly = true;
            this.dgvFiles.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.DgvFiles_CellFormatting);
            //
            // colFileName
            //
            this.colFileName.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colFileName.FillWeight = 130F;
            this.colFileName.MinimumWidth = 60;
            this.colFileName.HeaderText = "File";
            this.colFileName.Name = "colFileName";
            this.colFileName.ReadOnly = true;
            this.colFileName.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colFileKind
            //
            this.colFileKind.HeaderText = "Content";
            this.colFileKind.Name = "colFileKind";
            this.colFileKind.ReadOnly = true;
            this.colFileKind.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colFileKind.Width = 120;
            //
            // colFileTables
            //
            this.colFileTables.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colFileTables.FillWeight = 90F;
            this.colFileTables.MinimumWidth = 60;
            this.colFileTables.HeaderText = "Tables";
            this.colFileTables.Name = "colFileTables";
            this.colFileTables.ReadOnly = true;
            this.colFileTables.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colFileExists
            //
            this.colFileExists.HeaderText = "Exists";
            this.colFileExists.Name = "colFileExists";
            this.colFileExists.ReadOnly = true;
            this.colFileExists.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colFileExists.Width = 60;
            //
            // tabLog
            //
            this.tabLog.Controls.Add(this.rtbLog);
            this.tabLog.Name = "tabLog";
            this.tabLog.Padding = new System.Windows.Forms.Padding(6);
            this.tabLog.Size = new System.Drawing.Size(628, 442);
            this.tabLog.TabIndex = 4;
            this.tabLog.Text = "Export log";
            this.tabLog.UseVisualStyleBackColor = true;
            //
            // rtbLog
            //
            this.rtbLog.BackColor = System.Drawing.Color.White;
            this.rtbLog.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.rtbLog.DetectUrls = false;
            this.rtbLog.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rtbLog.Font = new System.Drawing.Font("Consolas", 8.25F);
            this.rtbLog.Name = "rtbLog";
            this.rtbLog.ReadOnly = true;
            this.rtbLog.Size = new System.Drawing.Size(616, 430);
            this.rtbLog.TabIndex = 0;
            this.rtbLog.Text = "";
            //
            // tabResults
            //
            this.tabResults.Controls.Add(this.dgvResults);
            this.tabResults.Controls.Add(this.flpResultActions);
            this.tabResults.Name = "tabResults";
            this.tabResults.Padding = new System.Windows.Forms.Padding(6);
            this.tabResults.Size = new System.Drawing.Size(628, 442);
            this.tabResults.TabIndex = 5;
            this.tabResults.Text = "Results";
            this.tabResults.UseVisualStyleBackColor = true;
            //
            // flpResultActions
            //
            this.flpResultActions.Controls.Add(this.btnOpenFolder);
            this.flpResultActions.Controls.Add(this.lblResultSummary);
            this.flpResultActions.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpResultActions.Margin = new System.Windows.Forms.Padding(0);
            this.flpResultActions.Name = "flpResultActions";
            this.flpResultActions.Size = new System.Drawing.Size(616, 38);
            this.flpResultActions.TabIndex = 0;
            this.flpResultActions.WrapContents = false;
            //
            // btnOpenFolder
            //
            this.btnOpenFolder.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnOpenFolder.Name = "btnOpenFolder";
            this.btnOpenFolder.Size = new System.Drawing.Size(104, 30);
            this.btnOpenFolder.TabIndex = 0;
            this.btnOpenFolder.Text = "&Open folder";
            this.btnOpenFolder.Click += new System.EventHandler(this.BtnOpenFolder_Click);
            //
            // lblResultSummary
            //
            this.lblResultSummary.AutoSize = true;
            this.lblResultSummary.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblResultSummary.Margin = new System.Windows.Forms.Padding(6, 8, 0, 0);
            this.lblResultSummary.Name = "lblResultSummary";
            this.lblResultSummary.TabIndex = 1;
            this.lblResultSummary.UseMnemonic = false;
            //
            // dgvResults
            //
            this.dgvResults.AllowUserToAddRows = false;
            this.dgvResults.AllowUserToDeleteRows = false;
            this.dgvResults.AllowUserToResizeRows = false;
            this.dgvResults.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvResults.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colResTable,
            this.colResStatus,
            this.colResRows,
            this.colResFilter,
            this.colResFiles,
            this.colResMessage});
            this.dgvResults.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvResults.Margin = new System.Windows.Forms.Padding(0);
            this.dgvResults.MultiSelect = false;
            this.dgvResults.Name = "dgvResults";
            this.dgvResults.RowHeadersVisible = false;
            this.dgvResults.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvResults.Size = new System.Drawing.Size(616, 392);
            this.dgvResults.TabIndex = 1;
            this.dgvResults.ReadOnly = true;
            this.dgvResults.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.DgvResults_CellFormatting);
            //
            // colResTable
            //
            this.colResTable.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colResTable.FillWeight = 90F;
            this.colResTable.MinimumWidth = 60;
            this.colResTable.HeaderText = "Table";
            this.colResTable.Name = "colResTable";
            this.colResTable.ReadOnly = true;
            this.colResTable.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colResStatus
            //
            this.colResStatus.HeaderText = "Status";
            this.colResStatus.Name = "colResStatus";
            this.colResStatus.ReadOnly = true;
            this.colResStatus.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colResStatus.Width = 120;
            //
            // colResRows
            //
            this.colResRows.HeaderText = "Rows";
            this.colResRows.Name = "colResRows";
            this.colResRows.ReadOnly = true;
            this.colResRows.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colResRows.Width = 76;
            //
            // colResFilter
            //
            this.colResFilter.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colResFilter.FillWeight = 80F;
            this.colResFilter.MinimumWidth = 60;
            this.colResFilter.HeaderText = "Filter";
            this.colResFilter.Name = "colResFilter";
            this.colResFilter.ReadOnly = true;
            this.colResFilter.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colResFiles
            //
            this.colResFiles.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colResFiles.FillWeight = 110F;
            this.colResFiles.MinimumWidth = 60;
            this.colResFiles.HeaderText = "Files";
            this.colResFiles.Name = "colResFiles";
            this.colResFiles.ReadOnly = true;
            this.colResFiles.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colResMessage
            //
            this.colResMessage.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colResMessage.FillWeight = 110F;
            this.colResMessage.MinimumWidth = 60;
            this.colResMessage.HeaderText = "Message";
            this.colResMessage.Name = "colResMessage";
            this.colResMessage.ReadOnly = true;
            this.colResMessage.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // tabHistory
            //
            this.tabHistory.Controls.Add(this.dgvHistory);
            this.tabHistory.Controls.Add(this.flpHistoryActions);
            this.tabHistory.Controls.Add(this.lblHistoryNote);
            this.tabHistory.Name = "tabHistory";
            this.tabHistory.Padding = new System.Windows.Forms.Padding(6);
            this.tabHistory.Size = new System.Drawing.Size(628, 442);
            this.tabHistory.TabIndex = 6;
            this.tabHistory.Text = "Export history";
            this.tabHistory.UseVisualStyleBackColor = true;
            //
            // flpHistoryActions
            //
            this.flpHistoryActions.Controls.Add(this.lblHistoryFilter);
            this.flpHistoryActions.Controls.Add(this.txtHistoryFilter);
            this.flpHistoryActions.Controls.Add(this.btnHistoryRefresh);
            this.flpHistoryActions.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpHistoryActions.Margin = new System.Windows.Forms.Padding(0);
            this.flpHistoryActions.Name = "flpHistoryActions";
            this.flpHistoryActions.Size = new System.Drawing.Size(616, 36);
            this.flpHistoryActions.TabIndex = 0;
            this.flpHistoryActions.WrapContents = false;
            //
            // lblHistoryFilter
            //
            this.lblHistoryFilter.AutoSize = true;
            this.lblHistoryFilter.Margin = new System.Windows.Forms.Padding(0, 9, 6, 0);
            this.lblHistoryFilter.Name = "lblHistoryFilter";
            this.lblHistoryFilter.TabIndex = 0;
            this.lblHistoryFilter.Text = "Search";
            //
            // txtHistoryFilter
            //
            this.txtHistoryFilter.Margin = new System.Windows.Forms.Padding(0, 5, 6, 0);
            this.txtHistoryFilter.MaxLength = 200;
            this.txtHistoryFilter.Name = "txtHistoryFilter";
            this.txtHistoryFilter.Size = new System.Drawing.Size(200, 23);
            this.txtHistoryFilter.TabIndex = 1;
            this.txtHistoryFilter.KeyDown += new System.Windows.Forms.KeyEventHandler(this.TxtHistoryFilter_KeyDown);
            //
            // btnHistoryRefresh
            //
            this.btnHistoryRefresh.Margin = new System.Windows.Forms.Padding(0, 2, 0, 0);
            this.btnHistoryRefresh.Name = "btnHistoryRefresh";
            this.btnHistoryRefresh.Size = new System.Drawing.Size(86, 30);
            this.btnHistoryRefresh.TabIndex = 2;
            this.btnHistoryRefresh.Text = "Searc&h";
            this.btnHistoryRefresh.Click += new System.EventHandler(this.BtnHistoryRefresh_Click);
            //
            // dgvHistory
            //
            this.dgvHistory.AllowUserToAddRows = false;
            this.dgvHistory.AllowUserToDeleteRows = false;
            this.dgvHistory.AllowUserToResizeRows = false;
            this.dgvHistory.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvHistory.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colHistStarted,
            this.colHistTable,
            this.colHistFile,
            this.colHistFormat,
            this.colHistContent,
            this.colHistStatus,
            this.colHistRows});
            this.dgvHistory.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvHistory.Margin = new System.Windows.Forms.Padding(0);
            this.dgvHistory.MultiSelect = false;
            this.dgvHistory.Name = "dgvHistory";
            this.dgvHistory.RowHeadersVisible = false;
            this.dgvHistory.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvHistory.Size = new System.Drawing.Size(616, 372);
            this.dgvHistory.TabIndex = 1;
            this.dgvHistory.ReadOnly = true;
            this.dgvHistory.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.DgvHistory_CellFormatting);
            this.dgvHistory.CellDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.DgvHistory_CellDoubleClick);
            //
            // colHistStarted
            //
            this.colHistStarted.HeaderText = "Started";
            this.colHistStarted.Name = "colHistStarted";
            this.colHistStarted.ReadOnly = true;
            this.colHistStarted.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistStarted.Width = 108;
            //
            // colHistTable
            //
            this.colHistTable.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colHistTable.FillWeight = 90F;
            this.colHistTable.MinimumWidth = 60;
            this.colHistTable.HeaderText = "Table";
            this.colHistTable.Name = "colHistTable";
            this.colHistTable.ReadOnly = true;
            this.colHistTable.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colHistFile
            //
            this.colHistFile.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colHistFile.FillWeight = 110F;
            this.colHistFile.MinimumWidth = 60;
            this.colHistFile.HeaderText = "File";
            this.colHistFile.Name = "colHistFile";
            this.colHistFile.ReadOnly = true;
            this.colHistFile.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colHistFormat
            //
            this.colHistFormat.HeaderText = "Format";
            this.colHistFormat.Name = "colHistFormat";
            this.colHistFormat.ReadOnly = true;
            this.colHistFormat.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistFormat.Width = 56;
            //
            // colHistContent
            //
            this.colHistContent.HeaderText = "Content";
            this.colHistContent.Name = "colHistContent";
            this.colHistContent.ReadOnly = true;
            this.colHistContent.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistContent.Width = 96;
            //
            // colHistStatus
            //
            this.colHistStatus.HeaderText = "Status";
            this.colHistStatus.Name = "colHistStatus";
            this.colHistStatus.ReadOnly = true;
            this.colHistStatus.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistStatus.Width = 104;
            //
            // colHistRows
            //
            this.colHistRows.HeaderText = "Rows";
            this.colHistRows.Name = "colHistRows";
            this.colHistRows.ReadOnly = true;
            this.colHistRows.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistRows.Width = 64;
            //
            // lblHistoryNote
            //
            this.lblHistoryNote.AutoEllipsis = true;
            this.lblHistoryNote.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.lblHistoryNote.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblHistoryNote.Name = "lblHistoryNote";
            this.lblHistoryNote.Size = new System.Drawing.Size(400, 22);
            this.lblHistoryNote.TabIndex = 2;
            this.lblHistoryNote.UseMnemonic = false;
            //
            // tlpProgress
            //
            this.tlpProgress.ColumnCount = 2;
            this.tlpProgress.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 160F));
            this.tlpProgress.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpProgress.Controls.Add(this.pbExport, 0, 0);
            this.tlpProgress.Controls.Add(this.lblProgress, 1, 0);
            this.tlpProgress.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpProgress.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.tlpProgress.Name = "tlpProgress";
            this.tlpProgress.RowCount = 1;
            this.tlpProgress.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpProgress.Size = new System.Drawing.Size(636, 28);
            this.tlpProgress.TabIndex = 2;
            //
            // pbExport
            //
            this.pbExport.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.pbExport.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.pbExport.Name = "pbExport";
            this.pbExport.Size = new System.Drawing.Size(150, 18);
            this.pbExport.TabIndex = 0;
            this.pbExport.Visible = false;
            //
            // lblProgress
            //
            this.lblProgress.AutoEllipsis = true;
            this.lblProgress.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblProgress.Margin = new System.Windows.Forms.Padding(0);
            this.lblProgress.Name = "lblProgress";
            this.lblProgress.Size = new System.Drawing.Size(468, 24);
            this.lblProgress.TabIndex = 1;
            this.lblProgress.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblProgress.UseMnemonic = false;
            //
            // flpActions
            //
            this.flpActions.Controls.Add(this.btnPreview);
            this.flpActions.Controls.Add(this.btnCount);
            this.flpActions.Controls.Add(this.btnCheck);
            this.flpActions.Controls.Add(this.btnExport);
            this.flpActions.Controls.Add(this.btnCancel);
            this.flpActions.Controls.Add(this.btnReport);
            this.flpActions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpActions.Margin = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.flpActions.Name = "flpActions";
            this.flpActions.Size = new System.Drawing.Size(636, 46);
            this.flpActions.TabIndex = 3;
            this.flpActions.WrapContents = false;
            //
            // btnPreview
            //
            this.btnPreview.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnPreview.Name = "btnPreview";
            this.btnPreview.Size = new System.Drawing.Size(88, 34);
            this.btnPreview.TabIndex = 0;
            this.btnPreview.Text = "Pre&view";
            this.btnPreview.Click += new System.EventHandler(this.BtnPreview_Click);
            //
            // btnCount
            //
            this.btnCount.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnCount.Name = "btnCount";
            this.btnCount.Size = new System.Drawing.Size(96, 34);
            this.btnCount.TabIndex = 1;
            this.btnCount.Text = "Co&unt rows";
            this.btnCount.Click += new System.EventHandler(this.BtnCount_Click);
            //
            // btnCheck
            //
            this.btnCheck.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnCheck.Name = "btnCheck";
            this.btnCheck.Size = new System.Drawing.Size(80, 34);
            this.btnCheck.TabIndex = 2;
            this.btnCheck.Text = "Chec&k";
            this.btnCheck.Click += new System.EventHandler(this.BtnCheck_Click);
            //
            // btnExport
            //
            this.btnExport.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnExport.Name = "btnExport";
            this.btnExport.Size = new System.Drawing.Size(104, 34);
            this.btnExport.TabIndex = 3;
            this.btnExport.Text = "&Export";
            this.btnExport.Click += new System.EventHandler(this.BtnExport_Click);
            //
            // btnCancel
            //
            this.btnCancel.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(76, 34);
            this.btnCancel.TabIndex = 4;
            this.btnCancel.Text = "&Cancel";
            this.btnCancel.Click += new System.EventHandler(this.BtnCancel_Click);
            //
            // btnReport
            //
            this.btnReport.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnReport.Name = "btnReport";
            this.btnReport.Size = new System.Drawing.Size(92, 34);
            this.btnReport.TabIndex = 5;
            this.btnReport.Text = "Re&port...";
            this.btnReport.Click += new System.EventHandler(this.BtnReport_Click);
            //
            // folderDialog
            //
            this.folderDialog.Description = "Choose the folder to export to";
            //
            // saveFileDialog
            //
            this.saveFileDialog.Filter = "PDF report (*.pdf)|*.pdf|Excel workbook (*.xlsx)|*.xlsx|CSV file (*.csv)|*.csv|Text file (*.txt)|*.txt";
            this.saveFileDialog.Title = "Export the export report";
            //
            // DataExportForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.ClientSize = new System.Drawing.Size(1108, 760);
            this.Controls.Add(this.tlpRoot);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "DataExportForm";
            this.Text = "Data Export";
            ((System.ComponentModel.ISupportInitialize)(this.dgvColumns)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvFilters)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSort)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPreview)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvFiles)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvResults)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvHistory)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudRowsPerInsert)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudStatements)).EndInit();
            this.flpActions.ResumeLayout(false);
            this.flpActions.PerformLayout();
            this.tlpProgress.ResumeLayout(false);
            this.tlpProgress.PerformLayout();
            this.flpHistoryActions.ResumeLayout(false);
            this.flpHistoryActions.PerformLayout();
            this.tabHistory.ResumeLayout(false);
            this.tabHistory.PerformLayout();
            this.flpResultActions.ResumeLayout(false);
            this.flpResultActions.PerformLayout();
            this.tabResults.ResumeLayout(false);
            this.tabResults.PerformLayout();
            this.tabLog.ResumeLayout(false);
            this.tabLog.PerformLayout();
            this.tlpPlan.ResumeLayout(false);
            this.tlpPlan.PerformLayout();
            this.tabPlan.ResumeLayout(false);
            this.tabPlan.PerformLayout();
            this.tabPreview.ResumeLayout(false);
            this.tabPreview.PerformLayout();
            this.flpFilterActions.ResumeLayout(false);
            this.flpFilterActions.PerformLayout();
            this.tlpFilters.ResumeLayout(false);
            this.tlpFilters.PerformLayout();
            this.tabFilters.ResumeLayout(false);
            this.tabFilters.PerformLayout();
            this.flpColumnActions.ResumeLayout(false);
            this.flpColumnActions.PerformLayout();
            this.tabColumns.ResumeLayout(false);
            this.tabColumns.PerformLayout();
            this.tabWork.ResumeLayout(false);
            this.tabWork.PerformLayout();
            this.tlpWork.ResumeLayout(false);
            this.tlpWork.PerformLayout();
            this.cardWork.ResumeLayout(false);
            this.cardWork.PerformLayout();
            this.flpFormatOptions.ResumeLayout(false);
            this.flpFormatOptions.PerformLayout();
            this.flpFiles.ResumeLayout(false);
            this.flpFiles.PerformLayout();
            this.tlpFolder.ResumeLayout(false);
            this.tlpFolder.PerformLayout();
            this.tlpOptions.ResumeLayout(false);
            this.tlpOptions.PerformLayout();
            this.cardOptions.ResumeLayout(false);
            this.cardOptions.PerformLayout();
            this.flpTableActions.ResumeLayout(false);
            this.flpTableActions.PerformLayout();
            this.tlpFind.ResumeLayout(false);
            this.tlpFind.PerformLayout();
            this.tlpSource.ResumeLayout(false);
            this.tlpSource.PerformLayout();
            this.cardSource.ResumeLayout(false);
            this.cardSource.PerformLayout();
            this.tlpLeft.ResumeLayout(false);
            this.tlpLeft.PerformLayout();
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
        private DatabaseBackupRestoreTool.UI.Controls.StatusBadge badgeTarget;
        private System.Windows.Forms.Panel pnlBannerText;
        private System.Windows.Forms.Label lblBannerDetail;
        private System.Windows.Forms.Label lblBannerTitle;
        private System.Windows.Forms.FlowLayoutPanel flpBannerActions;
        private System.Windows.Forms.Button btnRefresh;
        private System.Windows.Forms.TableLayoutPanel tlpMain;
        private System.Windows.Forms.TableLayoutPanel tlpLeft;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardSource;
        private System.Windows.Forms.TableLayoutPanel tlpSource;
        private System.Windows.Forms.Label lblSourceTitle;
        private System.Windows.Forms.Label lblDatabase;
        private System.Windows.Forms.ComboBox cboDatabase;
        private System.Windows.Forms.Label lblSchema;
        private System.Windows.Forms.TableLayoutPanel tlpFind;
        private System.Windows.Forms.ComboBox cboSchema;
        private System.Windows.Forms.TextBox txtSearch;
        private System.Windows.Forms.CheckedListBox clbTables;
        private System.Windows.Forms.FlowLayoutPanel flpTableActions;
        private System.Windows.Forms.Button btnSelectAll;
        private System.Windows.Forms.Button btnSelectNone;
        private System.Windows.Forms.Label lblTablesInfo;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardOptions;
        private System.Windows.Forms.TableLayoutPanel tlpOptions;
        private System.Windows.Forms.Label lblOptionsTitle;
        private System.Windows.Forms.Label lblFormat;
        private System.Windows.Forms.ComboBox cboFormat;
        private System.Windows.Forms.Label lblContent;
        private System.Windows.Forms.ComboBox cboContent;
        private System.Windows.Forms.Label lblFolder;
        private System.Windows.Forms.TableLayoutPanel tlpFolder;
        private System.Windows.Forms.TextBox txtFolder;
        private System.Windows.Forms.Button btnFolder;
        private System.Windows.Forms.Label lblFiles;
        private System.Windows.Forms.FlowLayoutPanel flpFiles;
        private System.Windows.Forms.CheckBox chkSingleFile;
        private System.Windows.Forms.CheckBox chkOverwrite;
        private System.Windows.Forms.Label lblFormatOptions;
        private System.Windows.Forms.FlowLayoutPanel flpFormatOptions;
        private System.Windows.Forms.CheckBox chkHeaders;
        private System.Windows.Forms.CheckBox chkIndented;
        private System.Windows.Forms.CheckBox chkProtectFormulas;
        private System.Windows.Forms.CheckBox chkKeepIdentity;
        private System.Windows.Forms.Label lblDelimiter;
        private System.Windows.Forms.ComboBox cboDelimiter;
        private System.Windows.Forms.Label lblEncoding;
        private System.Windows.Forms.ComboBox cboEncoding;
        private System.Windows.Forms.Label lblNullText;
        private System.Windows.Forms.TextBox txtNullText;
        private System.Windows.Forms.Label lblRowsPerInsert;
        private System.Windows.Forms.NumericUpDown nudRowsPerInsert;
        private System.Windows.Forms.Label lblStatements;
        private System.Windows.Forms.NumericUpDown nudStatements;
        private System.Windows.Forms.Label lblOptionsNote;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardWork;
        private System.Windows.Forms.TableLayoutPanel tlpWork;
        private System.Windows.Forms.Label lblWorkTitle;
        private System.Windows.Forms.Label lblCurrentTable;
        private System.Windows.Forms.TabControl tabWork;
        private System.Windows.Forms.TabPage tabColumns;
        private System.Windows.Forms.DataGridView dgvColumns;
        private System.Windows.Forms.FlowLayoutPanel flpColumnActions;
        private System.Windows.Forms.Button btnColumnsAll;
        private System.Windows.Forms.Button btnColumnsNone;
        private System.Windows.Forms.Label lblColumnsNote;
        private System.Windows.Forms.DataGridViewCheckBoxColumn colColExport;
        private System.Windows.Forms.DataGridViewTextBoxColumn colColName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colColType;
        private System.Windows.Forms.DataGridViewTextBoxColumn colColNotes;
        private System.Windows.Forms.TabPage tabFilters;
        private System.Windows.Forms.TableLayoutPanel tlpFilters;
        private System.Windows.Forms.FlowLayoutPanel flpFilterActions;
        private System.Windows.Forms.Label lblMatch;
        private System.Windows.Forms.ComboBox cboMatch;
        private System.Windows.Forms.Button btnClearFilters;
        private System.Windows.Forms.Label lblFilterNote;
        private System.Windows.Forms.DataGridView dgvFilters;
        private System.Windows.Forms.Label lblSort;
        private System.Windows.Forms.DataGridView dgvSort;
        private System.Windows.Forms.DataGridViewComboBoxColumn colFilterColumn;
        private System.Windows.Forms.DataGridViewComboBoxColumn colFilterOperator;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFilterValue;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFilterValue2;
        private System.Windows.Forms.DataGridViewComboBoxColumn colSortColumn;
        private System.Windows.Forms.DataGridViewComboBoxColumn colSortDirection;
        private System.Windows.Forms.TabPage tabPreview;
        private System.Windows.Forms.DataGridView dgvPreview;
        private System.Windows.Forms.Label lblPreviewNote;
        private System.Windows.Forms.RichTextBox rtbPreviewSql;
        private System.Windows.Forms.TabPage tabPlan;
        private System.Windows.Forms.TableLayoutPanel tlpPlan;
        private System.Windows.Forms.RichTextBox rtbPlan;
        private System.Windows.Forms.DataGridView dgvFiles;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFileName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFileKind;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFileTables;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFileExists;
        private System.Windows.Forms.TabPage tabLog;
        private System.Windows.Forms.RichTextBox rtbLog;
        private System.Windows.Forms.TabPage tabResults;
        private System.Windows.Forms.DataGridView dgvResults;
        private System.Windows.Forms.FlowLayoutPanel flpResultActions;
        private System.Windows.Forms.Button btnOpenFolder;
        private System.Windows.Forms.Label lblResultSummary;
        private System.Windows.Forms.DataGridViewTextBoxColumn colResTable;
        private System.Windows.Forms.DataGridViewTextBoxColumn colResStatus;
        private System.Windows.Forms.DataGridViewTextBoxColumn colResRows;
        private System.Windows.Forms.DataGridViewTextBoxColumn colResFilter;
        private System.Windows.Forms.DataGridViewTextBoxColumn colResFiles;
        private System.Windows.Forms.DataGridViewTextBoxColumn colResMessage;
        private System.Windows.Forms.TabPage tabHistory;
        private System.Windows.Forms.DataGridView dgvHistory;
        private System.Windows.Forms.FlowLayoutPanel flpHistoryActions;
        private System.Windows.Forms.Label lblHistoryFilter;
        private System.Windows.Forms.TextBox txtHistoryFilter;
        private System.Windows.Forms.Button btnHistoryRefresh;
        private System.Windows.Forms.Label lblHistoryNote;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistStarted;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistTable;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistFile;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistFormat;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistContent;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistStatus;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistRows;
        private System.Windows.Forms.TableLayoutPanel tlpProgress;
        private System.Windows.Forms.ProgressBar pbExport;
        private System.Windows.Forms.Label lblProgress;
        private System.Windows.Forms.FlowLayoutPanel flpActions;
        private System.Windows.Forms.Button btnPreview;
        private System.Windows.Forms.Button btnCount;
        private System.Windows.Forms.Button btnCheck;
        private System.Windows.Forms.Button btnExport;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.Button btnReport;
        private System.Windows.Forms.ToolTip toolTip;
        private System.Windows.Forms.FolderBrowserDialog folderDialog;
        private System.Windows.Forms.SaveFileDialog saveFileDialog;
    }
}
