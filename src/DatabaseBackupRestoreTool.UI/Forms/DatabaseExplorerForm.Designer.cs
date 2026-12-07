namespace DatabaseBackupRestoreTool.UI.Forms
{
    partial class DatabaseExplorerForm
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
            this.splitMain = new System.Windows.Forms.SplitContainer();
            this.cardTree = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpTree = new System.Windows.Forms.TableLayoutPanel();
            this.lblTreeTitle = new System.Windows.Forms.Label();
            this.txtFilter = new System.Windows.Forms.TextBox();
            this.tvObjects = new System.Windows.Forms.TreeView();
            this.lblTreeInfo = new System.Windows.Forms.Label();
            this.cardObject = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpObject = new System.Windows.Forms.TableLayoutPanel();
            this.lblObjectTitle = new System.Windows.Forms.Label();
            this.lblObjectInfo = new System.Windows.Forms.Label();
            this.tabObject = new System.Windows.Forms.TabControl();
            this.tabData = new System.Windows.Forms.TabPage();
            this.tlpData = new System.Windows.Forms.TableLayoutPanel();
            this.flpDataTools = new System.Windows.Forms.FlowLayoutPanel();
            this.lblSearch = new System.Windows.Forms.Label();
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.btnSearch = new System.Windows.Forms.Button();
            this.btnFilters = new System.Windows.Forms.Button();
            this.btnReload = new System.Windows.Forms.Button();
            this.lblSortInfo = new System.Windows.Forms.Label();
            this.flpEditTools = new System.Windows.Forms.FlowLayoutPanel();
            this.chkEditMode = new System.Windows.Forms.CheckBox();
            this.btnAddRow = new System.Windows.Forms.Button();
            this.btnDeleteRows = new System.Windows.Forms.Button();
            this.btnSetNull = new System.Windows.Forms.Button();
            this.btnSave = new System.Windows.Forms.Button();
            this.btnDiscard = new System.Windows.Forms.Button();
            this.lblEditInfo = new System.Windows.Forms.Label();
            this.tlpFilters = new System.Windows.Forms.TableLayoutPanel();
            this.dgvFilters = new System.Windows.Forms.DataGridView();
            this.flpFilterActions = new System.Windows.Forms.FlowLayoutPanel();
            this.cboMatch = new System.Windows.Forms.ComboBox();
            this.btnApplyFilters = new System.Windows.Forms.Button();
            this.btnClearFilters = new System.Windows.Forms.Button();
            this.lblFilterNote = new System.Windows.Forms.Label();
            this.colFilterColumn = new System.Windows.Forms.DataGridViewComboBoxColumn();
            this.colFilterOperator = new System.Windows.Forms.DataGridViewComboBoxColumn();
            this.colFilterValue = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colFilterValue2 = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.dgvData = new System.Windows.Forms.DataGridView();
            this.flpPaging = new System.Windows.Forms.FlowLayoutPanel();
            this.btnFirst = new System.Windows.Forms.Button();
            this.btnPrevious = new System.Windows.Forms.Button();
            this.btnNext = new System.Windows.Forms.Button();
            this.btnLast = new System.Windows.Forms.Button();
            this.lblPageSize = new System.Windows.Forms.Label();
            this.cboPageSize = new System.Windows.Forms.ComboBox();
            this.lblRows = new System.Windows.Forms.Label();
            this.flpDataActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnCopy = new System.Windows.Forms.Button();
            this.btnExportRows = new System.Windows.Forms.Button();
            this.btnExportTable = new System.Windows.Forms.Button();
            this.btnImport = new System.Windows.Forms.Button();
            this.btnOpenQuery = new System.Windows.Forms.Button();
            this.tabColumns = new System.Windows.Forms.TabPage();
            this.dgvColumns = new System.Windows.Forms.DataGridView();
            this.tabKeys = new System.Windows.Forms.TabPage();
            this.dgvKeys = new System.Windows.Forms.DataGridView();
            this.tabForeignKeys = new System.Windows.Forms.TabPage();
            this.dgvForeignKeys = new System.Windows.Forms.DataGridView();
            this.tabIndexes = new System.Windows.Forms.TabPage();
            this.dgvIndexes = new System.Windows.Forms.DataGridView();
            this.tabConstraints = new System.Windows.Forms.TabPage();
            this.dgvConstraints = new System.Windows.Forms.DataGridView();
            this.tabDependencies = new System.Windows.Forms.TabPage();
            this.dgvDependencies = new System.Windows.Forms.DataGridView();
            this.tabProperties = new System.Windows.Forms.TabPage();
            this.dgvProperties = new System.Windows.Forms.DataGridView();
            this.tabParameters = new System.Windows.Forms.TabPage();
            this.dgvParameters = new System.Windows.Forms.DataGridView();
            this.tabDefinition = new System.Windows.Forms.TabPage();
            this.rtbDefinition = new System.Windows.Forms.RichTextBox();
            this.lblDefinitionNote = new System.Windows.Forms.Label();
            this.cmsTree = new System.Windows.Forms.ContextMenuStrip(this.components);
            this.miOpenData = new System.Windows.Forms.ToolStripMenuItem();
            this.miOpenQuery = new System.Windows.Forms.ToolStripMenuItem();
            this.miExportTable = new System.Windows.Forms.ToolStripMenuItem();
            this.miImportTable = new System.Windows.Forms.ToolStripMenuItem();
            this.miSeparator = new System.Windows.Forms.ToolStripSeparator();
            this.miCopyName = new System.Windows.Forms.ToolStripMenuItem();
            this.miRefreshNode = new System.Windows.Forms.ToolStripMenuItem();
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.saveRowsDialog = new System.Windows.Forms.SaveFileDialog();
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).BeginInit();
            this.splitMain.Panel1.SuspendLayout();
            this.splitMain.Panel2.SuspendLayout();
            this.tlpRoot.SuspendLayout();
            this.cardBanner.SuspendLayout();
            this.tlpBanner.SuspendLayout();
            this.pnlBannerText.SuspendLayout();
            this.flpBannerActions.SuspendLayout();
            this.splitMain.SuspendLayout();
            this.cardTree.SuspendLayout();
            this.tlpTree.SuspendLayout();
            this.cardObject.SuspendLayout();
            this.tlpObject.SuspendLayout();
            this.tabObject.SuspendLayout();
            this.tabData.SuspendLayout();
            this.tlpData.SuspendLayout();
            this.flpDataTools.SuspendLayout();
            this.flpEditTools.SuspendLayout();
            this.tlpFilters.SuspendLayout();
            this.flpFilterActions.SuspendLayout();
            this.flpPaging.SuspendLayout();
            this.flpDataActions.SuspendLayout();
            this.tabColumns.SuspendLayout();
            this.tabKeys.SuspendLayout();
            this.tabForeignKeys.SuspendLayout();
            this.tabIndexes.SuspendLayout();
            this.tabConstraints.SuspendLayout();
            this.tabDependencies.SuspendLayout();
            this.tabProperties.SuspendLayout();
            this.tabParameters.SuspendLayout();
            this.tabDefinition.SuspendLayout();
            this.cmsTree.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvFilters)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvData)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvColumns)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvKeys)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvForeignKeys)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvIndexes)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvConstraints)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvDependencies)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvProperties)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvParameters)).BeginInit();
            this.SuspendLayout();
            //
            // tlpRoot
            //
            this.tlpRoot.ColumnCount = 1;
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRoot.Controls.Add(this.cardBanner, 0, 0);
            this.tlpRoot.Controls.Add(this.splitMain, 0, 1);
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
            // splitMain
            //
            this.splitMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitMain.Margin = new System.Windows.Forms.Padding(0);
            this.splitMain.Name = "splitMain";
            this.splitMain.Panel1.Controls.Add(this.cardTree);
            this.splitMain.Panel1MinSize = 220;
            this.splitMain.Panel2.Controls.Add(this.cardObject);
            this.splitMain.Panel2MinSize = 420;
            this.splitMain.Size = new System.Drawing.Size(1060, 646);
            this.splitMain.SplitterDistance = 320;
            this.splitMain.SplitterWidth = 10;
            this.splitMain.TabIndex = 1;
            //
            // cardTree
            //
            this.cardTree.Controls.Add(this.tlpTree);
            this.cardTree.Controls.Add(this.lblTreeTitle);
            this.cardTree.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardTree.Margin = new System.Windows.Forms.Padding(0);
            this.cardTree.Name = "cardTree";
            this.cardTree.Padding = new System.Windows.Forms.Padding(12, 10, 12, 10);
            this.cardTree.Size = new System.Drawing.Size(320, 646);
            this.cardTree.TabIndex = 0;
            //
            // lblTreeTitle
            //
            this.lblTreeTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblTreeTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblTreeTitle.Name = "lblTreeTitle";
            this.lblTreeTitle.Size = new System.Drawing.Size(296, 30);
            this.lblTreeTitle.TabIndex = 0;
            this.lblTreeTitle.Text = "Server objects";
            this.lblTreeTitle.UseMnemonic = false;
            //
            // tlpTree
            //
            this.tlpTree.BackColor = System.Drawing.Color.White;
            this.tlpTree.ColumnCount = 1;
            this.tlpTree.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpTree.Controls.Add(this.txtFilter, 0, 0);
            this.tlpTree.Controls.Add(this.tvObjects, 0, 1);
            this.tlpTree.Controls.Add(this.lblTreeInfo, 0, 2);
            this.tlpTree.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpTree.Margin = new System.Windows.Forms.Padding(0);
            this.tlpTree.Name = "tlpTree";
            this.tlpTree.RowCount = 3;
            this.tlpTree.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpTree.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpTree.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 24F));
            this.tlpTree.Size = new System.Drawing.Size(296, 596);
            this.tlpTree.TabIndex = 1;
            //
            // txtFilter
            //
            this.txtFilter.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtFilter.Margin = new System.Windows.Forms.Padding(0, 2, 0, 4);
            this.txtFilter.MaxLength = 128;
            this.txtFilter.Name = "txtFilter";
            this.txtFilter.Size = new System.Drawing.Size(296, 23);
            this.txtFilter.TabIndex = 0;
            this.txtFilter.TextChanged += new System.EventHandler(this.TxtFilter_TextChanged);
            //
            // tvObjects
            //
            this.tvObjects.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.tvObjects.ContextMenuStrip = this.cmsTree;
            this.tvObjects.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tvObjects.FullRowSelect = true;
            this.tvObjects.HideSelection = false;
            this.tvObjects.Margin = new System.Windows.Forms.Padding(0);
            this.tvObjects.Name = "tvObjects";
            this.tvObjects.ShowLines = false;
            this.tvObjects.Size = new System.Drawing.Size(296, 540);
            this.tvObjects.TabIndex = 1;
            this.tvObjects.BeforeExpand += new System.Windows.Forms.TreeViewCancelEventHandler(this.TvObjects_BeforeExpand);
            this.tvObjects.BeforeSelect += new System.Windows.Forms.TreeViewCancelEventHandler(this.TvObjects_BeforeSelect);
            this.tvObjects.AfterSelect += new System.Windows.Forms.TreeViewEventHandler(this.TvObjects_AfterSelect);
            this.tvObjects.NodeMouseClick += new System.Windows.Forms.TreeNodeMouseClickEventHandler(this.TvObjects_NodeMouseClick);
            this.tvObjects.KeyDown += new System.Windows.Forms.KeyEventHandler(this.TvObjects_KeyDown);
            //
            // lblTreeInfo
            //
            this.lblTreeInfo.AutoEllipsis = true;
            this.lblTreeInfo.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblTreeInfo.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblTreeInfo.Name = "lblTreeInfo";
            this.lblTreeInfo.Size = new System.Drawing.Size(400, 24);
            this.lblTreeInfo.TabIndex = 2;
            this.lblTreeInfo.UseMnemonic = false;
            //
            // cardObject
            //
            this.cardObject.Controls.Add(this.tlpObject);
            this.cardObject.Controls.Add(this.lblObjectTitle);
            this.cardObject.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardObject.Margin = new System.Windows.Forms.Padding(0);
            this.cardObject.Name = "cardObject";
            this.cardObject.Padding = new System.Windows.Forms.Padding(16, 10, 16, 10);
            this.cardObject.Size = new System.Drawing.Size(730, 646);
            this.cardObject.TabIndex = 0;
            //
            // lblObjectTitle
            //
            this.lblObjectTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblObjectTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblObjectTitle.Name = "lblObjectTitle";
            this.lblObjectTitle.Size = new System.Drawing.Size(698, 30);
            this.lblObjectTitle.TabIndex = 0;
            this.lblObjectTitle.Text = "Select an object";
            this.lblObjectTitle.UseMnemonic = false;
            //
            // tlpObject
            //
            this.tlpObject.BackColor = System.Drawing.Color.White;
            this.tlpObject.ColumnCount = 1;
            this.tlpObject.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpObject.Controls.Add(this.lblObjectInfo, 0, 0);
            this.tlpObject.Controls.Add(this.tabObject, 0, 1);
            this.tlpObject.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpObject.Margin = new System.Windows.Forms.Padding(0);
            this.tlpObject.Name = "tlpObject";
            this.tlpObject.RowCount = 2;
            this.tlpObject.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 40F));
            this.tlpObject.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpObject.Size = new System.Drawing.Size(698, 596);
            this.tlpObject.TabIndex = 1;
            //
            // lblObjectInfo
            //
            this.lblObjectInfo.AutoEllipsis = true;
            this.lblObjectInfo.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblObjectInfo.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblObjectInfo.Margin = new System.Windows.Forms.Padding(0);
            this.lblObjectInfo.Name = "lblObjectInfo";
            this.lblObjectInfo.Size = new System.Drawing.Size(698, 40);
            this.lblObjectInfo.TabIndex = 0;
            this.lblObjectInfo.UseMnemonic = false;
            //
            // tabObject
            //
            this.tabObject.Controls.Add(this.tabData);
            this.tabObject.Controls.Add(this.tabColumns);
            this.tabObject.Controls.Add(this.tabKeys);
            this.tabObject.Controls.Add(this.tabForeignKeys);
            this.tabObject.Controls.Add(this.tabIndexes);
            this.tabObject.Controls.Add(this.tabConstraints);
            this.tabObject.Controls.Add(this.tabDependencies);
            this.tabObject.Controls.Add(this.tabProperties);
            this.tabObject.Controls.Add(this.tabParameters);
            this.tabObject.Controls.Add(this.tabDefinition);
            this.tabObject.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabObject.Margin = new System.Windows.Forms.Padding(0);
            this.tabObject.Name = "tabObject";
            this.tabObject.SelectedIndex = 0;
            this.tabObject.Size = new System.Drawing.Size(698, 556);
            this.tabObject.TabIndex = 1;
            this.tabObject.Selecting += new System.Windows.Forms.TabControlCancelEventHandler(this.TabObject_Selecting);
            //
            // tabData
            //
            this.tabData.Controls.Add(this.tlpData);
            this.tabData.Name = "tabData";
            this.tabData.Padding = new System.Windows.Forms.Padding(6);
            this.tabData.Size = new System.Drawing.Size(692, 520);
            this.tabData.TabIndex = 0;
            this.tabData.Text = "Data";
            this.tabData.UseVisualStyleBackColor = true;
            //
            // tlpData
            //
            this.tlpData.ColumnCount = 1;
            this.tlpData.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpData.Controls.Add(this.flpDataTools, 0, 0);
            this.tlpData.Controls.Add(this.flpEditTools, 0, 1);
            this.tlpData.Controls.Add(this.tlpFilters, 0, 2);
            this.tlpData.Controls.Add(this.dgvData, 0, 3);
            this.tlpData.Controls.Add(this.flpPaging, 0, 4);
            this.tlpData.Controls.Add(this.flpDataActions, 0, 5);
            this.tlpData.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpData.Margin = new System.Windows.Forms.Padding(0);
            this.tlpData.Name = "tlpData";
            this.tlpData.RowCount = 6;
            this.tlpData.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 38F));
            this.tlpData.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 38F));
            this.tlpData.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 150F));
            this.tlpData.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpData.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this.tlpData.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 42F));
            this.tlpData.Size = new System.Drawing.Size(680, 508);
            this.tlpData.TabIndex = 0;
            //
            // flpDataTools
            //
            this.flpDataTools.Controls.Add(this.lblSearch);
            this.flpDataTools.Controls.Add(this.txtSearch);
            this.flpDataTools.Controls.Add(this.btnSearch);
            this.flpDataTools.Controls.Add(this.btnFilters);
            this.flpDataTools.Controls.Add(this.btnReload);
            this.flpDataTools.Controls.Add(this.lblSortInfo);
            this.flpDataTools.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpDataTools.Margin = new System.Windows.Forms.Padding(0);
            this.flpDataTools.Name = "flpDataTools";
            this.flpDataTools.Size = new System.Drawing.Size(680, 38);
            this.flpDataTools.TabIndex = 0;
            this.flpDataTools.WrapContents = false;
            //
            // lblSearch
            //
            this.lblSearch.AutoSize = true;
            this.lblSearch.Margin = new System.Windows.Forms.Padding(0, 9, 6, 0);
            this.lblSearch.Name = "lblSearch";
            this.lblSearch.TabIndex = 0;
            this.lblSearch.Text = "Searc&h";
            //
            // txtSearch
            //
            this.txtSearch.Margin = new System.Windows.Forms.Padding(0, 5, 6, 0);
            this.txtSearch.MaxLength = 200;
            this.txtSearch.Name = "txtSearch";
            this.txtSearch.Size = new System.Drawing.Size(190, 23);
            this.txtSearch.TabIndex = 1;
            this.txtSearch.KeyDown += new System.Windows.Forms.KeyEventHandler(this.TxtSearch_KeyDown);
            //
            // btnSearch
            //
            this.btnSearch.Margin = new System.Windows.Forms.Padding(0, 2, 6, 0);
            this.btnSearch.Name = "btnSearch";
            this.btnSearch.Size = new System.Drawing.Size(64, 30);
            this.btnSearch.TabIndex = 2;
            this.btnSearch.Text = "Fin&d";
            this.btnSearch.Click += new System.EventHandler(this.BtnSearch_Click);
            //
            // btnFilters
            //
            this.btnFilters.Margin = new System.Windows.Forms.Padding(0, 2, 6, 0);
            this.btnFilters.Name = "btnFilters";
            this.btnFilters.Size = new System.Drawing.Size(84, 30);
            this.btnFilters.TabIndex = 3;
            this.btnFilters.Text = "&Filters";
            this.btnFilters.Click += new System.EventHandler(this.BtnFilters_Click);
            //
            // btnReload
            //
            this.btnReload.Margin = new System.Windows.Forms.Padding(0, 2, 6, 0);
            this.btnReload.Name = "btnReload";
            this.btnReload.Size = new System.Drawing.Size(76, 30);
            this.btnReload.TabIndex = 4;
            this.btnReload.Text = "Re&load";
            this.btnReload.Click += new System.EventHandler(this.BtnReload_Click);
            //
            // lblSortInfo
            //
            this.lblSortInfo.AutoSize = true;
            this.lblSortInfo.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblSortInfo.Margin = new System.Windows.Forms.Padding(6, 9, 0, 0);
            this.lblSortInfo.Name = "lblSortInfo";
            this.lblSortInfo.TabIndex = 5;
            this.lblSortInfo.UseMnemonic = false;
            //
            // flpEditTools
            //
            this.flpEditTools.Controls.Add(this.chkEditMode);
            this.flpEditTools.Controls.Add(this.btnAddRow);
            this.flpEditTools.Controls.Add(this.btnDeleteRows);
            this.flpEditTools.Controls.Add(this.btnSetNull);
            this.flpEditTools.Controls.Add(this.btnSave);
            this.flpEditTools.Controls.Add(this.btnDiscard);
            this.flpEditTools.Controls.Add(this.lblEditInfo);
            this.flpEditTools.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpEditTools.Margin = new System.Windows.Forms.Padding(0);
            this.flpEditTools.Name = "flpEditTools";
            this.flpEditTools.Size = new System.Drawing.Size(680, 38);
            this.flpEditTools.TabIndex = 1;
            this.flpEditTools.WrapContents = false;
            //
            // chkEditMode
            //
            this.chkEditMode.Appearance = System.Windows.Forms.Appearance.Button;
            this.chkEditMode.Margin = new System.Windows.Forms.Padding(0, 2, 10, 0);
            this.chkEditMode.Name = "chkEditMode";
            this.chkEditMode.Size = new System.Drawing.Size(96, 30);
            this.chkEditMode.TabIndex = 0;
            this.chkEditMode.Text = "&Edit mode";
            this.chkEditMode.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.chkEditMode.UseVisualStyleBackColor = true;
            this.chkEditMode.CheckedChanged += new System.EventHandler(this.ChkEditMode_CheckedChanged);
            //
            // btnAddRow
            //
            this.btnAddRow.Margin = new System.Windows.Forms.Padding(0, 2, 6, 0);
            this.btnAddRow.Name = "btnAddRow";
            this.btnAddRow.Size = new System.Drawing.Size(80, 30);
            this.btnAddRow.TabIndex = 1;
            this.btnAddRow.Text = "&Add row";
            this.btnAddRow.Click += new System.EventHandler(this.BtnAddRow_Click);
            //
            // btnDeleteRows
            //
            this.btnDeleteRows.Margin = new System.Windows.Forms.Padding(0, 2, 6, 0);
            this.btnDeleteRows.Name = "btnDeleteRows";
            this.btnDeleteRows.Size = new System.Drawing.Size(92, 30);
            this.btnDeleteRows.TabIndex = 2;
            this.btnDeleteRows.Text = "Dele&te rows";
            this.btnDeleteRows.Click += new System.EventHandler(this.BtnDeleteRows_Click);
            //
            // btnSetNull
            //
            this.btnSetNull.Margin = new System.Windows.Forms.Padding(0, 2, 10, 0);
            this.btnSetNull.Name = "btnSetNull";
            this.btnSetNull.Size = new System.Drawing.Size(80, 30);
            this.btnSetNull.TabIndex = 3;
            this.btnSetNull.Text = "Set &NULL";
            this.btnSetNull.Click += new System.EventHandler(this.BtnSetNull_Click);
            //
            // btnSave
            //
            this.btnSave.Margin = new System.Windows.Forms.Padding(0, 2, 6, 0);
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new System.Drawing.Size(108, 30);
            this.btnSave.TabIndex = 4;
            this.btnSave.Text = "&Save changes";
            this.btnSave.Click += new System.EventHandler(this.BtnSave_Click);
            //
            // btnDiscard
            //
            this.btnDiscard.Margin = new System.Windows.Forms.Padding(0, 2, 6, 0);
            this.btnDiscard.Name = "btnDiscard";
            this.btnDiscard.Size = new System.Drawing.Size(76, 30);
            this.btnDiscard.TabIndex = 5;
            this.btnDiscard.Text = "Disca&rd";
            this.btnDiscard.Click += new System.EventHandler(this.BtnDiscard_Click);
            //
            // lblEditInfo
            //
            this.lblEditInfo.AutoSize = true;
            this.lblEditInfo.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblEditInfo.Margin = new System.Windows.Forms.Padding(6, 9, 0, 0);
            this.lblEditInfo.Name = "lblEditInfo";
            this.lblEditInfo.TabIndex = 6;
            this.lblEditInfo.UseMnemonic = false;
            //
            // tlpFilters
            //
            this.tlpFilters.ColumnCount = 2;
            this.tlpFilters.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFilters.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpFilters.Controls.Add(this.dgvFilters, 0, 0);
            this.tlpFilters.Controls.Add(this.flpFilterActions, 1, 0);
            this.tlpFilters.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpFilters.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.tlpFilters.Name = "tlpFilters";
            this.tlpFilters.RowCount = 1;
            this.tlpFilters.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpFilters.Size = new System.Drawing.Size(680, 150);
            this.tlpFilters.TabIndex = 2;
            //
            // dgvFilters
            //
            this.dgvFilters.AllowUserToAddRows = false;
            this.dgvFilters.AllowUserToDeleteRows = false;
            this.dgvFilters.AllowUserToResizeRows = false;
            this.dgvFilters.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvFilters.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colFilterColumn,
            this.colFilterOperator,
            this.colFilterValue,
            this.colFilterValue2});
            this.dgvFilters.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvFilters.Margin = new System.Windows.Forms.Padding(0);
            this.dgvFilters.MultiSelect = false;
            this.dgvFilters.Name = "dgvFilters";
            this.dgvFilters.RowHeadersVisible = false;
            this.dgvFilters.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvFilters.Size = new System.Drawing.Size(520, 144);
            this.dgvFilters.TabIndex = 0;
            this.dgvFilters.CurrentCellDirtyStateChanged += new System.EventHandler(this.DgvFilters_CurrentCellDirtyStateChanged);
            this.dgvFilters.DataError += new System.Windows.Forms.DataGridViewDataErrorEventHandler(this.DgvFilters_DataError);
            //
            // colFilterColumn
            //
            this.colFilterColumn.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colFilterColumn.FillWeight = 90F;
            this.colFilterColumn.MinimumWidth = 60;
            this.colFilterColumn.HeaderText = "Column";
            this.colFilterColumn.Name = "colFilterColumn";
            this.colFilterColumn.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colFilterOperator
            //
            this.colFilterOperator.HeaderText = "Operator";
            this.colFilterOperator.Name = "colFilterOperator";
            this.colFilterOperator.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colFilterOperator.Width = 160;
            //
            // colFilterValue
            //
            this.colFilterValue.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colFilterValue.FillWeight = 80F;
            this.colFilterValue.MinimumWidth = 60;
            this.colFilterValue.HeaderText = "Value";
            this.colFilterValue.Name = "colFilterValue";
            this.colFilterValue.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colFilterValue2
            //
            this.colFilterValue2.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colFilterValue2.FillWeight = 60F;
            this.colFilterValue2.MinimumWidth = 60;
            this.colFilterValue2.HeaderText = "And (between)";
            this.colFilterValue2.Name = "colFilterValue2";
            this.colFilterValue2.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.dgvFilters.AllowUserToAddRows = true;
            this.dgvFilters.AllowUserToDeleteRows = true;
            this.dgvFilters.KeyDown += new System.Windows.Forms.KeyEventHandler(this.DgvFilters_KeyDown);
            this.colFilterColumn.DisplayStyle = System.Windows.Forms.DataGridViewComboBoxDisplayStyle.ComboBox;
            this.colFilterColumn.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.colFilterOperator.DisplayStyle = System.Windows.Forms.DataGridViewComboBoxDisplayStyle.ComboBox;
            this.colFilterOperator.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            //
            // flpFilterActions
            //
            this.flpFilterActions.Controls.Add(this.cboMatch);
            this.flpFilterActions.Controls.Add(this.btnApplyFilters);
            this.flpFilterActions.Controls.Add(this.btnClearFilters);
            this.flpFilterActions.Controls.Add(this.lblFilterNote);
            this.flpFilterActions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpFilterActions.Margin = new System.Windows.Forms.Padding(8, 0, 0, 0);
            this.flpFilterActions.Name = "flpFilterActions";
            this.flpFilterActions.Size = new System.Drawing.Size(150, 144);
            this.flpFilterActions.TabIndex = 1;
            this.flpFilterActions.WrapContents = false;
            this.flpFilterActions.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
            //
            // cboMatch
            //
            this.cboMatch.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboMatch.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.cboMatch.Name = "cboMatch";
            this.cboMatch.Size = new System.Drawing.Size(140, 23);
            this.cboMatch.TabIndex = 0;
            //
            // btnApplyFilters
            //
            this.btnApplyFilters.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.btnApplyFilters.Name = "btnApplyFilters";
            this.btnApplyFilters.Size = new System.Drawing.Size(140, 30);
            this.btnApplyFilters.TabIndex = 1;
            this.btnApplyFilters.Text = "A&pply filters";
            this.btnApplyFilters.Click += new System.EventHandler(this.BtnApplyFilters_Click);
            //
            // btnClearFilters
            //
            this.btnClearFilters.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.btnClearFilters.Name = "btnClearFilters";
            this.btnClearFilters.Size = new System.Drawing.Size(140, 30);
            this.btnClearFilters.TabIndex = 2;
            this.btnClearFilters.Text = "&Clear filters";
            this.btnClearFilters.Click += new System.EventHandler(this.BtnClearFilters_Click);
            //
            // lblFilterNote
            //
            this.lblFilterNote.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblFilterNote.Margin = new System.Windows.Forms.Padding(0);
            this.lblFilterNote.Name = "lblFilterNote";
            this.lblFilterNote.Size = new System.Drawing.Size(140, 40);
            this.lblFilterNote.TabIndex = 3;
            this.lblFilterNote.Text = "Values are sent as parameters and never logged.";
            this.lblFilterNote.UseMnemonic = false;
            //
            // dgvData
            //
            this.dgvData.AllowUserToAddRows = false;
            this.dgvData.AllowUserToDeleteRows = false;
            this.dgvData.AllowUserToResizeRows = false;
            this.dgvData.ClipboardCopyMode = System.Windows.Forms.DataGridViewClipboardCopyMode.Disable;
            this.dgvData.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvData.EditMode = System.Windows.Forms.DataGridViewEditMode.EditOnKeystrokeOrF2;
            this.dgvData.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvData.Margin = new System.Windows.Forms.Padding(0);
            this.dgvData.Name = "dgvData";
            this.dgvData.ReadOnly = true;
            this.dgvData.RowHeadersWidth = 56;
            this.dgvData.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.CellSelect;
            this.dgvData.Size = new System.Drawing.Size(680, 232);
            this.dgvData.TabIndex = 3;
            this.dgvData.VirtualMode = true;
            this.dgvData.CellBeginEdit += new System.Windows.Forms.DataGridViewCellCancelEventHandler(this.DgvData_CellBeginEdit);
            this.dgvData.CellErrorTextNeeded += new System.Windows.Forms.DataGridViewCellErrorTextNeededEventHandler(this.DgvData_CellErrorTextNeeded);
            this.dgvData.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.DgvData_CellFormatting);
            this.dgvData.CellParsing += new System.Windows.Forms.DataGridViewCellParsingEventHandler(this.DgvData_CellParsing);
            this.dgvData.CellToolTipTextNeeded += new System.Windows.Forms.DataGridViewCellToolTipTextNeededEventHandler(this.DgvData_CellToolTipTextNeeded);
            this.dgvData.CellValueNeeded += new System.Windows.Forms.DataGridViewCellValueEventHandler(this.DgvData_CellValueNeeded);
            this.dgvData.CellValuePushed += new System.Windows.Forms.DataGridViewCellValueEventHandler(this.DgvData_CellValuePushed);
            this.dgvData.ColumnHeaderMouseClick += new System.Windows.Forms.DataGridViewCellMouseEventHandler(this.DgvData_ColumnHeaderMouseClick);
            this.dgvData.DataError += new System.Windows.Forms.DataGridViewDataErrorEventHandler(this.DgvData_DataError);
            this.dgvData.EditingControlShowing += new System.Windows.Forms.DataGridViewEditingControlShowingEventHandler(this.DgvData_EditingControlShowing);
            this.dgvData.RowPostPaint += new System.Windows.Forms.DataGridViewRowPostPaintEventHandler(this.DgvData_RowPostPaint);
            this.dgvData.SelectionChanged += new System.EventHandler(this.DgvData_SelectionChanged);
            this.dgvData.KeyDown += new System.Windows.Forms.KeyEventHandler(this.DgvData_KeyDown);
            //
            // flpPaging
            //
            this.flpPaging.Controls.Add(this.btnFirst);
            this.flpPaging.Controls.Add(this.btnPrevious);
            this.flpPaging.Controls.Add(this.btnNext);
            this.flpPaging.Controls.Add(this.btnLast);
            this.flpPaging.Controls.Add(this.lblPageSize);
            this.flpPaging.Controls.Add(this.cboPageSize);
            this.flpPaging.Controls.Add(this.lblRows);
            this.flpPaging.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpPaging.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.flpPaging.Name = "flpPaging";
            this.flpPaging.Size = new System.Drawing.Size(680, 36);
            this.flpPaging.TabIndex = 4;
            this.flpPaging.WrapContents = false;
            //
            // btnFirst
            //
            this.btnFirst.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnFirst.Name = "btnFirst";
            this.btnFirst.Size = new System.Drawing.Size(40, 28);
            this.btnFirst.TabIndex = 0;
            this.btnFirst.Text = "|<";
            this.btnFirst.Click += new System.EventHandler(this.BtnFirst_Click);
            //
            // btnPrevious
            //
            this.btnPrevious.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnPrevious.Name = "btnPrevious";
            this.btnPrevious.Size = new System.Drawing.Size(40, 28);
            this.btnPrevious.TabIndex = 1;
            this.btnPrevious.Text = "<";
            this.btnPrevious.Click += new System.EventHandler(this.BtnPrevious_Click);
            //
            // btnNext
            //
            this.btnNext.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnNext.Name = "btnNext";
            this.btnNext.Size = new System.Drawing.Size(40, 28);
            this.btnNext.TabIndex = 2;
            this.btnNext.Text = ">";
            this.btnNext.Click += new System.EventHandler(this.BtnNext_Click);
            //
            // btnLast
            //
            this.btnLast.Margin = new System.Windows.Forms.Padding(0, 0, 12, 0);
            this.btnLast.Name = "btnLast";
            this.btnLast.Size = new System.Drawing.Size(40, 28);
            this.btnLast.TabIndex = 3;
            this.btnLast.Text = ">|";
            this.btnLast.Click += new System.EventHandler(this.BtnLast_Click);
            //
            // lblPageSize
            //
            this.lblPageSize.AutoSize = true;
            this.lblPageSize.Margin = new System.Windows.Forms.Padding(0, 7, 6, 0);
            this.lblPageSize.Name = "lblPageSize";
            this.lblPageSize.TabIndex = 4;
            this.lblPageSize.Text = "Rows per page";
            //
            // cboPageSize
            //
            this.cboPageSize.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboPageSize.Margin = new System.Windows.Forms.Padding(0, 3, 10, 0);
            this.cboPageSize.Name = "cboPageSize";
            this.cboPageSize.Size = new System.Drawing.Size(80, 23);
            this.cboPageSize.TabIndex = 5;
            this.cboPageSize.SelectedIndexChanged += new System.EventHandler(this.CboPageSize_SelectedIndexChanged);
            //
            // lblRows
            //
            this.lblRows.AutoSize = true;
            this.lblRows.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblRows.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            this.lblRows.Name = "lblRows";
            this.lblRows.TabIndex = 6;
            this.lblRows.UseMnemonic = false;
            //
            // flpDataActions
            //
            this.flpDataActions.Controls.Add(this.btnCopy);
            this.flpDataActions.Controls.Add(this.btnExportRows);
            this.flpDataActions.Controls.Add(this.btnExportTable);
            this.flpDataActions.Controls.Add(this.btnImport);
            this.flpDataActions.Controls.Add(this.btnOpenQuery);
            this.flpDataActions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpDataActions.Margin = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.flpDataActions.Name = "flpDataActions";
            this.flpDataActions.Size = new System.Drawing.Size(680, 42);
            this.flpDataActions.TabIndex = 5;
            this.flpDataActions.WrapContents = false;
            //
            // btnCopy
            //
            this.btnCopy.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnCopy.Name = "btnCopy";
            this.btnCopy.Size = new System.Drawing.Size(72, 32);
            this.btnCopy.TabIndex = 0;
            this.btnCopy.Text = "&Copy";
            this.btnCopy.Click += new System.EventHandler(this.BtnCopy_Click);
            //
            // btnExportRows
            //
            this.btnExportRows.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnExportRows.Name = "btnExportRows";
            this.btnExportRows.Size = new System.Drawing.Size(132, 32);
            this.btnExportRows.TabIndex = 1;
            this.btnExportRows.Text = "E&xport selected...";
            this.btnExportRows.Click += new System.EventHandler(this.BtnExportRows_Click);
            //
            // btnExportTable
            //
            this.btnExportTable.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnExportTable.Name = "btnExportTable";
            this.btnExportTable.Size = new System.Drawing.Size(112, 32);
            this.btnExportTable.TabIndex = 2;
            this.btnExportTable.Text = "Export &table...";
            this.btnExportTable.Click += new System.EventHandler(this.BtnExportTable_Click);
            //
            // btnImport
            //
            this.btnImport.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnImport.Name = "btnImport";
            this.btnImport.Size = new System.Drawing.Size(84, 32);
            this.btnImport.TabIndex = 3;
            this.btnImport.Text = "&Import...";
            this.btnImport.Click += new System.EventHandler(this.BtnImport_Click);
            //
            // btnOpenQuery
            //
            this.btnOpenQuery.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
            this.btnOpenQuery.Name = "btnOpenQuery";
            this.btnOpenQuery.Size = new System.Drawing.Size(152, 32);
            this.btnOpenQuery.TabIndex = 4;
            this.btnOpenQuery.Text = "Open in &Query Editor";
            this.btnOpenQuery.Click += new System.EventHandler(this.BtnOpenQuery_Click);
            //
            // tabColumns
            //
            this.tabColumns.Controls.Add(this.dgvColumns);
            this.tabColumns.Name = "tabColumns";
            this.tabColumns.Padding = new System.Windows.Forms.Padding(6);
            this.tabColumns.Size = new System.Drawing.Size(692, 520);
            this.tabColumns.TabIndex = 1;
            this.tabColumns.Text = "Columns";
            this.tabColumns.UseVisualStyleBackColor = true;
            //
            // dgvColumns
            //
            this.dgvColumns.AllowUserToAddRows = false;
            this.dgvColumns.AllowUserToDeleteRows = false;
            this.dgvColumns.AllowUserToResizeRows = false;
            this.dgvColumns.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvColumns.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvColumns.Margin = new System.Windows.Forms.Padding(0);
            this.dgvColumns.Name = "dgvColumns";
            this.dgvColumns.ReadOnly = true;
            this.dgvColumns.RowHeadersVisible = false;
            this.dgvColumns.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvColumns.Size = new System.Drawing.Size(680, 400);
            this.dgvColumns.TabIndex = 0;
            //
            // tabKeys
            //
            this.tabKeys.Controls.Add(this.dgvKeys);
            this.tabKeys.Name = "tabKeys";
            this.tabKeys.Padding = new System.Windows.Forms.Padding(6);
            this.tabKeys.Size = new System.Drawing.Size(692, 520);
            this.tabKeys.TabIndex = 2;
            this.tabKeys.Text = "Primary Keys";
            this.tabKeys.UseVisualStyleBackColor = true;
            //
            // dgvKeys
            //
            this.dgvKeys.AllowUserToAddRows = false;
            this.dgvKeys.AllowUserToDeleteRows = false;
            this.dgvKeys.AllowUserToResizeRows = false;
            this.dgvKeys.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvKeys.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvKeys.Margin = new System.Windows.Forms.Padding(0);
            this.dgvKeys.Name = "dgvKeys";
            this.dgvKeys.ReadOnly = true;
            this.dgvKeys.RowHeadersVisible = false;
            this.dgvKeys.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvKeys.Size = new System.Drawing.Size(680, 400);
            this.dgvKeys.TabIndex = 0;
            //
            // tabForeignKeys
            //
            this.tabForeignKeys.Controls.Add(this.dgvForeignKeys);
            this.tabForeignKeys.Name = "tabForeignKeys";
            this.tabForeignKeys.Padding = new System.Windows.Forms.Padding(6);
            this.tabForeignKeys.Size = new System.Drawing.Size(692, 520);
            this.tabForeignKeys.TabIndex = 3;
            this.tabForeignKeys.Text = "Foreign Keys";
            this.tabForeignKeys.UseVisualStyleBackColor = true;
            //
            // dgvForeignKeys
            //
            this.dgvForeignKeys.AllowUserToAddRows = false;
            this.dgvForeignKeys.AllowUserToDeleteRows = false;
            this.dgvForeignKeys.AllowUserToResizeRows = false;
            this.dgvForeignKeys.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvForeignKeys.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvForeignKeys.Margin = new System.Windows.Forms.Padding(0);
            this.dgvForeignKeys.Name = "dgvForeignKeys";
            this.dgvForeignKeys.ReadOnly = true;
            this.dgvForeignKeys.RowHeadersVisible = false;
            this.dgvForeignKeys.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvForeignKeys.Size = new System.Drawing.Size(680, 400);
            this.dgvForeignKeys.TabIndex = 0;
            //
            // tabIndexes
            //
            this.tabIndexes.Controls.Add(this.dgvIndexes);
            this.tabIndexes.Name = "tabIndexes";
            this.tabIndexes.Padding = new System.Windows.Forms.Padding(6);
            this.tabIndexes.Size = new System.Drawing.Size(692, 520);
            this.tabIndexes.TabIndex = 4;
            this.tabIndexes.Text = "Indexes";
            this.tabIndexes.UseVisualStyleBackColor = true;
            //
            // dgvIndexes
            //
            this.dgvIndexes.AllowUserToAddRows = false;
            this.dgvIndexes.AllowUserToDeleteRows = false;
            this.dgvIndexes.AllowUserToResizeRows = false;
            this.dgvIndexes.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvIndexes.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvIndexes.Margin = new System.Windows.Forms.Padding(0);
            this.dgvIndexes.Name = "dgvIndexes";
            this.dgvIndexes.ReadOnly = true;
            this.dgvIndexes.RowHeadersVisible = false;
            this.dgvIndexes.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvIndexes.Size = new System.Drawing.Size(680, 400);
            this.dgvIndexes.TabIndex = 0;
            //
            // tabConstraints
            //
            this.tabConstraints.Controls.Add(this.dgvConstraints);
            this.tabConstraints.Name = "tabConstraints";
            this.tabConstraints.Padding = new System.Windows.Forms.Padding(6);
            this.tabConstraints.Size = new System.Drawing.Size(692, 520);
            this.tabConstraints.TabIndex = 5;
            this.tabConstraints.Text = "Constraints";
            this.tabConstraints.UseVisualStyleBackColor = true;
            //
            // dgvConstraints
            //
            this.dgvConstraints.AllowUserToAddRows = false;
            this.dgvConstraints.AllowUserToDeleteRows = false;
            this.dgvConstraints.AllowUserToResizeRows = false;
            this.dgvConstraints.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvConstraints.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvConstraints.Margin = new System.Windows.Forms.Padding(0);
            this.dgvConstraints.Name = "dgvConstraints";
            this.dgvConstraints.ReadOnly = true;
            this.dgvConstraints.RowHeadersVisible = false;
            this.dgvConstraints.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvConstraints.Size = new System.Drawing.Size(680, 400);
            this.dgvConstraints.TabIndex = 0;
            //
            // tabDependencies
            //
            this.tabDependencies.Controls.Add(this.dgvDependencies);
            this.tabDependencies.Name = "tabDependencies";
            this.tabDependencies.Padding = new System.Windows.Forms.Padding(6);
            this.tabDependencies.Size = new System.Drawing.Size(692, 520);
            this.tabDependencies.TabIndex = 6;
            this.tabDependencies.Text = "Dependencies";
            this.tabDependencies.UseVisualStyleBackColor = true;
            //
            // dgvDependencies
            //
            this.dgvDependencies.AllowUserToAddRows = false;
            this.dgvDependencies.AllowUserToDeleteRows = false;
            this.dgvDependencies.AllowUserToResizeRows = false;
            this.dgvDependencies.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvDependencies.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvDependencies.Margin = new System.Windows.Forms.Padding(0);
            this.dgvDependencies.Name = "dgvDependencies";
            this.dgvDependencies.ReadOnly = true;
            this.dgvDependencies.RowHeadersVisible = false;
            this.dgvDependencies.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvDependencies.Size = new System.Drawing.Size(680, 400);
            this.dgvDependencies.TabIndex = 0;
            //
            // tabProperties
            //
            this.tabProperties.Controls.Add(this.dgvProperties);
            this.tabProperties.Name = "tabProperties";
            this.tabProperties.Padding = new System.Windows.Forms.Padding(6);
            this.tabProperties.Size = new System.Drawing.Size(692, 520);
            this.tabProperties.TabIndex = 7;
            this.tabProperties.Text = "Properties";
            this.tabProperties.UseVisualStyleBackColor = true;
            //
            // dgvProperties
            //
            this.dgvProperties.AllowUserToAddRows = false;
            this.dgvProperties.AllowUserToDeleteRows = false;
            this.dgvProperties.AllowUserToResizeRows = false;
            this.dgvProperties.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvProperties.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvProperties.Margin = new System.Windows.Forms.Padding(0);
            this.dgvProperties.Name = "dgvProperties";
            this.dgvProperties.ReadOnly = true;
            this.dgvProperties.RowHeadersVisible = false;
            this.dgvProperties.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvProperties.Size = new System.Drawing.Size(680, 400);
            this.dgvProperties.TabIndex = 0;
            //
            // tabParameters
            //
            this.tabParameters.Controls.Add(this.dgvParameters);
            this.tabParameters.Name = "tabParameters";
            this.tabParameters.Padding = new System.Windows.Forms.Padding(6);
            this.tabParameters.Size = new System.Drawing.Size(692, 520);
            this.tabParameters.TabIndex = 8;
            this.tabParameters.Text = "Parameters";
            this.tabParameters.UseVisualStyleBackColor = true;
            //
            // dgvParameters
            //
            this.dgvParameters.AllowUserToAddRows = false;
            this.dgvParameters.AllowUserToDeleteRows = false;
            this.dgvParameters.AllowUserToResizeRows = false;
            this.dgvParameters.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvParameters.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvParameters.Margin = new System.Windows.Forms.Padding(0);
            this.dgvParameters.Name = "dgvParameters";
            this.dgvParameters.ReadOnly = true;
            this.dgvParameters.RowHeadersVisible = false;
            this.dgvParameters.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvParameters.Size = new System.Drawing.Size(680, 400);
            this.dgvParameters.TabIndex = 0;
            //
            // tabDefinition
            //
            this.tabDefinition.Controls.Add(this.rtbDefinition);
            this.tabDefinition.Controls.Add(this.lblDefinitionNote);
            this.tabDefinition.Name = "tabDefinition";
            this.tabDefinition.Padding = new System.Windows.Forms.Padding(6);
            this.tabDefinition.Size = new System.Drawing.Size(692, 520);
            this.tabDefinition.TabIndex = 9;
            this.tabDefinition.Text = "Definition";
            this.tabDefinition.UseVisualStyleBackColor = true;
            //
            // rtbDefinition
            //
            this.rtbDefinition.BackColor = System.Drawing.Color.White;
            this.rtbDefinition.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.rtbDefinition.DetectUrls = false;
            this.rtbDefinition.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rtbDefinition.Font = new System.Drawing.Font("Consolas", 9.75F);
            this.rtbDefinition.Name = "rtbDefinition";
            this.rtbDefinition.ReadOnly = true;
            this.rtbDefinition.Size = new System.Drawing.Size(680, 480);
            this.rtbDefinition.TabIndex = 0;
            this.rtbDefinition.Text = "";
            this.rtbDefinition.WordWrap = false;
            //
            // lblDefinitionNote
            //
            this.lblDefinitionNote.AutoEllipsis = true;
            this.lblDefinitionNote.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblDefinitionNote.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblDefinitionNote.Name = "lblDefinitionNote";
            this.lblDefinitionNote.Size = new System.Drawing.Size(400, 26);
            this.lblDefinitionNote.TabIndex = 1;
            this.lblDefinitionNote.UseMnemonic = false;
            //
            // cmsTree
            //
            this.cmsTree.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.miOpenData,
            this.miOpenQuery,
            this.miExportTable,
            this.miImportTable,
            this.miSeparator,
            this.miCopyName,
            this.miRefreshNode});
            this.cmsTree.Name = "cmsTree";
            this.cmsTree.Size = new System.Drawing.Size(261, 142);
            this.cmsTree.Opening += new System.ComponentModel.CancelEventHandler(this.CmsTree_Opening);
            //
            // miOpenData
            //
            this.miOpenData.Name = "miOpenData";
            this.miOpenData.Size = new System.Drawing.Size(260, 22);
            this.miOpenData.Text = "&Open";
            this.miOpenData.ShortcutKeyDisplayString = "Enter";
            this.miOpenData.Click += new System.EventHandler(this.MiOpenData_Click);
            //
            // miOpenQuery
            //
            this.miOpenQuery.Name = "miOpenQuery";
            this.miOpenQuery.Size = new System.Drawing.Size(260, 22);
            this.miOpenQuery.Text = "Script SELECT TOP 1000 in &Query Editor";
            this.miOpenQuery.Click += new System.EventHandler(this.MiOpenQuery_Click);
            //
            // miExportTable
            //
            this.miExportTable.Name = "miExportTable";
            this.miExportTable.Size = new System.Drawing.Size(260, 22);
            this.miExportTable.Text = "&Export data...";
            this.miExportTable.Click += new System.EventHandler(this.MiExportTable_Click);
            //
            // miImportTable
            //
            this.miImportTable.Name = "miImportTable";
            this.miImportTable.Size = new System.Drawing.Size(260, 22);
            this.miImportTable.Text = "&Import data...";
            this.miImportTable.Click += new System.EventHandler(this.MiImportTable_Click);
            //
            // miSeparator
            //
            this.miSeparator.Name = "miSeparator";
            this.miSeparator.Size = new System.Drawing.Size(257, 6);
            //
            // miCopyName
            //
            this.miCopyName.Name = "miCopyName";
            this.miCopyName.Size = new System.Drawing.Size(260, 22);
            this.miCopyName.Text = "&Copy name";
            this.miCopyName.Click += new System.EventHandler(this.MiCopyName_Click);
            //
            // miRefreshNode
            //
            this.miRefreshNode.Name = "miRefreshNode";
            this.miRefreshNode.Size = new System.Drawing.Size(260, 22);
            this.miRefreshNode.Text = "&Refresh";
            this.miRefreshNode.ShortcutKeyDisplayString = "F5";
            this.miRefreshNode.Click += new System.EventHandler(this.MiRefreshNode_Click);
            //
            // saveRowsDialog
            //
            this.saveRowsDialog.Filter = "CSV file (*.csv)|*.csv|Excel workbook (*.xlsx)|*.xlsx|JSON file (*.json)|*.json|XML file (*.xml)|*.xml|SQL INSERT script (*.sql)|*.sql";
            this.saveRowsDialog.Title = "Export the selected rows";
            //
            // DatabaseExplorerForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.ClientSize = new System.Drawing.Size(1108, 760);
            this.Controls.Add(this.tlpRoot);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.KeyPreview = true;
            this.Name = "DatabaseExplorerForm";
            this.Text = "Database Explorer";
            ((System.ComponentModel.ISupportInitialize)(this.dgvFilters)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvData)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvColumns)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvKeys)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvForeignKeys)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvIndexes)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvConstraints)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvDependencies)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvProperties)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvParameters)).EndInit();
            this.splitMain.Panel1.ResumeLayout(false);
            this.splitMain.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).EndInit();
            this.cmsTree.ResumeLayout(false);
            this.tabDefinition.ResumeLayout(false);
            this.tabDefinition.PerformLayout();
            this.tabParameters.ResumeLayout(false);
            this.tabParameters.PerformLayout();
            this.tabProperties.ResumeLayout(false);
            this.tabProperties.PerformLayout();
            this.tabDependencies.ResumeLayout(false);
            this.tabDependencies.PerformLayout();
            this.tabConstraints.ResumeLayout(false);
            this.tabConstraints.PerformLayout();
            this.tabIndexes.ResumeLayout(false);
            this.tabIndexes.PerformLayout();
            this.tabForeignKeys.ResumeLayout(false);
            this.tabForeignKeys.PerformLayout();
            this.tabKeys.ResumeLayout(false);
            this.tabKeys.PerformLayout();
            this.tabColumns.ResumeLayout(false);
            this.tabColumns.PerformLayout();
            this.flpDataActions.ResumeLayout(false);
            this.flpDataActions.PerformLayout();
            this.flpPaging.ResumeLayout(false);
            this.flpPaging.PerformLayout();
            this.flpFilterActions.ResumeLayout(false);
            this.flpFilterActions.PerformLayout();
            this.tlpFilters.ResumeLayout(false);
            this.tlpFilters.PerformLayout();
            this.flpEditTools.ResumeLayout(false);
            this.flpEditTools.PerformLayout();
            this.flpDataTools.ResumeLayout(false);
            this.flpDataTools.PerformLayout();
            this.tlpData.ResumeLayout(false);
            this.tlpData.PerformLayout();
            this.tabData.ResumeLayout(false);
            this.tabData.PerformLayout();
            this.tabObject.ResumeLayout(false);
            this.tabObject.PerformLayout();
            this.tlpObject.ResumeLayout(false);
            this.tlpObject.PerformLayout();
            this.cardObject.ResumeLayout(false);
            this.cardObject.PerformLayout();
            this.tlpTree.ResumeLayout(false);
            this.tlpTree.PerformLayout();
            this.cardTree.ResumeLayout(false);
            this.cardTree.PerformLayout();
            this.splitMain.ResumeLayout(false);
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
        private System.Windows.Forms.SplitContainer splitMain;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardTree;
        private System.Windows.Forms.TableLayoutPanel tlpTree;
        private System.Windows.Forms.Label lblTreeTitle;
        private System.Windows.Forms.TextBox txtFilter;
        private System.Windows.Forms.TreeView tvObjects;
        private System.Windows.Forms.Label lblTreeInfo;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardObject;
        private System.Windows.Forms.TableLayoutPanel tlpObject;
        private System.Windows.Forms.Label lblObjectTitle;
        private System.Windows.Forms.Label lblObjectInfo;
        private System.Windows.Forms.TabControl tabObject;
        private System.Windows.Forms.TabPage tabData;
        private System.Windows.Forms.TableLayoutPanel tlpData;
        private System.Windows.Forms.FlowLayoutPanel flpDataTools;
        private System.Windows.Forms.Label lblSearch;
        private System.Windows.Forms.TextBox txtSearch;
        private System.Windows.Forms.Button btnSearch;
        private System.Windows.Forms.Button btnFilters;
        private System.Windows.Forms.Button btnReload;
        private System.Windows.Forms.Label lblSortInfo;
        private System.Windows.Forms.FlowLayoutPanel flpEditTools;
        private System.Windows.Forms.CheckBox chkEditMode;
        private System.Windows.Forms.Button btnAddRow;
        private System.Windows.Forms.Button btnDeleteRows;
        private System.Windows.Forms.Button btnSetNull;
        private System.Windows.Forms.Button btnSave;
        private System.Windows.Forms.Button btnDiscard;
        private System.Windows.Forms.Label lblEditInfo;
        private System.Windows.Forms.TableLayoutPanel tlpFilters;
        private System.Windows.Forms.DataGridView dgvFilters;
        private System.Windows.Forms.FlowLayoutPanel flpFilterActions;
        private System.Windows.Forms.ComboBox cboMatch;
        private System.Windows.Forms.Button btnApplyFilters;
        private System.Windows.Forms.Button btnClearFilters;
        private System.Windows.Forms.Label lblFilterNote;
        private System.Windows.Forms.DataGridViewComboBoxColumn colFilterColumn;
        private System.Windows.Forms.DataGridViewComboBoxColumn colFilterOperator;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFilterValue;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFilterValue2;
        private System.Windows.Forms.DataGridView dgvData;
        private System.Windows.Forms.FlowLayoutPanel flpPaging;
        private System.Windows.Forms.Button btnFirst;
        private System.Windows.Forms.Button btnPrevious;
        private System.Windows.Forms.Button btnNext;
        private System.Windows.Forms.Button btnLast;
        private System.Windows.Forms.Label lblPageSize;
        private System.Windows.Forms.ComboBox cboPageSize;
        private System.Windows.Forms.Label lblRows;
        private System.Windows.Forms.FlowLayoutPanel flpDataActions;
        private System.Windows.Forms.Button btnCopy;
        private System.Windows.Forms.Button btnExportRows;
        private System.Windows.Forms.Button btnExportTable;
        private System.Windows.Forms.Button btnImport;
        private System.Windows.Forms.Button btnOpenQuery;
        private System.Windows.Forms.TabPage tabColumns;
        private System.Windows.Forms.DataGridView dgvColumns;
        private System.Windows.Forms.TabPage tabKeys;
        private System.Windows.Forms.DataGridView dgvKeys;
        private System.Windows.Forms.TabPage tabForeignKeys;
        private System.Windows.Forms.DataGridView dgvForeignKeys;
        private System.Windows.Forms.TabPage tabIndexes;
        private System.Windows.Forms.DataGridView dgvIndexes;
        private System.Windows.Forms.TabPage tabConstraints;
        private System.Windows.Forms.DataGridView dgvConstraints;
        private System.Windows.Forms.TabPage tabDependencies;
        private System.Windows.Forms.DataGridView dgvDependencies;
        private System.Windows.Forms.TabPage tabProperties;
        private System.Windows.Forms.DataGridView dgvProperties;
        private System.Windows.Forms.TabPage tabParameters;
        private System.Windows.Forms.DataGridView dgvParameters;
        private System.Windows.Forms.TabPage tabDefinition;
        private System.Windows.Forms.RichTextBox rtbDefinition;
        private System.Windows.Forms.Label lblDefinitionNote;
        private System.Windows.Forms.ContextMenuStrip cmsTree;
        private System.Windows.Forms.ToolStripMenuItem miOpenData;
        private System.Windows.Forms.ToolStripMenuItem miOpenQuery;
        private System.Windows.Forms.ToolStripMenuItem miExportTable;
        private System.Windows.Forms.ToolStripMenuItem miImportTable;
        private System.Windows.Forms.ToolStripSeparator miSeparator;
        private System.Windows.Forms.ToolStripMenuItem miCopyName;
        private System.Windows.Forms.ToolStripMenuItem miRefreshNode;
        private System.Windows.Forms.ToolTip toolTip;
        private System.Windows.Forms.SaveFileDialog saveRowsDialog;
    }
}
