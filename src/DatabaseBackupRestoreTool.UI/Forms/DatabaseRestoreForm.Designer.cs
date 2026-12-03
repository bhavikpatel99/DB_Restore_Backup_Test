namespace DatabaseBackupRestoreTool.UI.Forms
{
    partial class DatabaseRestoreForm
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
            this.lblFile = new System.Windows.Forms.Label();
            this.tlpFile = new System.Windows.Forms.TableLayoutPanel();
            this.txtBackupFile = new System.Windows.Forms.TextBox();
            this.btnRead = new System.Windows.Forms.Button();
            this.flpSourceActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnChoose = new System.Windows.Forms.Button();
            this.btnBrowse = new System.Windows.Forms.Button();
            this.btnVerify = new System.Windows.Forms.Button();
            this.dgvSets = new System.Windows.Forms.DataGridView();
            this.colSetPosition = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colSetType = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colSetDatabase = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colSetFinished = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colSetSize = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.lblSetDetails = new System.Windows.Forms.Label();
            this.lblVerifyResult = new System.Windows.Forms.Label();
            this.cardActivity = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tabActivity = new System.Windows.Forms.TabControl();
            this.tabLog = new System.Windows.Forms.TabPage();
            this.rtbLog = new System.Windows.Forms.RichTextBox();
            this.tabHistory = new System.Windows.Forms.TabPage();
            this.dgvHistory = new System.Windows.Forms.DataGridView();
            this.lblHistoryNote = new System.Windows.Forms.Label();
            this.colHistStarted = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistTarget = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistType = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistVerified = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistSource = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistBy = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.cardTarget = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpTarget = new System.Windows.Forms.TableLayoutPanel();
            this.lblTargetTitle = new System.Windows.Forms.Label();
            this.lblTarget = new System.Windows.Forms.Label();
            this.tlpTargetInput = new System.Windows.Forms.TableLayoutPanel();
            this.cboTarget = new System.Windows.Forms.ComboBox();
            this.btnTestName = new System.Windows.Forms.Button();
            this.lblTargetInfo = new System.Windows.Forms.Label();
            this.dgvFiles = new System.Windows.Forms.DataGridView();
            this.colFileLogical = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colFileType = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colFilePath = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colFileSize = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.lblOptions = new System.Windows.Forms.Label();
            this.flpOptions = new System.Windows.Forms.FlowLayoutPanel();
            this.chkRecovery = new System.Windows.Forms.CheckBox();
            this.chkChecksum = new System.Windows.Forms.CheckBox();
            this.chkCheckDb = new System.Windows.Forms.CheckBox();
            this.chkDisconnect = new System.Windows.Forms.CheckBox();
            this.chkSafetyBackup = new System.Windows.Forms.CheckBox();
            this.lblSafetyFolder = new System.Windows.Forms.Label();
            this.txtSafetyFolder = new System.Windows.Forms.TextBox();
            this.rtbChecks = new System.Windows.Forms.RichTextBox();
            this.tlpConfirm = new System.Windows.Forms.TableLayoutPanel();
            this.chkConfirmReplace = new System.Windows.Forms.CheckBox();
            this.lblTypeName = new System.Windows.Forms.Label();
            this.txtTypedName = new System.Windows.Forms.TextBox();
            this.chkAuthorizeProduction = new System.Windows.Forms.CheckBox();
            this.flpStart = new System.Windows.Forms.FlowLayoutPanel();
            this.btnStart = new System.Windows.Forms.Button();
            this.btnCancel = new System.Windows.Forms.Button();
            this.pbRestore = new System.Windows.Forms.ProgressBar();
            this.lblProgress = new System.Windows.Forms.Label();
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.checkTimer = new System.Windows.Forms.Timer(this.components);
            this.tlpRoot.SuspendLayout();
            this.cardBanner.SuspendLayout();
            this.tlpBanner.SuspendLayout();
            this.pnlBannerText.SuspendLayout();
            this.flpBannerActions.SuspendLayout();
            this.tlpMain.SuspendLayout();
            this.tlpLeft.SuspendLayout();
            this.cardSource.SuspendLayout();
            this.tlpSource.SuspendLayout();
            this.tlpFile.SuspendLayout();
            this.flpSourceActions.SuspendLayout();
            this.cardActivity.SuspendLayout();
            this.tabActivity.SuspendLayout();
            this.tabLog.SuspendLayout();
            this.tabHistory.SuspendLayout();
            this.cardTarget.SuspendLayout();
            this.tlpTarget.SuspendLayout();
            this.tlpTargetInput.SuspendLayout();
            this.flpOptions.SuspendLayout();
            this.tlpConfirm.SuspendLayout();
            this.flpStart.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSets)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvHistory)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvFiles)).BeginInit();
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
            this.tlpMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 46F));
            this.tlpMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 54F));
            this.tlpMain.Controls.Add(this.tlpLeft, 0, 0);
            this.tlpMain.Controls.Add(this.cardTarget, 1, 0);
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
            this.tlpLeft.Controls.Add(this.cardActivity, 0, 1);
            this.tlpLeft.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpLeft.Margin = new System.Windows.Forms.Padding(0, 0, 12, 0);
            this.tlpLeft.Name = "tlpLeft";
            this.tlpLeft.RowCount = 2;
            this.tlpLeft.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 58F));
            this.tlpLeft.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 42F));
            this.tlpLeft.Size = new System.Drawing.Size(475, 646);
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
            this.cardSource.Size = new System.Drawing.Size(475, 366);
            this.cardSource.TabIndex = 0;
            //
            // lblSourceTitle
            //
            this.lblSourceTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblSourceTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblSourceTitle.Name = "lblSourceTitle";
            this.lblSourceTitle.Size = new System.Drawing.Size(443, 30);
            this.lblSourceTitle.TabIndex = 0;
            this.lblSourceTitle.Text = "1. Backup file";
            this.lblSourceTitle.UseMnemonic = false;
            //
            // tlpSource
            //
            this.tlpSource.BackColor = System.Drawing.Color.White;
            this.tlpSource.ColumnCount = 2;
            this.tlpSource.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 96F));
            this.tlpSource.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpSource.Controls.Add(this.lblFile, 0, 0);
            this.tlpSource.Controls.Add(this.tlpFile, 1, 0);
            this.tlpSource.Controls.Add(this.flpSourceActions, 0, 1);
            this.tlpSource.SetColumnSpan(this.flpSourceActions, 2);
            this.tlpSource.Controls.Add(this.dgvSets, 0, 2);
            this.tlpSource.SetColumnSpan(this.dgvSets, 2);
            this.tlpSource.Controls.Add(this.lblSetDetails, 0, 3);
            this.tlpSource.SetColumnSpan(this.lblSetDetails, 2);
            this.tlpSource.Controls.Add(this.lblVerifyResult, 0, 4);
            this.tlpSource.SetColumnSpan(this.lblVerifyResult, 2);
            this.tlpSource.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpSource.Margin = new System.Windows.Forms.Padding(0);
            this.tlpSource.Name = "tlpSource";
            this.tlpSource.RowCount = 5;
            this.tlpSource.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.tlpSource.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 38F));
            this.tlpSource.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpSource.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 58F));
            this.tlpSource.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 22F));
            this.tlpSource.Size = new System.Drawing.Size(443, 316);
            this.tlpSource.TabIndex = 1;
            //
            // lblFile
            //
            this.lblFile.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblFile.AutoSize = true;
            this.lblFile.Name = "lblFile";
            this.lblFile.TabIndex = 0;
            this.lblFile.Text = "File on server";
            //
            // tlpFile
            //
            this.tlpFile.ColumnCount = 2;
            this.tlpFile.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFile.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpFile.Controls.Add(this.txtBackupFile, 0, 0);
            this.tlpFile.Controls.Add(this.btnRead, 1, 0);
            this.tlpFile.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpFile.Margin = new System.Windows.Forms.Padding(0);
            this.tlpFile.Name = "tlpFile";
            this.tlpFile.RowCount = 1;
            this.tlpFile.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFile.Size = new System.Drawing.Size(347, 34);
            this.tlpFile.TabIndex = 1;
            //
            // txtBackupFile
            //
            this.txtBackupFile.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.txtBackupFile.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.txtBackupFile.MaxLength = 259;
            this.txtBackupFile.Name = "txtBackupFile";
            this.txtBackupFile.Size = new System.Drawing.Size(260, 23);
            this.txtBackupFile.TabIndex = 0;
            this.txtBackupFile.TextChanged += new System.EventHandler(this.TxtBackupFile_TextChanged);
            this.txtBackupFile.KeyDown += new System.Windows.Forms.KeyEventHandler(this.TxtBackupFile_KeyDown);
            //
            // btnRead
            //
            this.btnRead.Margin = new System.Windows.Forms.Padding(0);
            this.btnRead.Name = "btnRead";
            this.btnRead.Size = new System.Drawing.Size(70, 28);
            this.btnRead.TabIndex = 1;
            this.btnRead.Text = "R&ead";
            this.btnRead.Click += new System.EventHandler(this.BtnRead_Click);
            //
            // flpSourceActions
            //
            this.flpSourceActions.Controls.Add(this.btnChoose);
            this.flpSourceActions.Controls.Add(this.btnBrowse);
            this.flpSourceActions.Controls.Add(this.btnVerify);
            this.flpSourceActions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpSourceActions.Margin = new System.Windows.Forms.Padding(0, 2, 0, 0);
            this.flpSourceActions.Name = "flpSourceActions";
            this.flpSourceActions.Size = new System.Drawing.Size(443, 38);
            this.flpSourceActions.TabIndex = 2;
            this.flpSourceActions.WrapContents = false;
            //
            // btnChoose
            //
            this.btnChoose.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnChoose.Name = "btnChoose";
            this.btnChoose.Size = new System.Drawing.Size(136, 30);
            this.btnChoose.TabIndex = 0;
            this.btnChoose.Text = "From backup &list...";
            this.btnChoose.Click += new System.EventHandler(this.BtnChoose_Click);
            //
            // btnBrowse
            //
            this.btnBrowse.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnBrowse.Name = "btnBrowse";
            this.btnBrowse.Size = new System.Drawing.Size(86, 30);
            this.btnBrowse.TabIndex = 1;
            this.btnBrowse.Text = "&Browse...";
            this.btnBrowse.Click += new System.EventHandler(this.BtnBrowse_Click);
            //
            // btnVerify
            //
            this.btnVerify.Margin = new System.Windows.Forms.Padding(0);
            this.btnVerify.Name = "btnVerify";
            this.btnVerify.Size = new System.Drawing.Size(112, 30);
            this.btnVerify.TabIndex = 2;
            this.btnVerify.Text = "&Verify backup";
            this.btnVerify.Click += new System.EventHandler(this.BtnVerify_Click);
            //
            // dgvSets
            //
            this.dgvSets.AllowUserToAddRows = false;
            this.dgvSets.AllowUserToDeleteRows = false;
            this.dgvSets.AllowUserToResizeRows = false;
            this.dgvSets.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvSets.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colSetPosition,
            this.colSetType,
            this.colSetDatabase,
            this.colSetFinished,
            this.colSetSize});
            this.dgvSets.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvSets.Margin = new System.Windows.Forms.Padding(0);
            this.dgvSets.MultiSelect = false;
            this.dgvSets.Name = "dgvSets";
            this.dgvSets.RowHeadersVisible = false;
            this.dgvSets.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvSets.Size = new System.Drawing.Size(443, 150);
            this.dgvSets.TabIndex = 3;
            this.dgvSets.ReadOnly = true;
            this.dgvSets.SelectionChanged += new System.EventHandler(this.DgvSets_SelectionChanged);
            //
            // colSetPosition
            //
            this.colSetPosition.HeaderText = "#";
            this.colSetPosition.Name = "colSetPosition";
            this.colSetPosition.ReadOnly = true;
            this.colSetPosition.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colSetPosition.Width = 28;
            //
            // colSetType
            //
            this.colSetType.HeaderText = "Type";
            this.colSetType.Name = "colSetType";
            this.colSetType.ReadOnly = true;
            this.colSetType.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colSetType.Width = 100;
            //
            // colSetDatabase
            //
            this.colSetDatabase.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colSetDatabase.FillWeight = 100F;
            this.colSetDatabase.MinimumWidth = 60;
            this.colSetDatabase.HeaderText = "Database";
            this.colSetDatabase.Name = "colSetDatabase";
            this.colSetDatabase.ReadOnly = true;
            this.colSetDatabase.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colSetFinished
            //
            this.colSetFinished.HeaderText = "Finished";
            this.colSetFinished.Name = "colSetFinished";
            this.colSetFinished.ReadOnly = true;
            this.colSetFinished.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colSetFinished.Width = 124;
            //
            // colSetSize
            //
            this.colSetSize.HeaderText = "Size";
            this.colSetSize.Name = "colSetSize";
            this.colSetSize.ReadOnly = true;
            this.colSetSize.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colSetSize.Width = 80;
            //
            // lblSetDetails
            //
            this.lblSetDetails.AutoEllipsis = true;
            this.lblSetDetails.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblSetDetails.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblSetDetails.Name = "lblSetDetails";
            this.lblSetDetails.Size = new System.Drawing.Size(400, 58);
            this.lblSetDetails.TabIndex = 4;
            this.lblSetDetails.UseMnemonic = false;
            this.lblSetDetails.AutoEllipsis = false;
            //
            // lblVerifyResult
            //
            this.lblVerifyResult.AutoEllipsis = true;
            this.lblVerifyResult.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblVerifyResult.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblVerifyResult.Name = "lblVerifyResult";
            this.lblVerifyResult.Size = new System.Drawing.Size(400, 22);
            this.lblVerifyResult.TabIndex = 5;
            this.lblVerifyResult.UseMnemonic = false;
            //
            // cardActivity
            //
            this.cardActivity.Controls.Add(this.tabActivity);
            this.cardActivity.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardActivity.Margin = new System.Windows.Forms.Padding(0);
            this.cardActivity.Name = "cardActivity";
            this.cardActivity.Padding = new System.Windows.Forms.Padding(12, 10, 12, 10);
            this.cardActivity.Size = new System.Drawing.Size(475, 268);
            this.cardActivity.TabIndex = 1;
            //
            // tabActivity
            //
            this.tabActivity.Controls.Add(this.tabLog);
            this.tabActivity.Controls.Add(this.tabHistory);
            this.tabActivity.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabActivity.Name = "tabActivity";
            this.tabActivity.SelectedIndex = 0;
            this.tabActivity.Size = new System.Drawing.Size(451, 248);
            this.tabActivity.TabIndex = 0;
            this.tabActivity.SelectedIndexChanged += new System.EventHandler(this.TabActivity_SelectedIndexChanged);
            //
            // tabLog
            //
            this.tabLog.Controls.Add(this.rtbLog);
            this.tabLog.Name = "tabLog";
            this.tabLog.Padding = new System.Windows.Forms.Padding(6);
            this.tabLog.Size = new System.Drawing.Size(443, 220);
            this.tabLog.TabIndex = 0;
            this.tabLog.Text = "Restore log";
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
            this.rtbLog.Size = new System.Drawing.Size(431, 208);
            this.rtbLog.TabIndex = 0;
            this.rtbLog.Text = "";
            //
            // tabHistory
            //
            this.tabHistory.Controls.Add(this.dgvHistory);
            this.tabHistory.Controls.Add(this.lblHistoryNote);
            this.tabHistory.Name = "tabHistory";
            this.tabHistory.Padding = new System.Windows.Forms.Padding(6);
            this.tabHistory.Size = new System.Drawing.Size(443, 220);
            this.tabHistory.TabIndex = 1;
            this.tabHistory.Text = "Restore history";
            this.tabHistory.UseVisualStyleBackColor = true;
            //
            // dgvHistory
            //
            this.dgvHistory.AllowUserToAddRows = false;
            this.dgvHistory.AllowUserToDeleteRows = false;
            this.dgvHistory.AllowUserToResizeRows = false;
            this.dgvHistory.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvHistory.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colHistStarted,
            this.colHistTarget,
            this.colHistType,
            this.colHistStatus,
            this.colHistVerified,
            this.colHistSource,
            this.colHistBy});
            this.dgvHistory.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvHistory.Margin = new System.Windows.Forms.Padding(0);
            this.dgvHistory.MultiSelect = false;
            this.dgvHistory.Name = "dgvHistory";
            this.dgvHistory.RowHeadersVisible = false;
            this.dgvHistory.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvHistory.Size = new System.Drawing.Size(431, 186);
            this.dgvHistory.TabIndex = 0;
            this.dgvHistory.ReadOnly = true;
            this.dgvHistory.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.DgvHistory_CellFormatting);
            //
            // colHistStarted
            //
            this.colHistStarted.HeaderText = "Started";
            this.colHistStarted.Name = "colHistStarted";
            this.colHistStarted.ReadOnly = true;
            this.colHistStarted.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistStarted.Width = 108;
            //
            // colHistTarget
            //
            this.colHistTarget.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colHistTarget.FillWeight = 60F;
            this.colHistTarget.MinimumWidth = 60;
            this.colHistTarget.HeaderText = "Restored into";
            this.colHistTarget.Name = "colHistTarget";
            this.colHistTarget.ReadOnly = true;
            this.colHistTarget.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colHistType
            //
            this.colHistType.HeaderText = "Type";
            this.colHistType.Name = "colHistType";
            this.colHistType.ReadOnly = true;
            this.colHistType.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistType.Width = 76;
            //
            // colHistStatus
            //
            this.colHistStatus.HeaderText = "Status";
            this.colHistStatus.Name = "colHistStatus";
            this.colHistStatus.ReadOnly = true;
            this.colHistStatus.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistStatus.Width = 76;
            //
            // colHistVerified
            //
            this.colHistVerified.HeaderText = "Verified";
            this.colHistVerified.Name = "colHistVerified";
            this.colHistVerified.ReadOnly = true;
            this.colHistVerified.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistVerified.Width = 64;
            //
            // colHistSource
            //
            this.colHistSource.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colHistSource.FillWeight = 100F;
            this.colHistSource.MinimumWidth = 60;
            this.colHistSource.HeaderText = "Backup file";
            this.colHistSource.Name = "colHistSource";
            this.colHistSource.ReadOnly = true;
            this.colHistSource.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colHistBy
            //
            this.colHistBy.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colHistBy.FillWeight = 40F;
            this.colHistBy.MinimumWidth = 60;
            this.colHistBy.HeaderText = "By";
            this.colHistBy.Name = "colHistBy";
            this.colHistBy.ReadOnly = true;
            this.colHistBy.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // lblHistoryNote
            //
            this.lblHistoryNote.AutoEllipsis = true;
            this.lblHistoryNote.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.lblHistoryNote.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblHistoryNote.Name = "lblHistoryNote";
            this.lblHistoryNote.Size = new System.Drawing.Size(400, 22);
            this.lblHistoryNote.TabIndex = 1;
            this.lblHistoryNote.UseMnemonic = false;
            //
            // cardTarget
            //
            this.cardTarget.Controls.Add(this.tlpTarget);
            this.cardTarget.Controls.Add(this.lblTargetTitle);
            this.cardTarget.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardTarget.Margin = new System.Windows.Forms.Padding(0);
            this.cardTarget.Name = "cardTarget";
            this.cardTarget.Padding = new System.Windows.Forms.Padding(16, 10, 16, 10);
            this.cardTarget.Size = new System.Drawing.Size(573, 646);
            this.cardTarget.TabIndex = 1;
            //
            // lblTargetTitle
            //
            this.lblTargetTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblTargetTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblTargetTitle.Name = "lblTargetTitle";
            this.lblTargetTitle.Size = new System.Drawing.Size(541, 30);
            this.lblTargetTitle.TabIndex = 0;
            this.lblTargetTitle.Text = "2. Restore to";
            this.lblTargetTitle.UseMnemonic = false;
            //
            // tlpTarget
            //
            this.tlpTarget.BackColor = System.Drawing.Color.White;
            this.tlpTarget.ColumnCount = 2;
            this.tlpTarget.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 104F));
            this.tlpTarget.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpTarget.Controls.Add(this.lblTarget, 0, 0);
            this.tlpTarget.Controls.Add(this.tlpTargetInput, 1, 0);
            this.tlpTarget.Controls.Add(this.lblTargetInfo, 0, 1);
            this.tlpTarget.SetColumnSpan(this.lblTargetInfo, 2);
            this.tlpTarget.Controls.Add(this.dgvFiles, 0, 2);
            this.tlpTarget.SetColumnSpan(this.dgvFiles, 2);
            this.tlpTarget.Controls.Add(this.lblOptions, 0, 3);
            this.tlpTarget.Controls.Add(this.flpOptions, 1, 3);
            this.tlpTarget.Controls.Add(this.lblSafetyFolder, 0, 4);
            this.tlpTarget.Controls.Add(this.txtSafetyFolder, 1, 4);
            this.tlpTarget.Controls.Add(this.rtbChecks, 0, 5);
            this.tlpTarget.SetColumnSpan(this.rtbChecks, 2);
            this.tlpTarget.Controls.Add(this.tlpConfirm, 0, 6);
            this.tlpTarget.SetColumnSpan(this.tlpConfirm, 2);
            this.tlpTarget.Controls.Add(this.flpStart, 0, 7);
            this.tlpTarget.SetColumnSpan(this.flpStart, 2);
            this.tlpTarget.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpTarget.Margin = new System.Windows.Forms.Padding(0);
            this.tlpTarget.Name = "tlpTarget";
            this.tlpTarget.RowCount = 8;
            this.tlpTarget.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.tlpTarget.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this.tlpTarget.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 104F));
            this.tlpTarget.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 52F));
            this.tlpTarget.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpTarget.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpTarget.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 94F));
            this.tlpTarget.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 46F));
            this.tlpTarget.Size = new System.Drawing.Size(541, 596);
            this.tlpTarget.TabIndex = 1;
            //
            // lblTarget
            //
            this.lblTarget.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblTarget.AutoSize = true;
            this.lblTarget.Name = "lblTarget";
            this.lblTarget.TabIndex = 0;
            this.lblTarget.Text = "Database";
            //
            // tlpTargetInput
            //
            this.tlpTargetInput.ColumnCount = 2;
            this.tlpTargetInput.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpTargetInput.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpTargetInput.Controls.Add(this.cboTarget, 0, 0);
            this.tlpTargetInput.Controls.Add(this.btnTestName, 1, 0);
            this.tlpTargetInput.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpTargetInput.Margin = new System.Windows.Forms.Padding(0);
            this.tlpTargetInput.Name = "tlpTargetInput";
            this.tlpTargetInput.RowCount = 1;
            this.tlpTargetInput.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpTargetInput.Size = new System.Drawing.Size(429, 34);
            this.tlpTargetInput.TabIndex = 1;
            //
            // cboTarget
            //
            this.cboTarget.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.cboTarget.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.cboTarget.MaxLength = 128;
            this.cboTarget.Name = "cboTarget";
            this.cboTarget.Size = new System.Drawing.Size(280, 23);
            this.cboTarget.TabIndex = 0;
            this.cboTarget.TextChanged += new System.EventHandler(this.Target_Changed);
            //
            // btnTestName
            //
            this.btnTestName.Margin = new System.Windows.Forms.Padding(0);
            this.btnTestName.Name = "btnTestName";
            this.btnTestName.Size = new System.Drawing.Size(120, 28);
            this.btnTestName.TabIndex = 1;
            this.btnTestName.Text = "&Test copy name";
            this.btnTestName.Click += new System.EventHandler(this.BtnTestName_Click);
            //
            // lblTargetInfo
            //
            this.lblTargetInfo.AutoEllipsis = true;
            this.lblTargetInfo.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblTargetInfo.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblTargetInfo.Name = "lblTargetInfo";
            this.lblTargetInfo.Size = new System.Drawing.Size(400, 36);
            this.lblTargetInfo.TabIndex = 2;
            this.lblTargetInfo.UseMnemonic = false;
            this.lblTargetInfo.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.lblTargetInfo.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // dgvFiles
            //
            this.dgvFiles.AllowUserToAddRows = false;
            this.dgvFiles.AllowUserToDeleteRows = false;
            this.dgvFiles.AllowUserToResizeRows = false;
            this.dgvFiles.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvFiles.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colFileLogical,
            this.colFileType,
            this.colFilePath,
            this.colFileSize});
            this.dgvFiles.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvFiles.Margin = new System.Windows.Forms.Padding(0);
            this.dgvFiles.MultiSelect = false;
            this.dgvFiles.Name = "dgvFiles";
            this.dgvFiles.RowHeadersVisible = false;
            this.dgvFiles.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvFiles.Size = new System.Drawing.Size(541, 104);
            this.dgvFiles.TabIndex = 3;
            this.dgvFiles.CellEndEdit += new System.Windows.Forms.DataGridViewCellEventHandler(this.DgvFiles_CellEndEdit);
            //
            // colFileLogical
            //
            this.colFileLogical.HeaderText = "Logical name";
            this.colFileLogical.Name = "colFileLogical";
            this.colFileLogical.ReadOnly = true;
            this.colFileLogical.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colFileLogical.Width = 136;
            //
            // colFileType
            //
            this.colFileType.HeaderText = "Type";
            this.colFileType.Name = "colFileType";
            this.colFileType.ReadOnly = true;
            this.colFileType.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colFileType.Width = 50;
            //
            // colFilePath
            //
            this.colFilePath.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colFilePath.FillWeight = 100F;
            this.colFilePath.MinimumWidth = 60;
            this.colFilePath.HeaderText = "Restore to (path on the SQL Server computer)";
            this.colFilePath.Name = "colFilePath";
            this.colFilePath.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colFileSize
            //
            this.colFileSize.HeaderText = "Size";
            this.colFileSize.Name = "colFileSize";
            this.colFileSize.ReadOnly = true;
            this.colFileSize.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colFileSize.Width = 68;
            //
            // lblOptions
            //
            this.lblOptions.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblOptions.AutoSize = true;
            this.lblOptions.Name = "lblOptions";
            this.lblOptions.TabIndex = 4;
            this.lblOptions.Text = "Options";
            //
            // flpOptions
            //
            this.flpOptions.Controls.Add(this.chkRecovery);
            this.flpOptions.Controls.Add(this.chkChecksum);
            this.flpOptions.Controls.Add(this.chkCheckDb);
            this.flpOptions.Controls.Add(this.chkDisconnect);
            this.flpOptions.Controls.Add(this.chkSafetyBackup);
            this.flpOptions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpOptions.Margin = new System.Windows.Forms.Padding(0);
            this.flpOptions.Name = "flpOptions";
            this.flpOptions.Size = new System.Drawing.Size(429, 52);
            this.flpOptions.TabIndex = 5;
            //
            // chkRecovery
            //
            this.chkRecovery.AutoSize = true;
            this.chkRecovery.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.chkRecovery.Name = "chkRecovery";
            this.chkRecovery.TabIndex = 0;
            this.chkRecovery.Text = "With &RECOVERY";
            this.chkRecovery.UseVisualStyleBackColor = true;
            this.chkRecovery.Checked = true;
            this.chkRecovery.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkRecovery.CheckedChanged += new System.EventHandler(this.Option_Changed);
            //
            // chkChecksum
            //
            this.chkChecksum.AutoSize = true;
            this.chkChecksum.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.chkChecksum.Name = "chkChecksum";
            this.chkChecksum.TabIndex = 1;
            this.chkChecksum.Text = "C&hecksum";
            this.chkChecksum.UseVisualStyleBackColor = true;
            this.chkChecksum.Checked = true;
            this.chkChecksum.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkChecksum.CheckedChanged += new System.EventHandler(this.Option_Changed);
            //
            // chkCheckDb
            //
            this.chkCheckDb.AutoSize = true;
            this.chkCheckDb.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.chkCheckDb.Name = "chkCheckDb";
            this.chkCheckDb.TabIndex = 2;
            this.chkCheckDb.Text = "&Integrity check (CHECKDB)";
            this.chkCheckDb.UseVisualStyleBackColor = true;
            this.chkCheckDb.Checked = true;
            this.chkCheckDb.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkCheckDb.CheckedChanged += new System.EventHandler(this.Option_Changed);
            this.flpOptions.SetFlowBreak(this.chkCheckDb, true);
            //
            // chkDisconnect
            //
            this.chkDisconnect.AutoSize = true;
            this.chkDisconnect.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.chkDisconnect.Name = "chkDisconnect";
            this.chkDisconnect.TabIndex = 3;
            this.chkDisconnect.Text = "&Disconnect other users";
            this.chkDisconnect.UseVisualStyleBackColor = true;
            this.chkDisconnect.CheckedChanged += new System.EventHandler(this.Option_Changed);
            //
            // chkSafetyBackup
            //
            this.chkSafetyBackup.AutoSize = true;
            this.chkSafetyBackup.Margin = new System.Windows.Forms.Padding(0, 4, 14, 0);
            this.chkSafetyBackup.Name = "chkSafetyBackup";
            this.chkSafetyBackup.TabIndex = 4;
            this.chkSafetyBackup.Text = "&Safety backup first";
            this.chkSafetyBackup.UseVisualStyleBackColor = true;
            this.chkSafetyBackup.Checked = true;
            this.chkSafetyBackup.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkSafetyBackup.CheckedChanged += new System.EventHandler(this.Option_Changed);
            //
            // lblSafetyFolder
            //
            this.lblSafetyFolder.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblSafetyFolder.AutoSize = true;
            this.lblSafetyFolder.Name = "lblSafetyFolder";
            this.lblSafetyFolder.TabIndex = 6;
            this.lblSafetyFolder.Text = "Safety backup to";
            //
            // txtSafetyFolder
            //
            this.txtSafetyFolder.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.txtSafetyFolder.MaxLength = 219;
            this.txtSafetyFolder.Name = "txtSafetyFolder";
            this.txtSafetyFolder.Size = new System.Drawing.Size(429, 23);
            this.txtSafetyFolder.TabIndex = 7;
            this.txtSafetyFolder.TextChanged += new System.EventHandler(this.Option_Changed);
            //
            // rtbChecks
            //
            this.rtbChecks.BackColor = System.Drawing.Color.White;
            this.rtbChecks.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.rtbChecks.DetectUrls = false;
            this.rtbChecks.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rtbChecks.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.rtbChecks.Name = "rtbChecks";
            this.rtbChecks.ReadOnly = true;
            this.rtbChecks.ScrollBars = System.Windows.Forms.RichTextBoxScrollBars.Vertical;
            this.rtbChecks.Size = new System.Drawing.Size(541, 140);
            this.rtbChecks.TabIndex = 8;
            this.rtbChecks.TabStop = false;
            this.rtbChecks.Text = "";
            //
            // tlpConfirm
            //
            this.tlpConfirm.ColumnCount = 2;
            this.tlpConfirm.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpConfirm.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpConfirm.Controls.Add(this.chkConfirmReplace, 0, 0);
            this.tlpConfirm.SetColumnSpan(this.chkConfirmReplace, 2);
            this.tlpConfirm.Controls.Add(this.lblTypeName, 0, 1);
            this.tlpConfirm.Controls.Add(this.txtTypedName, 1, 1);
            this.tlpConfirm.Controls.Add(this.chkAuthorizeProduction, 0, 2);
            this.tlpConfirm.SetColumnSpan(this.chkAuthorizeProduction, 2);
            this.tlpConfirm.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpConfirm.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.tlpConfirm.Name = "tlpConfirm";
            this.tlpConfirm.RowCount = 3;
            this.tlpConfirm.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpConfirm.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpConfirm.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpConfirm.Size = new System.Drawing.Size(541, 94);
            this.tlpConfirm.TabIndex = 9;
            //
            // chkConfirmReplace
            //
            this.chkConfirmReplace.AutoSize = true;
            this.chkConfirmReplace.Margin = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.chkConfirmReplace.Name = "chkConfirmReplace";
            this.chkConfirmReplace.TabIndex = 0;
            this.chkConfirmReplace.Text = "I understand that the existing database is &replaced";
            this.chkConfirmReplace.UseVisualStyleBackColor = true;
            this.chkConfirmReplace.CheckedChanged += new System.EventHandler(this.Confirmation_Changed);
            //
            // lblTypeName
            //
            this.lblTypeName.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblTypeName.AutoSize = true;
            this.lblTypeName.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.lblTypeName.Name = "lblTypeName";
            this.lblTypeName.TabIndex = 1;
            this.lblTypeName.Text = "Type the database name to confirm:";
            this.lblTypeName.UseMnemonic = false;
            //
            // txtTypedName
            //
            this.txtTypedName.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.txtTypedName.MaxLength = 128;
            this.txtTypedName.Name = "txtTypedName";
            this.txtTypedName.Size = new System.Drawing.Size(240, 23);
            this.txtTypedName.TabIndex = 2;
            this.txtTypedName.TextChanged += new System.EventHandler(this.Confirmation_Changed);
            //
            // chkAuthorizeProduction
            //
            this.chkAuthorizeProduction.AutoSize = true;
            this.chkAuthorizeProduction.Margin = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.chkAuthorizeProduction.Name = "chkAuthorizeProduction";
            this.chkAuthorizeProduction.TabIndex = 3;
            this.chkAuthorizeProduction.Text = "I am &authorised to replace this PRODUCTION database";
            this.chkAuthorizeProduction.UseVisualStyleBackColor = true;
            this.chkAuthorizeProduction.CheckedChanged += new System.EventHandler(this.Confirmation_Changed);
            //
            // flpStart
            //
            this.flpStart.Controls.Add(this.btnStart);
            this.flpStart.Controls.Add(this.btnCancel);
            this.flpStart.Controls.Add(this.pbRestore);
            this.flpStart.Controls.Add(this.lblProgress);
            this.flpStart.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpStart.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            this.flpStart.Name = "flpStart";
            this.flpStart.Size = new System.Drawing.Size(541, 46);
            this.flpStart.TabIndex = 10;
            this.flpStart.WrapContents = false;
            //
            // btnStart
            //
            this.btnStart.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnStart.Name = "btnStart";
            this.btnStart.Size = new System.Drawing.Size(128, 34);
            this.btnStart.TabIndex = 0;
            this.btnStart.Text = "&Start Restore";
            this.btnStart.Click += new System.EventHandler(this.BtnStart_Click);
            //
            // btnCancel
            //
            this.btnCancel.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(80, 34);
            this.btnCancel.TabIndex = 1;
            this.btnCancel.Text = "&Cancel";
            this.btnCancel.Click += new System.EventHandler(this.BtnCancel_Click);
            //
            // pbRestore
            //
            this.pbRestore.Margin = new System.Windows.Forms.Padding(6, 6, 6, 0);
            this.pbRestore.Name = "pbRestore";
            this.pbRestore.Size = new System.Drawing.Size(140, 22);
            this.pbRestore.TabIndex = 2;
            this.pbRestore.Visible = false;
            //
            // lblProgress
            //
            this.lblProgress.AutoSize = true;
            this.lblProgress.Margin = new System.Windows.Forms.Padding(0, 9, 0, 0);
            this.lblProgress.Name = "lblProgress";
            this.lblProgress.TabIndex = 3;
            this.lblProgress.UseMnemonic = false;
            //
            // checkTimer
            //
            this.checkTimer.Interval = 800;
            this.checkTimer.Tick += new System.EventHandler(this.CheckTimer_Tick);
            //
            // DatabaseRestoreForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.ClientSize = new System.Drawing.Size(1108, 760);
            this.Controls.Add(this.tlpRoot);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "DatabaseRestoreForm";
            this.Text = "Database Restore";
            ((System.ComponentModel.ISupportInitialize)(this.dgvSets)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvHistory)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvFiles)).EndInit();
            this.flpStart.ResumeLayout(false);
            this.flpStart.PerformLayout();
            this.tlpConfirm.ResumeLayout(false);
            this.tlpConfirm.PerformLayout();
            this.flpOptions.ResumeLayout(false);
            this.flpOptions.PerformLayout();
            this.tlpTargetInput.ResumeLayout(false);
            this.tlpTargetInput.PerformLayout();
            this.tlpTarget.ResumeLayout(false);
            this.tlpTarget.PerformLayout();
            this.cardTarget.ResumeLayout(false);
            this.cardTarget.PerformLayout();
            this.tabHistory.ResumeLayout(false);
            this.tabHistory.PerformLayout();
            this.tabLog.ResumeLayout(false);
            this.tabLog.PerformLayout();
            this.tabActivity.ResumeLayout(false);
            this.tabActivity.PerformLayout();
            this.cardActivity.ResumeLayout(false);
            this.cardActivity.PerformLayout();
            this.flpSourceActions.ResumeLayout(false);
            this.flpSourceActions.PerformLayout();
            this.tlpFile.ResumeLayout(false);
            this.tlpFile.PerformLayout();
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
        private System.Windows.Forms.Label lblFile;
        private System.Windows.Forms.TableLayoutPanel tlpFile;
        private System.Windows.Forms.TextBox txtBackupFile;
        private System.Windows.Forms.Button btnRead;
        private System.Windows.Forms.FlowLayoutPanel flpSourceActions;
        private System.Windows.Forms.Button btnChoose;
        private System.Windows.Forms.Button btnBrowse;
        private System.Windows.Forms.Button btnVerify;
        private System.Windows.Forms.DataGridView dgvSets;
        private System.Windows.Forms.DataGridViewTextBoxColumn colSetPosition;
        private System.Windows.Forms.DataGridViewTextBoxColumn colSetType;
        private System.Windows.Forms.DataGridViewTextBoxColumn colSetDatabase;
        private System.Windows.Forms.DataGridViewTextBoxColumn colSetFinished;
        private System.Windows.Forms.DataGridViewTextBoxColumn colSetSize;
        private System.Windows.Forms.Label lblSetDetails;
        private System.Windows.Forms.Label lblVerifyResult;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardActivity;
        private System.Windows.Forms.TabControl tabActivity;
        private System.Windows.Forms.TabPage tabLog;
        private System.Windows.Forms.RichTextBox rtbLog;
        private System.Windows.Forms.TabPage tabHistory;
        private System.Windows.Forms.DataGridView dgvHistory;
        private System.Windows.Forms.Label lblHistoryNote;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistStarted;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistTarget;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistType;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistStatus;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistVerified;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistSource;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistBy;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardTarget;
        private System.Windows.Forms.TableLayoutPanel tlpTarget;
        private System.Windows.Forms.Label lblTargetTitle;
        private System.Windows.Forms.Label lblTarget;
        private System.Windows.Forms.TableLayoutPanel tlpTargetInput;
        private System.Windows.Forms.ComboBox cboTarget;
        private System.Windows.Forms.Button btnTestName;
        private System.Windows.Forms.Label lblTargetInfo;
        private System.Windows.Forms.DataGridView dgvFiles;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFileLogical;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFileType;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFilePath;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFileSize;
        private System.Windows.Forms.Label lblOptions;
        private System.Windows.Forms.FlowLayoutPanel flpOptions;
        private System.Windows.Forms.CheckBox chkRecovery;
        private System.Windows.Forms.CheckBox chkChecksum;
        private System.Windows.Forms.CheckBox chkCheckDb;
        private System.Windows.Forms.CheckBox chkDisconnect;
        private System.Windows.Forms.CheckBox chkSafetyBackup;
        private System.Windows.Forms.Label lblSafetyFolder;
        private System.Windows.Forms.TextBox txtSafetyFolder;
        private System.Windows.Forms.RichTextBox rtbChecks;
        private System.Windows.Forms.TableLayoutPanel tlpConfirm;
        private System.Windows.Forms.CheckBox chkConfirmReplace;
        private System.Windows.Forms.Label lblTypeName;
        private System.Windows.Forms.TextBox txtTypedName;
        private System.Windows.Forms.CheckBox chkAuthorizeProduction;
        private System.Windows.Forms.FlowLayoutPanel flpStart;
        private System.Windows.Forms.Button btnStart;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.ProgressBar pbRestore;
        private System.Windows.Forms.Label lblProgress;
        private System.Windows.Forms.ToolTip toolTip;
        private System.Windows.Forms.Timer checkTimer;
    }
}
