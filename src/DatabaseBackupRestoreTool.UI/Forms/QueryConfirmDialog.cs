using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Forms
{
    /// <summary>
    /// The explicit confirmation before a query that needs one runs: where it runs, what it runs, each warning
    /// (UPDATE or DELETE without WHERE, DROP, TRUNCATE and other destructive statements, USE, text that cannot be
    /// checked, several statements in a selection), the backup the policy takes first and, for changes to a production
    /// database, the database name typed by the user. Run stays disabled until all of that is done.
    /// </summary>
    public partial class QueryConfirmDialog : Form
    {
        private QueryExecutionPlan _plan;

        public QueryConfirmDialog()
        {
            InitializeComponent();
            ThemeHelper.StylePrimaryButton(btnRun);
            ThemeHelper.StyleSecondaryButton(btnCancel);
            lblHeading.ForeColor = lblWarningsHeader.ForeColor = AppTheme.TextPrimary;
            lblTarget.ForeColor = lblBackup.ForeColor = lblConfirm.ForeColor = AppTheme.TextSecondary;
            rtbWarnings.BackColor = AppTheme.Surface;
        }

        /// <summary>Shows the plan; true when the user confirmed it.</summary>
        public static bool Ask(IWin32Window owner, QueryExecutionPlan plan)
        {
            using (var dialog = new QueryConfirmDialog())
            {
                dialog.Bind(plan);
                return dialog.ShowDialog(owner) == DialogResult.OK;
            }
        }

        private void Bind(QueryExecutionPlan plan)
        {
            _plan = plan;
            SqlQueryAnalysis analysis = plan.Analysis;
            lblHeading.Text = plan.IsProduction ? "Run on a PRODUCTION database?" : "Confirm the query";
            lblHeading.ForeColor = plan.IsProduction ? AppTheme.Danger : AppTheme.TextPrimary;
            int lastLine = plan.FirstLine + plan.ExecutedText.Count(c => c == '\n');
            lblTarget.Text = string.Format(CultureInfo.CurrentCulture,
                "Server:      {0}\r\nDatabase:   {1}{2}\r\nRuns:          {3}, lines {4}-{5}: {6} batch(es), {7}\r\nMode:          {8}, timeout {9}",
                plan.ServerName, plan.DatabaseName, plan.IsProduction ? "   (PRODUCTION)" : string.Empty,
                DescribeScope(plan.Scope), plan.FirstLine, lastLine, analysis.Batches.Count,
                analysis.Parsed ? QueryEditorService.DescribeKinds(analysis.Statements) : "statements not recognised",
                plan.ReadOnly ? "read-only (rolled back)" : "read-write",
                plan.TimeoutSeconds == 0 ? "none" : plan.TimeoutSeconds + " s");

            rtbWarnings.Clear();
            foreach (QueryWarning warning in plan.Confirmations)
            {
                Append((warning.Line > 0 ? "Line " + warning.Line + ":  " : string.Empty), AppTheme.TextMuted, false);
                Append(warning.Message, ColorOf(warning.Kind), true);
                rtbWarnings.AppendText(Environment.NewLine);
            }

            if (plan.IsProduction && plan.ConfirmationText != null)
            {
                Append("The query can change data or objects in the production database " + plan.DatabaseName + ".", AppTheme.Danger, true);
            }

            if (analysis.ModifiedObjects.Count > 0)
            {
                Append("Objects changed: " + string.Join(", ", analysis.ModifiedObjects.Take(20)) + (analysis.ModifiedObjects.Count > 20 ? ", ..." : string.Empty),
                    AppTheme.TextSecondary, false);
            }

            rtbWarnings.SelectionStart = 0;
            lblBackup.Text = plan.BackupRequired
                ? "Before the query runs, a full, copy-only, verified backup of " + plan.DatabaseName + " is written to " + plan.BackupFolder
                  + " (security policy). If the backup fails, nothing runs."
                : string.Empty;
            lblBackup.Visible = plan.BackupRequired;
            chkAcknowledge.Visible = plan.Confirmations.Count > 0;
            pnlConfirm.Visible = plan.ConfirmationText != null;
            lblConfirm.Text = "Type the database name " + plan.ConfirmationText + " to confirm:";
            btnRun.Text = plan.IsProduction ? "&Run on Production" : "&Run Query";
            if (plan.IsProduction)
            {
                btnRun.BackColor = AppTheme.Danger;
            }

            UpdateRun();
        }

        private void Append(string text, Color color, bool bold)
        {
            rtbWarnings.SelectionStart = rtbWarnings.TextLength;
            rtbWarnings.SelectionColor = color;
            rtbWarnings.SelectionFont = bold ? AppTheme.SemiboldFont : AppTheme.BaseFont;
            rtbWarnings.AppendText(text);
            if (!text.EndsWith(" ", StringComparison.Ordinal))
            {
                rtbWarnings.AppendText(Environment.NewLine);
            }
        }

        private static Color ColorOf(QueryWarningKind kind)
        {
            switch (kind)
            {
                case QueryWarningKind.Destructive:
                case QueryWarningKind.NoWhereClause:
                    return AppTheme.Danger;
                case QueryWarningKind.DatabaseChange:
                case QueryWarningKind.NotParsed:
                case QueryWarningKind.MultipleStatements:
                    return AppTheme.Warning;
                default:
                    return AppTheme.TextPrimary;
            }
        }

        private static string DescribeScope(QueryExecutionScope scope)
        {
            switch (scope)
            {
                case QueryExecutionScope.Selection:
                    return "the selected text";
                case QueryExecutionScope.CurrentBatch:
                    return "the batch at the cursor";
                case QueryExecutionScope.All:
                    return "the whole editor";
                default:
                    return "the selection or the whole editor";
            }
        }

        private void Input_Changed(object sender, EventArgs e)
        {
            UpdateRun();
        }

        private bool Complete()
        {
            return (!chkAcknowledge.Visible || chkAcknowledge.Checked)
                   && (_plan.ConfirmationText == null || string.Equals(txtConfirm.Text.Trim(), _plan.ConfirmationText, StringComparison.Ordinal));
        }

        private void UpdateRun()
        {
            btnRun.Enabled = _plan != null && Complete();
        }

        private void BtnRun_Click(object sender, EventArgs e)
        {
            if (Complete())
            {
                DialogResult = DialogResult.OK;
            }
        }
    }
}
