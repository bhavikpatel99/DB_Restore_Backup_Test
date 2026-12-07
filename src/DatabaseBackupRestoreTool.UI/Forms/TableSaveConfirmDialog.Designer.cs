namespace DatabaseBackupRestoreTool.UI.Forms
{
    partial class TableSaveConfirmDialog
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
            this.tlpMain = new System.Windows.Forms.TableLayoutPanel();
            this.lblHeading = new System.Windows.Forms.Label();
            this.lblTarget = new System.Windows.Forms.Label();
            this.lblSummaryHeader = new System.Windows.Forms.Label();
            this.rtbSummary = new System.Windows.Forms.RichTextBox();
            this.lblBackup = new System.Windows.Forms.Label();
            this.chkAcknowledge = new System.Windows.Forms.CheckBox();
            this.pnlConfirm = new System.Windows.Forms.Panel();
            this.txtConfirm = new System.Windows.Forms.TextBox();
            this.lblConfirm = new System.Windows.Forms.Label();
            this.flpButtons = new System.Windows.Forms.FlowLayoutPanel();
            this.btnCancel = new System.Windows.Forms.Button();
            this.btnSave = new System.Windows.Forms.Button();
            this.tlpMain.SuspendLayout();
            this.pnlConfirm.SuspendLayout();
            this.flpButtons.SuspendLayout();
            this.SuspendLayout();
            //
            // tlpMain
            //
            this.tlpMain.ColumnCount = 1;
            this.tlpMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpMain.Controls.Add(this.lblHeading, 0, 0);
            this.tlpMain.Controls.Add(this.lblTarget, 0, 1);
            this.tlpMain.Controls.Add(this.lblSummaryHeader, 0, 2);
            this.tlpMain.Controls.Add(this.rtbSummary, 0, 3);
            this.tlpMain.Controls.Add(this.lblBackup, 0, 4);
            this.tlpMain.Controls.Add(this.chkAcknowledge, 0, 5);
            this.tlpMain.Controls.Add(this.pnlConfirm, 0, 6);
            this.tlpMain.Controls.Add(this.flpButtons, 0, 7);
            this.tlpMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpMain.Name = "tlpMain";
            this.tlpMain.Padding = new System.Windows.Forms.Padding(18, 12, 18, 8);
            this.tlpMain.RowCount = 8;
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 28F));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 48F));
            this.tlpMain.TabIndex = 0;
            //
            // lblHeading
            //
            this.lblHeading.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblHeading.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblHeading.Margin = new System.Windows.Forms.Padding(0);
            this.lblHeading.Name = "lblHeading";
            this.lblHeading.TabIndex = 0;
            this.lblHeading.Text = "Confirm the changes";
            this.lblHeading.UseMnemonic = false;
            //
            // lblTarget
            //
            this.lblTarget.AutoSize = true;
            this.lblTarget.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.lblTarget.Name = "lblTarget";
            this.lblTarget.TabIndex = 1;
            this.lblTarget.Text = "";
            this.lblTarget.UseMnemonic = false;
            this.lblTarget.MaximumSize = new System.Drawing.Size(640, 0);
            //
            // lblSummaryHeader
            //
            this.lblSummaryHeader.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblSummaryHeader.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.lblSummaryHeader.Margin = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.lblSummaryHeader.Name = "lblSummaryHeader";
            this.lblSummaryHeader.TabIndex = 2;
            this.lblSummaryHeader.Text = "What will be saved:";
            this.lblSummaryHeader.UseMnemonic = false;
            //
            // rtbSummary
            //
            this.rtbSummary.BackColor = System.Drawing.Color.White;
            this.rtbSummary.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.rtbSummary.DetectUrls = false;
            this.rtbSummary.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rtbSummary.Name = "rtbSummary";
            this.rtbSummary.ReadOnly = true;
            this.rtbSummary.Size = new System.Drawing.Size(628, 160);
            this.rtbSummary.TabIndex = 3;
            this.rtbSummary.TabStop = false;
            this.rtbSummary.Text = "";
            //
            // lblBackup
            //
            this.lblBackup.AutoSize = true;
            this.lblBackup.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            this.lblBackup.Name = "lblBackup";
            this.lblBackup.TabIndex = 4;
            this.lblBackup.Text = "";
            this.lblBackup.UseMnemonic = false;
            this.lblBackup.MaximumSize = new System.Drawing.Size(640, 0);
            //
            // chkAcknowledge
            //
            this.chkAcknowledge.AutoSize = true;
            this.chkAcknowledge.Margin = new System.Windows.Forms.Padding(0, 8, 0, 4);
            this.chkAcknowledge.Name = "chkAcknowledge";
            this.chkAcknowledge.TabIndex = 5;
            this.chkAcknowledge.Text = "I have checked the changes above and want to save them.";
            this.chkAcknowledge.UseVisualStyleBackColor = true;
            this.chkAcknowledge.CheckedChanged += new System.EventHandler(this.Input_Changed);
            //
            // pnlConfirm
            //
            this.pnlConfirm.Controls.Add(this.txtConfirm);
            this.pnlConfirm.Controls.Add(this.lblConfirm);
            this.pnlConfirm.AutoSize = true;
            this.pnlConfirm.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlConfirm.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this.pnlConfirm.Name = "pnlConfirm";
            this.pnlConfirm.Size = new System.Drawing.Size(628, 52);
            this.pnlConfirm.TabIndex = 6;
            //
            // txtConfirm
            //
            this.txtConfirm.Dock = System.Windows.Forms.DockStyle.Top;
            this.txtConfirm.Location = new System.Drawing.Point(0, 22);
            this.txtConfirm.MaxLength = 128;
            this.txtConfirm.Name = "txtConfirm";
            this.txtConfirm.Size = new System.Drawing.Size(628, 23);
            this.txtConfirm.TabIndex = 1;
            this.txtConfirm.TextChanged += new System.EventHandler(this.Input_Changed);
            //
            // lblConfirm
            //
            this.lblConfirm.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblConfirm.Margin = new System.Windows.Forms.Padding(0);
            this.lblConfirm.Name = "lblConfirm";
            this.lblConfirm.TabIndex = 0;
            this.lblConfirm.Text = "";
            this.lblConfirm.UseMnemonic = false;
            this.lblConfirm.Size = new System.Drawing.Size(628, 22);
            //
            // flpButtons
            //
            this.flpButtons.Controls.Add(this.btnCancel);
            this.flpButtons.Controls.Add(this.btnSave);
            this.flpButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this.flpButtons.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            this.flpButtons.Name = "flpButtons";
            this.flpButtons.Size = new System.Drawing.Size(628, 40);
            this.flpButtons.TabIndex = 7;
            //
            // btnCancel
            //
            this.btnCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.btnCancel.Margin = new System.Windows.Forms.Padding(6, 0, 0, 0);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(96, 32);
            this.btnCancel.TabIndex = 0;
            this.btnCancel.Text = "Cancel";
            //
            // btnSave
            //
            this.btnSave.Margin = new System.Windows.Forms.Padding(6, 0, 0, 0);
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new System.Drawing.Size(120, 32);
            this.btnSave.TabIndex = 1;
            this.btnSave.Text = "&Save Changes";
            this.btnSave.Click += new System.EventHandler(this.BtnSave_Click);
            //
            // TableSaveConfirmDialog
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.CancelButton = this.btnCancel;
            this.ClientSize = new System.Drawing.Size(664, 520);
            this.Controls.Add(this.tlpMain);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.MaximizeBox = true;
            this.MinimizeBox = false;
            this.MinimumSize = new System.Drawing.Size(560, 420);
            this.Name = "TableSaveConfirmDialog";
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Save Table Changes";
            this.flpButtons.ResumeLayout(false);
            this.flpButtons.PerformLayout();
            this.pnlConfirm.ResumeLayout(false);
            this.pnlConfirm.PerformLayout();
            this.tlpMain.ResumeLayout(false);
            this.tlpMain.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlpMain;
        private System.Windows.Forms.Label lblHeading;
        private System.Windows.Forms.Label lblTarget;
        private System.Windows.Forms.Label lblSummaryHeader;
        private System.Windows.Forms.RichTextBox rtbSummary;
        private System.Windows.Forms.Label lblBackup;
        private System.Windows.Forms.CheckBox chkAcknowledge;
        private System.Windows.Forms.Panel pnlConfirm;
        private System.Windows.Forms.TextBox txtConfirm;
        private System.Windows.Forms.Label lblConfirm;
        private System.Windows.Forms.FlowLayoutPanel flpButtons;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.Button btnSave;
    }
}
