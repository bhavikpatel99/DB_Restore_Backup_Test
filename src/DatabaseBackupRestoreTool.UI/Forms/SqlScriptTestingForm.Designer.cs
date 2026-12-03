namespace DatabaseBackupRestoreTool.UI.Forms
{
    partial class SqlScriptTestingForm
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
            this.cardTarget = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpTarget = new System.Windows.Forms.TableLayoutPanel();
            this.lblTargetTitle = new System.Windows.Forms.Label();
            this.lblDatabase = new System.Windows.Forms.Label();
            this.cboDatabase = new System.Windows.Forms.ComboBox();
            this.lblDbInfo = new System.Windows.Forms.Label();
            this.lblIsolation = new System.Windows.Forms.Label();
            this.flpIsolation = new System.Windows.Forms.FlowLayoutPanel();
            this.rbRollBack = new System.Windows.Forms.RadioButton();
            this.rbCommit = new System.Windows.Forms.RadioButton();
            this.cardTests = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tabTests = new System.Windows.Forms.TabControl();
            this.tabScripts = new System.Windows.Forms.TabPage();
            this.dgvScripts = new System.Windows.Forms.DataGridView();
            this.flpScriptActions = new System.Windows.Forms.FlowLayoutPanel();
            this.chkTestOnly = new System.Windows.Forms.CheckBox();
            this.btnSelectAll = new System.Windows.Forms.Button();
            this.btnAddFiles = new System.Windows.Forms.Button();
            this.btnReloadScripts = new System.Windows.Forms.Button();
            this.colRun = new System.Windows.Forms.DataGridViewCheckBoxColumn();
            this.colScript = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colCases = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colScriptNotes = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.tabObjects = new System.Windows.Forms.TabPage();
            this.flpObjects = new System.Windows.Forms.FlowLayoutPanel();
            this.chkObjects = new System.Windows.Forms.CheckBox();
            this.lblObjectsHint = new System.Windows.Forms.Label();
            this.chkModules = new System.Windows.Forms.CheckBox();
            this.lblModulesHint = new System.Windows.Forms.Label();
            this.chkReferences = new System.Windows.Forms.CheckBox();
            this.lblReferencesHint = new System.Windows.Forms.Label();
            this.tabProcedures = new System.Windows.Forms.TabPage();
            this.dgvProcedures = new System.Windows.Forms.DataGridView();
            this.lblProcedureHelp = new System.Windows.Forms.Label();
            this.flpProcedureActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnLoadProcedures = new System.Windows.Forms.Button();
            this.lblProcedureNote = new System.Windows.Forms.Label();
            this.colProcRun = new System.Windows.Forms.DataGridViewCheckBoxColumn();
            this.colProcName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colProcArgs = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colProcRows = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colProcReturn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colProcError = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.flpRun = new System.Windows.Forms.FlowLayoutPanel();
            this.btnRunSelected = new System.Windows.Forms.Button();
            this.btnRunAll = new System.Windows.Forms.Button();
            this.btnStop = new System.Windows.Forms.Button();
            this.pbTests = new System.Windows.Forms.ProgressBar();
            this.lblProgress = new System.Windows.Forms.Label();
            this.cardResults = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpResults = new System.Windows.Forms.TableLayoutPanel();
            this.pnlResultsHeader = new System.Windows.Forms.Panel();
            this.lblResultsTitle = new System.Windows.Forms.Label();
            this.flpRuns = new System.Windows.Forms.FlowLayoutPanel();
            this.lblRuns = new System.Windows.Forms.Label();
            this.cboRuns = new System.Windows.Forms.ComboBox();
            this.lblSummary = new System.Windows.Forms.Label();
            this.flpFilter = new System.Windows.Forms.FlowLayoutPanel();
            this.chkShowPassed = new System.Windows.Forms.CheckBox();
            this.lblResultsNote = new System.Windows.Forms.Label();
            this.dgvResults = new System.Windows.Forms.DataGridView();
            this.colStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colCategory = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colTest = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colExpected = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colActual = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colDuration = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.rtbDetails = new System.Windows.Forms.RichTextBox();
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.tlpRoot.SuspendLayout();
            this.cardBanner.SuspendLayout();
            this.tlpBanner.SuspendLayout();
            this.pnlBannerText.SuspendLayout();
            this.flpBannerActions.SuspendLayout();
            this.tlpMain.SuspendLayout();
            this.tlpLeft.SuspendLayout();
            this.cardTarget.SuspendLayout();
            this.tlpTarget.SuspendLayout();
            this.flpIsolation.SuspendLayout();
            this.cardTests.SuspendLayout();
            this.tabTests.SuspendLayout();
            this.tabScripts.SuspendLayout();
            this.flpScriptActions.SuspendLayout();
            this.tabObjects.SuspendLayout();
            this.flpObjects.SuspendLayout();
            this.tabProcedures.SuspendLayout();
            this.flpProcedureActions.SuspendLayout();
            this.flpRun.SuspendLayout();
            this.cardResults.SuspendLayout();
            this.tlpResults.SuspendLayout();
            this.pnlResultsHeader.SuspendLayout();
            this.flpRuns.SuspendLayout();
            this.flpFilter.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvScripts)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvProcedures)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvResults)).BeginInit();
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
            this.tlpMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 47F));
            this.tlpMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 53F));
            this.tlpMain.Controls.Add(this.tlpLeft, 0, 0);
            this.tlpMain.Controls.Add(this.cardResults, 1, 0);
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
            this.tlpLeft.Controls.Add(this.cardTarget, 0, 0);
            this.tlpLeft.Controls.Add(this.cardTests, 0, 1);
            this.tlpLeft.Controls.Add(this.flpRun, 0, 2);
            this.tlpLeft.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpLeft.Margin = new System.Windows.Forms.Padding(0, 0, 12, 0);
            this.tlpLeft.Name = "tlpLeft";
            this.tlpLeft.RowCount = 3;
            this.tlpLeft.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 168F));
            this.tlpLeft.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpLeft.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 48F));
            this.tlpLeft.Size = new System.Drawing.Size(486, 646);
            this.tlpLeft.TabIndex = 0;
            //
            // cardTarget
            //
            this.cardTarget.Controls.Add(this.tlpTarget);
            this.cardTarget.Controls.Add(this.lblTargetTitle);
            this.cardTarget.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardTarget.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this.cardTarget.Name = "cardTarget";
            this.cardTarget.Padding = new System.Windows.Forms.Padding(16, 10, 16, 8);
            this.cardTarget.Size = new System.Drawing.Size(486, 156);
            this.cardTarget.TabIndex = 0;
            //
            // lblTargetTitle
            //
            this.lblTargetTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblTargetTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblTargetTitle.Name = "lblTargetTitle";
            this.lblTargetTitle.Size = new System.Drawing.Size(454, 30);
            this.lblTargetTitle.TabIndex = 0;
            this.lblTargetTitle.Text = "1. Test database";
            this.lblTargetTitle.UseMnemonic = false;
            //
            // tlpTarget
            //
            this.tlpTarget.BackColor = System.Drawing.Color.White;
            this.tlpTarget.ColumnCount = 2;
            this.tlpTarget.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 96F));
            this.tlpTarget.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpTarget.Controls.Add(this.lblDatabase, 0, 0);
            this.tlpTarget.Controls.Add(this.cboDatabase, 1, 0);
            this.tlpTarget.Controls.Add(this.lblDbInfo, 0, 1);
            this.tlpTarget.SetColumnSpan(this.lblDbInfo, 2);
            this.tlpTarget.Controls.Add(this.lblIsolation, 0, 2);
            this.tlpTarget.Controls.Add(this.flpIsolation, 1, 2);
            this.tlpTarget.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpTarget.Margin = new System.Windows.Forms.Padding(0);
            this.tlpTarget.Name = "tlpTarget";
            this.tlpTarget.RowCount = 3;
            this.tlpTarget.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpTarget.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 40F));
            this.tlpTarget.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpTarget.Size = new System.Drawing.Size(454, 106);
            this.tlpTarget.TabIndex = 1;
            //
            // lblDatabase
            //
            this.lblDatabase.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblDatabase.AutoSize = true;
            this.lblDatabase.Name = "lblDatabase";
            this.lblDatabase.TabIndex = 0;
            this.lblDatabase.Text = "Database";
            //
            // cboDatabase
            //
            this.cboDatabase.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.cboDatabase.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboDatabase.Name = "cboDatabase";
            this.cboDatabase.Size = new System.Drawing.Size(300, 23);
            this.cboDatabase.TabIndex = 1;
            this.cboDatabase.SelectedIndexChanged += new System.EventHandler(this.CboDatabase_SelectedIndexChanged);
            //
            // lblDbInfo
            //
            this.lblDbInfo.AutoEllipsis = true;
            this.lblDbInfo.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblDbInfo.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblDbInfo.Name = "lblDbInfo";
            this.lblDbInfo.Size = new System.Drawing.Size(400, 40);
            this.lblDbInfo.TabIndex = 2;
            this.lblDbInfo.UseMnemonic = false;
            this.lblDbInfo.AutoEllipsis = false;
            //
            // lblIsolation
            //
            this.lblIsolation.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblIsolation.AutoSize = true;
            this.lblIsolation.Name = "lblIsolation";
            this.lblIsolation.TabIndex = 3;
            this.lblIsolation.Text = "Changes";
            //
            // flpIsolation
            //
            this.flpIsolation.Controls.Add(this.rbRollBack);
            this.flpIsolation.Controls.Add(this.rbCommit);
            this.flpIsolation.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpIsolation.Margin = new System.Windows.Forms.Padding(0);
            this.flpIsolation.Name = "flpIsolation";
            this.flpIsolation.Size = new System.Drawing.Size(358, 30);
            this.flpIsolation.TabIndex = 4;
            this.flpIsolation.WrapContents = false;
            //
            // rbRollBack
            //
            this.rbRollBack.AutoSize = true;
            this.rbRollBack.Checked = true;
            this.rbRollBack.Margin = new System.Windows.Forms.Padding(0, 4, 14, 0);
            this.rbRollBack.Name = "rbRollBack";
            this.rbRollBack.TabIndex = 0;
            this.rbRollBack.TabStop = true;
            this.rbRollBack.Text = "R&oll back all changes";
            this.rbRollBack.UseVisualStyleBackColor = true;
            this.rbRollBack.CheckedChanged += new System.EventHandler(this.Isolation_CheckedChanged);
            //
            // rbCommit
            //
            this.rbCommit.AutoSize = true;
            this.rbCommit.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.rbCommit.Name = "rbCommit";
            this.rbCommit.TabIndex = 1;
            this.rbCommit.Text = "&Keep changes";
            this.rbCommit.UseVisualStyleBackColor = true;
            this.rbCommit.CheckedChanged += new System.EventHandler(this.Isolation_CheckedChanged);
            //
            // cardTests
            //
            this.cardTests.Controls.Add(this.tabTests);
            this.cardTests.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardTests.Margin = new System.Windows.Forms.Padding(0, 0, 0, 8);
            this.cardTests.Name = "cardTests";
            this.cardTests.Padding = new System.Windows.Forms.Padding(12, 10, 12, 10);
            this.cardTests.Size = new System.Drawing.Size(486, 410);
            this.cardTests.TabIndex = 1;
            //
            // tabTests
            //
            this.tabTests.Controls.Add(this.tabScripts);
            this.tabTests.Controls.Add(this.tabObjects);
            this.tabTests.Controls.Add(this.tabProcedures);
            this.tabTests.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabTests.Name = "tabTests";
            this.tabTests.SelectedIndex = 0;
            this.tabTests.Size = new System.Drawing.Size(462, 390);
            this.tabTests.TabIndex = 0;
            this.tabTests.SelectedIndexChanged += new System.EventHandler(this.TabTests_SelectedIndexChanged);
            //
            // tabScripts
            //
            this.tabScripts.Controls.Add(this.dgvScripts);
            this.tabScripts.Controls.Add(this.flpScriptActions);
            this.tabScripts.Name = "tabScripts";
            this.tabScripts.Padding = new System.Windows.Forms.Padding(6);
            this.tabScripts.Size = new System.Drawing.Size(454, 362);
            this.tabScripts.TabIndex = 0;
            this.tabScripts.Text = "Test scripts";
            this.tabScripts.UseVisualStyleBackColor = true;
            //
            // flpScriptActions
            //
            this.flpScriptActions.Controls.Add(this.chkTestOnly);
            this.flpScriptActions.Controls.Add(this.btnSelectAll);
            this.flpScriptActions.Controls.Add(this.btnAddFiles);
            this.flpScriptActions.Controls.Add(this.btnReloadScripts);
            this.flpScriptActions.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpScriptActions.Margin = new System.Windows.Forms.Padding(0);
            this.flpScriptActions.Name = "flpScriptActions";
            this.flpScriptActions.Size = new System.Drawing.Size(442, 36);
            this.flpScriptActions.TabIndex = 0;
            this.flpScriptActions.WrapContents = false;
            //
            // chkTestOnly
            //
            this.chkTestOnly.AutoSize = true;
            this.chkTestOnly.Margin = new System.Windows.Forms.Padding(0, 8, 10, 0);
            this.chkTestOnly.Name = "chkTestOnly";
            this.chkTestOnly.TabIndex = 0;
            this.chkTestOnly.Text = "&Test scripts only";
            this.chkTestOnly.UseVisualStyleBackColor = true;
            this.chkTestOnly.Checked = true;
            this.chkTestOnly.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkTestOnly.CheckedChanged += new System.EventHandler(this.ChkTestOnly_CheckedChanged);
            //
            // btnSelectAll
            //
            this.btnSelectAll.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnSelectAll.Name = "btnSelectAll";
            this.btnSelectAll.Size = new System.Drawing.Size(86, 28);
            this.btnSelectAll.TabIndex = 1;
            this.btnSelectAll.Text = "Select a&ll";
            this.btnSelectAll.Click += new System.EventHandler(this.BtnSelectAll_Click);
            //
            // btnAddFiles
            //
            this.btnAddFiles.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnAddFiles.Name = "btnAddFiles";
            this.btnAddFiles.Size = new System.Drawing.Size(92, 28);
            this.btnAddFiles.TabIndex = 2;
            this.btnAddFiles.Text = "Add &files...";
            this.btnAddFiles.Click += new System.EventHandler(this.BtnAddFiles_Click);
            //
            // btnReloadScripts
            //
            this.btnReloadScripts.Margin = new System.Windows.Forms.Padding(0);
            this.btnReloadScripts.Name = "btnReloadScripts";
            this.btnReloadScripts.Size = new System.Drawing.Size(70, 28);
            this.btnReloadScripts.TabIndex = 3;
            this.btnReloadScripts.Text = "Re&load";
            this.btnReloadScripts.Click += new System.EventHandler(this.BtnReloadScripts_Click);
            //
            // dgvScripts
            //
            this.dgvScripts.AllowUserToAddRows = false;
            this.dgvScripts.AllowUserToDeleteRows = false;
            this.dgvScripts.AllowUserToResizeRows = false;
            this.dgvScripts.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvScripts.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colRun,
            this.colScript,
            this.colCases,
            this.colScriptNotes});
            this.dgvScripts.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvScripts.Margin = new System.Windows.Forms.Padding(0);
            this.dgvScripts.MultiSelect = false;
            this.dgvScripts.Name = "dgvScripts";
            this.dgvScripts.RowHeadersVisible = false;
            this.dgvScripts.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvScripts.Size = new System.Drawing.Size(442, 320);
            this.dgvScripts.TabIndex = 1;
            this.dgvScripts.CellValueChanged += new System.Windows.Forms.DataGridViewCellEventHandler(this.DgvScripts_CellValueChanged);
            this.dgvScripts.CurrentCellDirtyStateChanged += new System.EventHandler(this.Grid_CurrentCellDirtyStateChanged);
            //
            // colRun
            //
            this.colRun.HeaderText = "";
            this.colRun.Name = "colRun";
            this.colRun.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colRun.Width = 30;
            //
            // colScript
            //
            this.colScript.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colScript.FillWeight = 100F;
            this.colScript.MinimumWidth = 60;
            this.colScript.HeaderText = "Script";
            this.colScript.Name = "colScript";
            this.colScript.ReadOnly = true;
            this.colScript.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colCases
            //
            this.colCases.HeaderText = "Tests";
            this.colCases.Name = "colCases";
            this.colCases.ReadOnly = true;
            this.colCases.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colCases.Width = 50;
            //
            // colScriptNotes
            //
            this.colScriptNotes.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colScriptNotes.FillWeight = 70F;
            this.colScriptNotes.MinimumWidth = 60;
            this.colScriptNotes.HeaderText = "Notes";
            this.colScriptNotes.Name = "colScriptNotes";
            this.colScriptNotes.ReadOnly = true;
            this.colScriptNotes.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // tabObjects
            //
            this.tabObjects.Controls.Add(this.flpObjects);
            this.tabObjects.Name = "tabObjects";
            this.tabObjects.Padding = new System.Windows.Forms.Padding(10);
            this.tabObjects.Size = new System.Drawing.Size(454, 362);
            this.tabObjects.TabIndex = 1;
            this.tabObjects.Text = "Database objects";
            this.tabObjects.UseVisualStyleBackColor = true;
            //
            // flpObjects
            //
            this.flpObjects.Controls.Add(this.chkObjects);
            this.flpObjects.Controls.Add(this.lblObjectsHint);
            this.flpObjects.Controls.Add(this.chkModules);
            this.flpObjects.Controls.Add(this.lblModulesHint);
            this.flpObjects.Controls.Add(this.chkReferences);
            this.flpObjects.Controls.Add(this.lblReferencesHint);
            this.flpObjects.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpObjects.Margin = new System.Windows.Forms.Padding(0);
            this.flpObjects.Name = "flpObjects";
            this.flpObjects.Size = new System.Drawing.Size(434, 342);
            this.flpObjects.TabIndex = 0;
            this.flpObjects.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
            //
            // chkObjects
            //
            this.chkObjects.AutoSize = true;
            this.chkObjects.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.chkObjects.Name = "chkObjects";
            this.chkObjects.TabIndex = 0;
            this.chkObjects.Text = "Objects created by the downloaded scripts &exist";
            this.chkObjects.UseVisualStyleBackColor = true;
            this.chkObjects.Checked = true;
            this.chkObjects.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkObjects.CheckedChanged += new System.EventHandler(this.Objects_CheckedChanged);
            //
            // chkModules
            //
            this.chkModules.AutoSize = true;
            this.chkModules.Margin = new System.Windows.Forms.Padding(0, 12, 0, 0);
            this.chkModules.Name = "chkModules";
            this.chkModules.TabIndex = 2;
            this.chkModules.Text = "Procedures, views, functions and triggers &compile";
            this.chkModules.UseVisualStyleBackColor = true;
            this.chkModules.Checked = true;
            this.chkModules.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkModules.CheckedChanged += new System.EventHandler(this.Objects_CheckedChanged);
            //
            // chkReferences
            //
            this.chkReferences.AutoSize = true;
            this.chkReferences.Margin = new System.Windows.Forms.Padding(0, 12, 0, 0);
            this.chkReferences.Name = "chkReferences";
            this.chkReferences.TabIndex = 4;
            this.chkReferences.Text = "References point to &existing objects";
            this.chkReferences.UseVisualStyleBackColor = true;
            this.chkReferences.Checked = true;
            this.chkReferences.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkReferences.CheckedChanged += new System.EventHandler(this.Objects_CheckedChanged);
            //
            // lblObjectsHint
            //
            this.lblObjectsHint.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblObjectsHint.Margin = new System.Windows.Forms.Padding(18, 2, 0, 0);
            this.lblObjectsHint.MaximumSize = new System.Drawing.Size(410, 0);
            this.lblObjectsHint.AutoSize = true;
            this.lblObjectsHint.Name = "lblObjectsHint";
            this.lblObjectsHint.TabIndex = 1;
            this.lblObjectsHint.Text = "Tables, views, procedures, functions, triggers, indexes, schemas and types created by the downloaded scripts (objects dropped by a later script are not expected). Read-only.";
            this.lblObjectsHint.UseMnemonic = false;
            //
            // lblModulesHint
            //
            this.lblModulesHint.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblModulesHint.Margin = new System.Windows.Forms.Padding(18, 2, 0, 0);
            this.lblModulesHint.MaximumSize = new System.Drawing.Size(410, 0);
            this.lblModulesHint.AutoSize = true;
            this.lblModulesHint.Name = "lblModulesHint";
            this.lblModulesHint.TabIndex = 3;
            this.lblModulesHint.Text = "Every procedure, view, function and trigger of the test database is bound against the current schema, as a recompilation would (for example a dropped column). Read-only.";
            this.lblModulesHint.UseMnemonic = false;
            //
            // lblReferencesHint
            //
            this.lblReferencesHint.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblReferencesHint.Margin = new System.Windows.Forms.Padding(18, 2, 0, 0);
            this.lblReferencesHint.MaximumSize = new System.Drawing.Size(410, 0);
            this.lblReferencesHint.AutoSize = true;
            this.lblReferencesHint.Name = "lblReferencesHint";
            this.lblReferencesHint.TabIndex = 5;
            this.lblReferencesHint.Text = "Modules that refer to tables, views or procedures that do not exist are reported as warnings. Read-only.";
            this.lblReferencesHint.UseMnemonic = false;
            //
            // tabProcedures
            //
            this.tabProcedures.Controls.Add(this.dgvProcedures);
            this.tabProcedures.Controls.Add(this.lblProcedureHelp);
            this.tabProcedures.Controls.Add(this.flpProcedureActions);
            this.tabProcedures.Name = "tabProcedures";
            this.tabProcedures.Padding = new System.Windows.Forms.Padding(6);
            this.tabProcedures.Size = new System.Drawing.Size(454, 362);
            this.tabProcedures.TabIndex = 2;
            this.tabProcedures.Text = "Stored procedures";
            this.tabProcedures.UseVisualStyleBackColor = true;
            //
            // flpProcedureActions
            //
            this.flpProcedureActions.Controls.Add(this.btnLoadProcedures);
            this.flpProcedureActions.Controls.Add(this.lblProcedureNote);
            this.flpProcedureActions.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpProcedureActions.Margin = new System.Windows.Forms.Padding(0);
            this.flpProcedureActions.Name = "flpProcedureActions";
            this.flpProcedureActions.Size = new System.Drawing.Size(442, 36);
            this.flpProcedureActions.TabIndex = 0;
            this.flpProcedureActions.WrapContents = false;
            //
            // btnLoadProcedures
            //
            this.btnLoadProcedures.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnLoadProcedures.Name = "btnLoadProcedures";
            this.btnLoadProcedures.Size = new System.Drawing.Size(124, 28);
            this.btnLoadProcedures.TabIndex = 0;
            this.btnLoadProcedures.Text = "Load &procedures";
            this.btnLoadProcedures.Click += new System.EventHandler(this.BtnLoadProcedures_Click);
            //
            // lblProcedureNote
            //
            this.lblProcedureNote.AutoSize = true;
            this.lblProcedureNote.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblProcedureNote.Margin = new System.Windows.Forms.Padding(4, 8, 0, 0);
            this.lblProcedureNote.Name = "lblProcedureNote";
            this.lblProcedureNote.TabIndex = 1;
            this.lblProcedureNote.UseMnemonic = false;
            //
            // dgvProcedures
            //
            this.dgvProcedures.AllowUserToAddRows = false;
            this.dgvProcedures.AllowUserToDeleteRows = false;
            this.dgvProcedures.AllowUserToResizeRows = false;
            this.dgvProcedures.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvProcedures.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colProcRun,
            this.colProcName,
            this.colProcArgs,
            this.colProcRows,
            this.colProcReturn,
            this.colProcError});
            this.dgvProcedures.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvProcedures.Margin = new System.Windows.Forms.Padding(0);
            this.dgvProcedures.MultiSelect = false;
            this.dgvProcedures.Name = "dgvProcedures";
            this.dgvProcedures.RowHeadersVisible = false;
            this.dgvProcedures.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvProcedures.Size = new System.Drawing.Size(442, 270);
            this.dgvProcedures.TabIndex = 1;
            this.dgvProcedures.CellValueChanged += new System.Windows.Forms.DataGridViewCellEventHandler(this.DgvProcedures_CellValueChanged);
            this.dgvProcedures.CurrentCellDirtyStateChanged += new System.EventHandler(this.Grid_CurrentCellDirtyStateChanged);
            this.dgvProcedures.SelectionChanged += new System.EventHandler(this.DgvProcedures_SelectionChanged);
            //
            // colProcRun
            //
            this.colProcRun.HeaderText = "";
            this.colProcRun.Name = "colProcRun";
            this.colProcRun.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colProcRun.Width = 28;
            //
            // colProcName
            //
            this.colProcName.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colProcName.FillWeight = 105F;
            this.colProcName.MinimumWidth = 60;
            this.colProcName.HeaderText = "Procedure";
            this.colProcName.Name = "colProcName";
            this.colProcName.ReadOnly = true;
            this.colProcName.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colProcArgs
            //
            this.colProcArgs.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colProcArgs.FillWeight = 100F;
            this.colProcArgs.MinimumWidth = 60;
            this.colProcArgs.HeaderText = "Arguments";
            this.colProcArgs.Name = "colProcArgs";
            this.colProcArgs.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colProcRows
            //
            this.colProcRows.HeaderText = "Rows";
            this.colProcRows.Name = "colProcRows";
            this.colProcRows.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colProcRows.Width = 40;
            //
            // colProcReturn
            //
            this.colProcReturn.HeaderText = "Return";
            this.colProcReturn.Name = "colProcReturn";
            this.colProcReturn.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colProcReturn.Width = 48;
            //
            // colProcError
            //
            this.colProcError.HeaderText = "Error";
            this.colProcError.Name = "colProcError";
            this.colProcError.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colProcError.Width = 40;
            //
            // lblProcedureHelp
            //
            this.lblProcedureHelp.AutoEllipsis = true;
            this.lblProcedureHelp.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.lblProcedureHelp.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblProcedureHelp.Name = "lblProcedureHelp";
            this.lblProcedureHelp.Size = new System.Drawing.Size(400, 80);
            this.lblProcedureHelp.TabIndex = 2;
            this.lblProcedureHelp.UseMnemonic = false;
            this.lblProcedureHelp.Text = "Arguments: @Id = 5, @Name = N'Ann', @Day = '2026-01-01', @Flag = NULL. Optional: expected rows of the last result set, RETURN value, or the error number the call must raise (0 = any). Each call runs in a transaction that is rolled back.";
            this.lblProcedureHelp.AutoEllipsis = false;
            //
            // flpRun
            //
            this.flpRun.Controls.Add(this.btnRunSelected);
            this.flpRun.Controls.Add(this.btnRunAll);
            this.flpRun.Controls.Add(this.btnStop);
            this.flpRun.Controls.Add(this.pbTests);
            this.flpRun.Controls.Add(this.lblProgress);
            this.flpRun.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpRun.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.flpRun.Name = "flpRun";
            this.flpRun.Size = new System.Drawing.Size(486, 48);
            this.flpRun.TabIndex = 2;
            this.flpRun.WrapContents = false;
            //
            // btnRunSelected
            //
            this.btnRunSelected.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnRunSelected.Name = "btnRunSelected";
            this.btnRunSelected.Size = new System.Drawing.Size(116, 34);
            this.btnRunSelected.TabIndex = 0;
            this.btnRunSelected.Text = "Run &Selected";
            this.btnRunSelected.Click += new System.EventHandler(this.BtnRunSelected_Click);
            //
            // btnRunAll
            //
            this.btnRunAll.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnRunAll.Name = "btnRunAll";
            this.btnRunAll.Size = new System.Drawing.Size(90, 34);
            this.btnRunAll.TabIndex = 1;
            this.btnRunAll.Text = "Run &All";
            this.btnRunAll.Click += new System.EventHandler(this.BtnRunAll_Click);
            //
            // btnStop
            //
            this.btnStop.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnStop.Name = "btnStop";
            this.btnStop.Size = new System.Drawing.Size(70, 34);
            this.btnStop.TabIndex = 2;
            this.btnStop.Text = "S&top";
            this.btnStop.Click += new System.EventHandler(this.BtnStop_Click);
            //
            // pbTests
            //
            this.pbTests.Margin = new System.Windows.Forms.Padding(6, 6, 6, 0);
            this.pbTests.Name = "pbTests";
            this.pbTests.Size = new System.Drawing.Size(110, 22);
            this.pbTests.TabIndex = 3;
            this.pbTests.Visible = false;
            //
            // lblProgress
            //
            this.lblProgress.AutoSize = true;
            this.lblProgress.Margin = new System.Windows.Forms.Padding(0, 9, 0, 0);
            this.lblProgress.Name = "lblProgress";
            this.lblProgress.TabIndex = 4;
            this.lblProgress.UseMnemonic = false;
            //
            // cardResults
            //
            this.cardResults.Controls.Add(this.tlpResults);
            this.cardResults.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardResults.Margin = new System.Windows.Forms.Padding(0);
            this.cardResults.Name = "cardResults";
            this.cardResults.Padding = new System.Windows.Forms.Padding(16, 10, 16, 10);
            this.cardResults.Size = new System.Drawing.Size(562, 646);
            this.cardResults.TabIndex = 1;
            //
            // tlpResults
            //
            this.tlpResults.BackColor = System.Drawing.Color.White;
            this.tlpResults.ColumnCount = 1;
            this.tlpResults.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpResults.Controls.Add(this.pnlResultsHeader, 0, 0);
            this.tlpResults.Controls.Add(this.lblSummary, 0, 1);
            this.tlpResults.Controls.Add(this.flpFilter, 0, 2);
            this.tlpResults.Controls.Add(this.dgvResults, 0, 3);
            this.tlpResults.Controls.Add(this.rtbDetails, 0, 4);
            this.tlpResults.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpResults.Margin = new System.Windows.Forms.Padding(0);
            this.tlpResults.Name = "tlpResults";
            this.tlpResults.RowCount = 5;
            this.tlpResults.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this.tlpResults.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpResults.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpResults.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 58F));
            this.tlpResults.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 42F));
            this.tlpResults.Size = new System.Drawing.Size(530, 626);
            this.tlpResults.TabIndex = 0;
            //
            // pnlResultsHeader
            //
            this.pnlResultsHeader.Controls.Add(this.lblResultsTitle);
            this.pnlResultsHeader.Controls.Add(this.flpRuns);
            this.pnlResultsHeader.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlResultsHeader.Margin = new System.Windows.Forms.Padding(0);
            this.pnlResultsHeader.Name = "pnlResultsHeader";
            this.pnlResultsHeader.Size = new System.Drawing.Size(530, 36);
            this.pnlResultsHeader.TabIndex = 0;
            //
            // lblResultsTitle
            //
            this.lblResultsTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblResultsTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblResultsTitle.Name = "lblResultsTitle";
            this.lblResultsTitle.Size = new System.Drawing.Size(200, 36);
            this.lblResultsTitle.TabIndex = 0;
            this.lblResultsTitle.Text = "3. Results";
            this.lblResultsTitle.UseMnemonic = false;
            //
            // flpRuns
            //
            this.flpRuns.Controls.Add(this.lblRuns);
            this.flpRuns.Controls.Add(this.cboRuns);
            this.flpRuns.Dock = System.Windows.Forms.DockStyle.Right;
            this.flpRuns.Margin = new System.Windows.Forms.Padding(0);
            this.flpRuns.Name = "flpRuns";
            this.flpRuns.Size = new System.Drawing.Size(330, 36);
            this.flpRuns.TabIndex = 1;
            this.flpRuns.AutoSize = true;
            this.flpRuns.WrapContents = false;
            //
            // lblRuns
            //
            this.lblRuns.AutoSize = true;
            this.lblRuns.Margin = new System.Windows.Forms.Padding(0, 9, 6, 0);
            this.lblRuns.Name = "lblRuns";
            this.lblRuns.TabIndex = 0;
            this.lblRuns.Text = "Run";
            //
            // cboRuns
            //
            this.cboRuns.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboRuns.Margin = new System.Windows.Forms.Padding(0, 5, 0, 0);
            this.cboRuns.Name = "cboRuns";
            this.cboRuns.Size = new System.Drawing.Size(260, 23);
            this.cboRuns.TabIndex = 1;
            this.cboRuns.SelectionChangeCommitted += new System.EventHandler(this.CboRuns_SelectionChangeCommitted);
            //
            // lblSummary
            //
            this.lblSummary.AutoEllipsis = true;
            this.lblSummary.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblSummary.Font = new System.Drawing.Font("Segoe UI Semibold", 9.75F);
            this.lblSummary.Name = "lblSummary";
            this.lblSummary.Size = new System.Drawing.Size(530, 30);
            this.lblSummary.TabIndex = 1;
            this.lblSummary.Text = "No tests run yet.";
            this.lblSummary.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblSummary.UseMnemonic = false;
            //
            // flpFilter
            //
            this.flpFilter.Controls.Add(this.chkShowPassed);
            this.flpFilter.Controls.Add(this.lblResultsNote);
            this.flpFilter.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpFilter.Margin = new System.Windows.Forms.Padding(0);
            this.flpFilter.Name = "flpFilter";
            this.flpFilter.Size = new System.Drawing.Size(530, 30);
            this.flpFilter.TabIndex = 2;
            this.flpFilter.WrapContents = false;
            //
            // chkShowPassed
            //
            this.chkShowPassed.AutoSize = true;
            this.chkShowPassed.Margin = new System.Windows.Forms.Padding(0, 6, 12, 0);
            this.chkShowPassed.Name = "chkShowPassed";
            this.chkShowPassed.TabIndex = 0;
            this.chkShowPassed.Text = "Show &passed";
            this.chkShowPassed.UseVisualStyleBackColor = true;
            this.chkShowPassed.Checked = true;
            this.chkShowPassed.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkShowPassed.CheckedChanged += new System.EventHandler(this.ChkShowPassed_CheckedChanged);
            //
            // lblResultsNote
            //
            this.lblResultsNote.AutoSize = true;
            this.lblResultsNote.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblResultsNote.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            this.lblResultsNote.Name = "lblResultsNote";
            this.lblResultsNote.TabIndex = 1;
            this.lblResultsNote.UseMnemonic = false;
            //
            // dgvResults
            //
            this.dgvResults.AllowUserToAddRows = false;
            this.dgvResults.AllowUserToDeleteRows = false;
            this.dgvResults.AllowUserToResizeRows = false;
            this.dgvResults.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvResults.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colStatus,
            this.colCategory,
            this.colTest,
            this.colExpected,
            this.colActual,
            this.colDuration});
            this.dgvResults.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvResults.Margin = new System.Windows.Forms.Padding(0);
            this.dgvResults.MultiSelect = false;
            this.dgvResults.Name = "dgvResults";
            this.dgvResults.RowHeadersVisible = false;
            this.dgvResults.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvResults.Size = new System.Drawing.Size(530, 300);
            this.dgvResults.TabIndex = 3;
            this.dgvResults.ReadOnly = true;
            this.dgvResults.SelectionChanged += new System.EventHandler(this.DgvResults_SelectionChanged);
            this.dgvResults.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.DgvResults_CellFormatting);
            //
            // colStatus
            //
            this.colStatus.HeaderText = "Status";
            this.colStatus.Name = "colStatus";
            this.colStatus.ReadOnly = true;
            this.colStatus.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colStatus.Width = 68;
            //
            // colCategory
            //
            this.colCategory.HeaderText = "Kind";
            this.colCategory.Name = "colCategory";
            this.colCategory.ReadOnly = true;
            this.colCategory.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colCategory.Width = 70;
            //
            // colTest
            //
            this.colTest.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colTest.FillWeight = 130F;
            this.colTest.MinimumWidth = 60;
            this.colTest.HeaderText = "Test";
            this.colTest.Name = "colTest";
            this.colTest.ReadOnly = true;
            this.colTest.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colExpected
            //
            this.colExpected.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colExpected.FillWeight = 50F;
            this.colExpected.MinimumWidth = 60;
            this.colExpected.HeaderText = "Expected";
            this.colExpected.Name = "colExpected";
            this.colExpected.ReadOnly = true;
            this.colExpected.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colActual
            //
            this.colActual.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colActual.FillWeight = 60F;
            this.colActual.MinimumWidth = 60;
            this.colActual.HeaderText = "Actual";
            this.colActual.Name = "colActual";
            this.colActual.ReadOnly = true;
            this.colActual.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colDuration
            //
            this.colDuration.HeaderText = "Time";
            this.colDuration.Name = "colDuration";
            this.colDuration.ReadOnly = true;
            this.colDuration.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colDuration.Width = 64;
            //
            // rtbDetails
            //
            this.rtbDetails.BackColor = System.Drawing.Color.White;
            this.rtbDetails.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.rtbDetails.DetectUrls = false;
            this.rtbDetails.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rtbDetails.Font = new System.Drawing.Font("Consolas", 8.25F);
            this.rtbDetails.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            this.rtbDetails.Name = "rtbDetails";
            this.rtbDetails.ReadOnly = true;
            this.rtbDetails.Size = new System.Drawing.Size(530, 220);
            this.rtbDetails.TabIndex = 4;
            this.rtbDetails.Text = "";
            //
            // SqlScriptTestingForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.ClientSize = new System.Drawing.Size(1108, 760);
            this.Controls.Add(this.tlpRoot);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "SqlScriptTestingForm";
            this.Text = "Script Testing";
            ((System.ComponentModel.ISupportInitialize)(this.dgvScripts)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvProcedures)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvResults)).EndInit();
            this.flpFilter.ResumeLayout(false);
            this.flpFilter.PerformLayout();
            this.flpRuns.ResumeLayout(false);
            this.flpRuns.PerformLayout();
            this.pnlResultsHeader.ResumeLayout(false);
            this.pnlResultsHeader.PerformLayout();
            this.tlpResults.ResumeLayout(false);
            this.tlpResults.PerformLayout();
            this.cardResults.ResumeLayout(false);
            this.cardResults.PerformLayout();
            this.flpRun.ResumeLayout(false);
            this.flpRun.PerformLayout();
            this.flpProcedureActions.ResumeLayout(false);
            this.flpProcedureActions.PerformLayout();
            this.tabProcedures.ResumeLayout(false);
            this.tabProcedures.PerformLayout();
            this.flpObjects.ResumeLayout(false);
            this.flpObjects.PerformLayout();
            this.tabObjects.ResumeLayout(false);
            this.tabObjects.PerformLayout();
            this.flpScriptActions.ResumeLayout(false);
            this.flpScriptActions.PerformLayout();
            this.tabScripts.ResumeLayout(false);
            this.tabScripts.PerformLayout();
            this.tabTests.ResumeLayout(false);
            this.tabTests.PerformLayout();
            this.cardTests.ResumeLayout(false);
            this.cardTests.PerformLayout();
            this.flpIsolation.ResumeLayout(false);
            this.flpIsolation.PerformLayout();
            this.tlpTarget.ResumeLayout(false);
            this.tlpTarget.PerformLayout();
            this.cardTarget.ResumeLayout(false);
            this.cardTarget.PerformLayout();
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
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardTarget;
        private System.Windows.Forms.TableLayoutPanel tlpTarget;
        private System.Windows.Forms.Label lblTargetTitle;
        private System.Windows.Forms.Label lblDatabase;
        private System.Windows.Forms.ComboBox cboDatabase;
        private System.Windows.Forms.Label lblDbInfo;
        private System.Windows.Forms.Label lblIsolation;
        private System.Windows.Forms.FlowLayoutPanel flpIsolation;
        private System.Windows.Forms.RadioButton rbRollBack;
        private System.Windows.Forms.RadioButton rbCommit;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardTests;
        private System.Windows.Forms.TabControl tabTests;
        private System.Windows.Forms.TabPage tabScripts;
        private System.Windows.Forms.DataGridView dgvScripts;
        private System.Windows.Forms.FlowLayoutPanel flpScriptActions;
        private System.Windows.Forms.CheckBox chkTestOnly;
        private System.Windows.Forms.Button btnSelectAll;
        private System.Windows.Forms.Button btnAddFiles;
        private System.Windows.Forms.Button btnReloadScripts;
        private System.Windows.Forms.DataGridViewCheckBoxColumn colRun;
        private System.Windows.Forms.DataGridViewTextBoxColumn colScript;
        private System.Windows.Forms.DataGridViewTextBoxColumn colCases;
        private System.Windows.Forms.DataGridViewTextBoxColumn colScriptNotes;
        private System.Windows.Forms.TabPage tabObjects;
        private System.Windows.Forms.FlowLayoutPanel flpObjects;
        private System.Windows.Forms.CheckBox chkObjects;
        private System.Windows.Forms.Label lblObjectsHint;
        private System.Windows.Forms.CheckBox chkModules;
        private System.Windows.Forms.Label lblModulesHint;
        private System.Windows.Forms.CheckBox chkReferences;
        private System.Windows.Forms.Label lblReferencesHint;
        private System.Windows.Forms.TabPage tabProcedures;
        private System.Windows.Forms.DataGridView dgvProcedures;
        private System.Windows.Forms.Label lblProcedureHelp;
        private System.Windows.Forms.FlowLayoutPanel flpProcedureActions;
        private System.Windows.Forms.Button btnLoadProcedures;
        private System.Windows.Forms.Label lblProcedureNote;
        private System.Windows.Forms.DataGridViewCheckBoxColumn colProcRun;
        private System.Windows.Forms.DataGridViewTextBoxColumn colProcName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colProcArgs;
        private System.Windows.Forms.DataGridViewTextBoxColumn colProcRows;
        private System.Windows.Forms.DataGridViewTextBoxColumn colProcReturn;
        private System.Windows.Forms.DataGridViewTextBoxColumn colProcError;
        private System.Windows.Forms.FlowLayoutPanel flpRun;
        private System.Windows.Forms.Button btnRunSelected;
        private System.Windows.Forms.Button btnRunAll;
        private System.Windows.Forms.Button btnStop;
        private System.Windows.Forms.ProgressBar pbTests;
        private System.Windows.Forms.Label lblProgress;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardResults;
        private System.Windows.Forms.TableLayoutPanel tlpResults;
        private System.Windows.Forms.Panel pnlResultsHeader;
        private System.Windows.Forms.Label lblResultsTitle;
        private System.Windows.Forms.FlowLayoutPanel flpRuns;
        private System.Windows.Forms.Label lblRuns;
        private System.Windows.Forms.ComboBox cboRuns;
        private System.Windows.Forms.Label lblSummary;
        private System.Windows.Forms.FlowLayoutPanel flpFilter;
        private System.Windows.Forms.CheckBox chkShowPassed;
        private System.Windows.Forms.Label lblResultsNote;
        private System.Windows.Forms.DataGridView dgvResults;
        private System.Windows.Forms.DataGridViewTextBoxColumn colStatus;
        private System.Windows.Forms.DataGridViewTextBoxColumn colCategory;
        private System.Windows.Forms.DataGridViewTextBoxColumn colTest;
        private System.Windows.Forms.DataGridViewTextBoxColumn colExpected;
        private System.Windows.Forms.DataGridViewTextBoxColumn colActual;
        private System.Windows.Forms.DataGridViewTextBoxColumn colDuration;
        private System.Windows.Forms.RichTextBox rtbDetails;
        private System.Windows.Forms.ToolTip toolTip;
    }
}
