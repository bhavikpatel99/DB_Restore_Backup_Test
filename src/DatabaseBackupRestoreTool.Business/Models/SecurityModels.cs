using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;

namespace DatabaseBackupRestoreTool.Business.Models
{
    /// <summary>Where the user's role came from.</summary>
    public enum AccessSource
    {
        /// <summary>Not resolved yet (start-up).</summary>
        Pending,

        /// <summary>Assigned to the user's Windows account.</summary>
        UserAssignment,

        /// <summary>Assigned to one of the user's Windows groups.</summary>
        GroupAssignment,

        /// <summary>No assignment: the policy's default role.</summary>
        DefaultRole,

        /// <summary>No Administrator is assigned yet: everyone is Administrator until one is.</summary>
        RolesNotConfigured,

        /// <summary>The application database is not configured or unavailable: the offline role, at most Developer.</summary>
        Offline
    }

    /// <summary>The current user's role and what it allows.</summary>
    public sealed class UserAccess
    {
        /// <summary>Highest role used while the roles cannot be read from the application database.</summary>
        public const AppRole MaximumOfflineRole = AppRole.Developer;

        public string UserName { get; set; }
        public AppRole Role { get; set; }
        public AccessSource Source { get; set; }

        /// <summary>The account or group whose assignment gave the role (assignments only).</summary>
        public string MatchedPrincipal { get; set; }

        /// <summary>SQL Server verified the Windows identity and groups (Windows authentication to the application database).</summary>
        public bool IsVerifiedIdentity { get; set; }

        public DateTime ResolvedUtc { get; set; }

        /// <summary>Explanation for the Offline and RolesNotConfigured sources.</summary>
        public string Message { get; set; }

        /// <summary>The role actually applied: offline access never exceeds <see cref="MaximumOfflineRole"/>.</summary>
        public AppRole EffectiveRole
        {
            get
            {
                if (Source == AccessSource.Pending)
                {
                    return AppRole.None;
                }

                return Source == AccessSource.Offline && Role > MaximumOfflineRole ? MaximumOfflineRole : Role;
            }
        }

        public bool Has(AppPermission permission)
        {
            return RolePermissions.Has(EffectiveRole, permission);
        }

        public IReadOnlyList<AppPermission> Permissions => RolePermissions.For(EffectiveRole);

        /// <summary>"DBA", "Developer (offline)" ...</summary>
        public string RoleText => Source == AccessSource.Pending ? "Checking access..." : AppRoleNames.ToName(EffectiveRole) + (Source == AccessSource.Offline ? " (offline)" : string.Empty);

        /// <summary>One line explaining the role, e.g. "DBA through the group CONTOSO\DBAs".</summary>
        public string Describe()
        {
            string role = AppRoleNames.ToName(EffectiveRole);
            switch (Source)
            {
                case AccessSource.Pending:
                    return "Your access is being checked.";
                case AccessSource.UserAssignment:
                    return role + ", assigned to your Windows account " + MatchedPrincipal + ".";
                case AccessSource.GroupAssignment:
                    return role + " through the Windows group " + MatchedPrincipal + ".";
                case AccessSource.DefaultRole:
                    return role + ": the default role of users without an assignment.";
                case AccessSource.RolesNotConfigured:
                    return role + ": no Administrator is assigned yet, so every user has full access. Assign one on the Settings page.";
                default:
                    return role + " (offline): " + (Message ?? "the roles cannot be read from the application database.");
            }
        }

        public static UserAccess Pending(string userName)
        {
            return new UserAccess { UserName = userName, Role = AppRole.None, Source = AccessSource.Pending };
        }
    }

    /// <summary>Operations on production databases that the security policy controls.</summary>
    public enum ProductionOperation
    {
        ScriptExecution,
        Backup,

        /// <summary>A restore that creates a new database whose name looks like production.</summary>
        Restore,

        /// <summary>A restore that replaces an existing production database.</summary>
        ReplaceDatabase,

        Testing,

        /// <summary>Importing data into a table of a production database (follows the script-execution policy).</summary>
        DataImport,

        /// <summary>Exporting data from a production database (DBA role; no policy switch, nothing is changed).</summary>
        DataExport,

        /// <summary>A read-only custom query on a production database (DBA role; no policy switch).</summary>
        Query,

        /// <summary>A custom query that can change a production database (follows the script-execution policy).</summary>
        QueryChange,

        /// <summary>Viewing or exporting table rows of a production database in the Database Explorer (DBA role; no policy switch).</summary>
        TableData,

        /// <summary>Saving row edits to a table of a production database (follows the script-execution policy).</summary>
        TableDataChange
    }

    /// <summary>Keys of the security policy in dbo.AppSetting.</summary>
    public static class SecuritySettingKeys
    {
        public const string DefaultRole = "Security.DefaultRole";
        public const string AllowProductionScriptExecution = "Security.AllowProductionScriptExecution";
        public const string RequireBackupBeforeProductionExecution = "Security.RequireBackupBeforeProductionExecution";
        public const string AllowRestoreOverProduction = "Security.AllowRestoreOverProduction";
        public const string AllowProductionTesting = "Security.AllowProductionTesting";
        public const string AuditRetentionDays = "AuditRetentionDays";
    }

