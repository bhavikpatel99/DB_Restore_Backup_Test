namespace DatabaseBackupRestoreTool.UI.Forms
{
    partial class ModulePlaceholderForm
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
            this.tlpRoot = new System.Windows.Forms.TableLayoutPanel();
            this.cardModule = new DatabaseBackupRestoreTool.UI.Controls.CardPanel();
            this.lblFeatures = new System.Windows.Forms.Label();
            this.flpActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnBackToDashboard = new System.Windows.Forms.Button();
            this.lblFeaturesHeader = new System.Windows.Forms.Label();
            this.lblDescription = new System.Windows.Forms.Label();
            this.flpBadges = new System.Windows.Forms.FlowLayoutPanel();
            this.badgePhase = new DatabaseBackupRestoreTool.UI.Controls.StatusBadge();
            this.badgeForm = new DatabaseBackupRestoreTool.UI.Controls.StatusBadge();
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblIcon = new System.Windows.Forms.Label();
            this.tlpRoot.SuspendLayout();
            this.cardModule.SuspendLayout();
            this.flpActions.SuspendLayout();
            this.flpBadges.SuspendLayout();
            this.SuspendLayout();
            //
            // tlpRoot
            //
            this.tlpRoot.ColumnCount = 3;
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 680F));
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpRoot.Controls.Add(this.cardModule, 1, 1);
            this.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpRoot.Location = new System.Drawing.Point(0, 0);
            this.tlpRoot.Name = "tlpRoot";
            this.tlpRoot.Padding = new System.Windows.Forms.Padding(24);
            this.tlpRoot.RowCount = 3;
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 40F));
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 470F));
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 60F));
            this.tlpRoot.Size = new System.Drawing.Size(1108, 727);
            this.tlpRoot.TabIndex = 0;
            //
            // cardModule
            //
            this.cardModule.Controls.Add(this.lblFeatures);
            this.cardModule.Controls.Add(this.flpActions);
            this.cardModule.Controls.Add(this.lblFeaturesHeader);
            this.cardModule.Controls.Add(this.lblDescription);
            this.cardModule.Controls.Add(this.flpBadges);
            this.cardModule.Controls.Add(this.lblTitle);
            this.cardModule.Controls.Add(this.lblIcon);
            this.cardModule.Dock = System.Windows.Forms.DockStyle.Fill;
            this.cardModule.Location = new System.Drawing.Point(214, 104);
            this.cardModule.Margin = new System.Windows.Forms.Padding(0);
            this.cardModule.Name = "cardModule";
            this.cardModule.Padding = new System.Windows.Forms.Padding(32, 24, 32, 20);
            this.cardModule.Size = new System.Drawing.Size(680, 470);
            this.cardModule.TabIndex = 0;
            //
            // lblFeatures
            //
            this.lblFeatures.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblFeatures.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(71)))), ((int)(((byte)(85)))), ((int)(((byte)(105)))));
            this.lblFeatures.Location = new System.Drawing.Point(32, 252);
            this.lblFeatures.Name = "lblFeatures";
            this.lblFeatures.Size = new System.Drawing.Size(616, 154);
            this.lblFeatures.TabIndex = 5;
            this.lblFeatures.Text = "Features";
            this.lblFeatures.UseMnemonic = false;
            //
            // flpActions
            //
            this.flpActions.Controls.Add(this.btnBackToDashboard);
            this.flpActions.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.flpActions.Location = new System.Drawing.Point(32, 406);
            this.flpActions.Name = "flpActions";
            this.flpActions.Size = new System.Drawing.Size(616, 44);
            this.flpActions.TabIndex = 6;
            this.flpActions.WrapContents = false;
            //
            // btnBackToDashboard
            //
            this.btnBackToDashboard.AutoSize = true;
            this.btnBackToDashboard.Location = new System.Drawing.Point(0, 6);
            this.btnBackToDashboard.Margin = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.btnBackToDashboard.MinimumSize = new System.Drawing.Size(160, 34);
            this.btnBackToDashboard.Name = "btnBackToDashboard";
            this.btnBackToDashboard.Size = new System.Drawing.Size(160, 34);
            this.btnBackToDashboard.TabIndex = 0;
            this.btnBackToDashboard.Text = "&Back to dashboard";
            this.btnBackToDashboard.Click += new System.EventHandler(this.BtnBackToDashboard_Click);
            //
            // lblFeaturesHeader
            //
            this.lblFeaturesHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblFeaturesHeader.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.lblFeaturesHeader.Location = new System.Drawing.Point(32, 222);
            this.lblFeaturesHeader.Name = "lblFeaturesHeader";
            this.lblFeaturesHeader.Size = new System.Drawing.Size(616, 30);
            this.lblFeaturesHeader.TabIndex = 4;
            this.lblFeaturesHeader.Text = "Planned capabilities";
            this.lblFeaturesHeader.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            //
            // lblDescription
            //
            this.lblDescription.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblDescription.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(71)))), ((int)(((byte)(85)))), ((int)(((byte)(105)))));
            this.lblDescription.Location = new System.Drawing.Point(32, 160);
            this.lblDescription.Name = "lblDescription";
            this.lblDescription.Size = new System.Drawing.Size(616, 62);
            this.lblDescription.TabIndex = 3;
            this.lblDescription.Text = "Description";
            this.lblDescription.UseMnemonic = false;
            //
            // flpBadges
            //
            this.flpBadges.Controls.Add(this.badgePhase);
            this.flpBadges.Controls.Add(this.badgeForm);
            this.flpBadges.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpBadges.Location = new System.Drawing.Point(32, 124);
            this.flpBadges.Name = "flpBadges";
            this.flpBadges.Size = new System.Drawing.Size(616, 36);
            this.flpBadges.TabIndex = 2;
            this.flpBadges.WrapContents = false;
            //
            // badgePhase
            //
            this.badgePhase.Kind = DatabaseBackupRestoreTool.UI.Models.BadgeKind.Info;
            this.badgePhase.Location = new System.Drawing.Point(0, 4);
            this.badgePhase.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this.badgePhase.Name = "badgePhase";
            this.badgePhase.TabIndex = 0;
            this.badgePhase.Text = "Planned";
            //
            // badgeForm
            //
            this.badgeForm.Location = new System.Drawing.Point(90, 4);
            this.badgeForm.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.badgeForm.Name = "badgeForm";
            this.badgeForm.ShowDot = false;
            this.badgeForm.TabIndex = 1;
            this.badgeForm.Text = "Form";
            //
            // lblTitle
            //
            this.lblTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 15.75F);
            this.lblTitle.Location = new System.Drawing.Point(32, 88);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(616, 36);
            this.lblTitle.TabIndex = 1;
            this.lblTitle.Text = "Module";
            this.lblTitle.UseMnemonic = false;
            //
            // lblIcon
            //
            this.lblIcon.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblIcon.Location = new System.Drawing.Point(32, 24);
            this.lblIcon.Name = "lblIcon";
            this.lblIcon.Size = new System.Drawing.Size(616, 64);
            this.lblIcon.TabIndex = 0;
            this.lblIcon.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // ModulePlaceholderForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(241)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.ClientSize = new System.Drawing.Size(1108, 727);
            this.Controls.Add(this.tlpRoot);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "ModulePlaceholderForm";
            this.Text = "Module";
            this.tlpRoot.ResumeLayout(false);
            this.cardModule.ResumeLayout(false);
            this.flpActions.ResumeLayout(false);
            this.flpActions.PerformLayout();
            this.flpBadges.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlpRoot;
        private DatabaseBackupRestoreTool.UI.Controls.CardPanel cardModule;
        private System.Windows.Forms.Label lblFeatures;
        private System.Windows.Forms.FlowLayoutPanel flpActions;
        private System.Windows.Forms.Button btnBackToDashboard;
        private System.Windows.Forms.Label lblFeaturesHeader;
        private System.Windows.Forms.Label lblDescription;
        private System.Windows.Forms.FlowLayoutPanel flpBadges;
        private DatabaseBackupRestoreTool.UI.Controls.StatusBadge badgePhase;
        private DatabaseBackupRestoreTool.UI.Controls.StatusBadge badgeForm;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblIcon;
    }
}
