using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Constants;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.Repositories;
using DatabaseBackupRestoreTool.Data.SqlServer;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>
    /// Resolves the user's role from the application database and checks permissions.
    /// <list type="bullet">
    /// <item>Assignments to the Windows account or one of its groups: the highest role wins.</item>
    /// <item>No assignment: the policy's default role (Viewer unless an Administrator changed it).</item>
    /// <item>No Administrator assigned at all: everyone is Administrator (so that one can be assigned), with a warning.</item>
    /// <item>Application database not configured or unavailable: the configured offline role, never above Developer, so
    /// restores, production operations and security settings always need the database.</item>
    /// </list>
    /// The role is re-read after <see cref="MaxAge"/> (offline: <see cref="OfflineRetry"/>), so changes made by an
    /// Administrator reach running applications.
    /// </summary>
    public sealed class AuthorizationService : IAuthorizationService
    {
        public static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(15);
        public static readonly TimeSpan OfflineRetry = TimeSpan.FromMinutes(1);

        /// <summary>SQL Server error 2812: the stored procedure does not exist (schema older than version 9).</summary>
        private const int ProcedureNotFound = 2812;

        private readonly ISecurityRepository _repository;
        private readonly IAppDatabaseConnectionFactory _appDatabase;
        private readonly ICurrentUserService _currentUser;
        private readonly IAuditService _audit;
        private readonly IClock _clock;
        private readonly IAppLogger _logger;
        private readonly AppRole _offlineRole;
        private readonly object _sync = new object();
        private UserAccess _current;
        private SecurityPolicy _policy = SecurityPolicy.Defaults;
        private Task<UserAccess> _refreshing;

        public AuthorizationService(
            ISecurityRepository repository,
            IAppDatabaseConnectionFactory appDatabase,
            ICurrentUserService currentUser,
            IAuditService audit,
            IClock clock,
            IAppLogger logger,
            AppSettings settings)
        {
            _repository = Guard.NotNull(repository, nameof(repository));
            _appDatabase = Guard.NotNull(appDatabase, nameof(appDatabase));
            _currentUser = Guard.NotNull(currentUser, nameof(currentUser));
            _audit = Guard.NotNull(audit, nameof(audit));
            _clock = Guard.NotNull(clock, nameof(clock));
            _logger = Guard.NotNull(logger, nameof(logger)).ForContext<AuthorizationService>();
            AppRole offline;
            _offlineRole = AppRoleNames.TryParse(Guard.NotNull(settings, nameof(settings)).OfflineRole, out offline) ? offline : AppRole.Developer;
            _current = UserAccess.Pending(_currentUser.UserName);
        }

        public event EventHandler Changed;

        public UserAccess Current
        {
            get
            {
                lock (_sync)
                {
                    return _current;
                }
            }
        }

        public SecurityPolicy Policy
        {
            get
            {
                lock (_sync)
                {
                    return _policy.Clone();
                }
            }
        }

        public bool Has(AppPermission permission)
        {
            return Current.Has(permission);
        }

        public Task<UserAccess> RefreshAsync(CancellationToken cancellationToken)
        {
            lock (_sync)
            {
                // One refresh at a time; concurrent callers share it.
                if (_refreshing == null || _refreshing.IsCompleted)
                {
                    _refreshing = Task.Run(() => ResolveAsync(CancellationToken.None));
                }

                return WaitAsync(_refreshing, cancellationToken);
            }
        }

        public async Task<string> AuthorizeAsync(AppPermission permission, string target, CancellationToken cancellationToken)
        {
            UserAccess access = await EnsureCurrentAsync(cancellationToken).ConfigureAwait(false);
            if (access.Has(permission))
            {
                return null;
            }

            string message = DescribeDenial(access, permission);
            await DenyAsync(access, permission.ToString(), target, message).ConfigureAwait(false);
            return message;
        }

        public async Task<string> AuthorizeProductionAsync(ProductionOperation operation, string databaseName, CancellationToken cancellationToken)
        {
            UserAccess access = await EnsureCurrentAsync(cancellationToken).ConfigureAwait(false);
            string what = Describe(operation) + " on the production database " + databaseName;
            string message;
            if (!access.Has(AppPermission.ProductionOperations))
            {
                message = Capitalize(what) + " needs the " + AppRoleNames.ToName(RolePermissions.MinimumRole(AppPermission.ProductionOperations))
                          + " role or higher. " + DescribeRole(access) + AskFor(access);
            }
            else
            {
                SecurityPolicy policy = Policy;
                bool allowed;
                switch (operation)
                {
                    case ProductionOperation.ScriptExecution:
                    case ProductionOperation.DataImport:
                    case ProductionOperation.QueryChange:
                    case ProductionOperation.TableDataChange:
                        allowed = policy.AllowProductionScriptExecution;
                        break;
                    case ProductionOperation.ReplaceDatabase:
                        allowed = policy.AllowRestoreOverProduction;
                        break;
                    case ProductionOperation.Testing:
                        allowed = policy.AllowProductionTesting;
                        break;
                    default:
                        allowed = true;
                        break;
                }

                if (allowed)
                {
                    return null;
                }

                message = "The security policy does not allow " + what + ". An Administrator can change this on the Settings page.";
            }

            await DenyAsync(access, "Production" + operation, databaseName, message).ConfigureAwait(false);
            return message;
        }

        public string DescribeDenial(AppPermission permission)
        {
            UserAccess access = Current;
            return access.Has(permission) ? null : DescribeDenial(access, permission);
        }

        // ------------------------------------------------------------------ resolution

        private async Task<UserAccess> EnsureCurrentAsync(CancellationToken cancellationToken)
        {
            UserAccess access = Current;
            TimeSpan age = _clock.UtcNow - access.ResolvedUtc;
            bool stale = access.Source == AccessSource.Pending
                         || age > (access.Source == AccessSource.Offline ? OfflineRetry : MaxAge)
                         || age < TimeSpan.Zero;
            return stale ? await RefreshAsync(cancellationToken).ConfigureAwait(false) : access;
        }

        private async Task<UserAccess> ResolveAsync(CancellationToken cancellationToken)
        {
            UserAccess access;
            SecurityPolicy policy = SecurityPolicy.Defaults;
            if (!_appDatabase.IsConfigured)
            {
                access = Offline("the application database is not configured.");
            }
            else
            {
                try
                {
                    IReadOnlyList<string> groups = _currentUser.GroupNames ?? new string[0];
                    RoleResolution resolution = await _repository.ResolveRoleAsync(_currentUser.UserName, groups, cancellationToken).ConfigureAwait(false);
                    IReadOnlyList<AppSettingRecord> settings = await _repository.GetSettingsAsync(cancellationToken).ConfigureAwait(false);
                    policy = SecurityPolicy.FromSettings(settings);
                    access = FromResolution(resolution);
                }
                catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == ProcedureNotFound)
                {
                    access = Offline("the application database has an older schema without roles (deploy schema version "
                                     + AppConstants.ExpectedAppDatabaseSchemaVersion + ").");
                }
                catch (Exception ex)
                {
                    _logger.Warning("The role could not be read from the application database ({ErrorType}: {Error})", ex.GetType().Name, ex.Message);
                    access = Offline("the application database is unavailable (" + FirstLine(ex.Message) + ").");
                }
            }

            UserAccess previous;
            lock (_sync)
            {
                previous = _current;
                _current = access;
                _policy = policy;
            }

            if (previous.Source != access.Source || previous.EffectiveRole != access.EffectiveRole || previous.MatchedPrincipal != access.MatchedPrincipal)
            {
                _logger.Information("Access for {User}: {Role} ({Source}{Principal}{Verified})", access.UserName, AppRoleNames.ToName(access.EffectiveRole), access.Source,
                    access.MatchedPrincipal == null ? string.Empty : ", " + access.MatchedPrincipal,
                    access.IsVerifiedIdentity ? ", identity verified by SQL Server" : string.Empty);
                if (access.Source == AccessSource.RolesNotConfigured)
                {
                    _logger.Warning("No Administrator is assigned in the application database: every user has full access until one is assigned on the Settings page.");
                }
            }

            EventHandler handler = Changed;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }

            return access;
        }

        private UserAccess FromResolution(RoleResolution resolution)
        {
            var access = new UserAccess
            {
                UserName = string.IsNullOrEmpty(resolution.EffectiveUserName) ? _currentUser.UserName : resolution.EffectiveUserName,
                IsVerifiedIdentity = resolution.IsVerifiedIdentity,
                ResolvedUtc = _clock.UtcNow
            };

            if (resolution.AdministratorCount == 0)
            {
                access.Role = AppRole.Administrator;
                access.Source = AccessSource.RolesNotConfigured;
                access.Message = "No Administrator is assigned.";
                return access;
            }

            RoleAssignment best = resolution.Matches
                .OrderByDescending(m => m.Role)
                .ThenBy(m => m.PrincipalType == PrincipalType.User ? 0 : 1)
                .FirstOrDefault();
            if (best != null)
            {
                access.Role = best.Role;
                access.Source = best.PrincipalType == PrincipalType.Group ? AccessSource.GroupAssignment : AccessSource.UserAssignment;
                access.MatchedPrincipal = best.PrincipalName;
                return access;
            }

            access.Role = resolution.DefaultRole == AppRole.None ? AppRole.Viewer : resolution.DefaultRole;
            access.Source = AccessSource.DefaultRole;
            return access;
        }

        private UserAccess Offline(string reason)
        {
            return new UserAccess
            {
                UserName = _currentUser.UserName,
                Role = _offlineRole,
                Source = AccessSource.Offline,
                Message = reason,
                ResolvedUtc = _clock.UtcNow
            };
        }

        // ------------------------------------------------------------------ messages

        private static string DescribeDenial(UserAccess access, AppPermission permission)
        {
            AppRole needed = RolePermissions.MinimumRole(permission);
            if (access.Source == AccessSource.Pending)
            {
                return "Your access is still being checked. Try again in a moment.";
            }

            string text = "To " + RolePermissions.Describe(permission) + " you need the " + AppRoleNames.ToName(needed) + " role or higher. " + DescribeRole(access);
            if (access.Source == AccessSource.Offline && needed > UserAccess.MaximumOfflineRole)
            {
                return text + " This needs the role from the application database.";
            }

            return text + AskFor(access);
        }

        private static string DescribeRole(UserAccess access)
        {
            if (access.Source == AccessSource.Offline)
            {
                return "You have the offline role " + AppRoleNames.ToName(access.EffectiveRole) + ": " + (access.Message ?? "the roles cannot be read.");
            }

            return "Your role is " + AppRoleNames.ToName(access.EffectiveRole) + ".";
        }

        private static string AskFor(UserAccess access)
        {
            return access.Source == AccessSource.Offline ? string.Empty : " Ask an Administrator of the tool to change your role.";
        }

        private static string Describe(ProductionOperation operation)
        {
            switch (operation)
            {
                case ProductionOperation.ScriptExecution:
                    return "script execution";
                case ProductionOperation.Backup:
                    return "a backup";
                case ProductionOperation.Restore:
                    return "a restore";
                case ProductionOperation.ReplaceDatabase:
                    return "replacing the database with a restore";
                case ProductionOperation.DataImport:
                    return "a data import";
                case ProductionOperation.DataExport:
                    return "a data export";
                case ProductionOperation.Query:
                    return "a custom query";
                case ProductionOperation.QueryChange:
                    return "a custom query that can change data or objects";
                case ProductionOperation.TableData:
                    return "viewing table data";
                case ProductionOperation.TableDataChange:
                    return "changing table data";
                default:
                    return "testing";
            }
        }

        private async Task DenyAsync(UserAccess access, string permission, string target, string message)
        {
            _logger.Warning("Access denied: {User} ({Role}) - {Permission} {Target}", access.UserName, access.RoleText, permission, target ?? string.Empty);
            await _audit.RecordAsync(AuditCategories.Security, "AccessDenied", AuditOutcomes.Failure,
                permission + (string.IsNullOrEmpty(target) ? string.Empty : " (" + target + ")") + "; role " + access.RoleText + ". " + message).ConfigureAwait(false);
        }

        private static async Task<UserAccess> WaitAsync(Task<UserAccess> task, CancellationToken cancellationToken)
        {
            if (!cancellationToken.CanBeCanceled || task.IsCompleted)
            {
                return await task.ConfigureAwait(false);
            }

            var cancelled = new TaskCompletionSource<UserAccess>();
            using (cancellationToken.Register(() => cancelled.TrySetCanceled()))
            {
                Task finished = await Task.WhenAny(task, cancelled.Task).ConfigureAwait(false);
                return await ((Task<UserAccess>)finished).ConfigureAwait(false);
            }
        }

        private static string Capitalize(string text)
        {
            return string.IsNullOrEmpty(text) ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        private static string FirstLine(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }

            int newline = text.IndexOfAny(new[] { '\r', '\n' });
            return newline < 0 ? text : text.Substring(0, newline);
        }
    }
}
