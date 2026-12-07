using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Forms
{
    /// <summary>
    /// The confirmation before table edits are saved when more than one row changes, any row is deleted, or the database
    /// is production: where the changes go, what they are (row counts and column names, never values), the warnings
    /// (triggers, cascading deletes, history tables), the backup the policy takes first and, for production, the
    /// database name typed by the user. Save stays disabled until all of that is done.
    /// </summary>
    public partial class TableSaveConfirmDialog : Form
    {
        private TableSavePlan _plan;

        public TableSaveConfirmDialog()
        {
            InitializeComponent();
            ThemeHelper.StylePrimaryButton(btnSave);
            ThemeHelper.StyleSecondaryButton(btnCancel);
            lblHeading.ForeColor = lblSummaryHeader.ForeColor = AppTheme.TextPrimary;
            lblTarget.ForeColor = lblBackup.ForeColor = lblConfirm.ForeColor = AppTheme.TextSecondary;
            rtbSummary.BackColor = AppTheme.Surface;
        }

        /// <summary>Shows the plan; returns the confirmation the user typed (empty when none is needed), or null when cancelled.</summary>
        public static string Ask(IWin32Window owner, TableSavePlan plan)
        {
            using (var dialog = new TableSaveConfirmDialog())
            {
                dialog.Bind(plan);
                return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.txtConfirm.Text.Trim() : null;
            }
        }

        private void Bind(TableSavePlan plan)
        {
            _plan = plan;
            lblHeading.Text = plan.IsProduction ? "Change rows in a PRODUCTION database?" : "Save the changes?";
            lblHeading.ForeColor = plan.IsProduction ? AppTheme.Danger : AppTheme.TextPrimary;
            lblTarget.Text = string.Format(CultureInfo.CurrentCulture,
                "Server:      {0}\r\nDatabase:   {1}{2}\r\nTable:         {3}\r\nRows:          {4} inserted, {5} changed, {6} deleted - in one transaction (all or nothing)",
                plan.ServerName, plan.DatabaseName, plan.IsProduction ? "   (PRODUCTION)" : string.Empty, plan.TableName,
                plan.Inserts, plan.Updates, plan.Deletes);

            rtbSummary.Clear();
            foreach (string line in plan.Summary)
            {
                Append(line, AppTheme.TextPrimary, true);
            }

            if (!string.IsNullOrEmpty(plan.MatchDescription))
            {
                Append("Rows are matched by " + DescribeMatch(plan.MatchDescription)
                       + ". If a row was changed or deleted by someone else since it was read, nothing is saved.", AppTheme.TextSecondary, false);
            }

            foreach (string warning in plan.Warnings)
            {
                Append(warning, AppTheme.Warning, true);
            }

            if (plan.Deletes > 0)
            {
                Append(plan.Deletes + " row(s) are deleted. This cannot be undone from this window.", AppTheme.Danger, true);
            }

            rtbSummary.SelectionStart = 0;
            lblBackup.Text = plan.BackupRequired
                ? "Before the changes are saved, a full, copy-only, verified backup of " + plan.DatabaseName + " is written to " + plan.BackupFolder
                  + " (security policy). If the backup fails, nothing is changed."
                : string.Empty;
            lblBackup.Visible = plan.BackupRequired;
            chkAcknowledge.Visible = plan.Deletes > 0 || plan.Warnings.Count > 0;
            pnlConfirm.Visible = plan.ConfirmationText != null;
            lblConfirm.Text = "Type the database name " + plan.ConfirmationText + " to confirm:";
            btnSave.Text = plan.IsProduction ? "&Save on Production" : "&Save Changes";
            if (plan.IsProduction)
            {
                btnSave.BackColor = AppTheme.Danger;
            }

            UpdateSave();
        }

        internal static string DescribeMatch(string match)
        {
            string key = match.StartsWith("PrimaryKey", StringComparison.Ordinal) ? "the primary key" : "a unique key";
            return match.EndsWith("RowVersion", StringComparison.Ordinal) ? key + " and the rowversion" : key + " and the values as read";
        }

        private void Append(string text, Color color, bool bold)
        {
            rtbSummary.SelectionStart = rtbSummary.TextLength;
            rtbSummary.SelectionColor = color;
            rtbSummary.SelectionFont = bold ? AppTheme.SemiboldFont : AppTheme.BaseFont;
            rtbSummary.AppendText(text + Environment.NewLine);
        }

        private void Input_Changed(object sender, EventArgs e)
        {
            UpdateSave();
        }

        private bool Complete()
        {
            return (!chkAcknowledge.Visible || chkAcknowledge.Checked)
                   && (_plan.ConfirmationText == null || string.Equals(txtConfirm.Text.Trim(), _plan.ConfirmationText, StringComparison.Ordinal));
        }

        private void UpdateSave()
        {
            btnSave.Enabled = _plan != null && Complete();
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (Complete())
            {
                DialogResult = DialogResult.OK;
            }
        }
    }
}
