using System;
using System.Linq;
using System.Threading;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Tests.Fakes;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public sealed class AuthorizationServiceTests
    {
        private FakeSecurityRepository _repository;
        private FakeAppDatabase _appDatabase;
        private FakeCurrentUser _user;
        private FakeAudit _audit;
        private FixedClock _clock;
        private AppSettings _settings;

        [SetUp]
        public void SetUp()
        {
            _repository = new FakeSecurityRepository();
            _appDatabase = new FakeAppDatabase();
            _user = new FakeCurrentUser { GroupNames = new[] { @"CONTOSO\Domain Users", @"CONTOSO\DBAs" } };
            _audit = new FakeAudit();
            _clock = new FixedClock(new DateTime(2026, 12, 4, 9, 0, 0, DateTimeKind.Utc));
            _settings = new AppSettings { OfflineRole = "Developer" };
            Assign(@"CONTOSO\admin", PrincipalType.User, AppRole.Administrator);
        }

        private AuthorizationService Create()
        {
            return new AuthorizationService(_repository, _appDatabase, _user, _audit, _clock, new NullLogger(), _settings);
        }

        private void Assign(string principal, PrincipalType type, AppRole role)
        {
            _repository.Assignments.Add(new RoleAssignment { AppUserRoleId = _repository.Assignments.Count + 1, PrincipalName = principal, PrincipalType = type, Role = role });
        }

        private static UserAccess Refresh(AuthorizationService service)
        {
            return service.RefreshAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        [Test]
        public void Before_the_first_refresh_nothing_is_allowed()
        {
            AuthorizationService service = Create();

            Assert.That(service.Current.Source, Is.EqualTo(AccessSource.Pending));
            Assert.That(RolePermissions.All.Any(service.Has), Is.False);
            Assert.That(service.DescribeDenial(AppPermission.ViewReports), Does.Contain("being checked"));
        }

        [Test]
        public void The_highest_assignment_of_the_user_or_its_groups_wins()
        {
            Assign(@"CONTOSO\tester", PrincipalType.User, AppRole.Developer);
            Assign(@"CONTOSO\DBAs", PrincipalType.Group, AppRole.Dba);
            Assign(@"CONTOSO\Auditors", PrincipalType.Group, AppRole.Administrator);

            UserAccess access = Refresh(Create());

            Assert.That(access.Role, Is.EqualTo(AppRole.Dba));
            Assert.That(access.Source, Is.EqualTo(AccessSource.GroupAssignment));
            Assert.That(access.MatchedPrincipal, Is.EqualTo(@"CONTOSO\DBAs"));
            Assert.That(access.Describe(), Does.Contain(@"Windows group CONTOSO\DBAs"));
            Assert.That(_repository.LastClientUser, Is.EqualTo(@"CONTOSO\tester"));
            Assert.That(_repository.LastClientGroups, Does.Contain(@"CONTOSO\DBAs"));
        }

        [Test]
        public void Without_an_assignment_the_policy_default_role_applies()
        {
            AuthorizationService service = Create();
            Assert.That(Refresh(service).Role, Is.EqualTo(AppRole.Viewer));
            Assert.That(service.Current.Source, Is.EqualTo(AccessSource.DefaultRole));
            Assert.That(service.Has(AppPermission.ExportReports), Is.True);
            Assert.That(service.Has(AppPermission.ExecuteScripts), Is.False);

            _repository.Settings["Security.DefaultRole"] = "Developer";
            Assert.That(Refresh(service).Role, Is.EqualTo(AppRole.Developer));
        }

        [Test]
        public void Without_any_administrator_everyone_is_administrator_with_a_warning()
        {
            _repository.Assignments.Clear();
            Assign(@"CONTOSO\someone", PrincipalType.User, AppRole.Viewer);

            UserAccess access = Refresh(Create());

            Assert.That(access.Role, Is.EqualTo(AppRole.Administrator));
            Assert.That(access.Source, Is.EqualTo(AccessSource.RolesNotConfigured));
            Assert.That(access.Has(AppPermission.ManageRoles), Is.True);
            Assert.That(access.Describe(), Does.Contain("no Administrator is assigned"));
        }

        [Test]
        public void Offline_access_uses_the_offline_role_but_never_more_than_developer()
        {
            _appDatabase.IsConfigured = false;
            _settings.OfflineRole = "Administrator";

            UserAccess access = Refresh(Create());

            Assert.That(access.Source, Is.EqualTo(AccessSource.Offline));
            Assert.That(access.EffectiveRole, Is.EqualTo(AppRole.Developer));
            Assert.That(access.Has(AppPermission.ExecuteScripts), Is.True);
            Assert.That(access.Has(AppPermission.RestoreDatabase), Is.False);
            Assert.That(access.Has(AppPermission.ProductionOperations), Is.False);
            Assert.That(access.Has(AppPermission.ManageSettings), Is.False);
            Assert.That(access.RoleText, Is.EqualTo("Developer (offline)"));
            Assert.That(_repository.ResolveCalls, Is.EqualTo(0));
        }

        [Test]
        public void An_unavailable_database_or_an_old_schema_gives_offline_access()
        {
            _repository.Failure = new TimeoutException("Connection timed out");
            _settings.OfflineRole = "Viewer";

            UserAccess access = Refresh(Create());

            Assert.That(access.Source, Is.EqualTo(AccessSource.Offline));
            Assert.That(access.EffectiveRole, Is.EqualTo(AppRole.Viewer));
            Assert.That(access.Message, Does.Contain("unavailable").And.Contain("Connection timed out"));
        }

        [Test]
        public void Denials_explain_the_needed_role_and_are_audited()
        {
            AuthorizationService service = Create();
            Refresh(service);

            string refusal = service.AuthorizeAsync(AppPermission.ExecuteScripts, "TargetDb", CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(refusal, Does.Contain("execute SQL scripts").And.Contain("Developer role").And.Contain("Your role is Viewer"));
            Assert.That(_audit.Entries.Single(), Does.StartWith("Security/AccessDenied/Failure: ExecuteScripts (TargetDb)"));
            Assert.That(service.AuthorizeAsync(AppPermission.ViewReports, null, CancellationToken.None).GetAwaiter().GetResult(), Is.Null);
            Assert.That(_audit.Entries, Has.Count.EqualTo(1), "allowed operations are not audited as denials");
        }

        [Test]
        public void Authorize_resolves_the_role_first_and_again_when_it_is_old()
        {
            Assign(@"CONTOSO\tester", PrincipalType.User, AppRole.Developer);
            AuthorizationService service = Create();

            Assert.That(service.AuthorizeAsync(AppPermission.ExecuteScripts, null, CancellationToken.None).GetAwaiter().GetResult(), Is.Null);
            Assert.That(_repository.ResolveCalls, Is.EqualTo(1));

            // An Administrator lowers the role: the running application notices after MaxAge.
            _repository.Assignments.Single(a => a.PrincipalName == @"CONTOSO\tester").Role = AppRole.Viewer;
            Assert.That(service.AuthorizeAsync(AppPermission.ExecuteScripts, null, CancellationToken.None).GetAwaiter().GetResult(), Is.Null);
            Assert.That(_repository.ResolveCalls, Is.EqualTo(1), "still cached");

            _clock.UtcNow = _clock.UtcNow.Add(AuthorizationService.MaxAge).AddSeconds(1);
            Assert.That(service.AuthorizeAsync(AppPermission.ExecuteScripts, null, CancellationToken.None).GetAwaiter().GetResult(), Is.Not.Null);
            Assert.That(_repository.ResolveCalls, Is.EqualTo(2));
        }

        [Test]
        public void Production_operations_need_dba_and_the_policy()
        {
            Assign(@"CONTOSO\tester", PrincipalType.User, AppRole.Developer);
            AuthorizationService service = Create();
            Refresh(service);
            Assert.That(service.AuthorizeProductionAsync(ProductionOperation.Backup, "SalesProd", CancellationToken.None).GetAwaiter().GetResult(),
                Does.Contain("DBA role").And.Contain("production database SalesProd"));

            _repository.Assignments.Single(a => a.PrincipalName == @"CONTOSO\tester").Role = AppRole.Dba;
            Refresh(service);
            Assert.That(service.AuthorizeProductionAsync(ProductionOperation.Backup, "SalesProd", CancellationToken.None).GetAwaiter().GetResult(), Is.Null);
            Assert.That(service.AuthorizeProductionAsync(ProductionOperation.ScriptExecution, "SalesProd", CancellationToken.None).GetAwaiter().GetResult(), Is.Null);
            Assert.That(service.AuthorizeProductionAsync(ProductionOperation.ReplaceDatabase, "SalesProd", CancellationToken.None).GetAwaiter().GetResult(),
                Does.Contain("security policy"), "replacing production is off by default");

            _repository.Settings["Security.AllowRestoreOverProduction"] = "true";
            _repository.Settings["Security.AllowProductionScriptExecution"] = "false";
            Refresh(service);
            Assert.That(service.AuthorizeProductionAsync(ProductionOperation.ReplaceDatabase, "SalesProd", CancellationToken.None).GetAwaiter().GetResult(), Is.Null);
            Assert.That(service.AuthorizeProductionAsync(ProductionOperation.ScriptExecution, "SalesProd", CancellationToken.None).GetAwaiter().GetResult(),
                Does.Contain("does not allow script execution"));
        }

        [Test]
        public void Changed_is_raised_after_each_refresh()
        {
            AuthorizationService service = Create();
            int raised = 0;
            service.Changed += (sender, e) => raised++;

            Refresh(service);
            Refresh(service);

            Assert.That(raised, Is.EqualTo(2));
        }
    }

    [TestFixture]
    public sealed class SecurityPolicyTests
    {
        [Test]
        public void Missing_and_invalid_values_fall_back_to_the_safe_defaults()
        {
            SecurityPolicy policy = SecurityPolicy.FromSettings(new[]
            {
                new AppSettingRecord { Key = "Security.DefaultRole", Value = "Superuser" },
                new AppSettingRecord { Key = "Security.AllowRestoreOverProduction", Value = "yes" },
                new AppSettingRecord { Key = "AuditRetentionDays", Value = "5" }
            });

            Assert.That(policy.DefaultRole, Is.EqualTo(AppRole.Viewer));
            Assert.That(policy.AllowRestoreOverProduction, Is.False);
            Assert.That(policy.RequireBackupBeforeProductionExecution, Is.True);
            Assert.That(policy.AuditRetentionDays, Is.EqualTo(365));
        }

        [Test]
        public void Values_round_trip_through_the_settings()
        {
            var policy = new SecurityPolicy
            {
                DefaultRole = AppRole.Developer, AllowProductionScriptExecution = false, RequireBackupBeforeProductionExecution = false,
                AllowRestoreOverProduction = true, AllowProductionTesting = false, AuditRetentionDays = 90
            };

            SecurityPolicy copy = SecurityPolicy.FromSettings(policy.ToSettings().Select(s => new AppSettingRecord { Key = s.Key, Value = s.Value }));

            Assert.That(copy.DefaultRole, Is.EqualTo(AppRole.Developer));
            Assert.That(copy.AllowProductionScriptExecution, Is.False);
            Assert.That(copy.RequireBackupBeforeProductionExecution, Is.False);
            Assert.That(copy.AllowRestoreOverProduction, Is.True);
            Assert.That(copy.AllowProductionTesting, Is.False);
            Assert.That(copy.AuditRetentionDays, Is.EqualTo(90));
            Assert.That(policy.ToSettings().Single(s => s.Key == "Security.DefaultRole").Value, Is.EqualTo("Developer"));
        }
    }
}
