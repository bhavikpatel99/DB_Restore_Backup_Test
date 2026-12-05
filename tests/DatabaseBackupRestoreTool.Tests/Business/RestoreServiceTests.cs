using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.SqlServer;
using DatabaseBackupRestoreTool.Tests.Fakes;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class RestoreServiceTests
    {
        private FakeAuthorization _authorization = new FakeAuthorization();

        private const string File = FakeRestoreOperations.FullBackup;

        private FakeBackupOperations _backupOperations;
        private FakeRestoreOperations _operations;
        private FakeRestoreHistory _history;
        private FakeBackupHistory _backupHistory;
        private FakeAppDatabase _appDatabase;
        private AppSessionContext _session;
        private FakeAudit _audit;
        private ActiveConnectionContext _connection;
        private RestoreService _service;

        [SetUp]
        public void SetUp()
        {
            _authorization = new FakeAuthorization();
            _backupOperations = new FakeBackupOperations();
            _backupOperations.Server.ProductVersion = "16.0.4135.4";
            _backupOperations.Folders.Add(@"D:\Data");
            _backupOperations.Folders.Add(@"L:\Logs");
            _operations = new FakeRestoreOperations();
            _history = new FakeRestoreHistory();
            _backupHistory = new FakeBackupHistory();
            _appDatabase = new FakeAppDatabase { DatabaseName = "DatabaseBackupRestoreTool" };
            _session = new AppSessionContext();
            _audit = new FakeAudit();
            Connect(DatabaseEnvironment.Test);
        }

        private void Connect(DatabaseEnvironment environment, string database = "TargetDb")
        {
            _connection = new ActiveConnectionContext(new TargetConnectionStringFactory(), new FakeSecretProtector());
            _connection.Set(new ActiveConnection
            {
                Settings = new ConnectionSettings { ServerName = "SQL01", DatabaseName = database, AuthenticationType = SqlAuthenticationType.Windows, Environment = environment },
                ServerInfo = new ServerConnectionInfo { ServerName = "SQL01", DatabaseName = database, CanBackupDatabase = true },
                Production = new ProductionAssessment()
            });
            var backup = new BackupService(_connection, _backupOperations, _backupHistory, _appDatabase, new FakeUserPreferences(), _session, _audit, new FakeCurrentUser(), _authorization, TestProduction.Detector, new SystemClock(), new NullLogger());
            _service = new RestoreService(_connection, _backupOperations, _operations, _history, _backupHistory, backup, _appDatabase,
                new ProductionDetector(new AppSettings { ProductionNamePatterns = new[] { "prod", "prd", "live", "production" } }), _session, _audit, new FakeCurrentUser(), _authorization, new SystemClock(), new NullLogger());
        }

        private void AddDatabase(string name, string state = "ONLINE")
        {
            _backupOperations.OtherDatabases.Add(new BackupDatabaseItem { Name = name, State = state, RecoveryModel = "FULL" });
            _operations.States[name] = state;
            _operations.ServerFiles.Add(new ServerDatabaseFile { DatabaseName = name, LogicalName = "SalesDb", PhysicalName = @"D:\Data\" + name + ".mdf", FileType = "D", SizeBytes = 900_000_000 });
            _operations.ServerFiles.Add(new ServerDatabaseFile { DatabaseName = name, LogicalName = "SalesDb_log", PhysicalName = @"L:\Logs\" + name + "_log.ldf", FileType = "L", SizeBytes = 100_000_000 });
        }

        private static RestoreRequest Request(string target = "SalesDb_Test", string file = File, int position = 1)
        {
            return new RestoreRequest { FilePath = file, Position = position, TargetDatabase = target };
        }

        private static RestoreConfirmation Confirm(string typed, bool production = false)
        {
            return new RestoreConfirmation { ConfirmReplace = true, TypedDatabaseName = typed, AuthorizeProduction = production };
        }

        private RestoreAssessment Assess(RestoreRequest request)
        {
            return _service.AssessAsync(request, CancellationToken.None).GetAwaiter().GetResult();
        }

        private RestoreResult Restore(RestoreRequest request, RestoreConfirmation confirmation = null, CancellationToken token = default(CancellationToken))
        {
            return _service.RestoreAsync(request, confirmation, null, token).GetAwaiter().GetResult();
        }

        private static string Errors(RestoreAssessment assessment)
        {
            return string.Join(" | ", assessment.Items.Where(i => i.Level == CheckLevel.Error).Select(i => i.Text));
        }

        // ------------------------------------------------------------------ backup file

        [Test]
        public void Reading_a_backup_returns_its_sets()
        {
            RestoreSource source = _service.ReadBackupAsync(File, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(source.IsReadable, Is.True);
            Assert.That(source.Sets.Single().DatabaseName, Is.EqualTo("SalesDb"));
        }

        [Test]
        public void A_path_in_the_wrong_syntax_is_refused_before_SQL_Server_is_asked()
        {
            RestoreSource source = _service.ReadBackupAsync("/var/opt/mssql/backup/x.bak", CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(source.IsReadable, Is.False);
            Assert.That(source.Problem, Does.Contain("full path"));
        }

        [Test]
        public void A_file_without_backup_sets_is_reported()
        {
            RestoreSource source = _service.ReadBackupAsync(@"D:\Backups\empty.bak", CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(source.Problem, Does.Contain("no backup sets"));
        }

        [Test]
        public void Verification_uses_checksums_when_the_backup_has_them()
        {
            BackupFileVerification verification = _service.VerifyBackupAsync(File, FakeRestoreOperations.Header(1, BackupType.Full), null, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(verification.Status, Is.EqualTo(BackupVerificationStatus.Verified));
            Assert.That(_backupOperations.Events.Single(), Is.EqualTo("VERIFY " + File + " CHECKSUM"));
        }

        [Test]
        public void Failed_verification_is_reported()
        {
            _backupOperations.VerifyBehavior = () => FakeBackupOperations.Error(3241, "The media family on device is incorrectly formed.");

            BackupFileVerification verification = _service.VerifyBackupAsync(File, FakeRestoreOperations.Header(1, BackupType.Full), null, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(verification.Status, Is.EqualTo(BackupVerificationStatus.Failed));
            Assert.That(verification.Hint, Does.Contain("damaged"));
        }

        // ------------------------------------------------------------------ new database

        [Test]
        public void A_new_test_database_needs_no_confirmation_and_gets_files_named_after_it()
        {
            RestoreAssessment assessment = Assess(Request());

            Assert.That(assessment.CanStart, Is.True, Errors(assessment));
            Assert.That(assessment.ReplacesExisting, Is.False);
            Assert.That(assessment.SafetyBackupPlanned, Is.False);
            Assert.That(assessment.SuggestedTestName, Is.EqualTo("SalesDb_Test"));
            Assert.That(assessment.Files.Select(f => f.TargetPath), Is.EqualTo(new[] { @"D:\Data\SalesDb_Test.mdf", @"L:\Logs\SalesDb_Test_log.ldf" }));
            Assert.That(_service.ValidateConfirmation(assessment, null), Is.Null);
        }

        [Test]
        public void A_new_database_is_restored_moved_verified_and_recorded()
        {
            RestoreResult result = Restore(Request());

            Assert.That(result.Succeeded, Is.True, result.Message);
            RestoreCommand command = _operations.Commands.Single();
            Assert.That(command.Replace, Is.False);
            Assert.That(command.Recovery, Is.True);
            Assert.That(command.Checksum, Is.True);
            Assert.That(command.Moves.Select(m => m.Key + "=" + m.Value), Is.EqualTo(new[] { @"SalesDb=D:\Data\SalesDb_Test.mdf", @"SalesDb_log=L:\Logs\SalesDb_Test_log.ldf" }));
            Assert.That(_operations.DisconnectFlags.Single(), Is.False);
            Assert.That(result.Verification, Is.EqualTo(BackupVerificationStatus.Verified));
            Assert.That(_operations.Events, Is.EqualTo(new[] { "RESTORE SalesDb_Test", "CHECKDB SalesDb_Test" }));
            Assert.That(result.Summary.OrphanedUsers, Is.EqualTo(new[] { "app_user" }));
            Assert.That(_history.Completed.Single().Status, Is.EqualTo(RestoreStatus.Succeeded));
            Assert.That(_history.Records.Single().ReplacedExisting, Is.False);
            Assert.That(_session.GetSnapshot().LastRestoreDatabase, Is.EqualTo("SalesDb_Test"));
            Assert.That(_session.GetSnapshot().LastRestoreStatus, Is.EqualTo(RestoreStatus.Succeeded));
        }

        [Test]
        public void The_test_name_suggestion_skips_names_that_exist()
        {
            AddDatabase("SalesDb_Test");

            Assert.That(Assess(Request("X1")).SuggestedTestName, Is.EqualTo("SalesDb_Test2"));
        }

        [Test]
        public void Edited_file_paths_are_used()
        {
            RestoreRequest request = Request();
            request.FilePaths["SalesDb"] = @"D:\Data\Custom.mdf";

            RestoreAssessment assessment = Assess(request);

            Assert.That(assessment.Files[0].TargetPath, Is.EqualTo(@"D:\Data\Custom.mdf"));
            Assert.That(assessment.Files[0].Edited, Is.True);
        }

        // ------------------------------------------------------------------ refused destinations and backups

        [TestCase("master")]
        [TestCase("msdb")]
        [TestCase("tempdb")]
        [TestCase("model")]
        public void System_databases_are_never_restored(string database)
        {
            RestoreAssessment assessment = Assess(Request(database));

            Assert.That(assessment.CanStart, Is.False);
            Assert.That(Errors(assessment), Does.Contain("system database"));
            Assert.That(Restore(Request(database)).DatabaseUnchanged, Is.True);
            Assert.That(_operations.Commands, Is.Empty);
        }

        [Test]
        public void The_tools_own_application_database_is_never_restored()
        {
            RestoreAssessment assessment = Assess(Request("databasebackuprestoretool"));

            Assert.That(Errors(assessment), Does.Contain("application database"));
        }

        [Test]
        public void A_backup_from_a_newer_SQL_Server_is_refused()
        {
            _backupOperations.Server.ProductVersion = "15.0.2000.5";

            RestoreAssessment assessment = Assess(Request());

            Assert.That(Errors(assessment), Does.Contain("SQL Server 2022").And.Contain("older version"));
        }

        [Test]
        public void File_and_damaged_backups_are_refused()
        {
            _operations.Backups[File] = new List<BackupSetHeader> { FakeRestoreOperations.Header(1, null), FakeRestoreOperations.Header(2, BackupType.Full) };
            _operations.Backups[File][1].IsDamaged = true;

            Assert.That(Errors(Assess(Request())), Does.Contain("full, differential and log backups only"));
            Assert.That(Errors(Assess(Request(position: 2))), Does.Contain("damaged"));
            Assert.That(Errors(Assess(Request(position: 3))), Does.Contain("no backup set at position 3"));
        }

        [Test]
        public void A_file_of_another_database_is_refused()
        {
            AddDatabase("Other");
            RestoreRequest request = Request();
            request.FilePaths["SalesDb"] = @"d:\data\other.mdf";

            Assert.That(Errors(Assess(request)), Does.Contain("used by the database Other"));
        }

        [Test]
        public void An_existing_file_is_never_overwritten()
        {
            _operations.ExistingFiles.Add(@"D:\Data\SalesDb_Test.mdf");

            Assert.That(Errors(Assess(Request())), Does.Contain("already exists"));
        }

        [Test]
        public void Two_files_on_one_path_are_refused()
        {
            RestoreRequest request = Request();
            request.FilePaths["SalesDb"] = @"D:\Data\Same.mdf";
            request.FilePaths["SalesDb_log"] = @"D:\Data\Same.mdf";

            Assert.That(Errors(Assess(request)), Does.Contain("same path"));
        }

        [Test]
        public void A_missing_folder_is_refused()
        {
            _backupOperations.Folders.Remove(@"L:\Logs");

            Assert.That(Errors(Assess(Request())), Does.Contain(@"L:\Logs does not exist"));
        }

        [Test]
        public void Hidden_server_files_give_a_warning_not_an_error()
        {
            _operations.ServerFilesHidden = true;

            RestoreAssessment assessment = Assess(Request());

            Assert.That(assessment.CanStart, Is.True);
            Assert.That(assessment.Items.Any(i => i.Level == CheckLevel.Warning && i.Text.Contains("not visible")), Is.True);
        }

        // ------------------------------------------------------------------ replacing a database

        [Test]
        public void Replacing_needs_the_confirmation_and_the_exact_typed_name()
        {
            AddDatabase("SalesDb_Test");
            RestoreAssessment assessment = Assess(Request());

            Assert.That(assessment.ReplacesExisting, Is.True);
            Assert.That(assessment.Files.All(f => f.ReusesTargetFile), Is.True);
            Assert.That(_service.ValidateConfirmation(assessment, null), Does.Contain("Confirm"));
            Assert.That(_service.ValidateConfirmation(assessment, Confirm("salesdb_test")), Does.Contain("exactly"));
            Assert.That(_service.ValidateConfirmation(assessment, new RestoreConfirmation { TypedDatabaseName = "SalesDb_Test" }), Does.Contain("Confirm"));
            Assert.That(_service.ValidateConfirmation(assessment, Confirm(" SalesDb_Test ")), Is.Null);
        }

        [Test]
        public void An_unconfirmed_replace_changes_nothing()
        {
            AddDatabase("SalesDb_Test");

            RestoreResult result = Restore(Request(), Confirm("wrong"));

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.DatabaseUnchanged, Is.True);
            Assert.That(result.Message, Does.StartWith("Not confirmed"));
            Assert.That(_operations.Commands, Is.Empty);
            Assert.That(_backupOperations.Commands, Is.Empty, "no safety backup either");
        }

        [Test]
        public void A_confirmed_replace_takes_a_safety_backup_first()
        {
            AddDatabase("SalesDb_Test");

            RestoreResult result = Restore(Request(), Confirm("SalesDb_Test"));

            Assert.That(result.Succeeded, Is.True, result.Message);
            BackupCommand safety = _backupOperations.Commands.Single();
            Assert.That(safety.DatabaseName, Is.EqualTo("SalesDb_Test"));
            Assert.That(safety.CopyOnly, Is.True);
            Assert.That(safety.Type, Is.EqualTo(BackupType.Full));
            Assert.That(safety.FilePath, Does.StartWith(@"D:\Backups\SalesDb_Test_").And.EndWith("_PreRestore.bak"));
            Assert.That(_backupHistory.Records.Single().Purpose, Is.EqualTo(BackupPurpose.PreRestore));
            Assert.That(_operations.Commands.Single().Replace, Is.True);
            Assert.That(_operations.Commands.Single().Moves.Select(m => m.Value), Is.EqualTo(new[] { @"D:\Data\SalesDb_Test.mdf", @"L:\Logs\SalesDb_Test_log.ldf" }));
            RestoreHistoryRecord record = _history.Records.Single();
            Assert.That(record.SafetyBackupFile, Is.EqualTo(safety.FilePath));
            Assert.That(record.SafetyBackupHistoryId, Is.EqualTo(_backupHistory.Records.Single().BackupHistoryId));
            Assert.That(record.AuthorizedBy, Is.EqualTo(@"CONTOSO\tester"));
        }

        [Test]
        public void Nothing_is_restored_when_the_safety_backup_fails()
        {
            AddDatabase("SalesDb_Test");
            _backupOperations.BackupBehavior = c => FakeBackupOperations.Error(3201, "Cannot open backup device. Operating system error 5(Access is denied.).");

            RestoreResult result = Restore(Request(), Confirm("SalesDb_Test"));

            Assert.That(result.Status, Is.EqualTo(RestoreStatus.Failed));
            Assert.That(result.DatabaseUnchanged, Is.True);
            Assert.That(result.Message, Does.Contain("safety backup FAILED").And.Contain("was not changed"));
            Assert.That(_operations.Commands, Is.Empty);
            Assert.That(_history.Completed.Single().Status, Is.EqualTo(RestoreStatus.Failed));
        }

        [Test]
        public void The_safety_backup_can_be_turned_off_for_non_production_databases()
        {
            AddDatabase("SalesDb_Test");
            RestoreRequest request = Request();
            request.SafetyBackup = false;

            RestoreAssessment assessment = Assess(request);
            RestoreResult result = Restore(request, Confirm("SalesDb_Test"));

            Assert.That(assessment.Items.Any(i => i.Level == CheckLevel.Warning && i.Text.Contains("No safety backup")), Is.True);
            Assert.That(result.Succeeded, Is.True);
            Assert.That(_backupOperations.Commands, Is.Empty);
        }

        [Test]
        public void Other_sessions_are_reported_and_disconnected_only_when_asked()
        {
            AddDatabase("SalesDb_Test");
            _operations.Sessions["SalesDb_Test"] = 3;
            RestoreRequest request = Request();
            request.SafetyBackup = false;

            Assert.That(Assess(request).Items.Any(i => i.Text.Contains("3 other session(s)") && i.Text.Contains("fails unless")), Is.True);
            Restore(request, Confirm("SalesDb_Test"));
            request.DisconnectUsers = true;
            Assert.That(Assess(request).Items.Any(i => i.Text.Contains("disconnected")), Is.True);
            Restore(request, Confirm("SalesDb_Test"));

            Assert.That(_operations.DisconnectFlags, Is.EqualTo(new[] { false, true }));
        }

        [Test]
        public void Exclusive_access_errors_are_explained_and_users_are_reconnected()
        {
            AddDatabase("SalesDb_Test");
            _operations.RestoreBehavior = c => FakeRestoreOperations.Error(3101, "Exclusive access could not be obtained because the database is in use.");
            RestoreRequest request = Request();
            request.SafetyBackup = false;
            request.DisconnectUsers = true;

            RestoreResult result = Restore(request, Confirm("SalesDb_Test"));

            Assert.That(result.Status, Is.EqualTo(RestoreStatus.Failed));
            Assert.That(result.Error.Number, Is.EqualTo(3101));
            Assert.That(result.Hint, Does.Contain("Disconnect other users"));
            Assert.That(result.DatabaseUnchanged, Is.True, "still ONLINE");
            Assert.That(_operations.MultiUserCalls, Is.EqualTo(new[] { "SalesDb_Test" }));
            Assert.That(_history.Completed.Single().ErrorNumber, Is.EqualTo(3101));
        }

        [Test]
        public void A_cancelled_restore_reports_the_RESTORING_state_and_the_safety_backup()
        {
            AddDatabase("SalesDb_Test");
            var cts = new CancellationTokenSource();
            _operations.CancelDuringRestore = cts;

            RestoreResult result = Restore(Request(), Confirm("SalesDb_Test"), cts.Token);

            Assert.That(result.Status, Is.EqualTo(RestoreStatus.Cancelled));
            Assert.That(result.DatabaseUnchanged, Is.False);
            Assert.That(result.Hint, Does.Contain("RESTORING").And.Contain("_PreRestore.bak"));
            Assert.That(_session.GetSnapshot().LastRestoreStatus, Is.EqualTo(RestoreStatus.Cancelled));
        }

        // ------------------------------------------------------------------ production protection

        [Test]
        public void Replacing_a_production_database_needs_authorisation_and_always_a_safety_backup()
        {
            _authorization.CurrentPolicy.AllowRestoreOverProduction = true;
            AddDatabase("SalesProd");
            RestoreRequest request = Request("SalesProd");
            request.SafetyBackup = false;

            RestoreAssessment assessment = Assess(request);
            Assert.That(assessment.IsProductionTarget, Is.True);
            Assert.That(assessment.RequiresProductionAuthorization, Is.True);
            Assert.That(assessment.SafetyBackupForced && assessment.SafetyBackupPlanned, Is.True);
            Assert.That(_service.ValidateConfirmation(assessment, Confirm("SalesProd")), Does.Contain("PRODUCTION"));

            RestoreResult refused = Restore(request, Confirm("SalesProd"));
            Assert.That(refused.DatabaseUnchanged, Is.True);
            Assert.That(_operations.Commands, Is.Empty);

            RestoreResult result = Restore(request, Confirm("SalesProd", production: true));
            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(_backupOperations.Commands.Single().DatabaseName, Is.EqualTo("SalesProd"));
            Assert.That(_history.Records.Single().IsProductionTarget, Is.True);
            Assert.That(_history.Records.Single().AuthorizedBy, Is.Not.Null);
        }

        [Test]
        public void By_default_the_policy_forbids_replacing_a_production_database()
        {
            AddDatabase("SalesProd");
            RestoreAssessment assessment = Assess(Request("SalesProd"));

            Assert.That(assessment.CanStart, Is.False);
            Assert.That(Errors(assessment), Does.Contain("security policy"));
            RestoreResult result = Restore(Request("SalesProd"), Confirm("SalesProd", production: true));
            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.DatabaseUnchanged, Is.True);
            Assert.That(_operations.Commands, Is.Empty);
            Assert.That(_backupOperations.Commands, Is.Empty, "not even the safety backup runs");
        }

        [Test]
        public void Restores_need_the_dba_role()
        {
            _authorization.Role = AppRole.Developer;
            RestoreAssessment assessment = Assess(Request("SalesDb_Test"));

            Assert.That(assessment.CanStart, Is.False);
            Assert.That(Errors(assessment), Does.Contain("restore databases"));
            Assert.That(Restore(Request("SalesDb_Test")).Succeeded, Is.False);
            Assert.That(_operations.Commands, Is.Empty);

            _authorization.Role = AppRole.Dba;
            Assert.That(Assess(Request("SalesDb_Test")).CanStart, Is.True, Errors(Assess(Request("SalesDb_Test"))));
        }

        [Test]
        public void A_new_database_with_a_production_name_is_only_flagged()
        {
            RestoreAssessment assessment = Assess(Request("SalesProd"));

            Assert.That(assessment.IsProductionTarget, Is.True);
            Assert.That(assessment.RequiresProductionAuthorization, Is.False);
            Assert.That(_service.ValidateConfirmation(assessment, null), Is.Null);
        }

        [Test]
        public void A_profile_marked_production_protects_its_own_database()
        {
            Connect(DatabaseEnvironment.Production, "SalesDb_Test");
            AddDatabase("SalesDb_Test");
            AddDatabase("SalesDb_Copy");

            Assert.That(Assess(Request("SalesDb_Test")).RequiresProductionAuthorization, Is.True);
            RestoreAssessment other = Assess(Request("SalesDb_Copy"));
            Assert.That(other.IsProductionTarget, Is.False);
            Assert.That(other.Items.Any(i => i.Text.Contains("marked Production")), Is.True);
        }

        // ------------------------------------------------------------------ differential, log and verification

        [Test]
        public void A_differential_backup_needs_a_database_in_the_RESTORING_state()
        {
            _operations.Backups[@"D:\Backups\SalesDb_Diff.bak"] = new List<BackupSetHeader> { FakeRestoreOperations.Header(1, BackupType.Differential) };
            RestoreRequest request = Request("SalesDb_Test", @"D:\Backups\SalesDb_Diff.bak");

            Assert.That(Errors(Assess(request)), Does.Contain("NORECOVERY").And.Contain("does not exist"));

            AddDatabase("SalesDb_Test", "RESTORING");
            RestoreAssessment assessment = Assess(request);
            Assert.That(assessment.CanStart, Is.True, Errors(assessment));
            Assert.That(assessment.AppliesToRestoring, Is.True);
            Assert.That(assessment.ReplacesExisting, Is.False);
            Assert.That(_service.ValidateConfirmation(assessment, null), Is.Null);

            RestoreResult result = Restore(request);
            Assert.That(result.Succeeded, Is.True);
            Assert.That(_operations.Commands.Single().Moves, Is.Empty);
            Assert.That(_operations.Commands.Single().Replace, Is.False);
        }

        [Test]
        public void NORECOVERY_leaves_the_database_restoring_without_CHECKDB()
        {
            RestoreRequest request = Request();
            request.Recovery = false;

            RestoreResult result = Restore(request);

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Verification, Is.EqualTo(BackupVerificationStatus.NotVerified));
            Assert.That(result.VerificationMessage, Does.Contain("RESTORING"));
            Assert.That(_operations.Events, Has.None.StartsWith("CHECKDB"));
        }

        [Test]
        public void CHECKDB_errors_fail_the_verification()
        {
            _operations.CheckBehavior = db => FakeRestoreOperations.Error(8928, "Object ID 581577110: Page (1:153) could not be processed.");

            RestoreResult result = Restore(Request());

            Assert.That(result.Status, Is.EqualTo(RestoreStatus.Succeeded));
            Assert.That(result.Verification, Is.EqualTo(BackupVerificationStatus.Failed));
            Assert.That(result.VerificationMessage, Does.Contain("DBCC CHECKDB reported"));
        }

        [Test]
        public void The_integrity_check_can_be_turned_off()
        {
            RestoreRequest request = Request();
            request.CheckIntegrity = false;

            RestoreResult result = Restore(request);

            Assert.That(result.Verification, Is.EqualTo(BackupVerificationStatus.NotVerified));
            Assert.That(result.VerificationMessage, Does.Contain("turned off"));
        }

        [Test]
        public void A_backup_without_checksums_is_restored_without_CHECKSUM()
        {
            _operations.Backups[File][0].HasChecksums = false;

            RestoreAssessment assessment = Assess(Request());
            Restore(Request());

            Assert.That(assessment.Items.Any(i => i.Text.Contains("no checksums")), Is.True);
            Assert.That(_operations.Commands.Single().Checksum, Is.False);
        }

        // ------------------------------------------------------------------ history and links

        [Test]
        public void A_history_failure_does_not_stop_the_restore()
        {
            _history.FailStart = true;

            RestoreResult result = Restore(Request());

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.HistoryError, Does.Contain("could not be recorded"));
        }

        [Test]
        public void Without_an_application_database_nothing_is_recorded()
        {
            _appDatabase.IsConfigured = false;

            RestoreResult result = Restore(Request());

            Assert.That(result.Succeeded, Is.True);
            Assert.That(_history.Records, Is.Empty);
            Assert.That(_service.ListHistoryAsync(null, CancellationToken.None).GetAwaiter().GetResult().Succeeded, Is.False);
        }

        [Test]
        public void A_restore_is_linked_to_the_tools_record_of_the_backup()
        {
            _operations.Backups[File][0].ServerName = "SQL01";
            _backupHistory.StartAsync(new BackupHistoryRecord { ServerName = "SQL01", DatabaseName = "SalesDb", FilePath = File, BackupSetPosition = 1 }, CancellationToken.None).GetAwaiter().GetResult();
            _backupHistory.Records[0].Status = BackupStatus.Succeeded;

            Restore(Request());

            Assert.That(_history.Records.Single().SourceBackupHistoryId, Is.EqualTo(_backupHistory.Records[0].BackupHistoryId));
        }

        [Test]
        public void The_audit_trail_records_the_restore()
        {
            Restore(Request());

            Assert.That(_audit.Entries.Count(e => e.StartsWith("Restore/RestoreDatabase/")), Is.EqualTo(2));
            Assert.That(_audit.Entries.Last(), Does.Contain("Status=Succeeded"));
        }

        [Test]
        public void Without_a_connection_nothing_can_be_checked()
        {
            _connection.Clear();

            Assert.That(Assess(Request()).CanStart, Is.False);
            Assert.That(Restore(Request()).Message, Does.Contain("No database connection"));
        }

        [Test]
        public void Execution_sessions_note_a_restore_of_their_database()
        {
            var plan = new ExecutionPlan { ServerName = "SQL01", DatabaseName = "SalesDb_Test" };
            var session = new SessionState();
            Assert.That(ScriptExecutionService.RestoreStatusOf(session, plan), Is.EqualTo("NotApplicable"));

            session.LastRestoreServer = "sql01";
            session.LastRestoreDatabase = "SalesDb_Test";
            session.LastRestoreStatus = RestoreStatus.Succeeded;
            Assert.That(ScriptExecutionService.RestoreStatusOf(session, plan), Is.EqualTo("Succeeded"));

            session.LastRestoreStatus = RestoreStatus.Cancelled;
            Assert.That(ScriptExecutionService.RestoreStatusOf(session, plan), Is.EqualTo("Failed"));

            session.LastRestoreDatabase = "Other";
            Assert.That(ScriptExecutionService.RestoreStatusOf(session, plan), Is.EqualTo("NotApplicable"));
        }
    }
}
