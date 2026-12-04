using System;
using System.Linq;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Common.Constants;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.UI.Forms;

namespace DatabaseBackupRestoreTool.UI.Services
{
    public sealed class DialogService : IDialogService
    {
        private readonly ISensitiveDataMasker _masker;

        public DialogService(ISensitiveDataMasker masker)
        {
            _masker = masker;
        }

        public void ShowInfo(string title, string message)
        {
            Show(title, message, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public void ShowWarning(string title, string message)
        {
            Show(title, message, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public void ShowError(string title, string message, string details = null)
        {
            if (string.IsNullOrWhiteSpace(details))
            {
                Show(title, message, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Short message first; the (masked) technical details are behind "Show Details" and can be copied.
            string masked = _masker.Mask(details);
            string firstLine = masked.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
            string text = masked.Length <= 300 && firstLine.Length == masked.Trim().Length ? message + "\r\n\r\n" + masked : message;
            ErrorDialog.ShowError(ErrorDialog.FindOwner(), title, text, null, masked, null, false);
        }

        public bool Confirm(string title, string message)
        {
            return Show(title, message, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        private static DialogResult Show(string title, string message, MessageBoxButtons buttons, MessageBoxIcon icon,
            MessageBoxDefaultButton defaultButton = MessageBoxDefaultButton.Button1)
        {
            IWin32Window owner = Application.OpenForms.Cast<Form>().FirstOrDefault(f => f.TopLevel && f.Visible && !f.IsDisposed);
            string caption = string.IsNullOrWhiteSpace(title) ? AppConstants.ApplicationName : title + " - " + AppConstants.ApplicationName;
            return owner != null
                ? MessageBox.Show(owner, message, caption, buttons, icon, defaultButton)
                : MessageBox.Show(message, caption, buttons, icon, defaultButton);
        }
    }
}
