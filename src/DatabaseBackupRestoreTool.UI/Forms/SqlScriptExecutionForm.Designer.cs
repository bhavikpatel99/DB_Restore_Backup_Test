namespace DatabaseBackupRestoreTool.UI.Forms
{
    partial class SqlScriptExecutionForm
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
            System.Windows.Forms.DataGridViewCellStyle rightAligned = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle rightAlignedRows = new System.Windows.Forms.DataGridViewCellStyle();
            this.tlpRoot = new System.Windows.Forms.TableLayoutPanel();
            this.cardBanner = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpBanner = new System.Windows.Forms.TableLayoutPanel();
            this.badgeSync = new DatabaseBackupRestoreTool.UI.Controls.StatusBadge();
            this.pnlBannerText = new System.Windows.Forms.Panel();
            this.lblBannerDetail = new System.Windows.Forms.Label();
            this.lblBannerTitle = new System.Windows.Forms.Label();
            this.flpBannerActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnDownload = new System.Windows.Forms.Button();
            this.btnRescan = new System.Windows.Forms.Button();
            this.btnOpenFolder = new System.Windows.Forms.Button();
            this.cardRun = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpRun = new System.Windows.Forms.TableLayoutPanel();
            this.flpRunActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnRunSelected = new System.Windows.Forms.Button();
            this.btnRunAll = new System.Windows.Forms.Button();
            this.btnStop = new System.Windows.Forms.Button();
            this.pnlTarget = new System.Windows.Forms.Panel();
            this.lblTarget = new System.Windows.Forms.Label();
            this.badgeTarget = new DatabaseBackupRestoreTool.UI.Controls.StatusBadge();
            this.flpRunTools = new System.Windows.Forms.FlowLayoutPanel();
            this.btnClearResults = new System.Windows.Forms.Button();
            this.btnViewLogs = new System.Windows.Forms.Button();
            this.flpRunOptions = new System.Windows.Forms.FlowLayoutPanel();
            this.lblPolicy = new System.Windows.Forms.Label();
            this.cboFailurePolicy = new System.Windows.Forms.ComboBox();
            this.lblTransaction = new System.Windows.Forms.Label();
            this.cboTransactionMode = new System.Windows.Forms.ComboBox();
            this.lblTimeout = new System.Windows.Forms.Label();
            this.nudTimeout = new System.Windows.Forms.NumericUpDown();
            this.lblRunHint = new System.Windows.Forms.Label();
            this.splitMain = new System.Windows.Forms.SplitContainer();
            this.cardScripts = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.dgvScripts = new System.Windows.Forms.DataGridView();
            this.colSelect = new System.Windows.Forms.DataGridViewCheckBoxColumn();
            this.colOrder = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colScriptName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colFilePath = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colLocal = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colTime = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colRows = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colError = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.lblSummary = new System.Windows.Forms.Label();
            this.pnlProgress = new System.Windows.Forms.Panel();
            this.pbProgress = new System.Windows.Forms.ProgressBar();
            this.lblProgress = new System.Windows.Forms.Label();
            this.btnCancelProgress = new System.Windows.Forms.Button();
            this.flpToolbar = new System.Windows.Forms.FlowLayoutPanel();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.btnSelectAll = new System.Windows.Forms.Button();
            this.btnDeselectAll = new System.Windows.Forms.Button();
            this.chkOnlyDifferences = new System.Windows.Forms.CheckBox();
            this.btnMoveUp = new System.Windows.Forms.Button();
            this.btnMoveDown = new System.Windows.Forms.Button();
            this.btnResetOrder = new System.Windows.Forms.Button();
            this.lblScriptsTitle = new System.Windows.Forms.Label();
            this.tlpBottom = new System.Windows.Forms.TableLayoutPanel();
            this.cardPreview = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.rtbPreview = new System.Windows.Forms.RichTextBox();
            this.flpPreviewActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnPreview = new System.Windows.Forms.Button();
            this.btnCompare = new System.Windows.Forms.Button();
            this.btnOpenFile = new System.Windows.Forms.Button();
            this.tlpFileInfo = new System.Windows.Forms.TableLayoutPanel();
            this.pnlPreviewHeader = new System.Windows.Forms.Panel();
            this.lblPreviewTitle = new System.Windows.Forms.Label();
            this.badgeFileState = new DatabaseBackupRestoreTool.UI.Controls.StatusBadge();
            this.cardLog = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.rtbLog = new System.Windows.Forms.RichTextBox();
            this.pnlLogHeader = new System.Windows.Forms.Panel();
            this.lblLogTitle = new System.Windows.Forms.Label();
            this.badgeRun = new DatabaseBackupRestoreTool.UI.Controls.StatusBadge();
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.tlpRoot.SuspendLayout();
            this.cardBanner.SuspendLayout();
            this.tlpBanner.SuspendLayout();
            this.pnlBannerText.SuspendLayout();
            this.flpBannerActions.SuspendLayout();
            this.cardRun.SuspendLayout();
            this.tlpRun.SuspendLayout();
            this.flpRunActions.SuspendLayout();
            this.pnlTarget.SuspendLayout();
            this.flpRunTools.SuspendLayout();
            this.flpRunOptions.SuspendLayout();
            this.splitMain.SuspendLayout();
            this.cardScripts.SuspendLayout();
            this.pnlProgress.SuspendLayout();
            this.flpToolbar.SuspendLayout();
            this.tlpBottom.SuspendLayout();
            this.cardPreview.SuspendLayout();
            this.flpPreviewActions.SuspendLayout();
            this.pnlPreviewHeader.SuspendLayout();
            this.cardLog.SuspendLayout();
            this.pnlLogHeader.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).BeginInit();
            this.splitMain.Panel1.SuspendLayout();
            this.splitMain.Panel2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvScripts)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudTimeout)).BeginInit();
            this.SuspendLayout();
            //
            // tlpRoot
            //
            this.tlpRoot.ColumnCount = 1;
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRoot.Controls.Add(this.cardBanner, 0, 0);
            this.tlpRoot.Controls.Add(this.cardRun, 0, 1);
            this.tlpRoot.Controls.Add(this.splitMain, 0, 2);
            this.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpRoot.Name = "tlpRoot";
            this.tlpRoot.Padding = new System.Windows.Forms.Padding(24, 16, 24, 20);
            this.tlpRoot.RowCount = 3;
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 78F));
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 108F));
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRoot.Size = new System.Drawing.Size(1108, 760);
            this.tlpRoot.TabIndex = 0;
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
            this.tlpBanner.Controls.Add(this.badgeSync, 0, 0);
            this.tlpBanner.Controls.Add(this.pnlBannerText, 1, 0);
            this.tlpBanner.Controls.Add(this.flpBannerActions, 2, 0);
            this.tlpBanner.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpBanner.Name = "tlpBanner";
            this.tlpBanner.RowCount = 1;
            this.tlpBanner.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpBanner.Size = new System.Drawing.Size(1032, 50);
            this.tlpBanner.TabIndex = 0;
            //
            // badgeSync
            //
            this.badgeSync.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.badgeSync.Margin = new System.Windows.Forms.Padding(0, 3, 12, 3);
            this.badgeSync.Name = "badgeSync";
            this.badgeSync.TabIndex = 0;
            this.badgeSync.Text = "No repository";
            //
            // pnlBannerText
            //
            this.pnlBannerText.Controls.Add(this.lblBannerDetail);
            this.pnlBannerText.Controls.Add(this.lblBannerTitle);
            this.pnlBannerText.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlBannerText.Margin = new System.Windows.Forms.Padding(0);
            this.pnlBannerText.Name = "pnlBannerText";
            this.pnlBannerText.Size = new System.Drawing.Size(600, 50);
            this.pnlBannerText.TabIndex = 1;
            //
            // lblBannerDetail
            //
            this.lblBannerDetail.AutoEllipsis = true;
            this.lblBannerDetail.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblBannerDetail.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblBannerDetail.Name = "lblBannerDetail";
            this.lblBannerDetail.Size = new System.Drawing.Size(600, 28);
            this.lblBannerDetail.TabIndex = 1;
            this.lblBannerDetail.UseMnemonic = false;
            //
            // lblBannerTitle
            //
            this.lblBannerTitle.AutoEllipsis = true;
            this.lblBannerTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblBannerTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.lblBannerTitle.Name = "lblBannerTitle";
            this.lblBannerTitle.Size = new System.Drawing.Size(600, 22);
            this.lblBannerTitle.TabIndex = 0;
            this.lblBannerTitle.Text = "No repository selected";
            this.lblBannerTitle.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            this.lblBannerTitle.UseMnemonic = false;
            //
            // flpBannerActions
            //
            this.flpBannerActions.Controls.Add(this.btnDownload);
            this.flpBannerActions.Controls.Add(this.btnRescan);
            this.flpBannerActions.Controls.Add(this.btnOpenFolder);
            this.flpBannerActions.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.flpBannerActions.AutoSize = true;
            this.flpBannerActions.Margin = new System.Windows.Forms.Padding(0);
            this.flpBannerActions.Name = "flpBannerActions";
            this.flpBannerActions.Size = new System.Drawing.Size(410, 36);
            this.flpBannerActions.TabIndex = 2;
            this.flpBannerActions.WrapContents = false;
            //
            // btnDownload
            //
            this.btnDownload.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnDownload.Name = "btnDownload";
            this.btnDownload.Size = new System.Drawing.Size(150, 34);
            this.btnDownload.TabIndex = 0;
            this.btnDownload.Text = "&Download scripts";
            this.btnDownload.Click += new System.EventHandler(this.BtnDownload_Click);
            //
            // btnRescan
            //
            this.btnRescan.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnRescan.Name = "btnRescan";
            this.btnRescan.Size = new System.Drawing.Size(120, 34);
            this.btnRescan.TabIndex = 1;
            this.btnRescan.Text = "Refresh Scrip&ts";
            this.btnRescan.Click += new System.EventHandler(this.BtnRescan_Click);
            //
            // btnOpenFolder
            //
            this.btnOpenFolder.Margin = new System.Windows.Forms.Padding(0);
            this.btnOpenFolder.Name = "btnOpenFolder";
            this.btnOpenFolder.Size = new System.Drawing.Size(110, 34);
            this.btnOpenFolder.TabIndex = 2;
            this.btnOpenFolder.Text = "Open &folder";
            this.btnOpenFolder.Click += new System.EventHandler(this.BtnOpenFolder_Click);
            //
            // cardRun
            //
            this.cardRun.Controls.Add(this.tlpRun);
            this.cardRun.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardRun.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this.cardRun.Name = "cardRun";
            this.cardRun.Padding = new System.Windows.Forms.Padding(16, 10, 12, 8);
            this.cardRun.Size = new System.Drawing.Size(1060, 96);
            this.cardRun.TabIndex = 1;
            //
            // tlpRun
            //
            this.tlpRun.BackColor = System.Drawing.Color.White;
            this.tlpRun.ColumnCount = 3;
            this.tlpRun.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpRun.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRun.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpRun.Controls.Add(this.flpRunActions, 0, 0);
            this.tlpRun.Controls.Add(this.pnlTarget, 1, 0);
            this.tlpRun.Controls.Add(this.flpRunTools, 2, 0);
            this.tlpRun.Controls.Add(this.flpRunOptions, 0, 1);
            this.tlpRun.SetColumnSpan(this.flpRunOptions, 3);
            this.tlpRun.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpRun.Name = "tlpRun";
            this.tlpRun.RowCount = 2;
            this.tlpRun.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 42F));
            this.tlpRun.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRun.Size = new System.Drawing.Size(1032, 78);
            this.tlpRun.TabIndex = 0;
            //
            // flpRunActions
            //
            this.flpRunActions.Controls.Add(this.btnRunSelected);
            this.flpRunActions.Controls.Add(this.btnRunAll);
            this.flpRunActions.Controls.Add(this.btnStop);
            this.flpRunActions.AutoSize = true;
            this.flpRunActions.Margin = new System.Windows.Forms.Padding(0);
            this.flpRunActions.Name = "flpRunActions";
            this.flpRunActions.Size = new System.Drawing.Size(390, 40);
            this.flpRunActions.TabIndex = 0;
            this.flpRunActions.WrapContents = false;
            //
            // btnRunSelected
            //
            this.btnRunSelected.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnRunSelected.Name = "btnRunSelected";
            this.btnRunSelected.Size = new System.Drawing.Size(124, 34);
            this.btnRunSelected.TabIndex = 0;
            this.btnRunSelected.Text = "&Run Selected";
            this.btnRunSelected.Click += new System.EventHandler(this.BtnRunSelected_Click);
            //
            // btnRunAll
            //
            this.btnRunAll.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnRunAll.Name = "btnRunAll";
            this.btnRunAll.Size = new System.Drawing.Size(96, 34);
            this.btnRunAll.TabIndex = 1;
            this.btnRunAll.Text = "Run &All";
            this.btnRunAll.Click += new System.EventHandler(this.BtnRunAll_Click);
            //
            // btnStop
            //
            this.btnStop.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnStop.Name = "btnStop";
            this.btnStop.Size = new System.Drawing.Size(126, 34);
            this.btnStop.TabIndex = 2;
            this.btnStop.Text = "&Stop Execution";
            this.btnStop.Click += new System.EventHandler(this.BtnStop_Click);
            //
            // pnlTarget
            //
            this.pnlTarget.BackColor = System.Drawing.Color.White;
            this.pnlTarget.Controls.Add(this.lblTarget);
            this.pnlTarget.Controls.Add(this.badgeTarget);
            this.pnlTarget.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlTarget.Margin = new System.Windows.Forms.Padding(12, 0, 12, 0);
            this.pnlTarget.Name = "pnlTarget";
            this.pnlTarget.Size = new System.Drawing.Size(400, 42);
            this.pnlTarget.TabIndex = 1;
            //
            // lblTarget
            //
            this.lblTarget.AutoEllipsis = true;
            this.lblTarget.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblTarget.Name = "lblTarget";
            this.lblTarget.Padding = new System.Windows.Forms.Padding(8, 0, 0, 6);
            this.lblTarget.Size = new System.Drawing.Size(300, 42);
            this.lblTarget.TabIndex = 1;
            this.lblTarget.Text = "No database connection";
            this.lblTarget.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblTarget.UseMnemonic = false;
            //
            // badgeTarget
            //
            this.badgeTarget.Dock = System.Windows.Forms.DockStyle.Left;
            this.badgeTarget.Margin = new System.Windows.Forms.Padding(0);
            this.badgeTarget.Name = "badgeTarget";
            this.badgeTarget.TabIndex = 0;
            this.badgeTarget.Text = "Not connected";
            //
            // flpRunTools
            //
            this.flpRunTools.Controls.Add(this.btnClearResults);
            this.flpRunTools.Controls.Add(this.btnViewLogs);
            this.flpRunTools.AutoSize = true;
            this.flpRunTools.Margin = new System.Windows.Forms.Padding(0);
            this.flpRunTools.Name = "flpRunTools";
            this.flpRunTools.Size = new System.Drawing.Size(230, 40);
            this.flpRunTools.TabIndex = 2;
            this.flpRunTools.WrapContents = false;
            //
            // btnClearResults
            //
            this.btnClearResults.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnClearResults.Name = "btnClearResults";
            this.btnClearResults.Size = new System.Drawing.Size(116, 34);
            this.btnClearResults.TabIndex = 0;
            this.btnClearResults.Text = "&Clear Results";
            this.btnClearResults.Click += new System.EventHandler(this.BtnClearResults_Click);
            //
            // btnViewLogs
            //
            this.btnViewLogs.Margin = new System.Windows.Forms.Padding(0);
            this.btnViewLogs.Name = "btnViewLogs";
            this.btnViewLogs.Size = new System.Drawing.Size(100, 34);
            this.btnViewLogs.TabIndex = 1;
            this.btnViewLogs.Text = "&View Logs";
            this.btnViewLogs.Click += new System.EventHandler(this.BtnViewLogs_Click);
            //
            // flpRunOptions
            //
            this.flpRunOptions.Controls.Add(this.lblPolicy);
            this.flpRunOptions.Controls.Add(this.cboFailurePolicy);
            this.flpRunOptions.Controls.Add(this.lblTransaction);
            this.flpRunOptions.Controls.Add(this.cboTransactionMode);
            this.flpRunOptions.Controls.Add(this.lblTimeout);
            this.flpRunOptions.Controls.Add(this.nudTimeout);
            this.flpRunOptions.Controls.Add(this.lblRunHint);
            this.flpRunOptions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpRunOptions.Margin = new System.Windows.Forms.Padding(0);
            this.flpRunOptions.Name = "flpRunOptions";
            this.flpRunOptions.Size = new System.Drawing.Size(1032, 36);
            this.flpRunOptions.TabIndex = 3;
            this.flpRunOptions.WrapContents = false;
            //
            // lblPolicy
            //
            this.lblPolicy.AutoSize = true;
            this.lblPolicy.Margin = new System.Windows.Forms.Padding(0, 8, 6, 0);
            this.lblPolicy.Name = "lblPolicy";
            this.lblPolicy.TabIndex = 0;
            this.lblPolicy.Text = "If a script fails:";
            //
            // cboFailurePolicy
            //
            this.cboFailurePolicy.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboFailurePolicy.Margin = new System.Windows.Forms.Padding(0, 4, 18, 0);
            this.cboFailurePolicy.Name = "cboFailurePolicy";
            this.cboFailurePolicy.Size = new System.Drawing.Size(170, 23);
            this.cboFailurePolicy.TabIndex = 1;
            //
            // lblTransaction
            //
            this.lblTransaction.AutoSize = true;
            this.lblTransaction.Margin = new System.Windows.Forms.Padding(0, 8, 6, 0);
            this.lblTransaction.Name = "lblTransaction";
            this.lblTransaction.TabIndex = 2;
            this.lblTransaction.Text = "Transactions:";
            //
            // cboTransactionMode
            //
            this.cboTransactionMode.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboTransactionMode.Margin = new System.Windows.Forms.Padding(0, 4, 18, 0);
            this.cboTransactionMode.Name = "cboTransactionMode";
            this.cboTransactionMode.Size = new System.Drawing.Size(190, 23);
            this.cboTransactionMode.TabIndex = 3;
            //
            // lblTimeout
            //
            this.lblTimeout.AutoSize = true;
            this.lblTimeout.Margin = new System.Windows.Forms.Padding(0, 8, 6, 0);
            this.lblTimeout.Name = "lblTimeout";
            this.lblTimeout.TabIndex = 4;
            this.lblTimeout.Text = "Command timeout (s):";
            //
            // nudTimeout
            //
            this.nudTimeout.Margin = new System.Windows.Forms.Padding(0, 4, 18, 0);
            this.nudTimeout.Maximum = new decimal(new int[] { 86400, 0, 0, 0 });
            this.nudTimeout.Name = "nudTimeout";
            this.nudTimeout.Size = new System.Drawing.Size(84, 23);
            this.nudTimeout.TabIndex = 5;
            this.nudTimeout.Value = new decimal(new int[] { 300, 0, 0, 0 });
            //
            // lblRunHint
            //
            this.lblRunHint.AutoSize = true;
            this.lblRunHint.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            this.lblRunHint.Name = "lblRunHint";
            this.lblRunHint.TabIndex = 6;
            this.lblRunHint.Text = "Scripts never run automatically; every run is reviewed first.";
            //
            // splitMain
            //
            this.splitMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitMain.Margin = new System.Windows.Forms.Padding(0);
            this.splitMain.Name = "splitMain";
            this.splitMain.Orientation = System.Windows.Forms.Orientation.Horizontal;
            this.splitMain.Panel1.Controls.Add(this.cardScripts);
            this.splitMain.Panel1MinSize = 160;
            this.splitMain.Panel2.Controls.Add(this.tlpBottom);
            this.splitMain.Panel2MinSize = 150;
            this.splitMain.Size = new System.Drawing.Size(1060, 538);
            this.splitMain.SplitterDistance = 300;
            this.splitMain.SplitterWidth = 10;
            this.splitMain.TabIndex = 2;
            //
            // cardScripts
            //
            this.cardScripts.Controls.Add(this.dgvScripts);
            this.cardScripts.Controls.Add(this.lblSummary);
            this.cardScripts.Controls.Add(this.pnlProgress);
            this.cardScripts.Controls.Add(this.flpToolbar);
            this.cardScripts.Controls.Add(this.lblScriptsTitle);
            this.cardScripts.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardScripts.Margin = new System.Windows.Forms.Padding(0);
            this.cardScripts.Name = "cardScripts";
            this.cardScripts.Padding = new System.Windows.Forms.Padding(16, 10, 16, 6);
            this.cardScripts.Size = new System.Drawing.Size(1060, 300);
            this.cardScripts.TabIndex = 0;
            //
            // dgvScripts
            //
            this.dgvScripts.AllowUserToAddRows = false;
            this.dgvScripts.AllowUserToDeleteRows = false;
            this.dgvScripts.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvScripts.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colSelect,
            this.colOrder,
            this.colScriptName,
            this.colFilePath,
            this.colLocal,
            this.colStatus,
            this.colTime,
            this.colRows,
            this.colError});
            this.dgvScripts.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvScripts.Name = "dgvScripts";
            this.dgvScripts.RowHeadersVisible = false;
            this.dgvScripts.Size = new System.Drawing.Size(1028, 160);
            this.dgvScripts.TabIndex = 2;
            this.dgvScripts.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.DgvScripts_CellFormatting);
            this.dgvScripts.CellValueChanged += new System.Windows.Forms.DataGridViewCellEventHandler(this.DgvScripts_CellValueChanged);
            this.dgvScripts.CurrentCellDirtyStateChanged += new System.EventHandler(this.DgvScripts_CurrentCellDirtyStateChanged);
            this.dgvScripts.SelectionChanged += new System.EventHandler(this.DgvScripts_SelectionChanged);
            this.dgvScripts.CellDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.DgvScripts_CellDoubleClick);
            this.dgvScripts.KeyDown += new System.Windows.Forms.KeyEventHandler(this.DgvScripts_KeyDown);
            //
            // colSelect
            //
            this.colSelect.HeaderText = "Select";
            this.colSelect.Name = "colSelect";
            this.colSelect.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colSelect.Width = 48;
            //
            // colOrder
            //
            this.colOrder.HeaderText = "#";
            this.colOrder.Name = "colOrder";
            this.colOrder.ReadOnly = true;
            this.colOrder.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colOrder.Width = 36;
            //
            // colScriptName
            //
            this.colScriptName.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colScriptName.FillWeight = 100F;
            this.colScriptName.MinimumWidth = 140;
            this.colScriptName.HeaderText = "Script name";
            this.colScriptName.Name = "colScriptName";
            this.colScriptName.ReadOnly = true;
            this.colScriptName.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colFilePath
            //
            this.colFilePath.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colFilePath.FillWeight = 90F;
            this.colFilePath.MinimumWidth = 120;
            this.colFilePath.HeaderText = "File path";
            this.colFilePath.Name = "colFilePath";
            this.colFilePath.ReadOnly = true;
            this.colFilePath.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colLocal
            //
            this.colLocal.HeaderText = "Local copy";
            this.colLocal.Name = "colLocal";
            this.colLocal.ReadOnly = true;
            this.colLocal.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colLocal.Width = 124;
            //
            // colStatus
            //
            this.colStatus.HeaderText = "Status";
            this.colStatus.Name = "colStatus";
            this.colStatus.ReadOnly = true;
            this.colStatus.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colStatus.Width = 84;
            //
            // colTime
            //
            this.colTime.HeaderText = "Execution time";
            this.colTime.Name = "colTime";
            this.colTime.ReadOnly = true;
            this.colTime.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colTime.Width = 100;
            //
            // colRows
            //
            this.colRows.HeaderText = "Rows affected";
            this.colRows.Name = "colRows";
            this.colRows.ReadOnly = true;
            this.colRows.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colRows.Width = 96;
            //
            // colError
            //
            this.colError.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colError.FillWeight = 130F;
            this.colError.MinimumWidth = 140;
            this.colError.HeaderText = "Error";
            this.colError.Name = "colError";
            this.colError.ReadOnly = true;
            this.colError.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            rightAligned.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            rightAlignedRows.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            this.colOrder.DefaultCellStyle = rightAligned;
            this.colTime.DefaultCellStyle = rightAlignedRows;
            this.colRows.DefaultCellStyle = rightAlignedRows;
            //
            // lblSummary
            //
            this.lblSummary.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.lblSummary.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblSummary.Name = "lblSummary";
            this.lblSummary.Size = new System.Drawing.Size(1028, 24);
            this.lblSummary.TabIndex = 4;
            this.lblSummary.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblSummary.UseMnemonic = false;
            //
            // pnlProgress
            //
            this.pnlProgress.Controls.Add(this.lblProgress);
            this.pnlProgress.Controls.Add(this.pbProgress);
            this.pnlProgress.Controls.Add(this.btnCancelProgress);
            this.pnlProgress.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlProgress.Name = "pnlProgress";
            this.pnlProgress.Padding = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.pnlProgress.Size = new System.Drawing.Size(1028, 34);
            this.pnlProgress.TabIndex = 3;
            this.pnlProgress.Visible = false;
            //
            // lblProgress
            //
            this.lblProgress.AutoEllipsis = true;
            this.lblProgress.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblProgress.Name = "lblProgress";
            this.lblProgress.Padding = new System.Windows.Forms.Padding(8, 0, 0, 0);
            this.lblProgress.Size = new System.Drawing.Size(650, 28);
            this.lblProgress.TabIndex = 1;
            this.lblProgress.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblProgress.UseMnemonic = false;
            //
            // pbProgress
            //
            this.pbProgress.Dock = System.Windows.Forms.DockStyle.Left;
            this.pbProgress.Name = "pbProgress";
            this.pbProgress.Size = new System.Drawing.Size(300, 28);
            this.pbProgress.TabIndex = 0;
            //
            // btnCancelProgress
            //
            this.btnCancelProgress.Dock = System.Windows.Forms.DockStyle.Right;
            this.btnCancelProgress.Name = "btnCancelProgress";
            this.btnCancelProgress.Size = new System.Drawing.Size(80, 28);
            this.btnCancelProgress.TabIndex = 2;
            this.btnCancelProgress.Text = "Cancel";
            this.btnCancelProgress.Click += new System.EventHandler(this.BtnCancelProgress_Click);
            //
            // flpToolbar
            //
            this.flpToolbar.Controls.Add(this.txtSearch);
            this.flpToolbar.Controls.Add(this.btnSelectAll);
            this.flpToolbar.Controls.Add(this.btnDeselectAll);
            this.flpToolbar.Controls.Add(this.chkOnlyDifferences);
            this.flpToolbar.Controls.Add(this.btnMoveUp);
            this.flpToolbar.Controls.Add(this.btnMoveDown);
            this.flpToolbar.Controls.Add(this.btnResetOrder);
            this.flpToolbar.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpToolbar.Name = "flpToolbar";
            this.flpToolbar.Padding = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.flpToolbar.Size = new System.Drawing.Size(1028, 40);
            this.flpToolbar.TabIndex = 1;
            this.flpToolbar.WrapContents = false;
            //
            // txtSearch
            //
            this.txtSearch.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this.txtSearch.MaxLength = 200;
            this.txtSearch.Name = "txtSearch";
            this.txtSearch.Size = new System.Drawing.Size(220, 23);
            this.txtSearch.TabIndex = 0;
            this.txtSearch.TextChanged += new System.EventHandler(this.TxtSearch_TextChanged);
            //
            // btnSelectAll
            //
            this.btnSelectAll.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnSelectAll.Name = "btnSelectAll";
            this.btnSelectAll.Size = new System.Drawing.Size(92, 30);
            this.btnSelectAll.TabIndex = 1;
            this.btnSelectAll.Text = "S&elect all";
            this.btnSelectAll.Click += new System.EventHandler(this.BtnSelectAll_Click);
            //
            // btnDeselectAll
            //
            this.btnDeselectAll.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnDeselectAll.Name = "btnDeselectAll";
            this.btnDeselectAll.Size = new System.Drawing.Size(100, 30);
            this.btnDeselectAll.TabIndex = 2;
            this.btnDeselectAll.Text = "Dese&lect all";
            this.btnDeselectAll.Click += new System.EventHandler(this.BtnDeselectAll_Click);
            //
            // chkOnlyDifferences
            //
            this.chkOnlyDifferences.AutoSize = true;
            this.chkOnlyDifferences.Margin = new System.Windows.Forms.Padding(8, 8, 18, 0);
            this.chkOnlyDifferences.Name = "chkOnlyDifferences";
            this.chkOnlyDifferences.TabIndex = 3;
            this.chkOnlyDifferences.Text = "Only d&ifferences";
            this.chkOnlyDifferences.UseVisualStyleBackColor = true;
            this.chkOnlyDifferences.CheckedChanged += new System.EventHandler(this.ChkOnlyDifferences_CheckedChanged);
            //
            // btnMoveUp
            //
            this.btnMoveUp.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnMoveUp.Name = "btnMoveUp";
            this.btnMoveUp.Size = new System.Drawing.Size(86, 30);
            this.btnMoveUp.TabIndex = 4;
            this.btnMoveUp.Text = "Move &up";
            this.btnMoveUp.Click += new System.EventHandler(this.BtnMoveUp_Click);
            //
            // btnMoveDown
            //
            this.btnMoveDown.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnMoveDown.Name = "btnMoveDown";
            this.btnMoveDown.Size = new System.Drawing.Size(96, 30);
            this.btnMoveDown.TabIndex = 5;
            this.btnMoveDown.Text = "Move do&wn";
            this.btnMoveDown.Click += new System.EventHandler(this.BtnMoveDown_Click);
            //
            // btnResetOrder
            //
            this.btnResetOrder.Margin = new System.Windows.Forms.Padding(0);
            this.btnResetOrder.Name = "btnResetOrder";
            this.btnResetOrder.Size = new System.Drawing.Size(96, 30);
            this.btnResetOrder.TabIndex = 6;
            this.btnResetOrder.Text = "Reset order";
            this.btnResetOrder.Click += new System.EventHandler(this.BtnResetOrder_Click);
            //
            // lblScriptsTitle
            //
            this.lblScriptsTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblScriptsTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblScriptsTitle.Name = "lblScriptsTitle";
            this.lblScriptsTitle.Size = new System.Drawing.Size(1028, 30);
            this.lblScriptsTitle.TabIndex = 0;
            this.lblScriptsTitle.Text = "SQL scripts";
            //
            // tlpBottom
            //
            this.tlpBottom.ColumnCount = 2;
            this.tlpBottom.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpBottom.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpBottom.Controls.Add(this.cardPreview, 0, 0);
            this.tlpBottom.Controls.Add(this.cardLog, 1, 0);
            this.tlpBottom.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpBottom.Margin = new System.Windows.Forms.Padding(0);
            this.tlpBottom.Name = "tlpBottom";
            this.tlpBottom.RowCount = 1;
            this.tlpBottom.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpBottom.Size = new System.Drawing.Size(1060, 228);
            this.tlpBottom.TabIndex = 0;
            //
            // cardPreview
            //
            this.cardPreview.Controls.Add(this.rtbPreview);
            this.cardPreview.Controls.Add(this.flpPreviewActions);
            this.cardPreview.Controls.Add(this.tlpFileInfo);
            this.cardPreview.Controls.Add(this.pnlPreviewHeader);
            this.cardPreview.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardPreview.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.cardPreview.Name = "cardPreview";
            this.cardPreview.Padding = new System.Windows.Forms.Padding(16, 8, 16, 10);
            this.cardPreview.Size = new System.Drawing.Size(524, 228);
            this.cardPreview.TabIndex = 0;
            //
            // rtbPreview
            //
            this.rtbPreview.BackColor = System.Drawing.Color.White;
            this.rtbPreview.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.rtbPreview.DetectUrls = false;
            this.rtbPreview.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rtbPreview.Font = new System.Drawing.Font("Consolas", 9F);
            this.rtbPreview.Name = "rtbPreview";
            this.rtbPreview.ReadOnly = true;
            this.rtbPreview.Size = new System.Drawing.Size(492, 60);
            this.rtbPreview.TabIndex = 3;
            this.rtbPreview.Text = "";
            this.rtbPreview.WordWrap = false;
            //
            // flpPreviewActions
            //
            this.flpPreviewActions.Controls.Add(this.btnPreview);
            this.flpPreviewActions.Controls.Add(this.btnCompare);
            this.flpPreviewActions.Controls.Add(this.btnOpenFile);
            this.flpPreviewActions.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpPreviewActions.Name = "flpPreviewActions";
            this.flpPreviewActions.Padding = new System.Windows.Forms.Padding(0, 2, 0, 4);
            this.flpPreviewActions.Size = new System.Drawing.Size(492, 38);
            this.flpPreviewActions.TabIndex = 2;
            this.flpPreviewActions.WrapContents = false;
            //
            // btnPreview
            //
            this.btnPreview.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnPreview.Name = "btnPreview";
            this.btnPreview.Size = new System.Drawing.Size(80, 30);
            this.btnPreview.TabIndex = 0;
            this.btnPreview.Text = "&Preview";
            this.btnPreview.Click += new System.EventHandler(this.BtnPreview_Click);
            //
            // btnCompare
            //
            this.btnCompare.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnCompare.Name = "btnCompare";
            this.btnCompare.Size = new System.Drawing.Size(170, 30);
            this.btnCompare.TabIndex = 1;
            this.btnCompare.Text = "Co&mpare with repository";
            this.btnCompare.Click += new System.EventHandler(this.BtnCompare_Click);
            //
            // btnOpenFile
            //
            this.btnOpenFile.Margin = new System.Windows.Forms.Padding(0);
            this.btnOpenFile.Name = "btnOpenFile";
            this.btnOpenFile.Size = new System.Drawing.Size(86, 30);
            this.btnOpenFile.TabIndex = 2;
            this.btnOpenFile.Text = "&Open file";
            this.btnOpenFile.Click += new System.EventHandler(this.BtnOpenFile_Click);
            //
            // tlpFileInfo
            //
            this.tlpFileInfo.BackColor = System.Drawing.Color.White;
            this.tlpFileInfo.ColumnCount = 2;
            this.tlpFileInfo.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 86F));
            this.tlpFileInfo.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFileInfo.Dock = System.Windows.Forms.DockStyle.Top;
            this.tlpFileInfo.Name = "tlpFileInfo";
            this.tlpFileInfo.RowCount = 1;
            this.tlpFileInfo.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 22F));
            this.tlpFileInfo.Size = new System.Drawing.Size(492, 70);
            this.tlpFileInfo.TabIndex = 1;
            //
            // pnlPreviewHeader
            //
            this.pnlPreviewHeader.BackColor = System.Drawing.Color.White;
            this.pnlPreviewHeader.Controls.Add(this.lblPreviewTitle);
            this.pnlPreviewHeader.Controls.Add(this.badgeFileState);
            this.pnlPreviewHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlPreviewHeader.Name = "pnlPreviewHeader";
            this.pnlPreviewHeader.Size = new System.Drawing.Size(492, 32);
            this.pnlPreviewHeader.TabIndex = 0;
            //
            // lblPreviewTitle
            //
            this.lblPreviewTitle.AutoEllipsis = true;
            this.lblPreviewTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblPreviewTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblPreviewTitle.Name = "lblPreviewTitle";
            this.lblPreviewTitle.Size = new System.Drawing.Size(350, 32);
            this.lblPreviewTitle.TabIndex = 0;
            this.lblPreviewTitle.Text = "Script details";
            this.lblPreviewTitle.UseMnemonic = false;
            //
            // badgeFileState
            //
            this.badgeFileState.Dock = System.Windows.Forms.DockStyle.Right;
            this.badgeFileState.Name = "badgeFileState";
            this.badgeFileState.TabIndex = 1;
            this.badgeFileState.Text = "-";
            this.badgeFileState.Visible = false;
            //
            // cardLog
            //
            this.cardLog.Controls.Add(this.rtbLog);
            this.cardLog.Controls.Add(this.pnlLogHeader);
            this.cardLog.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardLog.Margin = new System.Windows.Forms.Padding(6, 0, 0, 0);
            this.cardLog.Name = "cardLog";
            this.cardLog.Padding = new System.Windows.Forms.Padding(16, 8, 16, 10);
            this.cardLog.Size = new System.Drawing.Size(530, 228);
            this.cardLog.TabIndex = 1;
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
            this.rtbLog.Size = new System.Drawing.Size(498, 178);
            this.rtbLog.TabIndex = 1;
            this.rtbLog.Text = "";
            //
            // pnlLogHeader
            //
            this.pnlLogHeader.BackColor = System.Drawing.Color.White;
            this.pnlLogHeader.Controls.Add(this.lblLogTitle);
            this.pnlLogHeader.Controls.Add(this.badgeRun);
            this.pnlLogHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlLogHeader.Name = "pnlLogHeader";
            this.pnlLogHeader.Size = new System.Drawing.Size(498, 32);
            this.pnlLogHeader.TabIndex = 0;
            //
            // lblLogTitle
            //
            this.lblLogTitle.AutoEllipsis = true;
            this.lblLogTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblLogTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblLogTitle.Name = "lblLogTitle";
            this.lblLogTitle.Size = new System.Drawing.Size(350, 32);
            this.lblLogTitle.TabIndex = 0;
            this.lblLogTitle.Text = "Execution log";
            this.lblLogTitle.UseMnemonic = false;
            //
            // badgeRun
            //
            this.badgeRun.Dock = System.Windows.Forms.DockStyle.Right;
            this.badgeRun.Name = "badgeRun";
            this.badgeRun.TabIndex = 1;
            this.badgeRun.Text = "-";
            this.badgeRun.Visible = false;
            //
            // SqlScriptExecutionForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.ClientSize = new System.Drawing.Size(1108, 760);
            this.Controls.Add(this.tlpRoot);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "SqlScriptExecutionForm";
            this.Text = "SQL Scripts";
            this.Load += new System.EventHandler(this.SqlScriptExecutionForm_Load);
            ((System.ComponentModel.ISupportInitialize)(this.nudTimeout)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvScripts)).EndInit();
            this.splitMain.Panel1.ResumeLayout(false);
            this.splitMain.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).EndInit();
            this.pnlLogHeader.ResumeLayout(false);
            this.cardLog.ResumeLayout(false);
            this.pnlPreviewHeader.ResumeLayout(false);
            this.flpPreviewActions.ResumeLayout(false);
            this.cardPreview.ResumeLayout(false);
            this.cardPreview.PerformLayout();
            this.tlpBottom.ResumeLayout(false);
            this.flpToolbar.ResumeLayout(false);
            this.flpToolbar.PerformLayout();
            this.pnlProgress.ResumeLayout(false);
            this.cardScripts.ResumeLayout(false);
            this.splitMain.ResumeLayout(false);
            this.flpRunOptions.ResumeLayout(false);
            this.flpRunOptions.PerformLayout();
            this.flpRunTools.ResumeLayout(false);
            this.flpRunTools.PerformLayout();
            this.pnlTarget.ResumeLayout(false);
            this.flpRunActions.ResumeLayout(false);
            this.flpRunActions.PerformLayout();
            this.tlpRun.ResumeLayout(false);
            this.tlpRun.PerformLayout();
            this.cardRun.ResumeLayout(false);
            this.flpBannerActions.ResumeLayout(false);
            this.flpBannerActions.PerformLayout();
            this.pnlBannerText.ResumeLayout(false);
            this.tlpBanner.ResumeLayout(false);
            this.tlpBanner.PerformLayout();
            this.cardBanner.ResumeLayout(false);
            this.tlpRoot.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlpRoot;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardBanner;
        private System.Windows.Forms.TableLayoutPanel tlpBanner;
        private DatabaseBackupRestoreTool.UI.Controls.StatusBadge badgeSync;
        private System.Windows.Forms.Panel pnlBannerText;
        private System.Windows.Forms.Label lblBannerDetail;
        private System.Windows.Forms.Label lblBannerTitle;
        private System.Windows.Forms.FlowLayoutPanel flpBannerActions;
        private System.Windows.Forms.Button btnDownload;
        private System.Windows.Forms.Button btnRescan;
        private System.Windows.Forms.Button btnOpenFolder;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardRun;
        private System.Windows.Forms.TableLayoutPanel tlpRun;
        private System.Windows.Forms.FlowLayoutPanel flpRunActions;
        private System.Windows.Forms.Button btnRunSelected;
        private System.Windows.Forms.Button btnRunAll;
        private System.Windows.Forms.Button btnStop;
        private System.Windows.Forms.Panel pnlTarget;
        private System.Windows.Forms.Label lblTarget;
        private DatabaseBackupRestoreTool.UI.Controls.StatusBadge badgeTarget;
        private System.Windows.Forms.FlowLayoutPanel flpRunTools;
        private System.Windows.Forms.Button btnClearResults;
        private System.Windows.Forms.Button btnViewLogs;
        private System.Windows.Forms.FlowLayoutPanel flpRunOptions;
        private System.Windows.Forms.Label lblPolicy;
        private System.Windows.Forms.ComboBox cboFailurePolicy;
        private System.Windows.Forms.Label lblTransaction;
        private System.Windows.Forms.ComboBox cboTransactionMode;
        private System.Windows.Forms.Label lblTimeout;
        private System.Windows.Forms.NumericUpDown nudTimeout;
        private System.Windows.Forms.Label lblRunHint;
        private System.Windows.Forms.SplitContainer splitMain;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardScripts;
        private System.Windows.Forms.DataGridView dgvScripts;
        private System.Windows.Forms.DataGridViewCheckBoxColumn colSelect;
        private System.Windows.Forms.DataGridViewTextBoxColumn colOrder;
        private System.Windows.Forms.DataGridViewTextBoxColumn colScriptName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFilePath;
        private System.Windows.Forms.DataGridViewTextBoxColumn colLocal;
        private System.Windows.Forms.DataGridViewTextBoxColumn colStatus;
        private System.Windows.Forms.DataGridViewTextBoxColumn colTime;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRows;
        private System.Windows.Forms.DataGridViewTextBoxColumn colError;
        private System.Windows.Forms.Label lblSummary;
        private System.Windows.Forms.Panel pnlProgress;
        private System.Windows.Forms.ProgressBar pbProgress;
        private System.Windows.Forms.Label lblProgress;
        private System.Windows.Forms.Button btnCancelProgress;
        private System.Windows.Forms.FlowLayoutPanel flpToolbar;
        private System.Windows.Forms.TextBox txtSearch;
        private System.Windows.Forms.Button btnSelectAll;
        private System.Windows.Forms.Button btnDeselectAll;
        private System.Windows.Forms.CheckBox chkOnlyDifferences;
        private System.Windows.Forms.Button btnMoveUp;
        private System.Windows.Forms.Button btnMoveDown;
        private System.Windows.Forms.Button btnResetOrder;
        private System.Windows.Forms.Label lblScriptsTitle;
        private System.Windows.Forms.TableLayoutPanel tlpBottom;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardPreview;
        private System.Windows.Forms.RichTextBox rtbPreview;
        private System.Windows.Forms.FlowLayoutPanel flpPreviewActions;
        private System.Windows.Forms.Button btnPreview;
        private System.Windows.Forms.Button btnCompare;
        private System.Windows.Forms.Button btnOpenFile;
        private System.Windows.Forms.TableLayoutPanel tlpFileInfo;
        private System.Windows.Forms.Panel pnlPreviewHeader;
        private System.Windows.Forms.Label lblPreviewTitle;
        private DatabaseBackupRestoreTool.UI.Controls.StatusBadge badgeFileState;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardLog;
        private System.Windows.Forms.RichTextBox rtbLog;
        private System.Windows.Forms.Panel pnlLogHeader;
        private System.Windows.Forms.Label lblLogTitle;
        private DatabaseBackupRestoreTool.UI.Controls.StatusBadge badgeRun;
        private System.Windows.Forms.ToolTip toolTip;
    }
}
