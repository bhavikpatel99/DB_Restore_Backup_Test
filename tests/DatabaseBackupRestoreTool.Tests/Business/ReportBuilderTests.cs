using System;
using System.Linq;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Reporting;
using DatabaseBackupRestoreTool.Tests.Fakes;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class ReportBuilderTests
    {
        private static readonly ReportContext Context = new ReportContext
        {
            GeneratedUtc = ReportSamples.Start.AddHours(1),
            GeneratedBy = @"CONTOSO\tester",
            Producer = "Database Backup Restore Tool 1.0.0",
            TimeZone = TimeZoneInfo.Utc
        };

        [Test]
        public void Execution_ReportHasTheRequiredSessionFields()
        {
            ExecutionSessionDetail detail = ReportSamples.Execution();

            ReportDocument document = ReportBuilder.BuildExecution(detail, Context);

            Assert.That(document.Title, Is.EqualTo(ReportBuilder.ExecutionTitle));
            Assert.That(document.Status, Is.EqualTo("Partial success"));
            Assert.That(document.StatusTone, Is.EqualTo(ReportTone.Warning));
            var fields = document.Sections.OfType<ReportFieldsSection>().SelectMany(s => s.Fields).ToList();
            string[] labels = fields.Select(f => f.Label).ToArray();
            Assert.That(labels, Is.SupersetOf(new[]
            {
                "Session ID", "Server", "Database", "Repository", "Branch", "Git commit SHA", "Start time", "End time", "Total duration",
                "Total scripts", "Passed", "Failed", "Skipped", "Backup status", "Restore status", "Overall status"
            }));
            Assert.That(fields.First(f => f.Label == "Session ID").Value, Is.EqualTo(detail.Session.ExecutionSessionId.ToString("D")));
            Assert.That(fields.First(f => f.Label == "Git commit SHA").Value, Is.EqualTo(detail.Session.CommitSha));
            Assert.That(fields.First(f => f.Label == "Total duration").Value, Is.EqualTo(TimeSpan.FromMilliseconds(7500)));
            Assert.That(fields.First(f => f.Label == "Backup status").Value, Is.EqualTo("Succeeded"));
            Assert.That(fields.First(f => f.Label == "Restore status").Value, Is.EqualTo("Not applicable"));
            Assert.That(fields.First(f => f.Label == "Failed").Tone, Is.EqualTo(ReportTone.Danger));
            Assert.That(document.Subtitle, Is.EqualTo("SQLTEST01 / RecruitmentDB_Test  ·  contoso/RecruitmentDB @ main (3f2a9c1)"));
        }

        [Test]
        public void Execution_ScriptsTableHasOneRowPerScriptWithErrorDetails()
        {
            ReportDocument document = ReportBuilder.BuildExecution(ReportSamples.Execution(), Context);

            ReportTableSection table = document.PrimaryTable;
            Assert.That(table.Title, Is.EqualTo("Scripts"));
            string[] headers = table.Columns.Select(c => c.Header).ToArray();
            Assert.That(headers, Is.EqualTo(new[] { "#", "Script", "File path", "Start time", "End time", "Duration", "Status", "Batches", "Error batch", "Rows affected", "SQL error", "Message" }));
            Assert.That(table.Rows.Count, Is.EqualTo(3));

            object[] failed = table.Rows[1].Values;
            Assert.That(failed[1], Is.EqualTo("02_SeedData.sql"));
            Assert.That(failed[2], Is.EqualTo("database/RecruitmentDB/02_SeedData.sql"));
            Assert.That(failed[5], Is.EqualTo(TimeSpan.FromMilliseconds(646)));
            Assert.That(failed[6], Is.EqualTo("Failed"));
            Assert.That(failed[7], Is.EqualTo("1 of 2"));
            Assert.That(failed[8], Is.EqualTo(1L));
            Assert.That(failed[10], Is.EqualTo(2601L));
            Assert.That(failed[11], Is.EqualTo("Level 14, Line 3: Cannot insert duplicate key row in object 'dbo.Candidate'. (rolled back)"));
            Assert.That(table.Rows[1].Tone, Is.EqualTo(ReportTone.Danger));

            Assert.That(table.Rows[0].Values[9], Is.EqualTo(12L), "rows affected");
            Assert.That(table.Rows[2].Values[11], Is.EqualTo("Skipped after an earlier failure."));
            Assert.That(table.Rows[2].Tone, Is.EqualTo(ReportTone.Muted));
        }

        [Test]
        public void Execution_LogKeepsLevelsSourcesAndOrder()
        {
            ReportDocument document = ReportBuilder.BuildExecution(ReportSamples.Execution(), Context);

            var lines = document.Log.Lines;
            Assert.That(lines.Select(l => l.Level), Is.EqualTo(new[] { "Info", "Output", "Error", "Warning" }));
            Assert.That(lines[2].Source, Is.EqualTo("#2"));
            Assert.That(lines[2].Tone, Is.EqualTo(ReportTone.Danger));
            Assert.That(lines[0].Source, Is.Null);
        }

        [Test]
        public void Execution_FileStemAndCsvContext()
        {
            Guid id = Guid.Parse("6ac443de-4610-45d0-a8c9-22c5bbb1a3c8");

            ReportDocument document = ReportBuilder.BuildExecution(ReportSamples.Execution(id), Context);

            Assert.That(document.FileStem, Is.EqualTo("Execution_RecruitmentDB_Test_20260314_093000_6ac443de"));
            Assert.That(document.CsvContext.Select(c => c.Key), Is.EqualTo(new[] { "Session ID", "Server", "Database", "Commit SHA" }));
            Assert.That(document.CsvContext[0].Value, Is.EqualTo(id.ToString("D")));
        }

        [Test]
        public void Execution_ProductionIsMarked()
        {
            ExecutionSessionDetail detail = ReportSamples.Execution();
            detail.Session.IsProduction = true;
            detail.Session.Environment = "Production";

            ReportDocument document = ReportBuilder.BuildExecution(detail, Context);

            StringAssert.Contains("(PRODUCTION)", document.Subtitle);
            ReportField environment = document.Sections.OfType<ReportFieldsSection>().SelectMany(s => s.Fields).First(f => f.Label == "Environment");
            Assert.That(environment.Tone, Is.EqualTo(ReportTone.Danger));
        }

        [Test]
        public void Execution_WithoutScriptsHasEmptyTableText()
        {
            ExecutionSessionDetail detail = ReportSamples.Execution(status: ExecutionOverallStatus.NoScripts);
            detail.Scripts = new ScriptExecutionRecord[0];
            detail.Log = new ExecutionLogRecord[0];

            ReportDocument document = ReportBuilder.BuildExecution(detail, Context);

            Assert.That(document.PrimaryTable.Rows, Is.Empty);
            Assert.That(document.PrimaryTable.EmptyText, Is.EqualTo("No scripts were part of this session."));
            Assert.That(document.Status, Is.EqualTo("Nothing run"));
        }

        [Test]
        public void TestRun_ReportHasTestsAndLog()
        {
            TestRunDetail detail = ReportSamples.TestRun();

            ReportDocument document = ReportBuilder.BuildTestRun(detail, Context);

            Assert.That(document.Title, Is.EqualTo(ReportBuilder.TestRunTitle));
            Assert.That(document.PrimaryTable.Columns.Count, Is.EqualTo(13));
            Assert.That(document.PrimaryTable.Rows.Count, Is.EqualTo(3));
            object[] failed = document.PrimaryTable.Rows[1].Values;
            Assert.That(failed[7], Is.EqualTo("Failed"));
            Assert.That(failed[8], Is.EqualTo(207L));
            Assert.That(failed[12], Is.EqualTo("Invalid column name 'Phone'."));
            Assert.That(document.PrimaryTable.Rows[2].Values[12], Is.EqualTo("Resolved at run time only."), "details when there is no error");

            Assert.That(document.Log.Lines.Count, Is.EqualTo(4), "one line per test and the summary");
            Assert.That(document.Log.Lines[1].Level, Is.EqualTo("Error"));
            Assert.That(document.Log.Lines[2].Level, Is.EqualTo("Warning"));
            Assert.That(document.Log.Lines[3].Message, Is.EqualTo(detail.Run.StatusMessage));
            Assert.That(document.FileStem, Does.StartWith("TestRun_RecruitmentDB_Test_20260314_093000_"));

            var fields = document.Sections.OfType<ReportFieldsSection>().SelectMany(s => s.Fields).ToList();
            Assert.That(fields.First(f => f.Label == "Restore used").Value, Is.EqualTo("Restore #17"));
            Assert.That(fields.First(f => f.Label == "Changes").Value, Is.EqualTo("Rolled back"));
        }

        [Test]
        public void ToEntry_CopiesCountsAndStatus()
        {
            ExecutionSessionDetail execution = ReportSamples.Execution();
            HistoryEntry entry = ReportBuilder.ToEntry(execution.Session);

            Assert.That(entry.Kind, Is.EqualTo(HistoryKind.Execution));
            Assert.That(entry.Id, Is.EqualTo(execution.Session.ExecutionSessionId));
            Assert.That(new[] { entry.Total, entry.Passed, entry.Failed, entry.Skipped }, Is.EqualTo(new[] { 3, 1, 1, 1 }));
            Assert.That(entry.Duration, Is.EqualTo(TimeSpan.FromSeconds(7.5)));
            Assert.That(entry.OverallStatus, Is.EqualTo(ExecutionOverallStatus.PartialSuccess));

            HistoryEntry test = ReportBuilder.ToEntry(ReportSamples.TestRun().Run);
            Assert.That(test.Kind, Is.EqualTo(HistoryKind.TestRun));
            Assert.That(test.Warnings, Is.EqualTo(1));
        }

        [Test]
        public void ToDetail_OfAnExecutionResultUsesTheSameRecordsAsTheHistory()
        {
            var result = new ExecutionSessionResult
            {
                ExecutionSessionId = Guid.NewGuid(),
                Started = true,
                Plan = new ExecutionPlan { ServerName = "SQLTEST01", DatabaseName = "Db1", CommitSha = "abc" },
                OverallStatus = ExecutionOverallStatus.Failed,
                StartedUtc = ReportSamples.Start,
                CompletedUtc = ReportSamples.Start.AddSeconds(3),
                Scripts = new[]
                {
                    new ScriptRunResult { Sequence = 1, ScriptName = "a.sql", RelativePath = "db/a.sql", Status = ScriptExecutionStatus.Failed, Error = new SqlServerMessage { Number = 208, Severity = 16 } }
                },
                BackupStatus = "Failed",
                ExecutedBy = "someone"
            };

            ExecutionSessionDetail detail = ReportBuilder.ToDetail(result);

            Assert.That(detail.Session.ServerName, Is.EqualTo("SQLTEST01"));
            Assert.That(detail.Session.FailedScripts, Is.EqualTo(1));
            Assert.That(detail.Session.TotalScripts, Is.EqualTo(1));
            Assert.That(detail.Session.DurationMs, Is.EqualTo(3000));
            Assert.That(detail.Session.BackupStatus, Is.EqualTo("Failed"));
            Assert.That(detail.Session.RestoreStatus, Is.EqualTo("NotApplicable"));
            Assert.That(detail.Scripts.Single().ErrorNumber, Is.EqualTo(208));
        }

        [TestCase("StopOnFirstFailure", "Stop on first failure")]
        [TestCase("NotRequested", "Not requested")]
        [TestCase("RunAll", "Run all")]
        [TestCase("Succeeded", "Succeeded")]
        [TestCase("", "")]
        public void Humanize(string input, string expected)
        {
            Assert.That(ReportBuilder.Humanize(input), Is.EqualTo(expected));
        }

        [Test]
        public void StatusLabelsAndTones()
        {
            Assert.That(ReportBuilder.StatusLabel(ExecutionOverallStatus.PartialSuccess), Is.EqualTo("Partial success"));
            Assert.That(ReportBuilder.StatusLabel(ExecutionOverallStatus.Success), Is.EqualTo("Success"));
            Assert.That(ReportBuilder.StatusTone(ExecutionOverallStatus.Success), Is.EqualTo(ReportTone.Success));
            Assert.That(ReportBuilder.StatusTone(ExecutionOverallStatus.Failed), Is.EqualTo(ReportTone.Danger));
            Assert.That(ReportBuilder.StatusTone(ExecutionOverallStatus.Cancelled), Is.EqualTo(ReportTone.Warning));
            Assert.That(ReportBuilder.StateTone("Failed"), Is.EqualTo(ReportTone.Danger));
            Assert.That(ReportBuilder.StateTone("NotRequested"), Is.EqualTo(ReportTone.Muted));
        }

        [Test]
        public void Reports_DoNotContainConnectionSecrets()
        {
            ExecutionSessionDetail detail = ReportSamples.Execution();

            ReportDocument document = ReportBuilder.BuildExecution(detail, Context);
            string all = System.Text.Encoding.UTF8.GetString(ReportService.Render(document, ReportFormat.Text));

            Assert.That(all, Does.Not.Contain("Password").IgnoreCase);
            Assert.That(all, Does.Not.Contain("Data Source=").IgnoreCase);
        }
    }
}
