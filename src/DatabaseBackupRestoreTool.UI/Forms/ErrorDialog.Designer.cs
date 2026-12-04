namespace DatabaseBackupRestoreTool.UI.Forms
{
    partial class ErrorDialog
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
            this.picIcon = new System.Windows.Forms.PictureBox();
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblMessage = new System.Windows.Forms.Label();
            this.lblErrorId = new System.Windows.Forms.Label();
            this.txtDetails = new System.Windows.Forms.TextBox();
            this.flpButtons = new System.Windows.Forms.FlowLayoutPanel();
            this.btnClose = new System.Windows.Forms.Button();
            this.btnCopy = new System.Windows.Forms.Button();
            this.btnOpenLogs = new System.Windows.Forms.Button();
            this.btnDetails = new System.Windows.Forms.Button();
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.tlpRoot.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.picIcon)).BeginInit();
            this.flpButtons.SuspendLayout();
            this.SuspendLayout();
            //
            // tlpRoot
            //
            this.tlpRoot.ColumnCount = 2;
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 52F));
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRoot.Controls.Add(this.picIcon, 0, 0);
            this.tlpRoot.Controls.Add(this.lblTitle, 1, 0);
            this.tlpRoot.Controls.Add(this.lblMessage, 1, 1);
            this.tlpRoot.Controls.Add(this.lblErrorId, 1, 2);
            this.tlpRoot.Controls.Add(this.txtDetails, 0, 3);
            this.tlpRoot.Controls.Add(this.flpButtons, 0, 4);
            this.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpRoot.Location = new System.Drawing.Point(0, 0);
            this.tlpRoot.Name = "tlpRoot";
            this.tlpRoot.Padding = new System.Windows.Forms.Padding(16, 16, 16, 12);
            this.tlpRoot.RowCount = 5;
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 48F));
            this.tlpRoot.Size = new System.Drawing.Size(620, 252);
            this.tlpRoot.TabIndex = 0;
            //
            // picIcon
            //
            this.picIcon.Location = new System.Drawing.Point(16, 16);
            this.picIcon.Margin = new System.Windows.Forms.Padding(0, 0, 12, 0);
            this.picIcon.Name = "picIcon";
            this.tlpRoot.SetRowSpan(this.picIcon, 2);
            this.picIcon.Size = new System.Drawing.Size(32, 32);
            this.picIcon.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.picIcon.TabIndex = 0;
            this.picIcon.TabStop = false;
            //
            // lblTitle
            //
            this.lblTitle.AutoEllipsis = true;
            this.lblTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblTitle.Margin = new System.Windows.Forms.Padding(0);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(536, 30);
            this.lblTitle.TabIndex = 1;
            this.lblTitle.Text = "Unexpected error";
            this.lblTitle.UseMnemonic = false;
            //
            // lblMessage
            //
            this.lblMessage.AutoSize = true;
            this.lblMessage.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblMessage.Margin = new System.Windows.Forms.Padding(0, 0, 0, 8);
            this.lblMessage.MaximumSize = new System.Drawing.Size(536, 0);
            this.lblMessage.Name = "lblMessage";
            this.lblMessage.Size = new System.Drawing.Size(536, 15);
            this.lblMessage.TabIndex = 2;
            this.lblMessage.UseMnemonic = false;
            //
            // lblErrorId
            //
            this.lblErrorId.AutoEllipsis = true;
            this.lblErrorId.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblErrorId.Margin = new System.Windows.Forms.Padding(0);
            this.lblErrorId.Name = "lblErrorId";
            this.lblErrorId.Size = new System.Drawing.Size(536, 30);
            this.lblErrorId.TabIndex = 3;
            this.lblErrorId.UseMnemonic = false;
            //
            // txtDetails
            //
            this.tlpRoot.SetColumnSpan(this.txtDetails, 2);
            this.txtDetails.BackColor = System.Drawing.Color.White;
            this.txtDetails.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtDetails.Font = new System.Drawing.Font("Consolas", 8.25F);
            this.txtDetails.Margin = new System.Windows.Forms.Padding(0, 4, 0, 4);
            this.txtDetails.Multiline = true;
            this.txtDetails.Name = "txtDetails";
            this.txtDetails.ReadOnly = true;
            this.txtDetails.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            this.txtDetails.Size = new System.Drawing.Size(588, 80);
            this.txtDetails.TabIndex = 4;
            this.txtDetails.WordWrap = false;
            //
            // flpButtons
            //
            this.tlpRoot.SetColumnSpan(this.flpButtons, 2);
            this.flpButtons.Controls.Add(this.btnClose);
            this.flpButtons.Controls.Add(this.btnCopy);
            this.flpButtons.Controls.Add(this.btnOpenLogs);
            this.flpButtons.Controls.Add(this.btnDetails);
            this.flpButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this.flpButtons.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            this.flpButtons.Name = "flpButtons";
            this.flpButtons.Size = new System.Drawing.Size(588, 40);
            this.flpButtons.TabIndex = 0;
            //
            // btnClose
            //
            this.btnClose.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.btnClose.Margin = new System.Windows.Forms.Padding(8, 0, 0, 0);
            this.btnClose.Name = "btnClose";
            this.btnClose.Size = new System.Drawing.Size(96, 32);
            this.btnClose.TabIndex = 0;
            this.btnClose.Text = "&OK";
            //
            // btnCopy
            //
            this.btnCopy.Margin = new System.Windows.Forms.Padding(8, 0, 0, 0);
            this.btnCopy.Name = "btnCopy";
            this.btnCopy.Size = new System.Drawing.Size(116, 32);
            this.btnCopy.TabIndex = 1;
            this.btnCopy.Text = "&Copy Details";
            this.btnCopy.Click += new System.EventHandler(this.BtnCopy_Click);
            //
            // btnOpenLogs
            //
            this.btnOpenLogs.Margin = new System.Windows.Forms.Padding(8, 0, 0, 0);
            this.btnOpenLogs.Name = "btnOpenLogs";
            this.btnOpenLogs.Size = new System.Drawing.Size(130, 32);
            this.btnOpenLogs.TabIndex = 2;
            this.btnOpenLogs.Text = "Open &Log Folder";
            this.btnOpenLogs.Click += new System.EventHandler(this.BtnOpenLogs_Click);
            //
            // btnDetails
            //
            this.btnDetails.Margin = new System.Windows.Forms.Padding(0);
            this.btnDetails.Name = "btnDetails";
            this.btnDetails.Size = new System.Drawing.Size(116, 32);
            this.btnDetails.TabIndex = 3;
            this.btnDetails.Text = "Show &Details";
            this.btnDetails.Click += new System.EventHandler(this.BtnDetails_Click);
            //
            // ErrorDialog
            //
            this.AcceptButton = this.btnClose;
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.CancelButton = this.btnClose;
            this.ClientSize = new System.Drawing.Size(620, 252);
            this.Controls.Add(this.tlpRoot);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.Sizable;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.MinimumSize = new System.Drawing.Size(520, 220);
            this.Name = "ErrorDialog";
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Error";
            this.tlpRoot.ResumeLayout(false);
            this.tlpRoot.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.picIcon)).EndInit();
            this.flpButtons.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlpRoot;
        private System.Windows.Forms.PictureBox picIcon;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblMessage;
        private System.Windows.Forms.Label lblErrorId;
        private System.Windows.Forms.TextBox txtDetails;
        private System.Windows.Forms.FlowLayoutPanel flpButtons;
        private System.Windows.Forms.Button btnClose;
        private System.Windows.Forms.Button btnCopy;
        private System.Windows.Forms.Button btnOpenLogs;
        private System.Windows.Forms.Button btnDetails;
        private System.Windows.Forms.ToolTip toolTip;
    }
}
