namespace DatabaseBackupRestoreTool.UI.Forms
{
    partial class DatabaseConnectionForm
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
            this.badgeActive = new DatabaseBackupRestoreTool.UI.Controls.StatusBadge();
            this.lblActiveText = new System.Windows.Forms.Label();
            this.btnDisconnect = new System.Windows.Forms.Button();
            this.cardProfiles = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.lstProfiles = new System.Windows.Forms.ListBox();
            this.lblProfilesMessage = new System.Windows.Forms.Label();
            this.flpProfileActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnNewProfile = new System.Windows.Forms.Button();
            this.btnConnectProfile = new System.Windows.Forms.Button();
            this.btnDeleteProfile = new System.Windows.Forms.Button();
            this.lblProfilesTitle = new System.Windows.Forms.Label();
            this.cardDetails = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpFields = new System.Windows.Forms.TableLayoutPanel();
            this.lblValidation = new System.Windows.Forms.Label();
            this.flpDetailsActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnTestConnection = new System.Windows.Forms.Button();
            this.btnMakeConnection = new System.Windows.Forms.Button();
            this.btnCancelTest = new System.Windows.Forms.Button();
            this.pbBusy = new System.Windows.Forms.ProgressBar();
            this.pnlDetailsHeader = new System.Windows.Forms.Panel();
            this.lblDetailsTitle = new System.Windows.Forms.Label();
            this.badgeProduction = new DatabaseBackupRestoreTool.UI.Controls.StatusBadge();
            this.lblProfileName = new System.Windows.Forms.Label();
            this.txtProfileName = new System.Windows.Forms.TextBox();
            this.lblEnvironment = new System.Windows.Forms.Label();
            this.cboEnvironment = new System.Windows.Forms.ComboBox();
            this.lblServer = new System.Windows.Forms.Label();
            this.txtServer = new System.Windows.Forms.TextBox();
            this.lblInstance = new System.Windows.Forms.Label();
            this.pnlInstancePort = new System.Windows.Forms.Panel();
            this.lblDatabase = new System.Windows.Forms.Label();
            this.pnlDatabase = new System.Windows.Forms.Panel();
            this.lblAuthentication = new System.Windows.Forms.Label();
            this.cboAuthentication = new System.Windows.Forms.ComboBox();
            this.lblUserName = new System.Windows.Forms.Label();
            this.txtUserName = new System.Windows.Forms.TextBox();
            this.lblPassword = new System.Windows.Forms.Label();
            this.txtPassword = new System.Windows.Forms.TextBox();
            this.chkRememberPassword = new System.Windows.Forms.CheckBox();
            this.lblAdvanced = new System.Windows.Forms.Label();
            this.lblEncrypt = new System.Windows.Forms.Label();
            this.cboEncrypt = new System.Windows.Forms.ComboBox();
            this.chkTrustServerCertificate = new System.Windows.Forms.CheckBox();
            this.lblTimeout = new System.Windows.Forms.Label();
            this.numConnectTimeout = new System.Windows.Forms.NumericUpDown();
            this.lblIntent = new System.Windows.Forms.Label();
            this.cboApplicationIntent = new System.Windows.Forms.ComboBox();
            this.chkMultiSubnetFailover = new System.Windows.Forms.CheckBox();
            this.txtInstance = new System.Windows.Forms.TextBox();
            this.lblPort = new System.Windows.Forms.Label();
            this.txtPort = new System.Windows.Forms.TextBox();
            this.cboDatabase = new System.Windows.Forms.ComboBox();
            this.btnListDatabases = new System.Windows.Forms.Button();
            this.cardResult = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.txtResultDetails = new System.Windows.Forms.TextBox();
            this.flpResultActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnCopyDetails = new System.Windows.Forms.Button();
            this.tlpResult = new System.Windows.Forms.TableLayoutPanel();
            this.pnlResultHeader = new System.Windows.Forms.Panel();
            this.lblResultTitle = new System.Windows.Forms.Label();
            this.badgeResult = new DatabaseBackupRestoreTool.UI.Controls.StatusBadge();
            this.errorProvider = new System.Windows.Forms.ErrorProvider(this.components);
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.tlpRoot.SuspendLayout();
            this.cardBanner.SuspendLayout();
            this.tlpBanner.SuspendLayout();
            this.cardProfiles.SuspendLayout();
            this.flpProfileActions.SuspendLayout();
            this.cardDetails.SuspendLayout();
            this.tlpFields.SuspendLayout();
            this.pnlInstancePort.SuspendLayout();
            this.pnlDatabase.SuspendLayout();
            this.flpDetailsActions.SuspendLayout();
            this.pnlDetailsHeader.SuspendLayout();
            this.cardResult.SuspendLayout();
            this.flpResultActions.SuspendLayout();
            this.pnlResultHeader.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numConnectTimeout)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.errorProvider)).BeginInit();
            this.SuspendLayout();
            //
            // tlpRoot
            //
            this.tlpRoot.ColumnCount = 3;
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 270F));
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 55F));
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 45F));
            this.tlpRoot.Controls.Add(this.cardBanner, 0, 0);
            this.tlpRoot.SetColumnSpan(this.cardBanner, 3);
            this.tlpRoot.Controls.Add(this.cardProfiles, 0, 1);
            this.tlpRoot.Controls.Add(this.cardDetails, 1, 1);
            this.tlpRoot.Controls.Add(this.cardResult, 2, 1);
            this.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpRoot.Location = new System.Drawing.Point(0, 0);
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
            this.tlpBanner.Controls.Add(this.btnDisconnect, 2, 0);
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
            this.badgeActive.Text = "Not connected";
            //
            // lblActiveText
            //
            this.lblActiveText.AutoEllipsis = true;
            this.lblActiveText.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblActiveText.Name = "lblActiveText";
            this.lblActiveText.Size = new System.Drawing.Size(760, 42);
            this.lblActiveText.TabIndex = 1;
            this.lblActiveText.Text = "No active database connection. Enter the details below, test them, then click Make Connection.";
            this.lblActiveText.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblActiveText.UseMnemonic = false;
            //
            // btnDisconnect
            //
            this.btnDisconnect.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.btnDisconnect.AutoSize = true;
            this.btnDisconnect.MinimumSize = new System.Drawing.Size(110, 32);
            this.btnDisconnect.Name = "btnDisconnect";
            this.btnDisconnect.Size = new System.Drawing.Size(110, 32);
            this.btnDisconnect.TabIndex = 2;
            this.btnDisconnect.Text = "Dis&connect";
            this.btnDisconnect.Click += new System.EventHandler(this.BtnDisconnect_Click);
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
            this.cardProfiles.Size = new System.Drawing.Size(258, 609);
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
            this.lstProfiles.Size = new System.Drawing.Size(234, 437);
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
            this.lblProfilesMessage.Size = new System.Drawing.Size(234, 48);
            this.lblProfilesMessage.TabIndex = 2;
            this.lblProfilesMessage.Text = "Loading profiles...";
            this.lblProfilesMessage.UseMnemonic = false;
            //
            // flpProfileActions
            //
            this.flpProfileActions.Controls.Add(this.btnNewProfile);
            this.flpProfileActions.Controls.Add(this.btnConnectProfile);
            this.flpProfileActions.Controls.Add(this.btnDeleteProfile);
            this.flpProfileActions.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.flpProfileActions.Name = "flpProfileActions";
            this.flpProfileActions.Padding = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.flpProfileActions.Size = new System.Drawing.Size(234, 42);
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
            // btnConnectProfile
            //
            this.btnConnectProfile.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnConnectProfile.Name = "btnConnectProfile";
            this.btnConnectProfile.Size = new System.Drawing.Size(84, 30);
            this.btnConnectProfile.TabIndex = 1;
            this.btnConnectProfile.Text = "C&onnect";
            this.btnConnectProfile.Click += new System.EventHandler(this.BtnConnectProfile_Click);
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
            this.lblProfilesTitle.Size = new System.Drawing.Size(234, 32);
            this.lblProfilesTitle.TabIndex = 0;
            this.lblProfilesTitle.Text = "Saved profiles";
            //
            // cardDetails
            //
            this.cardDetails.Controls.Add(this.tlpFields);
            this.cardDetails.Controls.Add(this.lblValidation);
            this.cardDetails.Controls.Add(this.flpDetailsActions);
            this.cardDetails.Controls.Add(this.pnlDetailsHeader);
            this.cardDetails.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardDetails.Margin = new System.Windows.Forms.Padding(0, 0, 12, 0);
            this.cardDetails.Name = "cardDetails";
            this.cardDetails.Padding = new System.Windows.Forms.Padding(16, 12, 16, 10);
            this.cardDetails.Size = new System.Drawing.Size(434, 609);
            this.cardDetails.TabIndex = 2;
            //
            // tlpFields
            //
            this.tlpFields.AutoScroll = true;
            this.tlpFields.BackColor = System.Drawing.Color.White;
            this.tlpFields.ColumnCount = 2;
            this.tlpFields.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 136F));
            this.tlpFields.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFields.Controls.Add(this.lblProfileName, 0, 0);
            this.tlpFields.Controls.Add(this.txtProfileName, 1, 0);
            this.tlpFields.Controls.Add(this.lblEnvironment, 0, 1);
            this.tlpFields.Controls.Add(this.cboEnvironment, 1, 1);
            this.tlpFields.Controls.Add(this.lblServer, 0, 2);
            this.tlpFields.Controls.Add(this.txtServer, 1, 2);
            this.tlpFields.Controls.Add(this.lblInstance, 0, 3);
            this.tlpFields.Controls.Add(this.pnlInstancePort, 1, 3);
            this.tlpFields.Controls.Add(this.lblDatabase, 0, 4);
            this.tlpFields.Controls.Add(this.pnlDatabase, 1, 4);
            this.tlpFields.Controls.Add(this.lblAuthentication, 0, 5);
            this.tlpFields.Controls.Add(this.cboAuthentication, 1, 5);
            this.tlpFields.Controls.Add(this.lblUserName, 0, 6);
            this.tlpFields.Controls.Add(this.txtUserName, 1, 6);
            this.tlpFields.Controls.Add(this.lblPassword, 0, 7);
            this.tlpFields.Controls.Add(this.txtPassword, 1, 7);
            this.tlpFields.Controls.Add(this.chkRememberPassword, 1, 8);
            this.tlpFields.Controls.Add(this.lblAdvanced, 0, 9);
            this.tlpFields.Controls.Add(this.lblEncrypt, 0, 10);
            this.tlpFields.Controls.Add(this.cboEncrypt, 1, 10);
            this.tlpFields.Controls.Add(this.chkTrustServerCertificate, 1, 11);
            this.tlpFields.Controls.Add(this.lblTimeout, 0, 12);
            this.tlpFields.Controls.Add(this.numConnectTimeout, 1, 12);
            this.tlpFields.Controls.Add(this.lblIntent, 0, 13);
            this.tlpFields.Controls.Add(this.cboApplicationIntent, 1, 13);
            this.tlpFields.Controls.Add(this.chkMultiSubnetFailover, 1, 14);
            this.tlpFields.SetColumnSpan(this.lblAdvanced, 2);
            this.tlpFields.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpFields.Name = "tlpFields";
            this.tlpFields.RowCount = 16;
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpFields.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFields.Size = new System.Drawing.Size(402, 465);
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
            this.txtProfileName.Name = "txtProfileName";
            this.txtProfileName.Size = new System.Drawing.Size(260, 23);
            this.txtProfileName.MaxLength = 100;
            this.txtProfileName.TextChanged += new System.EventHandler(this.Input_Changed);
            this.txtProfileName.TabIndex = 1;
            //
            // lblEnvironment
            //
            this.lblEnvironment.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblEnvironment.AutoSize = true;
            this.lblEnvironment.Name = "lblEnvironment";
            this.lblEnvironment.TabIndex = 2;
            this.lblEnvironment.Text = "Environment";
            //
            // cboEnvironment
            //
            this.cboEnvironment.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.cboEnvironment.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboEnvironment.Name = "cboEnvironment";
            this.cboEnvironment.Size = new System.Drawing.Size(200, 23);
            this.cboEnvironment.SelectedIndexChanged += new System.EventHandler(this.Input_Changed);
            this.cboEnvironment.TabIndex = 3;
            //
            // lblServer
            //
            this.lblServer.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblServer.AutoSize = true;
            this.lblServer.Name = "lblServer";
            this.lblServer.TabIndex = 4;
            this.lblServer.Text = "Server name or IP";
            //
            // txtServer
            //
            this.txtServer.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.txtServer.Name = "txtServer";
            this.txtServer.Size = new System.Drawing.Size(260, 23);
            this.txtServer.MaxLength = 256;
            this.txtServer.TextChanged += new System.EventHandler(this.Input_Changed);
            this.txtServer.TabIndex = 5;
            //
            // lblInstance
            //
            this.lblInstance.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblInstance.AutoSize = true;
            this.lblInstance.Name = "lblInstance";
            this.lblInstance.TabIndex = 6;
            this.lblInstance.Text = "Instance / port";
            //
            // pnlInstancePort
            //
            this.pnlInstancePort.Controls.Add(this.txtInstance);
            this.pnlInstancePort.Controls.Add(this.lblPort);
            this.pnlInstancePort.Controls.Add(this.txtPort);
            this.pnlInstancePort.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.pnlInstancePort.Margin = new System.Windows.Forms.Padding(3, 0, 3, 0);
            this.pnlInstancePort.Name = "pnlInstancePort";
            this.pnlInstancePort.Size = new System.Drawing.Size(260, 24);
            this.pnlInstancePort.TabIndex = 7;
            //
            // lblDatabase
            //
            this.lblDatabase.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblDatabase.AutoSize = true;
            this.lblDatabase.Name = "lblDatabase";
            this.lblDatabase.TabIndex = 8;
            this.lblDatabase.Text = "Database";
            //
            // pnlDatabase
            //
            this.pnlDatabase.Controls.Add(this.cboDatabase);
            this.pnlDatabase.Controls.Add(this.btnListDatabases);
            this.pnlDatabase.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.pnlDatabase.Margin = new System.Windows.Forms.Padding(3, 0, 3, 0);
            this.pnlDatabase.Name = "pnlDatabase";
            this.pnlDatabase.Size = new System.Drawing.Size(260, 24);
            this.pnlDatabase.TabIndex = 9;
            //
            // lblAuthentication
            //
            this.lblAuthentication.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblAuthentication.AutoSize = true;
            this.lblAuthentication.Name = "lblAuthentication";
            this.lblAuthentication.TabIndex = 10;
            this.lblAuthentication.Text = "Authentication";
            //
            // cboAuthentication
            //
            this.cboAuthentication.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.cboAuthentication.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboAuthentication.Name = "cboAuthentication";
            this.cboAuthentication.Size = new System.Drawing.Size(240, 23);
            this.cboAuthentication.SelectedIndexChanged += new System.EventHandler(this.Input_Changed);
            this.cboAuthentication.TabIndex = 11;
            //
            // lblUserName
            //
            this.lblUserName.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblUserName.AutoSize = true;
            this.lblUserName.Name = "lblUserName";
            this.lblUserName.TabIndex = 12;
            this.lblUserName.Text = "User name";
            //
            // txtUserName
            //
            this.txtUserName.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.txtUserName.Name = "txtUserName";
            this.txtUserName.Size = new System.Drawing.Size(260, 23);
            this.txtUserName.MaxLength = 128;
            this.txtUserName.TextChanged += new System.EventHandler(this.Input_Changed);
            this.txtUserName.TabIndex = 13;
            //
            // lblPassword
            //
            this.lblPassword.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblPassword.AutoSize = true;
            this.lblPassword.Name = "lblPassword";
            this.lblPassword.TabIndex = 14;
            this.lblPassword.Text = "Password";
            //
            // txtPassword
            //
            this.txtPassword.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.txtPassword.Name = "txtPassword";
            this.txtPassword.Size = new System.Drawing.Size(260, 23);
            this.txtPassword.UseSystemPasswordChar = true;
            this.txtPassword.ShortcutsEnabled = false;
            this.txtPassword.MaxLength = 128;
            this.txtPassword.TextChanged += new System.EventHandler(this.Input_Changed);
            this.txtPassword.TabIndex = 15;
            //
            // chkRememberPassword
            //
            this.chkRememberPassword.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.chkRememberPassword.AutoSize = true;
            this.chkRememberPassword.Name = "chkRememberPassword";
            this.chkRememberPassword.Text = "&Remember password (encrypted)";
            this.chkRememberPassword.UseVisualStyleBackColor = true;
            this.chkRememberPassword.CheckedChanged += new System.EventHandler(this.Input_Changed);
            this.chkRememberPassword.TabIndex = 16;
            //
            // lblAdvanced
            //
            this.lblAdvanced.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblAdvanced.AutoSize = true;
            this.lblAdvanced.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.lblAdvanced.Name = "lblAdvanced";
            this.lblAdvanced.Text = "Advanced options";
            this.lblAdvanced.TabIndex = 17;
            //
            // lblEncrypt
            //
            this.lblEncrypt.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblEncrypt.AutoSize = true;
            this.lblEncrypt.Name = "lblEncrypt";
            this.lblEncrypt.TabIndex = 18;
            this.lblEncrypt.Text = "Encryption";
            //
            // cboEncrypt
            //
            this.cboEncrypt.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.cboEncrypt.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboEncrypt.Name = "cboEncrypt";
            this.cboEncrypt.Size = new System.Drawing.Size(200, 23);
            this.cboEncrypt.SelectedIndexChanged += new System.EventHandler(this.Input_Changed);
            this.cboEncrypt.TabIndex = 19;
            //
            // chkTrustServerCertificate
            //
            this.chkTrustServerCertificate.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.chkTrustServerCertificate.AutoSize = true;
            this.chkTrustServerCertificate.Name = "chkTrustServerCertificate";
            this.chkTrustServerCertificate.Text = "&Trust server certificate";
            this.chkTrustServerCertificate.UseVisualStyleBackColor = true;
            this.chkTrustServerCertificate.CheckedChanged += new System.EventHandler(this.Input_Changed);
            this.chkTrustServerCertificate.TabIndex = 20;
            //
            // lblTimeout
            //
            this.lblTimeout.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblTimeout.AutoSize = true;
            this.lblTimeout.Name = "lblTimeout";
            this.lblTimeout.TabIndex = 21;
            this.lblTimeout.Text = "Connect timeout (s)";
            //
            // numConnectTimeout
            //
            this.numConnectTimeout.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.numConnectTimeout.Maximum = new decimal(new int[] { 300, 0, 0, 0 });
            this.numConnectTimeout.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.numConnectTimeout.Name = "numConnectTimeout";
            this.numConnectTimeout.Size = new System.Drawing.Size(80, 23);
            this.numConnectTimeout.Value = new decimal(new int[] { 15, 0, 0, 0 });
            this.numConnectTimeout.ValueChanged += new System.EventHandler(this.Input_Changed);
            this.numConnectTimeout.TabIndex = 22;
            //
            // lblIntent
            //
            this.lblIntent.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblIntent.AutoSize = true;
            this.lblIntent.Name = "lblIntent";
            this.lblIntent.TabIndex = 23;
            this.lblIntent.Text = "Application intent";
            //
            // cboApplicationIntent
            //
            this.cboApplicationIntent.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.cboApplicationIntent.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboApplicationIntent.Name = "cboApplicationIntent";
            this.cboApplicationIntent.Size = new System.Drawing.Size(200, 23);
            this.cboApplicationIntent.SelectedIndexChanged += new System.EventHandler(this.Input_Changed);
            this.cboApplicationIntent.TabIndex = 24;
            //
            // chkMultiSubnetFailover
            //
            this.chkMultiSubnetFailover.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.chkMultiSubnetFailover.AutoSize = true;
            this.chkMultiSubnetFailover.Name = "chkMultiSubnetFailover";
            this.chkMultiSubnetFailover.Text = "&Multi-subnet failover";
            this.chkMultiSubnetFailover.UseVisualStyleBackColor = true;
            this.chkMultiSubnetFailover.CheckedChanged += new System.EventHandler(this.Input_Changed);
            this.chkMultiSubnetFailover.TabIndex = 25;
            //
            // txtInstance
            //
            this.txtInstance.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtInstance.MaxLength = 16;
            this.txtInstance.Name = "txtInstance";
            this.txtInstance.Size = new System.Drawing.Size(150, 23);
            this.txtInstance.TabIndex = 0;
            this.txtInstance.TextChanged += new System.EventHandler(this.Input_Changed);
            //
            // lblPort
            //
            this.lblPort.Dock = System.Windows.Forms.DockStyle.Right;
            this.lblPort.Name = "lblPort";
            this.lblPort.Size = new System.Drawing.Size(44, 24);
            this.lblPort.TabIndex = 1;
            this.lblPort.Text = "Port";
            this.lblPort.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // txtPort
            //
            this.txtPort.Dock = System.Windows.Forms.DockStyle.Right;
            this.txtPort.MaxLength = 5;
            this.txtPort.Name = "txtPort";
            this.txtPort.Size = new System.Drawing.Size(66, 23);
            this.txtPort.TabIndex = 2;
            this.txtPort.TextChanged += new System.EventHandler(this.Input_Changed);
            this.txtPort.KeyPress += new System.Windows.Forms.KeyPressEventHandler(this.TxtPort_KeyPress);
            //
            // cboDatabase
            //
            this.cboDatabase.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cboDatabase.MaxLength = 128;
            this.cboDatabase.Name = "cboDatabase";
            this.cboDatabase.Size = new System.Drawing.Size(180, 23);
            this.cboDatabase.TabIndex = 0;
            this.cboDatabase.TextChanged += new System.EventHandler(this.Input_Changed);
            //
            // btnListDatabases
            //
            this.btnListDatabases.Dock = System.Windows.Forms.DockStyle.Right;
            this.btnListDatabases.Name = "btnListDatabases";
            this.btnListDatabases.Size = new System.Drawing.Size(80, 24);
            this.btnListDatabases.TabIndex = 1;
            this.btnListDatabases.Text = "List &DBs";
            this.btnListDatabases.Click += new System.EventHandler(this.BtnListDatabases_Click);
            //
            // lblValidation
            //
            this.lblValidation.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.lblValidation.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblValidation.Name = "lblValidation";
            this.lblValidation.Size = new System.Drawing.Size(402, 46);
            this.lblValidation.TabIndex = 2;
            this.lblValidation.UseMnemonic = false;
            //
            // flpDetailsActions
            //
            this.flpDetailsActions.Controls.Add(this.btnTestConnection);
            this.flpDetailsActions.Controls.Add(this.btnMakeConnection);
            this.flpDetailsActions.Controls.Add(this.btnCancelTest);
            this.flpDetailsActions.Controls.Add(this.pbBusy);
            this.flpDetailsActions.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.flpDetailsActions.Name = "flpDetailsActions";
            this.flpDetailsActions.Padding = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.flpDetailsActions.Size = new System.Drawing.Size(402, 46);
            this.flpDetailsActions.TabIndex = 3;
            this.flpDetailsActions.WrapContents = false;
            //
            // btnTestConnection
            //
            this.btnTestConnection.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnTestConnection.MinimumSize = new System.Drawing.Size(0, 34);
            this.btnTestConnection.Name = "btnTestConnection";
            this.btnTestConnection.Size = new System.Drawing.Size(130, 34);
            this.btnTestConnection.TabIndex = 0;
            this.btnTestConnection.Text = "&Test Connection";
            this.btnTestConnection.Click += new System.EventHandler(this.BtnTestConnection_Click);
            //
            // btnMakeConnection
            //
            this.btnMakeConnection.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnMakeConnection.MinimumSize = new System.Drawing.Size(0, 34);
            this.btnMakeConnection.Name = "btnMakeConnection";
            this.btnMakeConnection.Size = new System.Drawing.Size(136, 34);
            this.btnMakeConnection.TabIndex = 1;
            this.btnMakeConnection.Text = "&Make Connection";
            this.btnMakeConnection.Click += new System.EventHandler(this.BtnMakeConnection_Click);
            //
            // btnCancelTest
            //
            this.btnCancelTest.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnCancelTest.MinimumSize = new System.Drawing.Size(0, 34);
            this.btnCancelTest.Name = "btnCancelTest";
            this.btnCancelTest.Size = new System.Drawing.Size(80, 34);
            this.btnCancelTest.TabIndex = 2;
            this.btnCancelTest.Text = "Cancel";
            this.btnCancelTest.Click += new System.EventHandler(this.BtnCancelTest_Click);
            this.btnCancelTest.Visible = false;
            //
            // pbBusy
            //
            this.pbBusy.Margin = new System.Windows.Forms.Padding(4, 13, 0, 0);
            this.pbBusy.MarqueeAnimationSpeed = 30;
            this.pbBusy.Name = "pbBusy";
            this.pbBusy.Size = new System.Drawing.Size(80, 8);
            this.pbBusy.Style = System.Windows.Forms.ProgressBarStyle.Marquee;
            this.pbBusy.TabIndex = 3;
            this.pbBusy.Visible = false;
            //
            // pnlDetailsHeader
            //
            this.pnlDetailsHeader.BackColor = System.Drawing.Color.White;
            this.pnlDetailsHeader.Controls.Add(this.lblDetailsTitle);
            this.pnlDetailsHeader.Controls.Add(this.badgeProduction);
            this.pnlDetailsHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlDetailsHeader.Name = "pnlDetailsHeader";
            this.pnlDetailsHeader.Size = new System.Drawing.Size(402, 34);
            this.pnlDetailsHeader.TabIndex = 0;
            //
            // lblDetailsTitle
            //
            this.lblDetailsTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblDetailsTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblDetailsTitle.Name = "lblDetailsTitle";
            this.lblDetailsTitle.Size = new System.Drawing.Size(290, 34);
            this.lblDetailsTitle.TabIndex = 0;
            this.lblDetailsTitle.Text = "Connection details";
            this.lblDetailsTitle.UseMnemonic = false;
            //
            // badgeProduction
            //
            this.badgeProduction.Dock = System.Windows.Forms.DockStyle.Right;
            this.badgeProduction.Kind = DatabaseBackupRestoreTool.UI.Models.BadgeKind.Danger;
            this.badgeProduction.Name = "badgeProduction";
            this.badgeProduction.TabIndex = 1;
            this.badgeProduction.Text = "PRODUCTION";
            this.badgeProduction.Visible = false;
            //
            // cardResult
            //
            this.cardResult.Controls.Add(this.txtResultDetails);
            this.cardResult.Controls.Add(this.flpResultActions);
            this.cardResult.Controls.Add(this.tlpResult);
            this.cardResult.Controls.Add(this.pnlResultHeader);
            this.cardResult.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardResult.Margin = new System.Windows.Forms.Padding(0);
            this.cardResult.Name = "cardResult";
            this.cardResult.Padding = new System.Windows.Forms.Padding(16, 12, 16, 10);
            this.cardResult.Size = new System.Drawing.Size(356, 609);
            this.cardResult.TabIndex = 3;
            //
            // txtResultDetails
            //
            this.txtResultDetails.BackColor = System.Drawing.Color.White;
            this.txtResultDetails.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtResultDetails.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtResultDetails.Font = new System.Drawing.Font("Consolas", 8.25F);
            this.txtResultDetails.Multiline = true;
            this.txtResultDetails.Name = "txtResultDetails";
            this.txtResultDetails.ReadOnly = true;
            this.txtResultDetails.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtResultDetails.Size = new System.Drawing.Size(324, 200);
            this.txtResultDetails.TabIndex = 2;
            //
            // flpResultActions
            //
            this.flpResultActions.Controls.Add(this.btnCopyDetails);
            this.flpResultActions.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.flpResultActions.Name = "flpResultActions";
            this.flpResultActions.Padding = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.flpResultActions.Size = new System.Drawing.Size(324, 42);
            this.flpResultActions.TabIndex = 3;
            //
            // btnCopyDetails
            //
            this.btnCopyDetails.Margin = new System.Windows.Forms.Padding(0);
            this.btnCopyDetails.Name = "btnCopyDetails";
            this.btnCopyDetails.Size = new System.Drawing.Size(110, 30);
            this.btnCopyDetails.TabIndex = 0;
            this.btnCopyDetails.Text = "Cop&y details";
            this.btnCopyDetails.Click += new System.EventHandler(this.BtnCopyDetails_Click);
            //
            // tlpResult
            //
            this.tlpResult.BackColor = System.Drawing.Color.White;
            this.tlpResult.ColumnCount = 2;
            this.tlpResult.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 104F));
            this.tlpResult.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpResult.Dock = System.Windows.Forms.DockStyle.Top;
            this.tlpResult.Margin = new System.Windows.Forms.Padding(0);
            this.tlpResult.Name = "tlpResult";
            this.tlpResult.Padding = new System.Windows.Forms.Padding(0, 0, 0, 8);
            this.tlpResult.RowCount = 1;
            this.tlpResult.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 24F));
            this.tlpResult.Size = new System.Drawing.Size(324, 290);
            this.tlpResult.TabIndex = 1;
            //
            // pnlResultHeader
            //
            this.pnlResultHeader.BackColor = System.Drawing.Color.White;
            this.pnlResultHeader.Controls.Add(this.lblResultTitle);
            this.pnlResultHeader.Controls.Add(this.badgeResult);
            this.pnlResultHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlResultHeader.Name = "pnlResultHeader";
            this.pnlResultHeader.Size = new System.Drawing.Size(324, 34);
            this.pnlResultHeader.TabIndex = 0;
            //
            // lblResultTitle
            //
            this.lblResultTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblResultTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblResultTitle.Name = "lblResultTitle";
            this.lblResultTitle.Size = new System.Drawing.Size(200, 34);
            this.lblResultTitle.TabIndex = 0;
            this.lblResultTitle.Text = "Test result";
            //
            // badgeResult
            //
            this.badgeResult.Dock = System.Windows.Forms.DockStyle.Right;
            this.badgeResult.Name = "badgeResult";
            this.badgeResult.TabIndex = 1;
            this.badgeResult.Text = "Not tested";
            //
            // errorProvider
            //
            this.errorProvider.BlinkStyle = System.Windows.Forms.ErrorBlinkStyle.NeverBlink;
            this.errorProvider.ContainerControl = this;
            //
            // DatabaseConnectionForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.ClientSize = new System.Drawing.Size(1108, 727);
            this.Controls.Add(this.tlpRoot);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "DatabaseConnectionForm";
            this.Text = "Database Connections";
            this.Load += new System.EventHandler(this.DatabaseConnectionForm_Load);
            ((System.ComponentModel.ISupportInitialize)(this.numConnectTimeout)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.errorProvider)).EndInit();
            this.pnlResultHeader.ResumeLayout(false);
            this.flpResultActions.ResumeLayout(false);
            this.cardResult.ResumeLayout(false);
            this.cardResult.PerformLayout();
            this.pnlDetailsHeader.ResumeLayout(false);
            this.flpDetailsActions.ResumeLayout(false);
            this.flpDetailsActions.PerformLayout();
            this.pnlDatabase.ResumeLayout(false);
            this.pnlDatabase.PerformLayout();
            this.pnlInstancePort.ResumeLayout(false);
            this.pnlInstancePort.PerformLayout();
            this.tlpFields.ResumeLayout(false);
            this.tlpFields.PerformLayout();
            this.cardDetails.ResumeLayout(false);
            this.flpProfileActions.ResumeLayout(false);
            this.cardProfiles.ResumeLayout(false);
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
        private System.Windows.Forms.Button btnDisconnect;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardProfiles;
        private System.Windows.Forms.ListBox lstProfiles;
        private System.Windows.Forms.Label lblProfilesMessage;
        private System.Windows.Forms.FlowLayoutPanel flpProfileActions;
        private System.Windows.Forms.Button btnNewProfile;
        private System.Windows.Forms.Button btnConnectProfile;
        private System.Windows.Forms.Button btnDeleteProfile;
        private System.Windows.Forms.Label lblProfilesTitle;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardDetails;
        private System.Windows.Forms.TableLayoutPanel tlpFields;
        private System.Windows.Forms.Label lblValidation;
        private System.Windows.Forms.FlowLayoutPanel flpDetailsActions;
        private System.Windows.Forms.Button btnTestConnection;
        private System.Windows.Forms.Button btnMakeConnection;
        private System.Windows.Forms.Button btnCancelTest;
        private System.Windows.Forms.ProgressBar pbBusy;
        private System.Windows.Forms.Panel pnlDetailsHeader;
        private System.Windows.Forms.Label lblDetailsTitle;
        private DatabaseBackupRestoreTool.UI.Controls.StatusBadge badgeProduction;
        private System.Windows.Forms.Label lblProfileName;
        private System.Windows.Forms.TextBox txtProfileName;
        private System.Windows.Forms.Label lblEnvironment;
        private System.Windows.Forms.ComboBox cboEnvironment;
        private System.Windows.Forms.Label lblServer;
        private System.Windows.Forms.TextBox txtServer;
        private System.Windows.Forms.Label lblInstance;
        private System.Windows.Forms.Panel pnlInstancePort;
        private System.Windows.Forms.Label lblDatabase;
        private System.Windows.Forms.Panel pnlDatabase;
        private System.Windows.Forms.Label lblAuthentication;
        private System.Windows.Forms.ComboBox cboAuthentication;
        private System.Windows.Forms.Label lblUserName;
        private System.Windows.Forms.TextBox txtUserName;
        private System.Windows.Forms.Label lblPassword;
        private System.Windows.Forms.TextBox txtPassword;
        private System.Windows.Forms.CheckBox chkRememberPassword;
        private System.Windows.Forms.Label lblAdvanced;
        private System.Windows.Forms.Label lblEncrypt;
        private System.Windows.Forms.ComboBox cboEncrypt;
        private System.Windows.Forms.CheckBox chkTrustServerCertificate;
        private System.Windows.Forms.Label lblTimeout;
        private System.Windows.Forms.NumericUpDown numConnectTimeout;
        private System.Windows.Forms.Label lblIntent;
        private System.Windows.Forms.ComboBox cboApplicationIntent;
        private System.Windows.Forms.CheckBox chkMultiSubnetFailover;
        private System.Windows.Forms.TextBox txtInstance;
        private System.Windows.Forms.Label lblPort;
        private System.Windows.Forms.TextBox txtPort;
        private System.Windows.Forms.ComboBox cboDatabase;
        private System.Windows.Forms.Button btnListDatabases;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardResult;
        private System.Windows.Forms.TextBox txtResultDetails;
        private System.Windows.Forms.FlowLayoutPanel flpResultActions;
        private System.Windows.Forms.Button btnCopyDetails;
        private System.Windows.Forms.TableLayoutPanel tlpResult;
        private System.Windows.Forms.Panel pnlResultHeader;
        private System.Windows.Forms.Label lblResultTitle;
        private DatabaseBackupRestoreTool.UI.Controls.StatusBadge badgeResult;
        private System.Windows.Forms.ErrorProvider errorProvider;
        private System.Windows.Forms.ToolTip toolTip;
    }
}
