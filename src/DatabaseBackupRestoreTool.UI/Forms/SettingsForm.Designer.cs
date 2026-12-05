namespace DatabaseBackupRestoreTool.UI.Forms
{
    partial class SettingsForm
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
            this.badgeRole = new DatabaseBackupRestoreTool.UI.Controls.StatusBadge();
            this.pnlBannerText = new System.Windows.Forms.Panel();
            this.lblBannerDetail = new System.Windows.Forms.Label();
            this.lblBannerTitle = new System.Windows.Forms.Label();
            this.flpBannerActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnRefresh = new System.Windows.Forms.Button();
            this.cardMain = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tabSettings = new System.Windows.Forms.TabControl();
            this.tabAccess = new System.Windows.Forms.TabPage();
            this.tlpAccess = new System.Windows.Forms.TableLayoutPanel();
            this.lblAccessSummary = new System.Windows.Forms.Label();
            this.dgvPermissions = new System.Windows.Forms.DataGridView();
            this.colPermission = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMinimumRole = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAllowed = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.tabPolicy = new System.Windows.Forms.TabPage();
            this.tlpPolicy = new System.Windows.Forms.TableLayoutPanel();
            this.lblDefaultRole = new System.Windows.Forms.Label();
            this.cboDefaultRole = new System.Windows.Forms.ComboBox();
            this.lblProduction = new System.Windows.Forms.Label();
            this.chkAllowProductionExecution = new System.Windows.Forms.CheckBox();
            this.chkRequireBackup = new System.Windows.Forms.CheckBox();
            this.chkAllowRestoreOverProduction = new System.Windows.Forms.CheckBox();
            this.chkAllowProductionTesting = new System.Windows.Forms.CheckBox();
            this.lblRetention = new System.Windows.Forms.Label();
            this.flpRetention = new System.Windows.Forms.FlowLayoutPanel();
            this.nudRetention = new System.Windows.Forms.NumericUpDown();
            this.lblRetentionDays = new System.Windows.Forms.Label();
            this.flpPolicyActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnSavePolicy = new System.Windows.Forms.Button();
            this.btnUndoPolicy = new System.Windows.Forms.Button();
            this.btnPurgeAudit = new System.Windows.Forms.Button();
            this.lblPolicyStatus = new System.Windows.Forms.Label();
            this.lblPolicyNote = new System.Windows.Forms.Label();
            this.tabRoles = new System.Windows.Forms.TabPage();
            this.tlpRoles = new System.Windows.Forms.TableLayoutPanel();
            this.dgvRoles = new System.Windows.Forms.DataGridView();
            this.colPrincipal = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colPrincipalType = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colRole = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colNotes = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colGrantedBy = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colGranted = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.tlpRoleEditor = new System.Windows.Forms.TableLayoutPanel();
            this.lblPrincipal = new System.Windows.Forms.Label();
            this.txtPrincipal = new System.Windows.Forms.TextBox();
            this.cboPrincipalType = new System.Windows.Forms.ComboBox();
            this.cboRole = new System.Windows.Forms.ComboBox();
            this.lblNotes = new System.Windows.Forms.Label();
            this.txtNotes = new System.Windows.Forms.TextBox();
            this.flpRoleActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnNewRole = new System.Windows.Forms.Button();
            this.btnSaveRole = new System.Windows.Forms.Button();
            this.btnRemoveRole = new System.Windows.Forms.Button();
            this.lblRoleStatus = new System.Windows.Forms.Label();
            this.lblRolesNote = new System.Windows.Forms.Label();
            this.tabAudit = new System.Windows.Forms.TabPage();
            this.tlpAudit = new System.Windows.Forms.TableLayoutPanel();
            this.flpAuditFilters = new System.Windows.Forms.FlowLayoutPanel();
            this.lblAuditCategory = new System.Windows.Forms.Label();
            this.cboAuditCategory = new System.Windows.Forms.ComboBox();
            this.lblAuditOutcome = new System.Windows.Forms.Label();
            this.cboAuditOutcome = new System.Windows.Forms.ComboBox();
            this.lblAuditText = new System.Windows.Forms.Label();
            this.txtAuditText = new System.Windows.Forms.TextBox();
            this.lblAuditDays = new System.Windows.Forms.Label();
            this.cboAuditPeriod = new System.Windows.Forms.ComboBox();
            this.btnAuditSearch = new System.Windows.Forms.Button();
            this.lblAuditCount = new System.Windows.Forms.Label();
            this.dgvAudit = new System.Windows.Forms.DataGridView();
            this.colAuditTime = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAuditUser = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAuditMachine = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAuditCategory = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAuditAction = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAuditOutcome = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAuditDetails = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.txtAuditDetail = new System.Windows.Forms.TextBox();
            this.tabChecks = new System.Windows.Forms.TabPage();
            this.tlpChecks = new System.Windows.Forms.TableLayoutPanel();
            this.flpChecks = new System.Windows.Forms.FlowLayoutPanel();
            this.btnRunChecks = new System.Windows.Forms.Button();
            this.lblChecksSummary = new System.Windows.Forms.Label();
            this.dgvChecks = new System.Windows.Forms.DataGridView();
            this.colCheckStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colCheckTitle = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colCheckDetail = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.tabConfig = new System.Windows.Forms.TabPage();
            this.tlpConfig = new System.Windows.Forms.TableLayoutPanel();
            this.dgvConfig = new System.Windows.Forms.DataGridView();
            this.colConfigName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colConfigValue = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.flpConfigActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnOpenDataFolder = new System.Windows.Forms.Button();
            this.btnOpenLogsFolder = new System.Windows.Forms.Button();
            this.btnOpenConfigFolder = new System.Windows.Forms.Button();
            this.lblConfigNote = new System.Windows.Forms.Label();
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.tlpRoot.SuspendLayout();
            this.cardBanner.SuspendLayout();
            this.tlpBanner.SuspendLayout();
            this.pnlBannerText.SuspendLayout();
            this.flpBannerActions.SuspendLayout();
            this.cardMain.SuspendLayout();
            this.tabSettings.SuspendLayout();
            this.tabAccess.SuspendLayout();
            this.tlpAccess.SuspendLayout();
            this.tabPolicy.SuspendLayout();
            this.tlpPolicy.SuspendLayout();
            this.flpRetention.SuspendLayout();
            this.flpPolicyActions.SuspendLayout();
            this.tabRoles.SuspendLayout();
            this.tlpRoles.SuspendLayout();
            this.tlpRoleEditor.SuspendLayout();
            this.flpRoleActions.SuspendLayout();
            this.tabAudit.SuspendLayout();
            this.tlpAudit.SuspendLayout();
            this.flpAuditFilters.SuspendLayout();
            this.tabChecks.SuspendLayout();
            this.tlpChecks.SuspendLayout();
            this.flpChecks.SuspendLayout();
            this.tabConfig.SuspendLayout();
            this.tlpConfig.SuspendLayout();
            this.flpConfigActions.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPermissions)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvRoles)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvAudit)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvChecks)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvConfig)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudRetention)).BeginInit();
            this.SuspendLayout();
            //
            // tlpRoot
            //
            this.tlpRoot.ColumnCount = 1;
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRoot.Controls.Add(this.cardBanner, 0, 0);
            this.tlpRoot.Controls.Add(this.cardMain, 0, 1);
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
            this.tlpBanner.Controls.Add(this.badgeRole, 0, 0);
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
            // badgeRole
            //
            this.badgeRole.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.badgeRole.Margin = new System.Windows.Forms.Padding(0, 3, 12, 3);
            this.badgeRole.Name = "badgeRole";
            this.badgeRole.TabIndex = 0;
            this.badgeRole.Text = "Checking access";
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
            this.lblBannerTitle.Text = "Your access";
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
            // cardMain
            //
            this.cardMain.Controls.Add(this.tabSettings);
            this.cardMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardMain.Margin = new System.Windows.Forms.Padding(0);
            this.cardMain.Name = "cardMain";
            this.cardMain.Padding = new System.Windows.Forms.Padding(12, 10, 12, 12);
            this.cardMain.Size = new System.Drawing.Size(1060, 646);
            this.cardMain.TabIndex = 1;
            //
            // tabSettings
            //
            this.tabSettings.Controls.Add(this.tabAccess);
            this.tabSettings.Controls.Add(this.tabPolicy);
            this.tabSettings.Controls.Add(this.tabRoles);
            this.tabSettings.Controls.Add(this.tabAudit);
            this.tabSettings.Controls.Add(this.tabChecks);
            this.tabSettings.Controls.Add(this.tabConfig);
            this.tabSettings.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabSettings.Name = "tabSettings";
            this.tabSettings.SelectedIndex = 0;
            this.tabSettings.Size = new System.Drawing.Size(1036, 624);
            this.tabSettings.TabIndex = 0;
            this.tabSettings.SelectedIndexChanged += new System.EventHandler(this.TabSettings_SelectedIndexChanged);
            //
            // tabAccess
            //
            this.tabAccess.Controls.Add(this.tlpAccess);
            this.tabAccess.Name = "tabAccess";
            this.tabAccess.Padding = new System.Windows.Forms.Padding(12);
            this.tabAccess.Size = new System.Drawing.Size(1020, 560);
            this.tabAccess.TabIndex = 0;
            this.tabAccess.Text = "Your access";
            this.tabAccess.UseVisualStyleBackColor = true;
            //
            // tlpAccess
            //
            this.tlpAccess.BackColor = System.Drawing.Color.White;
            this.tlpAccess.ColumnCount = 1;
            this.tlpAccess.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpAccess.Controls.Add(this.lblAccessSummary, 0, 0);
            this.tlpAccess.Controls.Add(this.dgvPermissions, 0, 1);
            this.tlpAccess.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpAccess.Margin = new System.Windows.Forms.Padding(0);
            this.tlpAccess.Name = "tlpAccess";
            this.tlpAccess.RowCount = 2;
            this.tlpAccess.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 72F));
            this.tlpAccess.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpAccess.Size = new System.Drawing.Size(996, 536);
            this.tlpAccess.TabIndex = 0;
            //
            // lblAccessSummary
            //
            this.lblAccessSummary.AutoEllipsis = true;
            this.lblAccessSummary.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblAccessSummary.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblAccessSummary.Name = "lblAccessSummary";
            this.lblAccessSummary.Size = new System.Drawing.Size(400, 72);
            this.lblAccessSummary.TabIndex = 0;
            this.lblAccessSummary.UseMnemonic = false;
            this.lblAccessSummary.AutoEllipsis = false;
            this.lblAccessSummary.Font = new System.Drawing.Font("Segoe UI", 9F);
            //
            // dgvPermissions
            //
            this.dgvPermissions.AllowUserToAddRows = false;
            this.dgvPermissions.AllowUserToDeleteRows = false;
            this.dgvPermissions.AllowUserToResizeRows = false;
            this.dgvPermissions.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvPermissions.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colPermission,
            this.colMinimumRole,
            this.colAllowed});
            this.dgvPermissions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvPermissions.Margin = new System.Windows.Forms.Padding(0);
            this.dgvPermissions.MultiSelect = false;
            this.dgvPermissions.Name = "dgvPermissions";
            this.dgvPermissions.RowHeadersVisible = false;
            this.dgvPermissions.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvPermissions.Size = new System.Drawing.Size(996, 464);
            this.dgvPermissions.TabIndex = 1;
            this.dgvPermissions.ReadOnly = true;
            this.dgvPermissions.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.DgvPermissions_CellFormatting);
            //
            // colPermission
            //
            this.colPermission.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colPermission.FillWeight = 100F;
            this.colPermission.MinimumWidth = 60;
            this.colPermission.HeaderText = "Operation";
            this.colPermission.Name = "colPermission";
            this.colPermission.ReadOnly = true;
            this.colPermission.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colMinimumRole
            //
            this.colMinimumRole.HeaderText = "Needs";
            this.colMinimumRole.Name = "colMinimumRole";
            this.colMinimumRole.ReadOnly = true;
            this.colMinimumRole.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colMinimumRole.Width = 170;
            //
            // colAllowed
            //
            this.colAllowed.HeaderText = "You";
            this.colAllowed.Name = "colAllowed";
            this.colAllowed.ReadOnly = true;
            this.colAllowed.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colAllowed.Width = 90;
            //
            // tabPolicy
            //
            this.tabPolicy.Controls.Add(this.tlpPolicy);
            this.tabPolicy.Name = "tabPolicy";
            this.tabPolicy.Padding = new System.Windows.Forms.Padding(12);
            this.tabPolicy.Size = new System.Drawing.Size(1020, 560);
            this.tabPolicy.TabIndex = 1;
            this.tabPolicy.Text = "Security policy";
            this.tabPolicy.UseVisualStyleBackColor = true;
            //
            // tlpPolicy
            //
            this.tlpPolicy.BackColor = System.Drawing.Color.White;
            this.tlpPolicy.ColumnCount = 2;
            this.tlpPolicy.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 200F));
            this.tlpPolicy.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpPolicy.Controls.Add(this.lblDefaultRole, 0, 0);
            this.tlpPolicy.Controls.Add(this.cboDefaultRole, 1, 0);
            this.tlpPolicy.Controls.Add(this.lblProduction, 0, 1);
            this.tlpPolicy.Controls.Add(this.chkAllowProductionExecution, 1, 1);
            this.tlpPolicy.Controls.Add(this.chkRequireBackup, 1, 2);
            this.tlpPolicy.Controls.Add(this.chkAllowRestoreOverProduction, 1, 3);
            this.tlpPolicy.Controls.Add(this.chkAllowProductionTesting, 1, 4);
            this.tlpPolicy.Controls.Add(this.lblRetention, 0, 5);
            this.tlpPolicy.Controls.Add(this.flpRetention, 1, 5);
            this.tlpPolicy.Controls.Add(this.flpPolicyActions, 0, 6);
            this.tlpPolicy.SetColumnSpan(this.flpPolicyActions, 2);
            this.tlpPolicy.Controls.Add(this.lblPolicyStatus, 0, 7);
            this.tlpPolicy.SetColumnSpan(this.lblPolicyStatus, 2);
            this.tlpPolicy.Controls.Add(this.lblPolicyNote, 0, 8);
            this.tlpPolicy.SetColumnSpan(this.lblPolicyNote, 2);
            this.tlpPolicy.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpPolicy.Margin = new System.Windows.Forms.Padding(0);
            this.tlpPolicy.Name = "tlpPolicy";
            this.tlpPolicy.RowCount = 9;
            this.tlpPolicy.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this.tlpPolicy.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpPolicy.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpPolicy.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpPolicy.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpPolicy.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 38F));
            this.tlpPolicy.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 48F));
            this.tlpPolicy.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 28F));
            this.tlpPolicy.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpPolicy.Size = new System.Drawing.Size(996, 536);
            this.tlpPolicy.TabIndex = 0;
            //
            // lblDefaultRole
            //
            this.lblDefaultRole.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblDefaultRole.AutoSize = true;
            this.lblDefaultRole.Name = "lblDefaultRole";
            this.lblDefaultRole.TabIndex = 0;
            this.lblDefaultRole.Text = "Role of users without an assignment";
            //
            // cboDefaultRole
            //
            this.cboDefaultRole.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.cboDefaultRole.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.cboDefaultRole.Name = "cboDefaultRole";
            this.cboDefaultRole.Size = new System.Drawing.Size(160, 23);
            this.cboDefaultRole.TabIndex = 1;
            this.cboDefaultRole.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboDefaultRole.SelectedIndexChanged += new System.EventHandler(this.Policy_Changed);
            //
            // lblProduction
            //
            this.lblProduction.AutoSize = true;
            this.lblProduction.Margin = new System.Windows.Forms.Padding(3, 7, 0, 0);
            this.lblProduction.Name = "lblProduction";
            this.lblProduction.TabIndex = 2;
            this.lblProduction.Text = "Production databases";
            //
            // chkAllowProductionExecution
            //
            this.chkAllowProductionExecution.AutoSize = true;
            this.chkAllowProductionExecution.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.chkAllowProductionExecution.Name = "chkAllowProductionExecution";
            this.chkAllowProductionExecution.TabIndex = 3;
            this.chkAllowProductionExecution.Text = "Allow script &execution and data imports on production databases (DBA and Administrator only)";
            this.chkAllowProductionExecution.UseVisualStyleBackColor = true;
            this.chkAllowProductionExecution.CheckedChanged += new System.EventHandler(this.Policy_Changed);
            //
            // chkRequireBackup
            //
            this.chkRequireBackup.AutoSize = true;
            this.chkRequireBackup.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.chkRequireBackup.Name = "chkRequireBackup";
            this.chkRequireBackup.TabIndex = 4;
            this.chkRequireBackup.Text = "Require a verified &backup before scripts run on a production database";
            this.chkRequireBackup.UseVisualStyleBackColor = true;
            this.chkRequireBackup.CheckedChanged += new System.EventHandler(this.Policy_Changed);
            //
            // chkAllowRestoreOverProduction
            //
            this.chkAllowRestoreOverProduction.AutoSize = true;
            this.chkAllowRestoreOverProduction.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.chkAllowRestoreOverProduction.Name = "chkAllowRestoreOverProduction";
            this.chkAllowRestoreOverProduction.TabIndex = 5;
            this.chkAllowRestoreOverProduction.Text = "Allow restores that &replace a production database (DBA and Administrator only)";
            this.chkAllowRestoreOverProduction.UseVisualStyleBackColor = true;
            this.chkAllowRestoreOverProduction.CheckedChanged += new System.EventHandler(this.Policy_Changed);
            //
            // chkAllowProductionTesting
            //
            this.chkAllowProductionTesting.AutoSize = true;
            this.chkAllowProductionTesting.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.chkAllowProductionTesting.Name = "chkAllowProductionTesting";
            this.chkAllowProductionTesting.TabIndex = 6;
            this.chkAllowProductionTesting.Text = "Allow &tests against production databases (always rolled back; never destructive tests)";
            this.chkAllowProductionTesting.UseVisualStyleBackColor = true;
            this.chkAllowProductionTesting.CheckedChanged += new System.EventHandler(this.Policy_Changed);
            //
            // lblRetention
            //
            this.lblRetention.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblRetention.AutoSize = true;
            this.lblRetention.Name = "lblRetention";
            this.lblRetention.TabIndex = 7;
            this.lblRetention.Text = "Keep audit entries for";
            //
            // flpRetention
            //
            this.flpRetention.Controls.Add(this.nudRetention);
            this.flpRetention.Controls.Add(this.lblRetentionDays);
            this.flpRetention.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpRetention.Margin = new System.Windows.Forms.Padding(0);
            this.flpRetention.Name = "flpRetention";
            this.flpRetention.Size = new System.Drawing.Size(400, 38);
            this.flpRetention.TabIndex = 8;
            this.flpRetention.WrapContents = false;
            //
            // nudRetention
            //
            this.nudRetention.Margin = new System.Windows.Forms.Padding(0, 6, 6, 0);
            this.nudRetention.Maximum = new decimal(new int[] { 3650, 0, 0, 0 });
            this.nudRetention.Minimum = new decimal(new int[] { 30, 0, 0, 0 });
            this.nudRetention.Name = "nudRetention";
            this.nudRetention.Size = new System.Drawing.Size(80, 23);
            this.nudRetention.TabIndex = 0;
            this.nudRetention.Value = new decimal(new int[] { 365, 0, 0, 0 });
            this.nudRetention.ValueChanged += new System.EventHandler(this.Policy_Changed);
            //
            // lblRetentionDays
            //
            this.lblRetentionDays.AutoSize = true;
            this.lblRetentionDays.Margin = new System.Windows.Forms.Padding(0, 9, 0, 0);
            this.lblRetentionDays.Name = "lblRetentionDays";
            this.lblRetentionDays.TabIndex = 1;
            this.lblRetentionDays.Text = "days (30 - 3650). Older entries can be purged by an Administrator.";
            //
            // flpPolicyActions
            //
            this.flpPolicyActions.Controls.Add(this.btnSavePolicy);
            this.flpPolicyActions.Controls.Add(this.btnUndoPolicy);
            this.flpPolicyActions.Controls.Add(this.btnPurgeAudit);
            this.flpPolicyActions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpPolicyActions.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            this.flpPolicyActions.Name = "flpPolicyActions";
            this.flpPolicyActions.Size = new System.Drawing.Size(996, 48);
            this.flpPolicyActions.TabIndex = 9;
            this.flpPolicyActions.WrapContents = false;
            //
            // btnSavePolicy
            //
            this.btnSavePolicy.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnSavePolicy.Name = "btnSavePolicy";
            this.btnSavePolicy.Size = new System.Drawing.Size(116, 34);
            this.btnSavePolicy.TabIndex = 0;
            this.btnSavePolicy.Text = "&Save Policy";
            this.btnSavePolicy.Click += new System.EventHandler(this.BtnSavePolicy_Click);
            //
            // btnUndoPolicy
            //
            this.btnUndoPolicy.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnUndoPolicy.Name = "btnUndoPolicy";
            this.btnUndoPolicy.Size = new System.Drawing.Size(112, 34);
            this.btnUndoPolicy.TabIndex = 1;
            this.btnUndoPolicy.Text = "&Undo Changes";
            this.btnUndoPolicy.Click += new System.EventHandler(this.BtnUndoPolicy_Click);
            //
            // btnPurgeAudit
            //
            this.btnPurgeAudit.Margin = new System.Windows.Forms.Padding(0);
            this.btnPurgeAudit.Name = "btnPurgeAudit";
            this.btnPurgeAudit.Size = new System.Drawing.Size(184, 34);
            this.btnPurgeAudit.TabIndex = 2;
            this.btnPurgeAudit.Text = "&Purge Old Audit Entries...";
            this.btnPurgeAudit.Click += new System.EventHandler(this.BtnPurgeAudit_Click);
            //
            // lblPolicyStatus
            //
            this.lblPolicyStatus.AutoEllipsis = true;
            this.lblPolicyStatus.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblPolicyStatus.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblPolicyStatus.Name = "lblPolicyStatus";
            this.lblPolicyStatus.Size = new System.Drawing.Size(400, 28);
            this.lblPolicyStatus.TabIndex = 10;
            this.lblPolicyStatus.UseMnemonic = false;
            this.lblPolicyStatus.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            //
            // lblPolicyNote
            //
            this.lblPolicyNote.AutoEllipsis = true;
            this.lblPolicyNote.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblPolicyNote.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblPolicyNote.Name = "lblPolicyNote";
            this.lblPolicyNote.Size = new System.Drawing.Size(400, 120);
            this.lblPolicyNote.TabIndex = 11;
            this.lblPolicyNote.UseMnemonic = false;
            this.lblPolicyNote.AutoEllipsis = false;
            //
            // tabRoles
            //
            this.tabRoles.Controls.Add(this.tlpRoles);
            this.tabRoles.Name = "tabRoles";
            this.tabRoles.Padding = new System.Windows.Forms.Padding(12);
            this.tabRoles.Size = new System.Drawing.Size(1020, 560);
            this.tabRoles.TabIndex = 2;
            this.tabRoles.Text = "Roles";
            this.tabRoles.UseVisualStyleBackColor = true;
            //
            // tlpRoles
            //
            this.tlpRoles.BackColor = System.Drawing.Color.White;
            this.tlpRoles.ColumnCount = 1;
            this.tlpRoles.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRoles.Controls.Add(this.dgvRoles, 0, 0);
            this.tlpRoles.Controls.Add(this.tlpRoleEditor, 0, 1);
            this.tlpRoles.Controls.Add(this.lblRolesNote, 0, 2);
            this.tlpRoles.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpRoles.Margin = new System.Windows.Forms.Padding(0);
            this.tlpRoles.Name = "tlpRoles";
            this.tlpRoles.RowCount = 3;
            this.tlpRoles.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRoles.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 122F));
            this.tlpRoles.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 52F));
            this.tlpRoles.Size = new System.Drawing.Size(996, 536);
            this.tlpRoles.TabIndex = 0;
            //
            // dgvRoles
            //
            this.dgvRoles.AllowUserToAddRows = false;
            this.dgvRoles.AllowUserToDeleteRows = false;
            this.dgvRoles.AllowUserToResizeRows = false;
            this.dgvRoles.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvRoles.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colPrincipal,
            this.colPrincipalType,
            this.colRole,
            this.colNotes,
            this.colGrantedBy,
            this.colGranted});
            this.dgvRoles.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvRoles.Margin = new System.Windows.Forms.Padding(0);
            this.dgvRoles.MultiSelect = false;
            this.dgvRoles.Name = "dgvRoles";
            this.dgvRoles.RowHeadersVisible = false;
            this.dgvRoles.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvRoles.Size = new System.Drawing.Size(996, 362);
            this.dgvRoles.TabIndex = 0;
            this.dgvRoles.ReadOnly = true;
            this.dgvRoles.SelectionChanged += new System.EventHandler(this.DgvRoles_SelectionChanged);
            //
            // colPrincipal
            //
            this.colPrincipal.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colPrincipal.FillWeight = 100F;
            this.colPrincipal.MinimumWidth = 60;
            this.colPrincipal.HeaderText = "Windows account or group";
            this.colPrincipal.Name = "colPrincipal";
            this.colPrincipal.ReadOnly = true;
            this.colPrincipal.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colPrincipalType
            //
            this.colPrincipalType.HeaderText = "Type";
            this.colPrincipalType.Name = "colPrincipalType";
            this.colPrincipalType.ReadOnly = true;
            this.colPrincipalType.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colPrincipalType.Width = 70;
            //
            // colRole
            //
            this.colRole.HeaderText = "Role";
            this.colRole.Name = "colRole";
            this.colRole.ReadOnly = true;
            this.colRole.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colRole.Width = 110;
            //
            // colNotes
            //
            this.colNotes.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colNotes.FillWeight = 70F;
            this.colNotes.MinimumWidth = 60;
            this.colNotes.HeaderText = "Notes";
            this.colNotes.Name = "colNotes";
            this.colNotes.ReadOnly = true;
            this.colNotes.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colGrantedBy
            //
            this.colGrantedBy.HeaderText = "Changed by";
            this.colGrantedBy.Name = "colGrantedBy";
            this.colGrantedBy.ReadOnly = true;
            this.colGrantedBy.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colGrantedBy.Width = 150;
            //
            // colGranted
            //
            this.colGranted.HeaderText = "Changed";
            this.colGranted.Name = "colGranted";
            this.colGranted.ReadOnly = true;
            this.colGranted.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colGranted.Width = 130;
            //
            // tlpRoleEditor
            //
            this.tlpRoleEditor.ColumnCount = 4;
            this.tlpRoleEditor.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 128F));
            this.tlpRoleEditor.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRoleEditor.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 108F));
            this.tlpRoleEditor.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 150F));
            this.tlpRoleEditor.Controls.Add(this.lblPrincipal, 0, 0);
            this.tlpRoleEditor.Controls.Add(this.txtPrincipal, 1, 0);
            this.tlpRoleEditor.Controls.Add(this.cboPrincipalType, 2, 0);
            this.tlpRoleEditor.Controls.Add(this.cboRole, 3, 0);
            this.tlpRoleEditor.Controls.Add(this.lblNotes, 0, 1);
            this.tlpRoleEditor.Controls.Add(this.txtNotes, 1, 1);
            this.tlpRoleEditor.SetColumnSpan(this.txtNotes, 3);
            this.tlpRoleEditor.Controls.Add(this.flpRoleActions, 0, 2);
            this.tlpRoleEditor.SetColumnSpan(this.flpRoleActions, 4);
            this.tlpRoleEditor.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpRoleEditor.Margin = new System.Windows.Forms.Padding(0, 10, 0, 0);
            this.tlpRoleEditor.Name = "tlpRoleEditor";
            this.tlpRoleEditor.RowCount = 3;
            this.tlpRoleEditor.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this.tlpRoleEditor.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this.tlpRoleEditor.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 46F));
            this.tlpRoleEditor.Size = new System.Drawing.Size(996, 122);
            this.tlpRoleEditor.TabIndex = 1;
            //
            // lblPrincipal
            //
            this.lblPrincipal.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblPrincipal.AutoSize = true;
            this.lblPrincipal.Name = "lblPrincipal";
            this.lblPrincipal.TabIndex = 0;
            this.lblPrincipal.Text = "Account or group";
            //
            // txtPrincipal
            //
            this.txtPrincipal.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.txtPrincipal.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.txtPrincipal.MaxLength = 256;
            this.txtPrincipal.Name = "txtPrincipal";
            this.txtPrincipal.Size = new System.Drawing.Size(500, 23);
            this.txtPrincipal.TabIndex = 1;
            this.txtPrincipal.TextChanged += new System.EventHandler(this.RoleEditor_Changed);
            //
            // cboPrincipalType
            //
            this.cboPrincipalType.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.cboPrincipalType.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.cboPrincipalType.Name = "cboPrincipalType";
            this.cboPrincipalType.Size = new System.Drawing.Size(100, 23);
            this.cboPrincipalType.TabIndex = 2;
            this.cboPrincipalType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboPrincipalType.SelectedIndexChanged += new System.EventHandler(this.RoleEditor_Changed);
            //
            // cboRole
            //
            this.cboRole.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.cboRole.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.cboRole.Name = "cboRole";
            this.cboRole.Size = new System.Drawing.Size(142, 23);
            this.cboRole.TabIndex = 3;
            this.cboRole.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboRole.SelectedIndexChanged += new System.EventHandler(this.RoleEditor_Changed);
            this.cboRole.Margin = new System.Windows.Forms.Padding(0);
            //
            // lblNotes
            //
            this.lblNotes.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblNotes.AutoSize = true;
            this.lblNotes.Name = "lblNotes";
            this.lblNotes.TabIndex = 4;
            this.lblNotes.Text = "Notes";
            //
            // txtNotes
            //
            this.txtNotes.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.txtNotes.MaxLength = 300;
            this.txtNotes.Name = "txtNotes";
            this.txtNotes.Size = new System.Drawing.Size(860, 23);
            this.txtNotes.TabIndex = 5;
            //
            // flpRoleActions
            //
            this.flpRoleActions.Controls.Add(this.btnNewRole);
            this.flpRoleActions.Controls.Add(this.btnSaveRole);
            this.flpRoleActions.Controls.Add(this.btnRemoveRole);
            this.flpRoleActions.Controls.Add(this.lblRoleStatus);
            this.flpRoleActions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpRoleActions.Margin = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.flpRoleActions.Name = "flpRoleActions";
            this.flpRoleActions.Size = new System.Drawing.Size(996, 46);
            this.flpRoleActions.TabIndex = 6;
            this.flpRoleActions.WrapContents = false;
            //
            // btnNewRole
            //
            this.btnNewRole.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnNewRole.Name = "btnNewRole";
            this.btnNewRole.Size = new System.Drawing.Size(80, 34);
            this.btnNewRole.TabIndex = 0;
            this.btnNewRole.Text = "&New";
            this.btnNewRole.Click += new System.EventHandler(this.BtnNewRole_Click);
            //
            // btnSaveRole
            //
            this.btnSaveRole.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnSaveRole.Name = "btnSaveRole";
            this.btnSaveRole.Size = new System.Drawing.Size(112, 34);
            this.btnSaveRole.TabIndex = 1;
            this.btnSaveRole.Text = "&Assign Role";
            this.btnSaveRole.Click += new System.EventHandler(this.BtnSaveRole_Click);
            //
            // btnRemoveRole
            //
            this.btnRemoveRole.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnRemoveRole.Name = "btnRemoveRole";
            this.btnRemoveRole.Size = new System.Drawing.Size(90, 34);
            this.btnRemoveRole.TabIndex = 2;
            this.btnRemoveRole.Text = "Re&move";
            this.btnRemoveRole.Click += new System.EventHandler(this.BtnRemoveRole_Click);
            //
            // lblRoleStatus
            //
            this.lblRoleStatus.AutoSize = true;
            this.lblRoleStatus.Margin = new System.Windows.Forms.Padding(6, 9, 0, 0);
            this.lblRoleStatus.Name = "lblRoleStatus";
            this.lblRoleStatus.TabIndex = 3;
            this.lblRoleStatus.UseMnemonic = false;
            //
            // lblRolesNote
            //
            this.lblRolesNote.AutoEllipsis = true;
            this.lblRolesNote.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblRolesNote.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblRolesNote.Name = "lblRolesNote";
            this.lblRolesNote.Size = new System.Drawing.Size(400, 52);
            this.lblRolesNote.TabIndex = 2;
            this.lblRolesNote.UseMnemonic = false;
            this.lblRolesNote.AutoEllipsis = false;
            //
            // tabAudit
            //
            this.tabAudit.Controls.Add(this.tlpAudit);
            this.tabAudit.Name = "tabAudit";
            this.tabAudit.Padding = new System.Windows.Forms.Padding(12);
            this.tabAudit.Size = new System.Drawing.Size(1020, 560);
            this.tabAudit.TabIndex = 3;
            this.tabAudit.Text = "Audit log";
            this.tabAudit.UseVisualStyleBackColor = true;
            //
            // tlpAudit
            //
            this.tlpAudit.BackColor = System.Drawing.Color.White;
            this.tlpAudit.ColumnCount = 1;
            this.tlpAudit.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpAudit.Controls.Add(this.flpAuditFilters, 0, 0);
            this.tlpAudit.Controls.Add(this.dgvAudit, 0, 1);
            this.tlpAudit.Controls.Add(this.txtAuditDetail, 0, 2);
            this.tlpAudit.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpAudit.Margin = new System.Windows.Forms.Padding(0);
            this.tlpAudit.Name = "tlpAudit";
            this.tlpAudit.RowCount = 3;
            this.tlpAudit.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 40F));
            this.tlpAudit.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 72F));
            this.tlpAudit.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 28F));
            this.tlpAudit.Size = new System.Drawing.Size(996, 536);
            this.tlpAudit.TabIndex = 0;
            //
            // flpAuditFilters
            //
            this.flpAuditFilters.Controls.Add(this.lblAuditCategory);
            this.flpAuditFilters.Controls.Add(this.cboAuditCategory);
            this.flpAuditFilters.Controls.Add(this.lblAuditOutcome);
            this.flpAuditFilters.Controls.Add(this.cboAuditOutcome);
            this.flpAuditFilters.Controls.Add(this.lblAuditDays);
            this.flpAuditFilters.Controls.Add(this.cboAuditPeriod);
            this.flpAuditFilters.Controls.Add(this.lblAuditText);
            this.flpAuditFilters.Controls.Add(this.txtAuditText);
            this.flpAuditFilters.Controls.Add(this.btnAuditSearch);
            this.flpAuditFilters.Controls.Add(this.lblAuditCount);
            this.flpAuditFilters.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpAuditFilters.Margin = new System.Windows.Forms.Padding(0);
            this.flpAuditFilters.Name = "flpAuditFilters";
            this.flpAuditFilters.Size = new System.Drawing.Size(996, 40);
            this.flpAuditFilters.TabIndex = 0;
            this.flpAuditFilters.WrapContents = false;
            //
            // lblAuditCategory
            //
            this.lblAuditCategory.AutoSize = true;
            this.lblAuditCategory.Margin = new System.Windows.Forms.Padding(0, 7, 4, 0);
            this.lblAuditCategory.Name = "lblAuditCategory";
            this.lblAuditCategory.TabIndex = 0;
            this.lblAuditCategory.Text = "Category";
            //
            // cboAuditCategory
            //
            this.cboAuditCategory.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.cboAuditCategory.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.cboAuditCategory.Name = "cboAuditCategory";
            this.cboAuditCategory.Size = new System.Drawing.Size(110, 23);
            this.cboAuditCategory.TabIndex = 1;
            this.cboAuditCategory.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboAuditCategory.Margin = new System.Windows.Forms.Padding(0, 3, 12, 0);
            //
            // lblAuditOutcome
            //
            this.lblAuditOutcome.AutoSize = true;
            this.lblAuditOutcome.Margin = new System.Windows.Forms.Padding(0, 7, 4, 0);
            this.lblAuditOutcome.Name = "lblAuditOutcome";
            this.lblAuditOutcome.TabIndex = 2;
            this.lblAuditOutcome.Text = "Outcome";
            //
            // cboAuditOutcome
            //
            this.cboAuditOutcome.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.cboAuditOutcome.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.cboAuditOutcome.Name = "cboAuditOutcome";
            this.cboAuditOutcome.Size = new System.Drawing.Size(86, 23);
            this.cboAuditOutcome.TabIndex = 3;
            this.cboAuditOutcome.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboAuditOutcome.Margin = new System.Windows.Forms.Padding(0, 3, 12, 0);
            //
            // lblAuditDays
            //
            this.lblAuditDays.AutoSize = true;
            this.lblAuditDays.Margin = new System.Windows.Forms.Padding(0, 7, 4, 0);
            this.lblAuditDays.Name = "lblAuditDays";
            this.lblAuditDays.TabIndex = 4;
            this.lblAuditDays.Text = "Period";
            //
            // cboAuditPeriod
            //
            this.cboAuditPeriod.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.cboAuditPeriod.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.cboAuditPeriod.Name = "cboAuditPeriod";
            this.cboAuditPeriod.Size = new System.Drawing.Size(110, 23);
            this.cboAuditPeriod.TabIndex = 5;
            this.cboAuditPeriod.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboAuditPeriod.Margin = new System.Windows.Forms.Padding(0, 3, 12, 0);
            //
            // lblAuditText
            //
            this.lblAuditText.AutoSize = true;
            this.lblAuditText.Margin = new System.Windows.Forms.Padding(0, 7, 4, 0);
            this.lblAuditText.Name = "lblAuditText";
            this.lblAuditText.TabIndex = 6;
            this.lblAuditText.Text = "Text";
            //
            // txtAuditText
            //
            this.txtAuditText.Margin = new System.Windows.Forms.Padding(0, 3, 8, 0);
            this.txtAuditText.MaxLength = 200;
            this.txtAuditText.Name = "txtAuditText";
            this.txtAuditText.Size = new System.Drawing.Size(170, 23);
            this.txtAuditText.TabIndex = 7;
            this.txtAuditText.KeyDown += new System.Windows.Forms.KeyEventHandler(this.TxtAuditText_KeyDown);
            //
            // btnAuditSearch
            //
            this.btnAuditSearch.Margin = new System.Windows.Forms.Padding(0, 0, 10, 0);
            this.btnAuditSearch.Name = "btnAuditSearch";
            this.btnAuditSearch.Size = new System.Drawing.Size(86, 30);
            this.btnAuditSearch.TabIndex = 8;
            this.btnAuditSearch.Text = "&Search";
            this.btnAuditSearch.Click += new System.EventHandler(this.BtnAuditSearch_Click);
            //
            // lblAuditCount
            //
            this.lblAuditCount.AutoSize = true;
            this.lblAuditCount.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            this.lblAuditCount.Name = "lblAuditCount";
            this.lblAuditCount.TabIndex = 9;
            this.lblAuditCount.Text = "";
            //
            // dgvAudit
            //
            this.dgvAudit.AllowUserToAddRows = false;
            this.dgvAudit.AllowUserToDeleteRows = false;
            this.dgvAudit.AllowUserToResizeRows = false;
            this.dgvAudit.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvAudit.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colAuditTime,
            this.colAuditUser,
            this.colAuditMachine,
            this.colAuditCategory,
            this.colAuditAction,
            this.colAuditOutcome,
            this.colAuditDetails});
            this.dgvAudit.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvAudit.Margin = new System.Windows.Forms.Padding(0);
            this.dgvAudit.MultiSelect = false;
            this.dgvAudit.Name = "dgvAudit";
            this.dgvAudit.RowHeadersVisible = false;
            this.dgvAudit.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvAudit.Size = new System.Drawing.Size(996, 360);
            this.dgvAudit.TabIndex = 1;
            this.dgvAudit.ReadOnly = true;
            this.dgvAudit.SelectionChanged += new System.EventHandler(this.DgvAudit_SelectionChanged);
            this.dgvAudit.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.DgvAudit_CellFormatting);
            //
            // colAuditTime
            //
            this.colAuditTime.HeaderText = "Time";
            this.colAuditTime.Name = "colAuditTime";
            this.colAuditTime.ReadOnly = true;
            this.colAuditTime.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colAuditTime.Width = 136;
            //
            // colAuditUser
            //
            this.colAuditUser.HeaderText = "User";
            this.colAuditUser.Name = "colAuditUser";
            this.colAuditUser.ReadOnly = true;
            this.colAuditUser.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colAuditUser.Width = 150;
            //
            // colAuditMachine
            //
            this.colAuditMachine.HeaderText = "Machine";
            this.colAuditMachine.Name = "colAuditMachine";
            this.colAuditMachine.ReadOnly = true;
            this.colAuditMachine.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colAuditMachine.Width = 96;
            //
            // colAuditCategory
            //
            this.colAuditCategory.HeaderText = "Category";
            this.colAuditCategory.Name = "colAuditCategory";
            this.colAuditCategory.ReadOnly = true;
            this.colAuditCategory.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colAuditCategory.Width = 84;
            //
            // colAuditAction
            //
            this.colAuditAction.HeaderText = "Action";
            this.colAuditAction.Name = "colAuditAction";
            this.colAuditAction.ReadOnly = true;
            this.colAuditAction.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colAuditAction.Width = 150;
            //
            // colAuditOutcome
            //
            this.colAuditOutcome.HeaderText = "Outcome";
            this.colAuditOutcome.Name = "colAuditOutcome";
            this.colAuditOutcome.ReadOnly = true;
            this.colAuditOutcome.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colAuditOutcome.Width = 70;
            //
            // colAuditDetails
            //
            this.colAuditDetails.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colAuditDetails.FillWeight = 100F;
            this.colAuditDetails.MinimumWidth = 60;
            this.colAuditDetails.HeaderText = "Details";
            this.colAuditDetails.Name = "colAuditDetails";
            this.colAuditDetails.ReadOnly = true;
            this.colAuditDetails.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // txtAuditDetail
            //
            this.txtAuditDetail.BackColor = System.Drawing.Color.White;
            this.txtAuditDetail.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtAuditDetail.Font = new System.Drawing.Font("Consolas", 8.25F);
            this.txtAuditDetail.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            this.txtAuditDetail.Multiline = true;
            this.txtAuditDetail.Name = "txtAuditDetail";
            this.txtAuditDetail.ReadOnly = true;
            this.txtAuditDetail.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtAuditDetail.Size = new System.Drawing.Size(996, 136);
            this.txtAuditDetail.TabIndex = 2;
            //
            // tabChecks
            //
            this.tabChecks.Controls.Add(this.tlpChecks);
            this.tabChecks.Name = "tabChecks";
            this.tabChecks.Padding = new System.Windows.Forms.Padding(12);
            this.tabChecks.Size = new System.Drawing.Size(1020, 560);
            this.tabChecks.TabIndex = 4;
            this.tabChecks.Text = "Security check";
            this.tabChecks.UseVisualStyleBackColor = true;
            //
            // tlpChecks
            //
            this.tlpChecks.BackColor = System.Drawing.Color.White;
            this.tlpChecks.ColumnCount = 1;
            this.tlpChecks.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpChecks.Controls.Add(this.flpChecks, 0, 0);
            this.tlpChecks.Controls.Add(this.dgvChecks, 0, 1);
            this.tlpChecks.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpChecks.Margin = new System.Windows.Forms.Padding(0);
            this.tlpChecks.Name = "tlpChecks";
            this.tlpChecks.RowCount = 2;
            this.tlpChecks.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 44F));
            this.tlpChecks.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpChecks.Size = new System.Drawing.Size(996, 536);
            this.tlpChecks.TabIndex = 0;
            //
            // flpChecks
            //
            this.flpChecks.Controls.Add(this.btnRunChecks);
            this.flpChecks.Controls.Add(this.lblChecksSummary);
            this.flpChecks.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpChecks.Margin = new System.Windows.Forms.Padding(0);
            this.flpChecks.Name = "flpChecks";
            this.flpChecks.Size = new System.Drawing.Size(996, 44);
            this.flpChecks.TabIndex = 0;
            this.flpChecks.WrapContents = false;
            //
            // btnRunChecks
            //
            this.btnRunChecks.Margin = new System.Windows.Forms.Padding(0, 0, 10, 0);
            this.btnRunChecks.Name = "btnRunChecks";
            this.btnRunChecks.Size = new System.Drawing.Size(110, 34);
            this.btnRunChecks.TabIndex = 0;
            this.btnRunChecks.Text = "Run &Checks";
            this.btnRunChecks.Click += new System.EventHandler(this.BtnRunChecks_Click);
            //
            // lblChecksSummary
            //
            this.lblChecksSummary.AutoSize = true;
            this.lblChecksSummary.Margin = new System.Windows.Forms.Padding(0, 9, 0, 0);
            this.lblChecksSummary.Name = "lblChecksSummary";
            this.lblChecksSummary.TabIndex = 1;
            this.lblChecksSummary.UseMnemonic = false;
            //
            // dgvChecks
            //
            this.dgvChecks.AllowUserToAddRows = false;
            this.dgvChecks.AllowUserToDeleteRows = false;
            this.dgvChecks.AllowUserToResizeRows = false;
            this.dgvChecks.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvChecks.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colCheckStatus,
            this.colCheckTitle,
            this.colCheckDetail});
            this.dgvChecks.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvChecks.Margin = new System.Windows.Forms.Padding(0);
            this.dgvChecks.MultiSelect = false;
            this.dgvChecks.Name = "dgvChecks";
            this.dgvChecks.RowHeadersVisible = false;
            this.dgvChecks.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvChecks.Size = new System.Drawing.Size(996, 492);
            this.dgvChecks.TabIndex = 1;
            this.dgvChecks.ReadOnly = true;
            this.dgvChecks.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.DgvChecks_CellFormatting);
            //
            // colCheckStatus
            //
            this.colCheckStatus.HeaderText = "Result";
            this.colCheckStatus.Name = "colCheckStatus";
            this.colCheckStatus.ReadOnly = true;
            this.colCheckStatus.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colCheckStatus.Width = 90;
            //
            // colCheckTitle
            //
            this.colCheckTitle.HeaderText = "Check";
            this.colCheckTitle.Name = "colCheckTitle";
            this.colCheckTitle.ReadOnly = true;
            this.colCheckTitle.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colCheckTitle.Width = 220;
            //
            // colCheckDetail
            //
            this.colCheckDetail.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colCheckDetail.FillWeight = 100F;
            this.colCheckDetail.MinimumWidth = 60;
            this.colCheckDetail.HeaderText = "Details";
            this.colCheckDetail.Name = "colCheckDetail";
            this.colCheckDetail.ReadOnly = true;
            this.colCheckDetail.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // tabConfig
            //
            this.tabConfig.Controls.Add(this.tlpConfig);
            this.tabConfig.Name = "tabConfig";
            this.tabConfig.Padding = new System.Windows.Forms.Padding(12);
            this.tabConfig.Size = new System.Drawing.Size(1020, 560);
            this.tabConfig.TabIndex = 5;
            this.tabConfig.Text = "Configuration";
            this.tabConfig.UseVisualStyleBackColor = true;
            //
            // tlpConfig
            //
            this.tlpConfig.BackColor = System.Drawing.Color.White;
            this.tlpConfig.ColumnCount = 1;
            this.tlpConfig.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpConfig.Controls.Add(this.dgvConfig, 0, 0);
            this.tlpConfig.Controls.Add(this.flpConfigActions, 0, 1);
            this.tlpConfig.Controls.Add(this.lblConfigNote, 0, 2);
            this.tlpConfig.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpConfig.Margin = new System.Windows.Forms.Padding(0);
            this.tlpConfig.Name = "tlpConfig";
            this.tlpConfig.RowCount = 3;
            this.tlpConfig.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpConfig.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 46F));
            this.tlpConfig.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 48F));
            this.tlpConfig.Size = new System.Drawing.Size(996, 536);
            this.tlpConfig.TabIndex = 0;
            //
            // dgvConfig
            //
            this.dgvConfig.AllowUserToAddRows = false;
            this.dgvConfig.AllowUserToDeleteRows = false;
            this.dgvConfig.AllowUserToResizeRows = false;
            this.dgvConfig.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvConfig.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colConfigName,
            this.colConfigValue});
            this.dgvConfig.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvConfig.Margin = new System.Windows.Forms.Padding(0);
            this.dgvConfig.MultiSelect = false;
            this.dgvConfig.Name = "dgvConfig";
            this.dgvConfig.RowHeadersVisible = false;
            this.dgvConfig.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvConfig.Size = new System.Drawing.Size(996, 442);
            this.dgvConfig.TabIndex = 0;
            this.dgvConfig.ReadOnly = true;
            //
            // colConfigName
            //
            this.colConfigName.HeaderText = "Setting";
            this.colConfigName.Name = "colConfigName";
            this.colConfigName.ReadOnly = true;
            this.colConfigName.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colConfigName.Width = 200;
            //
            // colConfigValue
            //
            this.colConfigValue.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colConfigValue.FillWeight = 100F;
            this.colConfigValue.MinimumWidth = 60;
            this.colConfigValue.HeaderText = "Value";
            this.colConfigValue.Name = "colConfigValue";
            this.colConfigValue.ReadOnly = true;
            this.colConfigValue.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // flpConfigActions
            //
            this.flpConfigActions.Controls.Add(this.btnOpenDataFolder);
            this.flpConfigActions.Controls.Add(this.btnOpenLogsFolder);
            this.flpConfigActions.Controls.Add(this.btnOpenConfigFolder);
            this.flpConfigActions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpConfigActions.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            this.flpConfigActions.Name = "flpConfigActions";
            this.flpConfigActions.Size = new System.Drawing.Size(996, 46);
            this.flpConfigActions.TabIndex = 1;
            this.flpConfigActions.WrapContents = false;
            //
            // btnOpenDataFolder
            //
            this.btnOpenDataFolder.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnOpenDataFolder.Name = "btnOpenDataFolder";
            this.btnOpenDataFolder.Size = new System.Drawing.Size(130, 34);
            this.btnOpenDataFolder.TabIndex = 0;
            this.btnOpenDataFolder.Text = "Open &Data Folder";
            this.btnOpenDataFolder.Click += new System.EventHandler(this.BtnOpenDataFolder_Click);
            //
            // btnOpenLogsFolder
            //
            this.btnOpenLogsFolder.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnOpenLogsFolder.Name = "btnOpenLogsFolder";
            this.btnOpenLogsFolder.Size = new System.Drawing.Size(130, 34);
            this.btnOpenLogsFolder.TabIndex = 1;
            this.btnOpenLogsFolder.Text = "Open &Logs Folder";
            this.btnOpenLogsFolder.Click += new System.EventHandler(this.BtnOpenLogsFolder_Click);
            //
            // btnOpenConfigFolder
            //
            this.btnOpenConfigFolder.Margin = new System.Windows.Forms.Padding(0);
            this.btnOpenConfigFolder.Name = "btnOpenConfigFolder";
            this.btnOpenConfigFolder.Size = new System.Drawing.Size(184, 34);
            this.btnOpenConfigFolder.TabIndex = 2;
            this.btnOpenConfigFolder.Text = "Open &Configuration Folder";
            this.btnOpenConfigFolder.Click += new System.EventHandler(this.BtnOpenConfigFolder_Click);
            //
            // lblConfigNote
            //
            this.lblConfigNote.AutoEllipsis = true;
            this.lblConfigNote.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblConfigNote.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblConfigNote.Name = "lblConfigNote";
            this.lblConfigNote.Size = new System.Drawing.Size(400, 48);
            this.lblConfigNote.TabIndex = 2;
            this.lblConfigNote.UseMnemonic = false;
            this.lblConfigNote.AutoEllipsis = false;
            //
            // SettingsForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.ClientSize = new System.Drawing.Size(1108, 760);
            this.Controls.Add(this.tlpRoot);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "SettingsForm";
            this.Text = "Settings";
            ((System.ComponentModel.ISupportInitialize)(this.nudRetention)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPermissions)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvRoles)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvAudit)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvChecks)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvConfig)).EndInit();
            this.flpConfigActions.ResumeLayout(false);
            this.flpConfigActions.PerformLayout();
            this.tlpConfig.ResumeLayout(false);
            this.tlpConfig.PerformLayout();
            this.tabConfig.ResumeLayout(false);
            this.tabConfig.PerformLayout();
            this.flpChecks.ResumeLayout(false);
            this.flpChecks.PerformLayout();
            this.tlpChecks.ResumeLayout(false);
            this.tlpChecks.PerformLayout();
            this.tabChecks.ResumeLayout(false);
            this.tabChecks.PerformLayout();
            this.flpAuditFilters.ResumeLayout(false);
            this.flpAuditFilters.PerformLayout();
            this.tlpAudit.ResumeLayout(false);
            this.tlpAudit.PerformLayout();
            this.tabAudit.ResumeLayout(false);
            this.tabAudit.PerformLayout();
            this.flpRoleActions.ResumeLayout(false);
            this.flpRoleActions.PerformLayout();
            this.tlpRoleEditor.ResumeLayout(false);
            this.tlpRoleEditor.PerformLayout();
            this.tlpRoles.ResumeLayout(false);
            this.tlpRoles.PerformLayout();
            this.tabRoles.ResumeLayout(false);
            this.tabRoles.PerformLayout();
            this.flpPolicyActions.ResumeLayout(false);
            this.flpPolicyActions.PerformLayout();
            this.flpRetention.ResumeLayout(false);
            this.flpRetention.PerformLayout();
            this.tlpPolicy.ResumeLayout(false);
            this.tlpPolicy.PerformLayout();
            this.tabPolicy.ResumeLayout(false);
            this.tabPolicy.PerformLayout();
            this.tlpAccess.ResumeLayout(false);
            this.tlpAccess.PerformLayout();
            this.tabAccess.ResumeLayout(false);
            this.tabAccess.PerformLayout();
            this.tabSettings.ResumeLayout(false);
            this.tabSettings.PerformLayout();
            this.cardMain.ResumeLayout(false);
            this.cardMain.PerformLayout();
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
        private DatabaseBackupRestoreTool.UI.Controls.StatusBadge badgeRole;
        private System.Windows.Forms.Panel pnlBannerText;
        private System.Windows.Forms.Label lblBannerDetail;
        private System.Windows.Forms.Label lblBannerTitle;
        private System.Windows.Forms.FlowLayoutPanel flpBannerActions;
        private System.Windows.Forms.Button btnRefresh;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardMain;
        private System.Windows.Forms.TabControl tabSettings;
        private System.Windows.Forms.TabPage tabAccess;
        private System.Windows.Forms.TableLayoutPanel tlpAccess;
        private System.Windows.Forms.Label lblAccessSummary;
        private System.Windows.Forms.DataGridView dgvPermissions;
        private System.Windows.Forms.DataGridViewTextBoxColumn colPermission;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMinimumRole;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAllowed;
        private System.Windows.Forms.TabPage tabPolicy;
        private System.Windows.Forms.TableLayoutPanel tlpPolicy;
        private System.Windows.Forms.Label lblDefaultRole;
        private System.Windows.Forms.ComboBox cboDefaultRole;
        private System.Windows.Forms.Label lblProduction;
        private System.Windows.Forms.CheckBox chkAllowProductionExecution;
        private System.Windows.Forms.CheckBox chkRequireBackup;
        private System.Windows.Forms.CheckBox chkAllowRestoreOverProduction;
        private System.Windows.Forms.CheckBox chkAllowProductionTesting;
        private System.Windows.Forms.Label lblRetention;
        private System.Windows.Forms.FlowLayoutPanel flpRetention;
        private System.Windows.Forms.NumericUpDown nudRetention;
        private System.Windows.Forms.Label lblRetentionDays;
        private System.Windows.Forms.FlowLayoutPanel flpPolicyActions;
        private System.Windows.Forms.Button btnSavePolicy;
        private System.Windows.Forms.Button btnUndoPolicy;
        private System.Windows.Forms.Button btnPurgeAudit;
        private System.Windows.Forms.Label lblPolicyStatus;
        private System.Windows.Forms.Label lblPolicyNote;
        private System.Windows.Forms.TabPage tabRoles;
        private System.Windows.Forms.TableLayoutPanel tlpRoles;
        private System.Windows.Forms.DataGridView dgvRoles;
        private System.Windows.Forms.DataGridViewTextBoxColumn colPrincipal;
        private System.Windows.Forms.DataGridViewTextBoxColumn colPrincipalType;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRole;
        private System.Windows.Forms.DataGridViewTextBoxColumn colNotes;
        private System.Windows.Forms.DataGridViewTextBoxColumn colGrantedBy;
        private System.Windows.Forms.DataGridViewTextBoxColumn colGranted;
        private System.Windows.Forms.TableLayoutPanel tlpRoleEditor;
        private System.Windows.Forms.Label lblPrincipal;
        private System.Windows.Forms.TextBox txtPrincipal;
        private System.Windows.Forms.ComboBox cboPrincipalType;
        private System.Windows.Forms.ComboBox cboRole;
        private System.Windows.Forms.Label lblNotes;
        private System.Windows.Forms.TextBox txtNotes;
        private System.Windows.Forms.FlowLayoutPanel flpRoleActions;
        private System.Windows.Forms.Button btnNewRole;
        private System.Windows.Forms.Button btnSaveRole;
        private System.Windows.Forms.Button btnRemoveRole;
        private System.Windows.Forms.Label lblRoleStatus;
        private System.Windows.Forms.Label lblRolesNote;
        private System.Windows.Forms.TabPage tabAudit;
        private System.Windows.Forms.TableLayoutPanel tlpAudit;
        private System.Windows.Forms.FlowLayoutPanel flpAuditFilters;
        private System.Windows.Forms.Label lblAuditCategory;
        private System.Windows.Forms.ComboBox cboAuditCategory;
        private System.Windows.Forms.Label lblAuditOutcome;
        private System.Windows.Forms.ComboBox cboAuditOutcome;
        private System.Windows.Forms.Label lblAuditText;
        private System.Windows.Forms.TextBox txtAuditText;
        private System.Windows.Forms.Label lblAuditDays;
        private System.Windows.Forms.ComboBox cboAuditPeriod;
        private System.Windows.Forms.Button btnAuditSearch;
        private System.Windows.Forms.Label lblAuditCount;
        private System.Windows.Forms.DataGridView dgvAudit;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAuditTime;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAuditUser;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAuditMachine;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAuditCategory;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAuditAction;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAuditOutcome;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAuditDetails;
        private System.Windows.Forms.TextBox txtAuditDetail;
        private System.Windows.Forms.TabPage tabChecks;
        private System.Windows.Forms.TableLayoutPanel tlpChecks;
        private System.Windows.Forms.FlowLayoutPanel flpChecks;
        private System.Windows.Forms.Button btnRunChecks;
        private System.Windows.Forms.Label lblChecksSummary;
        private System.Windows.Forms.DataGridView dgvChecks;
        private System.Windows.Forms.DataGridViewTextBoxColumn colCheckStatus;
        private System.Windows.Forms.DataGridViewTextBoxColumn colCheckTitle;
        private System.Windows.Forms.DataGridViewTextBoxColumn colCheckDetail;
        private System.Windows.Forms.TabPage tabConfig;
        private System.Windows.Forms.TableLayoutPanel tlpConfig;
        private System.Windows.Forms.DataGridView dgvConfig;
        private System.Windows.Forms.DataGridViewTextBoxColumn colConfigName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colConfigValue;
        private System.Windows.Forms.FlowLayoutPanel flpConfigActions;
        private System.Windows.Forms.Button btnOpenDataFolder;
        private System.Windows.Forms.Button btnOpenLogsFolder;
        private System.Windows.Forms.Button btnOpenConfigFolder;
        private System.Windows.Forms.Label lblConfigNote;
        private System.Windows.Forms.ToolTip toolTip;
    }
}
