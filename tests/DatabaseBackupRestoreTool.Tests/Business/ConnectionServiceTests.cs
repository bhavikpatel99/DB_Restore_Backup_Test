using System;
using System.Linq;
using System.Threading;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Business.Validators;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.Repositories;
using DatabaseBackupRestoreTool.Data.SqlServer;
using DatabaseBackupRestoreTool.Tests.Fakes;
using Microsoft.Data.SqlClient;
using NUnit.Framework;
using DatabaseBackupRestoreTool.Common.Security;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class ConnectionServiceTests
    {
        private FakeAuthorization _authorization = new FakeAuthorization();

        private const string Password = "S3cr3t;Pass=word";

        private FakeProbe _probe;
        private FakeProfileRepository _repository;
        private FakeAppDatabase _appDatabase;
        private FakeAudit _audit;
        private AppSessionContext _session;
        private ActiveConnectionContext _active;
        private ConnectionService _service;

        [SetUp]
        public void SetUp()
        {
            _authorization = new FakeAuthorization();
            _probe = new FakeProbe();
            _repository = new FakeProfileRepository();
            _appDatabase = new FakeAppDatabase();
            _audit = new FakeAudit();
            _session = new AppSessionContext();
            var protector = new FakeSecretProtector();
            var connectionStrings = new TargetConnectionStringFactory();
            _active = new ActiveConnectionContext(connectionStrings, protector);
            _service = new ConnectionService(_repository, _appDatabase, _probe, connectionStrings, protector, _active, _session,
                new ProductionDetector(new AppSettings { ProductionNamePatterns = new[] { "prod" } }),
                _audit, new FakeCurrentUser(), _authorization, new SystemClock(), new NullLogger());
        }

        private static ConnectionRequest SqlRequest(string profileName = "Recruitment - Test", string database = "RecruitmentDB")
        {
            return new ConnectionRequest
            {
                Settings = new ConnectionSettings
                {
                    ProfileName = profileName,
                    ServerName = "SQL01",
                    DatabaseName = database,
                    AuthenticationType = SqlAuthenticationType.SqlServer,
                    UserName = "app_user",
                    ConnectTimeoutSeconds = 15
                },
                Password = Password,
                RememberPassword = true
            };
        }

        [Test]
        public void Test_with_invalid_settings_does_not_touch_the_server()
        {
            ConnectionRequest request = SqlRequest();
            request.Settings.ServerName = "";

            ConnectionTestResult result = _service.TestConnectionAsync(request, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.ErrorHint, Does.Contain("server name"));
            Assert.That(_probe.ConnectionStrings, Is.Empty);
        }

        [Test]
        public void Test_success_updates_the_workflow_but_saves_nothing()
        {
            ConnectionTestResult result = _service.TestConnectionAsync(SqlRequest(), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.RequestedServer, Is.EqualTo("SQL01"));
            Assert.That(_repository.Profiles, Is.Empty);
            Assert.That(_active.IsConnected, Is.False);
            Assert.That(_session.GetSnapshot().ConnectionTestOutcome, Is.EqualTo(OperationOutcome.Succeeded));
            Assert.That(_session.GetSnapshot().HasConnectionDetails, Is.True);
            var builder = new SqlConnectionStringBuilder(_probe.ConnectionStrings.Single());
            Assert.That(builder.Pooling, Is.False, "tests must not reuse pooled connections");
            Assert.That(builder.Password, Is.EqualTo(Password));
        }

        [Test]
        public void Test_failure_adds_a_hint_and_marks_the_step_failed()
        {
            _probe.Behaviour = cs => FakeProbe.Failure(18456, "Login failed for user 'app_user'.");

            ConnectionTestResult result = _service.TestConnectionAsync(SqlRequest(), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.ErrorHint, Does.Contain("Check the login name and password"));
            Assert.That(_session.GetSnapshot().ConnectionTestOutcome, Is.EqualTo(OperationOutcome.Failed));
        }

        [Test]
        public void Make_connection_saves_a_protected_password_and_connects()
        {
            MakeConnectionResult result = _service.MakeConnectionAsync(SqlRequest(), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(result.ProfileSaved, Is.True);
            ConnectionProfile stored = _repository.Profiles.Values.Single();
            Assert.That(stored.ProtectedPassword, Does.StartWith("dpapi:v1:"));
            Assert.That(stored.ProtectedPassword, Does.Not.Contain(Password));
            Assert.That(stored.OwnerUserName, Is.EqualTo(@"CONTOSO\tester"));
            Assert.That(_repository.PasswordUpdates.Single(), Is.EqualTo(PasswordUpdate.Replace));
            Assert.That(result.Profile.ProtectedPassword, Is.Null, "the protected value is not handed back to the UI");
            Assert.That(_active.IsConnected, Is.True);
            Assert.That(_active.Current.ProtectedPassword, Does.Not.Contain(Password));
            Assert.That(new SqlConnectionStringBuilder(_active.BuildConnectionString(ConnectionPurpose.Work)).Password, Is.EqualTo(Password));
            Assert.That(_repository.MarkedUsed.Single(), Is.EqualTo(Tuple.Create(stored.ConnectionProfileId, true)));

            SessionState session = _session.GetSnapshot();
            Assert.That(session.IsConnected, Is.True);
            Assert.That(session.ServerName, Is.EqualTo("SQL01"));
            Assert.That(session.DatabaseName, Is.EqualTo("RecruitmentDB"));
            Assert.That(session.ConnectionProfileName, Is.EqualTo("Recruitment - Test"));
            Assert.That(session.IsProductionDatabase, Is.False);
        }

        [Test]
        public void Make_connection_requires_a_profile_name()
        {
            MakeConnectionResult result = _service.MakeConnectionAsync(SqlRequest(profileName: " "), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Validation.FieldErrors.Keys, Does.Contain(ConnectionFields.ProfileName));
            Assert.That(_probe.ConnectionStrings, Is.Empty);
        }

        [Test]
        public void Not_remembering_the_password_clears_it_but_keeps_the_session_connection_usable()
        {
            ConnectionRequest request = SqlRequest();
            request.RememberPassword = false;

            MakeConnectionResult result = _service.MakeConnectionAsync(request, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True);
            Assert.That(_repository.PasswordUpdates.Single(), Is.EqualTo(PasswordUpdate.Clear));
            Assert.That(_repository.Profiles.Values.Single().ProtectedPassword, Is.Null);
            Assert.That(new SqlConnectionStringBuilder(_active.BuildConnectionString(ConnectionPurpose.Work)).Password, Is.EqualTo(Password));
        }

        [Test]
        public void Failed_connection_is_neither_saved_nor_established()
        {
            _probe.Behaviour = cs => FakeProbe.Failure(4060, "Cannot open database");

            MakeConnectionResult result = _service.MakeConnectionAsync(SqlRequest(), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.False);
            Assert.That(_repository.Profiles, Is.Empty);
            Assert.That(_active.IsConnected, Is.False);
            Assert.That(result.Test.ErrorHint, Does.Contain("cannot open database 'RecruitmentDB'"));
        }

        [Test]
        public void Duplicate_profile_name_stops_the_connection_and_points_at_the_name_field()
        {
            _repository.SaveException = new RepositoryConflictException(ConflictKind.DuplicateName, "A connection profile named 'X' already exists.", null);

            MakeConnectionResult result = _service.MakeConnectionAsync(SqlRequest(), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Validation.FieldErrors.Keys, Does.Contain(ConnectionFields.ProfileName));
            Assert.That(_active.IsConnected, Is.False);
        }

        [Test]
        public void Unavailable_application_database_still_connects_for_the_session()
        {
            _repository.SaveException = new InvalidOperationException("server unavailable");

            MakeConnectionResult result = _service.MakeConnectionAsync(SqlRequest(), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.ProfileSaved, Is.False);
            Assert.That(result.ProfileWarning, Does.Contain("session only"));
            Assert.That(_active.IsConnected, Is.True);
        }

        [Test]
        public void Without_an_application_database_profiles_are_not_saved()
        {
            _appDatabase.IsConfigured = false;

            MakeConnectionResult result = _service.MakeConnectionAsync(SqlRequest(), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.ProfileSaved, Is.False);
            Assert.That(_repository.PasswordUpdates, Is.Empty);
            Assert.That(_service.CanSaveProfiles, Is.False);
        }

        [Test]
        public void Saved_password_is_used_when_none_is_typed_and_kept_on_save()
        {
            _service.MakeConnectionAsync(SqlRequest(), CancellationToken.None).GetAwaiter().GetResult();
            ConnectionProfile saved = _service.GetProfileAsync(_repository.Profiles.Keys.Single(), CancellationToken.None).GetAwaiter().GetResult().Value;
            Assert.That(saved.HasSavedPassword, Is.True);
            Assert.That(saved.ProtectedPassword, Is.Null);

            ConnectionRequest edit = SqlRequest();
            edit.Password = null;
            edit.ExistingProfile = saved;
            edit.Settings.ConnectTimeoutSeconds = 30;
            MakeConnectionResult result = _service.MakeConnectionAsync(edit, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(_probe.LastPassword(), Is.EqualTo(Password));
            Assert.That(_repository.PasswordUpdates.Last(), Is.EqualTo(PasswordUpdate.Keep));
            Assert.That(_repository.Profiles.Values.Single().ProtectedPassword, Does.StartWith("dpapi:v1:"));
            Assert.That(_repository.Profiles.Count, Is.EqualTo(1), "editing updates the existing profile");
        }

        [Test]
        public void Switching_to_a_profile_with_a_saved_password_connects()
        {
            _service.MakeConnectionAsync(SqlRequest(), CancellationToken.None).GetAwaiter().GetResult();
            _service.Disconnect();
            int id = _repository.Profiles.Keys.Single();

            MakeConnectionResult result = _service.ConnectProfileAsync(id, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True);
            Assert.That(_active.Current.ConnectionProfileId, Is.EqualTo(id));
            Assert.That(_probe.LastPassword(), Is.EqualTo(Password));
            Assert.That(new SqlConnectionStringBuilder(_active.BuildConnectionString(ConnectionPurpose.Work)).Password, Is.EqualTo(Password),
                "the established connection must carry the saved password, not only the test");
            Assert.That(result.Profile.ProtectedPassword, Is.Null, "the protected value is not handed back to the UI");
            Assert.That(_repository.MarkedUsed.Count, Is.EqualTo(2));
        }

        [Test]
        public void Switching_to_a_profile_without_a_saved_password_asks_for_it()
        {
            ConnectionRequest request = SqlRequest();
            request.RememberPassword = false;
            _service.MakeConnectionAsync(request, CancellationToken.None).GetAwaiter().GetResult();
            int calls = _probe.ConnectionStrings.Count;

            MakeConnectionResult result = _service.ConnectProfileAsync(_repository.Profiles.Keys.Single(), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.PasswordRequired, Is.True);
            Assert.That(_probe.ConnectionStrings.Count, Is.EqualTo(calls));
        }

        [Test]
        public void Production_environment_or_name_is_flagged_on_the_connection_and_session()
        {
            ConnectionRequest request = SqlRequest(database: "RecruitmentDB_Prod");

            MakeConnectionResult result = _service.MakeConnectionAsync(request, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Connection.IsProduction, Is.True);
            Assert.That(result.Connection.Production.MatchedPattern, Is.EqualTo("prod"));
            Assert.That(_session.GetSnapshot().IsProductionDatabase, Is.True);
            Assert.That(_audit.Entries.Last(), Does.Contain("PRODUCTION"));
        }

        [Test]
        public void Disconnect_clears_the_active_connection_and_session()
        {
            _service.MakeConnectionAsync(SqlRequest(), CancellationToken.None).GetAwaiter().GetResult();

            _service.Disconnect();

            Assert.That(_active.IsConnected, Is.False);
            SessionState session = _session.GetSnapshot();
            Assert.That(session.IsConnected, Is.False);
            Assert.That(session.DatabaseName, Is.Null);
            Assert.Throws<InvalidOperationException>(() => _active.BuildConnectionString(ConnectionPurpose.Work));
        }

        [Test]
        public void Audit_entries_never_contain_the_password()
        {
            _service.TestConnectionAsync(SqlRequest(), CancellationToken.None).GetAwaiter().GetResult();
            _service.MakeConnectionAsync(SqlRequest(), CancellationToken.None).GetAwaiter().GetResult();
            _probe.Behaviour = cs => FakeProbe.Failure(18456, "Login failed");
            _service.TestConnectionAsync(SqlRequest(), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(_audit.Entries.Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(_audit.Entries, Has.None.Contains(Password));
            Assert.That(_audit.Entries, Has.None.Contains("S3cr3t"));
        }

        [Test]
        public void List_databases_connects_to_master_without_pooling()
        {
            var result = _service.ListDatabasesAsync(SqlRequest(), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True);
            var builder = new SqlConnectionStringBuilder(_probe.ConnectionStrings.Single());
            Assert.That(builder.InitialCatalog, Is.EqualTo("master"));
            Assert.That(builder.Pooling, Is.False);
        }

        [Test]
        public void Connection_string_description_hides_the_password()
        {
            string description = _service.DescribeConnectionString(SqlRequest().Settings);

            Assert.That(description, Does.Contain("User ID=app_user"));
            Assert.That(description, Does.Contain("******"));
            Assert.That(description, Does.Not.Contain("S3cr3t"));
        }

        [Test]
        public void Viewer_connects_for_the_session_without_saving_a_profile()
        {
            _authorization.Role = AppRole.Viewer;

            MakeConnectionResult result = _service.MakeConnectionAsync(SqlRequest(), CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(result.ProfileSaved, Is.False);
            Assert.That(result.ProfileWarning, Does.Contain("this session only"));
            Assert.That(_repository.Profiles, Is.Empty);
            Assert.That(_active.IsConnected, Is.True);
        }

        [Test]
        public void Without_a_role_nothing_connects_and_profiles_cannot_be_deleted()
        {
            _authorization.Role = AppRole.None;

            ConnectionTestResult test = _service.TestConnectionAsync(SqlRequest(), CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(test.Succeeded, Is.False);
            Assert.That(_probe.ConnectionStrings, Is.Empty);

            _authorization.Role = AppRole.Viewer;
            OperationResult deleted = _service.DeleteProfileAsync(1, CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(deleted.Succeeded, Is.False);
            Assert.That(_authorization.Denials, Has.Count.EqualTo(2));
        }

    }
}
