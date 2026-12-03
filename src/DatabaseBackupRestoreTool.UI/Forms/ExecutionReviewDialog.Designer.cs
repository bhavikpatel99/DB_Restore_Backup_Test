namespace DatabaseBackupRestoreTool.UI.Forms
{
    partial class ExecutionReviewDialog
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
            this.tlpMain = new System.Windows.Forms.TableLayoutPanel();
            this.lblHeading = new System.Windows.Forms.Label();
            this.lblTarget = new System.Windows.Forms.Label();
            this.lblScriptsHeader = new System.Windows.Forms.Label();
            this.dgvPlan = new System.Windows.Forms.DataGridView();
            this.colSeq = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colScript = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colBatches = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colNotes = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.lblWarningsHeader = new System.Windows.Forms.Label();
            this.rtbWarnings = new System.Windows.Forms.RichTextBox();
            this.chkSkipPrevious = new System.Windows.Forms.CheckBox();
            this.chkBackup = new System.Windows.Forms.CheckBox();
            this.lblBackupInfo = new System.Windows.Forms.Label();
            this.chkAcknowledge = new System.Windows.Forms.CheckBox();
            this.pnlProduction = new System.Windows.Forms.Panel();
            this.txtConfirm = new System.Windows.Forms.TextBox();
            this.lblProduction = new System.Windows.Forms.Label();
            this.flpButtons = new System.Windows.Forms.FlowLayoutPanel();
            this.btnCancel = new System.Windows.Forms.Button();
            this.btnExecute = new System.Windows.Forms.Button();
            this.tlpMain.SuspendLayout();
            this.pnlProduction.SuspendLayout();
            this.flpButtons.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPlan)).BeginInit();
            this.SuspendLayout();
            //
            // tlpMain
            //
            this.tlpMain.ColumnCount = 1;
            this.tlpMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpMain.Controls.Add(this.lblHeading, 0, 0);
            this.tlpMain.Controls.Add(this.lblTarget, 0, 1);
            this.tlpMain.Controls.Add(this.lblScriptsHeader, 0, 2);
            this.tlpMain.Controls.Add(this.dgvPlan, 0, 3);
            this.tlpMain.Controls.Add(this.lblWarningsHeader, 0, 4);
            this.tlpMain.Controls.Add(this.rtbWarnings, 0, 5);
            this.tlpMain.Controls.Add(this.chkSkipPrevious, 0, 6);
            this.tlpMain.Controls.Add(this.chkBackup, 0, 7);
            this.tlpMain.Controls.Add(this.lblBackupInfo, 0, 8);
            this.tlpMain.Controls.Add(this.chkAcknowledge, 0, 9);
            this.tlpMain.Controls.Add(this.pnlProduction, 0, 10);
            this.tlpMain.Controls.Add(this.flpButtons, 0, 11);
            this.tlpMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpMain.Name = "tlpMain";
            this.tlpMain.Padding = new System.Windows.Forms.Padding(18, 12, 18, 8);
            this.tlpMain.RowCount = 12;
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 66F));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 24F));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 42F));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 28F));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 58F));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 48F));
            this.tlpMain.Size = new System.Drawing.Size(800, 680);
            this.tlpMain.TabIndex = 0;
            //
            // lblHeading
            //
            this.lblHeading.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblHeading.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblHeading.Name = "lblHeading";
            this.lblHeading.Size = new System.Drawing.Size(764, 30);
            this.lblHeading.TabIndex = 0;
            this.lblHeading.Text = "Review the execution";
            this.lblHeading.UseMnemonic = false;
            //
            // lblTarget
            //
            this.lblTarget.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblTarget.Name = "lblTarget";
            this.lblTarget.Size = new System.Drawing.Size(764, 66);
            this.lblTarget.TabIndex = 1;
            this.lblTarget.UseMnemonic = false;
            //
            // lblScriptsHeader
            //
            this.lblScriptsHeader.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblScriptsHeader.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.lblScriptsHeader.Name = "lblScriptsHeader";
            this.lblScriptsHeader.Size = new System.Drawing.Size(764, 24);
            this.lblScriptsHeader.TabIndex = 2;
            this.lblScriptsHeader.Text = "Scripts in execution order";
            this.lblScriptsHeader.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            //
            // dgvPlan
            //
            this.dgvPlan.AllowUserToAddRows = false;
            this.dgvPlan.AllowUserToDeleteRows = false;
            this.dgvPlan.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvPlan.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colSeq,
            this.colScript,
            this.colBatches,
            this.colNotes});
            this.dgvPlan.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvPlan.Name = "dgvPlan";
            this.dgvPlan.ReadOnly = true;
            this.dgvPlan.RowHeadersVisible = false;
            this.dgvPlan.Size = new System.Drawing.Size(764, 190);
            this.dgvPlan.TabIndex = 3;
            //
            // colSeq
            //
            this.colSeq.HeaderText = "#";
            this.colSeq.Name = "colSeq";
            this.colSeq.ReadOnly = true;
            this.colSeq.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colSeq.Width = 36;
            //
            // colScript
            //
            this.colScript.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colScript.FillWeight = 100F;
            this.colScript.HeaderText = "Script";
            this.colScript.Name = "colScript";
            this.colScript.ReadOnly = true;
            this.colScript.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // colBatches
            //
            this.colBatches.HeaderText = "Batches";
            this.colBatches.Name = "colBatches";
            this.colBatches.ReadOnly = true;
            this.colBatches.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colBatches.Width = 64;
            //
            // colNotes
            //
            this.colNotes.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.colNotes.FillWeight = 110F;
            this.colNotes.HeaderText = "Notes";
            this.colNotes.Name = "colNotes";
            this.colNotes.ReadOnly = true;
            this.colNotes.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            rightAligned.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            this.colSeq.DefaultCellStyle = rightAligned;
            this.colBatches.DefaultCellStyle = rightAligned;
            //
            // lblWarningsHeader
            //
            this.lblWarningsHeader.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblWarningsHeader.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.lblWarningsHeader.Name = "lblWarningsHeader";
            this.lblWarningsHeader.Size = new System.Drawing.Size(764, 28);
            this.lblWarningsHeader.TabIndex = 4;
            this.lblWarningsHeader.Text = "Warnings";
            this.lblWarningsHeader.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            //
            // rtbWarnings
            //
            this.rtbWarnings.BackColor = System.Drawing.Color.White;
            this.rtbWarnings.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.rtbWarnings.DetectUrls = false;
            this.rtbWarnings.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rtbWarnings.Name = "rtbWarnings";
            this.rtbWarnings.ReadOnly = true;
            this.rtbWarnings.Size = new System.Drawing.Size(764, 220);
            this.rtbWarnings.TabIndex = 5;
            this.rtbWarnings.Text = "";
            //
            // chkSkipPrevious
            //
            this.chkSkipPrevious.AutoSize = true;
            this.chkSkipPrevious.Checked = true;
            this.chkSkipPrevious.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkSkipPrevious.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            this.chkSkipPrevious.Name = "chkSkipPrevious";
            this.chkSkipPrevious.TabIndex = 6;
            this.chkSkipPrevious.Text = "&Skip scripts that already ran successfully on this database";
            this.chkSkipPrevious.UseVisualStyleBackColor = true;
            this.chkSkipPrevious.CheckedChanged += new System.EventHandler(this.Input_Changed);
            //
            // chkBackup
            //
            this.chkBackup.AutoSize = true;
            this.chkBackup.Margin = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.chkBackup.Name = "chkBackup";
            this.chkBackup.TabIndex = 7;
            this.chkBackup.Text = "&Back up the database before executing (full, copy-only, verified)";
            this.chkBackup.UseVisualStyleBackColor = true;
            this.chkBackup.CheckedChanged += new System.EventHandler(this.Input_Changed);
            //
            // lblBackupInfo
            //
            this.lblBackupInfo.AutoSize = true;
            this.lblBackupInfo.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblBackupInfo.Margin = new System.Windows.Forms.Padding(18, 0, 0, 0);
            this.lblBackupInfo.MaximumSize = new System.Drawing.Size(740, 0);
            this.lblBackupInfo.Name = "lblBackupInfo";
            this.lblBackupInfo.TabIndex = 8;
            this.lblBackupInfo.UseMnemonic = false;
            //
            // chkAcknowledge
            //
            this.chkAcknowledge.AutoSize = true;
            this.chkAcknowledge.Margin = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.chkAcknowledge.Name = "chkAcknowledge";
            this.chkAcknowledge.TabIndex = 7;
            this.chkAcknowledge.Text = "I have &reviewed the warnings and want to run these scripts";
            this.chkAcknowledge.UseVisualStyleBackColor = true;
            this.chkAcknowledge.CheckedChanged += new System.EventHandler(this.Input_Changed);
            //
            // pnlProduction
            //
            this.pnlProduction.AutoSize = true;
            this.pnlProduction.Controls.Add(this.txtConfirm);
            this.pnlProduction.Controls.Add(this.lblProduction);
            this.pnlProduction.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlProduction.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            this.pnlProduction.Name = "pnlProduction";
            this.pnlProduction.Size = new System.Drawing.Size(764, 52);
            this.pnlProduction.TabIndex = 8;
            //
            // txtConfirm
            //
            this.txtConfirm.Dock = System.Windows.Forms.DockStyle.Top;
            this.txtConfirm.Location = new System.Drawing.Point(0, 22);
            this.txtConfirm.MaxLength = 128;
            this.txtConfirm.Name = "txtConfirm";
            this.txtConfirm.Size = new System.Drawing.Size(764, 23);
            this.txtConfirm.TabIndex = 1;
            this.txtConfirm.TextChanged += new System.EventHandler(this.Input_Changed);
            //
            // lblProduction
            //
            this.lblProduction.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblProduction.Font = new System.Drawing.Font("Segoe UI Semibold", 9F);
            this.lblProduction.Name = "lblProduction";
            this.lblProduction.Size = new System.Drawing.Size(764, 22);
            this.lblProduction.TabIndex = 0;
            this.lblProduction.Text = "Type the database name to confirm:";
            this.lblProduction.UseMnemonic = false;
            //
            // flpButtons
            //
            this.flpButtons.Controls.Add(this.btnCancel);
            this.flpButtons.Controls.Add(this.btnExecute);
            this.flpButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this.flpButtons.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            this.flpButtons.Name = "flpButtons";
            this.flpButtons.Size = new System.Drawing.Size(764, 40);
            this.flpButtons.TabIndex = 9;
            this.flpButtons.WrapContents = false;
            //
            // btnCancel
            //
            this.btnCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.btnCancel.Margin = new System.Windows.Forms.Padding(6, 0, 0, 0);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(90, 32);
            this.btnCancel.TabIndex = 1;
            this.btnCancel.Text = "Cancel";
            //
            // btnExecute
            //
            this.btnExecute.Margin = new System.Windows.Forms.Padding(6, 0, 0, 0);
            this.btnExecute.Name = "btnExecute";
            this.btnExecute.Size = new System.Drawing.Size(170, 32);
            this.btnExecute.TabIndex = 0;
            this.btnExecute.Text = "Execute";
            this.btnExecute.Click += new System.EventHandler(this.BtnExecute_Click);
            //
            // ExecutionReviewDialog
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.CancelButton = this.btnCancel;
            this.ClientSize = new System.Drawing.Size(800, 680);
            this.Controls.Add(this.tlpMain);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.MaximizeBox = true;
            this.MinimizeBox = false;
            this.MinimumSize = new System.Drawing.Size(640, 560);
            this.Name = "ExecutionReviewDialog";
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Review execution";
            ((System.ComponentModel.ISupportInitialize)(this.dgvPlan)).EndInit();
            this.flpButtons.ResumeLayout(false);
            this.flpButtons.PerformLayout();
            this.pnlProduction.ResumeLayout(false);
            this.pnlProduction.PerformLayout();
            this.tlpMain.ResumeLayout(false);
            this.tlpMain.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlpMain;
        private System.Windows.Forms.Label lblHeading;
        private System.Windows.Forms.Label lblTarget;
        private System.Windows.Forms.Label lblScriptsHeader;
        private System.Windows.Forms.DataGridView dgvPlan;
        private System.Windows.Forms.DataGridViewTextBoxColumn colSeq;
        private System.Windows.Forms.DataGridViewTextBoxColumn colScript;
        private System.Windows.Forms.DataGridViewTextBoxColumn colBatches;
        private System.Windows.Forms.DataGridViewTextBoxColumn colNotes;
        private System.Windows.Forms.Label lblWarningsHeader;
        private System.Windows.Forms.RichTextBox rtbWarnings;
        private System.Windows.Forms.CheckBox chkSkipPrevious;
        private System.Windows.Forms.CheckBox chkBackup;
        private System.Windows.Forms.Label lblBackupInfo;
        private System.Windows.Forms.CheckBox chkAcknowledge;
        private System.Windows.Forms.Panel pnlProduction;
        private System.Windows.Forms.TextBox txtConfirm;
        private System.Windows.Forms.Label lblProduction;
        private System.Windows.Forms.FlowLayoutPanel flpButtons;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.Button btnExecute;
    }
}
