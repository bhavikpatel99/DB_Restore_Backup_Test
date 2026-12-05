namespace DatabaseBackupRestoreTool.UI.Forms
{
    partial class DataImportForm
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
            this.lblTable = new System.Windows.Forms.Label();
            this.cboTable = new System.Windows.Forms.ComboBox();
            this.lblTableInfo = new System.Windows.Forms.Label();
            this.lblFile = new System.Windows.Forms.Label();
            this.tlpFile = new System.Windows.Forms.TableLayoutPanel();
            this.txtFile = new System.Windows.Forms.TextBox();
            this.btnBrowse = new System.Windows.Forms.Button();
            this.lblChoice = new System.Windows.Forms.Label();
            this.cboChoice = new System.Windows.Forms.ComboBox();
            this.lblDelimiter = new System.Windows.Forms.Label();
            this.flpCsv = new System.Windows.Forms.FlowLayoutPanel();
            this.cboDelimiter = new System.Windows.Forms.ComboBox();
            this.lblEncoding = new System.Windows.Forms.Label();
            this.cboEncoding = new System.Windows.Forms.ComboBox();
            this.lblReading = new System.Windows.Forms.Label();
            this.flpReading = new System.Windows.Forms.FlowLayoutPanel();
            this.chkHeader = new System.Windows.Forms.CheckBox();
            this.chkTrim = new System.Windows.Forms.CheckBox();
            this.chkEmptyNull = new System.Windows.Forms.CheckBox();
            this.lblCulture = new System.Windows.Forms.Label();
            this.flpCulture = new System.Windows.Forms.FlowLayoutPanel();
            this.cboCulture = new System.Windows.Forms.ComboBox();
            this.lblDateFormat = new System.Windows.Forms.Label();
            this.txtDateFormat = new System.Windows.Forms.TextBox();
            this.lblFileInfo = new System.Windows.Forms.Label();
            this.cardOptions = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpOptions = new System.Windows.Forms.TableLayoutPanel();
            this.lblOptionsTitle = new System.Windows.Forms.Label();
            this.lblMode = new System.Windows.Forms.Label();
            this.cboMode = new System.Windows.Forms.ComboBox();
            this.lblTransaction = new System.Windows.Forms.Label();
            this.cboTransaction = new System.Windows.Forms.ComboBox();
            this.lblExisting = new System.Windows.Forms.Label();
            this.cboExisting = new System.Windows.Forms.ComboBox();
            this.lblInvalid = new System.Windows.Forms.Label();
            this.cboInvalid = new System.Windows.Forms.ComboBox();
            this.lblIdentity = new System.Windows.Forms.Label();
            this.cboIdentity = new System.Windows.Forms.ComboBox();
            this.lblBatch = new System.Windows.Forms.Label();
            this.flpBatch = new System.Windows.Forms.FlowLayoutPanel();
            this.nudBatchSize = new System.Windows.Forms.NumericUpDown();
            this.lblTimeout = new System.Windows.Forms.Label();
            this.nudTimeout = new System.Windows.Forms.NumericUpDown();
            this.lblOptionsNote = new System.Windows.Forms.Label();
            this.cardWork = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpWork = new System.Windows.Forms.TableLayoutPanel();
            this.lblWorkTitle = new System.Windows.Forms.Label();
            this.tabWork = new System.Windows.Forms.TabControl();
            this.tabPreview = new System.Windows.Forms.TabPage();
            this.dgvPreview = new System.Windows.Forms.DataGridView();
            this.lblPreviewNote = new System.Windows.Forms.Label();
            this.tabMapping = new System.Windows.Forms.TabPage();
            this.dgvMapping = new System.Windows.Forms.DataGridView();
            this.flpMappingActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnAutoMap = new System.Windows.Forms.Button();
            this.btnClearMapping = new System.Windows.Forms.Button();
            this.lblMappingNote = new System.Windows.Forms.Label();
            this.colMapTarget = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMapType = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMapSource = new System.Windows.Forms.DataGridViewComboBoxColumn();
            this.colMapKey = new System.Windows.Forms.DataGridViewCheckBoxColumn();
            this.colMapEmpty = new System.Windows.Forms.DataGridViewComboBoxColumn();
            this.colMapInfo = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.tabValidation = new System.Windows.Forms.TabPage();
            this.tlpValidation = new System.Windows.Forms.TableLayoutPanel();
            this.rtbValidation = new System.Windows.Forms.RichTextBox();
            this.dgvIssues = new System.Windows.Forms.DataGridView();
            this.colIssueRow = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colIssueLocation = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colIssueSeverity = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colIssueColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colIssueMessage = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colIssueValue = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.tabLog = new System.Windows.Forms.TabPage();
            this.rtbLog = new System.Windows.Forms.RichTextBox();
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
            this.colHistMode = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistInserted = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistUpdated = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistDeleted = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistSkipped = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistRejected = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistBy = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.tlpConfirm = new System.Windows.Forms.TableLayoutPanel();
            this.chkBackup = new System.Windows.Forms.CheckBox();
            this.lblConfirm = new System.Windows.Forms.Label();
            this.txtConfirm = new System.Windows.Forms.TextBox();
            this.flpActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnValidate = new System.Windows.Forms.Button();
            this.btnImport = new System.Windows.Forms.Button();
            this.btnCancel = new System.Windows.Forms.Button();
            this.btnExport = new System.Windows.Forms.Button();
            this.pbImport = new System.Windows.Forms.ProgressBar();
            this.lblProgress = new System.Windows.Forms.Label();
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.openFileDialog = new System.Windows.Forms.OpenFileDialog();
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
            this.tlpFile.SuspendLayout();
            this.flpCsv.SuspendLayout();
            this.flpReading.SuspendLayout();
            this.flpCulture.SuspendLayout();
            this.cardOptions.SuspendLayout();
            this.tlpOptions.SuspendLayout();
            this.flpBatch.SuspendLayout();
            this.cardWork.SuspendLayout();
            this.tlpWork.SuspendLayout();
            this.tabWork.SuspendLayout();
            this.tabPreview.SuspendLayout();
            this.tabMapping.SuspendLayout();
            this.flpMappingActions.SuspendLayout();
            this.tabValidation.SuspendLayout();
            this.tlpValidation.SuspendLayout();
            this.tabLog.SuspendLayout();
            this.tabHistory.SuspendLayout();
            this.flpHistoryActions.SuspendLayout();
            this.tlpConfirm.SuspendLayout();
            this.flpActions.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPreview)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMapping)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvIssues)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvHistory)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudBatchSize)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudTimeout)).BeginInit();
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
            this.tlpLeft.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 60F));
            this.tlpLeft.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 40F));
            this.tlpLeft.Size = new System.Drawing.Size(391, 646);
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
            this.cardSource.Size = new System.Drawing.Size(391, 380);
            this.cardSource.TabIndex = 0;
            //
            // lblSourceTitle
            //
            this.lblSourceTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblSourceTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblSourceTitle.Name = "lblSourceTitle";
            this.lblSourceTitle.Size = new System.Drawing.Size(359, 30);
            this.lblSourceTitle.TabIndex = 0;
            this.lblSourceTitle.Text = "1. Destination and file";
            this.lblSourceTitle.UseMnemonic = false;
            //
            // tlpSource
            //
            this.tlpSource.BackColor = System.Drawing.Color.White;
            this.tlpSource.ColumnCount = 2;
            this.tlpSource.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 88F));
            this.tlpSource.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpSource.Controls.Add(this.lblDatabase, 0, 0);
            this.tlpSource.Controls.Add(this.cboDatabase, 1, 0);
            this.tlpSource.Controls.Add(this.lblTable, 0, 1);
            this.tlpSource.Controls.Add(this.cboTable, 1, 1);
            this.tlpSource.Controls.Add(this.lblTableInfo, 0, 2);
            this.tlpSource.SetColumnSpan(this.lblTableInfo, 2);
            this.tlpSource.Controls.Add(this.lblFile, 0, 3);
            this.tlpSource.Controls.Add(this.tlpFile, 1, 3);
            this.tlpSource.Controls.Add(this.lblChoice, 0, 4);
            this.tlpSource.Controls.Add(this.cboChoice, 1, 4);
            this.tlpSource.Controls.Add(this.lblDelimiter, 0, 5);
            this.tlpSource.Controls.Add(this.flpCsv, 1, 5);
            this.tlpSource.Controls.Add(this.lblReading, 0, 6);
            this.tlpSource.Controls.Add(this.flpReading, 1, 6);
            this.tlpSource.Controls.Add(this.lblCulture, 0, 7);
            this.tlpSource.Controls.Add(this.flpCulture, 1, 7);
            this.tlpSource.Controls.Add(this.lblFileInfo, 0, 8);
            this.tlpSource.SetColumnSpan(this.lblFileInfo, 2);
            this.tlpSource.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpSource.Margin = new System.Windows.Forms.Padding(0);
            this.tlpSource.Name = "tlpSource";
            this.tlpSource.RowCount = 9;
            this.tlpSource.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpSource.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpSource.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 40F));
            this.tlpSource.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.tlpSource.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpSource.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpSource.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 50F));
            this.tlpSource.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpSource.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpSource.Size = new System.Drawing.Size(359, 330);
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
            // lblTable
            //
            this.lblTable.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblTable.AutoSize = true;
            this.lblTable.Name = "lblTable";
            this.lblTable.TabIndex = 2;
            this.lblTable.Text = "&Table";
            //
            // cboTable
            //
            this.cboTable.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.cboTable.Margin = new System.Windows.Forms.Padding(0);
            this.cboTable.Name = "cboTable";
            this.cboTable.Size = new System.Drawing.Size(200, 23);
            this.cboTable.TabIndex = 3;
            this.cboTable.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboTable.SelectedIndexChanged += new System.EventHandler(this.CboTable_SelectedIndexChanged);
            //
            // lblTableInfo
            //
            this.lblTableInfo.AutoEllipsis = true;
            this.lblTableInfo.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblTableInfo.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblTableInfo.Name = "lblTableInfo";
            this.lblTableInfo.Size = new System.Drawing.Size(400, 40);
            this.lblTableInfo.TabIndex = 4;
            this.lblTableInfo.UseMnemonic = false;
            //
            // lblFile
            //
            this.lblFile.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblFile.AutoSize = true;
            this.lblFile.Name = "lblFile";
            this.lblFile.TabIndex = 5;
            this.lblFile.Text = "&File";
            //
            // tlpFile
            //
            this.tlpFile.ColumnCount = 2;
            this.tlpFile.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFile.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpFile.Controls.Add(this.txtFile, 0, 0);
            this.tlpFile.Controls.Add(this.btnBrowse, 1, 0);
            this.tlpFile.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpFile.Margin = new System.Windows.Forms.Padding(0);
            this.tlpFile.Name = "tlpFile";
            this.tlpFile.RowCount = 1;
            this.tlpFile.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFile.Size = new System.Drawing.Size(271, 34);
            this.tlpFile.TabIndex = 6;
            //
            // txtFile
            //
            this.txtFile.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.txtFile.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.txtFile.Name = "txtFile";
            this.txtFile.ReadOnly = true;
            this.txtFile.Size = new System.Drawing.Size(180, 23);
            this.txtFile.TabIndex = 0;
            this.txtFile.TabStop = false;
            //
            // btnBrowse
            //
            this.btnBrowse.Margin = new System.Windows.Forms.Padding(0);
            this.btnBrowse.Name = "btnBrowse";
            this.btnBrowse.Size = new System.Drawing.Size(86, 28);
            this.btnBrowse.TabIndex = 1;
            this.btnBrowse.Text = "&Browse...";
            this.btnBrowse.Click += new System.EventHandler(this.BtnBrowse_Click);
            //
            // lblChoice
            //
            this.lblChoice.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblChoice.AutoSize = true;
            this.lblChoice.Name = "lblChoice";
            this.lblChoice.TabIndex = 7;
            this.lblChoice.Text = "Sheet";
            //
            // cboChoice
            //
            this.cboChoice.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.cboChoice.Margin = new System.Windows.Forms.Padding(0);
            this.cboChoice.Name = "cboChoice";
            this.cboChoice.Size = new System.Drawing.Size(200, 23);
            this.cboChoice.TabIndex = 8;
            this.cboChoice.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboChoice.SelectedIndexChanged += new System.EventHandler(this.FileOption_Changed);
            //
            // lblDelimiter
            //
            this.lblDelimiter.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblDelimiter.AutoSize = true;
            this.lblDelimiter.Name = "lblDelimiter";
            this.lblDelimiter.TabIndex = 9;
            this.lblDelimiter.Text = "Delimiter";
            //
            // flpCsv
            //
            this.flpCsv.Controls.Add(this.cboDelimiter);
            this.flpCsv.Controls.Add(this.lblEncoding);
            this.flpCsv.Controls.Add(this.cboEncoding);
            this.flpCsv.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpCsv.Margin = new System.Windows.Forms.Padding(0);
            this.flpCsv.Name = "flpCsv";
            this.flpCsv.Size = new System.Drawing.Size(271, 32);
            this.flpCsv.TabIndex = 10;
            this.flpCsv.WrapContents = false;
            //
            // cboDelimiter
            //
            this.cboDelimiter.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.cboDelimiter.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this.cboDelimiter.Name = "cboDelimiter";
            this.cboDelimiter.Size = new System.Drawing.Size(86, 23);
            this.cboDelimiter.TabIndex = 0;
            this.cboDelimiter.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboDelimiter.SelectedIndexChanged += new System.EventHandler(this.FileOption_Changed);
            //
            // lblEncoding
            //
            this.lblEncoding.AutoSize = true;
            this.lblEncoding.Margin = new System.Windows.Forms.Padding(0, 8, 6, 0);
            this.lblEncoding.Name = "lblEncoding";
            this.lblEncoding.TabIndex = 1;
            this.lblEncoding.Text = "Encoding";
            //
            // cboEncoding
            //
            this.cboEncoding.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.cboEncoding.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.cboEncoding.Name = "cboEncoding";
            this.cboEncoding.Size = new System.Drawing.Size(100, 23);
            this.cboEncoding.TabIndex = 2;
            this.cboEncoding.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboEncoding.SelectedIndexChanged += new System.EventHandler(this.FileOption_Changed);
            //
            // lblReading
            //
            this.lblReading.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblReading.AutoSize = true;
            this.lblReading.Name = "lblReading";
            this.lblReading.TabIndex = 11;
            this.lblReading.Text = "Reading";
            //
            // flpReading
            //
            this.flpReading.Controls.Add(this.chkHeader);
            this.flpReading.Controls.Add(this.chkTrim);
            this.flpReading.Controls.Add(this.chkEmptyNull);
            this.flpReading.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpReading.Margin = new System.Windows.Forms.Padding(0);
            this.flpReading.Name = "flpReading";
            this.flpReading.Size = new System.Drawing.Size(271, 50);
            this.flpReading.TabIndex = 12;
            //
            // chkHeader
            //
            this.chkHeader.AutoSize = true;
            this.chkHeader.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.chkHeader.Name = "chkHeader";
            this.chkHeader.TabIndex = 0;
            this.chkHeader.Text = "First row has &column names";
            this.chkHeader.UseVisualStyleBackColor = true;
            this.chkHeader.Checked = true;
            this.chkHeader.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkHeader.CheckedChanged += new System.EventHandler(this.FileOption_Changed);
            this.flpReading.SetFlowBreak(this.chkHeader, true);
            //
            // chkTrim
            //
            this.chkTrim.AutoSize = true;
            this.chkTrim.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.chkTrim.Name = "chkTrim";
            this.chkTrim.TabIndex = 1;
            this.chkTrim.Text = "Tri&m spaces";
            this.chkTrim.UseVisualStyleBackColor = true;
            this.chkTrim.Checked = true;
            this.chkTrim.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkTrim.CheckedChanged += new System.EventHandler(this.Options_Changed);
            //
            // chkEmptyNull
            //
            this.chkEmptyNull.AutoSize = true;
            this.chkEmptyNull.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.chkEmptyNull.Name = "chkEmptyNull";
            this.chkEmptyNull.TabIndex = 2;
            this.chkEmptyNull.Text = "Empty te&xt is empty";
            this.chkEmptyNull.UseVisualStyleBackColor = true;
            this.chkEmptyNull.Checked = true;
            this.chkEmptyNull.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkEmptyNull.CheckedChanged += new System.EventHandler(this.Options_Changed);
            //
            // lblCulture
            //
            this.lblCulture.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblCulture.AutoSize = true;
            this.lblCulture.Name = "lblCulture";
            this.lblCulture.TabIndex = 13;
            this.lblCulture.Text = "Culture";
            //
            // flpCulture
            //
            this.flpCulture.Controls.Add(this.cboCulture);
            this.flpCulture.Controls.Add(this.lblDateFormat);
            this.flpCulture.Controls.Add(this.txtDateFormat);
            this.flpCulture.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpCulture.Margin = new System.Windows.Forms.Padding(0);
            this.flpCulture.Name = "flpCulture";
            this.flpCulture.Size = new System.Drawing.Size(271, 32);
            this.flpCulture.TabIndex = 14;
            this.flpCulture.WrapContents = false;
            //
            // cboCulture
            //
            this.cboCulture.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.cboCulture.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this.cboCulture.Name = "cboCulture";
            this.cboCulture.Size = new System.Drawing.Size(96, 23);
            this.cboCulture.TabIndex = 0;
            this.cboCulture.MaxLength = 20;
            this.cboCulture.TextChanged += new System.EventHandler(this.Options_Changed);
            //
            // lblDateFormat
            //
            this.lblDateFormat.AutoSize = true;
            this.lblDateFormat.Margin = new System.Windows.Forms.Padding(0, 8, 6, 0);
            this.lblDateFormat.Name = "lblDateFormat";
            this.lblDateFormat.TabIndex = 1;
            this.lblDateFormat.Text = "Date format";
            //
            // txtDateFormat
            //
            this.txtDateFormat.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.txtDateFormat.MaxLength = 40;
            this.txtDateFormat.Name = "txtDateFormat";
            this.txtDateFormat.Size = new System.Drawing.Size(80, 23);
            this.txtDateFormat.TabIndex = 2;
            this.txtDateFormat.TextChanged += new System.EventHandler(this.Options_Changed);
            //
            // lblFileInfo
            //
            this.lblFileInfo.AutoEllipsis = true;
            this.lblFileInfo.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblFileInfo.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblFileInfo.Name = "lblFileInfo";
            this.lblFileInfo.Size = new System.Drawing.Size(400, 60);
            this.lblFileInfo.TabIndex = 15;
            this.lblFileInfo.UseMnemonic = false;
            this.lblFileInfo.AutoEllipsis = false;
            //
            // cardOptions
            //
            this.cardOptions.Controls.Add(this.tlpOptions);
            this.cardOptions.Controls.Add(this.lblOptionsTitle);
            this.cardOptions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardOptions.Margin = new System.Windows.Forms.Padding(0);
            this.cardOptions.Name = "cardOptions";
            this.cardOptions.Padding = new System.Windows.Forms.Padding(16, 10, 16, 10);
            this.cardOptions.Size = new System.Drawing.Size(391, 254);
            this.cardOptions.TabIndex = 1;
            //
            // lblOptionsTitle
            //
            this.lblOptionsTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblOptionsTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblOptionsTitle.Name = "lblOptionsTitle";
            this.lblOptionsTitle.Size = new System.Drawing.Size(359, 30);
            this.lblOptionsTitle.TabIndex = 0;
            this.lblOptionsTitle.Text = "3. Import options";
            this.lblOptionsTitle.UseMnemonic = false;
            //
            // tlpOptions
            //
            this.tlpOptions.BackColor = System.Drawing.Color.White;
            this.tlpOptions.ColumnCount = 2;
            this.tlpOptions.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 88F));
            this.tlpOptions.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpOptions.Controls.Add(this.lblMode, 0, 0);
            this.tlpOptions.Controls.Add(this.cboMode, 1, 0);
            this.tlpOptions.Controls.Add(this.lblTransaction, 0, 1);
            this.tlpOptions.Controls.Add(this.cboTransaction, 1, 1);
            this.tlpOptions.Controls.Add(this.lblExisting, 0, 2);
            this.tlpOptions.Controls.Add(this.cboExisting, 1, 2);
            this.tlpOptions.Controls.Add(this.lblInvalid, 0, 3);
            this.tlpOptions.Controls.Add(this.cboInvalid, 1, 3);
            this.tlpOptions.Controls.Add(this.lblIdentity, 0, 4);
            this.tlpOptions.Controls.Add(this.cboIdentity, 1, 4);
            this.tlpOptions.Controls.Add(this.lblBatch, 0, 5);
            this.tlpOptions.Controls.Add(this.flpBatch, 1, 5);
            this.tlpOptions.Controls.Add(this.lblOptionsNote, 0, 6);
            this.tlpOptions.SetColumnSpan(this.lblOptionsNote, 2);
            this.tlpOptions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpOptions.Margin = new System.Windows.Forms.Padding(0);
            this.tlpOptions.Name = "tlpOptions";
            this.tlpOptions.RowCount = 7;
            this.tlpOptions.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpOptions.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpOptions.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpOptions.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpOptions.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpOptions.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpOptions.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpOptions.Size = new System.Drawing.Size(359, 204);
            this.tlpOptions.TabIndex = 1;
            //
            // lblMode
            //
            this.lblMode.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblMode.AutoSize = true;
            this.lblMode.Name = "lblMode";
            this.lblMode.TabIndex = 0;
            this.lblMode.Text = "&Mode";
            //
            // cboMode
            //
            this.cboMode.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.cboMode.Margin = new System.Windows.Forms.Padding(0);
            this.cboMode.Name = "cboMode";
            this.cboMode.Size = new System.Drawing.Size(200, 23);
            this.cboMode.TabIndex = 1;
            this.cboMode.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboMode.SelectedIndexChanged += new System.EventHandler(this.Options_Changed);
            //
            // lblTransaction
            //
            this.lblTransaction.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblTransaction.AutoSize = true;
            this.lblTransaction.Name = "lblTransaction";
            this.lblTransaction.TabIndex = 2;
            this.lblTransaction.Text = "Tr&ansaction";
            //
            // cboTransaction
            //
            this.cboTransaction.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.cboTransaction.Margin = new System.Windows.Forms.Padding(0);
            this.cboTransaction.Name = "cboTransaction";
            this.cboTransaction.Size = new System.Drawing.Size(200, 23);
            this.cboTransaction.TabIndex = 3;
            this.cboTransaction.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboTransaction.SelectedIndexChanged += new System.EventHandler(this.Options_Changed);
            //
            // lblExisting
            //
            this.lblExisting.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblExisting.AutoSize = true;
            this.lblExisting.Name = "lblExisting";
            this.lblExisting.TabIndex = 4;
            this.lblExisting.Text = "Existing &keys";
            //
            // cboExisting
            //
            this.cboExisting.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.cboExisting.Margin = new System.Windows.Forms.Padding(0);
            this.cboExisting.Name = "cboExisting";
            this.cboExisting.Size = new System.Drawing.Size(200, 23);
            this.cboExisting.TabIndex = 5;
            this.cboExisting.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboExisting.SelectedIndexChanged += new System.EventHandler(this.Options_Changed);
            //
            // lblInvalid
            //
            this.lblInvalid.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblInvalid.AutoSize = true;
            this.lblInvalid.Name = "lblInvalid";
            this.lblInvalid.TabIndex = 6;
            this.lblInvalid.Text = "In&valid rows";
            //
            // cboInvalid
            //
            this.cboInvalid.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.cboInvalid.Margin = new System.Windows.Forms.Padding(0);
            this.cboInvalid.Name = "cboInvalid";
            this.cboInvalid.Size = new System.Drawing.Size(200, 23);
            this.cboInvalid.TabIndex = 7;
            this.cboInvalid.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboInvalid.SelectedIndexChanged += new System.EventHandler(this.Options_Changed);
            //
            // lblIdentity
            //
            this.lblIdentity.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblIdentity.AutoSize = true;
            this.lblIdentity.Name = "lblIdentity";
            this.lblIdentity.TabIndex = 8;
            this.lblIdentity.Text = "&Identity";
            //
            // cboIdentity
            //
            this.cboIdentity.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.cboIdentity.Margin = new System.Windows.Forms.Padding(0);
            this.cboIdentity.Name = "cboIdentity";
            this.cboIdentity.Size = new System.Drawing.Size(200, 23);
            this.cboIdentity.TabIndex = 9;
            this.cboIdentity.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboIdentity.SelectedIndexChanged += new System.EventHandler(this.Options_Changed);
            //
            // lblBatch
            //
            this.lblBatch.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblBatch.AutoSize = true;
            this.lblBatch.Name = "lblBatch";
            this.lblBatch.TabIndex = 10;
            this.lblBatch.Text = "&Batch size";
            //
            // flpBatch
            //
            this.flpBatch.Controls.Add(this.nudBatchSize);
            this.flpBatch.Controls.Add(this.lblTimeout);
            this.flpBatch.Controls.Add(this.nudTimeout);
            this.flpBatch.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpBatch.Margin = new System.Windows.Forms.Padding(0);
            this.flpBatch.Name = "flpBatch";
            this.flpBatch.Size = new System.Drawing.Size(271, 32);
            this.flpBatch.TabIndex = 11;
            this.flpBatch.WrapContents = false;
            //
            // nudBatchSize
            //
            this.nudBatchSize.Increment = new decimal(new int[] { 1000, 0, 0, 0 });
            this.nudBatchSize.Margin = new System.Windows.Forms.Padding(0, 4, 6, 0);
            this.nudBatchSize.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
            this.nudBatchSize.Minimum = new decimal(new int[] { 100, 0, 0, 0 });
            this.nudBatchSize.Name = "nudBatchSize";
            this.nudBatchSize.Size = new System.Drawing.Size(84, 23);
            this.nudBatchSize.TabIndex = 0;
            this.nudBatchSize.ThousandsSeparator = true;
            this.nudBatchSize.Value = new decimal(new int[] { 5000, 0, 0, 0 });
            this.nudBatchSize.ValueChanged += new System.EventHandler(this.Options_Changed);
            //
            // lblTimeout
            //
            this.lblTimeout.AutoSize = true;
            this.lblTimeout.Margin = new System.Windows.Forms.Padding(0, 8, 6, 0);
            this.lblTimeout.Name = "lblTimeout";
            this.lblTimeout.TabIndex = 1;
            this.lblTimeout.Text = "Timeout (s)";
            //
            // nudTimeout
            //
            this.nudTimeout.Increment = new decimal(new int[] { 30, 0, 0, 0 });
            this.nudTimeout.Margin = new System.Windows.Forms.Padding(0, 4, 6, 0);
            this.nudTimeout.Maximum = new decimal(new int[] { 86400, 0, 0, 0 });
            this.nudTimeout.Minimum = new decimal(new int[] { 30, 0, 0, 0 });
            this.nudTimeout.Name = "nudTimeout";
            this.nudTimeout.Size = new System.Drawing.Size(70, 23);
            this.nudTimeout.TabIndex = 2;
            this.nudTimeout.ThousandsSeparator = true;
            this.nudTimeout.Value = new decimal(new int[] { 300, 0, 0, 0 });
            this.nudTimeout.ValueChanged += new System.EventHandler(this.Options_Changed);
            //
            // lblOptionsNote
            //
            this.lblOptionsNote.AutoEllipsis = true;
            this.lblOptionsNote.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblOptionsNote.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblOptionsNote.Name = "lblOptionsNote";
            this.lblOptionsNote.Size = new System.Drawing.Size(400, 30);
            this.lblOptionsNote.TabIndex = 12;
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
            this.cardWork.Size = new System.Drawing.Size(657, 646);
            this.cardWork.TabIndex = 1;
            //
            // lblWorkTitle
            //
            this.lblWorkTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblWorkTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblWorkTitle.Name = "lblWorkTitle";
            this.lblWorkTitle.Size = new System.Drawing.Size(625, 30);
            this.lblWorkTitle.TabIndex = 0;
            this.lblWorkTitle.Text = "2. Preview, mapping and validation";
            this.lblWorkTitle.UseMnemonic = false;
            //
            // tlpWork
            //
            this.tlpWork.BackColor = System.Drawing.Color.White;
            this.tlpWork.ColumnCount = 1;
            this.tlpWork.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpWork.Controls.Add(this.tabWork, 0, 0);
            this.tlpWork.Controls.Add(this.tlpConfirm, 0, 1);
            this.tlpWork.Controls.Add(this.flpActions, 0, 2);
            this.tlpWork.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpWork.Margin = new System.Windows.Forms.Padding(0);
            this.tlpWork.Name = "tlpWork";
            this.tlpWork.RowCount = 3;
            this.tlpWork.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpWork.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 64F));
            this.tlpWork.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 48F));
            this.tlpWork.Size = new System.Drawing.Size(625, 596);
            this.tlpWork.TabIndex = 1;
            //
            // tabWork
            //
            this.tabWork.Controls.Add(this.tabPreview);
            this.tabWork.Controls.Add(this.tabMapping);
            this.tabWork.Controls.Add(this.tabValidation);
            this.tabWork.Controls.Add(this.tabLog);
            this.tabWork.Controls.Add(this.tabHistory);
            this.tabWork.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabWork.Name = "tabWork";
            this.tabWork.SelectedIndex = 0;
            this.tabWork.Size = new System.Drawing.Size(625, 484);
            this.tabWork.TabIndex = 0;
            this.tabWork.SelectedIndexChanged += new System.EventHandler(this.TabWork_SelectedIndexChanged);
            //
            // tabPreview
            //
            this.tabPreview.Controls.Add(this.dgvPreview);
            this.tabPreview.Controls.Add(this.lblPreviewNote);
            this.tabPreview.Name = "tabPreview";
            this.tabPreview.Padding = new System.Windows.Forms.Padding(6);
            this.tabPreview.Size = new System.Drawing.Size(617, 456);
            this.tabPreview.TabIndex = 0;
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
            this.dgvPreview.Size = new System.Drawing.Size(605, 420);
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
            // tabMapping
            //
            this.tabMapping.Controls.Add(this.dgvMapping);
            this.tabMapping.Controls.Add(this.flpMappingActions);
            this.tabMapping.Name = "tabMapping";
            this.tabMapping.Padding = new System.Windows.Forms.Padding(6);
            this.tabMapping.Size = new System.Drawing.Size(617, 456);
            this.tabMapping.TabIndex = 1;
            this.tabMapping.Text = "Column mapping";
            this.tabMapping.UseVisualStyleBackColor = true;
            //
            // flpMappingActions
            //
            this.flpMappingActions.Controls.Add(this.btnAutoMap);
            this.flpMappingActions.Controls.Add(this.btnClearMapping);
            this.flpMappingActions.Controls.Add(this.lblMappingNote);
            this.flpMappingActions.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpMappingActions.Margin = new System.Windows.Forms.Padding(0);
            this.flpMappingActions.Name = "flpMappingActions";
            this.flpMappingActions.Size = new System.Drawing.Size(605, 38);
            this.flpMappingActions.TabIndex = 0;
            this.flpMappingActions.WrapContents = false;
            //
            // btnAutoMap
            //
            this.btnAutoMap.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnAutoMap.Name = "btnAutoMap";
            this.btnAutoMap.Size = new System.Drawing.Size(96, 30);
            this.btnAutoMap.TabIndex = 0;
            this.btnAutoMap.Text = "&Auto map";
            this.btnAutoMap.Click += new System.EventHandler(this.BtnAutoMap_Click);
            //
            // btnClearMapping
            //
            this.btnClearMapping.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnClearMapping.Name = "btnClearMapping";
            this.btnClearMapping.Size = new System.Drawing.Size(76, 30);
            this.btnClearMapping.TabIndex = 1;
            this.btnClearMapping.Text = "C&lear";
            this.btnClearMapping.Click += new System.EventHandler(this.BtnClearMapping_Click);
            //
            // lblMappingNote
            //
            this.lblMappingNote.AutoSize = true;
            this.lblMappingNote.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblMappingNote.Margin = new System.Windows.Forms.Padding(6, 8, 0, 0);
            this.lblMappingNote.Name = "lblMappingNote";
            this.lblMappingNote.TabIndex = 2;
            this.lblMappingNote.UseMnemonic = false;
            //
            // dgvMapping
            //
            this.dgvMapping.AllowUserToAddRows = false;
            this.dgvMapping.AllowUserToDeleteRows = false;
            this.dgvMapping.AllowUserToResizeRows = false;
            this.dgvMapping.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvMapping.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colMapTarget,
            this.colMapType,
            this.colMapSource,
            this.colMapKey,
            this.colMapEmpty,
            this.colMapInfo});
            this.dgvMapping.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvMapping.Margin = new System.Windows.Forms.Padding(0);
            this.dgvMapping.MultiSelect = false;
            this.dgvMapping.Name = "dgvMapping";
            this.dgvMapping.RowHeadersVisible = false;
            this.dgvMapping.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvMapping.Size = new System.Drawing.Size(605, 380);
            this.dgvMapping.TabIndex = 1;
            this.dgvMapping.CellValueChanged += new System.Windows.Forms.DataGridViewCellEventHandler(this.DgvMapping_CellValueChanged);
            this.dgvMapping.CurrentCellDirtyStateChanged += new System.EventHandler(this.DgvMapping_CurrentCellDirtyStateChanged);
            this.dgvMapping.DataError += new System.Windows.Forms.DataGridViewDataErrorEventHandler(this.DgvMapping_DataError);
            //
            // colMapTarget
            //
            this.colMapTarget.HeaderText = "Table column";
            this.colMapTarget.Name = "colMapTarget";
            this.colMapTarget.ReadOnly = true;
            this.colMapTarget.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colMapTarget.Width = 150;
            //
            // colMapType
            //
            this.colMapType.HeaderText = "Type";
            this.colMapType.Name = "colMapType";
            this.colMapType.ReadOnly = true;
            this.colMapType.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colMapType.Width = 104;
            //
            // colMapSource
            //
            this.colMapSource.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colMapSource.FillWeight = 100F;
            this.colMapSource.MinimumWidth = 60;
            this.colMapSource.HeaderText = "File column";
            this.colMapSource.Name = "colMapSource";
            this.colMapSource.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colMapKey
            //
            this.colMapKey.HeaderText = "Key";
            this.colMapKey.Name = "colMapKey";
            this.colMapKey.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colMapKey.Width = 44;
            //
            // colMapEmpty
            //
            this.colMapEmpty.HeaderText = "Empty values";
            this.colMapEmpty.Name = "colMapEmpty";
            this.colMapEmpty.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colMapEmpty.Width = 126;
            //
            // colMapInfo
            //
            this.colMapInfo.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colMapInfo.FillWeight = 80F;
            this.colMapInfo.MinimumWidth = 60;
            this.colMapInfo.HeaderText = "Notes";
            this.colMapInfo.Name = "colMapInfo";
            this.colMapInfo.ReadOnly = true;
            this.colMapInfo.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colMapSource.DisplayStyle = System.Windows.Forms.DataGridViewComboBoxDisplayStyle.ComboBox;
            this.colMapSource.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.colMapEmpty.DisplayStyle = System.Windows.Forms.DataGridViewComboBoxDisplayStyle.ComboBox;
            this.colMapEmpty.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            //
            // tabValidation
            //
            this.tabValidation.Controls.Add(this.tlpValidation);
            this.tabValidation.Name = "tabValidation";
            this.tabValidation.Padding = new System.Windows.Forms.Padding(6);
            this.tabValidation.Size = new System.Drawing.Size(617, 456);
            this.tabValidation.TabIndex = 2;
            this.tabValidation.Text = "Validation";
            this.tabValidation.UseVisualStyleBackColor = true;
            //
            // tlpValidation
            //
            this.tlpValidation.ColumnCount = 1;
            this.tlpValidation.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpValidation.Controls.Add(this.rtbValidation, 0, 0);
            this.tlpValidation.Controls.Add(this.dgvIssues, 0, 1);
            this.tlpValidation.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpValidation.Margin = new System.Windows.Forms.Padding(0);
            this.tlpValidation.Name = "tlpValidation";
            this.tlpValidation.RowCount = 2;
            this.tlpValidation.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 140F));
            this.tlpValidation.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpValidation.Size = new System.Drawing.Size(605, 444);
            this.tlpValidation.TabIndex = 0;
            //
            // rtbValidation
            //
            this.rtbValidation.BackColor = System.Drawing.Color.White;
            this.rtbValidation.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.rtbValidation.DetectUrls = false;
            this.rtbValidation.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rtbValidation.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.rtbValidation.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.rtbValidation.Name = "rtbValidation";
            this.rtbValidation.ReadOnly = true;
            this.rtbValidation.ScrollBars = System.Windows.Forms.RichTextBoxScrollBars.Vertical;
            this.rtbValidation.Size = new System.Drawing.Size(605, 134);
            this.rtbValidation.TabIndex = 0;
            this.rtbValidation.TabStop = false;
            this.rtbValidation.Text = "";
            //
            // dgvIssues
            //
            this.dgvIssues.AllowUserToAddRows = false;
            this.dgvIssues.AllowUserToDeleteRows = false;
            this.dgvIssues.AllowUserToResizeRows = false;
            this.dgvIssues.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvIssues.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colIssueRow,
            this.colIssueLocation,
            this.colIssueSeverity,
            this.colIssueColumn,
            this.colIssueMessage,
            this.colIssueValue});
            this.dgvIssues.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvIssues.Margin = new System.Windows.Forms.Padding(0);
            this.dgvIssues.MultiSelect = false;
            this.dgvIssues.Name = "dgvIssues";
            this.dgvIssues.RowHeadersVisible = false;
            this.dgvIssues.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvIssues.Size = new System.Drawing.Size(605, 304);
            this.dgvIssues.TabIndex = 1;
            this.dgvIssues.ReadOnly = true;
            this.dgvIssues.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.DgvIssues_CellFormatting);
            //
            // colIssueRow
            //
            this.colIssueRow.HeaderText = "Row";
            this.colIssueRow.Name = "colIssueRow";
            this.colIssueRow.ReadOnly = true;
            this.colIssueRow.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colIssueRow.Width = 56;
            //
            // colIssueLocation
            //
            this.colIssueLocation.HeaderText = "Location";
            this.colIssueLocation.Name = "colIssueLocation";
            this.colIssueLocation.ReadOnly = true;
            this.colIssueLocation.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colIssueLocation.Width = 96;
            //
            // colIssueSeverity
            //
            this.colIssueSeverity.HeaderText = "Severity";
            this.colIssueSeverity.Name = "colIssueSeverity";
            this.colIssueSeverity.ReadOnly = true;
            this.colIssueSeverity.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colIssueSeverity.Width = 64;
            //
            // colIssueColumn
            //
            this.colIssueColumn.HeaderText = "Column";
            this.colIssueColumn.Name = "colIssueColumn";
            this.colIssueColumn.ReadOnly = true;
            this.colIssueColumn.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colIssueColumn.Width = 112;
            //
            // colIssueMessage
            //
            this.colIssueMessage.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colIssueMessage.FillWeight = 200F;
            this.colIssueMessage.MinimumWidth = 60;
            this.colIssueMessage.HeaderText = "Problem";
            this.colIssueMessage.Name = "colIssueMessage";
            this.colIssueMessage.ReadOnly = true;
            this.colIssueMessage.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colIssueValue
            //
            this.colIssueValue.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colIssueValue.FillWeight = 80F;
            this.colIssueValue.MinimumWidth = 60;
            this.colIssueValue.HeaderText = "Value";
            this.colIssueValue.Name = "colIssueValue";
            this.colIssueValue.ReadOnly = true;
            this.colIssueValue.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // tabLog
            //
            this.tabLog.Controls.Add(this.rtbLog);
            this.tabLog.Name = "tabLog";
            this.tabLog.Padding = new System.Windows.Forms.Padding(6);
            this.tabLog.Size = new System.Drawing.Size(617, 456);
            this.tabLog.TabIndex = 3;
            this.tabLog.Text = "Import log";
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
            this.rtbLog.Size = new System.Drawing.Size(605, 444);
            this.rtbLog.TabIndex = 0;
            this.rtbLog.Text = "";
            //
            // tabHistory
            //
            this.tabHistory.Controls.Add(this.dgvHistory);
            this.tabHistory.Controls.Add(this.flpHistoryActions);
            this.tabHistory.Controls.Add(this.lblHistoryNote);
            this.tabHistory.Name = "tabHistory";
            this.tabHistory.Padding = new System.Windows.Forms.Padding(6);
            this.tabHistory.Size = new System.Drawing.Size(617, 456);
            this.tabHistory.TabIndex = 4;
            this.tabHistory.Text = "Import history";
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
            this.flpHistoryActions.Size = new System.Drawing.Size(605, 36);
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
            this.colHistMode,
            this.colHistStatus,
            this.colHistInserted,
            this.colHistUpdated,
            this.colHistDeleted,
            this.colHistSkipped,
            this.colHistRejected,
            this.colHistBy});
            this.dgvHistory.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvHistory.Margin = new System.Windows.Forms.Padding(0);
            this.dgvHistory.MultiSelect = false;
            this.dgvHistory.Name = "dgvHistory";
            this.dgvHistory.RowHeadersVisible = false;
            this.dgvHistory.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvHistory.Size = new System.Drawing.Size(605, 386);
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
            this.colHistStarted.Width = 110;
            //
            // colHistTable
            //
            this.colHistTable.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colHistTable.FillWeight = 90F;
            this.colHistTable.MinimumWidth = 60;
            this.colHistTable.HeaderText = "Database / table";
            this.colHistTable.Name = "colHistTable";
            this.colHistTable.ReadOnly = true;
            this.colHistTable.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colHistFile
            //
            this.colHistFile.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colHistFile.FillWeight = 90F;
            this.colHistFile.MinimumWidth = 60;
            this.colHistFile.HeaderText = "File";
            this.colHistFile.Name = "colHistFile";
            this.colHistFile.ReadOnly = true;
            this.colHistFile.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colHistMode
            //
            this.colHistMode.HeaderText = "Mode";
            this.colHistMode.Name = "colHistMode";
            this.colHistMode.ReadOnly = true;
            this.colHistMode.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistMode.Width = 100;
            //
            // colHistStatus
            //
            this.colHistStatus.HeaderText = "Status";
            this.colHistStatus.Name = "colHistStatus";
            this.colHistStatus.ReadOnly = true;
            this.colHistStatus.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistStatus.Width = 112;
            //
            // colHistInserted
            //
            this.colHistInserted.HeaderText = "Inserted";
            this.colHistInserted.Name = "colHistInserted";
            this.colHistInserted.ReadOnly = true;
            this.colHistInserted.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistInserted.Width = 64;
            //
            // colHistUpdated
            //
            this.colHistUpdated.HeaderText = "Updated";
            this.colHistUpdated.Name = "colHistUpdated";
            this.colHistUpdated.ReadOnly = true;
            this.colHistUpdated.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistUpdated.Width = 62;
            //
            // colHistDeleted
            //
            this.colHistDeleted.HeaderText = "Deleted";
            this.colHistDeleted.Name = "colHistDeleted";
            this.colHistDeleted.ReadOnly = true;
            this.colHistDeleted.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistDeleted.Width = 58;
            //
            // colHistSkipped
            //
            this.colHistSkipped.HeaderText = "Skipped";
            this.colHistSkipped.Name = "colHistSkipped";
            this.colHistSkipped.ReadOnly = true;
            this.colHistSkipped.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistSkipped.Width = 58;
            //
            // colHistRejected
            //
            this.colHistRejected.HeaderText = "Invalid";
            this.colHistRejected.Name = "colHistRejected";
            this.colHistRejected.ReadOnly = true;
            this.colHistRejected.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistRejected.Width = 54;
            //
            // colHistBy
            //
            this.colHistBy.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colHistBy.FillWeight = 50F;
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
            this.lblHistoryNote.TabIndex = 2;
            this.lblHistoryNote.UseMnemonic = false;
            //
            // tlpConfirm
            //
            this.tlpConfirm.ColumnCount = 2;
            this.tlpConfirm.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpConfirm.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpConfirm.Controls.Add(this.chkBackup, 0, 0);
            this.tlpConfirm.SetColumnSpan(this.chkBackup, 2);
            this.tlpConfirm.Controls.Add(this.lblConfirm, 0, 1);
            this.tlpConfirm.Controls.Add(this.txtConfirm, 1, 1);
            this.tlpConfirm.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpConfirm.Margin = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.tlpConfirm.Name = "tlpConfirm";
            this.tlpConfirm.RowCount = 2;
            this.tlpConfirm.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpConfirm.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpConfirm.Size = new System.Drawing.Size(625, 64);
            this.tlpConfirm.TabIndex = 1;
            //
            // chkBackup
            //
            this.chkBackup.AutoSize = true;
            this.chkBackup.Margin = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.chkBackup.Name = "chkBackup";
            this.chkBackup.TabIndex = 0;
            this.chkBackup.Text = "Back up the database first (full, copy-only, &verified)";
            this.chkBackup.UseVisualStyleBackColor = true;
            this.chkBackup.CheckedChanged += new System.EventHandler(this.Confirmation_Changed);
            //
            // lblConfirm
            //
            this.lblConfirm.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblConfirm.AutoSize = true;
            this.lblConfirm.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.lblConfirm.Name = "lblConfirm";
            this.lblConfirm.TabIndex = 1;
            this.lblConfirm.Text = "Confirmation follows the validation.";
            this.lblConfirm.UseMnemonic = false;
            //
            // txtConfirm
            //
            this.txtConfirm.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.txtConfirm.MaxLength = 300;
            this.txtConfirm.Name = "txtConfirm";
            this.txtConfirm.Size = new System.Drawing.Size(300, 23);
            this.txtConfirm.TabIndex = 2;
            this.txtConfirm.TextChanged += new System.EventHandler(this.Confirmation_Changed);
            //
            // flpActions
            //
            this.flpActions.Controls.Add(this.btnValidate);
            this.flpActions.Controls.Add(this.btnImport);
            this.flpActions.Controls.Add(this.btnCancel);
            this.flpActions.Controls.Add(this.btnExport);
            this.flpActions.Controls.Add(this.pbImport);
            this.flpActions.Controls.Add(this.lblProgress);
            this.flpActions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpActions.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            this.flpActions.Name = "flpActions";
            this.flpActions.Size = new System.Drawing.Size(625, 48);
            this.flpActions.TabIndex = 2;
            this.flpActions.WrapContents = false;
            //
            // btnValidate
            //
            this.btnValidate.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnValidate.Name = "btnValidate";
            this.btnValidate.Size = new System.Drawing.Size(104, 34);
            this.btnValidate.TabIndex = 0;
            this.btnValidate.Text = "Va&lidate";
            this.btnValidate.Click += new System.EventHandler(this.BtnValidate_Click);
            //
            // btnImport
            //
            this.btnImport.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnImport.Name = "btnImport";
            this.btnImport.Size = new System.Drawing.Size(104, 34);
            this.btnImport.TabIndex = 1;
            this.btnImport.Text = "&Import";
            this.btnImport.Click += new System.EventHandler(this.BtnImport_Click);
            //
            // btnCancel
            //
            this.btnCancel.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(76, 34);
            this.btnCancel.TabIndex = 2;
            this.btnCancel.Text = "&Cancel";
            this.btnCancel.Click += new System.EventHandler(this.BtnCancel_Click);
            //
            // btnExport
            //
            this.btnExport.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnExport.Name = "btnExport";
            this.btnExport.Size = new System.Drawing.Size(124, 34);
            this.btnExport.TabIndex = 3;
            this.btnExport.Text = "&Export report...";
            this.btnExport.Click += new System.EventHandler(this.BtnExport_Click);
            //
            // pbImport
            //
            this.pbImport.Margin = new System.Windows.Forms.Padding(6, 6, 6, 0);
            this.pbImport.Name = "pbImport";
            this.pbImport.Size = new System.Drawing.Size(120, 22);
            this.pbImport.TabIndex = 4;
            this.pbImport.Visible = false;
            //
            // lblProgress
            //
            this.lblProgress.AutoSize = true;
            this.lblProgress.Margin = new System.Windows.Forms.Padding(0, 9, 0, 0);
            this.lblProgress.Name = "lblProgress";
            this.lblProgress.TabIndex = 5;
            this.lblProgress.UseMnemonic = false;
            //
            // openFileDialog
            //
            this.openFileDialog.Title = "Choose the file to import";
            //
            // saveFileDialog
            //
            this.saveFileDialog.Filter = "PDF report (*.pdf)|*.pdf|Excel workbook (*.xlsx)|*.xlsx|CSV file (*.csv)|*.csv|Text file (*.txt)|*.txt";
            this.saveFileDialog.Title = "Export the import report";
            //
            // DataImportForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.ClientSize = new System.Drawing.Size(1108, 760);
            this.Controls.Add(this.tlpRoot);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "DataImportForm";
            this.Text = "Data Import";
            ((System.ComponentModel.ISupportInitialize)(this.dgvPreview)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMapping)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvIssues)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvHistory)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudBatchSize)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudTimeout)).EndInit();
            this.flpActions.ResumeLayout(false);
            this.flpActions.PerformLayout();
            this.tlpConfirm.ResumeLayout(false);
            this.tlpConfirm.PerformLayout();
            this.flpHistoryActions.ResumeLayout(false);
            this.flpHistoryActions.PerformLayout();
            this.tabHistory.ResumeLayout(false);
            this.tabHistory.PerformLayout();
            this.tabLog.ResumeLayout(false);
            this.tabLog.PerformLayout();
            this.tlpValidation.ResumeLayout(false);
            this.tlpValidation.PerformLayout();
            this.tabValidation.ResumeLayout(false);
            this.tabValidation.PerformLayout();
            this.flpMappingActions.ResumeLayout(false);
            this.flpMappingActions.PerformLayout();
            this.tabMapping.ResumeLayout(false);
            this.tabMapping.PerformLayout();
            this.tabPreview.ResumeLayout(false);
            this.tabPreview.PerformLayout();
            this.tabWork.ResumeLayout(false);
            this.tabWork.PerformLayout();
            this.tlpWork.ResumeLayout(false);
            this.tlpWork.PerformLayout();
            this.cardWork.ResumeLayout(false);
            this.cardWork.PerformLayout();
            this.flpBatch.ResumeLayout(false);
            this.flpBatch.PerformLayout();
            this.tlpOptions.ResumeLayout(false);
            this.tlpOptions.PerformLayout();
            this.cardOptions.ResumeLayout(false);
            this.cardOptions.PerformLayout();
            this.flpCulture.ResumeLayout(false);
            this.flpCulture.PerformLayout();
            this.flpReading.ResumeLayout(false);
            this.flpReading.PerformLayout();
            this.flpCsv.ResumeLayout(false);
            this.flpCsv.PerformLayout();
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
        private System.Windows.Forms.Label lblDatabase;
        private System.Windows.Forms.ComboBox cboDatabase;
        private System.Windows.Forms.Label lblTable;
        private System.Windows.Forms.ComboBox cboTable;
        private System.Windows.Forms.Label lblTableInfo;
        private System.Windows.Forms.Label lblFile;
        private System.Windows.Forms.TableLayoutPanel tlpFile;
        private System.Windows.Forms.TextBox txtFile;
        private System.Windows.Forms.Button btnBrowse;
        private System.Windows.Forms.Label lblChoice;
        private System.Windows.Forms.ComboBox cboChoice;
        private System.Windows.Forms.Label lblDelimiter;
        private System.Windows.Forms.FlowLayoutPanel flpCsv;
        private System.Windows.Forms.ComboBox cboDelimiter;
        private System.Windows.Forms.Label lblEncoding;
        private System.Windows.Forms.ComboBox cboEncoding;
        private System.Windows.Forms.Label lblReading;
        private System.Windows.Forms.FlowLayoutPanel flpReading;
        private System.Windows.Forms.CheckBox chkHeader;
        private System.Windows.Forms.CheckBox chkTrim;
        private System.Windows.Forms.CheckBox chkEmptyNull;
        private System.Windows.Forms.Label lblCulture;
        private System.Windows.Forms.FlowLayoutPanel flpCulture;
        private System.Windows.Forms.ComboBox cboCulture;
        private System.Windows.Forms.Label lblDateFormat;
        private System.Windows.Forms.TextBox txtDateFormat;
        private System.Windows.Forms.Label lblFileInfo;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardOptions;
        private System.Windows.Forms.TableLayoutPanel tlpOptions;
        private System.Windows.Forms.Label lblOptionsTitle;
        private System.Windows.Forms.Label lblMode;
        private System.Windows.Forms.ComboBox cboMode;
        private System.Windows.Forms.Label lblTransaction;
        private System.Windows.Forms.ComboBox cboTransaction;
        private System.Windows.Forms.Label lblExisting;
        private System.Windows.Forms.ComboBox cboExisting;
        private System.Windows.Forms.Label lblInvalid;
        private System.Windows.Forms.ComboBox cboInvalid;
        private System.Windows.Forms.Label lblIdentity;
        private System.Windows.Forms.ComboBox cboIdentity;
        private System.Windows.Forms.Label lblBatch;
        private System.Windows.Forms.FlowLayoutPanel flpBatch;
        private System.Windows.Forms.NumericUpDown nudBatchSize;
        private System.Windows.Forms.Label lblTimeout;
        private System.Windows.Forms.NumericUpDown nudTimeout;
        private System.Windows.Forms.Label lblOptionsNote;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardWork;
        private System.Windows.Forms.TableLayoutPanel tlpWork;
        private System.Windows.Forms.Label lblWorkTitle;
        private System.Windows.Forms.TabControl tabWork;
        private System.Windows.Forms.TabPage tabPreview;
        private System.Windows.Forms.DataGridView dgvPreview;
        private System.Windows.Forms.Label lblPreviewNote;
        private System.Windows.Forms.TabPage tabMapping;
        private System.Windows.Forms.DataGridView dgvMapping;
        private System.Windows.Forms.FlowLayoutPanel flpMappingActions;
        private System.Windows.Forms.Button btnAutoMap;
        private System.Windows.Forms.Button btnClearMapping;
        private System.Windows.Forms.Label lblMappingNote;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMapTarget;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMapType;
        private System.Windows.Forms.DataGridViewComboBoxColumn colMapSource;
        private System.Windows.Forms.DataGridViewCheckBoxColumn colMapKey;
        private System.Windows.Forms.DataGridViewComboBoxColumn colMapEmpty;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMapInfo;
        private System.Windows.Forms.TabPage tabValidation;
        private System.Windows.Forms.TableLayoutPanel tlpValidation;
        private System.Windows.Forms.RichTextBox rtbValidation;
        private System.Windows.Forms.DataGridView dgvIssues;
        private System.Windows.Forms.DataGridViewTextBoxColumn colIssueRow;
        private System.Windows.Forms.DataGridViewTextBoxColumn colIssueLocation;
        private System.Windows.Forms.DataGridViewTextBoxColumn colIssueSeverity;
        private System.Windows.Forms.DataGridViewTextBoxColumn colIssueColumn;
        private System.Windows.Forms.DataGridViewTextBoxColumn colIssueMessage;
        private System.Windows.Forms.DataGridViewTextBoxColumn colIssueValue;
        private System.Windows.Forms.TabPage tabLog;
        private System.Windows.Forms.RichTextBox rtbLog;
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
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistMode;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistStatus;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistInserted;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistUpdated;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistDeleted;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistSkipped;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistRejected;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistBy;
        private System.Windows.Forms.TableLayoutPanel tlpConfirm;
        private System.Windows.Forms.CheckBox chkBackup;
        private System.Windows.Forms.Label lblConfirm;
        private System.Windows.Forms.TextBox txtConfirm;
        private System.Windows.Forms.FlowLayoutPanel flpActions;
        private System.Windows.Forms.Button btnValidate;
        private System.Windows.Forms.Button btnImport;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.Button btnExport;
        private System.Windows.Forms.ProgressBar pbImport;
        private System.Windows.Forms.Label lblProgress;
        private System.Windows.Forms.ToolTip toolTip;
        private System.Windows.Forms.OpenFileDialog openFileDialog;
        private System.Windows.Forms.SaveFileDialog saveFileDialog;
    }
}
