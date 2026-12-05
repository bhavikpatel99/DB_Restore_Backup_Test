using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.LocalScripts;
using DatabaseBackupRestoreTool.Data.SqlServer;
using DatabaseBackupRestoreTool.Tests.Fakes;
using NUnit.Framework;
using IOFile = System.IO.File;
using DatabaseBackupRestoreTool.Common.Security;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class TestingServiceTests
    {
        private FakeAuthorization _authorization = new FakeAuthorization();

        private string _root;
        private FakeWorkspaceService _workspace;
        private FakeBackupOperations _server;
        private FakeRestoreHistory _restores;
        private FakeSqlExecutor _executor;
        private FakeObjectInspector _inspector;
        private FakeTestRunRepository _history;
        private FakeAppDatabase _appDatabase;
        private AppSessionContext _session;
        private FakeAudit _audit;
        private ActiveConnectionContext _connection;
        private TestingService _service;

        private static readonly Dictionary<string, string> Files = new Dictionary<string, string>
        {
            { "01_Tables.sql", "CREATE TABLE dbo.Candidate (Id int);\r\nGO\r\nCREATE TABLE dbo.Temp (Id int);\r\nGO\r\nCREATE INDEX IX_Candidate ON dbo.Candidate (Id);\r\n" },
            { "02_Procs.sql", "CREATE OR ALTER PROCEDURE dbo.usp_Get AS SELECT 1;\r\nGO\r\nDROP TABLE dbo.Temp;\r\n" },
            { "tests/01_candidate_tests.sql", "INSERT INTO dbo.Candidate (Id) VALUES (1);\r\nGO\r\n"
                                              + "-- @test Count\r\n-- @expect value = 2\r\nSELECT COUNT(*) FROM dbo.Candidate;\r\nGO\r\n"
                                              + "-- @test Duplicate\r\n-- @expect error 2601\r\nINSERT INTO dbo.Candidate (Id) VALUES (99); -- dup\r\nGO\r\n"
                                              + "-- @test Fails\r\nSELECT FAIL_ME;\r\nGO\r\n"
                                              + "-- @test Rows\r\n-- @expect rows = 3\r\nSELECT ROWS3;\r\n" },
            { "tests/02_delete_test.sql", "-- @test Delete all\r\nDELETE FROM dbo.Candidate;\r\n" },
            { "tests/03_use_test.sql", "USE master;\r\nSELECT 1;\r\n" },
            { "tests/04_syntax_test.sql", "SELECT * FROM WHERE;\r\n" },
            { "tests/05_bad_test.sql", "-- @expect rows about 3\r\nSELECT 1;\r\n" },
            { "smoke_test.sql", "SELECT 1;\r\n" }
        };

        [SetUp]
        public void SetUp()
        {
            _authorization = new FakeAuthorization();
            _root = Path.Combine(Path.GetTempPath(), "testing-tests-" + Guid.NewGuid().ToString("N"));
            var infos = new List<ScriptFileInfo>();
            foreach (KeyValuePair<string, string> file in Files)
            {
                string path = Path.Combine(_root, file.Key.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                IOFile.WriteAllText(path, file.Value);
                infos.Add(new ScriptFileInfo { RelativePath = file.Key, LocalExists = true, LocalFullPath = path, State = ScriptSyncState.LocalOnly });
            }

            _workspace = new FakeWorkspaceService { Current = new ScriptWorkspace { LocalRoot = _root, Files = ScriptWorkspaceService.ApplyExecutionOrder(infos, null) } };
            _server = new FakeBackupOperations();
            _server.Server.ProductVersion = "16.0.4135.4";
            _server.OtherDatabases.Add(new BackupDatabaseItem { Name = "Sales_Test", State = "ONLINE" });
            _server.OtherDatabases.Add(new BackupDatabaseItem { Name = "SalesProd", State = "ONLINE" });
            _server.OtherDatabases.Add(new BackupDatabaseItem { Name = "Chain_Test", State = "RESTORING" });
            _server.OtherDatabases.Add(new BackupDatabaseItem { Name = "DatabaseBackupRestoreTool", State = "ONLINE" });
            _restores = new FakeRestoreHistory();
            _restores.StartAsync(new RestoreHistoryRecord { ServerName = "SQL01", SourceFilePath = @"D:\B\Sales.bak", TargetDatabaseName = "Sales_Test", WithRecovery = true, ExecutedBy = "u", MachineName = "m", StartedUtc = DateTime.UtcNow.AddHours(-1) },
                CancellationToken.None).GetAwaiter().GetResult();
            _restores.Records[0].Status = RestoreStatus.Succeeded;
            _executor = new FakeSqlExecutor { Behavior = Behavior };
            _inspector = new FakeObjectInspector();
            _inspector.ExistingObjects.Add("dbo.Candidate");
            _inspector.ExistingObjects.Add("IX_Candidate");
            _history = new FakeTestRunRepository();
            _appDatabase = new FakeAppDatabase { DatabaseName = "DatabaseBackupRestoreTool" };
            _session = new AppSessionContext();
            _audit = new FakeAudit();
            Connect(DatabaseEnvironment.Test);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, true);
            }
        }

        private void Connect(DatabaseEnvironment environment)
        {
            _connection = new ActiveConnectionContext(new TargetConnectionStringFactory(), new FakeSecretProtector());
            _connection.Set(new ActiveConnection
            {
                Settings = new ConnectionSettings { ServerName = "SQL01", DatabaseName = "TargetDb", AuthenticationType = SqlAuthenticationType.Windows, Environment = environment },
                ServerInfo = new ServerConnectionInfo { ServerName = "SQL01", DatabaseName = "TargetDb", ProductVersion = "16.0.4135.4" },
                Production = new ProductionAssessment()
            });
            _service = new TestingService(_connection, _workspace, new LocalScriptStore(), new SqlScriptAnalyzer(), _executor, _inspector, _server, _restores, _history, _appDatabase,
                new ProductionDetector(new AppSettings { ProductionNamePatterns = new[] { "prod", "prd", "live", "production" } }), _session, _audit, new FakeCurrentUser(), _authorization,
                new SystemClock(), new NullLogger(), new AppSettings());
        }

        private static SqlBatchOutcome Behavior(string sql, FakeExecutionConnection connection, CancellationToken token)
        {
            if (sql.Contains("XACT_STATE"))
            {
                return Rows(new[] { "", "" }, new[] { connection.OpenTransactions > 0 ? "1" : "0", connection.OpenTransactions.ToString() });
            }

            if (sql.Contains("COUNT(*)"))
            {
                return Rows(new[] { "" }, new[] { "2" });
            }

            if (sql.Contains("ROWS3"))
            {
                return Rows(new[] { "Id" }, new[] { "1" }, new[] { "2" });
            }

            if (sql.Contains("dup"))
            {
                return FakeSqlExecutor.Error(2601, "Cannot insert duplicate key row.", 3, 14);
            }

            if (sql.Contains("FAIL_ME"))
            {
                return FakeSqlExecutor.Error(50001, "Test failed on purpose.", 2);
            }

            if (sql.Contains("COMMIT"))
            {
                connection.OpenTransactions = 0;
            }

            return FakeSqlExecutor.Success();
        }

        private static SqlBatchOutcome Rows(string[] columns, params string[][] rows)
        {
            return new SqlBatchOutcome { Succeeded = true, ResultSets = 1, ResultSetSamples = new[] { new SqlResultSetSample { Columns = columns, RowCount = rows.Length, Rows = rows } } };
        }

        private TestPlan Prepare(TestRunRequest request)
        {
            OperationResult<TestPlan> plan = _service.PrepareAsync(request, CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(plan.Succeeded, Is.True, plan.Message);
            return plan.Value;
        }

        private TestRunResult Run(TestPlan plan, TestConfirmation confirmation = null, CancellationToken token = default(CancellationToken))
        {
            return _service.RunAsync(plan, confirmation ?? new TestConfirmation(), null, token).GetAwaiter().GetResult();
        }

        private static TestRunRequest Scripts(params string[] paths)
        {
            return new TestRunRequest { DatabaseName = "Sales_Test", Mode = ExecutionRunMode.RunSelected, ScriptPaths = paths.ToList(), CheckObjects = false, CheckModules = false, CheckReferences = false };
        }

        private static TestCaseOutcome Result(TestRunResult run, string name)
        {
            return run.Results.Single(r => r.Name == name);
        }

        // ------------------------------------------------------------------ target and scripts

        [Test]
        public void The_restored_copy_is_proposed_and_refused_databases_are_hidden()
        {
            TestingTarget target = _service.LoadAsync(CancellationToken.None).GetAwaiter().GetResult().Value;

            Assert.That(target.DefaultDatabase, Is.EqualTo("Sales_Test"));
            Assert.That(target.Databases.Select(d => d.Name), Is.EquivalentTo(new[] { "TargetDb", "Sales_Test", "SalesProd", "Chain_Test" }));
            Assert.That(target.Databases.Single(d => d.Name == "SalesProd").IsProduction, Is.True);
            Assert.That(target.Databases.Single(d => d.Name == "Sales_Test").LastRestore, Is.Not.Null);
        }

        [Test]
        public void A_restore_in_this_session_is_preferred()
        {
            _session.Update(s =>
            {
                s.LastRestoreServer = "SQL01";
                s.LastRestoreDatabase = "TargetDb";
                s.LastRestoreStatus = RestoreStatus.Succeeded;
            });

            TestingTarget target = _service.LoadAsync(CancellationToken.None).GetAwaiter().GetResult().Value;

            Assert.That(target.DefaultDatabase, Is.EqualTo("TargetDb"));
            Assert.That(target.Databases.Single(d => d.Name == "TargetDb").RestoredThisSession, Is.True);
        }

        [Test]
        public void Test_scripts_are_recognised_by_folder_name_and_annotations()
        {
            IReadOnlyList<TestScriptItem> scripts = _service.ListScriptsAsync(CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(scripts.Where(s => s.IsTestScript).Select(s => s.Path), Is.EquivalentTo(new[]
            {
                "tests/01_candidate_tests.sql", "tests/02_delete_test.sql", "tests/03_use_test.sql", "tests/04_syntax_test.sql", "tests/05_bad_test.sql", "smoke_test.sql"
            }));
            Assert.That(scripts.Single(s => s.Path == "tests/01_candidate_tests.sql").CaseCount, Is.EqualTo(4));
        }

        [Test]
        public void Local_files_can_be_added()
        {
            string local = Path.Combine(_root, "mine.sql");
            IOFile.WriteAllText(local, "-- @test Local\r\nSELECT 1;\r\n");

            IReadOnlyList<string> problems = _service.AddLocalScripts(new[] { local, Path.Combine(_root, "notes.txt"), Path.Combine(_root, "missing.sql") });
            IReadOnlyList<TestScriptItem> scripts = _service.ListScriptsAsync(CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(problems.Count, Is.EqualTo(2));
            TestScriptItem item = scripts.Single(s => s.Source == TestScriptSource.Local);
            Assert.That(item.IsTestScript, Is.True);
            Assert.That(item.Path, Is.EqualTo(Path.GetFullPath(local)));
            _service.RemoveLocalScript(item.Path);
            Assert.That(_service.ListScriptsAsync(CancellationToken.None).GetAwaiter().GetResult().Any(s => s.Source == TestScriptSource.Local), Is.False);
        }

        // ------------------------------------------------------------------ prepare: safety

        [TestCase("master", "system database")]
        [TestCase("DatabaseBackupRestoreTool", "application database")]
        [TestCase("Chain_Test", "online")]
        [TestCase("Missing", "does not exist")]
        [TestCase("", "Select the test database")]
        public void Databases_that_cannot_be_tested(string database, string reason)
        {
            OperationResult<TestPlan> plan = _service.PrepareAsync(new TestRunRequest { DatabaseName = database, Mode = ExecutionRunMode.RunAll }, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(plan.Succeeded, Is.False);
            Assert.That(plan.Message, Does.Contain(reason));
        }

        [Test]
        public void Production_changes_are_always_rolled_back()
        {
            OperationResult<TestPlan> plan = _service.PrepareAsync(new TestRunRequest { DatabaseName = "SalesProd", Mode = ExecutionRunMode.RunAll, Isolation = TestIsolationMode.Commit }, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(plan.Succeeded, Is.False);
            Assert.That(plan.Message, Does.Contain("always roll back"));
        }

        [Test]
        public void Production_skips_destructive_scripts_and_procedure_tests()
        {
            var procedure = new ProcedureInfo { Schema = "dbo", Name = "usp_Get" };
            TestRunRequest request = Scripts("tests/01_candidate_tests.sql", "tests/02_delete_test.sql");
            request.DatabaseName = "SalesProd";
            request.ProcedureTests.Add(new ProcedureTestDefinition { Procedure = procedure });

            TestPlan plan = Prepare(request);

            Assert.That(plan.IsProduction, Is.True);
            Assert.That(plan.Scripts.Single(s => s.Item.Path == "tests/02_delete_test.sql").SkipReason, Does.Contain("production"));
            Assert.That(plan.Scripts.Single(s => s.Item.Path == "tests/01_candidate_tests.sql").SkipReason, Is.Null);
            Assert.That(plan.ProcedureTests.Single().SkipReason, Does.Contain("production"));
            Assert.That(plan.Warnings[0], Does.StartWith("PRODUCTION"));
        }

        [Test]
        public void Scripts_that_switch_database_never_run()
        {
            TestRunRequest request = Scripts("tests/03_use_test.sql", "tests/02_delete_test.sql");
            TestPlan plan = Prepare(request);
            OperationResult<TestPlan> only = _service.PrepareAsync(Scripts("tests/03_use_test.sql"), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(plan.Scripts.Single(s => s.Item.Path == "tests/03_use_test.sql").SkipReason, Does.Contain("another database"));
            Assert.That(only.Succeeded, Is.False);
            Assert.That(only.Message, Does.StartWith("Nothing can run.").And.Contain("another database"));
            TestRunResult result = Run(plan);
            Assert.That(result.Results.Single(r => r.ScriptPath == "tests/03_use_test.sql").Status, Is.EqualTo(TestStatus.Skipped));
            Assert.That(_executor.Batches, Has.None.Contains("USE master"));
        }

        [Test]
        public void Invalid_scripts_and_annotations_fail_without_running()
        {
            TestPlan plan = Prepare(Scripts("tests/04_syntax_test.sql", "tests/05_bad_test.sql"));

            Assert.That(plan.Scripts[0].FailReason, Does.Contain("not valid T-SQL"));
            Assert.That(plan.Scripts[1].FailReason, Does.Contain("not understood"));
            TestRunResult result = Run(plan);
            Assert.That(result.Results.All(r => r.Status == TestStatus.Failed), Is.True);
            Assert.That(_executor.Batches.Where(b => !b.Contains("XACT_STATE")), Is.Empty);
        }

        [Test]
        public void Run_all_takes_every_test_script_and_all_checks()
        {
            TestPlan plan = Prepare(new TestRunRequest { DatabaseName = "Sales_Test", Mode = ExecutionRunMode.RunAll });

            Assert.That(plan.Scripts.Count, Is.EqualTo(6));
            Assert.That(plan.Scripts.All(s => s.Item.IsTestScript), Is.True);
        }

        [Test]
        public void Expected_objects_follow_the_scripts_in_order()
        {
            TestPlan plan = Prepare(new TestRunRequest { DatabaseName = "Sales_Test", Mode = ExecutionRunMode.RunSelected, CheckModules = false, CheckReferences = false });

            Assert.That(plan.ExpectedObjects.Select(o => o.Type + " " + o.Name), Is.EqualTo(new[] { "Table Candidate", "Index IX_Candidate", "Procedure usp_Get" }));
        }

        [Test]
        public void Procedure_tests_need_their_required_values()
        {
            var procedure = new ProcedureInfo
            {
                Schema = "dbo", Name = "usp_Add",
                Parameters = new[]
                {
                    new ProcedureParameterInfo { Name = "@Name", TypeName = "nvarchar(50)", HasDefault = false },
                    new ProcedureParameterInfo { Name = "@Phone", TypeName = "nvarchar(30)", HasDefault = true },
                    new ProcedureParameterInfo { Name = "@Id", TypeName = "int", IsOutput = true },
                    new ProcedureParameterInfo { Name = "@List", TypeName = "dbo.IdList", IsReadOnly = true }
                }
            };
            TestRunRequest request = Scripts();
            request.ProcedureTests.Add(new ProcedureTestDefinition { Procedure = procedure });
            request.ProcedureTests.Add(new ProcedureTestDefinition { Procedure = procedure, Arguments = "@Name = N'Ann', @Other = 1" });
            request.ProcedureTests.Add(new ProcedureTestDefinition { Procedure = procedure, Arguments = "@Name = N'Ann', @List = 1" });
            request.ProcedureTests.Add(new ProcedureTestDefinition { Procedure = procedure, Arguments = "@Name = Ann" });
            request.ProcedureTests.Add(new ProcedureTestDefinition { Procedure = procedure, Arguments = "@Name = N'Ann'" });

            TestPlan plan = Prepare(request);

            Assert.That(plan.ProcedureTests[0].SkipReason, Does.Contain("@Name nvarchar(50)"));
            Assert.That(plan.ProcedureTests[1].SkipReason, Does.Contain("@Other is not a parameter"));
            Assert.That(plan.ProcedureTests[2].SkipReason, Does.Contain("table-valued"));
            Assert.That(plan.ProcedureTests[3].SkipReason, Does.Contain("quotes"));
            Assert.That(plan.ProcedureTests[4].SkipReason, Is.Null);
            Assert.That(plan.ProcedureTests[4].Arguments.Single().Value, Is.EqualTo("Ann"));
        }

        [Test]
        public void Nothing_to_test_is_refused()
        {
            OperationResult<TestPlan> plan = _service.PrepareAsync(Scripts(), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(plan.Succeeded, Is.False);
            Assert.That(plan.Message, Does.Contain("Nothing to test"));
        }

        // ------------------------------------------------------------------ run

        [Test]
        public void Test_cases_compare_expected_and_actual_results_and_roll_back()
        {
            TestRunResult result = Run(Prepare(Scripts("tests/01_candidate_tests.sql")));

            Assert.That(Result(result, "Count").Status, Is.EqualTo(TestStatus.Passed));
            Assert.That(Result(result, "Duplicate").Status, Is.EqualTo(TestStatus.Passed));
            TestCaseOutcome fails = Result(result, "Fails");
            Assert.That(fails.Status, Is.EqualTo(TestStatus.Failed));
            Assert.That(fails.Error.Number, Is.EqualTo(50001));
            Assert.That(fails.ErrorLine, Is.EqualTo(12), "line 11 starts the batch, the error is on its second line");
            TestCaseOutcome rows = Result(result, "Rows");
            Assert.That(rows.Status, Is.EqualTo(TestStatus.Failed));
            Assert.That(rows.Expected, Is.EqualTo("rows = 3"));
            Assert.That(rows.Actual, Is.EqualTo("rows = 2"));
            Assert.That(rows.LastResultSet.RowCount, Is.EqualTo(2));
            Assert.That(_executor.Events.First(e => e == "BEGIN" || e.StartsWith("BATCH INSERT", StringComparison.Ordinal)), Is.EqualTo("BEGIN"));
            Assert.That(_executor.Events.Last(e => e != "CLOSE" && e != "UNLOCK"), Is.EqualTo("ROLLBACK"));
            Assert.That(_executor.LocksAcquired, Is.EqualTo(1));
            Assert.That(_executor.LocksReleased, Is.EqualTo(1));
            Assert.That(result.Status, Is.EqualTo(ExecutionOverallStatus.PartialSuccess));
        }

        [Test]
        public void A_failing_setup_fails_every_case()
        {
            _executor.Behavior = (sql, connection, token) => sql.Contains("INSERT INTO dbo.Candidate") ? FakeSqlExecutor.Error(208, "Invalid object name.") : Behavior(sql, connection, token);

            TestRunResult result = Run(Prepare(Scripts("tests/01_candidate_tests.sql")));

            Assert.That(result.Results.Count, Is.EqualTo(4));
            Assert.That(result.Results.All(r => r.Status == TestStatus.Failed && r.Actual.StartsWith("Setup (line 1) failed", StringComparison.Ordinal)), Is.True);
            Assert.That(result.Status, Is.EqualTo(ExecutionOverallStatus.Failed));
        }

        [Test]
        public void A_script_that_commits_by_itself_is_flagged()
        {
            IOFile.WriteAllText(Path.Combine(_root, "tests", "02_delete_test.sql"), "-- @test Commits\r\nDELETE FROM dbo.Candidate WHERE Id = 1;\r\nCOMMIT;\r\nGO\r\n-- @test Later\r\nSELECT 1;\r\n");

            TestRunResult result = Run(Prepare(Scripts("tests/02_delete_test.sql")));

            Assert.That(Result(result, "Commits").Status, Is.EqualTo(TestStatus.Warning));
            Assert.That(Result(result, "Commits").Details, Does.Contain("ended the test transaction"));
            Assert.That(Result(result, "Later").Status, Is.EqualTo(TestStatus.Passed));
            Assert.That(_executor.Events.Count(e => e == "BEGIN"), Is.EqualTo(2), "a new test transaction is started");
        }

        [Test]
        public void Keeping_changes_needs_its_own_confirmation()
        {
            TestRunRequest request = Scripts("tests/02_delete_test.sql");
            request.Isolation = TestIsolationMode.Commit;

            TestRunResult refused = Run(Prepare(request));
            TestRunResult kept = Run(Prepare(request), new TestConfirmation { ConfirmCommit = true });

            Assert.That(refused.Message, Does.StartWith("Not confirmed"));
            Assert.That(kept.Status, Is.EqualTo(ExecutionOverallStatus.Success));
            Assert.That(_executor.Events, Does.Contain("COMMIT"));
            Assert.That(_executor.Events, Has.None.EqualTo("BEGIN"));
        }

        [Test]
        public void The_last_run_is_kept_for_the_reports_but_refused_runs_are_not()
        {
            Assert.That(_service.LastResult, Is.Null);
            TestRunRequest request = Scripts("tests/02_delete_test.sql");
            request.Isolation = TestIsolationMode.Commit;

            TestRunResult refused = Run(Prepare(request));
            Assert.That(refused.Message, Does.StartWith("Not confirmed"));
            Assert.That(_service.LastResult, Is.Null, "a refused run is not a run");

            TestRunResult result = Run(Prepare(Scripts("tests/01_candidate_tests.sql")));

            Assert.That(_service.LastResult, Is.SameAs(result));
            Assert.That(result.Plan, Is.Not.Null);
            Assert.That(result.ExecutedBy, Is.EqualTo(@"CONTOSO\tester"));
        }

        [Test]
        public void A_plan_runs_only_once()
        {
            TestPlan plan = Prepare(Scripts("tests/02_delete_test.sql"));
            Run(plan);

            Assert.That(Run(plan).Message, Does.Contain("already been started"));
        }

        [Test]
        public void Tests_wait_for_script_execution_on_the_same_database()
        {
            _executor.LockAvailable = false;

            TestRunResult result = Run(Prepare(Scripts("tests/02_delete_test.sql")));

            Assert.That(result.Message, Does.Contain("being executed or tested"));
            Assert.That(_executor.Connections, Is.Empty);
        }

        [Test]
        public void Tests_run_in_the_chosen_database()
        {
            Run(Prepare(Scripts("tests/02_delete_test.sql")));

            Assert.That(_executor.ConnectionStrings.Single(), Does.Contain("Initial Catalog=Sales_Test"));
        }

        [Test]
        public void Database_checks_report_objects_modules_and_references()
        {
            _inspector.Modules.Add(new ModuleCheckResult { Schema = "dbo", Name = "usp_Get", TypeDescription = "SQL_STORED_PROCEDURE" });
            _inspector.Modules.Add(new ModuleCheckResult { Schema = "dbo", Name = "usp_Old", TypeDescription = "SQL_STORED_PROCEDURE", ErrorNumber = 207, ErrorMessage = "Invalid column name 'Phone'." });
            _inspector.References.Add(new UnresolvedReference { ReferencingSchema = "dbo", ReferencingName = "usp_Archive", ReferencedName = "Archive" });

            TestRunResult result = Run(Prepare(new TestRunRequest { DatabaseName = "Sales_Test", Mode = ExecutionRunMode.RunSelected }));

            Assert.That(result.Results.Where(r => r.Category == TestCategory.Object).Select(r => r.ObjectName + "=" + r.Status),
                Is.EqualTo(new[] { "dbo.Candidate=Passed", "IX_Candidate ON dbo.Candidate=Passed", "dbo.usp_Get=Failed" }));
            Assert.That(result.Results.Single(r => r.Category == TestCategory.Module && r.Status == TestStatus.Failed).Actual, Does.Contain("207"));
            Assert.That(result.Results.Single(r => r.Category == TestCategory.Module && r.Status == TestStatus.Passed).Actual, Is.EqualTo("1 of 2 compile"));
            Assert.That(result.Results.Single(r => r.Category == TestCategory.Reference).Status, Is.EqualTo(TestStatus.Warning));
        }

        [Test]
        public void A_check_that_cannot_run_is_a_failed_test()
        {
            _inspector.FailModules = true;

            TestRunResult result = Run(Prepare(new TestRunRequest { DatabaseName = "Sales_Test", Mode = ExecutionRunMode.RunSelected, CheckObjects = false, CheckReferences = false }));

            Assert.That(result.Results.Single().Status, Is.EqualTo(TestStatus.Failed));
            Assert.That(result.Results.Single().Details, Does.Contain("VIEW DEFINITION"));
        }

        [Test]
        public void Procedure_tests_compare_rows_return_values_and_errors()
        {
            var get = new ProcedureInfo { Schema = "dbo", Name = "usp_Get" };
            var fail = new ProcedureInfo { Schema = "dbo", Name = "usp_Fail" };
            var commit = new ProcedureInfo { Schema = "dbo", Name = "usp_Commit" };
            _inspector.CallBehavior = (procedure, arguments) =>
            {
                if (procedure.Name == "usp_Fail")
                {
                    var error = new SqlServerMessage { Number = 547, Severity = 16, Message = "FK violation" };
                    return new ProcedureCallResult { Error = error, Errors = new[] { error } };
                }

                return new ProcedureCallResult
                {
                    Succeeded = true, ReturnValue = 5, TransactionEndedByProcedure = procedure.Name == "usp_Commit",
                    ResultSets = new[] { new SqlResultSetSample { Columns = new[] { "Id" }, RowCount = 2, Rows = new[] { new[] { "1" }, new[] { "2" } } } }
                };
            };
            TestRunRequest request = Scripts();
            request.ProcedureTests.Add(new ProcedureTestDefinition { Procedure = get, ExpectedRows = 2, ExpectedReturnValue = 5 });
            request.ProcedureTests.Add(new ProcedureTestDefinition { Procedure = get, ExpectedRows = 3 });
            request.ProcedureTests.Add(new ProcedureTestDefinition { Procedure = fail, ExpectedError = 547 });
            request.ProcedureTests.Add(new ProcedureTestDefinition { Procedure = fail });
            request.ProcedureTests.Add(new ProcedureTestDefinition { Procedure = commit });

            TestRunResult result = Run(Prepare(request));

            Assert.That(result.Results.Select(r => r.Status), Is.EqualTo(new[] { TestStatus.Passed, TestStatus.Failed, TestStatus.Passed, TestStatus.Failed, TestStatus.Warning }));
            Assert.That(result.Results[1].Actual, Is.EqualTo("rows = 2"));
            Assert.That(result.Results[4].Details, Does.Contain("committed or rolled back"));
        }

        [Test]
        public void Cancelling_skips_the_remaining_tests()
        {
            var cts = new CancellationTokenSource();
            _executor.Behavior = (sql, connection, token) =>
            {
                if (sql.Contains("COUNT(*)"))
                {
                    cts.Cancel();
                }

                return Behavior(sql, connection, token);
            };

            TestRunResult result = Run(Prepare(Scripts("tests/01_candidate_tests.sql", "tests/02_delete_test.sql")), null, cts.Token);

            Assert.That(result.Status, Is.EqualTo(ExecutionOverallStatus.Cancelled));
            Assert.That(Result(result, "Count").Status, Is.EqualTo(TestStatus.Failed));
            Assert.That(Result(result, "Delete all").Status, Is.EqualTo(TestStatus.Skipped));
            Assert.That(Result(result, "Rows").Status, Is.EqualTo(TestStatus.Skipped));
        }

        [Test]
        public void Runs_are_recorded_with_the_restore_they_test()
        {
            TestRunResult result = Run(Prepare(Scripts("tests/01_candidate_tests.sql")));

            TestRunRecord run = _history.Started.Single();
            Assert.That(run.RestoreHistoryId, Is.EqualTo(_restores.Records[0].RestoreHistoryId));
            Assert.That(run.IsolationMode, Is.EqualTo(TestIsolationMode.RollBack));
            Assert.That(_history.Results.Select(r => r.Sequence), Is.EqualTo(new[] { 1, 2, 3, 4 }));
            Assert.That(_history.Results.All(r => r.FileSha256 != null && r.FileSha256.Length == 64), Is.True);
            Assert.That(_history.Completed.Single().Value, Is.EqualTo(ExecutionOverallStatus.PartialSuccess));
            Assert.That(result.HistorySaved, Is.True);
            Assert.That(_session.GetSnapshot().LastTestRunStatus, Is.EqualTo(ExecutionOverallStatus.PartialSuccess));
            Assert.That(_audit.Entries.Count(e => e.StartsWith("Testing/TestRun/", StringComparison.Ordinal)), Is.EqualTo(2));
        }

        [Test]
        public void A_history_failure_does_not_stop_the_tests()
        {
            _history.FailStart = true;

            TestRunResult result = Run(Prepare(Scripts("tests/02_delete_test.sql")));

            Assert.That(result.Status, Is.EqualTo(ExecutionOverallStatus.Success));
            Assert.That(result.HistorySaved, Is.False);
            Assert.That(result.HistoryError, Does.Contain("could not be recorded"));
        }

        [Test]
        public void Without_an_application_database_runs_are_not_listed()
        {
            _appDatabase.IsConfigured = false;

            Assert.That(_service.ListRunsAsync(null, CancellationToken.None).GetAwaiter().GetResult().Succeeded, Is.False);
            Assert.That(Run(Prepare(Scripts("tests/02_delete_test.sql"))).HistoryError, Does.Contain("not configured"));
        }

        [Test]
        public void Viewer_cannot_run_tests()
        {
            _authorization.Role = AppRole.Viewer;

            OperationResult<TestPlan> plan = _service.PrepareAsync(Scripts("tests/01_candidate_tests.sql"), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(plan.Succeeded, Is.False);
            Assert.That(plan.Message, Does.Contain("Viewer"));
        }

        [Test]
        public void Developer_cannot_test_against_production_and_the_policy_can_forbid_it_for_everyone()
        {
            _authorization.Role = AppRole.Developer;
            OperationResult<TestPlan> developer = _service.PrepareAsync(new TestRunRequest { DatabaseName = "SalesProd", Mode = ExecutionRunMode.RunAll }, CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(developer.Succeeded, Is.False);
            Assert.That(developer.Message, Does.Contain("DBA"));

            _authorization.Role = AppRole.Administrator;
            _authorization.CurrentPolicy = new SecurityPolicy { AllowProductionTesting = false };
            OperationResult<TestPlan> forbidden = _service.PrepareAsync(new TestRunRequest { DatabaseName = "SalesProd", Mode = ExecutionRunMode.RunAll }, CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(forbidden.Succeeded, Is.False);
        }

    }
}
