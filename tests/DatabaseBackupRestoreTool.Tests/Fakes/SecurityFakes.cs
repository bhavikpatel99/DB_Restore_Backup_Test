using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.Repositories;

namespace DatabaseBackupRestoreTool.Tests.Fakes
{
    /// <summary>Authorization with a settable role (Administrator by default) and policy; records refusals.</summary>
    internal sealed class FakeAuthorization : IAuthorizationService
    {
        public FakeAuthorization(AppRole role = AppRole.Administrator)
        {
            Role = role;
        }

        public event EventHandler Changed;

        public AppRole Role { get; set; }
        public AccessSource Source { get; set; } = AccessSource.UserAssignment;
        public SecurityPolicy CurrentPolicy { get; set; } = SecurityPolicy.Defaults;
        public List<string> Denials { get; } = new List<string>();

        public UserAccess Current => new UserAccess { UserName = @"CONTOSO\tester", Role = Role, Source = Source, ResolvedUtc = DateTime.UtcNow };

        public SecurityPolicy Policy => CurrentPolicy.Clone();

        public bool Has(AppPermission permission)
        {
            return Current.Has(permission);
        }

        public Task<UserAccess> RefreshAsync(CancellationToken cancellationToken)
        {
            Changed?.Invoke(this, EventArgs.Empty);
            return Task.FromResult(Current);
        }

        public Task<string> AuthorizeAsync(AppPermission permission, string target, CancellationToken cancellationToken)
        {
            return Task.FromResult(Has(permission) ? null : Deny("Your role " + Role + " cannot " + RolePermissions.Describe(permission) + "."));
        }

        public Task<string> AuthorizeProductionAsync(ProductionOperation operation, string databaseName, CancellationToken cancellationToken)
        {
            if (!Has(AppPermission.ProductionOperations))
            {
                return Task.FromResult(Deny("Production " + operation + " on " + databaseName + " needs the DBA role."));
            }

            bool allowed = operation == ProductionOperation.ScriptExecution || operation == ProductionOperation.DataImport || operation == ProductionOperation.QueryChange || operation == ProductionOperation.TableDataChange ? CurrentPolicy.AllowProductionScriptExecution
                : operation == ProductionOperation.ReplaceDatabase ? CurrentPolicy.AllowRestoreOverProduction
                : operation == ProductionOperation.Testing ? CurrentPolicy.AllowProductionTesting
                : true;
            return Task.FromResult(allowed ? null : Deny("The security policy does not allow production " + operation + " on " + databaseName + "."));
        }

        public string DescribeDenial(AppPermission permission)
        {
            return Has(permission) ? null : "Your role " + Role + " cannot " + RolePermissions.Describe(permission) + ".";
        }

        private string Deny(string message)
        {
            Denials.Add(message);
            return message;
        }
    }

