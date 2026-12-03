namespace DatabaseBackupRestoreTool.UI.Forms
{
    partial class DatabaseBackupForm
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
            this.cardNew = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpForm = new System.Windows.Forms.TableLayoutPanel();
            this.lblNewTitle = new System.Windows.Forms.Label();
            this.lblDatabase = new System.Windows.Forms.Label();
            this.cboDatabase = new System.Windows.Forms.ComboBox();
            this.lblDbInfo = new System.Windows.Forms.Label();
            this.lblType = new System.Windows.Forms.Label();
            this.flpTypes = new System.Windows.Forms.FlowLayoutPanel();
            this.rbFull = new System.Windows.Forms.RadioButton();
            this.rbDifferential = new System.Windows.Forms.RadioButton();
            this.rbLog = new System.Windows.Forms.RadioButton();
            this.lblTypeHint = new System.Windows.Forms.Label();
            this.lblOptions = new System.Windows.Forms.Label();
            this.flpOptions = new System.Windows.Forms.FlowLayoutPanel();
            this.chkCopyOnly = new System.Windows.Forms.CheckBox();
            this.chkCompression = new System.Windows.Forms.CheckBox();
            this.chkChecksum = new System.Windows.Forms.CheckBox();
            this.chkVerify = new System.Windows.Forms.CheckBox();
            this.lblFolder = new System.Windows.Forms.Label();
            this.tlpFolder = new System.Windows.Forms.TableLayoutPanel();
            this.txtFolder = new System.Windows.Forms.TextBox();
            this.btnDefaultFolder = new System.Windows.Forms.Button();
            this.btnBrowse = new System.Windows.Forms.Button();
            this.lblFileName = new System.Windows.Forms.Label();
            this.tlpFile = new System.Windows.Forms.TableLayoutPanel();
            this.txtFileName = new System.Windows.Forms.TextBox();
            this.btnNewName = new System.Windows.Forms.Button();
            this.lblPathCaption = new System.Windows.Forms.Label();
            this.txtFullPath = new System.Windows.Forms.TextBox();
            this.rtbChecks = new System.Windows.Forms.RichTextBox();
            this.chkBackupBeforeExecution = new System.Windows.Forms.CheckBox();
            this.flpStart = new System.Windows.Forms.FlowLayoutPanel();
            this.btnStart = new System.Windows.Forms.Button();
            this.btnCancel = new System.Windows.Forms.Button();
            this.pbBackup = new System.Windows.Forms.ProgressBar();
            this.lblProgress = new System.Windows.Forms.Label();
            this.tlpRight = new System.Windows.Forms.TableLayoutPanel();
            this.cardHistory = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.dgvHistory = new System.Windows.Forms.DataGridView();
            this.colFinished = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colType = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colSize = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colVerified = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colFile = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colBy = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.lblHistoryNote = new System.Windows.Forms.Label();
            this.pnlHistoryHeader = new System.Windows.Forms.Panel();
            this.lblHistoryTitle = new System.Windows.Forms.Label();
            this.flpHistoryActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnRefreshHistory = new System.Windows.Forms.Button();
            this.btnCopyPath = new System.Windows.Forms.Button();
            this.cardLog = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.rtbLog = new System.Windows.Forms.RichTextBox();
            this.lblLogTitle = new System.Windows.Forms.Label();
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.checkTimer = new System.Windows.Forms.Timer(this.components);
            this.tlpRoot.SuspendLayout();
            this.cardBanner.SuspendLayout();
            this.tlpBanner.SuspendLayout();
            this.pnlBannerText.SuspendLayout();
            this.flpBannerActions.SuspendLayout();
            this.tlpMain.SuspendLayout();
            this.cardNew.SuspendLayout();
            this.tlpForm.SuspendLayout();
            this.flpTypes.SuspendLayout();
            this.flpOptions.SuspendLayout();
            this.tlpFolder.SuspendLayout();
            this.tlpFile.SuspendLayout();
            this.flpStart.SuspendLayout();
            this.tlpRight.SuspendLayout();
            this.cardHistory.SuspendLayout();
            this.pnlHistoryHeader.SuspendLayout();
            this.flpHistoryActions.SuspendLayout();
            this.cardLog.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvHistory)).BeginInit();
            this.SuspendLayout();
            //
            // tlpRoot
            //
            this.tlpRoot.ColumnCount = 1;
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRoot.Controls.Add(this.cardBanner, 0, 0);
            this.tlpRoot.Controls.Add(this.tlpMain, 0, 1);
            this.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpRoot.Name = "tlpRoot";
            this.tlpRoot.Padding = new System.Windows.Forms.Padding(24, 16, 24, 20);
            this.tlpRoot.RowCount = 2;
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 78F));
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
            this.tlpBanner.Controls.Add(this.badgeTarget, 0, 0);
            this.tlpBanner.Controls.Add(this.pnlBannerText, 1, 0);
            this.tlpBanner.Controls.Add(this.flpBannerActions, 2, 0);
            this.tlpBanner.Dock = System.Windows.Forms.DockStyle.Fill;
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
            this.lblBannerDetail.Size = new System.Drawing.Size(700, 28);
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
            this.flpBannerActions.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.flpBannerActions.AutoSize = true;
            this.flpBannerActions.Margin = new System.Windows.Forms.Padding(0);
            this.flpBannerActions.Name = "flpBannerActions";
            this.flpBannerActions.Size = new System.Drawing.Size(130, 36);
            this.flpBannerActions.TabIndex = 2;
            this.flpBannerActions.WrapContents = false;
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
            this.tlpMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 44F));
            this.tlpMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 56F));
            this.tlpMain.Controls.Add(this.cardNew, 0, 0);
            this.tlpMain.Controls.Add(this.tlpRight, 1, 0);
            this.tlpMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpMain.Margin = new System.Windows.Forms.Padding(0);
            this.tlpMain.Name = "tlpMain";
            this.tlpMain.RowCount = 1;
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpMain.Size = new System.Drawing.Size(1060, 646);
            this.tlpMain.TabIndex = 1;
            //
            // cardNew
            //
            this.cardNew.Controls.Add(this.tlpForm);
            this.cardNew.Controls.Add(this.lblNewTitle);
            this.cardNew.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardNew.Margin = new System.Windows.Forms.Padding(0, 0, 12, 0);
            this.cardNew.Name = "cardNew";
            this.cardNew.Padding = new System.Windows.Forms.Padding(16, 10, 16, 10);
            this.cardNew.Size = new System.Drawing.Size(486, 646);
            this.cardNew.TabIndex = 0;
            //
            // tlpForm
            //
            this.tlpForm.BackColor = System.Drawing.Color.White;
            this.tlpForm.ColumnCount = 2;
            this.tlpForm.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 112F));
            this.tlpForm.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpForm.Controls.Add(this.lblDatabase, 0, 0);
            this.tlpForm.Controls.Add(this.cboDatabase, 1, 0);
            this.tlpForm.Controls.Add(this.lblDbInfo, 0, 1);
            this.tlpForm.SetColumnSpan(this.lblDbInfo, 2);
            this.tlpForm.Controls.Add(this.lblType, 0, 2);
            this.tlpForm.Controls.Add(this.flpTypes, 1, 2);
            this.tlpForm.Controls.Add(this.lblTypeHint, 0, 3);
            this.tlpForm.SetColumnSpan(this.lblTypeHint, 2);
            this.tlpForm.Controls.Add(this.lblOptions, 0, 4);
            this.tlpForm.Controls.Add(this.flpOptions, 1, 4);
            this.tlpForm.Controls.Add(this.lblFolder, 0, 5);
            this.tlpForm.Controls.Add(this.tlpFolder, 1, 5);
            this.tlpForm.Controls.Add(this.lblFileName, 0, 6);
            this.tlpForm.Controls.Add(this.tlpFile, 1, 6);
            this.tlpForm.Controls.Add(this.lblPathCaption, 0, 7);
            this.tlpForm.Controls.Add(this.txtFullPath, 1, 7);
            this.tlpForm.Controls.Add(this.rtbChecks, 0, 8);
            this.tlpForm.SetColumnSpan(this.rtbChecks, 2);
            this.tlpForm.Controls.Add(this.chkBackupBeforeExecution, 0, 9);
            this.tlpForm.SetColumnSpan(this.chkBackupBeforeExecution, 2);
            this.tlpForm.Controls.Add(this.flpStart, 0, 10);
            this.tlpForm.SetColumnSpan(this.flpStart, 2);
            this.tlpForm.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpForm.Name = "tlpForm";
            this.tlpForm.RowCount = 11;
            this.tlpForm.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.tlpForm.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this.tlpForm.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpForm.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.tlpForm.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 52F));
            this.tlpForm.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.tlpForm.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.tlpForm.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 28F));
            this.tlpForm.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpForm.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 44F));
            this.tlpForm.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 44F));
            this.tlpForm.Size = new System.Drawing.Size(454, 596);
            this.tlpForm.TabIndex = 1;
            //
            // lblNewTitle
            //
            this.lblNewTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblNewTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblNewTitle.Name = "lblNewTitle";
            this.lblNewTitle.Size = new System.Drawing.Size(454, 30);
            this.lblNewTitle.TabIndex = 0;
            this.lblNewTitle.Text = "New backup";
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
            this.cboDatabase.Size = new System.Drawing.Size(330, 23);
            this.cboDatabase.TabIndex = 1;
            this.cboDatabase.SelectionChangeCommitted += new System.EventHandler(this.CboDatabase_SelectionChangeCommitted);
            //
            // lblDbInfo
            //
            this.lblDbInfo.AutoEllipsis = true;
            this.lblDbInfo.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblDbInfo.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblDbInfo.Name = "lblDbInfo";
            this.lblDbInfo.Padding = new System.Windows.Forms.Padding(112, 0, 0, 0);
            this.lblDbInfo.Size = new System.Drawing.Size(454, 36);
            this.lblDbInfo.TabIndex = 2;
            this.lblDbInfo.UseMnemonic = false;
            //
            // lblType
            //
            this.lblType.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblType.AutoSize = true;
            this.lblType.Name = "lblType";
            this.lblType.TabIndex = 3;
            this.lblType.Text = "Backup type";
            //
            // flpTypes
            //
            this.flpTypes.Controls.Add(this.rbFull);
            this.flpTypes.Controls.Add(this.rbDifferential);
            this.flpTypes.Controls.Add(this.rbLog);
            this.flpTypes.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpTypes.Margin = new System.Windows.Forms.Padding(0);
            this.flpTypes.Name = "flpTypes";
            this.flpTypes.Size = new System.Drawing.Size(342, 30);
            this.flpTypes.TabIndex = 4;
            this.flpTypes.WrapContents = false;
            //
            // rbFull
            //
            this.rbFull.AutoSize = true;
            this.rbFull.Margin = new System.Windows.Forms.Padding(0, 4, 14, 0);
            this.rbFull.Name = "rbFull";
            this.rbFull.TabIndex = 0;
            this.rbFull.Text = "&Full";
            this.rbFull.UseVisualStyleBackColor = true;
            this.rbFull.CheckedChanged += new System.EventHandler(this.Type_CheckedChanged);
            //
            // rbDifferential
            //
            this.rbDifferential.AutoSize = true;
            this.rbDifferential.Margin = new System.Windows.Forms.Padding(0, 4, 14, 0);
            this.rbDifferential.Name = "rbDifferential";
            this.rbDifferential.TabIndex = 1;
            this.rbDifferential.Text = "D&ifferential";
            this.rbDifferential.UseVisualStyleBackColor = true;
            this.rbDifferential.CheckedChanged += new System.EventHandler(this.Type_CheckedChanged);
            //
            // rbLog
            //
            this.rbLog.AutoSize = true;
            this.rbLog.Margin = new System.Windows.Forms.Padding(0, 4, 14, 0);
            this.rbLog.Name = "rbLog";
            this.rbLog.TabIndex = 2;
            this.rbLog.Text = "Transaction &log";
            this.rbLog.UseVisualStyleBackColor = true;
            this.rbLog.CheckedChanged += new System.EventHandler(this.Type_CheckedChanged);
            //
            // lblTypeHint
            //
            this.lblTypeHint.AutoEllipsis = true;
            this.lblTypeHint.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblTypeHint.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblTypeHint.Name = "lblTypeHint";
            this.lblTypeHint.Padding = new System.Windows.Forms.Padding(112, 0, 0, 0);
            this.lblTypeHint.Size = new System.Drawing.Size(454, 34);
            this.lblTypeHint.TabIndex = 5;
            this.lblTypeHint.UseMnemonic = false;
            //
            // lblOptions
            //
            this.lblOptions.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblOptions.AutoSize = true;
            this.lblOptions.Name = "lblOptions";
            this.lblOptions.TabIndex = 6;
            this.lblOptions.Text = "Options";
            //
            // flpOptions
            //
            this.flpOptions.Controls.Add(this.chkCopyOnly);
            this.flpOptions.Controls.Add(this.chkCompression);
            this.flpOptions.Controls.Add(this.chkChecksum);
            this.flpOptions.Controls.Add(this.chkVerify);
            this.flpOptions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpOptions.Margin = new System.Windows.Forms.Padding(0);
            this.flpOptions.Name = "flpOptions";
            this.flpOptions.Size = new System.Drawing.Size(342, 52);
            this.flpOptions.TabIndex = 7;
            //
            // chkCopyOnly
            //
            this.chkCopyOnly.AutoSize = true;
            this.chkCopyOnly.Margin = new System.Windows.Forms.Padding(0, 4, 14, 0);
            this.chkCopyOnly.Name = "chkCopyOnly";
            this.chkCopyOnly.TabIndex = 0;
            this.chkCopyOnly.Text = "C&opy-only";
            this.chkCopyOnly.UseVisualStyleBackColor = true;
            this.chkCopyOnly.CheckedChanged += new System.EventHandler(this.Option_Changed);
            //
            // chkCompression
            //
            this.chkCompression.AutoSize = true;
            this.chkCompression.Margin = new System.Windows.Forms.Padding(0, 4, 14, 0);
            this.chkCompression.Name = "chkCompression";
            this.chkCompression.TabIndex = 1;
            this.chkCompression.Text = "Co&mpression";
            this.chkCompression.UseVisualStyleBackColor = true;
            this.chkCompression.CheckedChanged += new System.EventHandler(this.Option_Changed);
            //
            // chkChecksum
            //
            this.chkChecksum.AutoSize = true;
            this.chkChecksum.Margin = new System.Windows.Forms.Padding(0, 4, 14, 0);
            this.chkChecksum.Name = "chkChecksum";
            this.chkChecksum.TabIndex = 2;
            this.chkChecksum.Text = "C&hecksum";
            this.chkChecksum.UseVisualStyleBackColor = true;
            this.chkChecksum.Checked = true;
            this.chkChecksum.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkChecksum.CheckedChanged += new System.EventHandler(this.Option_Changed);
            //
            // chkVerify
            //
            this.chkVerify.AutoSize = true;
            this.chkVerify.Margin = new System.Windows.Forms.Padding(0, 4, 14, 0);
            this.chkVerify.Name = "chkVerify";
            this.chkVerify.TabIndex = 3;
            this.chkVerify.Text = "&Verify";
            this.chkVerify.UseVisualStyleBackColor = true;
            this.chkVerify.Checked = true;
            this.chkVerify.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkVerify.CheckedChanged += new System.EventHandler(this.Option_Changed);
            //
            // lblFolder
            //
            this.lblFolder.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblFolder.AutoSize = true;
            this.lblFolder.Name = "lblFolder";
            this.lblFolder.TabIndex = 8;
            this.lblFolder.Text = "Folder on server";
            //
            // tlpFolder
            //
            this.tlpFolder.ColumnCount = 3;
            this.tlpFolder.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFolder.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpFolder.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpFolder.Controls.Add(this.txtFolder, 0, 0);
            this.tlpFolder.Controls.Add(this.btnDefaultFolder, 1, 0);
            this.tlpFolder.Controls.Add(this.btnBrowse, 2, 0);
            this.tlpFolder.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpFolder.Margin = new System.Windows.Forms.Padding(0);
            this.tlpFolder.Name = "tlpFolder";
            this.tlpFolder.RowCount = 1;
            this.tlpFolder.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFolder.Size = new System.Drawing.Size(342, 34);
            this.tlpFolder.TabIndex = 9;
            //
            // tlpFile
            //
            this.tlpFile.ColumnCount = 2;
            this.tlpFile.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFile.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpFile.Controls.Add(this.txtFileName, 0, 0);
            this.tlpFile.Controls.Add(this.btnNewName, 1, 0);
            this.tlpFile.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpFile.Margin = new System.Windows.Forms.Padding(0);
            this.tlpFile.Name = "tlpFile";
            this.tlpFile.RowCount = 1;
            this.tlpFile.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFile.Size = new System.Drawing.Size(342, 34);
            this.tlpFile.TabIndex = 11;
            //
            // txtFolder
            //
            this.txtFolder.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.txtFolder.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.txtFolder.MaxLength = 260;
            this.txtFolder.Name = "txtFolder";
            this.txtFolder.Size = new System.Drawing.Size(200, 23);
            this.txtFolder.TabIndex = 0;
            this.txtFolder.TextChanged += new System.EventHandler(this.Destination_TextChanged);
            //
            // txtFileName
            //
            this.txtFileName.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.txtFileName.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.txtFileName.MaxLength = 128;
            this.txtFileName.Name = "txtFileName";
            this.txtFileName.Size = new System.Drawing.Size(200, 23);
            this.txtFileName.TabIndex = 0;
            this.txtFileName.TextChanged += new System.EventHandler(this.Destination_TextChanged);
            //
            // btnDefaultFolder
            //
            this.btnDefaultFolder.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnDefaultFolder.Name = "btnDefaultFolder";
            this.btnDefaultFolder.Size = new System.Drawing.Size(70, 28);
            this.btnDefaultFolder.TabIndex = 1;
            this.btnDefaultFolder.Text = "D&efault";
            this.btnDefaultFolder.Click += new System.EventHandler(this.BtnDefaultFolder_Click);
            //
            // btnBrowse
            //
            this.btnBrowse.Margin = new System.Windows.Forms.Padding(0);
            this.btnBrowse.Name = "btnBrowse";
            this.btnBrowse.Size = new System.Drawing.Size(80, 28);
            this.btnBrowse.TabIndex = 2;
            this.btnBrowse.Text = "&Browse...";
            this.btnBrowse.Click += new System.EventHandler(this.BtnBrowse_Click);
            //
            // lblFileName
            //
            this.lblFileName.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblFileName.AutoSize = true;
            this.lblFileName.Name = "lblFileName";
            this.lblFileName.TabIndex = 10;
            this.lblFileName.Text = "File name";
            //
            // btnNewName
            //
            this.btnNewName.Margin = new System.Windows.Forms.Padding(0);
            this.btnNewName.Name = "btnNewName";
            this.btnNewName.Size = new System.Drawing.Size(86, 28);
            this.btnNewName.TabIndex = 1;
            this.btnNewName.Text = "&New name";
            this.btnNewName.Click += new System.EventHandler(this.BtnNewName_Click);
            //
            // lblPathCaption
            //
            this.lblPathCaption.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblPathCaption.AutoSize = true;
            this.lblPathCaption.Name = "lblPathCaption";
            this.lblPathCaption.TabIndex = 12;
            this.lblPathCaption.Text = "Full path";
            //
            // txtFullPath
            //
            this.txtFullPath.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.txtFullPath.BackColor = System.Drawing.Color.White;
            this.txtFullPath.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.txtFullPath.Name = "txtFullPath";
            this.txtFullPath.ReadOnly = true;
            this.txtFullPath.Size = new System.Drawing.Size(342, 16);
            this.txtFullPath.TabIndex = 13;
            this.txtFullPath.TabStop = false;
            this.txtFullPath.Text = "-";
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
            this.rtbChecks.Size = new System.Drawing.Size(454, 150);
            this.rtbChecks.TabIndex = 14;
            this.rtbChecks.TabStop = false;
            this.rtbChecks.Text = "";
            //
            // chkBackupBeforeExecution
            //
            this.chkBackupBeforeExecution.AutoSize = true;
            this.chkBackupBeforeExecution.Margin = new System.Windows.Forms.Padding(0, 10, 0, 0);
            this.chkBackupBeforeExecution.Name = "chkBackupBeforeExecution";
            this.chkBackupBeforeExecution.TabIndex = 15;
            this.chkBackupBeforeExecution.Text = "&Automatically create a backup before SQL execution";
            this.chkBackupBeforeExecution.UseVisualStyleBackColor = true;
            this.chkBackupBeforeExecution.CheckedChanged += new System.EventHandler(this.ChkBackupBeforeExecution_CheckedChanged);
            //
            // flpStart
            //
            this.flpStart.Controls.Add(this.btnStart);
            this.flpStart.Controls.Add(this.btnCancel);
            this.flpStart.Controls.Add(this.pbBackup);
            this.flpStart.Controls.Add(this.lblProgress);
            this.flpStart.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpStart.Margin = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.flpStart.Name = "flpStart";
            this.flpStart.Size = new System.Drawing.Size(454, 38);
            this.flpStart.TabIndex = 16;
            this.flpStart.WrapContents = false;
            //
            // btnStart
            //
            this.btnStart.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnStart.Name = "btnStart";
            this.btnStart.Size = new System.Drawing.Size(124, 34);
            this.btnStart.TabIndex = 0;
            this.btnStart.Text = "&Start Backup";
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
            // pbBackup
            //
            this.pbBackup.Margin = new System.Windows.Forms.Padding(6, 6, 6, 0);
            this.pbBackup.Name = "pbBackup";
            this.pbBackup.Size = new System.Drawing.Size(140, 22);
            this.pbBackup.TabIndex = 2;
            this.pbBackup.Visible = false;
            //
            // lblProgress
            //
            this.lblProgress.AutoSize = true;
            this.lblProgress.Margin = new System.Windows.Forms.Padding(0, 9, 0, 0);
            this.lblProgress.Name = "lblProgress";
            this.lblProgress.TabIndex = 3;
            this.lblProgress.UseMnemonic = false;
            //
            // tlpRight
            //
            this.tlpRight.ColumnCount = 1;
            this.tlpRight.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRight.Controls.Add(this.cardHistory, 0, 0);
            this.tlpRight.Controls.Add(this.cardLog, 0, 1);
            this.tlpRight.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpRight.Margin = new System.Windows.Forms.Padding(0);
            this.tlpRight.Name = "tlpRight";
            this.tlpRight.RowCount = 2;
            this.tlpRight.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 58F));
            this.tlpRight.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 42F));
            this.tlpRight.Size = new System.Drawing.Size(562, 646);
            this.tlpRight.TabIndex = 1;
            //
            // cardHistory
            //
            this.cardHistory.Controls.Add(this.dgvHistory);
            this.cardHistory.Controls.Add(this.lblHistoryNote);
            this.cardHistory.Controls.Add(this.pnlHistoryHeader);
            this.cardHistory.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardHistory.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this.cardHistory.Name = "cardHistory";
            this.cardHistory.Padding = new System.Windows.Forms.Padding(16, 10, 16, 8);
            this.cardHistory.Size = new System.Drawing.Size(562, 362);
            this.cardHistory.TabIndex = 0;
            //
            // dgvHistory
            //
            this.dgvHistory.AllowUserToAddRows = false;
            this.dgvHistory.AllowUserToDeleteRows = false;
            this.dgvHistory.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvHistory.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colFinished,
            this.colType,
            this.colSize,
            this.colVerified,
            this.colFile,
            this.colBy});
            this.dgvHistory.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvHistory.Name = "dgvHistory";
            this.dgvHistory.ReadOnly = true;
            this.dgvHistory.RowHeadersVisible = false;
            this.dgvHistory.Size = new System.Drawing.Size(530, 270);
            this.dgvHistory.TabIndex = 1;
            this.dgvHistory.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.DgvHistory_CellFormatting);
            this.dgvHistory.SelectionChanged += new System.EventHandler(this.DgvHistory_SelectionChanged);
            //
            // colFinished
            //
            this.colFinished.HeaderText = "Finished";
            this.colFinished.Name = "colFinished";
            this.colFinished.ReadOnly = true;
            this.colFinished.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colFinished.Width = 110;
            //
            // colType
            //
            this.colType.HeaderText = "Type";
            this.colType.Name = "colType";
            this.colType.ReadOnly = true;
            this.colType.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colType.Width = 104;
            //
            // colSize
            //
            this.colSize.HeaderText = "Size";
            this.colSize.Name = "colSize";
            this.colSize.ReadOnly = true;
            this.colSize.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colSize.Width = 76;
            //
            // colVerified
            //
            this.colVerified.HeaderText = "Verified";
            this.colVerified.Name = "colVerified";
            this.colVerified.ReadOnly = true;
            this.colVerified.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colVerified.Width = 64;
            //
            // colFile
            //
            this.colFile.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colFile.FillWeight = 100F;
            this.colFile.MinimumWidth = 110;
            this.colFile.HeaderText = "File (on the SQL Server computer)";
            this.colFile.Name = "colFile";
            this.colFile.ReadOnly = true;
            this.colFile.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colBy
            //
            this.colBy.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colBy.FillWeight = 40F;
            this.colBy.MinimumWidth = 60;
            this.colBy.HeaderText = "By";
            this.colBy.Name = "colBy";
            this.colBy.ReadOnly = true;
            this.colBy.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            rightAligned.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            this.colSize.DefaultCellStyle = rightAligned;
            //
            // lblHistoryNote
            //
            this.lblHistoryNote.AutoEllipsis = true;
            this.lblHistoryNote.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.lblHistoryNote.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblHistoryNote.Name = "lblHistoryNote";
            this.lblHistoryNote.Size = new System.Drawing.Size(530, 22);
            this.lblHistoryNote.TabIndex = 2;
            this.lblHistoryNote.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblHistoryNote.UseMnemonic = false;
            //
            // pnlHistoryHeader
            //
            this.pnlHistoryHeader.BackColor = System.Drawing.Color.White;
            this.pnlHistoryHeader.Controls.Add(this.lblHistoryTitle);
            this.pnlHistoryHeader.Controls.Add(this.flpHistoryActions);
            this.pnlHistoryHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHistoryHeader.Name = "pnlHistoryHeader";
            this.pnlHistoryHeader.Size = new System.Drawing.Size(530, 38);
            this.pnlHistoryHeader.TabIndex = 0;
            //
            // lblHistoryTitle
            //
            this.lblHistoryTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblHistoryTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblHistoryTitle.Name = "lblHistoryTitle";
            this.lblHistoryTitle.Size = new System.Drawing.Size(300, 38);
            this.lblHistoryTitle.TabIndex = 0;
            this.lblHistoryTitle.Text = "Existing backups";
            this.lblHistoryTitle.UseMnemonic = false;
            //
            // flpHistoryActions
            //
            this.flpHistoryActions.Controls.Add(this.btnRefreshHistory);
            this.flpHistoryActions.Controls.Add(this.btnCopyPath);
            this.flpHistoryActions.AutoSize = true;
            this.flpHistoryActions.Dock = System.Windows.Forms.DockStyle.Right;
            this.flpHistoryActions.Name = "flpHistoryActions";
            this.flpHistoryActions.Size = new System.Drawing.Size(200, 38);
            this.flpHistoryActions.TabIndex = 1;
            this.flpHistoryActions.WrapContents = false;
            //
            // btnRefreshHistory
            //
            this.btnRefreshHistory.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnRefreshHistory.Name = "btnRefreshHistory";
            this.btnRefreshHistory.Size = new System.Drawing.Size(80, 30);
            this.btnRefreshHistory.TabIndex = 0;
            this.btnRefreshHistory.Text = "Re&load";
            this.btnRefreshHistory.Click += new System.EventHandler(this.BtnRefreshHistory_Click);
            //
            // btnCopyPath
            //
            this.btnCopyPath.Margin = new System.Windows.Forms.Padding(0);
            this.btnCopyPath.Name = "btnCopyPath";
            this.btnCopyPath.Size = new System.Drawing.Size(96, 30);
            this.btnCopyPath.TabIndex = 1;
            this.btnCopyPath.Text = "Co&py path";
            this.btnCopyPath.Click += new System.EventHandler(this.BtnCopyPath_Click);
            //
            // cardLog
            //
            this.cardLog.Controls.Add(this.rtbLog);
            this.cardLog.Controls.Add(this.lblLogTitle);
            this.cardLog.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardLog.Margin = new System.Windows.Forms.Padding(0);
            this.cardLog.Name = "cardLog";
            this.cardLog.Padding = new System.Windows.Forms.Padding(16, 10, 16, 10);
            this.cardLog.Size = new System.Drawing.Size(562, 272);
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
            this.rtbLog.Size = new System.Drawing.Size(530, 222);
            this.rtbLog.TabIndex = 1;
            this.rtbLog.Text = "";
            //
            // lblLogTitle
            //
            this.lblLogTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblLogTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblLogTitle.Name = "lblLogTitle";
            this.lblLogTitle.Size = new System.Drawing.Size(530, 30);
            this.lblLogTitle.TabIndex = 0;
            this.lblLogTitle.Text = "Backup log";
            //
            // checkTimer
            //
            this.checkTimer.Interval = 700;
            this.checkTimer.Tick += new System.EventHandler(this.CheckTimer_Tick);
            //
            // DatabaseBackupForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.ClientSize = new System.Drawing.Size(1108, 760);
            this.Controls.Add(this.tlpRoot);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "DatabaseBackupForm";
            this.Text = "Database Backup";
            ((System.ComponentModel.ISupportInitialize)(this.dgvHistory)).EndInit();
            this.cardLog.ResumeLayout(false);
            this.cardLog.PerformLayout();
            this.flpHistoryActions.ResumeLayout(false);
            this.flpHistoryActions.PerformLayout();
            this.pnlHistoryHeader.ResumeLayout(false);
            this.pnlHistoryHeader.PerformLayout();
            this.cardHistory.ResumeLayout(false);
            this.cardHistory.PerformLayout();
            this.tlpRight.ResumeLayout(false);
            this.tlpRight.PerformLayout();
            this.flpStart.ResumeLayout(false);
            this.flpStart.PerformLayout();
            this.tlpFile.ResumeLayout(false);
            this.tlpFile.PerformLayout();
            this.tlpFolder.ResumeLayout(false);
            this.tlpFolder.PerformLayout();
            this.flpOptions.ResumeLayout(false);
            this.flpOptions.PerformLayout();
            this.flpTypes.ResumeLayout(false);
            this.flpTypes.PerformLayout();
            this.tlpForm.ResumeLayout(false);
            this.tlpForm.PerformLayout();
            this.cardNew.ResumeLayout(false);
            this.cardNew.PerformLayout();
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
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardNew;
        private System.Windows.Forms.TableLayoutPanel tlpForm;
        private System.Windows.Forms.Label lblNewTitle;
        private System.Windows.Forms.Label lblDatabase;
        private System.Windows.Forms.ComboBox cboDatabase;
        private System.Windows.Forms.Label lblDbInfo;
        private System.Windows.Forms.Label lblType;
        private System.Windows.Forms.FlowLayoutPanel flpTypes;
        private System.Windows.Forms.RadioButton rbFull;
        private System.Windows.Forms.RadioButton rbDifferential;
        private System.Windows.Forms.RadioButton rbLog;
        private System.Windows.Forms.Label lblTypeHint;
        private System.Windows.Forms.Label lblOptions;
        private System.Windows.Forms.FlowLayoutPanel flpOptions;
        private System.Windows.Forms.CheckBox chkCopyOnly;
        private System.Windows.Forms.CheckBox chkCompression;
        private System.Windows.Forms.CheckBox chkChecksum;
        private System.Windows.Forms.CheckBox chkVerify;
        private System.Windows.Forms.Label lblFolder;
        private System.Windows.Forms.TableLayoutPanel tlpFolder;
        private System.Windows.Forms.TextBox txtFolder;
        private System.Windows.Forms.Button btnDefaultFolder;
        private System.Windows.Forms.Button btnBrowse;
        private System.Windows.Forms.Label lblFileName;
        private System.Windows.Forms.TableLayoutPanel tlpFile;
        private System.Windows.Forms.TextBox txtFileName;
        private System.Windows.Forms.Button btnNewName;
        private System.Windows.Forms.Label lblPathCaption;
        private System.Windows.Forms.TextBox txtFullPath;
        private System.Windows.Forms.RichTextBox rtbChecks;
        private System.Windows.Forms.CheckBox chkBackupBeforeExecution;
        private System.Windows.Forms.FlowLayoutPanel flpStart;
        private System.Windows.Forms.Button btnStart;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.ProgressBar pbBackup;
        private System.Windows.Forms.Label lblProgress;
        private System.Windows.Forms.TableLayoutPanel tlpRight;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardHistory;
        private System.Windows.Forms.DataGridView dgvHistory;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFinished;
        private System.Windows.Forms.DataGridViewTextBoxColumn colType;
        private System.Windows.Forms.DataGridViewTextBoxColumn colSize;
        private System.Windows.Forms.DataGridViewTextBoxColumn colVerified;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFile;
        private System.Windows.Forms.DataGridViewTextBoxColumn colBy;
        private System.Windows.Forms.Label lblHistoryNote;
        private System.Windows.Forms.Panel pnlHistoryHeader;
        private System.Windows.Forms.Label lblHistoryTitle;
        private System.Windows.Forms.FlowLayoutPanel flpHistoryActions;
        private System.Windows.Forms.Button btnRefreshHistory;
        private System.Windows.Forms.Button btnCopyPath;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardLog;
        private System.Windows.Forms.RichTextBox rtbLog;
        private System.Windows.Forms.Label lblLogTitle;
        private System.Windows.Forms.ToolTip toolTip;
        private System.Windows.Forms.Timer checkTimer;
    }
}
