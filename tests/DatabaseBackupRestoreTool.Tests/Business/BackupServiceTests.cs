using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.SqlServer;
using DatabaseBackupRestoreTool.Tests.Fakes;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class BackupServiceTests
    {
        private FakeAuthorization _authorization = new FakeAuthorization();

        private FakeBackupOperations _operations;
        private FakeBackupHistory _history;
        private FakeAppDatabase _appDatabase;
        private FakeUserPreferences _preferences;
        private AppSessionContext _session;
        private FakeAudit _audit;
        private ActiveConnectionContext _connection;
        private BackupService _service;

        [SetUp]
        public void SetUp()
        {
            _authorization = new FakeAuthorization();
            _operations = new FakeBackupOperations();
            _history = new FakeBackupHistory();
            _appDatabase = new FakeAppDatabase();
            _preferences = new FakeUserPreferences();
            _session = new AppSessionContext();
            _audit = new FakeAudit();
            _connection = new ActiveConnectionContext(new TargetConnectionStringFactory(), new FakeSecretProtector());
            _connection.Set(new ActiveConnection
            {
                Settings = new ConnectionSettings { ServerName = "SQL01", DatabaseName = "TargetDb", AuthenticationType = SqlAuthenticationType.Windows },
                ServerInfo = new ServerConnectionInfo { ServerName = "SQL01", DatabaseName = "TargetDb", CanBackupDatabase = true },
                Production = new ProductionAssessment()
            });
            _service = new BackupService(_connection, _operations, _history, _appDatabase, _preferences, _session, _audit, new FakeCurrentUser(), _authorization, TestProduction.Detector, new SystemClock(), new NullLogger());
        }

        private BackupRequest Request(BackupType type = BackupType.Full, string folder = @"D:\Backups", string file = "TargetDb_Full.bak")
        {
            return new BackupRequest { DatabaseName = "TargetDb", Type = type, Folder = folder, FileName = file };
        }

        private BackupResult Backup(BackupRequest request, IProgress<BackupProgress> progress = null, CancellationToken token = default(CancellationToken))
        {
            return _service.BackupAsync(request, progress, token).GetAwaiter().GetResult();
        }

        // ------------------------------------------------------------------ roles

        [Test]
        public void Viewers_cannot_back_up_and_developers_not_on_production()
        {
            _authorization.Role = AppRole.Viewer;
            BackupResult viewer = Backup(Request());
            Assert.That(viewer.Status, Is.EqualTo(BackupStatus.Failed));
            Assert.That(viewer.Message, Does.Contain("back up databases"));

            _authorization.Role = AppRole.Developer;
            BackupRequest production = Request(file: "SalesProd_Full.bak");
            production.DatabaseName = "SalesProd";
            BackupResult developer = Backup(production);
            Assert.That(developer.Status, Is.EqualTo(BackupStatus.Failed));
            Assert.That(developer.Message, Does.Contain("DBA"));
            Assert.That(_operations.Commands, Is.Empty);
            Assert.That(_authorization.Denials, Has.Count.EqualTo(2));
        }

        // ------------------------------------------------------------------ availability

        [Test]
        public void All_types_are_available_for_a_database_in_full_recovery_with_a_log_chain()
        {
            IReadOnlyList<BackupTypeOption> options = BackupService.GetTypeOptions(_operations.Server, _operations.Database);

            Assert.That(options.All(o => o.Available), Is.True);
        }

        [Test]
        public void Unavailable_types_explain_why()
        {
            var database = new DatabaseBackupInfo { Name = "Db", State = "ONLINE", RecoveryModel = "SIMPLE", CanBackupDatabase = true, CanBackupLog = true };
            IReadOnlyList<BackupTypeOption> options = BackupService.GetTypeOptions(_operations.Server, database);
            Assert.That(options[0].Available, Is.True);
            Assert.That(options[1].Reason, Does.Contain("full (not copy-only) backup"));
            Assert.That(options[2].Reason, Does.Contain("SIMPLE"));

            database.RecoveryModel = "FULL";
            Assert.That(BackupService.GetTypeOptions(_operations.Server, database)[2].Reason, Does.Contain("log chain"));

            database.Name = "master";
            database.HasDifferentialBase = true;
            Assert.That(BackupService.GetTypeOptions(_operations.Server, database)[1].Reason, Does.Contain("master"));

            database.Name = "Db";
            database.CanBackupDatabase = false;
            Assert.That(BackupService.GetTypeOptions(_operations.Server, database)[0].Reason, Does.Contain("BACKUP DATABASE permission"));

            database.State = "RESTORING";
            Assert.That(BackupService.GetTypeOptions(_operations.Server, database).All(o => !o.Available && o.Reason.Contains("restoring")), Is.True);

            var azure = new BackupServerInfo { SupportsDiskBackups = false };
            Assert.That(BackupService.GetTypeOptions(azure, _operations.Database)[0].Reason, Does.Contain("cannot write backups to disk"));
        }

        [Test]
        public void Target_lists_databases_and_proposes_the_default_folder_or_the_last_one_used()
        {
            OperationResult<BackupTarget> target = _service.LoadTargetAsync(null, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(target.Succeeded, Is.True, target.Message);
            Assert.That(target.Value.Database.Name, Is.EqualTo("TargetDb"), "the connected database by default");
            Assert.That(target.Value.Databases.Count, Is.EqualTo(2));
            Assert.That(target.Value.PreferredFolder, Is.EqualTo(@"D:\Backups"));
            Assert.That(target.Value.SameComputer, Is.False);

            _preferences.Current.BackupFolders["SQL01"] = @"E:\Nightly";
            Assert.That(_service.LoadTargetAsync(null, CancellationToken.None).GetAwaiter().GetResult().Value.PreferredFolder, Is.EqualTo(@"E:\Nightly"));
            Assert.That(_service.LoadTargetAsync("Missing", CancellationToken.None).GetAwaiter().GetResult().Message, Does.Contain("does not exist"));

            _connection.Clear();
            Assert.That(_service.LoadTargetAsync(null, CancellationToken.None).GetAwaiter().GetResult().Succeeded, Is.False);
        }

        // ------------------------------------------------------------------ destination checks

        [Test]
        public void Destination_checks_report_folder_file_and_free_space()
        {
            DestinationAssessment ok = _service.CheckDestinationAsync(Request(), CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(ok.CanStart, Is.True, string.Join(" | ", ok.Items));
            Assert.That(ok.FilePath, Is.EqualTo(@"D:\Backups\TargetDb_Full.bak"));
            Assert.That(ok.EstimatedBytes, Is.EqualTo(1_050_000_000));
            Assert.That(ok.Items.Any(i => i.Level == CheckLevel.Information && i.Text.Contains("not on this computer")), Is.True);
            Assert.That(ok.Items.Any(i => i.Text.Contains(@"NT Service\MSSQLSERVER")), Is.True);

            DestinationAssessment missing = _service.CheckDestinationAsync(Request(folder: @"X:\Nowhere"), CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(missing.CanStart, Is.False);
            Assert.That(missing.Items.Single(i => i.Level == CheckLevel.Error).Text, Does.Contain("does not exist on SQL01"));

            _operations.Files.Add(@"D:\Backups\TargetDb_Full.bak");
            Assert.That(_service.CheckDestinationAsync(Request(), CancellationToken.None).GetAwaiter().GetResult().Items.Single(i => i.Level == CheckLevel.Error).Text,
                Does.Contain("never overwrite"));

            _operations.FreeBytes = 10_000_000;
            DestinationAssessment small = _service.CheckDestinationAsync(Request(file: "other.bak"), CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(small.CanStart, Is.True, "too little space is a warning (compression may help)");
            Assert.That(small.Items.Any(i => i.Level == CheckLevel.Warning && i.Text.Contains("may not fit")), Is.True);

            _operations.CannotCheckFolders = true;
            DestinationAssessment unknown = _service.CheckDestinationAsync(Request(file: "other.bak"), CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(unknown.CanStart, Is.True);
            Assert.That(unknown.Items.Any(i => i.Level == CheckLevel.Warning && i.Text.Contains("could not check")), Is.True);

            DestinationAssessment invalid = _service.CheckDestinationAsync(Request(folder: "Backups", file: "x.zip"), CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(invalid.Items.Count(i => i.Level == CheckLevel.Error), Is.EqualTo(2));
            Assert.That(invalid.FilePath, Is.Null);
        }

        // ------------------------------------------------------------------ backup

        [Test]
        public void A_backup_is_written_verified_recorded_and_remembered()
        {
            var progress = new List<BackupProgress>();
            BackupResult result = Backup(new BackupRequest { DatabaseName = "TargetDb", Type = BackupType.Full, Folder = @"D:\Backups\", FileName = "TargetDb_Full.bak", Compression = true },
                new ListProgress(progress));

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(result.FilePath, Is.EqualTo(@"D:\Backups\TargetDb_Full.bak"));
            Assert.That(result.Verification, Is.EqualTo(BackupVerificationStatus.Verified));
            Assert.That(result.SizeBytes, Is.EqualTo(1_000_000_000));
            Assert.That(result.CompressedSizeBytes, Is.EqualTo(300_000_000));
            Assert.That(result.Message, Does.StartWith("Backup completed").And.Contain("Verified"));
            Assert.That(_operations.Events, Is.EqualTo(new[] { @"BACKUP D:\Backups\TargetDb_Full.bak", @"VERIFY D:\Backups\TargetDb_Full.bak CHECKSUM" }));
            BackupCommand command = _operations.Commands.Single();
            Assert.That(command.Checksum && command.Compression == true && !command.CopyOnly, Is.True);
            Assert.That(command.Description, Does.Contain("Manual backup by"));
            Assert.That(progress.Where(p => p.Stage == "Backing up" && p.Percent.HasValue).Select(p => p.Percent), Is.EqualTo(new int?[] { 25, 50, 75, 100 }));

            BackupHistoryRecord record = _history.Records.Single();
            Assert.That(record.Status, Is.EqualTo(BackupStatus.Succeeded));
            Assert.That(record.VerificationStatus, Is.EqualTo(BackupVerificationStatus.Verified));
            Assert.That(record.ServerName, Is.EqualTo("SQL01"));
            Assert.That(record.IsCompressed, Is.True);
            Assert.That(record.FirstLsn, Is.EqualTo(100));

            SessionState state = _session.GetSnapshot();
            Assert.That(state.BackupOutcome, Is.EqualTo(OperationOutcome.Succeeded));
            Assert.That(state.LastBackupFile, Is.EqualTo(result.FilePath));
            Assert.That(_preferences.Current.BackupFolders["SQL01"], Is.EqualTo(@"D:\Backups\"));
            Assert.That(_audit.Entries.Count(e => e.StartsWith("Backup/BackupDatabase", StringComparison.Ordinal)), Is.EqualTo(2));
            Assert.That(result.Log.Any(l => l.Contains("100 percent processed.")), Is.True);
        }

        [Test]
        public void Existing_files_are_never_overwritten()
        {
            _operations.Files.Add(@"D:\Backups\TargetDb_Full.bak");

            BackupResult result = Backup(Request());

            Assert.That(result.Status, Is.EqualTo(BackupStatus.Failed));
            Assert.That(result.Message, Does.Contain("already exists"));
            Assert.That(_operations.Commands, Is.Empty);
            Assert.That(_history.Records, Is.Empty);
        }

        [Test]
        public void Failures_are_explained_and_recorded()
        {
            _operations.BackupBehavior = c => FakeBackupOperations.Error(3201, @"Cannot open backup device 'D:\Backups\TargetDb_Full.bak'. Operating system error 5(Access is denied.).");

            BackupResult result = Backup(Request());

            Assert.That(result.Status, Is.EqualTo(BackupStatus.Failed));
            Assert.That(result.Error.Number, Is.EqualTo(3201));
            Assert.That(result.Hint, Does.Contain("write permission"));
            Assert.That(_history.Records.Single().Status, Is.EqualTo(BackupStatus.Failed));
            Assert.That(_history.Records.Single().ErrorNumber, Is.EqualTo(3201));
            Assert.That(_session.GetSnapshot().BackupOutcome, Is.EqualTo(OperationOutcome.Failed));
            Assert.That(_operations.Events.Any(e => e.StartsWith("VERIFY", StringComparison.Ordinal)), Is.False);
        }

        [Test]
        public void A_failed_verification_is_reported()
        {
            _operations.VerifyBehavior = () => FakeBackupOperations.Error(3241, "The media family on device is incorrectly formed.");

            BackupResult result = Backup(Request());

            Assert.That(result.Status, Is.EqualTo(BackupStatus.Succeeded));
            Assert.That(result.Verification, Is.EqualTo(BackupVerificationStatus.Failed));
            Assert.That(result.VerificationMessage, Does.StartWith("Verification FAILED"));
            Assert.That(_history.Records.Single().VerificationStatus, Is.EqualTo(BackupVerificationStatus.Failed));
        }

        [Test]
        public void Missing_verify_permission_is_not_a_failed_verification()
        {
            _operations.VerifyBehavior = () => FakeBackupOperations.Error(262, "CREATE DATABASE permission denied in database 'master'.");

            BackupResult result = Backup(Request());

            Assert.That(result.Verification, Is.EqualTo(BackupVerificationStatus.NotVerified));
            Assert.That(result.VerificationMessage, Does.Contain("CREATE DATABASE"));
        }

        [Test]
        public void Verification_can_be_turned_off()
        {
            BackupRequest request = Request();
            request.Verify = false;

            BackupResult result = Backup(request);

            Assert.That(result.Verification, Is.EqualTo(BackupVerificationStatus.NotVerified));
            Assert.That(_operations.Events.Count, Is.EqualTo(1));
        }

        [Test]
        public void Cancelling_stops_the_backup()
        {
            var cts = new CancellationTokenSource();
            _operations.CancelDuringBackup = cts;

            BackupResult result = Backup(Request(), null, cts.Token);

            Assert.That(result.Status, Is.EqualTo(BackupStatus.Cancelled));
            Assert.That(result.Hint, Does.Contain("incomplete file"));
            Assert.That(_history.Records.Single().Status, Is.EqualTo(BackupStatus.Cancelled));
        }

        [Test]
        public void Unsupported_choices_are_refused_before_anything_runs()
        {
            _operations.Database.RecoveryModel = "SIMPLE";
            Assert.That(Backup(Request(BackupType.Log, file: "x.trn")).Message, Does.Contain("SIMPLE"));

            _operations.Server.SupportsCompression = false;
            BackupRequest compressed = Request();
            compressed.Compression = true;
            Assert.That(Backup(compressed).Message, Does.Contain("compression"));

            Assert.That(Backup(new BackupRequest { DatabaseName = "TargetDb", Type = BackupType.Log, Purpose = BackupPurpose.PreExecution, Folder = @"D:\Backups", FileName = "x.trn" }).Message,
                Does.Contain("full, copy-only"));
            Assert.That(_operations.Commands, Is.Empty);
        }

        [Test]
        public void History_problems_do_not_prevent_the_backup()
        {
            _history.FailStart = true;

            BackupResult result = Backup(Request());

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.HistoryError, Does.Contain("could not be recorded"));
        }

        [Test]
        public void Pre_execution_backups_are_full_copy_only_and_verified()
        {
            var session = Guid.NewGuid();
            BackupResult result = _service.BackupBeforeExecutionAsync("TargetDb", @"D:\Backups", session, null, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.FilePath, Does.Match(@"^D:\\Backups\\TargetDb_\d{8}_\d{6}_PreExecution\.bak$"));
            BackupCommand command = _operations.Commands.Single();
            Assert.That(command.Type == BackupType.Full && command.CopyOnly && command.Checksum, Is.True);
            Assert.That(command.Description, Does.Contain(session.ToString()));
            Assert.That(_history.Records.Single().Purpose, Is.EqualTo(BackupPurpose.PreExecution));
            Assert.That(_history.Records.Single().ExecutionSessionId, Is.EqualTo(session));
            Assert.That(_service.GetPreExecutionFolderAsync(CancellationToken.None).GetAwaiter().GetResult(), Is.EqualTo(@"D:\Backups"));
        }

        [Test]
        public void The_pre_execution_preference_is_stored()
        {
            Assert.That(_service.BackupBeforeExecution, Is.False);
            _service.BackupBeforeExecution = true;
            Assert.That(_preferences.Current.BackupBeforeExecution, Is.True);
            Assert.That(_service.BackupBeforeExecution, Is.True);
        }

        // ------------------------------------------------------------------ existing backups

        [Test]
        public void Existing_backups_combine_the_server_history_and_the_tools_records()
        {
            _operations.History.Add(new ServerBackupSet { Type = BackupType.Full, FinishUtc = DateTime.UtcNow.AddDays(-2), DevicePath = @"D:\Backups\nightly.bak", Position = 1, UserName = "agent", DeviceType = 2 });
            Backup(Request());
            _operations.BackupBehavior = c => FakeBackupOperations.Error(3201, "Cannot open backup device.");
            Backup(Request(file: "failed.bak"));

            BackupList list = _service.ListBackupsAsync("TargetDb", CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(list.Items.Count, Is.EqualTo(3));
            BackupListItem mine = list.Items.Single(i => i.FilePath.EndsWith("TargetDb_Full.bak", StringComparison.Ordinal));
            Assert.That(mine.FromServer && mine.FromTool && mine.Verification == BackupVerificationStatus.Verified, Is.True);
            Assert.That(list.Items.Single(i => i.FilePath.EndsWith("nightly.bak", StringComparison.Ordinal)).FromTool, Is.False);
            Assert.That(list.Items.Single(i => i.FilePath.EndsWith("failed.bak", StringComparison.Ordinal)).Status, Is.EqualTo("Failed"));
            Assert.That(list.Notes, Is.Empty);
        }

        [Test]
        public void Missing_sources_are_explained()
        {
            _operations.HistoryUnreadable = true;
            _appDatabase.IsConfigured = false;

            BackupList list = _service.ListBackupsAsync("TargetDb", CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(list.Items, Is.Empty);
            Assert.That(list.Notes.Count, Is.EqualTo(2));
            Assert.That(list.Notes[0], Does.Contain("msdb"));
        }

        private sealed class ListProgress : IProgress<BackupProgress>
        {
            private readonly List<BackupProgress> _list;

            public ListProgress(List<BackupProgress> list)
            {
                _list = list;
            }

            public void Report(BackupProgress value)
            {
                _list.Add(value);
            }
        }
    }
}
