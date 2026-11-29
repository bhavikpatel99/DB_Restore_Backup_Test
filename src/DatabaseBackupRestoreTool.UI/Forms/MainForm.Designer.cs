namespace DatabaseBackupRestoreTool.UI.Forms
{
    partial class MainForm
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
            this.pnlSidebar = new System.Windows.Forms.Panel();
            this.pnlNavigation = new System.Windows.Forms.Panel();
            this.pnlBrand = new System.Windows.Forms.Panel();
            this.pnlBrandText = new System.Windows.Forms.Panel();
            this.lblBrandSubtitle = new System.Windows.Forms.Label();
            this.lblBrandTitle = new System.Windows.Forms.Label();
            this.picBrandLogo = new System.Windows.Forms.PictureBox();
            this.pnlSidebarFooter = new System.Windows.Forms.Panel();
            this.lblUserDetail = new System.Windows.Forms.Label();
            this.lblUserName = new System.Windows.Forms.Label();
            this.pnlMain = new System.Windows.Forms.Panel();
            this.pnlContent = new System.Windows.Forms.Panel();
            this.pnlHeader = new System.Windows.Forms.Panel();
            this.pnlHeaderText = new System.Windows.Forms.Panel();
            this.lblPageSubtitle = new System.Windows.Forms.Label();
            this.lblPageTitle = new System.Windows.Forms.Label();
            this.flpHeaderStatus = new System.Windows.Forms.FlowLayoutPanel();
            this.badgeAppDatabase = new DatabaseBackupRestoreTool.UI.Controls.StatusBadge();
            this.badgeConnection = new DatabaseBackupRestoreTool.UI.Controls.StatusBadge();
            this.statusStrip = new System.Windows.Forms.StatusStrip();
            this.tsslStatus = new System.Windows.Forms.ToolStripStatusLabel();
            this.tsslAppDatabase = new System.Windows.Forms.ToolStripStatusLabel();
            this.tsslConnection = new System.Windows.Forms.ToolStripStatusLabel();
            this.tsslVersion = new System.Windows.Forms.ToolStripStatusLabel();
            this.tsslClock = new System.Windows.Forms.ToolStripStatusLabel();
            this.clockTimer = new System.Windows.Forms.Timer(this.components);
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.pnlSidebar.SuspendLayout();
            this.pnlBrand.SuspendLayout();
            this.pnlBrandText.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.picBrandLogo)).BeginInit();
            this.pnlSidebarFooter.SuspendLayout();
            this.pnlMain.SuspendLayout();
            this.pnlHeader.SuspendLayout();
            this.pnlHeaderText.SuspendLayout();
            this.flpHeaderStatus.SuspendLayout();
            this.statusStrip.SuspendLayout();
            this.SuspendLayout();
            //
            // pnlSidebar
            //
            this.pnlSidebar.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.pnlSidebar.Controls.Add(this.pnlNavigation);
            this.pnlSidebar.Controls.Add(this.pnlBrand);
            this.pnlSidebar.Controls.Add(this.pnlSidebarFooter);
            this.pnlSidebar.Dock = System.Windows.Forms.DockStyle.Left;
            this.pnlSidebar.Location = new System.Drawing.Point(0, 0);
            this.pnlSidebar.Name = "pnlSidebar";
            this.pnlSidebar.Size = new System.Drawing.Size(236, 799);
            this.pnlSidebar.TabIndex = 0;
            //
            // pnlNavigation
            //
            this.pnlNavigation.AutoScroll = true;
            this.pnlNavigation.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlNavigation.Location = new System.Drawing.Point(0, 76);
            this.pnlNavigation.Name = "pnlNavigation";
            this.pnlNavigation.Padding = new System.Windows.Forms.Padding(0, 4, 0, 8);
            this.pnlNavigation.Size = new System.Drawing.Size(236, 659);
            this.pnlNavigation.TabIndex = 1;
            //
            // pnlBrand
            //
            this.pnlBrand.Controls.Add(this.pnlBrandText);
            this.pnlBrand.Controls.Add(this.picBrandLogo);
            this.pnlBrand.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlBrand.Location = new System.Drawing.Point(0, 0);
            this.pnlBrand.Name = "pnlBrand";
            this.pnlBrand.Padding = new System.Windows.Forms.Padding(18, 18, 8, 14);
            this.pnlBrand.Size = new System.Drawing.Size(236, 76);
            this.pnlBrand.TabIndex = 0;
            //
            // pnlBrandText
            //
            this.pnlBrandText.Controls.Add(this.lblBrandSubtitle);
            this.pnlBrandText.Controls.Add(this.lblBrandTitle);
            this.pnlBrandText.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlBrandText.Location = new System.Drawing.Point(54, 18);
            this.pnlBrandText.Name = "pnlBrandText";
            this.pnlBrandText.Padding = new System.Windows.Forms.Padding(10, 0, 0, 0);
            this.pnlBrandText.Size = new System.Drawing.Size(174, 44);
            this.pnlBrandText.TabIndex = 1;
            //
            // lblBrandSubtitle
            //
            this.lblBrandSubtitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblBrandSubtitle.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblBrandSubtitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(148)))), ((int)(((byte)(163)))), ((int)(((byte)(184)))));
            this.lblBrandSubtitle.Location = new System.Drawing.Point(10, 22);
            this.lblBrandSubtitle.Name = "lblBrandSubtitle";
            this.lblBrandSubtitle.Size = new System.Drawing.Size(164, 18);
            this.lblBrandSubtitle.TabIndex = 1;
            this.lblBrandSubtitle.Text = "Restore && Script Testing";
            //
            // lblBrandTitle
            //
            this.lblBrandTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblBrandTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblBrandTitle.ForeColor = System.Drawing.Color.White;
            this.lblBrandTitle.Location = new System.Drawing.Point(10, 0);
            this.lblBrandTitle.Name = "lblBrandTitle";
            this.lblBrandTitle.Size = new System.Drawing.Size(164, 22);
            this.lblBrandTitle.TabIndex = 0;
            this.lblBrandTitle.Text = "Database Backup";
            //
            // picBrandLogo
            //
            this.picBrandLogo.Dock = System.Windows.Forms.DockStyle.Left;
            this.picBrandLogo.Location = new System.Drawing.Point(18, 18);
            this.picBrandLogo.Name = "picBrandLogo";
            this.picBrandLogo.Size = new System.Drawing.Size(36, 44);
            this.picBrandLogo.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.picBrandLogo.TabIndex = 0;
            this.picBrandLogo.TabStop = false;
            //
            // pnlSidebarFooter
            //
            this.pnlSidebarFooter.Controls.Add(this.lblUserDetail);
            this.pnlSidebarFooter.Controls.Add(this.lblUserName);
            this.pnlSidebarFooter.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlSidebarFooter.Location = new System.Drawing.Point(0, 735);
            this.pnlSidebarFooter.Name = "pnlSidebarFooter";
            this.pnlSidebarFooter.Padding = new System.Windows.Forms.Padding(20, 12, 12, 8);
            this.pnlSidebarFooter.Size = new System.Drawing.Size(236, 64);
            this.pnlSidebarFooter.TabIndex = 2;
            this.pnlSidebarFooter.Paint += new System.Windows.Forms.PaintEventHandler(this.PnlSidebarFooter_Paint);
            //
            // lblUserDetail
            //
            this.lblUserDetail.AutoEllipsis = true;
            this.lblUserDetail.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblUserDetail.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblUserDetail.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(148)))), ((int)(((byte)(163)))), ((int)(((byte)(184)))));
            this.lblUserDetail.Location = new System.Drawing.Point(20, 34);
            this.lblUserDetail.Name = "lblUserDetail";
            this.lblUserDetail.Size = new System.Drawing.Size(204, 18);
            this.lblUserDetail.TabIndex = 1;
            this.lblUserDetail.Text = "MACHINE";
            //
            // lblUserName
            //
            this.lblUserName.AutoEllipsis = true;
            this.lblUserName.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblUserName.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.lblUserName.ForeColor = System.Drawing.Color.White;
            this.lblUserName.Location = new System.Drawing.Point(20, 12);
            this.lblUserName.Name = "lblUserName";
            this.lblUserName.Size = new System.Drawing.Size(204, 22);
            this.lblUserName.TabIndex = 0;
            this.lblUserName.Text = "User";
            //
            // pnlMain
            //
            this.pnlMain.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.pnlMain.Controls.Add(this.pnlContent);
            this.pnlMain.Controls.Add(this.pnlHeader);
            this.pnlMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlMain.Location = new System.Drawing.Point(236, 0);
            this.pnlMain.Name = "pnlMain";
            this.pnlMain.Size = new System.Drawing.Size(1108, 799);
            this.pnlMain.TabIndex = 1;
            //
            // pnlContent
            //
            this.pnlContent.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlContent.Location = new System.Drawing.Point(0, 72);
            this.pnlContent.Name = "pnlContent";
            this.pnlContent.Size = new System.Drawing.Size(1108, 727);
            this.pnlContent.TabIndex = 1;
            //
            // pnlHeader
            //
            this.pnlHeader.BackColor = System.Drawing.Color.White;
            this.pnlHeader.Controls.Add(this.pnlHeaderText);
            this.pnlHeader.Controls.Add(this.flpHeaderStatus);
            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Location = new System.Drawing.Point(0, 0);
            this.pnlHeader.Name = "pnlHeader";
            this.pnlHeader.Padding = new System.Windows.Forms.Padding(24, 10, 20, 10);
            this.pnlHeader.Size = new System.Drawing.Size(1108, 72);
            this.pnlHeader.TabIndex = 0;
            this.pnlHeader.Paint += new System.Windows.Forms.PaintEventHandler(this.PnlHeader_Paint);
            //
            // pnlHeaderText
            //
            this.pnlHeaderText.Controls.Add(this.lblPageSubtitle);
            this.pnlHeaderText.Controls.Add(this.lblPageTitle);
            this.pnlHeaderText.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlHeaderText.Location = new System.Drawing.Point(24, 10);
            this.pnlHeaderText.Name = "pnlHeaderText";
            this.pnlHeaderText.Size = new System.Drawing.Size(644, 52);
            this.pnlHeaderText.TabIndex = 0;
            //
            // lblPageSubtitle
            //
            this.lblPageSubtitle.AutoEllipsis = true;
            this.lblPageSubtitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblPageSubtitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(100)))), ((int)(((byte)(116)))), ((int)(((byte)(139)))));
            this.lblPageSubtitle.Location = new System.Drawing.Point(0, 30);
            this.lblPageSubtitle.Name = "lblPageSubtitle";
            this.lblPageSubtitle.Size = new System.Drawing.Size(644, 20);
            this.lblPageSubtitle.TabIndex = 1;
            this.lblPageSubtitle.Text = "Page description";
            //
            // lblPageTitle
            //
            this.lblPageTitle.AutoEllipsis = true;
            this.lblPageTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblPageTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 15.75F);
            this.lblPageTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(23)))), ((int)(((byte)(42)))));
            this.lblPageTitle.Location = new System.Drawing.Point(0, 0);
            this.lblPageTitle.Name = "lblPageTitle";
            this.lblPageTitle.Size = new System.Drawing.Size(644, 30);
            this.lblPageTitle.TabIndex = 0;
            this.lblPageTitle.Text = "Dashboard";
            //
            // flpHeaderStatus
            //
            this.flpHeaderStatus.AutoSize = true;
            this.flpHeaderStatus.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.flpHeaderStatus.Controls.Add(this.badgeAppDatabase);
            this.flpHeaderStatus.Controls.Add(this.badgeConnection);
            this.flpHeaderStatus.Dock = System.Windows.Forms.DockStyle.Right;
            this.flpHeaderStatus.Location = new System.Drawing.Point(668, 10);
            this.flpHeaderStatus.Name = "flpHeaderStatus";
            this.flpHeaderStatus.Padding = new System.Windows.Forms.Padding(0, 12, 0, 0);
            this.flpHeaderStatus.Size = new System.Drawing.Size(420, 52);
            this.flpHeaderStatus.TabIndex = 1;
            this.flpHeaderStatus.WrapContents = false;
            //
            // badgeAppDatabase
            //
            this.badgeAppDatabase.Location = new System.Drawing.Point(3, 15);
            this.badgeAppDatabase.Margin = new System.Windows.Forms.Padding(3, 3, 8, 3);
            this.badgeAppDatabase.Name = "badgeAppDatabase";
            this.badgeAppDatabase.TabIndex = 0;
            this.badgeAppDatabase.Text = "App DB: Checking...";
            //
            // badgeConnection
            //
            this.badgeConnection.Location = new System.Drawing.Point(180, 15);
            this.badgeConnection.Name = "badgeConnection";
            this.badgeConnection.TabIndex = 1;
            this.badgeConnection.Text = "Not connected";
            //
            // statusStrip
            //
            this.statusStrip.BackColor = System.Drawing.Color.White;
            this.statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.tsslStatus,
            this.tsslAppDatabase,
            this.tsslConnection,
            this.tsslVersion,
            this.tsslClock});
            this.statusStrip.Location = new System.Drawing.Point(0, 799);
            this.statusStrip.Name = "statusStrip";
            this.statusStrip.Size = new System.Drawing.Size(1344, 22);
            this.statusStrip.TabIndex = 2;
            //
            // tsslStatus
            //
            this.tsslStatus.Name = "tsslStatus";
            this.tsslStatus.Size = new System.Drawing.Size(1000, 17);
            this.tsslStatus.Spring = true;
            this.tsslStatus.Text = "Ready";
            this.tsslStatus.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // tsslAppDatabase
            //
            this.tsslAppDatabase.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Left;
            this.tsslAppDatabase.Name = "tsslAppDatabase";
            this.tsslAppDatabase.Padding = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.tsslAppDatabase.Text = "App DB: -";
            //
            // tsslConnection
            //
            this.tsslConnection.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Left;
            this.tsslConnection.Name = "tsslConnection";
            this.tsslConnection.Padding = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.tsslConnection.Text = "Not connected";
            //
            // tsslVersion
            //
            this.tsslVersion.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Left;
            this.tsslVersion.Name = "tsslVersion";
            this.tsslVersion.Padding = new System.Windows.Forms.Padding(6, 0, 6, 0);
            this.tsslVersion.Text = "v1.0.0";
            //
            // tsslClock
            //
            this.tsslClock.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Left;
            this.tsslClock.Name = "tsslClock";
            this.tsslClock.Padding = new System.Windows.Forms.Padding(6, 0, 0, 0);
            this.tsslClock.Text = "00:00";
            //
            // clockTimer
            //
            this.clockTimer.Interval = 1000;
            this.clockTimer.Tick += new System.EventHandler(this.ClockTimer_Tick);
            //
            // MainForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.ClientSize = new System.Drawing.Size(1344, 821);
            this.Controls.Add(this.pnlMain);
            this.Controls.Add(this.pnlSidebar);
            this.Controls.Add(this.statusStrip);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.KeyPreview = true;
            this.MinimumSize = new System.Drawing.Size(1100, 700);
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Database Backup Restore Tool";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.MainForm_FormClosing);
            this.Load += new System.EventHandler(this.MainForm_Load);
            this.pnlSidebar.ResumeLayout(false);
            this.pnlBrand.ResumeLayout(false);
            this.pnlBrandText.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.picBrandLogo)).EndInit();
            this.pnlSidebarFooter.ResumeLayout(false);
            this.pnlMain.ResumeLayout(false);
            this.pnlHeader.ResumeLayout(false);
            this.pnlHeader.PerformLayout();
            this.pnlHeaderText.ResumeLayout(false);
            this.flpHeaderStatus.ResumeLayout(false);
            this.statusStrip.ResumeLayout(false);
            this.statusStrip.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Panel pnlSidebar;
        private System.Windows.Forms.Panel pnlNavigation;
        private System.Windows.Forms.Panel pnlBrand;
        private System.Windows.Forms.Panel pnlBrandText;
        private System.Windows.Forms.Label lblBrandSubtitle;
        private System.Windows.Forms.Label lblBrandTitle;
        private System.Windows.Forms.PictureBox picBrandLogo;
        private System.Windows.Forms.Panel pnlSidebarFooter;
        private System.Windows.Forms.Label lblUserDetail;
        private System.Windows.Forms.Label lblUserName;
        private System.Windows.Forms.Panel pnlMain;
        private System.Windows.Forms.Panel pnlContent;
        private System.Windows.Forms.Panel pnlHeader;
        private System.Windows.Forms.Panel pnlHeaderText;
        private System.Windows.Forms.Label lblPageSubtitle;
        private System.Windows.Forms.Label lblPageTitle;
        private System.Windows.Forms.FlowLayoutPanel flpHeaderStatus;
        private DatabaseBackupRestoreTool.UI.Controls.StatusBadge badgeAppDatabase;
        private DatabaseBackupRestoreTool.UI.Controls.StatusBadge badgeConnection;
        private System.Windows.Forms.StatusStrip statusStrip;
        private System.Windows.Forms.ToolStripStatusLabel tsslStatus;
        private System.Windows.Forms.ToolStripStatusLabel tsslAppDatabase;
        private System.Windows.Forms.ToolStripStatusLabel tsslConnection;
        private System.Windows.Forms.ToolStripStatusLabel tsslVersion;
        private System.Windows.Forms.ToolStripStatusLabel tsslClock;
        private System.Windows.Forms.Timer clockTimer;
        private System.Windows.Forms.ToolTip toolTip;
    }
}
