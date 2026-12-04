using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.UI.Controls;
using DatabaseBackupRestoreTool.UI.Models;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Forms
{
    /// <summary>
    /// The explicit confirmation before scripts run: target, scripts in execution order, warnings (production,
    /// destructive statements, validation errors, local changes, earlier executions). Execute stays disabled until the
    /// warnings are acknowledged and, for a production database, the database name is typed.
    /// </summary>
    public partial class ExecutionReviewDialog : Form
    {
        private ExecutionPlan _plan;

        public ExecutionReviewDialog()
        {
            InitializeComponent();
            ThemeHelper.StyleGrid(dgvPlan);
            ThemeHelper.StylePrimaryButton(btnExecute);
            ThemeHelper.StyleSecondaryButton(btnCancel);
            lblHeading.ForeColor = AppTheme.TextPrimary;
            lblTarget.ForeColor = AppTheme.TextSecondary;
            lblScriptsHeader.ForeColor = lblWarningsHeader.ForeColor = AppTheme.TextPrimary;
            colSeq.DefaultCellStyle.ForeColor = AppTheme.TextMuted;
            colNotes.DefaultCellStyle.ForeColor = AppTheme.TextSecondary;
        }

        public ExecutionConfirmation Confirmation { get; private set; }

        /// <summary>Shows the review; returns the confirmation, or null when the user cancelled.</summary>
        public static ExecutionConfirmation Ask(IWin32Window owner, ExecutionPlan plan)
        {
            using (var dialog = new ExecutionReviewDialog())
            {
                dialog.Bind(plan);
                return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.Confirmation : null;
            }
        }

        private void Bind(ExecutionPlan plan)
        {
            _plan = plan;
            ExecutionRequest request = plan.Request;
            lblHeading.Text = (request.Mode == ExecutionRunMode.RunAll ? "Run all scripts" : "Run selected scripts")
                              + (plan.IsProduction ? "  -  PRODUCTION DATABASE" : string.Empty);
            lblHeading.ForeColor = plan.IsProduction ? AppTheme.Danger : AppTheme.TextPrimary;
            lblTarget.Text = string.Format(CultureInfo.CurrentCulture,
                "Target:   {0} / {1}{2}{3}\r\nScripts:  {4} script(s), {5} batch(es){6}\r\nOptions:  {7}  ·  {8}  ·  command timeout {9}",
                plan.ServerName, plan.DatabaseName,
                string.IsNullOrEmpty(plan.ProfileName) ? string.Empty : "  (profile " + plan.ProfileName + ", " + plan.Environment + ")",
                string.IsNullOrEmpty(plan.ServerVersion) ? string.Empty : "  ·  " + plan.ServerVersion,
                plan.Scripts.Count, plan.TotalBatches,
                string.IsNullOrEmpty(plan.RepositoryFullName) ? string.Empty
                    : " from " + plan.RepositoryFullName + " @ " + plan.BranchName + " (commit " + FormatHelper.ShortSha(plan.CommitSha) + ")",
                request.FailurePolicy == ExecutionFailurePolicy.StopOnFirstFailure ? "Stop on first failure" : "Continue on failure",
                request.TransactionMode == ExecutionTransactionMode.PerScript ? "Transaction per script" : "No transaction (each batch commits)",
                request.CommandTimeoutSeconds == 0 ? "none" : request.CommandTimeoutSeconds.ToString(CultureInfo.CurrentCulture) + " s");

            dgvPlan.Rows.Clear();
            foreach (PlannedScript script in plan.Scripts)
            {
                string notes = Notes(script);
                int index = dgvPlan.Rows.Add(script.Sequence, script.RelativePath, script.BatchCount, notes);
                if (notes.Length > 0)
                {
                    dgvPlan.Rows[index].Cells[colNotes.Index].Style.ForeColor = AppTheme.GetBadgeForeColor(BadgeKind.Warning);
                    dgvPlan.Rows[index].Cells[colNotes.Index].ToolTipText = notes;
                }
            }

            int attention = plan.Warnings.Count(w => w.Level == ExecutionWarningLevel.Attention);
            lblWarningsHeader.Text = plan.Warnings.Count == 0 ? "Warnings" : string.Format(CultureInfo.CurrentCulture, "Warnings ({0} need attention, {1} for information)", attention, plan.Warnings.Count - attention);
            try
            {
                rtbWarnings.Rtf = SqlRtfRenderer.Warnings(plan.Warnings.OrderByDescending(w => w.Level));
            }
            catch (ArgumentException)
            {
                rtbWarnings.Text = string.Join(Environment.NewLine + Environment.NewLine, plan.Warnings.Select(w => w.Title + Environment.NewLine + w.Detail));
            }

            chkSkipPrevious.Visible = plan.PreviouslyExecutedCount > 0;
            chkSkipPrevious.Text = string.Format(CultureInfo.CurrentCulture, "&Skip the {0} script(s) that already ran successfully on this database", plan.PreviouslyExecutedCount);
            chkBackup.Enabled = plan.BackupAvailable && !plan.BackupRequired;
            chkBackup.Checked = plan.BackupAvailable && (plan.BackupRecommended || plan.BackupRequired);
            lblBackupInfo.Text = plan.BackupAvailable
                ? "To " + plan.BackupFolder + " on the SQL Server computer, for example " + plan.BackupFileName + ". If the backup fails, no script runs."
                  + (plan.BackupRequired ? " Required by the security policy for production databases." : string.Empty)
                : "Not available: " + plan.BackupUnavailableReason + "."
                  + (plan.BackupRequired ? " The security policy requires a backup before execution on production, so the scripts cannot run." : string.Empty);
            lblBackupInfo.ForeColor = plan.BackupAvailable ? AppTheme.TextSecondary : (plan.BackupRequired ? AppTheme.Danger : AppTheme.TextMuted);
            chkAcknowledge.Visible = plan.RequiresAcknowledgement;
            chkAcknowledge.Checked = false;
            pnlProduction.Visible = plan.IsProduction;
            lblProduction.Text = "This is a PRODUCTION database. Type the database name (" + plan.DatabaseName + ") to confirm:";
            lblProduction.ForeColor = AppTheme.Danger;
            if (plan.IsProduction)
            {
                ThemeHelper.StyleDangerButton(btnExecute);
            }

            UpdateExecuteButton();
        }

        private static string Notes(PlannedScript script)
        {
            var notes = new List<string>();
            if (script.PreviousRun != null)
            {
                notes.Add(string.Format(CultureInfo.CurrentCulture, "already executed {0:g}", script.PreviousRun.StartedUtc.ToLocalTime()));
            }

            if (script.LocalState != Business.Models.ScriptSyncState.UpToDate)
            {
                notes.Add(SqlScriptExecutionForm.StateText(script.LocalState).ToLowerInvariant());
            }

            AddCount(notes, script.Analysis.CountIssues(SqlScriptIssueKind.Destructive), "destructive statement(s)");
            AddCount(notes, script.Analysis.CountIssues(SqlScriptIssueKind.Syntax) + script.Analysis.CountIssues(SqlScriptIssueKind.Lexical)
                            + script.Analysis.CountIssues(SqlScriptIssueKind.SqlCmdCommand) + script.Analysis.CountIssues(SqlScriptIssueKind.InvalidSeparator), "validation error(s)");
            AddCount(notes, script.Analysis.CountIssues(SqlScriptIssueKind.DatabaseContextChange), "USE statement(s)");
            if (script.BatchCount == 0)
            {
                notes.Add("no statements (skipped)");
            }

            return string.Join(", ", notes);
        }

        private static void AddCount(List<string> notes, int count, string text)
        {
            if (count > 0)
            {
                notes.Add(count.ToString(CultureInfo.CurrentCulture) + " " + text);
            }
        }

        private int ScriptsToRun()
        {
            return _plan.Scripts.Count(s => s.BatchCount > 0 && !(chkSkipPrevious.Checked && s.PreviousRun != null));
        }

        private void UpdateExecuteButton()
        {
            if (_plan == null)
            {
                return;
            }

            int count = ScriptsToRun();
            bool acknowledged = !_plan.RequiresAcknowledgement || chkAcknowledge.Checked;
            bool typed = !_plan.IsProduction || string.Equals(txtConfirm.Text.Trim(), _plan.DatabaseName, StringComparison.OrdinalIgnoreCase);
            btnExecute.Text = count == 0 ? "Nothing to execute" : string.Format(CultureInfo.CurrentCulture, chkBackup.Checked ? "&Back up and execute {0}" : "&Execute {0} script(s)", count);
            bool backupSatisfied = !_plan.BackupRequired || (_plan.BackupAvailable && chkBackup.Checked);
            btnExecute.Enabled = count > 0 && acknowledged && typed && backupSatisfied;
        }

        private void Input_Changed(object sender, EventArgs e)
        {
            UpdateExecuteButton();
        }

        private void BtnExecute_Click(object sender, EventArgs e)
        {
            UpdateExecuteButton();
            if (!btnExecute.Enabled)
            {
                return;
            }

            Confirmation = new ExecutionConfirmation
            {
                WarningsAcknowledged = !_plan.RequiresAcknowledgement || chkAcknowledge.Checked,
                TypedConfirmation = txtConfirm.Text.Trim(),
                SkipPreviouslyExecuted = chkSkipPrevious.Checked,
                CreateBackup = chkBackup.Enabled && chkBackup.Checked
            };
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
