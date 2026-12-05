using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Reporting;
using DatabaseBackupRestoreTool.Tests.Fakes;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class ReportServiceTests
    {
        private FakeAuthorization _authorization = new FakeAuthorization();

        private static readonly TimeZoneInfo PlusTwo = TimeZoneInfo.CreateCustomTimeZone("Test+2", TimeSpan.FromHours(2), "Test+2", "Test+2");

        private string _root;
        private FakeExecutionHistory _executions;
        private FakeTestRunRepository _testRuns;
        private FakeAppDatabase _appDatabase;
        private FakeExecutionService _executionService;
        private FakeTestingService _testingService;
        private AppSessionContext _session;
        private FakeAudit _audit;
        private ReportService _service;

        [SetUp]
        public void SetUp()
        {
            _authorization = new FakeAuthorization();
            _root = Path.Combine(Path.GetTempPath(), "dbrt-reports-" + Guid.NewGuid().ToString("N"));
            _executions = new FakeExecutionHistory();
            _testRuns = new FakeTestRunRepository();
            _appDatabase = new FakeAppDatabase();
            _executionService = new FakeExecutionService();
            _testingService = new FakeTestingService();
            _session = new AppSessionContext();
            _audit = new FakeAudit();
            _service = new ReportService(_executions, _testRuns, _appDatabase, _executionService, _testingService, _session, _audit, new FakeCurrentUser(), _authorization,
                new FixedClock(ReportSamples.Start.AddDays(1)), new NullLogger(), new AppSettings { ReportsFolder = _root })
            {
                TimeZone = PlusTwo
            };
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, true);
            }
        }

        // ------------------------------------------------------------------ search

        [Test]
        public void Search_ConvertsLocalDatesToAUtcRangeThatIncludesTheLastDay()
        {
            var query = new HistoryQuery { Kind = HistoryKind.Execution, FromDate = new DateTime(2026, 3, 1), ToDate = new DateTime(2026, 3, 14) };

            OperationResult<HistorySearchResult> result = _service.SearchAsync(query, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True);
            HistorySearchCriteria criteria = _executions.Searches.Single();
            Assert.That(criteria.FromUtc, Is.EqualTo(new DateTime(2026, 2, 28, 22, 0, 0)));
            Assert.That(criteria.ToUtc, Is.EqualTo(new DateTime(2026, 3, 14, 22, 0, 0)), "start of the day after the 'to' date");
        }

        [Test]
        public void Search_TrimsBlankFiltersAndClampsTop()
        {
            var query = new HistoryQuery { Kind = HistoryKind.Execution, ServerName = "  ", DatabaseName = " Db1 ", Text = "", Top = 100000 };

            _service.SearchAsync(query, CancellationToken.None).GetAwaiter().GetResult();

            HistorySearchCriteria criteria = _executions.Searches.Single();
            Assert.That(criteria.ServerName, Is.Null);
            Assert.That(criteria.DatabaseName, Is.EqualTo("Db1"));
            Assert.That(criteria.Text, Is.Null);
            Assert.That(criteria.Top, Is.EqualTo(HistorySearchCriteria.MaxTop));
        }

        [Test]
        public void Search_RejectsFromAfterToAndOverlongText()
        {
            var reversed = new HistoryQuery { FromDate = new DateTime(2026, 3, 2), ToDate = new DateTime(2026, 3, 1) };
            var tooLong = new HistoryQuery { Text = new string('x', 201) };

            Assert.That(_service.SearchAsync(reversed, CancellationToken.None).GetAwaiter().GetResult().Succeeded, Is.False);
            Assert.That(_service.SearchAsync(tooLong, CancellationToken.None).GetAwaiter().GetResult().Succeeded, Is.False);
            Assert.That(_executions.Searches, Is.Empty, "nothing is sent to the database");
        }

        [Test]
        public void Search_ReturnsStoredSessionsNewestFirst()
        {
            AddStored(ReportSamples.Execution(startedUtc: ReportSamples.Start));
            AddStored(ReportSamples.Execution(startedUtc: ReportSamples.Start.AddHours(2)));
            AddStored(ReportSamples.Execution(server: "OTHER", startedUtc: ReportSamples.Start.AddHours(1)));

            HistorySearchResult result = Search(new HistoryQuery { Kind = HistoryKind.Execution, ServerName = "SQLTEST01" });

            Assert.That(result.Entries.Count, Is.EqualTo(2));
            Assert.That(result.Entries[0].StartedUtc, Is.GreaterThan(result.Entries[1].StartedUtc));
            Assert.That(result.HistoryAvailable, Is.True);
            Assert.That(result.Truncated, Is.False);
        }

        [Test]
        public void Search_MarksTruncatedWhenTheLimitIsReached()
        {
            for (int i = 0; i < 3; i++)
            {
                AddStored(ReportSamples.Execution(startedUtc: ReportSamples.Start.AddMinutes(i)));
            }

            HistorySearchResult result = Search(new HistoryQuery { Kind = HistoryKind.Execution, Top = 2 });

            Assert.That(result.Entries.Count, Is.EqualTo(2));
            Assert.That(result.Truncated, Is.True);
        }

        [Test]
        public void Search_IncludesUnsavedRunOfThisSessionOnce()
        {
            ExecutionSessionResult unsaved = SessionResult(historySaved: false);
            _executionService.LastResult = unsaved;

            HistorySearchResult result = Search(new HistoryQuery { Kind = HistoryKind.Execution });

            Assert.That(result.Entries.Count, Is.EqualTo(1));
            Assert.That(result.Entries[0].Id, Is.EqualTo(unsaved.ExecutionSessionId));
            Assert.That(result.Entries[0].NotSaved, Is.True);
        }

        [Test]
        public void Search_SavedRunOfThisSessionComesFromTheHistoryOnly()
        {
            ExecutionSessionResult saved = SessionResult(historySaved: true);
            _executionService.LastResult = saved;
            AddStored(ReportSamples.Execution(saved.ExecutionSessionId));

            HistorySearchResult result = Search(new HistoryQuery { Kind = HistoryKind.Execution });

            Assert.That(result.Entries.Count, Is.EqualTo(1));
            Assert.That(result.Entries[0].NotSaved, Is.False);
        }

        [Test]
        public void Search_UnsavedRunsAreFilteredLikeTheDatabase()
        {
            _executionService.LastResult = SessionResult(historySaved: false);

            Assert.That(Search(new HistoryQuery { Kind = HistoryKind.Execution, ServerName = "OTHER" }).Entries, Is.Empty);
            Assert.That(Search(new HistoryQuery { Kind = HistoryKind.Execution, Text = "RECRUIT" }).Entries.Count, Is.EqualTo(1), "text matches case-insensitively");
            Assert.That(Search(new HistoryQuery { Kind = HistoryKind.TestRun }).Entries, Is.Empty, "other kind");
            Assert.That(Search(new HistoryQuery { Kind = HistoryKind.Execution, Status = ExecutionOverallStatus.Success }).Entries, Is.Empty);
        }

        [Test]
        public void Search_WithoutApplicationDatabaseListsOnlyThisSessionWithANotice()
        {
            _appDatabase.IsConfigured = false;
            _executionService.LastResult = SessionResult(historySaved: false);

            HistorySearchResult result = Search(new HistoryQuery { Kind = HistoryKind.Execution });

            Assert.That(result.Entries.Count, Is.EqualTo(1));
            Assert.That(result.HistoryAvailable, Is.False);
            StringAssert.Contains("not configured", result.Notice);
            Assert.That(_executions.Searches, Is.Empty);
        }

        [Test]
        public void Search_MissingProcedureExplainsTheSchemaVersion()
        {
            _executions.FailSearch = true;

            OperationResult<HistorySearchResult> result = _service.SearchAsync(new HistoryQuery { Kind = HistoryKind.Execution }, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.False);
            StringAssert.Contains("schema version 8", result.Message);
            StringAssert.Contains("008_Phase9_Reporting.sql", result.Message);
        }

        [Test]
        public void Search_TestRunsUseTheTestRunRepository()
        {
            _testRuns.Started.Add(ReportSamples.TestRun().Run);

            HistorySearchResult result = Search(new HistoryQuery { Kind = HistoryKind.TestRun });

            Assert.That(result.Entries.Single().Kind, Is.EqualTo(HistoryKind.TestRun));
            Assert.That(_testRuns.Searches.Count, Is.EqualTo(1));
            Assert.That(_executions.Searches, Is.Empty);
        }

        [Test]
        public void FilterValues_MergeHistoryAndThisSession()
        {
            _executions.FilterValues = new HistoryFilterValues { Servers = new[] { "SQLPROD01", "sqltest01" }, Databases = new[] { "Db2" } };
            _executionService.LastResult = SessionResult(historySaved: false);

            HistoryFilterValues values = _service.GetFilterValuesAsync(CancellationToken.None).GetAwaiter().GetResult().Value;

            Assert.That(values.Servers, Is.EqualTo(new[] { "SQLPROD01", "SQLTEST01" }), "sorted, case-insensitively distinct");
            Assert.That(values.Databases, Is.EqualTo(new[] { "Db2", "RecruitmentDB_Test" }));
        }

        // ------------------------------------------------------------------ reports

        [Test]
        public void GetReport_ReadsAStoredSession()
        {
            ExecutionSessionDetail detail = ReportSamples.Execution();
            AddStored(detail);

            OperationResult<ExecutionReport> result = _service.GetReportAsync(HistoryKind.Execution, detail.Session.ExecutionSessionId, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Value.FromHistory, Is.True);
            Assert.That(result.Value.Document.PrimaryTable.Rows.Count, Is.EqualTo(3));
            Assert.That(result.Value.Document.GeneratedBy, Is.EqualTo(@"CONTOSO\tester"));
            Assert.That(result.Value.Document.TimeZone, Is.SameAs(PlusTwo));
        }

        [Test]
        public void GetReport_UnknownIdFails()
        {
            OperationResult<ExecutionReport> result = _service.GetReportAsync(HistoryKind.TestRun, Guid.NewGuid(), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.False);
            StringAssert.Contains("was not found", result.Message);
        }

        [Test]
        public void GetReport_UnsavedRunComesFromThisSession()
        {
            ExecutionSessionResult unsaved = SessionResult(historySaved: false);
            _executionService.LastResult = unsaved;

            OperationResult<ExecutionReport> result = _service.GetReportAsync(HistoryKind.Execution, unsaved.ExecutionSessionId, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Value.FromHistory, Is.False);
            Assert.That(result.Value.Entry.NotSaved, Is.True);
        }

        [Test]
        public void GetLatest_PrefersThisSessionsNewestRun()
        {
            _executionService.LastResult = SessionResult(historySaved: true, startedUtc: ReportSamples.Start);
            _testingService.LastResult = new TestRunResult
            {
                TestRunId = Guid.NewGuid(),
                ServerName = "SQLTEST01",
                DatabaseName = "Db1",
                Status = ExecutionOverallStatus.Success,
                StartedUtc = ReportSamples.Start.AddMinutes(5),
                Duration = TimeSpan.FromSeconds(1),
                HistorySaved = true
            };

            OperationResult<ExecutionReport> latest = _service.GetLatestAsync(null, CancellationToken.None).GetAwaiter().GetResult();
            OperationResult<ExecutionReport> latestExecution = _service.GetLatestAsync(HistoryKind.Execution, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(latest.Value.Entry.Kind, Is.EqualTo(HistoryKind.TestRun));
            Assert.That(latestExecution.Value.Entry.Kind, Is.EqualTo(HistoryKind.Execution));
            Assert.That(_executions.Searches, Is.Empty, "no database query needed");
        }

        [Test]
        public void GetLatest_FallsBackToTheNewestInTheHistory()
        {
            AddStored(ReportSamples.Execution(startedUtc: ReportSamples.Start));
            ExecutionSessionDetail newest = ReportSamples.Execution(startedUtc: ReportSamples.Start.AddHours(3));
            AddStored(newest);
            _testRuns.Started.Add(ReportSamples.TestRun(startedUtc: ReportSamples.Start.AddHours(1)).Run);

            OperationResult<ExecutionReport> latest = _service.GetLatestAsync(null, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(latest.Succeeded, Is.True);
            Assert.That(latest.Value.Entry.Id, Is.EqualTo(newest.Session.ExecutionSessionId));
        }

        [Test]
        public void GetLatest_WithNothingAnywhereFails()
        {
            _appDatabase.IsConfigured = false;

            OperationResult<ExecutionReport> latest = _service.GetLatestAsync(null, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(latest.Succeeded, Is.False);
        }

        // ------------------------------------------------------------------ export

        [Test]
        public void DefaultExportPath_UsesTheReportsFolderAndFileStem()
        {
            ExecutionReport report = StoredReport();

            Assert.That(_service.DefaultExportPath(report, ReportFormat.Pdf), Is.EqualTo(Path.Combine(_root, report.Document.FileStem + ".pdf")));
            Assert.That(_service.DefaultExportPath(report, ReportFormat.LogText), Is.EqualTo(Path.Combine(_root, report.Document.FileStem + "_Log.txt")));
        }

        [TestCase(ReportFormat.Pdf, "%PDF")]
        [TestCase(ReportFormat.Excel, "PK")]
        [TestCase(ReportFormat.Csv, "﻿Session ID")]
        [TestCase(ReportFormat.Text, "﻿====")]
        [TestCase(ReportFormat.LogText, "﻿====")]
        public void Export_WritesTheFileCreatesTheFolderAndAudits(ReportFormat format, string start)
        {
            ExecutionReport report = StoredReport();
            string path = Path.Combine(_root, "sub", "report" + ReportFormatting.Extension(format));

            OperationResult<string> result = _service.ExportAsync(report, format, path, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(result.Value, Is.EqualTo(path));
            Assert.That(Encoding.UTF8.GetString(File.ReadAllBytes(path)), Does.StartWith(start));
            Assert.That(_audit.Entries.Single(), Does.StartWith("Report/Export/Success"));
            StringAssert.Contains("File=report", _audit.Entries.Single());
            Assert.That(_audit.Entries.Single(), Does.Not.Contain(_root), "only the file name is audited");
            Assert.That(_session.GetSnapshot().ReportViewed, Is.True);
        }

        [Test]
        public void Export_FileInUseFailsWithAHint()
        {
            ExecutionReport report = StoredReport();
            Directory.CreateDirectory(_root);
            string path = Path.Combine(_root, "locked.csv");
            using (new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
            {
                OperationResult<string> result = _service.ExportAsync(report, ReportFormat.Csv, path, CancellationToken.None).GetAwaiter().GetResult();

                if (result.Succeeded)
                {
                    Assert.Ignore("This platform does not enforce exclusive file locks.");
                }

                StringAssert.Contains("close it and try again", result.Message);
                Assert.That(_audit.Entries.Single(), Does.StartWith("Report/Export/Failure"));
            }
        }

        [Test]
        public void Export_RequiresAFileName()
        {
            OperationResult<string> result = _service.ExportAsync(StoredReport(), ReportFormat.Pdf, "  ", CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.False);
            Assert.That(_audit.Entries, Is.Empty);
        }

        [Test]
        public void MarkViewed_SetsTheWorkflowStepAndAudits()
        {
            _service.MarkViewedAsync(StoredReport()).GetAwaiter().GetResult();

            Assert.That(_session.GetSnapshot().ReportViewed, Is.True);
            Assert.That(_audit.Entries.Single(), Does.StartWith("Report/View/Info"));
        }

        [Test]
        public void Render_ProducesEveryFormat()
        {
            ReportDocument document = StoredReport().Document;

            foreach (ReportFormat format in Enum.GetValues(typeof(ReportFormat)))
            {
                Assert.That(ReportService.Render(document, format).Length, Is.GreaterThan(100), format.ToString());
            }
        }

        // ------------------------------------------------------------------ helpers

        private HistorySearchResult Search(HistoryQuery query)
        {
            OperationResult<HistorySearchResult> result = _service.SearchAsync(query, CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(result.Succeeded, Is.True, result.Message);
            return result.Value;
        }

        private void AddStored(ExecutionSessionDetail detail)
        {
            _executions.Details[detail.Session.ExecutionSessionId] = detail;
        }

        private ExecutionReport StoredReport()
        {
            ExecutionSessionDetail detail = ReportSamples.Execution();
            AddStored(detail);
            return _service.GetReportAsync(HistoryKind.Execution, detail.Session.ExecutionSessionId, CancellationToken.None).GetAwaiter().GetResult().Value;
        }

        private static ExecutionSessionResult SessionResult(bool historySaved, DateTime? startedUtc = null)
        {
            DateTime start = startedUtc ?? ReportSamples.Start;
            return new ExecutionSessionResult
            {
                ExecutionSessionId = Guid.NewGuid(),
                Started = true,
                Plan = new ExecutionPlan
                {
                    ServerName = "SQLTEST01",
                    DatabaseName = "RecruitmentDB_Test",
                    RepositoryFullName = "contoso/RecruitmentDB",
                    CommitSha = "3f2a9c1"
                },
                OverallStatus = ExecutionOverallStatus.Failed,
                StartedUtc = start,
                CompletedUtc = start.AddSeconds(2),
                HistorySaved = historySaved,
                Scripts = new[] { new ScriptRunResult { Sequence = 1, ScriptName = "a.sql", RelativePath = "db/a.sql", Status = ScriptExecutionStatus.Failed } }
            };
        }
    }
}
