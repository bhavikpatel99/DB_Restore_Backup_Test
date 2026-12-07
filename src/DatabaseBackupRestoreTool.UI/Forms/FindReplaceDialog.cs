using System;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Business.SqlText;
using DatabaseBackupRestoreTool.UI.Controls;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Forms
{
    /// <summary>
    /// Find and replace in the active query tab. Stays open next to the editor (hidden, not closed, by Close or Esc);
    /// works on whichever editor <see cref="EditorProvider"/> returns.
    /// </summary>
    public partial class FindReplaceDialog : Form
    {
        public FindReplaceDialog()
        {
            InitializeComponent();
            ThemeHelper.StylePrimaryButton(btnFindNext);
            foreach (Button button in new[] { btnReplace, btnReplaceAll, btnClose })
            {
                ThemeHelper.StyleSecondaryButton(button);
            }

            lblFind.ForeColor = lblReplace.ForeColor = AppTheme.TextSecondary;
            lblStatus.ForeColor = AppTheme.TextSecondary;
            UpdateButtons();
        }

        /// <summary>The editor to search (the active tab's), or null when there is none.</summary>
        internal Func<SqlEditorControl> EditorProvider { get; set; }

        /// <summary>Shows the dialog with the find text (the editor's single-line selection, if any) selected.</summary>
        internal void ShowFor(IWin32Window owner, string selection, bool replace)
        {
            if (!string.IsNullOrEmpty(selection) && selection.IndexOf('\n') < 0 && selection.Length <= txtFind.MaxLength)
            {
                txtFind.Text = selection;
            }

            lblStatus.Text = string.Empty;
            if (!Visible)
            {
                Show(owner);
            }

            Activate();
            if (replace && txtFind.TextLength > 0)
            {
                txtReplace.Focus();
                txtReplace.SelectAll();
            }
            else
            {
                txtFind.Focus();
                txtFind.SelectAll();
            }
        }

        /// <summary>F3 in the editor: the next match of the current find text.</summary>
        internal bool FindAgain()
        {
            if (txtFind.TextLength == 0)
            {
                return false;
            }

            BtnFindNext_Click(this, EventArgs.Empty);
            return true;
        }

        private SqlFindOptions Options()
        {
            return new SqlFindOptions { MatchCase = chkMatchCase.Checked, WholeWord = chkWholeWord.Checked, Backwards = chkUp.Checked, Wrap = chkWrap.Checked };
        }

        private SqlEditorControl Editor()
        {
            SqlEditorControl editor = EditorProvider == null ? null : EditorProvider();
            if (editor == null)
            {
                lblStatus.Text = "No query tab is open.";
            }

            return editor;
        }

        private void BtnFindNext_Click(object sender, EventArgs e)
        {
            SqlEditorControl editor = Editor();
            if (editor != null && txtFind.TextLength > 0)
            {
                lblStatus.Text = editor.FindNext(txtFind.Text, Options()) ? string.Empty : "\"" + txtFind.Text + "\" was not found.";
            }
        }

        private void BtnReplace_Click(object sender, EventArgs e)
        {
            SqlEditorControl editor = Editor();
            if (editor != null && txtFind.TextLength > 0)
            {
                lblStatus.Text = editor.ReplaceNext(txtFind.Text, txtReplace.Text, Options()) ? string.Empty : "No more matches.";
            }
        }

        private void BtnReplaceAll_Click(object sender, EventArgs e)
        {
            SqlEditorControl editor = Editor();
            if (editor != null && txtFind.TextLength > 0)
            {
                int count = editor.ReplaceAll(txtFind.Text, txtReplace.Text, Options());
                lblStatus.Text = count == 0 ? "\"" + txtFind.Text + "\" was not found." : count + " replacement(s) made. Undo (Ctrl+Z) reverts them all.";
            }
        }

        private void BtnClose_Click(object sender, EventArgs e)
        {
            Hide();
        }

        private void TxtFind_TextChanged(object sender, EventArgs e)
        {
            lblStatus.Text = string.Empty;
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            btnFindNext.Enabled = btnReplace.Enabled = btnReplaceAll.Enabled = txtFind.TextLength > 0;
        }

        private void FindReplaceDialog_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
            }
        }
    }
}
