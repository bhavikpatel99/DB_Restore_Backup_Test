using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.UI.Controls;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Forms
{
    /// <summary>The complete log of an execution session, with copy and save as text.</summary>
    public partial class ExecutionLogDialog : Form
    {
        private IReadOnlyList<ExecutionLogRecord> _entries = new ExecutionLogRecord[0];
        private string _logsFolder;
        private string _suggestedFileName;

        public ExecutionLogDialog()
        {
            InitializeComponent();
            ThemeHelper.StyleSecondaryButton(btnClose);
            ThemeHelper.StyleSecondaryButton(btnSave);
            ThemeHelper.StyleSecondaryButton(btnCopy);
            ThemeHelper.StyleSecondaryButton(btnOpenAppLog);
            lblHeading.ForeColor = AppTheme.TextPrimary;
            lblDetail.ForeColor = AppTheme.TextSecondary;
            Shown += ExecutionLogDialog_Shown;
        }

        private void ExecutionLogDialog_Shown(object sender, EventArgs e)
        {
            // Set once the window exists: some RichTextBox implementations drop colours assigned before that.
            try
            {
                rtbLog.Rtf = SqlRtfRenderer.Log(_entries);
            }
            catch (ArgumentException)
            {
                rtbLog.Text = SqlRtfRenderer.LogText(_entries);
            }

            rtbLog.SelectionStart = rtbLog.TextLength;
            rtbLog.ScrollToCaret();
        }

        public static void ShowLog(IWin32Window owner, string heading, string detail, IReadOnlyList<ExecutionLogRecord> entries, string logsFolder, string suggestedFileName)
        {
            using (var dialog = new ExecutionLogDialog())
            {
                dialog._entries = entries ?? new ExecutionLogRecord[0];
                dialog._logsFolder = logsFolder;
                dialog._suggestedFileName = suggestedFileName;
                dialog.lblHeading.Text = heading;
                dialog.lblDetail.Text = detail;
                dialog.btnSave.Enabled = dialog.btnCopy.Enabled = dialog._entries.Count > 0;
                dialog.ShowDialog(owner);
            }
        }

        private string Header()
        {
            return lblHeading.Text + Environment.NewLine + lblDetail.Text.Replace("\n", Environment.NewLine) + Environment.NewLine + Environment.NewLine;
        }

        private void BtnCopy_Click(object sender, EventArgs e)
        {
            try
            {
                Clipboard.SetText(Header() + SqlRtfRenderer.LogText(_entries));
            }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException || ex is InvalidOperationException)
            {
                MessageBox.Show(this, "The log could not be copied: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            using (var save = new SaveFileDialog
            {
                Title = "Save execution log",
                Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
                FileName = _suggestedFileName ?? "ExecutionLog.txt",
                OverwritePrompt = true
            })
            {
                if (save.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    File.WriteAllText(save.FileName, Header() + SqlRtfRenderer.LogText(_entries), new UTF8Encoding(true));
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    MessageBox.Show(this, "The log could not be saved: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void BtnOpenAppLog_Click(object sender, EventArgs e)
        {
            try
            {
                FileInfo latest = string.IsNullOrEmpty(_logsFolder) || !Directory.Exists(_logsFolder)
                    ? null
                    : new DirectoryInfo(_logsFolder).GetFiles("app-*.log").OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault();
                if (latest == null)
                {
                    MessageBox.Show(this, "No application log file has been written yet.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                Process.Start(new ProcessStartInfo(latest.FullName) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "The application log could not be opened: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        internal static string SuggestFileName(Guid sessionId, DateTime startedUtc)
        {
            return string.Format(CultureInfo.InvariantCulture, "ExecutionLog_{0:yyyyMMdd_HHmmss}_{1}.txt", startedUtc.ToLocalTime(), sessionId.ToString("N").Substring(0, 8));
        }
    }
}
