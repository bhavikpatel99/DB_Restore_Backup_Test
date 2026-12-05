using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Reporting;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>Who and when, for the header and footer of a report.</summary>
    public sealed class ReportContext
    {
        public DateTime GeneratedUtc { get; set; }
        public string GeneratedBy { get; set; }
        public string Producer { get; set; }
        public TimeZoneInfo TimeZone { get; set; } = TimeZoneInfo.Local;
    }

    /// <summary>
    /// Builds the format-independent report (<see cref="ReportDocument"/>) of an execution session or a test run, and
    /// the history rows. Everything shown comes from the stored records: no connection strings, passwords or tokens are
    /// part of them.
    /// </summary>
    public static class ReportBuilder
    {
        public const string ExecutionTitle = "SQL Script Execution Report";
        public const string TestRunTitle = "SQL Test Run Report";

        // ------------------------------------------------------------------ history rows

        public static HistoryEntry ToEntry(ExecutionSessionRecord s)
        {
            return new HistoryEntry
            {
                Kind = HistoryKind.Execution,
                Id = s.ExecutionSessionId,
                StartedUtc = s.StartedUtc,
                CompletedUtc = s.CompletedUtc,
                Duration = s.DurationMs.HasValue ? TimeSpan.FromMilliseconds(s.DurationMs.Value)
                    : s.CompletedUtc.HasValue ? s.CompletedUtc.Value - s.StartedUtc : (TimeSpan?)null,
                ServerName = s.ServerName,
                DatabaseName = s.DatabaseName,
                IsProduction = s.IsProduction,
                RepositoryFullName = s.RepositoryFullName,
                BranchName = s.BranchName,
                CommitSha = s.CommitSha,
                Total = s.TotalScripts,
                Passed = s.PassedScripts,
                Failed = s.FailedScripts,
                Skipped = s.SkippedScripts,
                BackupStatus = s.BackupStatus,
                RestoreStatus = s.RestoreStatus,
                OverallStatus = s.OverallStatus,
                ExecutedBy = s.ExecutedBy,
                Message = s.StatusMessage
            };
        }

        public static HistoryEntry ToEntry(TestRunRecord r)
        {
            return new HistoryEntry
            {
                Kind = HistoryKind.TestRun,
                Id = r.TestRunId,
                StartedUtc = r.StartedUtc,
                CompletedUtc = r.CompletedUtc,
                Duration = r.DurationMs.HasValue ? TimeSpan.FromMilliseconds(r.DurationMs.Value)
                    : r.CompletedUtc.HasValue ? r.CompletedUtc.Value - r.StartedUtc : (TimeSpan?)null,
                ServerName = r.ServerName,
                DatabaseName = r.DatabaseName,
                IsProduction = r.IsProduction,
                RepositoryFullName = r.RepositoryFullName,
                BranchName = r.BranchName,
                CommitSha = r.CommitSha,
                Total = r.TotalTests,
                Passed = r.PassedTests,
                Failed = r.FailedTests,
                Warnings = r.WarningTests,
                Skipped = r.SkippedTests,
                OverallStatus = r.OverallStatus,
                ExecutedBy = r.ExecutedBy,
                Message = r.StatusMessage
            };
        }

        // ------------------------------------------------------------------ results of this session as history records

        /// <summary>The records of an execution of this application session, as they are (or would be) stored.</summary>
        public static ExecutionSessionDetail ToDetail(ExecutionSessionResult result)
        {
            ExecutionPlan plan = result.Plan ?? new ExecutionPlan();
            ExecutionRequest request = plan.Request ?? new ExecutionRequest();
            var session = new ExecutionSessionRecord
            {
                ExecutionSessionId = result.ExecutionSessionId,
                ServerName = plan.ServerName,
                DataSource = plan.DataSource,
                DatabaseName = plan.DatabaseName,
                ConnectionProfileName = plan.ProfileName,
                IsProduction = plan.IsProduction,
                Environment = plan.Environment.ToString(),
                RepositoryFullName = plan.RepositoryFullName,
                BranchName = plan.BranchName,
                CommitSha = plan.CommitSha,
                ScriptFolderPath = plan.ScriptFolderPath,
                LocalFolder = plan.LocalRoot,
                RunMode = request.Mode,
                FailurePolicy = request.FailurePolicy,
                TransactionMode = request.TransactionMode,
                CommandTimeoutSeconds = request.CommandTimeoutSeconds,
                TotalScripts = result.Scripts.Count,
                PassedScripts = result.Passed,
                FailedScripts = result.Failed,
                SkippedScripts = result.Skipped,
                BackupStatus = result.BackupStatus ?? "NotRequested",
                BackupFile = result.Backup == null ? null : result.Backup.FilePath,
                RestoreStatus = result.RestoreStatus ?? "NotApplicable",
                OverallStatus = result.OverallStatus,
                StatusMessage = result.Message,
                ExecutedBy = result.ExecutedBy,
                MachineName = result.MachineName,
                AppVersion = result.AppVersion,
                StartedUtc = result.StartedUtc,
                CompletedUtc = result.CompletedUtc,
                DurationMs = (long)result.Duration.TotalMilliseconds
            };
            return new ExecutionSessionDetail
            {
                Session = session,
                Scripts = result.Scripts.Select(ScriptExecutionService.ToScriptRecord).ToList(),
                Log = result.Log.ToList()
            };
        }

        /// <summary>The records of a test run of this application session.</summary>
        public static TestRunDetail ToDetail(TestRunResult result)
        {
            TestPlan plan = result.Plan ?? new TestPlan();
            DateTime completed = result.StartedUtc + result.Duration;
            var run = new TestRunRecord
            {
                TestRunId = result.TestRunId,
                ServerName = result.ServerName,
                DatabaseName = result.DatabaseName,
                IsProduction = plan.IsProduction,
                IsolationMode = plan.Isolation,
                RunMode = plan.Request == null ? ExecutionRunMode.RunSelected : plan.Request.Mode,
                RepositoryFullName = plan.RepositoryFullName,
                BranchName = plan.BranchName,
                CommitSha = plan.CommitSha,
                RestoreHistoryId = plan.RestoreHistoryId,
                TotalTests = result.Results.Count,
                PassedTests = result.Passed,
                FailedTests = result.Failed,
                WarningTests = result.Warnings,
                SkippedTests = result.Skipped,
                OverallStatus = result.Status,
                StatusMessage = result.Message,
                ExecutedBy = result.ExecutedBy,
                MachineName = result.MachineName,
                AppVersion = result.AppVersion,
                StartedUtc = result.StartedUtc,
                CompletedUtc = completed,
                DurationMs = (long)result.Duration.TotalMilliseconds
            };
            return new TestRunDetail { Run = run, Results = result.Results.Select(TestingService.ToTestCaseRecord).ToList() };
        }

        // ------------------------------------------------------------------ execution report

        public static ReportDocument BuildExecution(ExecutionSessionDetail detail, ReportContext context)
        {
            ExecutionSessionRecord s = detail.Session;
            ReportDocument document = NewDocument(ExecutionTitle, context, s.OverallStatus);
            document.Subtitle = Subtitle(s.ServerName, s.DatabaseName, s.IsProduction, s.RepositoryFullName, s.BranchName, s.CommitSha);
            document.FileStem = FileStem("Execution", s.DatabaseName, s.StartedUtc, s.ExecutionSessionId, context.TimeZone);

            var session = new ReportFieldsSection { Title = "Execution session" };
            session.Add("Session ID", s.ExecutionSessionId.ToString("D"))
                .Add("Overall status", StatusLabel(s.OverallStatus), StatusTone(s.OverallStatus))
                .Add("Server", s.ServerName)
                .Add("Database", s.DatabaseName)
                .Add("Environment", (s.Environment ?? string.Empty) + (s.IsProduction ? " (PRODUCTION)" : string.Empty), s.IsProduction ? ReportTone.Danger : ReportTone.Neutral)
                .Add("Connection profile", s.ConnectionProfileName)
                .Add("Repository", s.RepositoryFullName)
                .Add("Branch", s.BranchName)
                .Add("Git commit SHA", s.CommitSha)
                .Add("Script folder", s.ScriptFolderPath)
                .Add("Start time", s.StartedUtc)
                .Add("End time", s.CompletedUtc)
                .Add("Total duration", Duration(s.DurationMs, s.StartedUtc, s.CompletedUtc))
                .Add("Run mode", Humanize(s.RunMode.ToString()))
                .Add("On failure", Humanize(s.FailurePolicy.ToString()))
                .Add("Transactions", s.TransactionMode == ExecutionTransactionMode.PerScript ? "One per script" : "None (each batch commits)")
                .Add("Command timeout", s.CommandTimeoutSeconds > 0 ? s.CommandTimeoutSeconds.ToString(CultureInfo.InvariantCulture) + " s" : "None")
                .Add("Executed by", s.ExecutedBy)
                .Add("Computer", s.MachineName)
                .Add("Application version", s.AppVersion);
            document.Sections.Add(session);

            var results = new ReportFieldsSection { Title = "Results" };
            results.Add("Total scripts", (long)s.TotalScripts)
                .Add("Passed", (long)s.PassedScripts, s.PassedScripts > 0 ? ReportTone.Success : ReportTone.Neutral)
                .Add("Failed", (long)s.FailedScripts, s.FailedScripts > 0 ? ReportTone.Danger : ReportTone.Neutral)
                .Add("Skipped", (long)s.SkippedScripts, s.SkippedScripts > 0 ? ReportTone.Muted : ReportTone.Neutral)
                .Add("Backup status", StateLabel(s.BackupStatus), StateTone(s.BackupStatus))
                .Add("Backup file", s.BackupFile)
                .Add("Restore status", StateLabel(s.RestoreStatus), StateTone(s.RestoreStatus))
                .Add("Overall status", StatusLabel(s.OverallStatus), StatusTone(s.OverallStatus))
                .Add("Summary", s.StatusMessage);
            document.Sections.Add(results);

            var scripts = new ReportTableSection { Title = "Scripts", EmptyText = "No scripts were part of this session." };
            scripts.Column("#", ReportColumnKind.Number, 0.35f)
                .Column("Script", ReportColumnKind.Text, 1.6f)
                .Column("File path", ReportColumnKind.Text, 2.1f)
                .Column("Start time", ReportColumnKind.DateTime, 1.2f)
                .Column("End time", ReportColumnKind.DateTime, 1.2f)
                .Column("Duration", ReportColumnKind.Duration, 0.75f)
                .Column("Status", ReportColumnKind.Text, 0.7f, true)
                .Column("Batches", ReportColumnKind.Text, 0.6f)
                .Column("Error batch", ReportColumnKind.Number, 0.55f)
                .Column("Rows affected", ReportColumnKind.Number, 0.7f)
                .Column("SQL error", ReportColumnKind.Number, 0.6f)
                .Column("Message", ReportColumnKind.Text, 3.0f);
            foreach (ScriptExecutionRecord script in detail.Scripts.OrderBy(x => x.Sequence))
            {
                scripts.Rows.Add(new ReportRow(ScriptTone(script.Status),
                    (long)script.Sequence,
                    script.ScriptName,
                    script.RelativePath,
                    script.StartedUtc,
                    script.CompletedUtc,
                    script.DurationMs.HasValue ? TimeSpan.FromMilliseconds(script.DurationMs.Value) : (object)null,
                    script.Status.ToString(),
                    script.BatchCount > 0 ? script.BatchesExecuted.ToString(CultureInfo.InvariantCulture) + " of " + script.BatchCount.ToString(CultureInfo.InvariantCulture) : null,
                    script.ErrorBatchNumber.HasValue ? (long)script.ErrorBatchNumber.Value : (object)null,
                    script.RowsAffected,
                    script.ErrorNumber.HasValue ? (long)script.ErrorNumber.Value : (object)null,
                    ScriptMessage(script)));
            }

            document.Sections.Add(scripts);
            document.PrimaryTable = scripts;

            var log = new ReportLogSection { Title = "Execution log" };
            foreach (ExecutionLogRecord entry in detail.Log)
            {
                log.Lines.Add(new ReportLogLine
                {
                    TimeUtc = entry.LoggedUtc,
                    Level = LevelLabel(entry.Level),
                    Source = entry.ScriptSequence.HasValue ? "#" + entry.ScriptSequence.Value.ToString(CultureInfo.InvariantCulture) : null,
                    Message = entry.Message,
                    Tone = LevelTone(entry.Level)
                });
            }

            document.Sections.Add(log);
            document.Log = log;

            document.CsvContext.Add(new KeyValuePair<string, string>("Session ID", s.ExecutionSessionId.ToString("D")));
            document.CsvContext.Add(new KeyValuePair<string, string>("Server", s.ServerName));
            document.CsvContext.Add(new KeyValuePair<string, string>("Database", s.DatabaseName));
            document.CsvContext.Add(new KeyValuePair<string, string>("Commit SHA", s.CommitSha));
            return document;
        }

        // ------------------------------------------------------------------ test run report

        public static ReportDocument BuildTestRun(TestRunDetail detail, ReportContext context)
        {
            TestRunRecord r = detail.Run;
            ReportDocument document = NewDocument(TestRunTitle, context, r.OverallStatus);
            document.Subtitle = Subtitle(r.ServerName, r.DatabaseName, r.IsProduction, r.RepositoryFullName, r.BranchName, r.CommitSha);
            document.FileStem = FileStem("TestRun", r.DatabaseName, r.StartedUtc, r.TestRunId, context.TimeZone);

            var run = new ReportFieldsSection { Title = "Test run" };
            run.Add("Test run ID", r.TestRunId.ToString("D"))
                .Add("Overall status", StatusLabel(r.OverallStatus), StatusTone(r.OverallStatus))
                .Add("Server", r.ServerName)
                .Add("Database", r.DatabaseName + (r.IsProduction ? " (PRODUCTION)" : string.Empty), r.IsProduction ? ReportTone.Danger : ReportTone.Neutral)
                .Add("Changes", r.IsolationMode == TestIsolationMode.RollBack ? "Rolled back" : "Kept (committed)", r.IsolationMode == TestIsolationMode.RollBack ? ReportTone.Neutral : ReportTone.Warning)
                .Add("Restore used", r.RestoreHistoryId.HasValue ? "Restore #" + r.RestoreHistoryId.Value.ToString(CultureInfo.InvariantCulture) : null)
                .Add("Repository", r.RepositoryFullName)
                .Add("Branch", r.BranchName)
                .Add("Git commit SHA", r.CommitSha)
                .Add("Run mode", Humanize(r.RunMode.ToString()))
                .Add("Start time", r.StartedUtc)
                .Add("End time", r.CompletedUtc)
                .Add("Total duration", Duration(r.DurationMs, r.StartedUtc, r.CompletedUtc))
                .Add("Executed by", r.ExecutedBy)
                .Add("Computer", r.MachineName)
                .Add("Application version", r.AppVersion);
            document.Sections.Add(run);

            var results = new ReportFieldsSection { Title = "Results" };
            results.Add("Total tests", (long)r.TotalTests)
                .Add("Passed", (long)r.PassedTests, r.PassedTests > 0 ? ReportTone.Success : ReportTone.Neutral)
                .Add("Failed", (long)r.FailedTests, r.FailedTests > 0 ? ReportTone.Danger : ReportTone.Neutral)
                .Add("Warnings", (long)r.WarningTests, r.WarningTests > 0 ? ReportTone.Warning : ReportTone.Neutral)
                .Add("Skipped", (long)r.SkippedTests, r.SkippedTests > 0 ? ReportTone.Muted : ReportTone.Neutral)
                .Add("Overall status", StatusLabel(r.OverallStatus), StatusTone(r.OverallStatus))
                .Add("Summary", r.StatusMessage);
            document.Sections.Add(results);

            var tests = new ReportTableSection { Title = "Tests", EmptyText = "No tests were recorded for this run." };
            tests.Column("#", ReportColumnKind.Number, 0.35f)
                .Column("Category", ReportColumnKind.Text, 0.7f)
                .Column("Test", ReportColumnKind.Text, 1.8f)
                .Column("Object", ReportColumnKind.Text, 1.1f)
                .Column("Script", ReportColumnKind.Text, 1.5f)
                .Column("Start time", ReportColumnKind.DateTime, 1.2f)
                .Column("Duration", ReportColumnKind.Duration, 0.7f)
                .Column("Status", ReportColumnKind.Text, 0.7f, true)
                .Column("SQL error", ReportColumnKind.Number, 0.6f)
                .Column("Line", ReportColumnKind.Number, 0.45f)
                .Column("Expected", ReportColumnKind.Text, 1.1f)
                .Column("Actual", ReportColumnKind.Text, 1.1f)
                .Column("Message", ReportColumnKind.Text, 2.0f);
            var log = new ReportLogSection { Title = "Test log" };
            foreach (TestCaseRecord test in detail.Results.OrderBy(x => x.Sequence))
            {
                string message = !string.IsNullOrEmpty(test.ErrorMessage) ? test.ErrorMessage : test.Details;
                tests.Rows.Add(new ReportRow(TestTone(test.Status),
                    (long)test.Sequence,
                    test.Category.ToString(),
                    test.TestName,
                    test.ObjectName,
                    test.ScriptPath,
                    test.StartedUtc,
                    test.DurationMs.HasValue ? TimeSpan.FromMilliseconds(test.DurationMs.Value) : (object)null,
                    test.Status.ToString(),
                    test.ErrorNumber.HasValue ? (long)test.ErrorNumber.Value : (object)null,
                    test.ErrorLine.HasValue ? (long)test.ErrorLine.Value : (object)null,
                    test.Expected,
                    test.Actual,
                    message));
                log.Lines.Add(new ReportLogLine
                {
                    TimeUtc = test.StartedUtc ?? r.StartedUtc,
                    Level = test.Status == TestStatus.Failed ? "Error" : test.Status == TestStatus.Warning ? "Warning" : "Info",
                    Source = "#" + test.Sequence.ToString(CultureInfo.InvariantCulture),
                    Message = TestLogMessage(test),
                    Tone = TestTone(test.Status) == ReportTone.Success ? ReportTone.Neutral : TestTone(test.Status)
                });
            }

            if (r.CompletedUtc.HasValue && !string.IsNullOrEmpty(r.StatusMessage))
            {
                log.Lines.Add(new ReportLogLine { TimeUtc = r.CompletedUtc.Value, Level = "Info", Message = r.StatusMessage, Tone = StatusTone(r.OverallStatus) });
            }

            document.Sections.Add(tests);
            document.PrimaryTable = tests;
            document.Sections.Add(log);
            document.Log = log;

            document.CsvContext.Add(new KeyValuePair<string, string>("Test run ID", r.TestRunId.ToString("D")));
            document.CsvContext.Add(new KeyValuePair<string, string>("Server", r.ServerName));
            document.CsvContext.Add(new KeyValuePair<string, string>("Database", r.DatabaseName));
            document.CsvContext.Add(new KeyValuePair<string, string>("Commit SHA", r.CommitSha));
            return document;
        }

        // ------------------------------------------------------------------ labels and tones

        public static string StatusLabel(ExecutionOverallStatus status)
        {
            switch (status)
            {
                case ExecutionOverallStatus.PartialSuccess: return "Partial success";
                case ExecutionOverallStatus.NoScripts: return "Nothing run";
                default: return status.ToString();
            }
        }

        public static ReportTone StatusTone(ExecutionOverallStatus status)
        {
            switch (status)
            {
                case ExecutionOverallStatus.Success: return ReportTone.Success;
                case ExecutionOverallStatus.Failed: return ReportTone.Danger;
                case ExecutionOverallStatus.PartialSuccess:
                case ExecutionOverallStatus.Cancelled:
                case ExecutionOverallStatus.Interrupted: return ReportTone.Warning;
                case ExecutionOverallStatus.Running: return ReportTone.Info;
                default: return ReportTone.Muted;
            }
        }

        /// <summary>"NotRequested" becomes "Not requested".</summary>
        public static string StateLabel(string state)
        {
            return string.IsNullOrEmpty(state) ? null : Humanize(state);
        }

        public static ReportTone StateTone(string state)
        {
            return string.Equals(state, "Succeeded", StringComparison.OrdinalIgnoreCase) ? ReportTone.Success
                : string.Equals(state, "Failed", StringComparison.OrdinalIgnoreCase) ? ReportTone.Danger
                : ReportTone.Muted;
        }

        public static ReportTone ScriptTone(ScriptExecutionStatus status)
        {
            switch (status)
            {
                case ScriptExecutionStatus.Passed: return ReportTone.Success;
                case ScriptExecutionStatus.Failed: return ReportTone.Danger;
                case ScriptExecutionStatus.Skipped: return ReportTone.Muted;
                default: return ReportTone.Info;
            }
        }

        public static ReportTone TestTone(TestStatus status)
        {
            switch (status)
            {
                case TestStatus.Passed: return ReportTone.Success;
                case TestStatus.Failed: return ReportTone.Danger;
                case TestStatus.Warning: return ReportTone.Warning;
                default: return ReportTone.Muted;
            }
        }

        public static string LevelLabel(ExecutionLogLevel level)
        {
            return level == ExecutionLogLevel.Information ? "Info" : level.ToString();
        }

        public static ReportTone LevelTone(ExecutionLogLevel level)
        {
            switch (level)
            {
                case ExecutionLogLevel.Error: return ReportTone.Danger;
                case ExecutionLogLevel.Warning: return ReportTone.Warning;
                case ExecutionLogLevel.Output: return ReportTone.Info;
                default: return ReportTone.Neutral;
            }
        }

        /// <summary>"StopOnFirstFailure" becomes "Stop on first failure".</summary>
        public static string Humanize(string pascal)
        {
            if (string.IsNullOrEmpty(pascal))
            {
                return pascal;
            }

            var builder = new StringBuilder();
            for (int i = 0; i < pascal.Length; i++)
            {
                char c = pascal[i];
                if (i > 0 && char.IsUpper(c) && !char.IsUpper(pascal[i - 1]))
                {
                    builder.Append(' ').Append(char.ToLowerInvariant(c));
                }
                else
                {
                    builder.Append(c);
                }
            }

            return builder.ToString();
        }

        // ------------------------------------------------------------------ helpers

        private static ReportDocument NewDocument(string title, ReportContext context, ExecutionOverallStatus status)
        {
            return new ReportDocument
            {
                Title = title,
                Status = StatusLabel(status),
                StatusTone = StatusTone(status),
                GeneratedUtc = context.GeneratedUtc,
                GeneratedBy = context.GeneratedBy,
                Producer = context.Producer,
                TimeZone = context.TimeZone ?? TimeZoneInfo.Local
            };
        }

        private static string Subtitle(string server, string database, bool production, string repository, string branch, string commit)
        {
            string text = (server ?? "?") + " / " + (database ?? "?") + (production ? " (PRODUCTION)" : string.Empty);
            if (!string.IsNullOrEmpty(repository))
            {
                text += "  ·  " + repository + (string.IsNullOrEmpty(branch) ? string.Empty : " @ " + branch)
                        + (string.IsNullOrEmpty(commit) ? string.Empty : " (" + (commit.Length > 7 ? commit.Substring(0, 7) : commit) + ")");
            }

            return text;
        }

        private static string FileStem(string kind, string database, DateTime startedUtc, Guid id, TimeZoneInfo zone)
        {
            return ReportFormatting.SafeFileStem(kind + "_" + (database ?? "Database") + "_"
                                                 + ReportFormatting.ToZone(startedUtc, zone).ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)
                                                 + "_" + id.ToString("N").Substring(0, 8));
        }

        private static object Duration(long? durationMs, DateTime started, DateTime? completed)
        {
            if (durationMs.HasValue)
            {
                return TimeSpan.FromMilliseconds(durationMs.Value);
            }

            return completed.HasValue ? completed.Value - started : (object)null;
        }

        internal static string ScriptMessage(ScriptExecutionRecord script)
        {
            if (script.Status == ScriptExecutionStatus.Skipped)
            {
                return script.SkipReason;
            }

            if (script.ErrorNumber.HasValue || !string.IsNullOrEmpty(script.ErrorMessage))
            {
                var text = new StringBuilder();
                if (script.ErrorSeverity.HasValue)
                {
                    text.Append("Level ").Append(script.ErrorSeverity.Value.ToString(CultureInfo.InvariantCulture)).Append(", ");
                }

                if (!string.IsNullOrEmpty(script.ErrorProcedure))
                {
                    text.Append("Procedure ").Append(script.ErrorProcedure).Append(", ");
                }

                if (script.ErrorLine.HasValue)
                {
                    text.Append("Line ").Append(script.ErrorLine.Value.ToString(CultureInfo.InvariantCulture)).Append(", ");
                }

                if (text.Length > 0)
                {
                    text.Length -= 2;
                    text.Append(": ");
                }

                text.Append(script.ErrorMessage);
                if (script.TransactionOutcome == ScriptTransactionOutcome.RolledBack)
                {
                    text.Append(" (rolled back)");
                }

                return text.ToString();
            }

            return script.TransactionOutcome == ScriptTransactionOutcome.RolledBack ? "Rolled back" : null;
        }

        private static string TestLogMessage(TestCaseRecord test)
        {
            string text = test.Category + " \"" + test.TestName + "\": " + test.Status;
            if (!string.IsNullOrEmpty(test.ErrorMessage))
            {
                text += (test.ErrorNumber.HasValue ? " (Msg " + test.ErrorNumber.Value.ToString(CultureInfo.InvariantCulture) + ")" : string.Empty) + " - " + test.ErrorMessage;
            }
            else if (test.Status != TestStatus.Passed && !string.IsNullOrEmpty(test.Details))
            {
                text += " - " + test.Details;
            }

            if (test.Status == TestStatus.Failed && (test.Expected != null || test.Actual != null))
            {
                text += "\nExpected: " + test.Expected + "\nActual:   " + test.Actual;
            }

            return text;
        }
    }
}