    /// <summary>
    /// Shared security policy (dbo.AppSetting, changed by an Administrator on the Settings page). Missing or invalid
    /// values fall back to the defaults, which are the safe choices.
    /// </summary>
    public sealed class SecurityPolicy
    {
        public const int MinAuditRetentionDays = 30;
        public const int MaxAuditRetentionDays = 3650;

        public AppRole DefaultRole { get; set; } = AppRole.Viewer;

        /// <summary>False: scripts are never executed against production databases.</summary>
        public bool AllowProductionScriptExecution { get; set; } = true;

        /// <summary>True: execution on production always takes a verified backup first.</summary>
        public bool RequireBackupBeforeProductionExecution { get; set; } = true;

        /// <summary>True: a DBA may replace an existing production database with a restore.</summary>
        public bool AllowRestoreOverProduction { get; set; }

        /// <summary>False: no tests run against production databases.</summary>
        public bool AllowProductionTesting { get; set; } = true;

        public int AuditRetentionDays { get; set; } = 365;

        public static SecurityPolicy Defaults => new SecurityPolicy();

        public static SecurityPolicy FromSettings(IEnumerable<AppSettingRecord> settings)
        {
            var policy = new SecurityPolicy();
            Dictionary<string, string> values = (settings ?? Enumerable.Empty<AppSettingRecord>())
                .Where(s => s != null && s.Key != null)
                .GroupBy(s => s.Key, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First().Value, StringComparer.OrdinalIgnoreCase);

            string raw;
            AppRole role;
            if (values.TryGetValue(SecuritySettingKeys.DefaultRole, out raw) && AppRoleNames.TryParse(raw, out role))
            {
                policy.DefaultRole = role;
            }

            policy.AllowProductionScriptExecution = ReadBool(values, SecuritySettingKeys.AllowProductionScriptExecution, policy.AllowProductionScriptExecution);
            policy.RequireBackupBeforeProductionExecution = ReadBool(values, SecuritySettingKeys.RequireBackupBeforeProductionExecution, policy.RequireBackupBeforeProductionExecution);
            policy.AllowRestoreOverProduction = ReadBool(values, SecuritySettingKeys.AllowRestoreOverProduction, policy.AllowRestoreOverProduction);
            policy.AllowProductionTesting = ReadBool(values, SecuritySettingKeys.AllowProductionTesting, policy.AllowProductionTesting);

            int days;
            if (values.TryGetValue(SecuritySettingKeys.AuditRetentionDays, out raw)
                && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out days)
                && days >= MinAuditRetentionDays && days <= MaxAuditRetentionDays)
            {
                policy.AuditRetentionDays = days;
            }

            return policy;
        }

        /// <summary>The policy as dbo.AppSetting values (key order is stable).</summary>
        public IReadOnlyList<KeyValuePair<string, string>> ToSettings()
        {
            return new[]
            {
                new KeyValuePair<string, string>(SecuritySettingKeys.DefaultRole, AppRoleNames.ToName(DefaultRole)),
                new KeyValuePair<string, string>(SecuritySettingKeys.AllowProductionScriptExecution, Bool(AllowProductionScriptExecution)),
                new KeyValuePair<string, string>(SecuritySettingKeys.RequireBackupBeforeProductionExecution, Bool(RequireBackupBeforeProductionExecution)),
                new KeyValuePair<string, string>(SecuritySettingKeys.AllowRestoreOverProduction, Bool(AllowRestoreOverProduction)),
                new KeyValuePair<string, string>(SecuritySettingKeys.AllowProductionTesting, Bool(AllowProductionTesting)),
                new KeyValuePair<string, string>(SecuritySettingKeys.AuditRetentionDays, AuditRetentionDays.ToString(CultureInfo.InvariantCulture))
            };
        }

        public SecurityPolicy Clone()
        {
            return (SecurityPolicy)MemberwiseClone();
        }

        private static bool ReadBool(Dictionary<string, string> values, string key, bool defaultValue)
        {
            string raw;
            bool parsed;
            return values.TryGetValue(key, out raw) && bool.TryParse((raw ?? string.Empty).Trim(), out parsed) ? parsed : defaultValue;
        }

        private static string Bool(bool value)
        {
            return value ? "true" : "false";
        }
    }

    public enum SecurityCheckStatus
    {
        Pass,
        Information,
        Warning,
        Fail
    }

    /// <summary>One item of the security self-check on the Settings page.</summary>
    public sealed class SecurityCheckResult
    {
        public SecurityCheckResult(string title, SecurityCheckStatus status, string detail)
        {
            Title = title;
            Status = status;
            Detail = detail;
        }

        public string Title { get; }
        public SecurityCheckStatus Status { get; }
        public string Detail { get; }
    }

    /// <summary>The local configuration (App.config) as shown on the Settings page. Contains no secrets.</summary>
    public sealed class ConfigurationSummary
    {
        public IReadOnlyList<KeyValuePair<string, string>> Items { get; set; } = new KeyValuePair<string, string>[0];
        public string ConfigurationFile { get; set; }
    }
}
