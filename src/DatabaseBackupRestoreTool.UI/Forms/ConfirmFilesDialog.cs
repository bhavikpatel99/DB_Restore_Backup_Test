using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Forms
{
    /// <summary>
    /// Asks the user to tick, file by file, which items an operation may change (for example local edits to
    /// overwrite). Nothing is ticked by default: the safe answer is the default.
    /// </summary>
    public partial class ConfirmFilesDialog : Form
    {
        public ConfirmFilesDialog()
        {
            InitializeComponent();
            ThemeHelper.StylePrimaryButton(btnContinue);
            ThemeHelper.StyleSecondaryButton(btnCancel);
            ThemeHelper.StyleSecondaryButton(btnCheckAll);
            ThemeHelper.StyleSecondaryButton(btnCheckNone);
            lblMessage.ForeColor = AppTheme.TextPrimary;
        }

        /// <summary>Shows the dialog; returns the ticked items, or null when the user cancelled.</summary>
        public static ISet<string> Ask(IWin32Window owner, string title, string message, IEnumerable<string> items, string continueText)
        {
            using (var dialog = new ConfirmFilesDialog())
            {
                dialog.Text = title;
                dialog.lblMessage.Text = message;
                dialog.btnContinue.Text = continueText;
                foreach (string item in items)
                {
                    dialog.clbFiles.Items.Add(item, false);
                }

                if (dialog.ShowDialog(owner) != DialogResult.OK)
                {
                    return null;
                }

                return new HashSet<string>(dialog.clbFiles.CheckedItems.Cast<string>(), StringComparer.Ordinal);
            }
        }

        private void BtnCheckAll_Click(object sender, EventArgs e)
        {
            SetAll(true);
        }

        private void BtnCheckNone_Click(object sender, EventArgs e)
        {
            SetAll(false);
        }

        private void SetAll(bool value)
        {
            for (int i = 0; i < clbFiles.Items.Count; i++)
            {
                clbFiles.SetItemChecked(i, value);
            }
        }
    }
}