    /// <summary>In-memory dbo.AppUserRole / dbo.AppSetting / dbo.AuditLog with the procedures' rules.</summary>
    internal sealed class FakeSecurityRepository : ISecurityRepository
    {
        public List<RoleAssignment> Assignments { get; } = new List<RoleAssignment>();
        public Dictionary<string, string> Settings { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public List<AuditEntry> Audit { get; } = new List<AuditEntry>();
        public List<string> SavedKeys { get; } = new List<string>();
        public bool VerifiedIdentity { get; set; }
        public Exception Failure { get; set; }
        public int ResolveCalls { get; private set; }
        public string LastClientUser { get; private set; }
        public IReadOnlyList<string> LastClientGroups { get; private set; }
        public AuditQuery LastAuditQuery { get; private set; }
        public int LastPurgeDays { get; private set; }

        public Task<RoleResolution> ResolveRoleAsync(string userName, IEnumerable<string> groupNames, CancellationToken cancellationToken)
        {
            ResolveCalls++;
            ThrowIfFailing();
            LastClientUser = userName;
            LastClientGroups = (groupNames ?? Enumerable.Empty<string>()).ToList();
            var groups = new HashSet<string>(LastClientGroups, StringComparer.OrdinalIgnoreCase);
            AppRole defaultRole;
            string raw;
            return Task.FromResult(new RoleResolution
            {
                Matches = Assignments.Where(a => a.PrincipalType == PrincipalType.User
                        ? string.Equals(a.PrincipalName, userName, StringComparison.OrdinalIgnoreCase)
                        : groups.Contains(a.PrincipalName))
                    .OrderByDescending(a => a.Role).ToList(),
                EffectiveUserName = userName,
                IsVerifiedIdentity = VerifiedIdentity,
                AdministratorCount = Assignments.Count(a => a.Role == AppRole.Administrator),
                AssignmentCount = Assignments.Count,
                DefaultRole = Settings.TryGetValue("Security.DefaultRole", out raw) && AppRoleNames.TryParse(raw, out defaultRole) ? defaultRole : AppRole.Viewer
            });
        }

        public Task<IReadOnlyList<RoleAssignment>> ListAssignmentsAsync(CancellationToken cancellationToken)
        {
            ThrowIfFailing();
            return Task.FromResult<IReadOnlyList<RoleAssignment>>(Assignments.ToList());
        }

        public Task<int> SaveAssignmentAsync(RoleAssignment assignment, string changedBy, string machineName, CancellationToken cancellationToken)
        {
            ThrowIfFailing();
            RoleAssignment existing = Assignments.FirstOrDefault(a => string.Equals(a.PrincipalName, assignment.PrincipalName, StringComparison.OrdinalIgnoreCase));
            if (existing != null && existing.Role == AppRole.Administrator && assignment.Role != AppRole.Administrator
                && Assignments.Count(a => a.Role == AppRole.Administrator) == 1)
            {
                throw new InvalidOperationException("This is the last Administrator assignment.");
            }

            if (existing == null)
            {
                existing = new RoleAssignment { AppUserRoleId = Assignments.Count + 1, PrincipalName = assignment.PrincipalName };
                Assignments.Add(existing);
            }

            existing.PrincipalType = assignment.PrincipalType;
            existing.Role = assignment.Role;
            existing.Notes = assignment.Notes;
            existing.GrantedBy = changedBy;
            return Task.FromResult(existing.AppUserRoleId);
        }

        public Task DeleteAssignmentAsync(int appUserRoleId, string changedBy, string machineName, CancellationToken cancellationToken)
        {
            ThrowIfFailing();
            Assignments.RemoveAll(a => a.AppUserRoleId == appUserRoleId);
            return Task.FromResult(0);
        }

        public Task<IReadOnlyList<AppSettingRecord>> GetSettingsAsync(CancellationToken cancellationToken)
        {
            ThrowIfFailing();
            return Task.FromResult<IReadOnlyList<AppSettingRecord>>(Settings.Select(s => new AppSettingRecord { Key = s.Key, Value = s.Value }).ToList());
        }

        public Task SaveSettingAsync(string key, string value, string updatedBy, string machineName, CancellationToken cancellationToken)
        {
            ThrowIfFailing();
            Settings[key] = value;
            SavedKeys.Add(key);
            return Task.FromResult(0);
        }

        public Task<IReadOnlyList<AuditEntry>> SearchAuditAsync(AuditQuery query, CancellationToken cancellationToken)
        {
            ThrowIfFailing();
            LastAuditQuery = query;
            return Task.FromResult<IReadOnlyList<AuditEntry>>(Audit.ToList());
        }

        public Task<int> PurgeAuditAsync(int olderThanDays, string purgedBy, string machineName, CancellationToken cancellationToken)
        {
            ThrowIfFailing();
            LastPurgeDays = olderThanDays;
            return Task.FromResult(7);
        }

        private void ThrowIfFailing()
        {
            if (Failure != null)
            {
                throw Failure;
            }
        }
    }

    internal static class TestProduction
    {
        public static ProductionDetector Detector => new ProductionDetector(new AppSettings { ProductionNamePatterns = new[] { "prod", "prd", "live", "production" } });
    }
}

namespace DatabaseBackupRestoreTool.Tests.Fakes
{
    internal sealed class FakeAppDatabaseStatus : IApplicationDatabaseRepository
    {
        public AppDatabaseStatus Status { get; set; } = new AppDatabaseStatus
        {
            State = AppDatabaseState.Ready, Target = "fake / tool", SchemaVersion = DatabaseBackupRestoreTool.Common.Constants.AppConstants.ExpectedAppDatabaseSchemaVersion
        };

        public Task<AppDatabaseStatus> GetStatusAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(Status);
        }
    }
}
