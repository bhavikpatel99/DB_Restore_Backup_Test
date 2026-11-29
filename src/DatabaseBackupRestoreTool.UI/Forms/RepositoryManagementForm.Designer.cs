namespace DatabaseBackupRestoreTool.UI.Forms
{
    partial class RepositoryManagementForm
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
            System.Windows.Forms.DataGridViewCellStyle sizeCellStyle = new System.Windows.Forms.DataGridViewCellStyle();
            this.tlpRoot = new System.Windows.Forms.TableLayoutPanel();
            this.cardBanner = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpBanner = new System.Windows.Forms.TableLayoutPanel();
            this.badgeActive = new DatabaseBackupRestoreTool.UI.Controls.StatusBadge();
            this.lblActiveText = new System.Windows.Forms.Label();
            this.flpBannerActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnRefreshActive = new System.Windows.Forms.Button();
            this.btnClearSelection = new System.Windows.Forms.Button();
            this.cardProfiles = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.lstProfiles = new System.Windows.Forms.ListBox();
            this.lblProfilesMessage = new System.Windows.Forms.Label();
            this.flpProfileActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnNewProfile = new System.Windows.Forms.Button();
            this.btnUseProfile = new System.Windows.Forms.Button();
            this.btnDeleteProfile = new System.Windows.Forms.Button();
            this.lblProfilesTitle = new System.Windows.Forms.Label();
            this.cardConfig = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpFields = new System.Windows.Forms.TableLayoutPanel();
            this.lblValidation = new System.Windows.Forms.Label();
            this.flpConfigActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnTestConnection = new System.Windows.Forms.Button();
            this.btnUseRepository = new System.Windows.Forms.Button();
            this.btnCancel = new System.Windows.Forms.Button();
            this.pbBusy = new System.Windows.Forms.ProgressBar();
            this.pnlConfigHeader = new System.Windows.Forms.Panel();
            this.lblConfigTitle = new System.Windows.Forms.Label();
            this.badgeVisibility = new DatabaseBackupRestoreTool.UI.Controls.StatusBadge();
            this.lblProfileName = new System.Windows.Forms.Label();
            this.txtProfileName = new System.Windows.Forms.TextBox();
            this.lblProvider = new System.Windows.Forms.Label();
            this.cboProvider = new System.Windows.Forms.ComboBox();
            this.lblApiUrl = new System.Windows.Forms.Label();
            this.txtApiUrl = new System.Windows.Forms.TextBox();
            this.lblRepositoryUrl = new System.Windows.Forms.Label();
            this.txtRepositoryUrl = new System.Windows.Forms.TextBox();
            this.lblOwner = new System.Windows.Forms.Label();
            this.txtOwner = new System.Windows.Forms.TextBox();
            this.lblRepository = new System.Windows.Forms.Label();
            this.pnlRepository = new System.Windows.Forms.Panel();
            this.lblToken = new System.Windows.Forms.Label();
            this.txtToken = new System.Windows.Forms.TextBox();
            this.chkRememberToken = new System.Windows.Forms.CheckBox();
            this.lblBranch = new System.Windows.Forms.Label();
            this.pnlBranch = new System.Windows.Forms.Panel();
            this.lblScriptFolder = new System.Windows.Forms.Label();
            this.txtScriptFolder = new System.Windows.Forms.TextBox();
            this.cboRepository = new System.Windows.Forms.ComboBox();
            this.btnListRepositories = new System.Windows.Forms.Button();
            this.cboBranch = new System.Windows.Forms.ComboBox();
            this.btnLoadBranches = new System.Windows.Forms.Button();
            this.cardContents = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpBrowser = new System.Windows.Forms.TableLayoutPanel();
            this.tvFolders = new System.Windows.Forms.TreeView();
            this.dgvFiles = new System.Windows.Forms.DataGridView();
            this.colFilePath = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colFileSize = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.lblFilesSummary = new System.Windows.Forms.Label();
            this.lblHint = new System.Windows.Forms.Label();
            this.tlpResult = new System.Windows.Forms.TableLayoutPanel();
            this.pnlContentsHeader = new System.Windows.Forms.Panel();
            this.lblContentsTitle = new System.Windows.Forms.Label();
            this.badgeStatus = new DatabaseBackupRestoreTool.UI.Controls.StatusBadge();
            this.errorProvider = new System.Windows.Forms.ErrorProvider(this.components);
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.tlpRoot.SuspendLayout();
            this.cardBanner.SuspendLayout();
            this.tlpBanner.SuspendLayout();
            this.flpBannerActions.SuspendLayout();
            this.cardProfiles.SuspendLayout();
            this.flpProfileActions.SuspendLayout();
            this.cardConfig.SuspendLayout();
            this.tlpFields.SuspendLayout();
            this.pnlRepository.SuspendLayout();
            this.pnlBranch.SuspendLayout();
            this.flpConfigActions.SuspendLayout();
            this.pnlConfigHeader.SuspendLayout();
            this.cardContents.SuspendLayout();
            this.tlpBrowser.SuspendLayout();
            this.pnlContentsHeader.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvFiles)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.errorProvider)).BeginInit();
            this.SuspendLayout();
            //
            // tlpRoot
            //
            this.tlpRoot.ColumnCount = 3;
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 260F));
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpRoot.Controls.Add(this.cardBanner, 0, 0);
            this.tlpRoot.SetColumnSpan(this.cardBanner, 3);
            this.tlpRoot.Controls.Add(this.cardProfiles, 0, 1);
            this.tlpRoot.Controls.Add(this.cardConfig, 1, 1);
            this.tlpRoot.Controls.Add(this.cardContents, 2, 1);
            this.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpRoot.Name = "tlpRoot";
            this.tlpRoot.Padding = new System.Windows.Forms.Padding(24, 16, 24, 20);
            this.tlpRoot.RowCount = 2;
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 70F));
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRoot.Size = new System.Drawing.Size(1108, 727);
            this.tlpRoot.TabIndex = 0;
            //
            // cardBanner
            //
            this.cardBanner.Controls.Add(this.tlpBanner);
            this.cardBanner.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardBanner.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this.cardBanner.Name = "cardBanner";
            this.cardBanner.Padding = new System.Windows.Forms.Padding(16, 8, 12, 8);
            this.cardBanner.Size = new System.Drawing.Size(1060, 58);
            this.cardBanner.TabIndex = 0;
            //
            // tlpBanner
            //
            this.tlpBanner.BackColor = System.Drawing.Color.White;
            this.tlpBanner.ColumnCount = 3;
            this.tlpBanner.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpBanner.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpBanner.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpBanner.Controls.Add(this.badgeActive, 0, 0);
            this.tlpBanner.Controls.Add(this.lblActiveText, 1, 0);
            this.tlpBanner.Controls.Add(this.flpBannerActions, 2, 0);
            this.tlpBanner.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpBanner.Name = "tlpBanner";
            this.tlpBanner.RowCount = 1;
            this.tlpBanner.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpBanner.Size = new System.Drawing.Size(1032, 42);
            this.tlpBanner.TabIndex = 0;
            //
            // badgeActive
            //
            this.badgeActive.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.badgeActive.Margin = new System.Windows.Forms.Padding(0, 3, 12, 3);
            this.badgeActive.Name = "badgeActive";
            this.badgeActive.TabIndex = 0;
            this.badgeActive.Text = "No repository";
            //
            // lblActiveText
            //
            this.lblActiveText.AutoEllipsis = true;
            this.lblActiveText.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblActiveText.Name = "lblActiveText";
            this.lblActiveText.Size = new System.Drawing.Size(700, 42);
            this.lblActiveText.TabIndex = 1;
            this.lblActiveText.Text = "No repository selected.";
            this.lblActiveText.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblActiveText.UseMnemonic = false;
            //
            // flpBannerActions
            //
            this.flpBannerActions.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.flpBannerActions.AutoSize = true;
            this.flpBannerActions.Controls.Add(this.btnRefreshActive);
            this.flpBannerActions.Controls.Add(this.btnClearSelection);
            this.flpBannerActions.Margin = new System.Windows.Forms.Padding(0);
            this.flpBannerActions.Name = "flpBannerActions";
            this.flpBannerActions.Size = new System.Drawing.Size(220, 34);
            this.flpBannerActions.TabIndex = 2;
            this.flpBannerActions.WrapContents = false;
            //
            // btnRefreshActive
            //
            this.btnRefreshActive.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnRefreshActive.Name = "btnRefreshActive";
            this.btnRefreshActive.Size = new System.Drawing.Size(100, 32);
            this.btnRefreshActive.TabIndex = 0;
            this.btnRefreshActive.Text = "&Refresh";
            this.btnRefreshActive.Click += new System.EventHandler(this.BtnRefreshActive_Click);
            //
            // btnClearSelection
            //
            this.btnClearSelection.Margin = new System.Windows.Forms.Padding(0);
            this.btnClearSelection.Name = "btnClearSelection";
            this.btnClearSelection.Size = new System.Drawing.Size(100, 32);
            this.btnClearSelection.TabIndex = 1;
            this.btnClearSelection.Text = "Clea&r";
            this.btnClearSelection.Click += new System.EventHandler(this.BtnClearSelection_Click);
            //
            // cardProfiles
            //
            this.cardProfiles.Controls.Add(this.lstProfiles);
            this.cardProfiles.Controls.Add(this.lblProfilesMessage);
            this.cardProfiles.Controls.Add(this.flpProfileActions);
            this.cardProfiles.Controls.Add(this.lblProfilesTitle);
            this.cardProfiles.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardProfiles.Margin = new System.Windows.Forms.Padding(0, 0, 12, 0);
            this.cardProfiles.Name = "cardProfiles";
            this.cardProfiles.Padding = new System.Windows.Forms.Padding(12, 12, 12, 10);
            this.cardProfiles.Size = new System.Drawing.Size(248, 609);
            this.cardProfiles.TabIndex = 1;
            //
            // lstProfiles
            //
            this.lstProfiles.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.lstProfiles.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lstProfiles.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed;
            this.lstProfiles.IntegralHeight = false;
            this.lstProfiles.ItemHeight = 54;
            this.lstProfiles.Name = "lstProfiles";
            this.lstProfiles.Size = new System.Drawing.Size(224, 437);
            this.lstProfiles.TabIndex = 1;
            this.lstProfiles.DrawItem += new System.Windows.Forms.DrawItemEventHandler(this.LstProfiles_DrawItem);
            this.lstProfiles.SelectedIndexChanged += new System.EventHandler(this.LstProfiles_SelectedIndexChanged);
            this.lstProfiles.DoubleClick += new System.EventHandler(this.LstProfiles_DoubleClick);
            this.lstProfiles.KeyDown += new System.Windows.Forms.KeyEventHandler(this.LstProfiles_KeyDown);
            //
            // lblProfilesMessage
            //
            this.lblProfilesMessage.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.lblProfilesMessage.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblProfilesMessage.Name = "lblProfilesMessage";
            this.lblProfilesMessage.Size = new System.Drawing.Size(224, 48);
            this.lblProfilesMessage.TabIndex = 2;
            this.lblProfilesMessage.Text = "Loading...";
            this.lblProfilesMessage.UseMnemonic = false;
            //
            // flpProfileActions
            //
            this.flpProfileActions.Controls.Add(this.btnNewProfile);
            this.flpProfileActions.Controls.Add(this.btnUseProfile);
            this.flpProfileActions.Controls.Add(this.btnDeleteProfile);
            this.flpProfileActions.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.flpProfileActions.Name = "flpProfileActions";
            this.flpProfileActions.Padding = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.flpProfileActions.Size = new System.Drawing.Size(224, 42);
            this.flpProfileActions.TabIndex = 3;
            this.flpProfileActions.WrapContents = false;
            //
            // btnNewProfile
            //
            this.btnNewProfile.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnNewProfile.Name = "btnNewProfile";
            this.btnNewProfile.Size = new System.Drawing.Size(62, 30);
            this.btnNewProfile.TabIndex = 0;
            this.btnNewProfile.Text = "&New";
            this.btnNewProfile.Click += new System.EventHandler(this.BtnNewProfile_Click);
            //
            // btnUseProfile
            //
            this.btnUseProfile.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnUseProfile.Name = "btnUseProfile";
            this.btnUseProfile.Size = new System.Drawing.Size(70, 30);
            this.btnUseProfile.TabIndex = 1;
            this.btnUseProfile.Text = "&Use";
            this.btnUseProfile.Click += new System.EventHandler(this.BtnUseProfile_Click);
            //
            // btnDeleteProfile
            //
            this.btnDeleteProfile.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnDeleteProfile.Name = "btnDeleteProfile";
            this.btnDeleteProfile.Size = new System.Drawing.Size(70, 30);
            this.btnDeleteProfile.TabIndex = 2;
            this.btnDeleteProfile.Text = "De&lete";
            this.btnDeleteProfile.Click += new System.EventHandler(this.BtnDeleteProfile_Click);
            //
            // lblProfilesTitle
            //
            this.lblProfilesTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblProfilesTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblProfilesTitle.Name = "lblProfilesTitle";
            this.lblProfilesTitle.Size = new System.Drawing.Size(224, 32);
            this.lblProfilesTitle.TabIndex = 0;
            this.lblProfilesTitle.Text = "Saved repositories";
            //
            // cardConfig
            //
            this.cardConfig.Controls.Add(this.tlpFields);
            this.cardConfig.Controls.Add(this.lblValidation);
            this.cardConfig.Controls.Add(this.flpConfigActions);
            this.cardConfig.Controls.Add(this.pnlConfigHeader);
            this.cardConfig.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardConfig.Margin = new System.Windows.Forms.Padding(0, 0, 12, 0);
            this.cardConfig.Name = "cardConfig";
            this.cardConfig.Padding = new System.Windows.Forms.Padding(16, 12, 16, 10);
            this.cardConfig.Size = new System.Drawing.Size(394, 609);
            this.cardConfig.TabIndex = 2;
            //
            // tlpFields
            //
            this.tlpFields.AutoScroll = true;
            this.tlpFields.BackColor = System.Drawing.Color.White;
            this.tlpFields.ColumnCount = 2;
            this.tlpFields.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 112F));
            this.tlpFields.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFields.Controls.Add(this.lblProfileName, 0, 0);
            this.tlpFields.Controls.Add(this.txtProfileName, 1, 0);
            this.tlpFields.Controls.Add(this.lblProvider, 0, 1);
            this.tlpFields.Controls.Add(this.cboProvider, 1, 1);
            this.tlpFields.Controls.Add(this.lblApiUrl, 0, 2);
            this.tlpFields.Controls.Add(this.txtApiUrl, 1, 2);
            this.tlpFields.Controls.Add(this.lblRepositoryUrl, 0, 3);
            this.tlpFields.Controls.Add(this.txtRepositoryUrl, 1, 3);
            this.tlpFields.Controls.Add(this.lblOwner, 0, 4);
            this.tlpFields.Controls.Add(this.txtOwner, 1, 4);
            this.tlpFields.Controls.Add(this.lblRepository, 0, 5);
            this.tlpFields.Controls.Add(this.pnlRepository, 1, 5);
            this.tlpFields.Controls.Add(this.lblToken, 0, 6);
            this.tlpFields.Controls.Add(this.txtToken, 1, 6);
            this.tlpFields.Controls.Add(this.chkRememberToken, 1, 7);
            this.tlpFields.Controls.Add(this.lblBranch, 0, 8);
            this.tlpFields.Controls.Add(this.pnlBranch, 1, 8);
            this.tlpFields.Controls.Add(this.lblScriptFolder, 0, 9);
            this.tlpFields.Controls.Add(this.txtScriptFolder, 1, 9);
            this.tlpFields.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpFields.Name = "tlpFields";
            this.tlpFields.RowCount = 11;
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFields.Size = new System.Drawing.Size(362, 465);
            this.tlpFields.TabIndex = 1;
            //
            // lblProfileName
            //
            this.lblProfileName.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblProfileName.AutoSize = true;
            this.lblProfileName.Name = "lblProfileName";
            this.lblProfileName.TabIndex = 0;
            this.lblProfileName.Text = "Profile name";
            //
            // txtProfileName
            //
            this.txtProfileName.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.txtProfileName.MaxLength = 100;
            this.txtProfileName.Name = "txtProfileName";
            this.txtProfileName.Size = new System.Drawing.Size(240, 23);
            this.txtProfileName.TextChanged += new System.EventHandler(this.Input_Changed);
            this.txtProfileName.TabIndex = 1;
            //
            // lblProvider
            //
            this.lblProvider.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblProvider.AutoSize = true;
            this.lblProvider.Name = "lblProvider";
            this.lblProvider.TabIndex = 2;
            this.lblProvider.Text = "Provider";
            //
            // cboProvider
            //
            this.cboProvider.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.cboProvider.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboProvider.Name = "cboProvider";
            this.cboProvider.Size = new System.Drawing.Size(160, 23);
            this.cboProvider.SelectedIndexChanged += new System.EventHandler(this.Input_Changed);
            this.cboProvider.TabIndex = 3;
            //
            // lblApiUrl
            //
            this.lblApiUrl.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblApiUrl.AutoSize = true;
            this.lblApiUrl.Name = "lblApiUrl";
            this.lblApiUrl.TabIndex = 4;
            this.lblApiUrl.Text = "API URL";
            //
            // txtApiUrl
            //
            this.txtApiUrl.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.txtApiUrl.MaxLength = 400;
            this.txtApiUrl.Name = "txtApiUrl";
            this.txtApiUrl.Size = new System.Drawing.Size(240, 23);
            this.txtApiUrl.TextChanged += new System.EventHandler(this.Input_Changed);
            this.txtApiUrl.TabIndex = 5;
            //
            // lblRepositoryUrl
            //
            this.lblRepositoryUrl.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblRepositoryUrl.AutoSize = true;
            this.lblRepositoryUrl.Name = "lblRepositoryUrl";
            this.lblRepositoryUrl.TabIndex = 6;
            this.lblRepositoryUrl.Text = "Repository URL";
            //
            // txtRepositoryUrl
            //
            this.txtRepositoryUrl.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.txtRepositoryUrl.MaxLength = 500;
            this.txtRepositoryUrl.Name = "txtRepositoryUrl";
            this.txtRepositoryUrl.Size = new System.Drawing.Size(240, 23);
            this.txtRepositoryUrl.TextChanged += new System.EventHandler(this.Input_Changed);
            this.txtRepositoryUrl.KeyDown += new System.Windows.Forms.KeyEventHandler(this.TxtRepositoryUrl_KeyDown);
            this.txtRepositoryUrl.Leave += new System.EventHandler(this.TxtRepositoryUrl_Leave);
            this.txtRepositoryUrl.TabIndex = 7;
            //
            // lblOwner
            //
            this.lblOwner.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblOwner.AutoSize = true;
            this.lblOwner.Name = "lblOwner";
            this.lblOwner.TabIndex = 8;
            this.lblOwner.Text = "Owner";
            //
            // txtOwner
            //
            this.txtOwner.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.txtOwner.MaxLength = 39;
            this.txtOwner.Name = "txtOwner";
            this.txtOwner.Size = new System.Drawing.Size(240, 23);
            this.txtOwner.TextChanged += new System.EventHandler(this.Input_Changed);
            this.txtOwner.TabIndex = 9;
            //
            // lblRepository
            //
            this.lblRepository.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblRepository.AutoSize = true;
            this.lblRepository.Name = "lblRepository";
            this.lblRepository.TabIndex = 10;
            this.lblRepository.Text = "Repository";
            //
            // pnlRepository
            //
            this.pnlRepository.Controls.Add(this.cboRepository);
            this.pnlRepository.Controls.Add(this.btnListRepositories);
            this.pnlRepository.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.pnlRepository.Margin = new System.Windows.Forms.Padding(3, 0, 3, 0);
            this.pnlRepository.Name = "pnlRepository";
            this.pnlRepository.Size = new System.Drawing.Size(240, 24);
            this.pnlRepository.TabIndex = 11;
            //
            // lblToken
            //
            this.lblToken.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblToken.AutoSize = true;
            this.lblToken.Name = "lblToken";
            this.lblToken.TabIndex = 12;
            this.lblToken.Text = "Access token";
            //
            // txtToken
            //
            this.txtToken.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.txtToken.MaxLength = 255;
            this.txtToken.Name = "txtToken";
            this.txtToken.Size = new System.Drawing.Size(240, 23);
            this.txtToken.ShortcutsEnabled = false;
            this.txtToken.UseSystemPasswordChar = true;
            this.txtToken.TextChanged += new System.EventHandler(this.Input_Changed);
            this.txtToken.TabIndex = 13;
            //
            // chkRememberToken
            //
            this.chkRememberToken.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.chkRememberToken.AutoSize = true;
            this.chkRememberToken.Name = "chkRememberToken";
            this.chkRememberToken.Text = "&Remember token (encrypted)";
            this.chkRememberToken.UseVisualStyleBackColor = true;
            this.chkRememberToken.TabIndex = 14;
            //
            // lblBranch
            //
            this.lblBranch.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblBranch.AutoSize = true;
            this.lblBranch.Name = "lblBranch";
            this.lblBranch.TabIndex = 15;
            this.lblBranch.Text = "Branch";
            //
            // pnlBranch
            //
            this.pnlBranch.Controls.Add(this.cboBranch);
            this.pnlBranch.Controls.Add(this.btnLoadBranches);
            this.pnlBranch.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.pnlBranch.Margin = new System.Windows.Forms.Padding(3, 0, 3, 0);
            this.pnlBranch.Name = "pnlBranch";
            this.pnlBranch.Size = new System.Drawing.Size(240, 24);
            this.pnlBranch.TabIndex = 16;
            //
            // lblScriptFolder
            //
            this.lblScriptFolder.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblScriptFolder.AutoSize = true;
            this.lblScriptFolder.Name = "lblScriptFolder";
            this.lblScriptFolder.TabIndex = 17;
            this.lblScriptFolder.Text = "Script folder";
            //
            // txtScriptFolder
            //
            this.txtScriptFolder.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.txtScriptFolder.MaxLength = 1024;
            this.txtScriptFolder.Name = "txtScriptFolder";
            this.txtScriptFolder.Size = new System.Drawing.Size(240, 23);
            this.txtScriptFolder.TextChanged += new System.EventHandler(this.Input_Changed);
            this.txtScriptFolder.TabIndex = 18;
            //
            // cboRepository
            //
            this.cboRepository.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cboRepository.MaxDropDownItems = 20;
            this.cboRepository.MaxLength = 140;
            this.cboRepository.Name = "cboRepository";
            this.cboRepository.Size = new System.Drawing.Size(170, 23);
            this.cboRepository.TabIndex = 0;
            this.cboRepository.SelectionChangeCommitted += new System.EventHandler(this.CboRepository_SelectionChangeCommitted);
            this.cboRepository.TextChanged += new System.EventHandler(this.Input_Changed);
            //
            // btnListRepositories
            //
            this.btnListRepositories.Dock = System.Windows.Forms.DockStyle.Right;
            this.btnListRepositories.Name = "btnListRepositories";
            this.btnListRepositories.Size = new System.Drawing.Size(70, 24);
            this.btnListRepositories.TabIndex = 1;
            this.btnListRepositories.Text = "L&ist";
            this.btnListRepositories.Click += new System.EventHandler(this.BtnListRepositories_Click);
            //
            // cboBranch
            //
            this.cboBranch.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cboBranch.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboBranch.MaxDropDownItems = 20;
            this.cboBranch.Name = "cboBranch";
            this.cboBranch.Size = new System.Drawing.Size(170, 23);
            this.cboBranch.TabIndex = 0;
            this.cboBranch.SelectionChangeCommitted += new System.EventHandler(this.CboBranch_SelectionChangeCommitted);
            //
            // btnLoadBranches
            //
            this.btnLoadBranches.Dock = System.Windows.Forms.DockStyle.Right;
            this.btnLoadBranches.Name = "btnLoadBranches";
            this.btnLoadBranches.Size = new System.Drawing.Size(70, 24);
            this.btnLoadBranches.TabIndex = 1;
            this.btnLoadBranches.Text = "Br&anches";
            this.btnLoadBranches.Click += new System.EventHandler(this.BtnLoadBranches_Click);
            //
            // lblValidation
            //
            this.lblValidation.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.lblValidation.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblValidation.Name = "lblValidation";
            this.lblValidation.Size = new System.Drawing.Size(362, 46);
            this.lblValidation.TabIndex = 2;
            this.lblValidation.UseMnemonic = false;
            //
            // flpConfigActions
            //
            this.flpConfigActions.Controls.Add(this.btnTestConnection);
            this.flpConfigActions.Controls.Add(this.btnUseRepository);
            this.flpConfigActions.Controls.Add(this.btnCancel);
            this.flpConfigActions.Controls.Add(this.pbBusy);
            this.flpConfigActions.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.flpConfigActions.Name = "flpConfigActions";
            this.flpConfigActions.Padding = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.flpConfigActions.Size = new System.Drawing.Size(362, 46);
            this.flpConfigActions.TabIndex = 3;
            this.flpConfigActions.WrapContents = false;
            //
            // btnTestConnection
            //
            this.btnTestConnection.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnTestConnection.Name = "btnTestConnection";
            this.btnTestConnection.Size = new System.Drawing.Size(124, 34);
            this.btnTestConnection.TabIndex = 0;
            this.btnTestConnection.Text = "&Test Connection";
            this.btnTestConnection.Click += new System.EventHandler(this.BtnTestConnection_Click);
            //
            // btnUseRepository
            //
            this.btnUseRepository.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnUseRepository.Name = "btnUseRepository";
            this.btnUseRepository.Size = new System.Drawing.Size(124, 34);
            this.btnUseRepository.TabIndex = 1;
            this.btnUseRepository.Text = "Use Re&pository";
            this.btnUseRepository.Click += new System.EventHandler(this.BtnUseRepository_Click);
            //
            // btnCancel
            //
            this.btnCancel.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(70, 34);
            this.btnCancel.TabIndex = 2;
            this.btnCancel.Text = "Cancel";
            this.btnCancel.Click += new System.EventHandler(this.BtnCancel_Click);
            this.btnCancel.Visible = false;
            //
            // pbBusy
            //
            this.pbBusy.Margin = new System.Windows.Forms.Padding(4, 13, 0, 0);
            this.pbBusy.MarqueeAnimationSpeed = 30;
            this.pbBusy.Name = "pbBusy";
            this.pbBusy.Size = new System.Drawing.Size(60, 8);
            this.pbBusy.Style = System.Windows.Forms.ProgressBarStyle.Marquee;
            this.pbBusy.TabIndex = 3;
            this.pbBusy.Visible = false;
            //
            // pnlConfigHeader
            //
            this.pnlConfigHeader.BackColor = System.Drawing.Color.White;
            this.pnlConfigHeader.Controls.Add(this.lblConfigTitle);
            this.pnlConfigHeader.Controls.Add(this.badgeVisibility);
            this.pnlConfigHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlConfigHeader.Name = "pnlConfigHeader";
            this.pnlConfigHeader.Size = new System.Drawing.Size(362, 34);
            this.pnlConfigHeader.TabIndex = 0;
            //
            // lblConfigTitle
            //
            this.lblConfigTitle.AutoEllipsis = true;
            this.lblConfigTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblConfigTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblConfigTitle.Name = "lblConfigTitle";
            this.lblConfigTitle.Size = new System.Drawing.Size(260, 34);
            this.lblConfigTitle.TabIndex = 0;
            this.lblConfigTitle.Text = "Repository";
            this.lblConfigTitle.UseMnemonic = false;
            //
            // badgeVisibility
            //
            this.badgeVisibility.Dock = System.Windows.Forms.DockStyle.Right;
            this.badgeVisibility.Name = "badgeVisibility";
            this.badgeVisibility.TabIndex = 1;
            this.badgeVisibility.Text = "Private";
            this.badgeVisibility.Visible = false;
            //
            // cardContents
            //
            this.cardContents.Controls.Add(this.tlpBrowser);
            this.cardContents.Controls.Add(this.lblFilesSummary);
            this.cardContents.Controls.Add(this.lblHint);
            this.cardContents.Controls.Add(this.tlpResult);
            this.cardContents.Controls.Add(this.pnlContentsHeader);
            this.cardContents.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardContents.Margin = new System.Windows.Forms.Padding(0);
            this.cardContents.Name = "cardContents";
            this.cardContents.Padding = new System.Windows.Forms.Padding(16, 12, 16, 10);
            this.cardContents.Size = new System.Drawing.Size(394, 609);
            this.cardContents.TabIndex = 3;
            //
            // tlpBrowser
            //
            this.tlpBrowser.BackColor = System.Drawing.Color.White;
            this.tlpBrowser.ColumnCount = 1;
            this.tlpBrowser.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpBrowser.Controls.Add(this.tvFolders, 0, 0);
            this.tlpBrowser.Controls.Add(this.dgvFiles, 0, 1);
            this.tlpBrowser.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpBrowser.Name = "tlpBrowser";
            this.tlpBrowser.RowCount = 2;
            this.tlpBrowser.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpBrowser.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpBrowser.Size = new System.Drawing.Size(362, 300);
            this.tlpBrowser.TabIndex = 3;
            //
            // tvFolders
            //
            this.tvFolders.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.tvFolders.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tvFolders.FullRowSelect = true;
            this.tvFolders.HideSelection = false;
            this.tvFolders.ItemHeight = 22;
            this.tvFolders.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.tvFolders.Name = "tvFolders";
            this.tvFolders.Size = new System.Drawing.Size(362, 144);
            this.tvFolders.TabIndex = 0;
            this.tvFolders.AfterSelect += new System.Windows.Forms.TreeViewEventHandler(this.TvFolders_AfterSelect);
            //
            // dgvFiles
            //
            this.dgvFiles.AllowUserToAddRows = false;
            this.dgvFiles.AllowUserToDeleteRows = false;
            this.dgvFiles.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvFiles.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colFilePath,
            this.colFileSize});
            this.dgvFiles.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvFiles.Margin = new System.Windows.Forms.Padding(0);
            this.dgvFiles.Name = "dgvFiles";
            this.dgvFiles.ReadOnly = true;
            this.dgvFiles.RowHeadersVisible = false;
            this.dgvFiles.Size = new System.Drawing.Size(362, 150);
            this.dgvFiles.TabIndex = 1;
            //
            // colFilePath
            //
            this.colFilePath.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colFilePath.HeaderText = "SQL script (path in folder)";
            this.colFilePath.Name = "colFilePath";
            this.colFilePath.ReadOnly = true;
            //
            // colFileSize
            //
            sizeCellStyle.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            this.colFileSize.DefaultCellStyle = sizeCellStyle;
            this.colFileSize.HeaderText = "Size";
            this.colFileSize.Name = "colFileSize";
            this.colFileSize.ReadOnly = true;
            this.colFileSize.Width = 80;
            //
            // lblFilesSummary
            //
            this.lblFilesSummary.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.lblFilesSummary.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblFilesSummary.Name = "lblFilesSummary";
            this.lblFilesSummary.Size = new System.Drawing.Size(362, 26);
            this.lblFilesSummary.TabIndex = 4;
            this.lblFilesSummary.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblFilesSummary.UseMnemonic = false;
            //
            // lblHint
            //
            this.lblHint.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblHint.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblHint.Name = "lblHint";
            this.lblHint.Padding = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.lblHint.Size = new System.Drawing.Size(362, 60);
            this.lblHint.TabIndex = 2;
            this.lblHint.UseMnemonic = false;
            this.lblHint.Visible = false;
            //
            // tlpResult
            //
            this.tlpResult.BackColor = System.Drawing.Color.White;
            this.tlpResult.ColumnCount = 2;
            this.tlpResult.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 104F));
            this.tlpResult.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpResult.Dock = System.Windows.Forms.DockStyle.Top;
            this.tlpResult.Name = "tlpResult";
            this.tlpResult.Padding = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.tlpResult.RowCount = 1;
            this.tlpResult.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 22F));
            this.tlpResult.Size = new System.Drawing.Size(362, 120);
            this.tlpResult.TabIndex = 1;
            //
            // pnlContentsHeader
            //
            this.pnlContentsHeader.BackColor = System.Drawing.Color.White;
            this.pnlContentsHeader.Controls.Add(this.lblContentsTitle);
            this.pnlContentsHeader.Controls.Add(this.badgeStatus);
            this.pnlContentsHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlContentsHeader.Name = "pnlContentsHeader";
            this.pnlContentsHeader.Size = new System.Drawing.Size(362, 34);
            this.pnlContentsHeader.TabIndex = 0;
            //
            // lblContentsTitle
            //
            this.lblContentsTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblContentsTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblContentsTitle.Name = "lblContentsTitle";
            this.lblContentsTitle.Size = new System.Drawing.Size(250, 34);
            this.lblContentsTitle.TabIndex = 0;
            this.lblContentsTitle.Text = "Repository contents";
            //
            // badgeStatus
            //
            this.badgeStatus.Dock = System.Windows.Forms.DockStyle.Right;
            this.badgeStatus.Name = "badgeStatus";
            this.badgeStatus.TabIndex = 1;
            this.badgeStatus.Text = "Not loaded";
            //
            // errorProvider
            //
            this.errorProvider.BlinkStyle = System.Windows.Forms.ErrorBlinkStyle.NeverBlink;
            this.errorProvider.ContainerControl = this;
            //
            // RepositoryManagementForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.ClientSize = new System.Drawing.Size(1108, 727);
            this.Controls.Add(this.tlpRoot);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "RepositoryManagementForm";
            this.Text = "Repository Management";
            this.Load += new System.EventHandler(this.RepositoryManagementForm_Load);
            ((System.ComponentModel.ISupportInitialize)(this.dgvFiles)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.errorProvider)).EndInit();
            this.pnlContentsHeader.ResumeLayout(false);
            this.tlpBrowser.ResumeLayout(false);
            this.cardContents.ResumeLayout(false);
            this.cardContents.PerformLayout();
            this.pnlConfigHeader.ResumeLayout(false);
            this.flpConfigActions.ResumeLayout(false);
            this.flpConfigActions.PerformLayout();
            this.pnlBranch.ResumeLayout(false);
            this.pnlRepository.ResumeLayout(false);
            this.tlpFields.ResumeLayout(false);
            this.tlpFields.PerformLayout();
            this.cardConfig.ResumeLayout(false);
            this.flpProfileActions.ResumeLayout(false);
            this.cardProfiles.ResumeLayout(false);
            this.flpBannerActions.ResumeLayout(false);
            this.flpBannerActions.PerformLayout();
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
        private DatabaseBackupRestoreTool.UI.Controls.StatusBadge badgeActive;
        private System.Windows.Forms.Label lblActiveText;
        private System.Windows.Forms.FlowLayoutPanel flpBannerActions;
        private System.Windows.Forms.Button btnRefreshActive;
        private System.Windows.Forms.Button btnClearSelection;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardProfiles;
        private System.Windows.Forms.ListBox lstProfiles;
        private System.Windows.Forms.Label lblProfilesMessage;
        private System.Windows.Forms.FlowLayoutPanel flpProfileActions;
        private System.Windows.Forms.Button btnNewProfile;
        private System.Windows.Forms.Button btnUseProfile;
        private System.Windows.Forms.Button btnDeleteProfile;
        private System.Windows.Forms.Label lblProfilesTitle;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardConfig;
        private System.Windows.Forms.TableLayoutPanel tlpFields;
        private System.Windows.Forms.Label lblValidation;
        private System.Windows.Forms.FlowLayoutPanel flpConfigActions;
        private System.Windows.Forms.Button btnTestConnection;
        private System.Windows.Forms.Button btnUseRepository;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.ProgressBar pbBusy;
        private System.Windows.Forms.Panel pnlConfigHeader;
        private System.Windows.Forms.Label lblConfigTitle;
        private DatabaseBackupRestoreTool.UI.Controls.StatusBadge badgeVisibility;
        private System.Windows.Forms.Label lblProfileName;
        private System.Windows.Forms.TextBox txtProfileName;
        private System.Windows.Forms.Label lblProvider;
        private System.Windows.Forms.ComboBox cboProvider;
        private System.Windows.Forms.Label lblApiUrl;
        private System.Windows.Forms.TextBox txtApiUrl;
        private System.Windows.Forms.Label lblRepositoryUrl;
        private System.Windows.Forms.TextBox txtRepositoryUrl;
        private System.Windows.Forms.Label lblOwner;
        private System.Windows.Forms.TextBox txtOwner;
        private System.Windows.Forms.Label lblRepository;
        private System.Windows.Forms.Panel pnlRepository;
        private System.Windows.Forms.Label lblToken;
        private System.Windows.Forms.TextBox txtToken;
        private System.Windows.Forms.CheckBox chkRememberToken;
        private System.Windows.Forms.Label lblBranch;
        private System.Windows.Forms.Panel pnlBranch;
        private System.Windows.Forms.Label lblScriptFolder;
        private System.Windows.Forms.TextBox txtScriptFolder;
        private System.Windows.Forms.ComboBox cboRepository;
        private System.Windows.Forms.Button btnListRepositories;
        private System.Windows.Forms.ComboBox cboBranch;
        private System.Windows.Forms.Button btnLoadBranches;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardContents;
        private System.Windows.Forms.TableLayoutPanel tlpBrowser;
        private System.Windows.Forms.TreeView tvFolders;
        private System.Windows.Forms.DataGridView dgvFiles;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFilePath;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFileSize;
        private System.Windows.Forms.Label lblFilesSummary;
        private System.Windows.Forms.Label lblHint;
        private System.Windows.Forms.TableLayoutPanel tlpResult;
        private System.Windows.Forms.Panel pnlContentsHeader;
        private System.Windows.Forms.Label lblContentsTitle;
        private DatabaseBackupRestoreTool.UI.Controls.StatusBadge badgeStatus;
        private System.Windows.Forms.ErrorProvider errorProvider;
        private System.Windows.Forms.ToolTip toolTip;
    }
}
