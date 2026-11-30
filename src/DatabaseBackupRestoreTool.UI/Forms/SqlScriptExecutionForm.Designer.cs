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
            this.cardScripts = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.dgvScripts = new System.Windows.Forms.DataGridView();
            this.colSelect = new System.Windows.Forms.DataGridViewCheckBoxColumn();
            this.colOrder = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colScriptName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colFolder = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colSize = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colModified = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colState = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.lblSummary = new System.Windows.Forms.Label();
            this.pnlProgress = new System.Windows.Forms.Panel();
            this.pbDownload = new System.Windows.Forms.ProgressBar();
            this.lblProgress = new System.Windows.Forms.Label();
            this.btnCancelDownload = new System.Windows.Forms.Button();
            this.flpToolbar = new System.Windows.Forms.FlowLayoutPanel();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.btnSelectAll = new System.Windows.Forms.Button();
            this.btnDeselectAll = new System.Windows.Forms.Button();
            this.chkOnlyDifferences = new System.Windows.Forms.CheckBox();
            this.lblScriptsTitle = new System.Windows.Forms.Label();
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
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.tlpRoot.SuspendLayout();
            this.cardBanner.SuspendLayout();
            this.tlpBanner.SuspendLayout();
            this.pnlBannerText.SuspendLayout();
            this.flpBannerActions.SuspendLayout();
            this.cardScripts.SuspendLayout();
            this.pnlProgress.SuspendLayout();
            this.flpToolbar.SuspendLayout();
            this.cardPreview.SuspendLayout();
            this.flpPreviewActions.SuspendLayout();
            this.pnlPreviewHeader.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvScripts)).BeginInit();
            this.SuspendLayout();
            //
            // tlpRoot
            //
            this.tlpRoot.ColumnCount = 2;
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 64F));
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 36F));
            this.tlpRoot.Controls.Add(this.cardBanner, 0, 0);
            this.tlpRoot.SetColumnSpan(this.cardBanner, 2);
            this.tlpRoot.Controls.Add(this.cardScripts, 0, 1);
            this.tlpRoot.Controls.Add(this.cardPreview, 1, 1);
            this.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpRoot.Name = "tlpRoot";
            this.tlpRoot.Padding = new System.Windows.Forms.Padding(24, 16, 24, 20);
            this.tlpRoot.RowCount = 2;
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 78F));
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
            this.flpBannerActions.Size = new System.Drawing.Size(390, 36);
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
            this.btnRescan.Size = new System.Drawing.Size(90, 34);
            this.btnRescan.TabIndex = 1;
            this.btnRescan.Text = "Re&scan";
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
            // cardScripts
            //
            this.cardScripts.Controls.Add(this.dgvScripts);
            this.cardScripts.Controls.Add(this.lblSummary);
            this.cardScripts.Controls.Add(this.pnlProgress);
            this.cardScripts.Controls.Add(this.flpToolbar);
            this.cardScripts.Controls.Add(this.lblScriptsTitle);
            this.cardScripts.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardScripts.Margin = new System.Windows.Forms.Padding(0, 0, 12, 0);
            this.cardScripts.Name = "cardScripts";
            this.cardScripts.Padding = new System.Windows.Forms.Padding(16, 12, 16, 10);
            this.cardScripts.Size = new System.Drawing.Size(630, 601);
            this.cardScripts.TabIndex = 1;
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
            this.colFolder,
            this.colSize,
            this.colModified,
            this.colState});
            this.dgvScripts.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvScripts.Name = "dgvScripts";
            this.dgvScripts.RowHeadersVisible = false;
            this.dgvScripts.Size = new System.Drawing.Size(598, 440);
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
            // colFolder
            //
            this.colFolder.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colFolder.FillWeight = 45F;
            this.colFolder.MinimumWidth = 60;
            this.colFolder.HeaderText = "Folder";
            this.colFolder.Name = "colFolder";
            this.colFolder.ReadOnly = true;
            this.colFolder.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colSize
            //
            this.colSize.HeaderText = "Size";
            this.colSize.Name = "colSize";
            this.colSize.ReadOnly = true;
            this.colSize.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colSize.Width = 72;
            //
            // colModified
            //
            this.colModified.HeaderText = "Last modified";
            this.colModified.Name = "colModified";
            this.colModified.ReadOnly = true;
            this.colModified.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colModified.Width = 118;
            //
            // colState
            //
            this.colState.HeaderText = "Status";
            this.colState.Name = "colState";
            this.colState.ReadOnly = true;
            this.colState.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colState.Width = 132;
            rightAligned.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            this.colOrder.DefaultCellStyle = rightAligned;
            this.colSize.DefaultCellStyle = rightAligned;
            //
            // lblSummary
            //
            this.lblSummary.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.lblSummary.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblSummary.Name = "lblSummary";
            this.lblSummary.Size = new System.Drawing.Size(598, 26);
            this.lblSummary.TabIndex = 4;
            this.lblSummary.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblSummary.UseMnemonic = false;
            //
            // pnlProgress
            //
            this.pnlProgress.Controls.Add(this.lblProgress);
            this.pnlProgress.Controls.Add(this.pbDownload);
            this.pnlProgress.Controls.Add(this.btnCancelDownload);
            this.pnlProgress.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlProgress.Name = "pnlProgress";
            this.pnlProgress.Padding = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.pnlProgress.Size = new System.Drawing.Size(598, 34);
            this.pnlProgress.TabIndex = 3;
            this.pnlProgress.Visible = false;
            //
            // lblProgress
            //
            this.lblProgress.AutoEllipsis = true;
            this.lblProgress.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblProgress.Name = "lblProgress";
            this.lblProgress.Padding = new System.Windows.Forms.Padding(8, 0, 0, 0);
            this.lblProgress.Size = new System.Drawing.Size(250, 28);
            this.lblProgress.TabIndex = 1;
            this.lblProgress.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblProgress.UseMnemonic = false;
            //
            // pbDownload
            //
            this.pbDownload.Dock = System.Windows.Forms.DockStyle.Left;
            this.pbDownload.Name = "pbDownload";
            this.pbDownload.Size = new System.Drawing.Size(240, 28);
            this.pbDownload.TabIndex = 0;
            //
            // btnCancelDownload
            //
            this.btnCancelDownload.Dock = System.Windows.Forms.DockStyle.Right;
            this.btnCancelDownload.Name = "btnCancelDownload";
            this.btnCancelDownload.Size = new System.Drawing.Size(80, 28);
            this.btnCancelDownload.TabIndex = 2;
            this.btnCancelDownload.Text = "Cancel";
            this.btnCancelDownload.Click += new System.EventHandler(this.BtnCancelDownload_Click);
            //
            // flpToolbar
            //
            this.flpToolbar.Controls.Add(this.txtSearch);
            this.flpToolbar.Controls.Add(this.btnSelectAll);
            this.flpToolbar.Controls.Add(this.btnDeselectAll);
            this.flpToolbar.Controls.Add(this.chkOnlyDifferences);
            this.flpToolbar.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpToolbar.Name = "flpToolbar";
            this.flpToolbar.Padding = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.flpToolbar.Size = new System.Drawing.Size(598, 40);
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
            this.btnSelectAll.Size = new System.Drawing.Size(96, 30);
            this.btnSelectAll.TabIndex = 1;
            this.btnSelectAll.Text = "Select &all";
            this.btnSelectAll.Click += new System.EventHandler(this.BtnSelectAll_Click);
            //
            // btnDeselectAll
            //
            this.btnDeselectAll.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnDeselectAll.Name = "btnDeselectAll";
            this.btnDeselectAll.Size = new System.Drawing.Size(104, 30);
            this.btnDeselectAll.TabIndex = 2;
            this.btnDeselectAll.Text = "Dese&lect all";
            this.btnDeselectAll.Click += new System.EventHandler(this.BtnDeselectAll_Click);
            //
            // chkOnlyDifferences
            //
            this.chkOnlyDifferences.AutoSize = true;
            this.chkOnlyDifferences.Margin = new System.Windows.Forms.Padding(8, 8, 0, 0);
            this.chkOnlyDifferences.Name = "chkOnlyDifferences";
            this.chkOnlyDifferences.TabIndex = 3;
            this.chkOnlyDifferences.Text = "Only &differences";
            this.chkOnlyDifferences.UseVisualStyleBackColor = true;
            this.chkOnlyDifferences.CheckedChanged += new System.EventHandler(this.ChkOnlyDifferences_CheckedChanged);
            //
            // lblScriptsTitle
            //
            this.lblScriptsTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblScriptsTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblScriptsTitle.Name = "lblScriptsTitle";
            this.lblScriptsTitle.Size = new System.Drawing.Size(598, 32);
            this.lblScriptsTitle.TabIndex = 0;
            this.lblScriptsTitle.Text = "SQL scripts";
            //
            // cardPreview
            //
            this.cardPreview.Controls.Add(this.rtbPreview);
            this.cardPreview.Controls.Add(this.flpPreviewActions);
            this.cardPreview.Controls.Add(this.tlpFileInfo);
            this.cardPreview.Controls.Add(this.pnlPreviewHeader);
            this.cardPreview.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardPreview.Margin = new System.Windows.Forms.Padding(0);
            this.cardPreview.Name = "cardPreview";
            this.cardPreview.Padding = new System.Windows.Forms.Padding(16, 12, 16, 10);
            this.cardPreview.Size = new System.Drawing.Size(418, 601);
            this.cardPreview.TabIndex = 2;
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
            this.rtbPreview.Size = new System.Drawing.Size(386, 330);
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
            this.flpPreviewActions.Padding = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this.flpPreviewActions.Size = new System.Drawing.Size(386, 40);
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
            this.btnCompare.Text = "&Compare with repository";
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
            this.tlpFileInfo.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 96F));
            this.tlpFileInfo.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFileInfo.Dock = System.Windows.Forms.DockStyle.Top;
            this.tlpFileInfo.Name = "tlpFileInfo";
            this.tlpFileInfo.RowCount = 1;
            this.tlpFileInfo.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 22F));
            this.tlpFileInfo.Size = new System.Drawing.Size(386, 132);
            this.tlpFileInfo.TabIndex = 1;
            //
            // pnlPreviewHeader
            //
            this.pnlPreviewHeader.BackColor = System.Drawing.Color.White;
            this.pnlPreviewHeader.Controls.Add(this.lblPreviewTitle);
            this.pnlPreviewHeader.Controls.Add(this.badgeFileState);
            this.pnlPreviewHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlPreviewHeader.Name = "pnlPreviewHeader";
            this.pnlPreviewHeader.Size = new System.Drawing.Size(386, 34);
            this.pnlPreviewHeader.TabIndex = 0;
            //
            // lblPreviewTitle
            //
            this.lblPreviewTitle.AutoEllipsis = true;
            this.lblPreviewTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblPreviewTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblPreviewTitle.Name = "lblPreviewTitle";
            this.lblPreviewTitle.Size = new System.Drawing.Size(250, 34);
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
            // SqlScriptExecutionForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.ClientSize = new System.Drawing.Size(1108, 727);
            this.Controls.Add(this.tlpRoot);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "SqlScriptExecutionForm";
            this.Text = "SQL Scripts";
            this.Load += new System.EventHandler(this.SqlScriptExecutionForm_Load);
            ((System.ComponentModel.ISupportInitialize)(this.dgvScripts)).EndInit();
            this.pnlPreviewHeader.ResumeLayout(false);
            this.flpPreviewActions.ResumeLayout(false);
            this.cardPreview.ResumeLayout(false);
            this.cardPreview.PerformLayout();
            this.flpToolbar.ResumeLayout(false);
            this.flpToolbar.PerformLayout();
            this.pnlProgress.ResumeLayout(false);
            this.cardScripts.ResumeLayout(false);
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
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardScripts;
        private System.Windows.Forms.DataGridView dgvScripts;
        private System.Windows.Forms.DataGridViewCheckBoxColumn colSelect;
        private System.Windows.Forms.DataGridViewTextBoxColumn colOrder;
        private System.Windows.Forms.DataGridViewTextBoxColumn colScriptName;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFolder;
        private System.Windows.Forms.DataGridViewTextBoxColumn colSize;
        private System.Windows.Forms.DataGridViewTextBoxColumn colModified;
        private System.Windows.Forms.DataGridViewTextBoxColumn colState;
        private System.Windows.Forms.Label lblSummary;
        private System.Windows.Forms.Panel pnlProgress;
        private System.Windows.Forms.ProgressBar pbDownload;
        private System.Windows.Forms.Label lblProgress;
        private System.Windows.Forms.Button btnCancelDownload;
        private System.Windows.Forms.FlowLayoutPanel flpToolbar;
        private System.Windows.Forms.TextBox txtSearch;
        private System.Windows.Forms.Button btnSelectAll;
        private System.Windows.Forms.Button btnDeselectAll;
        private System.Windows.Forms.CheckBox chkOnlyDifferences;
        private System.Windows.Forms.Label lblScriptsTitle;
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
        private System.Windows.Forms.ToolTip toolTip;
    }
}
