namespace DatabaseBackupRestoreTool.UI.Forms
{
    partial class DashboardForm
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
            System.Windows.Forms.DataGridViewCellStyle messageCellStyle = new System.Windows.Forms.DataGridViewCellStyle();
            this.tlpRoot = new System.Windows.Forms.TableLayoutPanel();
            this.tlpWelcome = new System.Windows.Forms.TableLayoutPanel();
            this.pnlWelcomeText = new System.Windows.Forms.Panel();
            this.lblWelcomeSubtitle = new System.Windows.Forms.Label();
            this.lblWelcome = new System.Windows.Forms.Label();
            this.flpWelcomeActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnRefresh = new System.Windows.Forms.Button();
            this.btnContinue = new System.Windows.Forms.Button();
            this.tlpKpis = new System.Windows.Forms.TableLayoutPanel();
            this.kpiConnection = new DatabaseBackupRestoreTool.UI.Controls.KpiCard();
            this.kpiRepository = new DatabaseBackupRestoreTool.UI.Controls.KpiCard();
            this.kpiScripts = new DatabaseBackupRestoreTool.UI.Controls.KpiCard();
            this.kpiExecution = new DatabaseBackupRestoreTool.UI.Controls.KpiCard();
            this.tlpMiddle = new System.Windows.Forms.TableLayoutPanel();
            this.cardWorkflow = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpWorkflowSteps = new System.Windows.Forms.TableLayoutPanel();
            this.pnlWorkflowHeader = new System.Windows.Forms.Panel();
            this.pbWorkflow = new DatabaseBackupRestoreTool.UI.Controls.ThinProgressBar();
            this.lblWorkflowProgress = new System.Windows.Forms.Label();
            this.lblWorkflowTitle = new System.Windows.Forms.Label();
            this.cardSystem = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.tlpSystemInfo = new System.Windows.Forms.TableLayoutPanel();
            this.flpSystemActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnOpenScriptsFolder = new System.Windows.Forms.Button();
            this.btnOpenLogsFolder = new System.Windows.Forms.Button();
            this.lblAppDbMessage = new System.Windows.Forms.Label();
            this.lblSystemTitle = new System.Windows.Forms.Label();
            this.cardActivity = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.dgvActivity = new System.Windows.Forms.DataGridView();
            this.colTime = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colLevel = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colSource = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colMessage = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.pnlActivityHeader = new System.Windows.Forms.Panel();
            this.lblActivityTitle = new System.Windows.Forms.Label();
            this.btnOpenLogFile = new System.Windows.Forms.Button();
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.tlpRoot.SuspendLayout();
            this.tlpWelcome.SuspendLayout();
            this.pnlWelcomeText.SuspendLayout();
            this.flpWelcomeActions.SuspendLayout();
            this.tlpKpis.SuspendLayout();
            this.tlpMiddle.SuspendLayout();
            this.cardWorkflow.SuspendLayout();
            this.pnlWorkflowHeader.SuspendLayout();
            this.cardSystem.SuspendLayout();
            this.flpSystemActions.SuspendLayout();
            this.cardActivity.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvActivity)).BeginInit();
            this.pnlActivityHeader.SuspendLayout();
            this.SuspendLayout();
            //
            // tlpRoot
            //
            this.tlpRoot.ColumnCount = 1;
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRoot.Controls.Add(this.tlpWelcome, 0, 0);
            this.tlpRoot.Controls.Add(this.tlpKpis, 0, 1);
            this.tlpRoot.Controls.Add(this.tlpMiddle, 0, 2);
            this.tlpRoot.Controls.Add(this.cardActivity, 0, 3);
            this.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpRoot.Location = new System.Drawing.Point(0, 0);
            this.tlpRoot.Name = "tlpRoot";
            this.tlpRoot.Padding = new System.Windows.Forms.Padding(24, 18, 24, 20);
            this.tlpRoot.RowCount = 4;
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 100F));
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 180F));
            this.tlpRoot.Size = new System.Drawing.Size(1108, 727);
            this.tlpRoot.TabIndex = 0;
            //
            // tlpWelcome
            //
            this.tlpWelcome.AutoSize = true;
            this.tlpWelcome.ColumnCount = 2;
            this.tlpWelcome.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpWelcome.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpWelcome.Controls.Add(this.pnlWelcomeText, 0, 0);
            this.tlpWelcome.Controls.Add(this.flpWelcomeActions, 1, 0);
            this.tlpWelcome.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpWelcome.Location = new System.Drawing.Point(24, 18);
            this.tlpWelcome.Margin = new System.Windows.Forms.Padding(0, 0, 0, 14);
            this.tlpWelcome.Name = "tlpWelcome";
            this.tlpWelcome.RowCount = 1;
            this.tlpWelcome.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpWelcome.Size = new System.Drawing.Size(1060, 52);
            this.tlpWelcome.TabIndex = 0;
            //
            // pnlWelcomeText
            //
            this.pnlWelcomeText.Controls.Add(this.lblWelcomeSubtitle);
            this.pnlWelcomeText.Controls.Add(this.lblWelcome);
            this.pnlWelcomeText.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlWelcomeText.Location = new System.Drawing.Point(0, 0);
            this.pnlWelcomeText.Margin = new System.Windows.Forms.Padding(0);
            this.pnlWelcomeText.Name = "pnlWelcomeText";
            this.pnlWelcomeText.Size = new System.Drawing.Size(700, 52);
            this.pnlWelcomeText.TabIndex = 0;
            //
            // lblWelcomeSubtitle
            //
            this.lblWelcomeSubtitle.AutoEllipsis = true;
            this.lblWelcomeSubtitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblWelcomeSubtitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(71)))), ((int)(((byte)(85)))), ((int)(((byte)(105)))));
            this.lblWelcomeSubtitle.Location = new System.Drawing.Point(0, 28);
            this.lblWelcomeSubtitle.Name = "lblWelcomeSubtitle";
            this.lblWelcomeSubtitle.Size = new System.Drawing.Size(700, 22);
            this.lblWelcomeSubtitle.TabIndex = 1;
            this.lblWelcomeSubtitle.Text = "Loading workflow status...";
            //
            // lblWelcome
            //
            this.lblWelcome.AutoEllipsis = true;
            this.lblWelcome.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblWelcome.Font = new System.Drawing.Font("Segoe UI Semibold", 12F);
            this.lblWelcome.Location = new System.Drawing.Point(0, 0);
            this.lblWelcome.Name = "lblWelcome";
            this.lblWelcome.Size = new System.Drawing.Size(700, 28);
            this.lblWelcome.TabIndex = 0;
            this.lblWelcome.Text = "Welcome";
            //
            // flpWelcomeActions
            //
            this.flpWelcomeActions.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.flpWelcomeActions.AutoSize = true;
            this.flpWelcomeActions.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.flpWelcomeActions.Controls.Add(this.btnRefresh);
            this.flpWelcomeActions.Controls.Add(this.btnContinue);
            this.flpWelcomeActions.Location = new System.Drawing.Point(740, 7);
            this.flpWelcomeActions.Margin = new System.Windows.Forms.Padding(12, 0, 0, 0);
            this.flpWelcomeActions.Name = "flpWelcomeActions";
            this.flpWelcomeActions.Size = new System.Drawing.Size(320, 38);
            this.flpWelcomeActions.TabIndex = 1;
            this.flpWelcomeActions.WrapContents = false;
            //
            // btnRefresh
            //
            this.btnRefresh.AutoSize = true;
            this.btnRefresh.Location = new System.Drawing.Point(0, 2);
            this.btnRefresh.Margin = new System.Windows.Forms.Padding(0, 2, 8, 2);
            this.btnRefresh.MinimumSize = new System.Drawing.Size(96, 34);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Padding = new System.Windows.Forms.Padding(8, 0, 8, 0);
            this.btnRefresh.Size = new System.Drawing.Size(96, 34);
            this.btnRefresh.TabIndex = 0;
            this.btnRefresh.Text = "&Refresh";
            this.btnRefresh.Click += new System.EventHandler(this.BtnRefresh_Click);
            //
            // btnContinue
            //
            this.btnContinue.AutoSize = true;
            this.btnContinue.Location = new System.Drawing.Point(104, 2);
            this.btnContinue.Margin = new System.Windows.Forms.Padding(0, 2, 0, 2);
            this.btnContinue.MinimumSize = new System.Drawing.Size(180, 34);
            this.btnContinue.Name = "btnContinue";
            this.btnContinue.Padding = new System.Windows.Forms.Padding(10, 0, 10, 0);
            this.btnContinue.Size = new System.Drawing.Size(216, 34);
            this.btnContinue.TabIndex = 1;
            this.btnContinue.Text = "Continue";
            this.btnContinue.Click += new System.EventHandler(this.BtnContinue_Click);
            //
            // tlpKpis
            //
            this.tlpKpis.ColumnCount = 4;
            this.tlpKpis.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tlpKpis.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tlpKpis.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tlpKpis.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tlpKpis.Controls.Add(this.kpiConnection, 0, 0);
            this.tlpKpis.Controls.Add(this.kpiRepository, 1, 0);
            this.tlpKpis.Controls.Add(this.kpiScripts, 2, 0);
            this.tlpKpis.Controls.Add(this.kpiExecution, 3, 0);
            this.tlpKpis.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpKpis.Location = new System.Drawing.Point(24, 84);
            this.tlpKpis.Margin = new System.Windows.Forms.Padding(0);
            this.tlpKpis.Name = "tlpKpis";
            this.tlpKpis.RowCount = 1;
            this.tlpKpis.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpKpis.Size = new System.Drawing.Size(1060, 100);
            this.tlpKpis.TabIndex = 1;
            //
            // kpiConnection
            //
            this.kpiConnection.Caption = "Active connection";
            this.kpiConnection.Dock = System.Windows.Forms.DockStyle.Fill;
            this.kpiConnection.Location = new System.Drawing.Point(0, 0);
            this.kpiConnection.Margin = new System.Windows.Forms.Padding(0, 0, 12, 0);
            this.kpiConnection.Name = "kpiConnection";
            this.kpiConnection.Size = new System.Drawing.Size(253, 100);
            this.kpiConnection.TabIndex = 0;
            //
            // kpiRepository
            //
            this.kpiRepository.Caption = "Repository and branch";
            this.kpiRepository.Dock = System.Windows.Forms.DockStyle.Fill;
            this.kpiRepository.Location = new System.Drawing.Point(265, 0);
            this.kpiRepository.Margin = new System.Windows.Forms.Padding(0, 0, 12, 0);
            this.kpiRepository.Name = "kpiRepository";
            this.kpiRepository.Size = new System.Drawing.Size(253, 100);
            this.kpiRepository.TabIndex = 1;
            //
            // kpiScripts
            //
            this.kpiScripts.Caption = "SQL scripts";
            this.kpiScripts.Dock = System.Windows.Forms.DockStyle.Fill;
            this.kpiScripts.Location = new System.Drawing.Point(530, 0);
            this.kpiScripts.Margin = new System.Windows.Forms.Padding(0, 0, 12, 0);
            this.kpiScripts.Name = "kpiScripts";
            this.kpiScripts.Size = new System.Drawing.Size(253, 100);
            this.kpiScripts.TabIndex = 2;
            //
            // kpiExecution
            //
            this.kpiExecution.Caption = "Last execution";
            this.kpiExecution.Dock = System.Windows.Forms.DockStyle.Fill;
            this.kpiExecution.Location = new System.Drawing.Point(795, 0);
            this.kpiExecution.Margin = new System.Windows.Forms.Padding(0);
            this.kpiExecution.Name = "kpiExecution";
            this.kpiExecution.Size = new System.Drawing.Size(265, 100);
            this.kpiExecution.TabIndex = 3;
            //
            // tlpMiddle
            //
            this.tlpMiddle.ColumnCount = 2;
            this.tlpMiddle.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 58F));
            this.tlpMiddle.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 42F));
            this.tlpMiddle.Controls.Add(this.cardWorkflow, 0, 0);
            this.tlpMiddle.Controls.Add(this.cardSystem, 1, 0);
            this.tlpMiddle.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpMiddle.Location = new System.Drawing.Point(24, 220);
            this.tlpMiddle.Margin = new System.Windows.Forms.Padding(0, 14, 0, 0);
            this.tlpMiddle.Name = "tlpMiddle";
            this.tlpMiddle.RowCount = 1;
            this.tlpMiddle.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpMiddle.Size = new System.Drawing.Size(1060, 253);
            this.tlpMiddle.TabIndex = 2;
            //
            // cardWorkflow
            //
            this.cardWorkflow.Controls.Add(this.tlpWorkflowSteps);
            this.cardWorkflow.Controls.Add(this.pnlWorkflowHeader);
            this.cardWorkflow.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardWorkflow.Location = new System.Drawing.Point(0, 0);
            this.cardWorkflow.Margin = new System.Windows.Forms.Padding(0, 0, 12, 0);
            this.cardWorkflow.Name = "cardWorkflow";
            this.cardWorkflow.Padding = new System.Windows.Forms.Padding(16, 12, 16, 10);
            this.cardWorkflow.Size = new System.Drawing.Size(602, 253);
            this.cardWorkflow.TabIndex = 0;
            //
            // tlpWorkflowSteps
            //
            this.tlpWorkflowSteps.AutoScroll = true;
            this.tlpWorkflowSteps.BackColor = System.Drawing.Color.White;
            this.tlpWorkflowSteps.ColumnCount = 2;
            this.tlpWorkflowSteps.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpWorkflowSteps.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpWorkflowSteps.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpWorkflowSteps.Location = new System.Drawing.Point(16, 72);
            this.tlpWorkflowSteps.Name = "tlpWorkflowSteps";
            this.tlpWorkflowSteps.RowCount = 1;
            this.tlpWorkflowSteps.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 38F));
            this.tlpWorkflowSteps.Size = new System.Drawing.Size(570, 169);
            this.tlpWorkflowSteps.TabIndex = 1;
            //
            // pnlWorkflowHeader
            //
            this.pnlWorkflowHeader.BackColor = System.Drawing.Color.White;
            this.pnlWorkflowHeader.Controls.Add(this.pbWorkflow);
            this.pnlWorkflowHeader.Controls.Add(this.lblWorkflowProgress);
            this.pnlWorkflowHeader.Controls.Add(this.lblWorkflowTitle);
            this.pnlWorkflowHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlWorkflowHeader.Location = new System.Drawing.Point(16, 14);
            this.pnlWorkflowHeader.Name = "pnlWorkflowHeader";
            this.pnlWorkflowHeader.Padding = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.pnlWorkflowHeader.Size = new System.Drawing.Size(570, 52);
            this.pnlWorkflowHeader.TabIndex = 0;
            //
            // pbWorkflow
            //
            this.pbWorkflow.Dock = System.Windows.Forms.DockStyle.Top;
            this.pbWorkflow.Location = new System.Drawing.Point(0, 42);
            this.pbWorkflow.Maximum = 12;
            this.pbWorkflow.Name = "pbWorkflow";
            this.pbWorkflow.Size = new System.Drawing.Size(570, 6);
            this.pbWorkflow.TabIndex = 2;
            //
            // lblWorkflowProgress
            //
            this.lblWorkflowProgress.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblWorkflowProgress.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblWorkflowProgress.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(100)))), ((int)(((byte)(116)))), ((int)(((byte)(139)))));
            this.lblWorkflowProgress.Location = new System.Drawing.Point(0, 24);
            this.lblWorkflowProgress.Name = "lblWorkflowProgress";
            this.lblWorkflowProgress.Size = new System.Drawing.Size(570, 18);
            this.lblWorkflowProgress.TabIndex = 1;
            this.lblWorkflowProgress.Text = "0 of 12 steps completed";
            //
            // lblWorkflowTitle
            //
            this.lblWorkflowTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblWorkflowTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblWorkflowTitle.Location = new System.Drawing.Point(0, 0);
            this.lblWorkflowTitle.Name = "lblWorkflowTitle";
            this.lblWorkflowTitle.Size = new System.Drawing.Size(570, 24);
            this.lblWorkflowTitle.TabIndex = 0;
            this.lblWorkflowTitle.Text = "Workflow";
            //
            // cardSystem
            //
            this.cardSystem.Controls.Add(this.tlpSystemInfo);
            this.cardSystem.Controls.Add(this.flpSystemActions);
            this.cardSystem.Controls.Add(this.lblAppDbMessage);
            this.cardSystem.Controls.Add(this.lblSystemTitle);
            this.cardSystem.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardSystem.Location = new System.Drawing.Point(614, 0);
            this.cardSystem.Margin = new System.Windows.Forms.Padding(0);
            this.cardSystem.Name = "cardSystem";
            this.cardSystem.Padding = new System.Windows.Forms.Padding(16, 14, 16, 12);
            this.cardSystem.Size = new System.Drawing.Size(446, 253);
            this.cardSystem.TabIndex = 1;
            //
            // tlpSystemInfo
            //
            this.tlpSystemInfo.AutoScroll = true;
            this.tlpSystemInfo.BackColor = System.Drawing.Color.White;
            this.tlpSystemInfo.ColumnCount = 2;
            this.tlpSystemInfo.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 118F));
            this.tlpSystemInfo.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpSystemInfo.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpSystemInfo.Location = new System.Drawing.Point(16, 80);
            this.tlpSystemInfo.Name = "tlpSystemInfo";
            this.tlpSystemInfo.RowCount = 1;
            this.tlpSystemInfo.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 26F));
            this.tlpSystemInfo.Size = new System.Drawing.Size(414, 121);
            this.tlpSystemInfo.TabIndex = 2;
            //
            // flpSystemActions
            //
            this.flpSystemActions.BackColor = System.Drawing.Color.White;
            this.flpSystemActions.Controls.Add(this.btnOpenScriptsFolder);
            this.flpSystemActions.Controls.Add(this.btnOpenLogsFolder);
            this.flpSystemActions.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.flpSystemActions.Location = new System.Drawing.Point(16, 201);
            this.flpSystemActions.Name = "flpSystemActions";
            this.flpSystemActions.Padding = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.flpSystemActions.Size = new System.Drawing.Size(414, 40);
            this.flpSystemActions.TabIndex = 3;
            this.flpSystemActions.WrapContents = false;
            //
            // btnOpenScriptsFolder
            //
            this.btnOpenScriptsFolder.AutoSize = true;
            this.btnOpenScriptsFolder.Location = new System.Drawing.Point(0, 6);
            this.btnOpenScriptsFolder.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this.btnOpenScriptsFolder.MinimumSize = new System.Drawing.Size(0, 30);
            this.btnOpenScriptsFolder.Name = "btnOpenScriptsFolder";
            this.btnOpenScriptsFolder.Size = new System.Drawing.Size(140, 30);
            this.btnOpenScriptsFolder.TabIndex = 0;
            this.btnOpenScriptsFolder.Text = "Open &scripts folder";
            this.btnOpenScriptsFolder.Click += new System.EventHandler(this.BtnOpenScriptsFolder_Click);
            //
            // btnOpenLogsFolder
            //
            this.btnOpenLogsFolder.AutoSize = true;
            this.btnOpenLogsFolder.Location = new System.Drawing.Point(148, 6);
            this.btnOpenLogsFolder.Margin = new System.Windows.Forms.Padding(0);
            this.btnOpenLogsFolder.MinimumSize = new System.Drawing.Size(0, 30);
            this.btnOpenLogsFolder.Name = "btnOpenLogsFolder";
            this.btnOpenLogsFolder.Size = new System.Drawing.Size(130, 30);
            this.btnOpenLogsFolder.TabIndex = 1;
            this.btnOpenLogsFolder.Text = "Open &logs folder";
            this.btnOpenLogsFolder.Click += new System.EventHandler(this.BtnOpenLogsFolder_Click);
            //
            // lblAppDbMessage
            //
            this.lblAppDbMessage.AutoEllipsis = true;
            this.lblAppDbMessage.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(254)))), ((int)(((byte)(243)))), ((int)(((byte)(199)))));
            this.lblAppDbMessage.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblAppDbMessage.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(180)))), ((int)(((byte)(83)))), ((int)(((byte)(9)))));
            this.lblAppDbMessage.Location = new System.Drawing.Point(16, 46);
            this.lblAppDbMessage.Name = "lblAppDbMessage";
            this.lblAppDbMessage.Padding = new System.Windows.Forms.Padding(6, 2, 6, 2);
            this.lblAppDbMessage.Size = new System.Drawing.Size(414, 34);
            this.lblAppDbMessage.TabIndex = 1;
            this.lblAppDbMessage.Text = "Application database message";
            this.lblAppDbMessage.Visible = false;
            //
            // lblSystemTitle
            //
            this.lblSystemTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblSystemTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblSystemTitle.Location = new System.Drawing.Point(16, 14);
            this.lblSystemTitle.Name = "lblSystemTitle";
            this.lblSystemTitle.Size = new System.Drawing.Size(414, 32);
            this.lblSystemTitle.TabIndex = 0;
            this.lblSystemTitle.Text = "System status";
            //
            // cardActivity
            //
            this.cardActivity.Controls.Add(this.dgvActivity);
            this.cardActivity.Controls.Add(this.pnlActivityHeader);
            this.cardActivity.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardActivity.Location = new System.Drawing.Point(24, 487);
            this.cardActivity.Margin = new System.Windows.Forms.Padding(0, 14, 0, 0);
            this.cardActivity.Name = "cardActivity";
            this.cardActivity.Padding = new System.Windows.Forms.Padding(16, 12, 16, 12);
            this.cardActivity.Size = new System.Drawing.Size(1060, 180);
            this.cardActivity.TabIndex = 3;
            //
            // dgvActivity
            //
            this.dgvActivity.AllowUserToAddRows = false;
            this.dgvActivity.AllowUserToDeleteRows = false;
            this.dgvActivity.AllowUserToResizeRows = false;
            this.dgvActivity.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.None;
            this.dgvActivity.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvActivity.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colTime,
            this.colLevel,
            this.colSource,
            this.colMessage});
            this.dgvActivity.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvActivity.Location = new System.Drawing.Point(16, 48);
            this.dgvActivity.Name = "dgvActivity";
            this.dgvActivity.ReadOnly = true;
            this.dgvActivity.RowHeadersVisible = false;
            this.dgvActivity.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvActivity.Size = new System.Drawing.Size(1028, 120);
            this.dgvActivity.TabIndex = 1;
            this.dgvActivity.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.DgvActivity_CellFormatting);
            //
            // colTime
            //
            this.colTime.HeaderText = "Time";
            this.colTime.Name = "colTime";
            this.colTime.ReadOnly = true;
            this.colTime.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colTime.Width = 90;
            //
            // colLevel
            //
            this.colLevel.HeaderText = "Level";
            this.colLevel.Name = "colLevel";
            this.colLevel.ReadOnly = true;
            this.colLevel.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colLevel.Width = 96;
            //
            // colSource
            //
            this.colSource.HeaderText = "Source";
            this.colSource.Name = "colSource";
            this.colSource.ReadOnly = true;
            this.colSource.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colSource.Width = 170;
            //
            // colMessage
            //
            this.colMessage.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            messageCellStyle.WrapMode = System.Windows.Forms.DataGridViewTriState.False;
            this.colMessage.DefaultCellStyle = messageCellStyle;
            this.colMessage.HeaderText = "Message";
            this.colMessage.Name = "colMessage";
            this.colMessage.ReadOnly = true;
            this.colMessage.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // pnlActivityHeader
            //
            this.pnlActivityHeader.BackColor = System.Drawing.Color.White;
            this.pnlActivityHeader.Controls.Add(this.lblActivityTitle);
            this.pnlActivityHeader.Controls.Add(this.btnOpenLogFile);
            this.pnlActivityHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlActivityHeader.Location = new System.Drawing.Point(16, 12);
            this.pnlActivityHeader.Name = "pnlActivityHeader";
            this.pnlActivityHeader.Padding = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.pnlActivityHeader.Size = new System.Drawing.Size(1028, 36);
            this.pnlActivityHeader.TabIndex = 0;
            //
            // lblActivityTitle
            //
            this.lblActivityTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblActivityTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblActivityTitle.Location = new System.Drawing.Point(0, 0);
            this.lblActivityTitle.Name = "lblActivityTitle";
            this.lblActivityTitle.Size = new System.Drawing.Size(898, 30);
            this.lblActivityTitle.TabIndex = 0;
            this.lblActivityTitle.Text = "Recent activity";
            this.lblActivityTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // btnOpenLogFile
            //
            this.btnOpenLogFile.Dock = System.Windows.Forms.DockStyle.Right;
            this.btnOpenLogFile.Location = new System.Drawing.Point(898, 0);
            this.btnOpenLogFile.Name = "btnOpenLogFile";
            this.btnOpenLogFile.Size = new System.Drawing.Size(130, 30);
            this.btnOpenLogFile.TabIndex = 1;
            this.btnOpenLogFile.Text = "Open &today\'s log";
            this.btnOpenLogFile.Click += new System.EventHandler(this.BtnOpenLogFile_Click);
            //
            // DashboardForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.ClientSize = new System.Drawing.Size(1108, 727);
            this.Controls.Add(this.tlpRoot);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "DashboardForm";
            this.Text = "Dashboard";
            this.Load += new System.EventHandler(this.DashboardForm_Load);
            this.tlpRoot.ResumeLayout(false);
            this.tlpRoot.PerformLayout();
            this.tlpWelcome.ResumeLayout(false);
            this.tlpWelcome.PerformLayout();
            this.pnlWelcomeText.ResumeLayout(false);
            this.flpWelcomeActions.ResumeLayout(false);
            this.flpWelcomeActions.PerformLayout();
            this.tlpKpis.ResumeLayout(false);
            this.tlpMiddle.ResumeLayout(false);
            this.cardWorkflow.ResumeLayout(false);
            this.pnlWorkflowHeader.ResumeLayout(false);
            this.cardSystem.ResumeLayout(false);
            this.flpSystemActions.ResumeLayout(false);
            this.flpSystemActions.PerformLayout();
            this.cardActivity.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvActivity)).EndInit();
            this.pnlActivityHeader.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlpRoot;
        private System.Windows.Forms.TableLayoutPanel tlpWelcome;
        private System.Windows.Forms.Panel pnlWelcomeText;
        private System.Windows.Forms.Label lblWelcomeSubtitle;
        private System.Windows.Forms.Label lblWelcome;
        private System.Windows.Forms.FlowLayoutPanel flpWelcomeActions;
        private System.Windows.Forms.Button btnRefresh;
        private System.Windows.Forms.Button btnContinue;
        private System.Windows.Forms.TableLayoutPanel tlpKpis;
        private DatabaseBackupRestoreTool.UI.Controls.KpiCard kpiConnection;
        private DatabaseBackupRestoreTool.UI.Controls.KpiCard kpiRepository;
        private DatabaseBackupRestoreTool.UI.Controls.KpiCard kpiScripts;
        private DatabaseBackupRestoreTool.UI.Controls.KpiCard kpiExecution;
        private System.Windows.Forms.TableLayoutPanel tlpMiddle;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardWorkflow;
        private System.Windows.Forms.TableLayoutPanel tlpWorkflowSteps;
        private System.Windows.Forms.Panel pnlWorkflowHeader;
        private DatabaseBackupRestoreTool.UI.Controls.ThinProgressBar pbWorkflow;
        private System.Windows.Forms.Label lblWorkflowProgress;
        private System.Windows.Forms.Label lblWorkflowTitle;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardSystem;
        private System.Windows.Forms.TableLayoutPanel tlpSystemInfo;
        private System.Windows.Forms.FlowLayoutPanel flpSystemActions;
        private System.Windows.Forms.Button btnOpenScriptsFolder;
        private System.Windows.Forms.Button btnOpenLogsFolder;
        private System.Windows.Forms.Label lblAppDbMessage;
        private System.Windows.Forms.Label lblSystemTitle;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardActivity;
        private System.Windows.Forms.DataGridView dgvActivity;
        private System.Windows.Forms.DataGridViewTextBoxColumn colTime;
        private System.Windows.Forms.DataGridViewTextBoxColumn colLevel;
        private System.Windows.Forms.DataGridViewTextBoxColumn colSource;
        private System.Windows.Forms.DataGridViewTextBoxColumn colMessage;
        private System.Windows.Forms.Panel pnlActivityHeader;
        private System.Windows.Forms.Label lblActivityTitle;
        private System.Windows.Forms.Button btnOpenLogFile;
        private System.Windows.Forms.ToolTip toolTip;
    }
}
