using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Common.Constants;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Forms
{
    /// <summary>
    /// Error message with an error ID, masked details that can be copied for support, and a shortcut to the log folder.
    /// The details are hidden until asked for; they never contain passwords or tokens (the caller masks them).
    /// </summary>
    public partial class ErrorDialog : Form
    {
        private const int DetailsHeight = 260;
        private string _logsFolder;
        private bool _detailsShown;

        public ErrorDialog()
        {
            InitializeComponent();
            ThemeHelper.StylePrimaryButton(btnClose);
            ThemeHelper.StyleSecondaryButton(btnCopy);
            ThemeHelper.StyleSecondaryButton(btnOpenLogs);
            ThemeHelper.StyleSecondaryButton(btnDetails);
            BackColor = tlpRoot.BackColor = flpButtons.BackColor = AppTheme.Surface;
            lblTitle.ForeColor = lblMessage.ForeColor = AppTheme.TextPrimary;
            lblErrorId.ForeColor = AppTheme.TextSecondary;
            txtDetails.BackColor = AppTheme.ContentBackground;
            picIcon.Image = SystemIcons.Error.ToBitmap();
            toolTip.SetToolTip(btnCopy, "Copy the error ID and the technical details (secrets are removed) for a support request");
            toolTip.SetToolTip(btnOpenLogs, "Open the folder with the application log; search it for the error ID");
        }

        /// <summary>Shows the dialog modally. <paramref name="errorId"/> and <paramref name="logsFolder"/> may be null.</summary>
        public static void ShowError(IWin32Window owner, string title, string message, string errorId, string details, string logsFolder, bool isFatal)
        {
            using (var dialog = new ErrorDialog())
            {
                dialog.Configure(title, message, errorId, details, logsFolder, isFatal);
                if (owner == null)
                {
                    dialog.StartPosition = FormStartPosition.CenterScreen;
                    dialog.ShowInTaskbar = true;
                    dialog.ShowDialog();
                }
                else
                {
                    dialog.ShowDialog(owner);
                }
            }
        }

        /// <summary>The first visible top-level window, to own dialogs shown from services.</summary>
        public static IWin32Window FindOwner()
        {
            try
            {
                return Application.OpenForms.Cast<Form>().FirstOrDefault(f => f.TopLevel && f.Visible && !f.IsDisposed && !(f is ErrorDialog));
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        private void Configure(string title, string message, string errorId, string details, string logsFolder, bool isFatal)
        {
            Text = (string.IsNullOrWhiteSpace(title) ? "Error" : title) + " - " + AppConstants.ApplicationName;
            lblTitle.Text = string.IsNullOrWhiteSpace(title) ? "Unexpected error" : title;
            lblMessage.Text = message ?? string.Empty;
            lblErrorId.Text = string.IsNullOrEmpty(errorId)
                ? string.Empty
                : "Error ID: " + errorId + (isFatal ? "   ·   The application will close." : "   ·   Quote it when you report the problem.");
            if (isFatal)
            {
                lblErrorId.ForeColor = AppTheme.Danger;
                btnClose.Text = "&Close Application";
                btnClose.Width = UiScale.Px(140);
            }

            txtDetails.Text = (details ?? string.Empty).Replace("\r\n", "\n").Replace("\n", "\r\n");
            _logsFolder = logsFolder;
            bool hasDetails = !string.IsNullOrWhiteSpace(details);
            btnDetails.Visible = btnCopy.Visible = hasDetails;
            btnOpenLogs.Visible = !string.IsNullOrEmpty(logsFolder);
            SetDetailsVisible(false, initial: true);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            FitHeight();
        }

        private void SetDetailsVisible(bool visible, bool initial = false)
        {
            if (!initial && visible == _detailsShown)
            {
                return;
            }

            _detailsShown = visible;
            txtDetails.Visible = visible;
            btnDetails.Text = visible ? "Hide &Details" : "Show &Details";
            tlpRoot.RowStyles[3] = visible ? new RowStyle(SizeType.Percent, 100F) : new RowStyle(SizeType.Absolute, 0F);
            if (!initial)
            {
                FitHeight();
            }
        }

        /// <summary>Height from the content: title, wrapped message, error ID, details (when shown) and buttons.</summary>
        private void FitHeight()
        {
            tlpRoot.PerformLayout();
            int[] rows = tlpRoot.GetRowHeights();
            int[] columns = tlpRoot.GetColumnWidths();
            int messageWidth = Math.Max(UiScale.Px(200), columns[1]);
            int message = lblMessage.GetPreferredSize(new Size(messageWidth, 0)).Height + lblMessage.Margin.Vertical;
            int height = tlpRoot.Padding.Vertical + rows[0] + message + rows[2] + rows[4] + (_detailsShown ? UiScale.Px(DetailsHeight) : 0);
            int minimum = Math.Min(height, UiScale.Px(200));
            MinimumSize = new Size(MinimumSize.Width, minimum + (Height - ClientSize.Height));
            ClientSize = new Size(ClientSize.Width, height);
        }

        private void BtnDetails_Click(object sender, EventArgs e)
        {
            SetDetailsVisible(!_detailsShown);
        }

        private void BtnCopy_Click(object sender, EventArgs e)
        {
            string text = lblTitle.Text + "\r\n" + lblMessage.Text + "\r\n\r\n" + txtDetails.Text;
            try
            {
                Clipboard.SetText(text);
                btnCopy.Text = "Copied";
            }
            catch (ExternalException)
            {
                // The clipboard is locked by another program: select the text so the user can copy it with Ctrl+C.
                SetDetailsVisible(true);
                txtDetails.SelectAll();
                txtDetails.Focus();
            }
        }

        private void BtnOpenLogs_Click(object sender, EventArgs e)
        {
            try
            {
                if (!string.IsNullOrEmpty(_logsFolder) && Directory.Exists(_logsFolder))
                {
                    Process.Start(new ProcessStartInfo { FileName = _logsFolder, UseShellExecute = true });
                }
            }
            catch (Exception)
            {
                // Opening Explorer is a convenience; the path is in the details.
            }
        }
    }
}
