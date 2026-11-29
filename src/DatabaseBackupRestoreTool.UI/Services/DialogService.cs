using System.Linq;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Common.Constants;
using DatabaseBackupRestoreTool.Common.Logging;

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
            string text = string.IsNullOrWhiteSpace(details)
                ? message
                : message + "\r\n\r\nDetails:\r\n" + _masker.Mask(details);
            Show(title, text, MessageBoxButtons.OK, MessageBoxIcon.Error);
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
