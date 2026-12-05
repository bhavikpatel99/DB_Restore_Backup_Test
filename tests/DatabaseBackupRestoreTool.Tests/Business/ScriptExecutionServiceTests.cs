using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.LocalScripts;
using DatabaseBackupRestoreTool.Data.SqlServer;
using DatabaseBackupRestoreTool.Tests.Fakes;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class ScriptExecutionServiceTests
    {
        private FakeAuthorization _authorization = new FakeAuthorization();

        private string _root;
        private FakeWorkspaceService _workspace;
        private ActiveConnectionContext _connection;
        private FakeSqlExecutor _executor;
        private FakeExecutionHistory _history;
        private FakeAppDatabase _appDatabase;
        private AppSessionContext _session;
        private FakeAudit _audit;
        private ScriptExecutionService _service;
        private readonly FakeSecretProtector _protector = new FakeSecretProtector();

        [SetUp]
        public void SetUp()
        {
            _authorization = new FakeAuthorization();
            _root = Path.Combine(Path.GetTempPath(), "dbrt-exec-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _workspace = new FakeWorkspaceService();
            _connection = new ActiveConnectionContext(new TargetConnectionStringFactory(), _protector);
            Connect(DatabaseEnvironment.Test, production: false);
            _executor = new FakeSqlExecutor();
            _history = new FakeExecutionHistory();
            _appDatabase = new FakeAppDatabase();
            _session = new AppSessionContext();
            _audit = new FakeAudit();
            _service = new ScriptExecutionService(_connection, _workspace, new LocalScriptStore(), new SqlScriptAnalyzer(), _executor, _history, _appDatabase,
                _session, _audit, new FakeCurrentUser(), _authorization, new SystemClock(), new NullLogger());

            AddScript("01_Tables.sql", "CREATE TABLE dbo.A (Id int);\r\nGO\r\nINSERT INTO dbo.A VALUES (1);\r\nGO 2\r\n");
            AddScript("02_Procs.sql", "CREATE PROCEDURE dbo.P AS SELECT 1;\r\nGO\r\nPRINT 'done';\r\n");
            AddScript("10_Last.sql", "SELECT COUNT(*) FROM dbo.A;\r\n");
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_root, true);
        }

        private void Connect(DatabaseEnvironment environment, bool production, SqlAuthenticationType auth = SqlAuthenticationType.Windows, string password = null)
        {
            _connection.Set(new ActiveConnection
            {
                Settings = new ConnectionSettings { ProfileName = "Test profile", ServerName = "SQL01", DatabaseName = "TargetDb", AuthenticationType = auth, UserName = auth == SqlAuthenticationType.SqlServer ? "app" : null, Environment = environment },
                ProtectedPassword = password == null ? null : _protector.Protect(password),
                ServerInfo = new ServerConnectionInfo { ServerName = "SQL01", DatabaseName = "TargetDb", ProductVersion = "16.0.4135.4", CanBackupDatabase = true },
                Production = new ProductionAssessment { DeclaredProduction = production }
            });
        }

        private void AddScript(string relativePath, string content, ScriptSyncState state = ScriptSyncState.UpToDate)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(content);
            string path = Path.Combine(_root, relativePath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, bytes);
            List<ScriptFileInfo> files = _workspace.Current == null ? new List<ScriptFileInfo>() : _workspace.Current.Files.Where(f => f.RelativePath != relativePath).ToList();
            files.Add(new ScriptFileInfo
            {
                RelativePath = relativePath, LocalExists = true, LocalFullPath = path, State = state,
                RepositoryPath = "sql/" + relativePath, RepositoryBlobSha = state == ScriptSyncState.UpToDate ? GitBlobHasher.ComputeBlobSha(bytes) : new string('0', 40)
            });
            _workspace.Current = new ScriptWorkspace { LocalRoot = _root, Files = ScriptWorkspaceService.ApplyExecutionOrder(files, null) };
        }

        private ExecutionPlan Prepare(ExecutionRunMode mode = ExecutionRunMode.RunAll, ExecutionFailurePolicy policy = ExecutionFailurePolicy.StopOnFirstFailure,
            ExecutionTransactionMode transaction = ExecutionTransactionMode.None, params string[] selected)
        {
            OperationResult<ExecutionPlan> result = _service.PrepareAsync(new ExecutionRequest
            {
                Mode = mode, RelativePaths = selected, FailurePolicy = policy, TransactionMode = transaction, CommandTimeoutSeconds = 30
            }, CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(result.Succeeded, Is.True, result.Message);
            return result.Value;
        }

        private ExecutionSessionResult Execute(ExecutionPlan plan, ExecutionConfirmation confirmation = null, CancellationToken token = default(CancellationToken), List<ExecutionProgress> progress = null)
        {
            return _service.ExecuteAsync(plan, confirmation ?? new ExecutionConfirmation { WarningsAcknowledged = true }, progress == null ? null : new ListProgress(progress), token).GetAwaiter().GetResult();
        }

        private string Batch(string sql)
        {
            return _executor.Batches.Single(b => b.Contains(sql));
        }

        // ------------------------------------------------------------------ prepare

        [Test]
        public void Prepare_requires_a_connection_downloaded_scripts_and_a_selection()
        {
            _connection.Clear();
            Assert.That(_service.PrepareAsync(new ExecutionRequest { Mode = ExecutionRunMode.RunAll }, CancellationToken.None).Result.Message, Does.Contain("No database connection"));

            Connect(DatabaseEnvironment.Test, false);
            Assert.That(_service.PrepareAsync(new ExecutionRequest { Mode = ExecutionRunMode.RunSelected }, CancellationToken.None).Result.Message, Does.Contain("No scripts are selected"));

            _workspace.Current = null;
            Assert.That(_service.PrepareAsync(new ExecutionRequest { Mode = ExecutionRunMode.RunAll }, CancellationToken.None).Result.Message, Does.Contain("No scripts are downloaded"));
        }

        [Test]
        public void Plan_contains_the_reviewed_content_in_execution_order()
        {
            ExecutionPlan plan = Prepare(ExecutionRunMode.RunSelected, selected: new[] { "10_Last.sql", "01_Tables.sql" });

            Assert.That(plan.Scripts.Select(s => s.RelativePath), Is.EqualTo(new[] { "01_Tables.sql", "10_Last.sql" }));
            Assert.That(plan.Scripts.Select(s => s.Sequence), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(plan.Scripts[0].BatchCount, Is.EqualTo(2));
            Assert.That(plan.Scripts[0].Sha256, Is.EqualTo(GitBlobHasher.ComputeSha256(File.ReadAllBytes(Path.Combine(_root, "01_Tables.sql")))));
            Assert.That(plan.Scripts[0].LocalState, Is.EqualTo(ScriptSyncState.UpToDate));
            Assert.That(plan.ServerName, Is.EqualTo("SQL01"));
            Assert.That(plan.ServerMajorVersion, Is.EqualTo(16));
            Assert.That(plan.HistoryAvailable, Is.True);
            Assert.That(plan.IsProduction, Is.False);
        }

        [Test]
        public void Warnings_need_acknowledgement_for_destructive_statements_and_local_changes()
        {
            AddScript("20_Cleanup.sql", "DELETE FROM dbo.A;\r\n");
            AddScript("30_Edited.sql", "SELECT 2;\r\n", ScriptSyncState.ModifiedLocally);

            ExecutionPlan plan = Prepare();

            Assert.That(plan.RequiresAcknowledgement, Is.True);
            Assert.That(plan.Warnings.Single(w => w.RelativePath == "20_Cleanup.sql").Detail, Does.Contain("Line 1: DELETE FROM dbo.A"));
            Assert.That(plan.Warnings.Any(w => w.Title.StartsWith("1 script(s) differ", StringComparison.Ordinal) && w.Detail.Contains("30_Edited.sql: modified locally")), Is.True);
            Assert.That(plan.Warnings.Any(w => w.Title == "No backup was taken in this session" && w.Level == ExecutionWarningLevel.Information), Is.True);
        }

        [Test]
        public void Production_requires_the_typed_database_name()
        {
            _authorization.CurrentPolicy.RequireBackupBeforeProductionExecution = false;
            Connect(DatabaseEnvironment.Production, production: true);
            ExecutionPlan plan = Prepare();

            Assert.That(plan.RequiredConfirmationText, Is.EqualTo("TargetDb"));
            Assert.That(plan.Warnings.First().Title, Does.StartWith("PRODUCTION database TargetDb"));
            Assert.That(plan.Warnings.Single(w => w.Title.Contains("backup")).Level, Is.EqualTo(ExecutionWarningLevel.Attention), "a missing backup needs attention on production");

            ExecutionSessionResult refused = Execute(plan, new ExecutionConfirmation { WarningsAcknowledged = true, TypedConfirmation = "Target" });
            Assert.That(refused.Started, Is.False);
            Assert.That(_executor.Batches, Is.Empty);

            ExecutionSessionResult accepted = Execute(plan, new ExecutionConfirmation { WarningsAcknowledged = true, TypedConfirmation = " targetdb " });
            Assert.That(accepted.OverallStatus, Is.EqualTo(ExecutionOverallStatus.Success));
            Assert.That(_history.Started.Single().IsProduction, Is.True);
        }

        [Test]
        public void A_viewer_can_neither_review_nor_execute_scripts()
        {
            _authorization.Role = AppRole.Viewer;
            OperationResult<ExecutionPlan> prepared = _service.PrepareAsync(new ExecutionRequest { Mode = ExecutionRunMode.RunAll, CommandTimeoutSeconds = 30 }, CancellationToken.None)
                .GetAwaiter().GetResult();
            Assert.That(prepared.Succeeded, Is.False);
            Assert.That(prepared.Message, Does.Contain("execute SQL scripts"));

            // A plan reviewed before the role was lowered is refused as well.
            _authorization.Role = AppRole.Developer;
            ExecutionPlan plan = Prepare();
            _authorization.Role = AppRole.Viewer;
            ExecutionSessionResult result = Execute(plan);
            Assert.That(result.Started, Is.False);
            Assert.That(_executor.Batches, Is.Empty);
            Assert.That(_history.Started, Is.Empty);
        }

        [Test]
        public void A_developer_cannot_execute_on_production()
        {
            _authorization.Role = AppRole.Developer;
            Connect(DatabaseEnvironment.Production, production: true);
            OperationResult<ExecutionPlan> prepared = _service.PrepareAsync(new ExecutionRequest { Mode = ExecutionRunMode.RunAll, CommandTimeoutSeconds = 30 }, CancellationToken.None)
                .GetAwaiter().GetResult();

            Assert.That(prepared.Succeeded, Is.False);
            Assert.That(prepared.Message, Does.Contain("DBA"));

            _authorization.Role = AppRole.Dba;
            Assert.That(Prepare().IsProduction, Is.True, "a DBA may review production executions");
        }

        [Test]
        public void The_policy_can_forbid_production_execution_for_everyone()
        {
            _authorization.CurrentPolicy.AllowProductionScriptExecution = false;
            Connect(DatabaseEnvironment.Production, production: true);
            OperationResult<ExecutionPlan> prepared = _service.PrepareAsync(new ExecutionRequest { Mode = ExecutionRunMode.RunAll, CommandTimeoutSeconds = 30 }, CancellationToken.None)
                .GetAwaiter().GetResult();

            Assert.That(prepared.Succeeded, Is.False);
            Assert.That(prepared.Message, Does.Contain("security policy"));

            Connect(DatabaseEnvironment.Test, production: false);
            Assert.That(Prepare().IsProduction, Is.False, "non-production databases are not affected");
        }

        [Test]
        public void The_policy_requires_a_backup_before_production_execution()
        {
            Connect(DatabaseEnvironment.Production, production: true);
            ExecutionPlan plan = Prepare();
            Assert.That(plan.BackupRequired, Is.True);
            Assert.That(plan.BackupAvailable, Is.False, "no backup service in this test");

            ExecutionSessionResult result = Execute(plan, new ExecutionConfirmation { WarningsAcknowledged = true, TypedConfirmation = "TargetDb" });
            Assert.That(result.Started, Is.False);
            Assert.That(result.Message, Does.Contain("requires a backup"));
            Assert.That(_executor.Batches, Is.Empty);

            Connect(DatabaseEnvironment.Test, production: false);
            Assert.That(Prepare().BackupRequired, Is.False);
        }

        [Test]
        public void Unacknowledged_warnings_changed_connections_and_reused_reviews_are_refused()
        {
            AddScript("20_Cleanup.sql", "TRUNCATE TABLE dbo.A;\r\n");
            ExecutionPlan plan = Prepare();

            Assert.That(Execute(plan, new ExecutionConfirmation { WarningsAcknowledged = false }).Message, Does.Contain("not been acknowledged"));

            Connect(DatabaseEnvironment.Test, false);
            _connection.Current.Settings.DatabaseName = "OtherDb";
            Assert.That(Execute(plan).Message, Does.Contain("connection changed"));

            Connect(DatabaseEnvironment.Test, false);
            Assert.That(Execute(plan).Started, Is.True);
            Assert.That(Execute(plan).Message, Does.Contain("already been executed"));
            Assert.That(_history.Started.Count, Is.EqualTo(1));
        }

        [Test]
        public void Without_an_application_database_the_run_is_not_recorded_but_allowed()
        {
            _appDatabase.IsConfigured = false;
            ExecutionPlan plan = Prepare();

            Assert.That(plan.HistoryAvailable, Is.False);
            Assert.That(plan.Warnings.Single(w => w.Title.Contains("not be saved")).Level, Is.EqualTo(ExecutionWarningLevel.Information));
            ExecutionSessionResult result = Execute(plan);
            Assert.That(result.OverallStatus, Is.EqualTo(ExecutionOverallStatus.Success));
            Assert.That(result.HistorySaved, Is.False);
            Assert.That(_history.Started, Is.Empty);
        }

        [Test]
        public void A_failing_history_lookup_needs_attention()
        {
            _history.FailFind = true;

            ExecutionPlan plan = Prepare();

            Assert.That(plan.HistoryAvailable, Is.False);
            Assert.That(plan.Warnings.Single(w => w.Title.Contains("unavailable")).Level, Is.EqualTo(ExecutionWarningLevel.Attention));
        }

        // ------------------------------------------------------------------ execute

        [Test]
        public void Runs_every_batch_in_order_on_one_connection_per_script()
        {
            var progress = new List<ExecutionProgress>();
            _executor.Behavior = (sql, connection, token) =>
            {
                if (sql.Contains("PRINT"))
                {
                    connection.Print("done");
                }

                return sql.Contains("INSERT") ? FakeSqlExecutor.Success(1) : FakeSqlExecutor.Success(null);
            };

            ExecutionSessionResult result = Execute(Prepare(), progress: progress);

            Assert.That(result.OverallStatus, Is.EqualTo(ExecutionOverallStatus.Success));
            Assert.That(_executor.Batches.Select(b => b.Trim()), Is.EqualTo(new[]
            {
                "CREATE TABLE dbo.A (Id int);", "INSERT INTO dbo.A VALUES (1);", "INSERT INTO dbo.A VALUES (1);",
                "CREATE PROCEDURE dbo.P AS SELECT 1;", "PRINT 'done';", "SELECT COUNT(*) FROM dbo.A;"
            }), "GO 2 runs the batch twice");
            Assert.That(_executor.Connections.Count, Is.EqualTo(3));
            Assert.That(_executor.Connections.All(c => c.Disposed), Is.True);
            Assert.That(result.Scripts[0].RowsAffected, Is.EqualTo(2));
            Assert.That(result.Scripts[0].BatchesExecuted, Is.EqualTo(2));
            Assert.That(result.Scripts[2].RowsAffected, Is.Null, "no rows affected reported");
            Assert.That(result.Log.Any(l => l.Level == ExecutionLogLevel.Output && l.Message == "done" && l.ScriptSequence == 2), Is.True);
            Assert.That(progress.Count(p => p.Kind == ExecutionProgressKind.ScriptCompleted), Is.EqualTo(3));
            Assert.That(progress.Last().Kind, Is.EqualTo(ExecutionProgressKind.SessionCompleted));
            Assert.That(_executor.Events.First(), Is.EqualTo("LOCK"));
            Assert.That(_executor.LocksReleased, Is.EqualTo(1));
        }

        [Test]
        public void The_last_result_is_kept_for_the_reports()
        {
            Assert.That(_service.LastResult, Is.Null);

            ExecutionSessionResult result = Execute(Prepare());

            Assert.That(_service.LastResult, Is.SameAs(result));
            Assert.That(result.ExecutedBy, Is.EqualTo(@"CONTOSO\tester"));
            Assert.That(result.MachineName, Is.Not.Empty);
            Assert.That(result.BackupStatus, Is.EqualTo("NotRequested"));
            Assert.That(result.RestoreStatus, Is.EqualTo("NotApplicable"));
            Assert.That(_history.Completed.Single().BackupStatus, Is.EqualTo(result.BackupStatus));
        }

        [Test]
        public void Results_and_log_are_saved_and_the_session_is_completed()
        {
            ExecutionSessionResult result = Execute(Prepare());

            Assert.That(result.HistorySaved, Is.True);
            ExecutionSessionRecord started = _history.Started.Single();
            Assert.That(started.ExecutionSessionId, Is.EqualTo(result.ExecutionSessionId));
            Assert.That(started.TotalScripts, Is.EqualTo(3));
            Assert.That(started.ExecutedBy, Is.EqualTo(@"CONTOSO\tester"));
            Assert.That(_history.Scripts.Select(s => s.Status), Is.All.EqualTo(ScriptExecutionStatus.Passed));
            Assert.That(_history.Scripts.First().FileSha256, Has.Length.EqualTo(64));
            Assert.That(_history.Log.Count, Is.EqualTo(result.Log.Count));
            ExecutionSessionRecord completed = _history.Completed.Single();
            Assert.That(completed.OverallStatus, Is.EqualTo(ExecutionOverallStatus.Success));
            Assert.That(completed.PassedScripts, Is.EqualTo(3));
            SessionState state = _session.GetSnapshot();
            Assert.That(state.LastExecutionStatus, Is.EqualTo(ExecutionOverallStatus.Success));
            Assert.That(state.LastExecutionSessionId, Is.EqualTo(result.ExecutionSessionId));
            Assert.That(_audit.Entries.Count(e => e.StartsWith("Execution/ExecuteScripts", StringComparison.Ordinal)), Is.EqualTo(2));
            Assert.That(_service.LastResult, Is.SameAs(result));
        }

        [Test]
        public void Stop_on_first_failure_skips_the_remaining_scripts()
        {
            _executor.Behavior = (sql, c, t) => sql.Contains("PRINT") ? FakeSqlExecutor.Error(208, "Invalid object name 'dbo.X'.", line: 1) : FakeSqlExecutor.Success();

            ExecutionSessionResult result = Execute(Prepare());

            Assert.That(result.OverallStatus, Is.EqualTo(ExecutionOverallStatus.PartialSuccess));
            Assert.That(result.Scripts.Select(s => s.Status), Is.EqualTo(new[] { ScriptExecutionStatus.Passed, ScriptExecutionStatus.Failed, ScriptExecutionStatus.Skipped }));
            ScriptRunResult failed = result.Scripts[1];
            Assert.That(failed.ErrorBatchNumber, Is.EqualTo(2));
            Assert.That(failed.ErrorLine, Is.EqualTo(3), "line 1 of batch 2, which starts at line 3");
            Assert.That(failed.ErrorSummary, Is.EqualTo("Msg 208. Line 3: Invalid object name 'dbo.X'."));
            Assert.That(failed.BatchesExecuted, Is.EqualTo(1));
            Assert.That(result.Scripts[2].SkipReason, Does.Contain("Stop on First Failure"));
            Assert.That(_executor.Batches.Any(b => b.Contains("COUNT")), Is.False);
            Assert.That(_history.Scripts.Single(s => s.Sequence == 2).ErrorNumber, Is.EqualTo(208));
        }

        [Test]
        public void Continue_on_failure_runs_the_remaining_scripts()
        {
            _executor.Behavior = (sql, c, t) => sql.Contains("CREATE TABLE") ? FakeSqlExecutor.Error(2714, "There is already an object named 'A'.") : FakeSqlExecutor.Success();

            ExecutionSessionResult result = Execute(Prepare(policy: ExecutionFailurePolicy.ContinueOnFailure));

            Assert.That(result.Scripts.Select(s => s.Status), Is.EqualTo(new[] { ScriptExecutionStatus.Failed, ScriptExecutionStatus.Passed, ScriptExecutionStatus.Passed }));
            Assert.That(result.OverallStatus, Is.EqualTo(ExecutionOverallStatus.PartialSuccess));
            Assert.That(_executor.Batches.Any(b => b.Contains("INSERT")), Is.False, "a failing batch stops its own script");
        }

        [TestCase(0, 0, false, ExecutionOverallStatus.NoScripts)]
        [TestCase(3, 0, false, ExecutionOverallStatus.Success)]
        [TestCase(0, 2, false, ExecutionOverallStatus.Failed)]
        [TestCase(1, 1, false, ExecutionOverallStatus.PartialSuccess)]
        [TestCase(3, 0, true, ExecutionOverallStatus.Cancelled)]
        public void Overall_status_rules(int passed, int failed, bool cancelled, ExecutionOverallStatus expected)
        {
            Assert.That(ScriptExecutionService.DetermineOverallStatus(passed, failed, cancelled), Is.EqualTo(expected));
        }

        [Test]
        public void Errors_inside_called_procedures_are_not_mapped_to_a_script_line()
        {
            _executor.Behavior = (sql, c, t) => sql.Contains("COUNT") ? FakeSqlExecutor.Error(547, "Conflict.", line: 12, procedure: "usp_Elsewhere") : FakeSqlExecutor.Success();

            ScriptRunResult failed = Execute(Prepare()).Scripts[2];

            Assert.That(failed.ErrorLine, Is.Null);
            Assert.That(failed.ErrorSummary, Is.EqualTo("Msg 547. In usp_Elsewhere, line 12: Conflict."));
        }

        [Test]
        public void Transaction_per_script_commits_on_success_and_rolls_back_on_failure()
        {
            _executor.Behavior = (sql, c, t) => sql.Contains("PRINT") ? FakeSqlExecutor.Error(50000, "boom") : FakeSqlExecutor.Success();

            ExecutionSessionResult result = Execute(Prepare(policy: ExecutionFailurePolicy.ContinueOnFailure, transaction: ExecutionTransactionMode.PerScript));

            Assert.That(result.Scripts[0].TransactionOutcome, Is.EqualTo(ScriptTransactionOutcome.Committed));
            Assert.That(result.Scripts[1].TransactionOutcome, Is.EqualTo(ScriptTransactionOutcome.RolledBack));
            Assert.That(result.Scripts[2].TransactionOutcome, Is.EqualTo(ScriptTransactionOutcome.Committed));
            Assert.That(_executor.Events.Count(e => e == "BEGIN"), Is.EqualTo(3));
            Assert.That(_executor.Events.Count(e => e == "COMMIT"), Is.EqualTo(2));
            Assert.That(_executor.Events.Count(e => e == "ROLLBACK"), Is.EqualTo(1));
            Assert.That(result.Log.Any(l => l.Message.Contains("none of its changes were kept")), Is.True);
        }

        [Test]
        public void A_transaction_left_open_by_a_script_is_rolled_back_and_fails_the_script()
        {
            _executor.Behavior = (sql, c, t) =>
            {
                if (sql.Contains("COUNT"))
                {
                    c.OpenTransactions++;
                }

                return FakeSqlExecutor.Success();
            };

            ExecutionSessionResult result = Execute(Prepare());

            Assert.That(result.Scripts[2].Status, Is.EqualTo(ScriptExecutionStatus.Failed));
            Assert.That(result.Scripts[2].ErrorSummary, Does.Contain("left 1 transaction(s) open"));
            Assert.That(result.Scripts[2].TransactionOutcome, Is.EqualTo(ScriptTransactionOutcome.RolledBack));
            Assert.That(_executor.Events, Does.Contain("ROLLBACK"));
        }

        [Test]
        public void Previously_executed_scripts_are_skipped_unless_the_user_runs_them_again()
        {
            ExecutionPlan first = Prepare();
            _history.Previous.Add(new PreviousScriptExecution { FileSha256 = first.Scripts[0].Sha256, ScriptName = "01_Tables.sql", StartedUtc = DateTime.UtcNow.AddDays(-1), ExecutedBy = @"CONTOSO\dba" });

            ExecutionPlan plan = Prepare();
            Assert.That(plan.PreviouslyExecutedCount, Is.EqualTo(1));
            Assert.That(plan.Warnings.Any(w => w.Title.StartsWith("1 script(s) already ran", StringComparison.Ordinal) && w.Level == ExecutionWarningLevel.Attention), Is.True);

            ExecutionSessionResult skipped = Execute(plan);
            Assert.That(skipped.Scripts[0].Status, Is.EqualTo(ScriptExecutionStatus.Skipped));
            Assert.That(skipped.Scripts[0].SkipReason, Does.Contain(@"CONTOSO\dba"));
            Assert.That(skipped.OverallStatus, Is.EqualTo(ExecutionOverallStatus.Success));

            _executor.Batches.Clear();
            ExecutionSessionResult again = Execute(Prepare(), new ExecutionConfirmation { WarningsAcknowledged = true, SkipPreviouslyExecuted = false });
            Assert.That(again.Scripts[0].Status, Is.EqualTo(ScriptExecutionStatus.Passed));
            Assert.That(_executor.Batches.Any(b => b.Contains("CREATE TABLE")), Is.True);
        }

        [Test]
        public void Nothing_runs_when_another_execution_holds_the_database_lock()
        {
            _executor.LockAvailable = false;

            ExecutionSessionResult result = Execute(Prepare());

            Assert.That(result.Started, Is.False);
            Assert.That(result.Message, Does.Contain("Another script execution"));
            Assert.That(_executor.Batches, Is.Empty);
            Assert.That(_history.Started, Is.Empty);
        }

        [Test]
        public void Nothing_runs_when_the_session_cannot_be_recorded()
        {
            _history.FailStart = true;

            ExecutionSessionResult result = Execute(Prepare());

            Assert.That(result.Started, Is.False);
            Assert.That(result.Message, Does.Contain("could not be recorded"));
            Assert.That(_executor.Batches, Is.Empty);
            Assert.That(_executor.LocksReleased, Is.EqualTo(1));
        }

        [Test]
        public void History_failures_during_the_run_do_not_stop_the_scripts()
        {
            ExecutionPlan plan = Prepare();
            _history.FailSaves = true;

            ExecutionSessionResult result = Execute(plan);

            Assert.That(result.OverallStatus, Is.EqualTo(ExecutionOverallStatus.Success));
            Assert.That(result.Passed, Is.EqualTo(3));
            Assert.That(result.HistorySaved, Is.False);
            Assert.That(result.HistoryError, Does.Contain("Saving the results"));
        }

        [Test]
        public void Cancelling_stops_the_running_batch_and_skips_the_rest()
        {
            var cts = new CancellationTokenSource();
            _executor.Behavior = (sql, c, token) =>
            {
                if (sql.Contains("PRINT"))
                {
                    cts.Cancel();
                    var error = new SqlServerMessage { Severity = 11, Message = "Execution was cancelled by the user." };
                    return new SqlBatchOutcome { Cancelled = true, Error = error, Errors = new[] { error } };
                }

                return FakeSqlExecutor.Success();
            };

            ExecutionSessionResult result = Execute(Prepare(transaction: ExecutionTransactionMode.PerScript), token: cts.Token);

            Assert.That(result.OverallStatus, Is.EqualTo(ExecutionOverallStatus.Cancelled));
            Assert.That(result.Scripts[1].Status, Is.EqualTo(ScriptExecutionStatus.Failed));
            Assert.That(result.Scripts[1].ErrorSummary, Is.EqualTo("Cancelled by the user in batch 2 (line 3)."));
            Assert.That(result.Scripts[1].TransactionOutcome, Is.EqualTo(ScriptTransactionOutcome.RolledBack));
            Assert.That(result.Scripts[2].SkipReason, Does.Contain("cancelled"));
            Assert.That(_history.Completed.Single().OverallStatus, Is.EqualTo(ExecutionOverallStatus.Cancelled));
            Assert.That(_service.IsRunning, Is.False);
        }

        [Test]
        public void Server_output_is_capped_per_script()
        {
            _executor.Behavior = (sql, c, t) =>
            {
                for (int i = 0; i < ScriptExecutionService.MaxOutputMessagesPerScript + 5; i++)
                {
                    c.Print("row " + i);
                }

                return FakeSqlExecutor.Success();
            };

            ExecutionSessionResult result = Execute(Prepare(ExecutionRunMode.RunSelected, selected: "10_Last.sql"));

            Assert.That(result.Log.Count(l => l.Level == ExecutionLogLevel.Output), Is.EqualTo(ScriptExecutionService.MaxOutputMessagesPerScript));
            Assert.That(result.Log.Any(l => l.Message == "5 further server message(s) were not logged."), Is.True);
        }

        [Test]
        public void Empty_scripts_are_skipped()
        {
            AddScript("50_Empty.sql", "-- nothing to do\r\n");

            ExecutionSessionResult result = Execute(Prepare());

            Assert.That(result.Scripts.Last().Status, Is.EqualTo(ScriptExecutionStatus.Skipped));
            Assert.That(result.Scripts.Last().SkipReason, Does.Contain("no executable statements"));
        }

        [Test]
        public void The_reviewed_content_runs_even_if_the_file_changes_afterwards()
        {
            ExecutionPlan plan = Prepare(ExecutionRunMode.RunSelected, selected: "10_Last.sql");
            File.WriteAllText(Path.Combine(_root, "10_Last.sql"), "DROP TABLE dbo.A;");

            Execute(plan);

            Assert.That(_executor.Batches.Single().Trim(), Is.EqualTo("SELECT COUNT(*) FROM dbo.A;"));
        }

        [Test]
        public void Connection_failures_fail_the_script_without_secrets_in_logs_or_audit()
        {
            Connect(DatabaseEnvironment.Test, false, SqlAuthenticationType.SqlServer, "S3cret!Pass");
            _executor.OpenFailure = new InvalidOperationException("Login failed for user 'app'.");

            ExecutionSessionResult result = Execute(Prepare(policy: ExecutionFailurePolicy.ContinueOnFailure));

            Assert.That(result.Scripts.All(s => s.Status == ScriptExecutionStatus.Failed), Is.True);
            Assert.That(result.Scripts[0].ErrorSummary, Does.Contain("Could not connect"));
            Assert.That(result.OverallStatus, Is.EqualTo(ExecutionOverallStatus.Failed));
            Assert.That(result.Log.All(l => !l.Message.Contains("S3cret")), Is.True);
            Assert.That(_audit.Entries.All(e => !e.Contains("S3cret")), Is.True);
        }

        // ------------------------------------------------------------------ backup before execution

        private ScriptExecutionService WithBackup(FakeBackupOperations operations, FakeUserPreferences preferences = null)
        {
            var backup = new BackupService(_connection, operations, new FakeBackupHistory(), _appDatabase, preferences ?? new FakeUserPreferences(), _session, _audit,
                new FakeCurrentUser(), _authorization, TestProduction.Detector, new SystemClock(), new NullLogger());
            return new ScriptExecutionService(_connection, _workspace, new LocalScriptStore(), new SqlScriptAnalyzer(), _executor, _history, _appDatabase,
                _session, _audit, new FakeCurrentUser(), _authorization, new SystemClock(), new NullLogger(), null, backup);
        }

        [Test]
        public void The_review_offers_a_backup_and_recommends_it_for_production()
        {
            ExecutionPlan withoutService = Prepare();
            Assert.That(withoutService.BackupAvailable, Is.False);

            var preferences = new FakeUserPreferences();
            _service = WithBackup(new FakeBackupOperations(), preferences);
            ExecutionPlan plan = Prepare();
            Assert.That(plan.BackupAvailable, Is.True);
            Assert.That(plan.BackupFolder, Is.EqualTo(@"D:\Backups"));
            Assert.That(plan.BackupFileName, Does.Match(@"^TargetDb_\d{8}_\d{6}_PreExecution\.bak$"));
            Assert.That(plan.BackupRecommended, Is.False);
            Assert.That(plan.Warnings.Single(w => w.Title == "No backup was taken in this session").Detail, Does.Contain("Back up the database before executing"));

            preferences.Current.BackupBeforeExecution = true;
            Assert.That(Prepare().BackupRecommended, Is.True);
            preferences.Current.BackupBeforeExecution = false;
            Connect(DatabaseEnvironment.Production, production: true);
            Assert.That(Prepare().BackupRecommended, Is.True, "always recommended for production");

            _connection.Current.ServerInfo.CanBackupDatabase = false;
            ExecutionPlan denied = Prepare();
            Assert.That(denied.BackupAvailable, Is.False);
            Assert.That(denied.BackupUnavailableReason, Does.Contain("BACKUP DATABASE permission"));
            Assert.That(Execute(denied, new ExecutionConfirmation { WarningsAcknowledged = true, TypedConfirmation = "TargetDb", CreateBackup = true }).Message,
                Does.Contain("not possible"));
        }

        [Test]
        public void The_backup_runs_before_the_first_script_and_is_recorded_with_the_session()
        {
            var operations = new FakeBackupOperations();
            _service = WithBackup(operations);
            _executor.Behavior = (sql, c, t) =>
            {
                operations.Events.Add("SCRIPT");
                return FakeSqlExecutor.Success();
            };

            ExecutionSessionResult result = Execute(Prepare(), new ExecutionConfirmation { WarningsAcknowledged = true, CreateBackup = true });

            Assert.That(result.OverallStatus, Is.EqualTo(ExecutionOverallStatus.Success));
            Assert.That(operations.Events.First(), Does.StartWith(@"BACKUP D:\Backups\TargetDb_"));
            Assert.That(operations.Events[1], Does.StartWith("VERIFY"));
            Assert.That(operations.Events.Skip(2), Is.All.EqualTo("SCRIPT"));
            Assert.That(operations.Commands.Single().CopyOnly, Is.True);
            Assert.That(result.Backup.Succeeded, Is.True);
            ExecutionSessionRecord completed = _history.Completed.Single();
            Assert.That(completed.BackupStatus, Is.EqualTo("Succeeded"));
            Assert.That(completed.BackupFile, Is.EqualTo(result.Backup.FilePath));
            Assert.That(result.Log.Any(l => l.Message.StartsWith("Backup before execution completed", StringComparison.Ordinal)), Is.True);
            Assert.That(_session.GetSnapshot().BackupOutcome, Is.EqualTo(OperationOutcome.Succeeded));
        }

        [Test]
        public void No_script_runs_when_the_backup_fails_or_cannot_be_verified()
        {
            var operations = new FakeBackupOperations { BackupBehavior = c => FakeBackupOperations.Error(3201, "Cannot open backup device. Operating system error 5(Access is denied.).") };
            _service = WithBackup(operations);

            ExecutionSessionResult failed = Execute(Prepare(), new ExecutionConfirmation { WarningsAcknowledged = true, CreateBackup = true });

            Assert.That(failed.OverallStatus, Is.EqualTo(ExecutionOverallStatus.Failed));
            Assert.That(failed.Scripts.All(s => s.Status == ScriptExecutionStatus.Skipped && s.SkipReason.Contains("backup before execution")), Is.True);
            Assert.That(_executor.Batches, Is.Empty);
            Assert.That(_history.Completed.Single().BackupStatus, Is.EqualTo("Failed"));
            Assert.That(failed.Log.Any(l => l.Level == ExecutionLogLevel.Error && l.Message.Contains("write permission") && l.Message.EndsWith("No script was executed.", StringComparison.Ordinal)), Is.True);

            operations.BackupBehavior = null;
            operations.VerifyBehavior = () => FakeBackupOperations.Error(3241, "The media family is incorrectly formed.");
            ExecutionSessionResult unverified = Execute(Prepare(), new ExecutionConfirmation { WarningsAcknowledged = true, CreateBackup = true });
            Assert.That(unverified.OverallStatus, Is.EqualTo(ExecutionOverallStatus.Failed));
            Assert.That(_executor.Batches, Is.Empty);
        }

        private sealed class ListProgress : IProgress<ExecutionProgress>
        {
            private readonly List<ExecutionProgress> _list;

            public ListProgress(List<ExecutionProgress> list)
            {
                _list = list;
            }

            public void Report(ExecutionProgress value)
            {
                _list.Add(value);
            }
        }
    }
}
