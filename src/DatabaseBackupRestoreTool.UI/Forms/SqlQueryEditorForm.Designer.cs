namespace DatabaseBackupRestoreTool.UI.Forms
{
    partial class SqlQueryEditorForm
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
            this.lblDatabase = new System.Windows.Forms.Label();
            this.cboDatabase = new System.Windows.Forms.ComboBox();
            this.btnRefresh = new System.Windows.Forms.Button();
            this.cardToolbar = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpToolbar = new System.Windows.Forms.TableLayoutPanel();
            this.flpRun = new System.Windows.Forms.FlowLayoutPanel();
            this.btnExecute = new System.Windows.Forms.Button();
            this.btnExecuteSelected = new System.Windows.Forms.Button();
            this.btnExecuteBatch = new System.Windows.Forms.Button();
            this.btnExecuteAll = new System.Windows.Forms.Button();
            this.btnCancel = new System.Windows.Forms.Button();
            this.flpOptions = new System.Windows.Forms.FlowLayoutPanel();
            this.chkReadOnly = new System.Windows.Forms.CheckBox();
            this.lblTimeout = new System.Windows.Forms.Label();
            this.nudTimeout = new System.Windows.Forms.NumericUpDown();
            this.lblMaxRows = new System.Windows.Forms.Label();
            this.nudMaxRows = new System.Windows.Forms.NumericUpDown();
            this.flpEdit = new System.Windows.Forms.FlowLayoutPanel();
            this.btnNewTab = new System.Windows.Forms.Button();
            this.btnOpen = new System.Windows.Forms.Button();
            this.btnSave = new System.Windows.Forms.Button();
            this.btnSaveAs = new System.Windows.Forms.Button();
            this.btnCloseTab = new System.Windows.Forms.Button();
            this.btnFormat = new System.Windows.Forms.Button();
            this.btnComment = new System.Windows.Forms.Button();
            this.btnUncomment = new System.Windows.Forms.Button();
            this.btnFind = new System.Windows.Forms.Button();
            this.btnClear = new System.Windows.Forms.Button();
            this.splitMain = new System.Windows.Forms.SplitContainer();
            this.tabEditors = new System.Windows.Forms.TabControl();
            this.cardResults = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpResults = new System.Windows.Forms.TableLayoutPanel();
            this.tabResults = new System.Windows.Forms.TabControl();
            this.tabPageResults = new System.Windows.Forms.TabPage();
            this.tlpResultSets = new System.Windows.Forms.TableLayoutPanel();
            this.lstResultSets = new System.Windows.Forms.ListBox();
            this.dgvResults = new System.Windows.Forms.DataGridView();
            this.lblResultInfo = new System.Windows.Forms.Label();
            this.tabPageMessages = new System.Windows.Forms.TabPage();
            this.rtbMessages = new System.Windows.Forms.RichTextBox();
            this.lblMessagesNote = new System.Windows.Forms.Label();
            this.tabPageHistory = new System.Windows.Forms.TabPage();
            this.dgvHistory = new System.Windows.Forms.DataGridView();
            this.flpHistoryActions = new System.Windows.Forms.FlowLayoutPanel();
            this.cboHistorySource = new System.Windows.Forms.ComboBox();
            this.txtHistoryFilter = new System.Windows.Forms.TextBox();
            this.btnHistoryRefresh = new System.Windows.Forms.Button();
            this.btnHistoryOpen = new System.Windows.Forms.Button();
            this.btnHistoryClear = new System.Windows.Forms.Button();
            this.lblHistoryNote = new System.Windows.Forms.Label();
            this.colHistTime = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistDatabase = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistDuration = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistRows = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistAffected = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistError = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colHistQuery = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.tlpStatus = new System.Windows.Forms.TableLayoutPanel();
            this.lblExecStatus = new System.Windows.Forms.Label();
            this.lblTransaction = new System.Windows.Forms.Label();
            this.btnCommit = new System.Windows.Forms.Button();
            this.btnRollback = new System.Windows.Forms.Button();
            this.lblPosition = new System.Windows.Forms.Label();
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.openFileDialog = new System.Windows.Forms.OpenFileDialog();
            this.saveFileDialog = new System.Windows.Forms.SaveFileDialog();
            this.tlpRoot.SuspendLayout();
            this.cardBanner.SuspendLayout();
            this.tlpBanner.SuspendLayout();
            this.pnlBannerText.SuspendLayout();
            this.flpBannerActions.SuspendLayout();
            this.cardToolbar.SuspendLayout();
            this.tlpToolbar.SuspendLayout();
            this.flpRun.SuspendLayout();
            this.flpOptions.SuspendLayout();
            this.flpEdit.SuspendLayout();
            this.splitMain.SuspendLayout();
            this.cardResults.SuspendLayout();
            this.tlpResults.SuspendLayout();
            this.tabResults.SuspendLayout();
            this.tabPageResults.SuspendLayout();
            this.tlpResultSets.SuspendLayout();
            this.tabPageMessages.SuspendLayout();
            this.tabPageHistory.SuspendLayout();
            this.flpHistoryActions.SuspendLayout();
            this.tlpStatus.SuspendLayout();
            this.splitMain.Panel1.SuspendLayout();
            this.splitMain.Panel2.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvResults)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvHistory)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudTimeout)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudMaxRows)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).BeginInit();
            this.SuspendLayout();
            //
            // tlpRoot
            //
            this.tlpRoot.ColumnCount = 1;
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRoot.Controls.Add(this.cardBanner, 0, 0);
            this.tlpRoot.Controls.Add(this.cardToolbar, 0, 1);
            this.tlpRoot.Controls.Add(this.splitMain, 0, 2);
            this.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpRoot.Margin = new System.Windows.Forms.Padding(0);
            this.tlpRoot.Name = "tlpRoot";
            this.tlpRoot.RowCount = 3;
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 74F));
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 90F));
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRoot.Size = new System.Drawing.Size(1108, 760);
            this.tlpRoot.TabIndex = 0;
            this.tlpRoot.Padding = new System.Windows.Forms.Padding(16, 12, 16, 12);
            //
            // cardBanner
            //
            this.cardBanner.Controls.Add(this.tlpBanner);
            this.cardBanner.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardBanner.Margin = new System.Windows.Forms.Padding(0, 0, 0, 8);
            this.cardBanner.Name = "cardBanner";
            this.cardBanner.Padding = new System.Windows.Forms.Padding(16, 6, 12, 6);
            this.cardBanner.Size = new System.Drawing.Size(1076, 66);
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
            this.tlpBanner.Size = new System.Drawing.Size(1048, 54);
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
            this.pnlBannerText.Size = new System.Drawing.Size(560, 54);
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
            this.lblBannerTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblBannerTitle.Name = "lblBannerTitle";
            this.lblBannerTitle.Size = new System.Drawing.Size(560, 26);
            this.lblBannerTitle.TabIndex = 0;
            this.lblBannerTitle.Text = "No database connection";
            this.lblBannerTitle.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            this.lblBannerTitle.UseMnemonic = false;
            //
            // flpBannerActions
            //
            this.flpBannerActions.Controls.Add(this.lblDatabase);
            this.flpBannerActions.Controls.Add(this.cboDatabase);
            this.flpBannerActions.Controls.Add(this.btnRefresh);
            this.flpBannerActions.Dock = System.Windows.Forms.DockStyle.None;
            this.flpBannerActions.Margin = new System.Windows.Forms.Padding(0);
            this.flpBannerActions.Name = "flpBannerActions";
            this.flpBannerActions.Size = new System.Drawing.Size(400, 36);
            this.flpBannerActions.TabIndex = 2;
            this.flpBannerActions.AutoSize = true;
            this.flpBannerActions.WrapContents = false;
            this.flpBannerActions.Anchor = System.Windows.Forms.AnchorStyles.Right;
            //
            // lblDatabase
            //
            this.lblDatabase.AutoSize = true;
            this.lblDatabase.Margin = new System.Windows.Forms.Padding(0, 9, 6, 0);
            this.lblDatabase.Name = "lblDatabase";
            this.lblDatabase.TabIndex = 0;
            this.lblDatabase.Text = "&Database";
            //
            // cboDatabase
            //
            this.cboDatabase.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboDatabase.Margin = new System.Windows.Forms.Padding(0, 5, 8, 0);
            this.cboDatabase.Name = "cboDatabase";
            this.cboDatabase.Size = new System.Drawing.Size(230, 23);
            this.cboDatabase.TabIndex = 1;
            this.cboDatabase.SelectedIndexChanged += new System.EventHandler(this.CboDatabase_SelectedIndexChanged);
            //
            // btnRefresh
            //
            this.btnRefresh.Margin = new System.Windows.Forms.Padding(0, 2, 0, 0);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(84, 32);
            this.btnRefresh.TabIndex = 2;
            this.btnRefresh.Text = "&Refresh";
            this.btnRefresh.Click += new System.EventHandler(this.BtnRefresh_Click);
            //
            // cardToolbar
            //
            this.cardToolbar.Controls.Add(this.tlpToolbar);
            this.cardToolbar.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardToolbar.Margin = new System.Windows.Forms.Padding(0, 0, 0, 8);
            this.cardToolbar.Name = "cardToolbar";
            this.cardToolbar.Padding = new System.Windows.Forms.Padding(12, 6, 12, 6);
            this.cardToolbar.Size = new System.Drawing.Size(1076, 82);
            this.cardToolbar.TabIndex = 1;
            //
            // tlpToolbar
            //
            this.tlpToolbar.BackColor = System.Drawing.Color.White;
            this.tlpToolbar.ColumnCount = 2;
            this.tlpToolbar.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpToolbar.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpToolbar.Controls.Add(this.flpRun, 0, 0);
            this.tlpToolbar.Controls.Add(this.flpOptions, 1, 0);
            this.tlpToolbar.Controls.Add(this.flpEdit, 0, 1);
            this.tlpToolbar.SetColumnSpan(this.flpEdit, 2);
            this.tlpToolbar.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpToolbar.Margin = new System.Windows.Forms.Padding(0);
            this.tlpToolbar.Name = "tlpToolbar";
            this.tlpToolbar.RowCount = 2;
            this.tlpToolbar.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 38F));
            this.tlpToolbar.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this.tlpToolbar.Size = new System.Drawing.Size(1052, 74);
            this.tlpToolbar.TabIndex = 0;
            //
            // flpRun
            //
            this.flpRun.Controls.Add(this.btnExecute);
            this.flpRun.Controls.Add(this.btnExecuteSelected);
            this.flpRun.Controls.Add(this.btnExecuteBatch);
            this.flpRun.Controls.Add(this.btnExecuteAll);
            this.flpRun.Controls.Add(this.btnCancel);
            this.flpRun.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpRun.Margin = new System.Windows.Forms.Padding(0);
            this.flpRun.Name = "flpRun";
            this.flpRun.Size = new System.Drawing.Size(620, 38);
            this.flpRun.TabIndex = 0;
            this.flpRun.WrapContents = false;
            //
            // btnExecute
            //
            this.btnExecute.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnExecute.Name = "btnExecute";
            this.btnExecute.Size = new System.Drawing.Size(112, 32);
            this.btnExecute.TabIndex = 0;
            this.btnExecute.Text = "&Execute (F5)";
            this.btnExecute.Click += new System.EventHandler(this.BtnExecute_Click);
            //
            // btnExecuteSelected
            //
            this.btnExecuteSelected.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnExecuteSelected.Name = "btnExecuteSelected";
            this.btnExecuteSelected.Size = new System.Drawing.Size(124, 32);
            this.btnExecuteSelected.TabIndex = 1;
            this.btnExecuteSelected.Text = "Execute Selec&ted";
            this.btnExecuteSelected.Click += new System.EventHandler(this.BtnExecuteSelected_Click);
            //
            // btnExecuteBatch
            //
            this.btnExecuteBatch.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnExecuteBatch.Name = "btnExecuteBatch";
            this.btnExecuteBatch.Size = new System.Drawing.Size(150, 32);
            this.btnExecuteBatch.TabIndex = 2;
            this.btnExecuteBatch.Text = "Execute Current &Batch";
            this.btnExecuteBatch.Click += new System.EventHandler(this.BtnExecuteBatch_Click);
            //
            // btnExecuteAll
            //
            this.btnExecuteAll.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnExecuteAll.Name = "btnExecuteAll";
            this.btnExecuteAll.Size = new System.Drawing.Size(96, 32);
            this.btnExecuteAll.TabIndex = 3;
            this.btnExecuteAll.Text = "Execute A&ll";
            this.btnExecuteAll.Click += new System.EventHandler(this.BtnExecuteAll_Click);
            //
            // btnCancel
            //
            this.btnCancel.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(122, 32);
            this.btnCancel.TabIndex = 4;
            this.btnCancel.Text = "&Cancel Execution";
            this.btnCancel.Click += new System.EventHandler(this.BtnCancel_Click);
            //
            // flpOptions
            //
            this.flpOptions.Controls.Add(this.chkReadOnly);
            this.flpOptions.Controls.Add(this.lblTimeout);
            this.flpOptions.Controls.Add(this.nudTimeout);
            this.flpOptions.Controls.Add(this.lblMaxRows);
            this.flpOptions.Controls.Add(this.nudMaxRows);
            this.flpOptions.Dock = System.Windows.Forms.DockStyle.None;
            this.flpOptions.Margin = new System.Windows.Forms.Padding(0);
            this.flpOptions.Name = "flpOptions";
            this.flpOptions.Size = new System.Drawing.Size(420, 38);
            this.flpOptions.TabIndex = 1;
            this.flpOptions.AutoSize = true;
            this.flpOptions.WrapContents = false;
            this.flpOptions.Anchor = System.Windows.Forms.AnchorStyles.Right;
            //
            // chkReadOnly
            //
            this.chkReadOnly.AutoSize = true;
            this.chkReadOnly.Margin = new System.Windows.Forms.Padding(0, 8, 14, 0);
            this.chkReadOnly.Name = "chkReadOnly";
            this.chkReadOnly.TabIndex = 0;
            this.chkReadOnly.Text = "Read-onl&y";
            this.chkReadOnly.UseVisualStyleBackColor = true;
            this.chkReadOnly.CheckedChanged += new System.EventHandler(this.ChkReadOnly_CheckedChanged);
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
            this.nudTimeout.Increment = new decimal(new int[] { 10, 0, 0, 0 });
            this.nudTimeout.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.nudTimeout.Maximum = new decimal(new int[] { 3600, 0, 0, 0 });
            this.nudTimeout.Minimum = new decimal(new int[] { 0, 0, 0, 0 });
            this.nudTimeout.Name = "nudTimeout";
            this.nudTimeout.Size = new System.Drawing.Size(64, 23);
            this.nudTimeout.TabIndex = 2;
            this.nudTimeout.ThousandsSeparator = true;
            this.nudTimeout.Value = new decimal(new int[] { 60, 0, 0, 0 });
            this.nudTimeout.ValueChanged += new System.EventHandler(this.Options_Changed);
            //
            // lblMaxRows
            //
            this.lblMaxRows.AutoSize = true;
            this.lblMaxRows.Margin = new System.Windows.Forms.Padding(0, 8, 6, 0);
            this.lblMaxRows.Name = "lblMaxRows";
            this.lblMaxRows.TabIndex = 3;
            this.lblMaxRows.Text = "Max rows";
            //
            // nudMaxRows
            //
            this.nudMaxRows.Increment = new decimal(new int[] { 1000, 0, 0, 0 });
            this.nudMaxRows.Margin = new System.Windows.Forms.Padding(0, 4, 10, 0);
            this.nudMaxRows.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
            this.nudMaxRows.Minimum = new decimal(new int[] { 100, 0, 0, 0 });
            this.nudMaxRows.Name = "nudMaxRows";
            this.nudMaxRows.Size = new System.Drawing.Size(84, 23);
            this.nudMaxRows.TabIndex = 4;
            this.nudMaxRows.ThousandsSeparator = true;
            this.nudMaxRows.Value = new decimal(new int[] { 50000, 0, 0, 0 });
            this.nudMaxRows.ValueChanged += new System.EventHandler(this.Options_Changed);
            //
            // flpEdit
            //
            this.flpEdit.Controls.Add(this.btnNewTab);
            this.flpEdit.Controls.Add(this.btnOpen);
            this.flpEdit.Controls.Add(this.btnSave);
            this.flpEdit.Controls.Add(this.btnSaveAs);
            this.flpEdit.Controls.Add(this.btnCloseTab);
            this.flpEdit.Controls.Add(this.btnFormat);
            this.flpEdit.Controls.Add(this.btnComment);
            this.flpEdit.Controls.Add(this.btnUncomment);
            this.flpEdit.Controls.Add(this.btnFind);
            this.flpEdit.Controls.Add(this.btnClear);
            this.flpEdit.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpEdit.Margin = new System.Windows.Forms.Padding(0);
            this.flpEdit.Name = "flpEdit";
            this.flpEdit.Size = new System.Drawing.Size(1052, 36);
            this.flpEdit.TabIndex = 2;
            this.flpEdit.WrapContents = false;
            //
            // btnNewTab
            //
            this.btnNewTab.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnNewTab.Name = "btnNewTab";
            this.btnNewTab.Size = new System.Drawing.Size(84, 30);
            this.btnNewTab.TabIndex = 0;
            this.btnNewTab.Text = "&New Tab";
            this.btnNewTab.Click += new System.EventHandler(this.BtnNewTab_Click);
            //
            // btnOpen
            //
            this.btnOpen.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnOpen.Name = "btnOpen";
            this.btnOpen.Size = new System.Drawing.Size(104, 30);
            this.btnOpen.TabIndex = 1;
            this.btnOpen.Text = "&Open Query...";
            this.btnOpen.Click += new System.EventHandler(this.BtnOpen_Click);
            //
            // btnSave
            //
            this.btnSave.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new System.Drawing.Size(92, 30);
            this.btnSave.TabIndex = 2;
            this.btnSave.Text = "&Save Query";
            this.btnSave.Click += new System.EventHandler(this.BtnSave_Click);
            //
            // btnSaveAs
            //
            this.btnSaveAs.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnSaveAs.Name = "btnSaveAs";
            this.btnSaveAs.Size = new System.Drawing.Size(84, 30);
            this.btnSaveAs.TabIndex = 3;
            this.btnSaveAs.Text = "Save &As...";
            this.btnSaveAs.Click += new System.EventHandler(this.BtnSaveAs_Click);
            //
            // btnCloseTab
            //
            this.btnCloseTab.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnCloseTab.Name = "btnCloseTab";
            this.btnCloseTab.Size = new System.Drawing.Size(84, 30);
            this.btnCloseTab.TabIndex = 4;
            this.btnCloseTab.Text = "Close &Tab";
            this.btnCloseTab.Click += new System.EventHandler(this.BtnCloseTab_Click);
            //
            // btnFormat
            //
            this.btnFormat.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnFormat.Name = "btnFormat";
            this.btnFormat.Size = new System.Drawing.Size(92, 30);
            this.btnFormat.TabIndex = 5;
            this.btnFormat.Text = "&Format SQL";
            this.btnFormat.Click += new System.EventHandler(this.BtnFormat_Click);
            //
            // btnComment
            //
            this.btnComment.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnComment.Name = "btnComment";
            this.btnComment.Size = new System.Drawing.Size(84, 30);
            this.btnComment.TabIndex = 6;
            this.btnComment.Text = "Co&mment";
            this.btnComment.Click += new System.EventHandler(this.BtnComment_Click);
            //
            // btnUncomment
            //
            this.btnUncomment.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnUncomment.Name = "btnUncomment";
            this.btnUncomment.Size = new System.Drawing.Size(92, 30);
            this.btnUncomment.TabIndex = 7;
            this.btnUncomment.Text = "&Uncomment";
            this.btnUncomment.Click += new System.EventHandler(this.BtnUncomment_Click);
            //
            // btnFind
            //
            this.btnFind.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnFind.Name = "btnFind";
            this.btnFind.Size = new System.Drawing.Size(112, 30);
            this.btnFind.TabIndex = 8;
            this.btnFind.Text = "F&ind / Replace";
            this.btnFind.Click += new System.EventHandler(this.BtnFind_Click);
            //
            // btnClear
            //
            this.btnClear.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnClear.Name = "btnClear";
            this.btnClear.Size = new System.Drawing.Size(96, 30);
            this.btnClear.TabIndex = 9;
            this.btnClear.Text = "C&lear Editor";
            this.btnClear.Click += new System.EventHandler(this.BtnClear_Click);
            //
            // splitMain
            //
            this.splitMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitMain.Margin = new System.Windows.Forms.Padding(0);
            this.splitMain.Name = "splitMain";
            this.splitMain.Orientation = System.Windows.Forms.Orientation.Horizontal;
            this.splitMain.Panel1.Controls.Add(this.tabEditors);
            this.splitMain.Panel2.Controls.Add(this.cardResults);
            this.splitMain.Size = new System.Drawing.Size(1076, 560);
            this.splitMain.SplitterDistance = 290;
            this.splitMain.SplitterWidth = 8;
            this.splitMain.TabIndex = 2;
            //
            // tabEditors
            //
            this.tabEditors.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabEditors.Name = "tabEditors";
            this.tabEditors.SelectedIndex = 0;
            this.tabEditors.Size = new System.Drawing.Size(1076, 290);
            this.tabEditors.TabIndex = 0;
            this.tabEditors.SelectedIndexChanged += new System.EventHandler(this.TabEditors_SelectedIndexChanged);
            this.tabEditors.MouseUp += new System.Windows.Forms.MouseEventHandler(this.TabEditors_MouseUp);
            //
            // cardResults
            //
            this.cardResults.Controls.Add(this.tlpResults);
            this.cardResults.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardResults.Margin = new System.Windows.Forms.Padding(0);
            this.cardResults.Name = "cardResults";
            this.cardResults.Padding = new System.Windows.Forms.Padding(10, 6, 10, 6);
            this.cardResults.Size = new System.Drawing.Size(1076, 262);
            this.cardResults.TabIndex = 0;
            //
            // tlpResults
            //
            this.tlpResults.BackColor = System.Drawing.Color.White;
            this.tlpResults.ColumnCount = 1;
            this.tlpResults.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpResults.Controls.Add(this.tabResults, 0, 0);
            this.tlpResults.Controls.Add(this.tlpStatus, 0, 1);
            this.tlpResults.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpResults.Margin = new System.Windows.Forms.Padding(0);
            this.tlpResults.Name = "tlpResults";
            this.tlpResults.RowCount = 2;
            this.tlpResults.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpResults.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.tlpResults.Size = new System.Drawing.Size(1056, 250);
            this.tlpResults.TabIndex = 0;
            //
            // tabResults
            //
            this.tabResults.Controls.Add(this.tabPageResults);
            this.tabResults.Controls.Add(this.tabPageMessages);
            this.tabResults.Controls.Add(this.tabPageHistory);
            this.tabResults.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabResults.Name = "tabResults";
            this.tabResults.SelectedIndex = 0;
            this.tabResults.Size = new System.Drawing.Size(1056, 216);
            this.tabResults.TabIndex = 0;
            this.tabResults.SelectedIndexChanged += new System.EventHandler(this.TabResults_SelectedIndexChanged);
            //
            // tabPageResults
            //
            this.tabPageResults.Controls.Add(this.tlpResultSets);
            this.tabPageResults.Name = "tabPageResults";
            this.tabPageResults.Padding = new System.Windows.Forms.Padding(6);
            this.tabPageResults.Size = new System.Drawing.Size(1020, 196);
            this.tabPageResults.TabIndex = 0;
            this.tabPageResults.Text = "Results";
            this.tabPageResults.UseVisualStyleBackColor = true;
            //
            // tlpResultSets
            //
            this.tlpResultSets.ColumnCount = 2;
            this.tlpResultSets.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 190F));
            this.tlpResultSets.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpResultSets.Controls.Add(this.lstResultSets, 0, 0);
            this.tlpResultSets.Controls.Add(this.dgvResults, 1, 0);
            this.tlpResultSets.Controls.Add(this.lblResultInfo, 0, 1);
            this.tlpResultSets.SetColumnSpan(this.lblResultInfo, 2);
            this.tlpResultSets.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpResultSets.Margin = new System.Windows.Forms.Padding(0);
            this.tlpResultSets.Name = "tlpResultSets";
            this.tlpResultSets.RowCount = 2;
            this.tlpResultSets.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpResultSets.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 22F));
            this.tlpResultSets.Size = new System.Drawing.Size(1036, 184);
            this.tlpResultSets.TabIndex = 0;
            //
            // lstResultSets
            //
            this.lstResultSets.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lstResultSets.FormattingEnabled = true;
            this.lstResultSets.IntegralHeight = false;
            this.lstResultSets.ItemHeight = 15;
            this.lstResultSets.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.lstResultSets.Name = "lstResultSets";
            this.lstResultSets.Size = new System.Drawing.Size(184, 162);
            this.lstResultSets.TabIndex = 0;
            this.lstResultSets.SelectedIndexChanged += new System.EventHandler(this.LstResultSets_SelectedIndexChanged);
            //
            // dgvResults
            //
            this.dgvResults.AllowUserToAddRows = false;
            this.dgvResults.AllowUserToDeleteRows = false;
            this.dgvResults.AllowUserToResizeRows = false;
            this.dgvResults.ClipboardCopyMode = System.Windows.Forms.DataGridViewClipboardCopyMode.EnableWithAutoHeaderText;
            this.dgvResults.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvResults.Margin = new System.Windows.Forms.Padding(0);
            this.dgvResults.Name = "dgvResults";
            this.dgvResults.ReadOnly = true;
            this.dgvResults.RowHeadersVisible = true;
            this.dgvResults.Size = new System.Drawing.Size(846, 162);
            this.dgvResults.TabIndex = 1;
            this.dgvResults.VirtualMode = true;
            this.dgvResults.CellValueNeeded += new System.Windows.Forms.DataGridViewCellValueEventHandler(this.DgvResults_CellValueNeeded);
            this.dgvResults.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.DgvResults_CellFormatting);
            //
            // lblResultInfo
            //
            this.lblResultInfo.AutoEllipsis = true;
            this.lblResultInfo.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblResultInfo.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblResultInfo.Name = "lblResultInfo";
            this.lblResultInfo.Size = new System.Drawing.Size(400, 22);
            this.lblResultInfo.TabIndex = 2;
            this.lblResultInfo.UseMnemonic = false;
            //
            // tabPageMessages
            //
            this.tabPageMessages.Controls.Add(this.rtbMessages);
            this.tabPageMessages.Controls.Add(this.lblMessagesNote);
            this.tabPageMessages.Name = "tabPageMessages";
            this.tabPageMessages.Padding = new System.Windows.Forms.Padding(6);
            this.tabPageMessages.Size = new System.Drawing.Size(1020, 196);
            this.tabPageMessages.TabIndex = 1;
            this.tabPageMessages.Text = "Messages";
            this.tabPageMessages.UseVisualStyleBackColor = true;
            //
            // rtbMessages
            //
            this.rtbMessages.BackColor = System.Drawing.Color.White;
            this.rtbMessages.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.rtbMessages.DetectUrls = false;
            this.rtbMessages.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rtbMessages.Font = new System.Drawing.Font("Consolas", 9F);
            this.rtbMessages.Name = "rtbMessages";
            this.rtbMessages.ReadOnly = true;
            this.rtbMessages.Size = new System.Drawing.Size(1008, 162);
            this.rtbMessages.TabIndex = 0;
            this.rtbMessages.Text = "";
            this.rtbMessages.WordWrap = false;
            this.rtbMessages.DoubleClick += new System.EventHandler(this.RtbMessages_DoubleClick);
            //
            // lblMessagesNote
            //
            this.lblMessagesNote.AutoEllipsis = true;
            this.lblMessagesNote.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.lblMessagesNote.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblMessagesNote.Name = "lblMessagesNote";
            this.lblMessagesNote.Size = new System.Drawing.Size(400, 22);
            this.lblMessagesNote.TabIndex = 1;
            this.lblMessagesNote.UseMnemonic = false;
            this.lblMessagesNote.Text = "Double-click an error to select its line in the editor.";
            //
            // tabPageHistory
            //
            this.tabPageHistory.Controls.Add(this.dgvHistory);
            this.tabPageHistory.Controls.Add(this.flpHistoryActions);
            this.tabPageHistory.Controls.Add(this.lblHistoryNote);
            this.tabPageHistory.Name = "tabPageHistory";
            this.tabPageHistory.Padding = new System.Windows.Forms.Padding(6);
            this.tabPageHistory.Size = new System.Drawing.Size(1020, 196);
            this.tabPageHistory.TabIndex = 2;
            this.tabPageHistory.Text = "History";
            this.tabPageHistory.UseVisualStyleBackColor = true;
            //
            // flpHistoryActions
            //
            this.flpHistoryActions.Controls.Add(this.cboHistorySource);
            this.flpHistoryActions.Controls.Add(this.txtHistoryFilter);
            this.flpHistoryActions.Controls.Add(this.btnHistoryRefresh);
            this.flpHistoryActions.Controls.Add(this.btnHistoryOpen);
            this.flpHistoryActions.Controls.Add(this.btnHistoryClear);
            this.flpHistoryActions.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpHistoryActions.Margin = new System.Windows.Forms.Padding(0);
            this.flpHistoryActions.Name = "flpHistoryActions";
            this.flpHistoryActions.Size = new System.Drawing.Size(1008, 36);
            this.flpHistoryActions.TabIndex = 0;
            this.flpHistoryActions.WrapContents = false;
            //
            // cboHistorySource
            //
            this.cboHistorySource.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboHistorySource.Margin = new System.Windows.Forms.Padding(0, 5, 8, 0);
            this.cboHistorySource.Name = "cboHistorySource";
            this.cboHistorySource.Size = new System.Drawing.Size(300, 23);
            this.cboHistorySource.TabIndex = 0;
            this.cboHistorySource.SelectedIndexChanged += new System.EventHandler(this.CboHistorySource_SelectedIndexChanged);
            //
            // txtHistoryFilter
            //
            this.txtHistoryFilter.Margin = new System.Windows.Forms.Padding(0, 5, 8, 0);
            this.txtHistoryFilter.MaxLength = 200;
            this.txtHistoryFilter.Name = "txtHistoryFilter";
            this.txtHistoryFilter.Size = new System.Drawing.Size(220, 23);
            this.txtHistoryFilter.TabIndex = 1;
            this.txtHistoryFilter.TextChanged += new System.EventHandler(this.TxtHistoryFilter_TextChanged);
            //
            // btnHistoryRefresh
            //
            this.btnHistoryRefresh.Margin = new System.Windows.Forms.Padding(0, 2, 6, 0);
            this.btnHistoryRefresh.Name = "btnHistoryRefresh";
            this.btnHistoryRefresh.Size = new System.Drawing.Size(76, 30);
            this.btnHistoryRefresh.TabIndex = 2;
            this.btnHistoryRefresh.Text = "Re&load";
            this.btnHistoryRefresh.Click += new System.EventHandler(this.BtnHistoryRefresh_Click);
            //
            // btnHistoryOpen
            //
            this.btnHistoryOpen.Margin = new System.Windows.Forms.Padding(0, 2, 6, 0);
            this.btnHistoryOpen.Name = "btnHistoryOpen";
            this.btnHistoryOpen.Size = new System.Drawing.Size(124, 30);
            this.btnHistoryOpen.TabIndex = 3;
            this.btnHistoryOpen.Text = "Open in New Ta&b";
            this.btnHistoryOpen.Click += new System.EventHandler(this.BtnHistoryOpen_Click);
            //
            // btnHistoryClear
            //
            this.btnHistoryClear.Margin = new System.Windows.Forms.Padding(0, 2, 6, 0);
            this.btnHistoryClear.Name = "btnHistoryClear";
            this.btnHistoryClear.Size = new System.Drawing.Size(120, 30);
            this.btnHistoryClear.TabIndex = 4;
            this.btnHistoryClear.Text = "Clear My &History";
            this.btnHistoryClear.Click += new System.EventHandler(this.BtnHistoryClear_Click);
            //
            // dgvHistory
            //
            this.dgvHistory.AllowUserToAddRows = false;
            this.dgvHistory.AllowUserToDeleteRows = false;
            this.dgvHistory.AllowUserToResizeRows = false;
            this.dgvHistory.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvHistory.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colHistTime,
            this.colHistDatabase,
            this.colHistStatus,
            this.colHistDuration,
            this.colHistRows,
            this.colHistAffected,
            this.colHistError,
            this.colHistQuery});
            this.dgvHistory.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvHistory.Margin = new System.Windows.Forms.Padding(0);
            this.dgvHistory.MultiSelect = false;
            this.dgvHistory.Name = "dgvHistory";
            this.dgvHistory.RowHeadersVisible = false;
            this.dgvHistory.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvHistory.Size = new System.Drawing.Size(1008, 124);
            this.dgvHistory.TabIndex = 1;
            this.dgvHistory.ReadOnly = true;
            this.dgvHistory.CellDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.DgvHistory_CellDoubleClick);
            this.dgvHistory.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.DgvHistory_CellFormatting);
            this.dgvHistory.SelectionChanged += new System.EventHandler(this.DgvHistory_SelectionChanged);
            //
            // colHistTime
            //
            this.colHistTime.HeaderText = "Executed";
            this.colHistTime.Name = "colHistTime";
            this.colHistTime.ReadOnly = true;
            this.colHistTime.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistTime.Width = 118;
            //
            // colHistDatabase
            //
            this.colHistDatabase.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colHistDatabase.FillWeight = 60F;
            this.colHistDatabase.MinimumWidth = 60;
            this.colHistDatabase.HeaderText = "Database";
            this.colHistDatabase.Name = "colHistDatabase";
            this.colHistDatabase.ReadOnly = true;
            this.colHistDatabase.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colHistStatus
            //
            this.colHistStatus.HeaderText = "Status";
            this.colHistStatus.Name = "colHistStatus";
            this.colHistStatus.ReadOnly = true;
            this.colHistStatus.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistStatus.Width = 84;
            //
            // colHistDuration
            //
            this.colHistDuration.HeaderText = "Duration";
            this.colHistDuration.Name = "colHistDuration";
            this.colHistDuration.ReadOnly = true;
            this.colHistDuration.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistDuration.Width = 72;
            //
            // colHistRows
            //
            this.colHistRows.HeaderText = "Rows";
            this.colHistRows.Name = "colHistRows";
            this.colHistRows.ReadOnly = true;
            this.colHistRows.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistRows.Width = 64;
            //
            // colHistAffected
            //
            this.colHistAffected.HeaderText = "Affected";
            this.colHistAffected.Name = "colHistAffected";
            this.colHistAffected.ReadOnly = true;
            this.colHistAffected.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistAffected.Width = 64;
            //
            // colHistError
            //
            this.colHistError.HeaderText = "Error";
            this.colHistError.Name = "colHistError";
            this.colHistError.ReadOnly = true;
            this.colHistError.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colHistError.Width = 56;
            //
            // colHistQuery
            //
            this.colHistQuery.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colHistQuery.FillWeight = 200F;
            this.colHistQuery.MinimumWidth = 60;
            this.colHistQuery.HeaderText = "Query";
            this.colHistQuery.Name = "colHistQuery";
            this.colHistQuery.ReadOnly = true;
            this.colHistQuery.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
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
            // tlpStatus
            //
            this.tlpStatus.ColumnCount = 5;
            this.tlpStatus.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpStatus.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpStatus.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpStatus.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpStatus.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 120F));
            this.tlpStatus.Controls.Add(this.lblExecStatus, 0, 0);
            this.tlpStatus.Controls.Add(this.lblTransaction, 1, 0);
            this.tlpStatus.Controls.Add(this.btnCommit, 2, 0);
            this.tlpStatus.Controls.Add(this.btnRollback, 3, 0);
            this.tlpStatus.Controls.Add(this.lblPosition, 4, 0);
            this.tlpStatus.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpStatus.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.tlpStatus.Name = "tlpStatus";
            this.tlpStatus.RowCount = 1;
            this.tlpStatus.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpStatus.Size = new System.Drawing.Size(1056, 34);
            this.tlpStatus.TabIndex = 1;
            //
            // lblExecStatus
            //
            this.lblExecStatus.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.lblExecStatus.AutoEllipsis = true;
            this.lblExecStatus.Margin = new System.Windows.Forms.Padding(0);
            this.lblExecStatus.Name = "lblExecStatus";
            this.lblExecStatus.Size = new System.Drawing.Size(600, 20);
            this.lblExecStatus.TabIndex = 0;
            this.lblExecStatus.Text = "Ready.";
            this.lblExecStatus.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblExecStatus.UseMnemonic = false;
            //
            // lblTransaction
            //
            this.lblTransaction.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblTransaction.AutoSize = true;
            this.lblTransaction.Margin = new System.Windows.Forms.Padding(8, 0, 8, 0);
            this.lblTransaction.Name = "lblTransaction";
            this.lblTransaction.TabIndex = 1;
            this.lblTransaction.UseMnemonic = false;
            //
            // btnCommit
            //
            this.btnCommit.Margin = new System.Windows.Forms.Padding(0, 1, 6, 0);
            this.btnCommit.Name = "btnCommit";
            this.btnCommit.Size = new System.Drawing.Size(80, 28);
            this.btnCommit.TabIndex = 2;
            this.btnCommit.Text = "Co&mmit";
            this.btnCommit.Click += new System.EventHandler(this.BtnCommit_Click);
            //
            // btnRollback
            //
            this.btnRollback.Margin = new System.Windows.Forms.Padding(0, 1, 6, 0);
            this.btnRollback.Name = "btnRollback";
            this.btnRollback.Size = new System.Drawing.Size(84, 28);
            this.btnRollback.TabIndex = 3;
            this.btnRollback.Text = "Roll&back";
            this.btnRollback.Click += new System.EventHandler(this.BtnRollback_Click);
            //
            // lblPosition
            //
            this.lblPosition.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblPosition.Margin = new System.Windows.Forms.Padding(0);
            this.lblPosition.Name = "lblPosition";
            this.lblPosition.Size = new System.Drawing.Size(120, 30);
            this.lblPosition.TabIndex = 4;
            this.lblPosition.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.lblPosition.UseMnemonic = false;
            //
            // openFileDialog
            //
            this.openFileDialog.Filter = "SQL files (*.sql)|*.sql|Text files (*.txt)|*.txt|All files (*.*)|*.*";
            this.openFileDialog.Title = "Open a query";
            //
            // saveFileDialog
            //
            this.saveFileDialog.DefaultExt = "sql";
            this.saveFileDialog.Filter = "SQL files (*.sql)|*.sql|Text files (*.txt)|*.txt|All files (*.*)|*.*";
            this.saveFileDialog.Title = "Save the query";
            //
            // SqlQueryEditorForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.ClientSize = new System.Drawing.Size(1108, 760);
            this.Controls.Add(this.tlpRoot);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "SqlQueryEditorForm";
            this.Text = "SQL Query Editor";
            ((System.ComponentModel.ISupportInitialize)(this.dgvResults)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvHistory)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudTimeout)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudMaxRows)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).EndInit();
            this.splitMain.Panel1.ResumeLayout(false);
            this.splitMain.Panel2.ResumeLayout(false);
            this.tlpStatus.ResumeLayout(false);
            this.tlpStatus.PerformLayout();
            this.flpHistoryActions.ResumeLayout(false);
            this.flpHistoryActions.PerformLayout();
            this.tabPageHistory.ResumeLayout(false);
            this.tabPageHistory.PerformLayout();
            this.tabPageMessages.ResumeLayout(false);
            this.tabPageMessages.PerformLayout();
            this.tlpResultSets.ResumeLayout(false);
            this.tlpResultSets.PerformLayout();
            this.tabPageResults.ResumeLayout(false);
            this.tabPageResults.PerformLayout();
            this.tabResults.ResumeLayout(false);
            this.tabResults.PerformLayout();
            this.tlpResults.ResumeLayout(false);
            this.tlpResults.PerformLayout();
            this.cardResults.ResumeLayout(false);
            this.cardResults.PerformLayout();
            this.splitMain.ResumeLayout(false);
            this.splitMain.PerformLayout();
            this.flpEdit.ResumeLayout(false);
            this.flpEdit.PerformLayout();
            this.flpOptions.ResumeLayout(false);
            this.flpOptions.PerformLayout();
            this.flpRun.ResumeLayout(false);
            this.flpRun.PerformLayout();
            this.tlpToolbar.ResumeLayout(false);
            this.tlpToolbar.PerformLayout();
            this.cardToolbar.ResumeLayout(false);
            this.cardToolbar.PerformLayout();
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
        private System.Windows.Forms.Label lblDatabase;
        private System.Windows.Forms.ComboBox cboDatabase;
        private System.Windows.Forms.Button btnRefresh;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardToolbar;
        private System.Windows.Forms.TableLayoutPanel tlpToolbar;
        private System.Windows.Forms.FlowLayoutPanel flpRun;
        private System.Windows.Forms.Button btnExecute;
        private System.Windows.Forms.Button btnExecuteSelected;
        private System.Windows.Forms.Button btnExecuteBatch;
        private System.Windows.Forms.Button btnExecuteAll;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.FlowLayoutPanel flpOptions;
        private System.Windows.Forms.CheckBox chkReadOnly;
        private System.Windows.Forms.Label lblTimeout;
        private System.Windows.Forms.NumericUpDown nudTimeout;
        private System.Windows.Forms.Label lblMaxRows;
        private System.Windows.Forms.NumericUpDown nudMaxRows;
        private System.Windows.Forms.FlowLayoutPanel flpEdit;
        private System.Windows.Forms.Button btnNewTab;
        private System.Windows.Forms.Button btnOpen;
        private System.Windows.Forms.Button btnSave;
        private System.Windows.Forms.Button btnSaveAs;
        private System.Windows.Forms.Button btnCloseTab;
        private System.Windows.Forms.Button btnFormat;
        private System.Windows.Forms.Button btnComment;
        private System.Windows.Forms.Button btnUncomment;
        private System.Windows.Forms.Button btnFind;
        private System.Windows.Forms.Button btnClear;
        private System.Windows.Forms.SplitContainer splitMain;
        private System.Windows.Forms.TabControl tabEditors;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardResults;
        private System.Windows.Forms.TableLayoutPanel tlpResults;
        private System.Windows.Forms.TabControl tabResults;
        private System.Windows.Forms.TabPage tabPageResults;
        private System.Windows.Forms.TableLayoutPanel tlpResultSets;
        private System.Windows.Forms.ListBox lstResultSets;
        private System.Windows.Forms.DataGridView dgvResults;
        private System.Windows.Forms.Label lblResultInfo;
        private System.Windows.Forms.TabPage tabPageMessages;
        private System.Windows.Forms.RichTextBox rtbMessages;
        private System.Windows.Forms.Label lblMessagesNote;
        private System.Windows.Forms.TabPage tabPageHistory;
        private System.Windows.Forms.DataGridView dgvHistory;
        private System.Windows.Forms.FlowLayoutPanel flpHistoryActions;
        private System.Windows.Forms.ComboBox cboHistorySource;
        private System.Windows.Forms.TextBox txtHistoryFilter;
        private System.Windows.Forms.Button btnHistoryRefresh;
        private System.Windows.Forms.Button btnHistoryOpen;
        private System.Windows.Forms.Button btnHistoryClear;
        private System.Windows.Forms.Label lblHistoryNote;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistTime;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistDatabase;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistStatus;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistDuration;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistRows;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistAffected;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistError;
        private System.Windows.Forms.DataGridViewTextBoxColumn colHistQuery;
        private System.Windows.Forms.TableLayoutPanel tlpStatus;
        private System.Windows.Forms.Label lblExecStatus;
        private System.Windows.Forms.Label lblTransaction;
        private System.Windows.Forms.Button btnCommit;
        private System.Windows.Forms.Button btnRollback;
        private System.Windows.Forms.Label lblPosition;
        private System.Windows.Forms.ToolTip toolTip;
        private System.Windows.Forms.OpenFileDialog openFileDialog;
        private System.Windows.Forms.SaveFileDialog saveFileDialog;
    }
}
