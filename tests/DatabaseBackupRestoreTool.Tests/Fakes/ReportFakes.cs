using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Reporting;

namespace DatabaseBackupRestoreTool.Tests.Fakes
{
    /// <summary>Only <see cref="LastResult"/> is used by the report service.</summary>
    internal sealed class FakeExecutionService : IScriptExecutionService
    {
        public event EventHandler RunningChanged { add { } remove { } }

        public bool IsRunning => false;

        public ExecutionSessionResult LastResult { get; set; }

        public Task<OperationResult<ExecutionPlan>> PrepareAsync(ExecutionRequest request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<ExecutionSessionResult> ExecuteAsync(ExecutionPlan plan, ExecutionConfirmation confirmation, IProgress<ExecutionProgress> progress, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>Only <see cref="LastResult"/> is used by the report service.</summary>
    internal sealed class FakeTestingService : ITestingService
    {
        public event EventHandler RunningChanged { add { } remove { } }

        public bool IsRunning => false;

        public TestRunResult LastResult { get; set; }

        public Task<OperationResult<TestingTarget>> LoadAsync(CancellationToken cancellationToken) { throw new NotSupportedException(); }

        public Task<IReadOnlyList<TestScriptItem>> ListScriptsAsync(CancellationToken cancellationToken) { throw new NotSupportedException(); }

        public IReadOnlyList<string> AddLocalScripts(IEnumerable<string> filePaths) { throw new NotSupportedException(); }

        public void RemoveLocalScript(string filePath) { throw new NotSupportedException(); }

        public Task<OperationResult<IReadOnlyList<ProcedureInfo>>> ListProceduresAsync(string databaseName, CancellationToken cancellationToken) { throw new NotSupportedException(); }

        public Task<OperationResult<TestPlan>> PrepareAsync(TestRunRequest request, CancellationToken cancellationToken) { throw new NotSupportedException(); }

        public Task<TestRunResult> RunAsync(TestPlan plan, TestConfirmation confirmation, IProgress<TestProgress> progress, CancellationToken cancellationToken) { throw new NotSupportedException(); }

        public Task<OperationResult<IReadOnlyList<TestRunRecord>>> ListRunsAsync(string databaseName, CancellationToken cancellationToken) { throw new NotSupportedException(); }

        public Task<OperationResult<TestRunDetail>> GetRunAsync(Guid testRunId, CancellationToken cancellationToken) { throw new NotSupportedException(); }
    }

    internal sealed class FixedClock : IClock
    {
        public FixedClock(DateTime utcNow)
        {
            UtcNow = utcNow;
        }

        public DateTime UtcNow { get; set; }

        public DateTime Now => UtcNow.ToLocalTime();
    }

    /// <summary>Sample sessions, test runs and report documents for the reporting tests.</summary>
    internal static class ReportSamples
    {
        public static readonly DateTime Start = new DateTime(2026, 3, 14, 9, 30, 0, DateTimeKind.Utc);

        public static ExecutionSessionDetail Execution(Guid? id = null, string server = "SQLTEST01", string database = "RecruitmentDB_Test",
            ExecutionOverallStatus status = ExecutionOverallStatus.PartialSuccess, DateTime? startedUtc = null)
        {
            DateTime start = startedUtc ?? Start;
            var session = new ExecutionSessionRecord
            {
                ExecutionSessionId = id ?? Guid.NewGuid(),
                ServerName = server,
                DataSource = server,
                DatabaseName = database,
                ConnectionProfileName = "Recruitment test",
                Environment = "Test",
                RepositoryFullName = "contoso/RecruitmentDB",
                BranchName = "main",
                CommitSha = "3f2a9c1d8e7b6a5f4e3d2c1b0a9f8e7d6c5b4a39",
                ScriptFolderPath = "database/RecruitmentDB",
                RunMode = ExecutionRunMode.RunAll,
                FailurePolicy = ExecutionFailurePolicy.StopOnFirstFailure,
                TransactionMode = ExecutionTransactionMode.PerScript,
                CommandTimeoutSeconds = 300,
                TotalScripts = 3,
                PassedScripts = 1,
                FailedScripts = 1,
                SkippedScripts = 1,
                BackupStatus = "Succeeded",
                BackupFile = @"D:\SQLBackups\RecruitmentDB_Test.bak",
                RestoreStatus = "NotApplicable",
                OverallStatus = status,
                StatusMessage = "Execution partially succeeded: 1 passed, 1 failed, 1 skipped.",
                ExecutedBy = @"CONTOSO\jdoe",
                MachineName = "WS-JDOE",
                AppVersion = "1.0.0",
                StartedUtc = start,
                CompletedUtc = start.AddSeconds(7.5),
                DurationMs = 7500
            };
            var scripts = new List<ScriptExecutionRecord>
            {
                new ScriptExecutionRecord
                {
                    Sequence = 1, ScriptName = "01_CreateTables.sql", RelativePath = "database/RecruitmentDB/01_CreateTables.sql",
                    Status = ScriptExecutionStatus.Passed, StartedUtc = start.AddSeconds(1), CompletedUtc = start.AddSeconds(2), DurationMs = 1000,
                    BatchCount = 3, BatchesExecuted = 3, RowsAffected = 12
                },
                new ScriptExecutionRecord
                {
                    Sequence = 2, ScriptName = "02_SeedData.sql", RelativePath = "database/RecruitmentDB/02_SeedData.sql",
                    Status = ScriptExecutionStatus.Failed, StartedUtc = start.AddSeconds(2), CompletedUtc = start.AddSeconds(3), DurationMs = 646,
                    BatchCount = 2, BatchesExecuted = 1, ErrorNumber = 2601, ErrorSeverity = 14, ErrorLine = 3, ErrorBatchNumber = 1,
                    ErrorMessage = "Cannot insert duplicate key row in object 'dbo.Candidate'.", TransactionOutcome = ScriptTransactionOutcome.RolledBack
                },
                new ScriptExecutionRecord
                {
                    Sequence = 3, ScriptName = "03_Cleanup.sql", RelativePath = "database/RecruitmentDB/03_Cleanup.sql",
                    Status = ScriptExecutionStatus.Skipped, SkipReason = "Skipped after an earlier failure."
                }
            };
            var log = new List<ExecutionLogRecord>
            {
                new ExecutionLogRecord { LoggedUtc = start, Level = ExecutionLogLevel.Information, Message = "Execution session started." },
                new ExecutionLogRecord { LoggedUtc = start.AddSeconds(2), Level = ExecutionLogLevel.Output, ScriptSequence = 1, Message = "Tables created" },
                new ExecutionLogRecord { LoggedUtc = start.AddSeconds(3), Level = ExecutionLogLevel.Error, ScriptSequence = 2, Message = "Msg 2601, Level 14\nCannot insert duplicate key row." },
                new ExecutionLogRecord { LoggedUtc = start.AddSeconds(4), Level = ExecutionLogLevel.Warning, Message = "1 script skipped." }
            };
            return new ExecutionSessionDetail { Session = session, Scripts = scripts, Log = log };
        }

        public static TestRunDetail TestRun(Guid? id = null, string server = "SQLTEST01", string database = "RecruitmentDB_Test", DateTime? startedUtc = null)
        {
            DateTime start = startedUtc ?? Start;
            var run = new TestRunRecord
            {
                TestRunId = id ?? Guid.NewGuid(),
                ServerName = server,
                DatabaseName = database,
                IsolationMode = TestIsolationMode.RollBack,
                RunMode = ExecutionRunMode.RunAll,
                RepositoryFullName = "contoso/RecruitmentDB",
                BranchName = "main",
                CommitSha = "3f2a9c1d8e7b6a5f4e3d2c1b0a9f8e7d6c5b4a39",
                RestoreHistoryId = 17,
                TotalTests = 3,
                PassedTests = 1,
                FailedTests = 1,
                WarningTests = 1,
                OverallStatus = ExecutionOverallStatus.PartialSuccess,
                StatusMessage = "PARTIAL SUCCESS: 1 passed, 1 failed, 1 warning(s).",
                ExecutedBy = @"CONTOSO\jdoe",
                MachineName = "WS-JDOE",
                AppVersion = "1.0.0",
                StartedUtc = start,
                CompletedUtc = start.AddSeconds(2),
                DurationMs = 2000
            };
            var results = new List<TestCaseRecord>
            {
                new TestCaseRecord { Sequence = 1, Category = TestCategory.Script, TestName = "Open vacancies are listed", ScriptPath = "tests/01.sql", Status = TestStatus.Passed, Expected = "rows = 3", Actual = "3 rows", StartedUtc = start, DurationMs = 14 },
                new TestCaseRecord { Sequence = 2, Category = TestCategory.Module, TestName = "dbo.usp_Report compiles", ObjectName = "dbo.usp_Report", Status = TestStatus.Failed, ErrorNumber = 207, ErrorLine = 3, ErrorMessage = "Invalid column name 'Phone'.", StartedUtc = start.AddSeconds(1), DurationMs = 29 },
                new TestCaseRecord { Sequence = 3, Category = TestCategory.Reference, TestName = "dbo.usp_Archive references", ObjectName = "dbo.usp_Archive", Status = TestStatus.Warning, Details = "Resolved at run time only.", StartedUtc = start.AddSeconds(1), DurationMs = 5 }
            };
            return new TestRunDetail { Run = run, Results = results };
        }

        /// <summary>A small document with every kind of section and value.</summary>
        public static ReportDocument Document(int rows = 3)
        {
            var document = new ReportDocument
            {
                Title = "Sample report",
                Subtitle = "SQLTEST01 / Sample",
                Status = "Partial success",
                StatusTone = ReportTone.Warning,
                GeneratedUtc = Start,
                GeneratedBy = "tester",
                Producer = "Unit tests",
                FileStem = "Sample_Report",
                TimeZone = TimeZoneInfo.Utc
            };
            var fields = new ReportFieldsSection { Title = "Summary" };
            fields.Add("Server", "SQLTEST01").Add("Started", Start).Add("Duration", TimeSpan.FromSeconds(7.5)).Add("Scripts", 3L, ReportTone.Info);
            document.Sections.Add(fields);

            var table = new ReportTableSection { Title = "Scripts" };
            table.Column("#", ReportColumnKind.Number, 0.4f)
                .Column("Script", ReportColumnKind.Text, 2f)
                .Column("Start time", ReportColumnKind.DateTime)
                .Column("Duration", ReportColumnKind.Duration)
                .Column("Status", ReportColumnKind.Text, 1f, true)
                .Column("Message", ReportColumnKind.Text, 3f);
            for (int i = 1; i <= rows; i++)
            {
                table.Rows.Add(new ReportRow(i % 2 == 0 ? ReportTone.Danger : ReportTone.Success,
                    (long)i, "Script_" + i + ".sql", Start.AddSeconds(i), TimeSpan.FromMilliseconds(250 * i), i % 2 == 0 ? "Failed" : "Passed",
                    i % 2 == 0 ? "=HYPERLINK(\"http://example.invalid\")" : "ok, \"quoted\""));
            }

            document.Sections.Add(table);
            document.PrimaryTable = table;

            var log = new ReportLogSection { Title = "Log" };
            log.Lines.Add(new ReportLogLine { TimeUtc = Start, Level = "Info", Message = "Started" });
            log.Lines.Add(new ReportLogLine { TimeUtc = Start.AddSeconds(1), Level = "Error", Source = "#2", Message = "Msg 2601\nsecond line", Tone = ReportTone.Danger });
            document.Sections.Add(log);
            document.Log = log;
            document.CsvContext.Add(new KeyValuePair<string, string>("Session ID", "abc"));
            return document;
        }
    }
}
