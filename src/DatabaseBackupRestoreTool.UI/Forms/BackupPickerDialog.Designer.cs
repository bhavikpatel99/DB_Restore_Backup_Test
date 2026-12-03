namespace DatabaseBackupRestoreTool.UI.Forms
{
    partial class BackupPickerDialog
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
            this.lblHeading = new System.Windows.Forms.Label();
            this.lblIntro = new System.Windows.Forms.Label();
            this.tlpDatabase = new System.Windows.Forms.TableLayoutPanel();
            this.lblDatabase = new System.Windows.Forms.Label();
            this.cboDatabase = new System.Windows.Forms.ComboBox();
            this.dgvBackups = new System.Windows.Forms.DataGridView();
            this.colFinished = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colType = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colSize = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colVerified = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colFile = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.lblNote = new System.Windows.Forms.Label();
            this.flpButtons = new System.Windows.Forms.FlowLayoutPanel();
            this.btnCancel = new System.Windows.Forms.Button();
            this.btnSelect = new System.Windows.Forms.Button();
            this.tlpRoot.SuspendLayout();
            this.tlpDatabase.SuspendLayout();
            this.flpButtons.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvBackups)).BeginInit();
            this.SuspendLayout();
            //
            // tlpRoot
            //
            this.tlpRoot.BackColor = System.Drawing.Color.White;
            this.tlpRoot.ColumnCount = 1;
            this.tlpRoot.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRoot.Controls.Add(this.lblHeading, 0, 0);
            this.tlpRoot.Controls.Add(this.lblIntro, 0, 1);
            this.tlpRoot.Controls.Add(this.tlpDatabase, 0, 2);
            this.tlpRoot.Controls.Add(this.dgvBackups, 0, 3);
            this.tlpRoot.Controls.Add(this.lblNote, 0, 4);
            this.tlpRoot.Controls.Add(this.flpButtons, 0, 5);
            this.tlpRoot.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpRoot.Margin = new System.Windows.Forms.Padding(0);
            this.tlpRoot.Name = "tlpRoot";
            this.tlpRoot.RowCount = 6;
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 40F));
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 40F));
            this.tlpRoot.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 48F));
            this.tlpRoot.Size = new System.Drawing.Size(780, 500);
            this.tlpRoot.TabIndex = 0;
            this.tlpRoot.Padding = new System.Windows.Forms.Padding(20, 14, 20, 12);
            //
            // lblHeading
            //
            this.lblHeading.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblHeading.Font = new System.Drawing.Font("Segoe UI Semibold", 11.25F);
            this.lblHeading.Name = "lblHeading";
            this.lblHeading.Size = new System.Drawing.Size(740, 34);
            this.lblHeading.TabIndex = 0;
            this.lblHeading.Text = "Choose a backup to restore";
            this.lblHeading.UseMnemonic = false;
            //
            // lblIntro
            //
            this.lblIntro.AutoEllipsis = true;
            this.lblIntro.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblIntro.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblIntro.Name = "lblIntro";
            this.lblIntro.Size = new System.Drawing.Size(400, 40);
            this.lblIntro.TabIndex = 1;
            this.lblIntro.UseMnemonic = false;
            this.lblIntro.Text = "Backups recorded by SQL Server (msdb) and by this tool. Only disk backups can be restored here. Paths are paths on the SQL Server computer.";
            this.lblIntro.AutoEllipsis = false;
            //
            // tlpDatabase
            //
            this.tlpDatabase.ColumnCount = 2;
            this.tlpDatabase.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 96F));
            this.tlpDatabase.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpDatabase.Controls.Add(this.lblDatabase, 0, 0);
            this.tlpDatabase.Controls.Add(this.cboDatabase, 1, 0);
            this.tlpDatabase.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpDatabase.Margin = new System.Windows.Forms.Padding(0);
            this.tlpDatabase.Name = "tlpDatabase";
            this.tlpDatabase.RowCount = 1;
            this.tlpDatabase.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpDatabase.Size = new System.Drawing.Size(740, 36);
            this.tlpDatabase.TabIndex = 2;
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
            this.cboDatabase.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.cboDatabase.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboDatabase.Name = "cboDatabase";
            this.cboDatabase.Size = new System.Drawing.Size(300, 23);
            this.cboDatabase.TabIndex = 1;
            this.cboDatabase.SelectionChangeCommitted += new System.EventHandler(this.CboDatabase_SelectionChangeCommitted);
            //
            // dgvBackups
            //
            this.dgvBackups.AllowUserToAddRows = false;
            this.dgvBackups.AllowUserToDeleteRows = false;
            this.dgvBackups.AllowUserToResizeRows = false;
            this.dgvBackups.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.dgvBackups.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colFinished,
            this.colType,
            this.colSize,
            this.colVerified,
            this.colFile});
            this.dgvBackups.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvBackups.Margin = new System.Windows.Forms.Padding(0);
            this.dgvBackups.MultiSelect = false;
            this.dgvBackups.Name = "dgvBackups";
            this.dgvBackups.RowHeadersVisible = false;
            this.dgvBackups.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvBackups.Size = new System.Drawing.Size(740, 280);
            this.dgvBackups.TabIndex = 3;
            this.dgvBackups.ReadOnly = true;
            this.dgvBackups.SelectionChanged += new System.EventHandler(this.DgvBackups_SelectionChanged);
            this.dgvBackups.CellDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.DgvBackups_CellDoubleClick);
            //
            // colFinished
            //
            this.colFinished.HeaderText = "Finished";
            this.colFinished.Name = "colFinished";
            this.colFinished.ReadOnly = true;
            this.colFinished.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colFinished.Width = 112;
            //
            // colType
            //
            this.colType.HeaderText = "Type";
            this.colType.Name = "colType";
            this.colType.ReadOnly = true;
            this.colType.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colType.Width = 110;
            //
            // colSize
            //
            this.colSize.HeaderText = "Size";
            this.colSize.Name = "colSize";
            this.colSize.ReadOnly = true;
            this.colSize.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colSize.Width = 84;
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
            this.colFile.MinimumWidth = 60;
            this.colFile.HeaderText = "File (on the SQL Server computer)";
            this.colFile.Name = "colFile";
            this.colFile.ReadOnly = true;
            this.colFile.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            //
            // lblNote
            //
            this.lblNote.AutoEllipsis = true;
            this.lblNote.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblNote.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblNote.Name = "lblNote";
            this.lblNote.Size = new System.Drawing.Size(400, 40);
            this.lblNote.TabIndex = 4;
            this.lblNote.UseMnemonic = false;
            this.lblNote.AutoEllipsis = false;
            //
            // flpButtons
            //
            this.flpButtons.Controls.Add(this.btnCancel);
            this.flpButtons.Controls.Add(this.btnSelect);
            this.flpButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpButtons.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
            this.flpButtons.Name = "flpButtons";
            this.flpButtons.Size = new System.Drawing.Size(740, 48);
            this.flpButtons.TabIndex = 5;
            this.flpButtons.WrapContents = false;
            this.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            //
            // btnCancel
            //
            this.btnCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.btnCancel.Margin = new System.Windows.Forms.Padding(8, 0, 0, 0);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(90, 32);
            this.btnCancel.TabIndex = 1;
            this.btnCancel.Text = "Cancel";
            //
            // btnSelect
            //
            this.btnSelect.Margin = new System.Windows.Forms.Padding(0);
            this.btnSelect.Name = "btnSelect";
            this.btnSelect.Size = new System.Drawing.Size(130, 32);
            this.btnSelect.TabIndex = 0;
            this.btnSelect.Text = "&Use this backup";
            this.btnSelect.Click += new System.EventHandler(this.BtnSelect_Click);
            //
            // BackupPickerDialog
            //
            this.AcceptButton = this.btnSelect;
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.CancelButton = this.btnCancel;
            this.ClientSize = new System.Drawing.Size(780, 500);
            this.Controls.Add(this.tlpRoot);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.MinimizeBox = false;
            this.MinimumSize = new System.Drawing.Size(640, 400);
            this.Name = "BackupPickerDialog";
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Backup list";
            ((System.ComponentModel.ISupportInitialize)(this.dgvBackups)).EndInit();
            this.flpButtons.ResumeLayout(false);
            this.flpButtons.PerformLayout();
            this.tlpDatabase.ResumeLayout(false);
            this.tlpDatabase.PerformLayout();
            this.tlpRoot.ResumeLayout(false);
            this.tlpRoot.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlpRoot;
        private System.Windows.Forms.Label lblHeading;
        private System.Windows.Forms.Label lblIntro;
        private System.Windows.Forms.TableLayoutPanel tlpDatabase;
        private System.Windows.Forms.Label lblDatabase;
        private System.Windows.Forms.ComboBox cboDatabase;
        private System.Windows.Forms.DataGridView dgvBackups;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFinished;
        private System.Windows.Forms.DataGridViewTextBoxColumn colType;
        private System.Windows.Forms.DataGridViewTextBoxColumn colSize;
        private System.Windows.Forms.DataGridViewTextBoxColumn colVerified;
        private System.Windows.Forms.DataGridViewTextBoxColumn colFile;
        private System.Windows.Forms.Label lblNote;
        private System.Windows.Forms.FlowLayoutPanel flpButtons;
        private System.Windows.Forms.Button btnCancel;
        private System.Windows.Forms.Button btnSelect;
    }
}
