using System.Collections.Generic;
using System.Linq;
using System.Threading;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Business.Validators;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Tests.Fakes;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public sealed class SecurityAdministrationServiceTests
    {
        private FakeSecurityRepository _repository;
        private FakeAuthorization _authorization;
        private FakeAppDatabase _appDatabase;
        private AppSettings _settings;
        private SecurityAdministrationService _service;

        [SetUp]
        public void SetUp()
        {
            _repository = new FakeSecurityRepository();
            _authorization = new FakeAuthorization();
            _appDatabase = new FakeAppDatabase();
            _settings = new AppSettings
            {
                AppDatabaseConnectionString = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=DatabaseBackupRestoreTool;Integrated Security=True",
                ProductionNamePatterns = new[] { "prod" },
                OfflineRole = "Developer"
            };
            _service = new SecurityAdministrationService(_repository, _authorization, _appDatabase, new FakeAppDatabaseStatus(), new FakeCurrentUser(),
                new FakeSecretProtector(), SensitiveDataMasker.Instance, _settings, new NullLogger());
        }

        private static RoleAssignment Assignment(string name, PrincipalType type = PrincipalType.User, AppRole role = AppRole.Developer)
        {
            return new RoleAssignment { PrincipalName = name, PrincipalType = type, Role = role };
        }

        [TestCase(@"CONTOSO\jsmith", PrincipalType.User, true, false)]
        [TestCase(@"CONTOSO\DBAs", PrincipalType.Group, true, false)]
        [TestCase("jsmith", PrincipalType.User, true, true)]
        [TestCase("DBAs", PrincipalType.Group, false, false)]
        [TestCase(@"CONTOSO\*", PrincipalType.Group, false, false)]
        [TestCase(@"CONTOSO\a;b", PrincipalType.User, false, false)]
        [TestCase("  ", PrincipalType.User, false, false)]
        [TestCase(@"CONTOSO\", PrincipalType.Group, false, false)]
        public void Principal_names_are_validated(string name, PrincipalType type, bool valid, bool warning)
        {
            ValidationResult result = _service.ValidateAssignment(Assignment(name, type));

            Assert.That(result.IsValid, Is.EqualTo(valid), string.Join(" ", result.Errors));
            Assert.That(result.Warnings.Any(), Is.EqualTo(warning));
        }

        [Test]
        public void First_administrator_for_someone_else_warns_that_the_current_user_loses_full_access()
        {
            _authorization.Source = AccessSource.RolesNotConfigured;

            ValidationResult other = _service.ValidateAssignment(Assignment(@"CONTOSO\alice", role: AppRole.Administrator));
            ValidationResult self = _service.ValidateAssignment(Assignment(@"contoso\TESTER", role: AppRole.Administrator));
            ValidationResult ownGroup = _service.ValidateAssignment(Assignment(@"CONTOSO\Domain Users", PrincipalType.Group, AppRole.Administrator));
            ValidationResult developer = _service.ValidateAssignment(Assignment(@"CONTOSO\alice"));

            Assert.That(other.IsValid, Is.True);
            Assert.That(other.Warnings, Has.Some.Contains("first Administrator"));
            Assert.That(self.Warnings, Is.Empty);
            Assert.That(ownGroup.Warnings, Is.Empty);
            Assert.That(developer.Warnings, Is.Empty);

            _authorization.Source = AccessSource.UserAssignment;
            Assert.That(_service.ValidateAssignment(Assignment(@"CONTOSO\alice", role: AppRole.Administrator)).Warnings, Is.Empty, "only while no Administrator exists");
        }

        [Test]
        public void Only_administrators_change_roles()
        {
            _authorization.Role = AppRole.Dba;
            OperationResult<int> refused = _service.SaveAssignmentAsync(Assignment(@"CONTOSO\jsmith"), CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(refused.Succeeded, Is.False);
            Assert.That(_repository.Assignments, Is.Empty);
            Assert.That(_service.ListAssignmentsAsync(CancellationToken.None).GetAwaiter().GetResult().Succeeded, Is.True, "DBAs may see the assignments");

            _authorization.Role = AppRole.Administrator;
            OperationResult<int> saved = _service.SaveAssignmentAsync(Assignment(@" CONTOSO\jsmith "), CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(saved.Succeeded, Is.True, saved.Message);
            Assert.That(_repository.Assignments.Single().PrincipalName, Is.EqualTo(@"CONTOSO\jsmith"), "trimmed");

            Assert.That(_service.DeleteAssignmentAsync(_repository.Assignments.Single(), CancellationToken.None).GetAwaiter().GetResult().Succeeded, Is.True);
            Assert.That(_repository.Assignments, Is.Empty);
        }

        [Test]
        public void Developers_cannot_see_assignments_or_the_audit_log()
        {
            _authorization.Role = AppRole.Developer;

            Assert.That(_service.ListAssignmentsAsync(CancellationToken.None).GetAwaiter().GetResult().Succeeded, Is.False);
            Assert.That(_service.SearchAuditAsync(new AuditQuery(), CancellationToken.None).GetAwaiter().GetResult().Succeeded, Is.False);
            Assert.That(_repository.LastAuditQuery, Is.Null);
        }

        [Test]
        public void Saving_the_policy_writes_only_changed_values()
        {
            foreach (KeyValuePair<string, string> value in SecurityPolicy.Defaults.ToSettings())
            {
                _repository.Settings[value.Key] = value.Value;
            }

            SecurityPolicy policy = SecurityPolicy.Defaults;
            policy.AllowRestoreOverProduction = true;
            policy.AuditRetentionDays = 400;
            OperationResult result = _service.SavePolicyAsync(policy, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(_repository.SavedKeys, Is.EquivalentTo(new[] { "Security.AllowRestoreOverProduction", "AuditRetentionDays" }));
            Assert.That(_repository.Settings["AuditRetentionDays"], Is.EqualTo("400"));
        }

        [Test]
        public void Invalid_policies_and_non_administrators_are_refused()
        {
            SecurityPolicy policy = SecurityPolicy.Defaults;
            policy.AuditRetentionDays = 10;
            Assert.That(_service.SavePolicyAsync(policy, CancellationToken.None).GetAwaiter().GetResult().Message, Does.Contain("between 30 and 3650"));

            _authorization.Role = AppRole.Dba;
            Assert.That(_service.SavePolicyAsync(SecurityPolicy.Defaults, CancellationToken.None).GetAwaiter().GetResult().Succeeded, Is.False);
            Assert.That(_service.PurgeAuditAsync(CancellationToken.None).GetAwaiter().GetResult().Succeeded, Is.False);
            Assert.That(_repository.SavedKeys, Is.Empty);
        }

        [Test]
        public void Purge_uses_the_policy_retention()
        {
            _authorization.CurrentPolicy.AuditRetentionDays = 180;

            OperationResult<int> result = _service.PurgeAuditAsync(CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True);
            Assert.That(_repository.LastPurgeDays, Is.EqualTo(180));
            Assert.That(result.Message, Does.Contain("7 audit entries older than 180 days"));
        }

        [Test]
        public void Without_the_application_database_nothing_can_be_administered()
        {
            _appDatabase.IsConfigured = false;

            Assert.That(_service.IsAvailable, Is.False);
            Assert.That(_service.GetPolicyAsync(CancellationToken.None).GetAwaiter().GetResult().Message, Does.Contain("not configured"));
            Assert.That(_service.SaveAssignmentAsync(Assignment(@"CONTOSO\x"), CancellationToken.None).GetAwaiter().GetResult().Message, Does.Contain("not configured"));
        }

        [Test]
        public void The_self_check_flags_plain_text_passwords_and_missing_administrators()
        {
            _settings.AppDatabaseConnectionString = "Data Source=SQL01;Initial Catalog=Tool;User ID=tool;Password=Secret123;Encrypt=False";
            _authorization.Source = AccessSource.RolesNotConfigured;

            IReadOnlyList<SecurityCheckResult> checks = _service.RunSecurityChecksAsync(CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(checks.Single(c => c.Title == "Application database credentials").Status, Is.EqualTo(SecurityCheckStatus.Fail));
            Assert.That(checks.Single(c => c.Title == "Application database encryption").Status, Is.EqualTo(SecurityCheckStatus.Warning));
            Assert.That(checks.Single(c => c.Title == "Role assignments").Status, Is.EqualTo(SecurityCheckStatus.Warning));
            Assert.That(checks.Single(c => c.Title == "Secret masking in logs").Status, Is.EqualTo(SecurityCheckStatus.Pass));
            Assert.That(checks.Any(c => (c.Detail ?? string.Empty).Contains("Secret123")), Is.False, "no check shows the password");
        }

        [Test]
        public void The_self_check_passes_a_windows_authenticated_local_setup()
        {
            IReadOnlyList<SecurityCheckResult> checks = _service.RunSecurityChecksAsync(CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(checks.Single(c => c.Title == "Application database credentials").Status, Is.EqualTo(SecurityCheckStatus.Pass));
            Assert.That(checks.Single(c => c.Title == "Application database schema").Status, Is.EqualTo(SecurityCheckStatus.Pass));
            Assert.That(checks.Single(c => c.Title == "Production restore").Status, Is.EqualTo(SecurityCheckStatus.Pass));
            Assert.That(checks.Single(c => c.Title == "Production execution").Status, Is.EqualTo(SecurityCheckStatus.Pass));
            Assert.That(checks.Single(c => c.Title == "Password and token encryption").Status, Is.EqualTo(SecurityCheckStatus.Pass));
        }

        [Test]
        public void The_configuration_summary_never_contains_the_password()
        {
            _settings.AppDatabaseConnectionString = "Data Source=SQL01;Initial Catalog=Tool;User ID=tool;Password=Secret123";

            ConfigurationSummary summary = _service.GetConfigurationSummary();

            Assert.That(summary.Items.Any(i => i.Value.Contains("Secret123")), Is.False);
            Assert.That(summary.Items.Single(i => i.Key == "Application database").Value, Does.Contain("SQL Server authentication"));
        }
    }

    [TestFixture]
    public sealed class SecurityModelTests
    {
        [Test]
        public void Higher_roles_include_all_permissions_of_lower_roles()
        {
            AppRole[] roles = { AppRole.Viewer, AppRole.Developer, AppRole.Dba, AppRole.Administrator };
            for (int i = 1; i < roles.Length; i++)
            {
                Assert.That(RolePermissions.For(roles[i]), Is.SupersetOf(RolePermissions.For(roles[i - 1])));
            }

            Assert.That(RolePermissions.For(AppRole.None), Is.Empty);
            Assert.That(RolePermissions.For(AppRole.Administrator), Is.EquivalentTo(RolePermissions.All));
        }

        [TestCase(AppPermission.ExportReports, AppRole.Viewer)]
        [TestCase(AppPermission.ExecuteScripts, AppRole.Developer)]
        [TestCase(AppPermission.CreateBackup, AppRole.Developer)]
        [TestCase(AppPermission.RestoreDatabase, AppRole.Dba)]
        [TestCase(AppPermission.ProductionOperations, AppRole.Dba)]
        [TestCase(AppPermission.ManageRoles, AppRole.Administrator)]
        public void Matrix(AppPermission permission, AppRole minimum)
        {
            Assert.That(RolePermissions.MinimumRole(permission), Is.EqualTo(minimum));
            Assert.That(RolePermissions.Has(minimum - 1, permission), Is.False);
        }

        [TestCase("dba", true, AppRole.Dba)]
        [TestCase(" Administrator ", true, AppRole.Administrator)]
        [TestCase("None", false, AppRole.None)]
        [TestCase("root", false, AppRole.None)]
        [TestCase(null, false, AppRole.None)]
        public void Role_names_parse(string name, bool ok, AppRole role)
        {
            AppRole parsed;
            Assert.That(AppRoleNames.TryParse(name, out parsed), Is.EqualTo(ok));
            Assert.That(parsed, Is.EqualTo(role));
        }

        [TestCase(@"Data Source=(localdb)\MSSQLLocalDB;Integrated Security=True;Encrypt=False", true, false, true, false)]
        [TestCase("Server=tcp:sql01.contoso.com,1433;Database=Tool;User ID=u;Password=p;Encrypt=True", false, true, false, true)]
        [TestCase("Server=.;Trusted_Connection=Yes", true, false, true, true)]
        [TestCase("Server=SQL01;Database=Tool;Integrated Security=SSPI;Encrypt=Optional", true, false, false, false)]
        public void Connection_strings_are_inspected(string connectionString, bool integrated, bool password, bool local, bool encrypted)
        {
            ConnectionStringFacts facts = ConnectionStringInspector.Inspect(connectionString);

            Assert.That(facts.IsValid, Is.True);
            Assert.That(facts.UsesIntegratedSecurity, Is.EqualTo(integrated));
            Assert.That(facts.HasPassword, Is.EqualTo(password));
            Assert.That(facts.IsLocalServer, Is.EqualTo(local));
            Assert.That(facts.IsEncrypted, Is.EqualTo(encrypted));
        }

        [Test]
        public void Offline_access_never_exceeds_developer()
        {
            var access = new UserAccess { Role = AppRole.Administrator, Source = AccessSource.Offline };

            Assert.That(access.EffectiveRole, Is.EqualTo(AppRole.Developer));
            Assert.That(access.Has(AppPermission.ManageRoles), Is.False);
            Assert.That(new UserAccess { Role = AppRole.Administrator, Source = AccessSource.UserAssignment }.Has(AppPermission.ManageRoles), Is.True);
        }
    }
}
