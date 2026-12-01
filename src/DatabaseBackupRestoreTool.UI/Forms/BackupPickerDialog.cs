using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Forms
{
    /// <summary>
    /// Lists the known backups of a database (SQL Server's msdb history and the tool's own records) so that the user can
    /// pick one to restore instead of typing a path on the SQL Server computer.
    /// </summary>
    public partial class BackupPickerDialog : Form
    {
        private IBackupService _backup;
        private int _loadVersion;

        public BackupPickerDialog()
        {
            InitializeComponent();
            ThemeHelper.StyleGrid(dgvBackups);
            ThemeHelper.StylePrimaryButton(btnSelect);
            ThemeHelper.StyleSecondaryButton(btnCancel);
            lblHeading.ForeColor = AppTheme.TextPrimary;
            lblIntro.ForeColor = lblNote.ForeColor = lblDatabase.ForeColor = AppTheme.TextSecondary;
            colFinished.DefaultCellStyle.ForeColor = AppTheme.TextSecondary;
            colSize.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        /// <summary>The chosen backup file (path on the SQL Server computer).</summary>
        public string FilePath { get; private set; }

        /// <summary>The chosen backup set in the file.</summary>
        public int Position { get; private set; }

        /// <summary>Shows the list; returns false when the user cancelled.</summary>
        public static bool Ask(IWin32Window owner, IBackupService backup, IEnumerable<BackupDatabaseItem> databases, string database, out string filePath, out int position)
        {
            using (var dialog = new BackupPickerDialog())
            {
                dialog._backup = backup;
                foreach (BackupDatabaseItem item in databases.Where(d => !string.Equals(d.Name, "tempdb", StringComparison.OrdinalIgnoreCase)))
                {
                    dialog.cboDatabase.Items.Add(item);
                }

                dialog.cboDatabase.SelectedItem = dialog.cboDatabase.Items.Cast<BackupDatabaseItem>()
                                                      .FirstOrDefault(d => string.Equals(d.Name, database, StringComparison.OrdinalIgnoreCase))
                                                  ?? dialog.cboDatabase.Items.Cast<BackupDatabaseItem>().FirstOrDefault(d => !d.IsSystem);
                dialog.Shown += (sender, e) => dialog.LoadBackups();
                bool ok = dialog.ShowDialog(owner) == DialogResult.OK;
                filePath = dialog.FilePath;
                position = dialog.Position;
                return ok;
            }
        }

        private async void LoadBackups()
        {
            var item = cboDatabase.SelectedItem as BackupDatabaseItem;
            dgvBackups.Rows.Clear();
            UpdateButtons();
            if (item == null)
            {
                lblNote.Text = "Select a database.";
                return;
            }

            int version = ++_loadVersion;
            lblNote.Text = "Loading the backups of " + item.Name + "...";
            Cursor = Cursors.AppStarting;
            try
            {
                BackupList list = await _backup.ListBackupsAsync(item.Name, CancellationToken.None);
                if (IsDisposed || version != _loadVersion)
                {
                    return;
                }

                int skipped = 0;
                foreach (BackupListItem backup in list.Items)
                {
                    if (backup.DeviceType != 2 || string.IsNullOrEmpty(backup.FilePath) || (backup.Status != null && backup.Status != "Succeeded"))
                    {
                        skipped++;
                        continue;
                    }

                    int index = dgvBackups.Rows.Add(
                        backup.FinishedUtc.HasValue ? backup.FinishedUtc.Value.ToLocalTime().ToString("g", CultureInfo.CurrentCulture) : "-",
                        BackupService.Describe(backup.Type) + (backup.IsCopyOnly ? " (copy-only)" : string.Empty) + (backup.Position > 1 ? " · set " + backup.Position : string.Empty),
                        backup.SizeBytes.HasValue ? FormatHelper.FormatBytes(backup.CompressedSizeBytes ?? backup.SizeBytes.Value) : "-",
                        backup.Verification == BackupVerificationStatus.Verified ? "Yes" : backup.Verification == BackupVerificationStatus.Failed ? "FAILED" : "-",
                        backup.FilePath);
                    dgvBackups.Rows[index].Tag = backup;
                    dgvBackups.Rows[index].Cells[colFile.Index].ToolTipText = backup.FilePath;
                }

                var notes = new List<string>(list.Notes);
                notes.Insert(0, string.Format(CultureInfo.CurrentCulture, "{0} backup(s) of {1}.", dgvBackups.Rows.Count, item.Name)
                                + (skipped > 0 ? " " + skipped + " failed or non-disk backup(s) are not shown." : string.Empty)
                                + " The file may have been moved or deleted since; reading it checks that it still exists.");
                lblNote.Text = string.Join("  ", notes);
            }
            catch (Exception ex)
            {
                lblNote.Text = "The backups could not be listed: " + ex.Message;
            }
            finally
            {
                Cursor = Cursors.Default;
                UpdateButtons();
            }
        }

        private void CboDatabase_SelectionChangeCommitted(object sender, EventArgs e)
        {
            LoadBackups();
        }

        private void DgvBackups_SelectionChanged(object sender, EventArgs e)
        {
            UpdateButtons();
        }

        private void DgvBackups_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                BtnSelect_Click(sender, EventArgs.Empty);
            }
        }

        private void BtnSelect_Click(object sender, EventArgs e)
        {
            var backup = dgvBackups.CurrentRow == null ? null : dgvBackups.CurrentRow.Tag as BackupListItem;
            if (backup == null)
            {
                return;
            }

            FilePath = backup.FilePath;
            Position = Math.Max(1, backup.Position);
            DialogResult = DialogResult.OK;
            Close();
        }

        private void UpdateButtons()
        {
            btnSelect.Enabled = dgvBackups.CurrentRow != null && dgvBackups.CurrentRow.Tag is BackupListItem;
        }
    }
}
