using System;
using System.Linq;
using System.Threading;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.BackupRestore;
using DatabaseBackupRestoreTool.Data.SqlServer;
using DatabaseBackupRestoreTool.Tests.Fakes;
using Microsoft.Data.SqlClient;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class QueryEditorServiceTests
    {
        private const string Secret = "Hunter2-Very-Secret";

        private FakeAuthorization _authorization;
        private FakeBackupOperations _backupOperations;
        private FakeQuerySessionFactory _sessions;
        private FakeCatalogReader _catalog;
        private FakeLocalQueryHistory _localHistory;
        private FakeUserPreferences _preferences;
        private FakeDataOperationRepository _history;
        private FakeAppDatabase _appDatabase;
        private FakeAudit _audit;
        private FakeBackupService _backup;
        private ActiveConnectionContext _connection;
        private QueryEditorService _service;

        [SetUp]
        public void SetUp()
        {
            _authorization = new FakeAuthorization();
            _backupOperations = new FakeBackupOperations();
            _backupOperations.OtherDatabases.Add(new BackupDatabaseItem { Name = "SalesProd", State = "ONLINE", RecoveryModel = "FULL" });
            _backupOperations.OtherDatabases.Add(new BackupDatabaseItem { Name = "OtherDb", State = "ONLINE", RecoveryModel = "SIMPLE" });
            _backupOperations.OtherDatabases.Add(new BackupDatabaseItem { Name = "DatabaseBackupRestoreTool", State = "ONLINE", RecoveryModel = "FULL" });
            _sessions = new FakeQuerySessionFactory();
            _catalog = new FakeCatalogReader();
            _localHistory = new FakeLocalQueryHistory();
            _preferences = new FakeUserPreferences();
            _history = new FakeDataOperationRepository();
            _appDatabase = new FakeAppDatabase { DatabaseName = "DatabaseBackupRestoreTool" };
            _audit = new FakeAudit();
            _backup = new FakeBackupService();
            _connection = new ActiveConnectionContext(new TargetConnectionStringFactory(), new FakeSecretProtector());
            Connect("SQL01", "SourceDb");
            _service = new QueryEditorService(_connection, new SqlQueryAnalyzer(new SqlScriptAnalyzer()), _sessions, _catalog, _backupOperations, _localHistory, _preferences,
                _history, _appDatabase, TestProduction.Detector, _authorization, _audit, new FakeCurrentUser(), new SystemClock(), new NullLogger(),
                new AppRuntimeInfo(Guid.NewGuid(), DateTime.UtcNow, "1.0.0"), _backup);
        }

        private void Connect(string server, string database)
        {
            _connection.Set(new ActiveConnection
            {
                Settings = new ConnectionSettings { ServerName = server, DatabaseName = database, AuthenticationType = SqlAuthenticationType.Windows, Environment = DatabaseEnvironment.Test },
                ServerInfo = new ServerConnectionInfo { ServerName = server, DatabaseName = database, ProductVersion = "16.0.4135.4", CanBackupDatabase = true },
                Production = new ProductionAssessment()
            });
        }

        private static QueryExecutionRequest Request(string text, QueryExecutionScope scope = QueryExecutionScope.Default, int selectionStart = 0, int selectionLength = 0,
            int caret = 0, bool readOnly = false)
        {
            return new QueryExecutionRequest
            {
                Text = text,
                Scope = scope,
                SelectionStart = selectionStart,
                SelectionLength = selectionLength,
                CaretPosition = caret,
                ReadOnly = readOnly,
                TimeoutSeconds = 30,
                MaxRows = 1000,
                FileName = @"C:\Users\me\Queries\fix.sql"
            };
        }

        private QueryExecutionPlan Plan(QueryTab tab, QueryExecutionRequest request)
        {
            return _service.PlanAsync(tab, request, CancellationToken.None).GetAwaiter().GetResult();
        }

        private QueryExecutionResult Execute(QueryExecutionPlan plan, bool confirmed = true)
        {
            return _service.ExecuteAsync(plan, confirmed, null, CancellationToken.None).GetAwaiter().GetResult();
        }

        private QueryExecutionResult Run(QueryTab tab, string text, bool readOnly = false)
        {
            QueryExecutionPlan plan = Plan(tab, Request(text, readOnly: readOnly));
            Assert.That(plan.CanExecute, Is.True, string.Join(" | ", plan.BlockingErrors));
            return Execute(plan);
        }

        private FakeQuerySession Session => _sessions.Sessions.Last();

        // ------------------------------------------------------------------ target and tabs

        [Test]
        public void Target_marks_production_and_read_only_databases()
        {
            QueryEditorTarget target = _service.LoadTargetAsync(CancellationToken.None).GetAwaiter().GetResult().Value;

            Assert.That(target.ServerName, Is.EqualTo("SQL01"));
            Assert.That(target.ConnectedDatabase, Is.EqualTo("SourceDb"));
            Assert.That(target.Databases.Single(d => d.Name == "SalesProd").IsProduction, Is.True);
            Assert.That(target.Databases.Single(d => d.Name == "master").ForcedReadOnlyReason, Does.Contain("system database"));
            Assert.That(target.Databases.Single(d => d.Name == "DatabaseBackupRestoreTool").ForcedReadOnlyReason, Does.Contain("application database"));
            Assert.That(target.Databases.Single(d => d.Name == "OtherDb").ForcedReadOnlyReason, Is.Null);
        }

        [Test]
        public void New_tabs_use_the_connected_database_and_open_no_connection()
        {
            QueryTab first = _service.CreateTab();
            QueryTab second = _service.CreateTab();

            Assert.That(first.ServerName, Is.EqualTo("SQL01"));
            Assert.That(first.DatabaseName, Is.EqualTo("SourceDb"));
            Assert.That(second.Number, Is.EqualTo(first.Number + 1));
            Assert.That(_service.Tabs.Count, Is.EqualTo(2));
            Assert.That(_sessions.ConnectionStrings, Is.Empty);
        }

        [Test]
        public void Without_a_connection_nothing_can_run()
        {
            _connection.Clear();
            QueryTab tab = _service.CreateTab();

            QueryExecutionPlan plan = Plan(tab, Request("SELECT 1"));

            Assert.That(plan.CanExecute, Is.False);
            Assert.That(plan.BlockingErrors.Single(), Does.Contain("No database connection"));
        }

        [Test]
        public void Queries_run_in_the_tab_database_on_the_active_server()
        {
            QueryTab tab = _service.CreateTab();
            Assert.That(_service.ChangeDatabaseAsync(tab, "OtherDb", CancellationToken.None).GetAwaiter().GetResult().Succeeded, Is.True);

            QueryExecutionResult result = Run(tab, "SELECT 1");

            Assert.That(result.Status, Is.EqualTo(QueryExecutionStatus.Succeeded));
            var builder = new SqlConnectionStringBuilder(_sessions.ConnectionStrings.Single());
            Assert.That(builder.DataSource, Is.EqualTo("SQL01"));
            Assert.That(builder.InitialCatalog, Is.EqualTo("OtherDb"));
            Assert.That(Session.Calls, Does.Contain("Execute(30,1000)"));
        }

        [Test]
        public void The_session_is_kept_between_executions()
        {
            QueryTab tab = _service.CreateTab();
            Run(tab, "SELECT 1");
            Run(tab, "SELECT 2");

            Assert.That(_sessions.Sessions.Count, Is.EqualTo(1));
            Assert.That(Session.Executed.Count, Is.EqualTo(2));
            Assert.That(tab.ServerProcessId, Is.EqualTo(51));
        }

        // ------------------------------------------------------------------ what runs

        [Test]
        public void Only_the_selection_runs_when_text_is_selected()
        {
            QueryTab tab = _service.CreateTab();
            const string text = "SELECT 1;\nDELETE FROM dbo.T WHERE Id = 1;\nSELECT 3;";

            QueryExecutionPlan plan = Plan(tab, Request(text, selectionStart: 0, selectionLength: 9));
            QueryExecutionResult result = Execute(plan);

            Assert.That(plan.ExecutedText, Is.EqualTo("SELECT 1;"));
            Assert.That(plan.RequiresConfirmation, Is.False);
            Assert.That(result.Status, Is.EqualTo(QueryExecutionStatus.Succeeded));
            Assert.That(Session.Executed, Is.EqualTo(new[] { "SELECT 1;" }));
        }

        [Test]
        public void Execute_selected_needs_a_selection()
        {
            QueryExecutionPlan plan = Plan(_service.CreateTab(), Request("SELECT 1", QueryExecutionScope.Selection));

            Assert.That(plan.CanExecute, Is.False);
            Assert.That(plan.BlockingErrors.Single(), Does.Contain("Nothing is selected"));
        }

        [Test]
        public void A_selection_with_several_changing_statements_must_be_confirmed()
        {
            const string text = "UPDATE dbo.T SET a = 1 WHERE id = 1;\nDELETE FROM dbo.U WHERE id = 2;";
            QueryExecutionPlan plan = Plan(_service.CreateTab(), Request(text, QueryExecutionScope.Selection, 0, text.Length));

            QueryWarning warning = plan.Confirmations.Single();
            Assert.That(warning.Kind, Is.EqualTo(QueryWarningKind.MultipleStatements));
            Assert.That(warning.Message, Does.Contain("2 statements").And.Contain("UPDATE, DELETE"));
        }

        [Test]
        public void Current_batch_runs_only_the_batch_at_the_caret()
        {
            QueryTab tab = _service.CreateTab();
            const string text = "SELECT 1\nGO\nSELECT 2\nGO\nSELECT 3";
            int caret = text.IndexOf("SELECT 2", StringComparison.Ordinal) + 3;

            QueryExecutionPlan plan = Plan(tab, Request(text, QueryExecutionScope.CurrentBatch, caret: caret));
            Execute(plan);

            Assert.That(plan.FirstLine, Is.EqualTo(3));
            Assert.That(Session.Executed.Single().Trim(), Is.EqualTo("SELECT 2"));
        }

        [Test]
        public void Execute_all_runs_every_batch_and_go_counts()
        {
            QueryTab tab = _service.CreateTab();
            QueryExecutionPlan plan = Plan(tab, Request("SELECT 1\nGO 2\nSELECT 2", QueryExecutionScope.All, 0, 5));
            QueryExecutionResult result = Execute(plan);

            Assert.That(result.BatchCount, Is.EqualTo(2));
            Assert.That(result.BatchesRun, Is.EqualTo(2));
            Assert.That(Session.Executed.Count, Is.EqualTo(3));
            Assert.That(result.ResultSets.Select(r => r.Number), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(result.RowsReturned, Is.EqualTo(3));
        }

        [Test]
        public void A_failed_batch_stops_the_run_and_errors_get_editor_lines()
        {
            _sessions.Outcome = sql => sql.Contains("bad")
                ? new QueryBatchOutcome
                {
                    Succeeded = false,
                    FirstError = new QueryMessage { Kind = QueryMessageKind.Error, Number = 208, Severity = 16, ServerLine = 2, Text = "Invalid object name 'bad'." },
                    Messages = { new QueryMessage { Kind = QueryMessageKind.Error, Number = 208, Severity = 16, ServerLine = 2, Text = "Invalid object name 'bad'." } }
                }
                : FakeQuerySessionFactory.DefaultOutcome(sql);
            QueryTab tab = _service.CreateTab();

            QueryExecutionResult result = Run(tab, "SELECT 1\nGO\nSELECT 1\nSELECT * FROM bad\nGO\nSELECT 3");

            Assert.That(result.Status, Is.EqualTo(QueryExecutionStatus.Failed));
            Assert.That(result.BatchesRun, Is.EqualTo(2));
            Assert.That(Session.Executed.Count, Is.EqualTo(2));
            QueryMessage error = result.Messages.First(m => m.Kind == QueryMessageKind.Error);
            Assert.That(error.Line, Is.EqualTo(4));
            Assert.That(error.BatchNumber, Is.EqualTo(2));
            Assert.That(result.Messages.Any(m => m.Kind == QueryMessageKind.Tool && m.Text.Contains("later batches were not run")), Is.True);
            Assert.That(_history.Completed.Single().ErrorNumber, Is.EqualTo(208));
        }

        [Test]
        public void A_timeout_is_reported_as_a_timeout()
        {
            _sessions.Outcome = sql => new QueryBatchOutcome
            {
                Succeeded = false,
                TimedOut = true,
                FirstError = new QueryMessage { Kind = QueryMessageKind.Error, Number = -2, Text = "Execution Timeout Expired." },
                Messages = { new QueryMessage { Kind = QueryMessageKind.Error, Number = -2, Text = "Execution Timeout Expired." } }
            };

            QueryExecutionResult result = Run(_service.CreateTab(), "WAITFOR DELAY '00:01:00'");

            Assert.That(result.Status, Is.EqualTo(QueryExecutionStatus.Failed));
            Assert.That(result.TimedOut, Is.True);
            Assert.That(result.Message, Does.StartWith("Query timed out after 30 s"));
        }

        [Test]
        public void Sqlcmd_commands_are_refused()
        {
            QueryExecutionPlan plan = Plan(_service.CreateTab(), Request(":connect OTHER\nSELECT 1"));

            Assert.That(plan.CanExecute, Is.False);
            Assert.That(Execute(plan).Status, Is.EqualTo(QueryExecutionStatus.Refused));
            Assert.That(_sessions.Sessions, Is.Empty);
        }

        // ------------------------------------------------------------------ confirmations

        [Test]
        public void Update_without_where_runs_only_after_confirmation()
        {
            QueryTab tab = _service.CreateTab();
            QueryExecutionPlan plan = Plan(tab, Request("UPDATE dbo.T SET a = 1"));

            Assert.That(plan.CanExecute, Is.True);
            Assert.That(plan.Confirmations.Single().Kind, Is.EqualTo(QueryWarningKind.NoWhereClause));

            QueryExecutionResult refused = Execute(plan, false);
            Assert.That(refused.Status, Is.EqualTo(QueryExecutionStatus.Refused));
            Assert.That(_sessions.Sessions, Is.Empty);

            QueryExecutionResult result = Execute(plan, true);
            Assert.That(result.Status, Is.EqualTo(QueryExecutionStatus.Succeeded));
            Assert.That(result.RowsAffected, Is.EqualTo(3));
        }

        [TestCase("DROP TABLE dbo.T")]
        [TestCase("TRUNCATE TABLE dbo.T")]
        public void Destructive_statements_must_be_confirmed(string sql)
        {
            QueryExecutionPlan plan = Plan(_service.CreateTab(), Request(sql));

            Assert.That(plan.Confirmations.Any(c => c.Kind == QueryWarningKind.Destructive), Is.True);
            Assert.That(Execute(plan, false).Status, Is.EqualTo(QueryExecutionStatus.Refused));
        }

        [Test]
        public void Only_the_latest_plan_of_a_tab_can_run()
        {
            QueryTab tab = _service.CreateTab();
            QueryExecutionPlan first = Plan(tab, Request("SELECT 1"));
            Plan(tab, Request("SELECT 2"));

            QueryExecutionResult result = Execute(first);

            Assert.That(result.Status, Is.EqualTo(QueryExecutionStatus.Refused));
            Assert.That(result.Message, Does.Contain("checked again"));
        }

        // ------------------------------------------------------------------ read-only

        [Test]
        public void Read_only_mode_refuses_changes()
        {
            QueryExecutionPlan plan = Plan(_service.CreateTab(), Request("UPDATE dbo.T SET a = 1 WHERE id = 1", readOnly: true));

            Assert.That(plan.CanExecute, Is.False);
            Assert.That(plan.BlockingErrors.Single(), Does.Contain("read-only mode"));
        }

        [Test]
        public void Read_only_queries_run_in_a_transaction_that_is_rolled_back()
        {
            QueryTab tab = _service.CreateTab();

            QueryExecutionResult result = Run(tab, "SELECT 1", readOnly: true);

            Assert.That(result.Status, Is.EqualTo(QueryExecutionStatus.Succeeded));
            Assert.That(Session.Calls, Is.EqualTo(new[] { "Begin", "Execute(30,1000)", "Rollback" }));
            Assert.That(tab.TransactionCount, Is.EqualTo(0));
            Assert.That(result.Messages.Last(m => m.Kind == QueryMessageKind.Tool).Text, Does.Contain("rolled back"));
            Assert.That(_history.Started.Single().TransactionMode, Is.EqualTo("ReadOnly"));
        }

        [TestCase("master")]
        [TestCase("DatabaseBackupRestoreTool")]
        public void System_and_application_databases_are_always_read_only(string database)
        {
            QueryTab tab = _service.CreateTab();
            _service.ChangeDatabaseAsync(tab, database, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(tab.ForcedReadOnlyReason, Is.Not.Null);
            QueryExecutionPlan plan = Plan(tab, Request("DELETE FROM dbo.T WHERE id = 1"));
            Assert.That(plan.ReadOnly, Is.True);
            Assert.That(plan.CanExecute, Is.False);
            Assert.That(Plan(tab, Request("SELECT name FROM sys.databases")).CanExecute, Is.True);
        }

        [Test]
        public void Use_of_a_read_only_database_is_refused()
        {
            QueryExecutionPlan plan = Plan(_service.CreateTab(), Request("USE master;\nSELECT 1"));

            Assert.That(plan.CanExecute, Is.False);
            Assert.That(plan.BlockingErrors.Any(e => e.Contains("USE master")), Is.True);
        }

        [Test]
        public void A_confirmed_use_moves_the_tab_to_that_database()
        {
            QueryTab tab = _service.CreateTab();
            QueryExecutionPlan plan = Plan(tab, Request("USE OtherDb\nGO\nSELECT 1"));
            Assert.That(plan.Confirmations.Any(c => c.Kind == QueryWarningKind.DatabaseChange), Is.True);

            QueryExecutionResult result = Execute(plan);

            Assert.That(result.Status, Is.EqualTo(QueryExecutionStatus.Succeeded));
            Assert.That(tab.DatabaseName, Is.EqualTo("OtherDb"));
            Assert.That(result.DatabaseName, Is.EqualTo("OtherDb"));
        }

        [Test]
        public void A_database_switch_that_was_not_checked_stops_the_run()
        {
            // USE inside dynamic SQL is invisible to the parser.
            _sessions.Outcome = sql =>
            {
                if (sql.Contains("sp_executesql"))
                {
                    Session.Database = "master";
                }

                return FakeQuerySessionFactory.DefaultOutcome(sql);
            };
            QueryTab tab = _service.CreateTab();

            QueryExecutionResult result = Run(tab, "EXEC sp_executesql N'x'\nGO\nSELECT 1");

            Assert.That(result.Status, Is.EqualTo(QueryExecutionStatus.Failed));
            Assert.That(Session.Executed.Count, Is.EqualTo(1));
            Assert.That(result.Messages.Any(m => m.Text.Contains("was not checked")), Is.True);
        }

        // ------------------------------------------------------------------ permissions and production

        [Test]
        public void Viewers_cannot_run_queries()
        {
            _authorization.Role = AppRole.Viewer;

            QueryExecutionPlan plan = Plan(_service.CreateTab(), Request("SELECT 1"));

            Assert.That(plan.CanExecute, Is.False);
            Assert.That(plan.BlockingErrors[0], Does.Contain("run custom SQL queries"));
        }

        [Test]
        public void Developers_cannot_query_production_databases()
        {
            _authorization.Role = AppRole.Developer;
            QueryTab tab = _service.CreateTab();
            _service.ChangeDatabaseAsync(tab, "SalesProd", CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(tab.IsProduction, Is.True);
            Assert.That(Plan(tab, Request("SELECT 1")).BlockingErrors[0], Does.Contain("DBA role"));
        }

        [Test]
        public void Production_changes_follow_the_script_execution_policy()
        {
            _authorization.CurrentPolicy.AllowProductionScriptExecution = false;
            QueryTab tab = _service.CreateTab();
            _service.ChangeDatabaseAsync(tab, "SalesProd", CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(Plan(tab, Request("SELECT 1")).CanExecute, Is.True);
            Assert.That(Plan(tab, Request("UPDATE dbo.T SET a = 1 WHERE id = 1")).BlockingErrors[0], Does.Contain("does not allow"));
        }

        [Test]
        public void Production_changes_need_the_typed_name_and_a_verified_backup_first()
        {
            _authorization.CurrentPolicy.AllowProductionScriptExecution = true;
            _authorization.CurrentPolicy.RequireBackupBeforeProductionExecution = true;
            QueryTab tab = _service.CreateTab();
            _service.ChangeDatabaseAsync(tab, "SalesProd", CancellationToken.None).GetAwaiter().GetResult();

            QueryExecutionPlan plan = Plan(tab, Request("UPDATE dbo.T SET a = 1 WHERE id = 1"));

            Assert.That(plan.CanExecute, Is.True, string.Join(" | ", plan.BlockingErrors));
            Assert.That(plan.ConfirmationText, Is.EqualTo("SalesProd"));
            Assert.That(plan.BackupRequired, Is.True);
            Assert.That(plan.BackupFolder, Is.EqualTo(@"D:\Backup"));

            QueryExecutionResult result = Execute(plan);

            Assert.That(result.Status, Is.EqualTo(QueryExecutionStatus.Succeeded));
            Assert.That(_backup.BackedUp, Is.EqualTo(new[] { "SalesProd" }));
            Assert.That(result.Backup, Is.Not.Null);
            Assert.That(_history.Started.Single().IsProduction, Is.True);
        }

        [Test]
        public void A_failed_backup_means_nothing_runs()
        {
            _authorization.CurrentPolicy.AllowProductionScriptExecution = true;
            _authorization.CurrentPolicy.RequireBackupBeforeProductionExecution = true;
            _backup.Status = BackupStatus.Failed;
            QueryTab tab = _service.CreateTab();
            _service.ChangeDatabaseAsync(tab, "SalesProd", CancellationToken.None).GetAwaiter().GetResult();

            QueryExecutionResult result = Execute(Plan(tab, Request("UPDATE dbo.T SET a = 1 WHERE id = 1")));

            Assert.That(result.Status, Is.EqualTo(QueryExecutionStatus.Refused));
            Assert.That(_sessions.Sessions, Is.Empty);
        }

        [Test]
        public void Read_only_queries_on_production_need_no_backup()
        {
            _authorization.CurrentPolicy.RequireBackupBeforeProductionExecution = true;
            QueryTab tab = _service.CreateTab();
            _service.ChangeDatabaseAsync(tab, "SalesProd", CancellationToken.None).GetAwaiter().GetResult();

            QueryExecutionPlan plan = Plan(tab, Request("SELECT * FROM dbo.T"));

            Assert.That(plan.RequiresConfirmation, Is.False);
            Assert.That(plan.BackupRequired, Is.False);
        }

        // ------------------------------------------------------------------ transactions and connection changes

        [Test]
        public void Transactions_stay_open_until_commit()
        {
            QueryTab tab = _service.CreateTab();

            QueryExecutionResult result = Run(tab, "BEGIN TRAN;\nUPDATE dbo.T SET a = 1 WHERE id = 1;");

            Assert.That(tab.TransactionCount, Is.EqualTo(1));
            Assert.That(result.Messages.Last().Text, Does.Contain("transaction is open"));
            Assert.That(_service.ChangeDatabaseAsync(tab, "OtherDb", CancellationToken.None).GetAwaiter().GetResult().Succeeded, Is.False);
            Assert.That(Plan(tab, Request("SELECT 1", readOnly: true)).CanExecute, Is.False);

            OperationResult commit = _service.CommitAsync(tab).GetAwaiter().GetResult();

            Assert.That(commit.Succeeded, Is.True);
            Assert.That(tab.TransactionCount, Is.EqualTo(0));
            Assert.That(_audit.Entries.Any(e => e.StartsWith("Query/CommitTransaction/Success", StringComparison.Ordinal)), Is.True);
        }

        [Test]
        public void A_tab_with_an_open_transaction_waits_for_rollback_when_the_connection_changes()
        {
            QueryTab tab = _service.CreateTab();
            Run(tab, "BEGIN TRAN;\nDELETE FROM dbo.T WHERE id = 1;");
            FakeQuerySession old = Session;

            Connect("SQL02", "NewDb");

            Assert.That(tab.ConnectionChangePending, Is.True);
            Assert.That(tab.ServerName, Is.EqualTo("SQL01"));
            Assert.That(Plan(tab, Request("SELECT 1")).BlockingErrors.Single(), Does.Contain("Commit or roll back"));

            Assert.That(_service.RollbackAsync(tab).GetAwaiter().GetResult().Succeeded, Is.True);

            Assert.That(old.Disposed, Is.True);
            Assert.That(tab.ConnectionChangePending, Is.False);
            Assert.That(tab.ServerName, Is.EqualTo("SQL02"));
            Assert.That(tab.DatabaseName, Is.EqualTo("NewDb"));
        }

        [Test]
        public void Tabs_follow_a_connection_change()
        {
            QueryTab tab = _service.CreateTab();
            Run(tab, "SELECT 1");
            FakeQuerySession old = Session;

            Connect("SQL02", "NewDb");
            Run(tab, "SELECT 1");

            Assert.That(old.Disposed, Is.True);
            Assert.That(tab.DatabaseName, Is.EqualTo("NewDb"));
            Assert.That(new SqlConnectionStringBuilder(_sessions.ConnectionStrings.Last()).DataSource, Is.EqualTo("SQL02"));
        }

        [Test]
        public void Closing_a_tab_rolls_back_its_transaction()
        {
            QueryTab tab = _service.CreateTab();
            Run(tab, "BEGIN TRAN;\nDELETE FROM dbo.T WHERE id = 1;");
            FakeQuerySession session = Session;

            _service.CloseTabAsync(tab).GetAwaiter().GetResult();

            Assert.That(session.Calls.Last(), Is.EqualTo("Rollback"));
            Assert.That(session.Disposed, Is.True);
            Assert.That(_service.Tabs, Is.Empty);
        }

        [Test]
        public void A_lost_connection_is_reported_and_replaced()
        {
            QueryTab tab = _service.CreateTab();
            Run(tab, "BEGIN TRAN;\nDELETE FROM dbo.T WHERE id = 1;");
            Session.IsOpen = false;

            QueryExecutionResult result = Run(tab, "SELECT 1");

            Assert.That(result.Messages.First().Text, Does.Contain("rolled back the open transaction"));
            Assert.That(_sessions.Sessions.Count, Is.EqualTo(2));
            Assert.That(tab.TransactionCount, Is.EqualTo(0));
        }

        // ------------------------------------------------------------------ history, audit and secrets

        [Test]
        public void History_audit_and_log_get_metadata_only()
        {
            QueryTab tab = _service.CreateTab();
            string text = "ALTER LOGIN app WITH PASSWORD = '" + Secret + "';\nUPDATE dbo.Customer SET Name = 'Ann Secret' WHERE Id = 7;";

            Execute(Plan(tab, Request(text)));

            DataOperationRecord record = _history.Completed.Single();
            Assert.That(record.OperationType, Is.EqualTo("Query"));
            Assert.That(record.FileSha256, Is.EqualTo(QueryEditorService.Sha256(text)));
            Assert.That(record.SourceName, Is.EqualTo("fix.sql"));
            Assert.That(record.ObjectName, Does.Contain("dbo.Customer"));
            Assert.That(record.RowsAffected, Is.EqualTo(3));
            Assert.That(record.Details, Does.Contain("Statements=ALTER LOGIN, UPDATE"));
            string everything = record.Details + record.StatusMessage + record.ErrorMessage + string.Join("\n", _audit.Entries);
            Assert.That(everything, Does.Not.Contain(Secret));
            Assert.That(everything, Does.Not.Contain("Ann Secret"));

            LocalQueryHistoryEntry local = _localHistory.Entries.Single();
            Assert.That(local.Text, Does.Not.Contain(Secret));
            Assert.That(local.Text, Does.Contain("UPDATE dbo.Customer"));
            Assert.That(local.ServerName, Is.EqualTo("SQL01"));
        }

        [Test]
        public void Errors_saved_in_the_history_are_redacted()
        {
            _sessions.Outcome = sql => new QueryBatchOutcome
            {
                Succeeded = false,
                FirstError = new QueryMessage { Kind = QueryMessageKind.Error, Number = 2627, Text = "Violation of PRIMARY KEY constraint. The duplicate key value is (Secret-Key-991)." }
            };

            Run(_service.CreateTab(), "SELECT 1");

            Assert.That(_history.Completed.Single().ErrorMessage, Does.Not.Contain("Secret-Key-991"));
        }

        [Test]
        public void Runs_without_an_application_database()
        {
            _appDatabase.IsConfigured = false;

            QueryExecutionResult result = Run(_service.CreateTab(), "SELECT 1");

            Assert.That(result.Status, Is.EqualTo(QueryExecutionStatus.Succeeded));
            Assert.That(result.HistoryError, Does.Contain("not configured"));
            Assert.That(_localHistory.Entries.Count, Is.EqualTo(1));
        }

        [Test]
        public void History_lists_query_operations()
        {
            Run(_service.CreateTab(), "SELECT 1");

            var history = _service.GetHistoryAsync(CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(history.Value.Count, Is.EqualTo(1));
            Assert.That(_history.LastCriteria.OperationType, Is.EqualTo("Query"));
            Assert.That(_history.LastCriteria.ServerName, Is.EqualTo("SQL01"));
        }

        // ------------------------------------------------------------------ settings and catalog

        [Test]
        public void Settings_are_clamped_and_saved()
        {
            _service.SaveSettings(new QueryEditorSettings { TimeoutSeconds = 99999, MaxRows = 5, ReadOnly = true });

            QueryEditorSettings settings = _service.LoadSettings();

            Assert.That(settings.TimeoutSeconds, Is.EqualTo(SqlQueryLimits.MaxTimeoutSeconds));
            Assert.That(settings.MaxRows, Is.EqualTo(SqlQueryLimits.MinMaxRows));
            Assert.That(settings.ReadOnly, Is.True);
        }

        [Test]
        public void The_catalog_is_cached_per_database()
        {
            QueryTab tab = _service.CreateTab();

            SqlCompletionCatalog first = _service.GetCatalogAsync(tab, false, CancellationToken.None).GetAwaiter().GetResult().Value;
            _service.GetCatalogAsync(tab, false, CancellationToken.None).GetAwaiter().GetResult();
            _service.GetCatalogAsync(tab, true, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(first.DatabaseName, Is.EqualTo("SourceDb"));
            Assert.That(_catalog.Reads, Is.EqualTo(2));
        }
    }
}
