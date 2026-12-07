namespace DatabaseBackupRestoreTool.UI.Forms
{
    partial class FindReplaceDialog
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
            this.lblFind = new System.Windows.Forms.Label();
            this.txtFind = new System.Windows.Forms.TextBox();
            this.lblReplace = new System.Windows.Forms.Label();
            this.txtReplace = new System.Windows.Forms.TextBox();
            this.flpOptions = new System.Windows.Forms.FlowLayoutPanel();
            this.chkMatchCase = new System.Windows.Forms.CheckBox();
            this.chkWholeWord = new System.Windows.Forms.CheckBox();
            this.chkUp = new System.Windows.Forms.CheckBox();
            this.chkWrap = new System.Windows.Forms.CheckBox();
            this.lblStatus = new System.Windows.Forms.Label();
            this.flpButtons = new System.Windows.Forms.FlowLayoutPanel();
            this.btnFindNext = new System.Windows.Forms.Button();
            this.btnReplace = new System.Windows.Forms.Button();
            this.btnReplaceAll = new System.Windows.Forms.Button();
            this.btnClose = new System.Windows.Forms.Button();
            this.tlpMain.SuspendLayout();
            this.flpOptions.SuspendLayout();
            this.flpButtons.SuspendLayout();
            this.SuspendLayout();
            //
            // tlpMain
            //
            this.tlpMain.ColumnCount = 3;
            this.tlpMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 66F));
            this.tlpMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpMain.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 128F));
            this.tlpMain.Controls.Add(this.lblFind, 0, 0);
            this.tlpMain.Controls.Add(this.txtFind, 1, 0);
            this.tlpMain.Controls.Add(this.lblReplace, 0, 1);
            this.tlpMain.Controls.Add(this.txtReplace, 1, 1);
            this.tlpMain.Controls.Add(this.flpOptions, 1, 2);
            this.tlpMain.Controls.Add(this.lblStatus, 0, 3);
            this.tlpMain.SetColumnSpan(this.lblStatus, 2);
            this.tlpMain.Controls.Add(this.flpButtons, 2, 0);
            this.tlpMain.SetRowSpan(this.flpButtons, 4);
            this.tlpMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpMain.Name = "tlpMain";
            this.tlpMain.Padding = new System.Windows.Forms.Padding(12, 10, 12, 8);
            this.tlpMain.RowCount = 4;
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
            this.tlpMain.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpMain.TabIndex = 0;
            //
            // lblFind
            //
            this.lblFind.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblFind.AutoSize = true;
            this.lblFind.Margin = new System.Windows.Forms.Padding(0);
            this.lblFind.Name = "lblFind";
            this.lblFind.TabIndex = 0;
            this.lblFind.Text = "Fi&nd";
            this.lblFind.UseMnemonic = false;
            this.lblFind.UseMnemonic = true;
            //
            // txtFind
            //
            this.txtFind.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.txtFind.MaxLength = 1000;
            this.txtFind.Name = "txtFind";
            this.txtFind.Size = new System.Drawing.Size(240, 23);
            this.txtFind.TabIndex = 1;
            this.txtFind.TextChanged += new System.EventHandler(this.TxtFind_TextChanged);
            //
            // lblReplace
            //
            this.lblReplace.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblReplace.AutoSize = true;
            this.lblReplace.Margin = new System.Windows.Forms.Padding(0);
            this.lblReplace.Name = "lblReplace";
            this.lblReplace.TabIndex = 2;
            this.lblReplace.Text = "Re&place";
            this.lblReplace.UseMnemonic = false;
            this.lblReplace.UseMnemonic = true;
            //
            // txtReplace
            //
            this.txtReplace.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this.txtReplace.MaxLength = 1000;
            this.txtReplace.Name = "txtReplace";
            this.txtReplace.Size = new System.Drawing.Size(240, 23);
            this.txtReplace.TabIndex = 3;
            //
            // flpOptions
            //
            this.flpOptions.Controls.Add(this.chkMatchCase);
            this.flpOptions.Controls.Add(this.chkWholeWord);
            this.flpOptions.Controls.Add(this.chkUp);
            this.flpOptions.Controls.Add(this.chkWrap);
            this.flpOptions.AutoSize = true;
            this.flpOptions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpOptions.Margin = new System.Windows.Forms.Padding(0, 2, 0, 0);
            this.flpOptions.Name = "flpOptions";
            this.flpOptions.Size = new System.Drawing.Size(240, 52);
            this.flpOptions.TabIndex = 4;
            //
            // chkMatchCase
            //
            this.chkMatchCase.AutoSize = true;
            this.chkMatchCase.Margin = new System.Windows.Forms.Padding(0, 2, 12, 2);
            this.chkMatchCase.Name = "chkMatchCase";
            this.chkMatchCase.TabIndex = 0;
            this.chkMatchCase.Text = "Match &case";
            this.chkMatchCase.UseVisualStyleBackColor = true;
            //
            // chkWholeWord
            //
            this.chkWholeWord.AutoSize = true;
            this.chkWholeWord.Margin = new System.Windows.Forms.Padding(0, 2, 12, 2);
            this.chkWholeWord.Name = "chkWholeWord";
            this.chkWholeWord.TabIndex = 1;
            this.chkWholeWord.Text = "&Whole word";
            this.chkWholeWord.UseVisualStyleBackColor = true;
            //
            // chkUp
            //
            this.chkUp.AutoSize = true;
            this.chkUp.Margin = new System.Windows.Forms.Padding(0, 2, 12, 2);
            this.chkUp.Name = "chkUp";
            this.chkUp.TabIndex = 2;
            this.chkUp.Text = "Search &up";
            this.chkUp.UseVisualStyleBackColor = true;
            //
            // chkWrap
            //
            this.chkWrap.AutoSize = true;
            this.chkWrap.Margin = new System.Windows.Forms.Padding(0, 2, 12, 2);
            this.chkWrap.Name = "chkWrap";
            this.chkWrap.TabIndex = 3;
            this.chkWrap.Text = "Wra&p around";
            this.chkWrap.UseVisualStyleBackColor = true;
            this.chkWrap.Checked = true;
            this.chkWrap.CheckState = System.Windows.Forms.CheckState.Checked;
            //
            // lblStatus
            //
            this.lblStatus.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblStatus.Margin = new System.Windows.Forms.Padding(0, 6, 0, 0);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.TabIndex = 5;
            this.lblStatus.Text = "";
            this.lblStatus.UseMnemonic = false;
            //
            // flpButtons
            //
            this.flpButtons.Controls.Add(this.btnFindNext);
            this.flpButtons.Controls.Add(this.btnReplace);
            this.flpButtons.Controls.Add(this.btnReplaceAll);
            this.flpButtons.Controls.Add(this.btnClose);
            this.flpButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flpButtons.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
            this.flpButtons.Margin = new System.Windows.Forms.Padding(8, 0, 0, 0);
            this.flpButtons.Name = "flpButtons";
            this.flpButtons.Size = new System.Drawing.Size(120, 150);
            this.flpButtons.TabIndex = 6;
            this.flpButtons.WrapContents = false;
            //
            // btnFindNext
            //
            this.btnFindNext.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.btnFindNext.Name = "btnFindNext";
            this.btnFindNext.Size = new System.Drawing.Size(118, 30);
            this.btnFindNext.TabIndex = 0;
            this.btnFindNext.Text = "&Find Next";
            this.btnFindNext.Click += new System.EventHandler(this.BtnFindNext_Click);
            //
            // btnReplace
            //
            this.btnReplace.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.btnReplace.Name = "btnReplace";
            this.btnReplace.Size = new System.Drawing.Size(118, 30);
            this.btnReplace.TabIndex = 1;
            this.btnReplace.Text = "&Replace";
            this.btnReplace.Click += new System.EventHandler(this.BtnReplace_Click);
            //
            // btnReplaceAll
            //
            this.btnReplaceAll.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.btnReplaceAll.Name = "btnReplaceAll";
            this.btnReplaceAll.Size = new System.Drawing.Size(118, 30);
            this.btnReplaceAll.TabIndex = 2;
            this.btnReplaceAll.Text = "Replace &All";
            this.btnReplaceAll.Click += new System.EventHandler(this.BtnReplaceAll_Click);
            //
            // btnClose
            //
            this.btnClose.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.btnClose.Name = "btnClose";
            this.btnClose.Size = new System.Drawing.Size(118, 30);
            this.btnClose.TabIndex = 3;
            this.btnClose.Text = "Close";
            this.btnClose.Click += new System.EventHandler(this.BtnClose_Click);
            //
            // FindReplaceDialog
            //
            this.AcceptButton = this.btnFindNext;
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.CancelButton = this.btnClose;
            this.ClientSize = new System.Drawing.Size(470, 176);
            this.Controls.Add(this.tlpMain);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.MinimumSize = new System.Drawing.Size(420, 210);
            this.Name = "FindReplaceDialog";
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Find and Replace";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.FindReplaceDialog_FormClosing);
            this.flpButtons.ResumeLayout(false);
            this.flpButtons.PerformLayout();
            this.flpOptions.ResumeLayout(false);
            this.flpOptions.PerformLayout();
            this.tlpMain.ResumeLayout(false);
            this.tlpMain.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tlpMain;
        private System.Windows.Forms.Label lblFind;
        private System.Windows.Forms.TextBox txtFind;
        private System.Windows.Forms.Label lblReplace;
        private System.Windows.Forms.TextBox txtReplace;
        private System.Windows.Forms.FlowLayoutPanel flpOptions;
        private System.Windows.Forms.CheckBox chkMatchCase;
        private System.Windows.Forms.CheckBox chkWholeWord;
        private System.Windows.Forms.CheckBox chkUp;
        private System.Windows.Forms.CheckBox chkWrap;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.FlowLayoutPanel flpButtons;
        private System.Windows.Forms.Button btnFindNext;
        private System.Windows.Forms.Button btnReplace;
        private System.Windows.Forms.Button btnReplaceAll;
        private System.Windows.Forms.Button btnClose;
    }
}
