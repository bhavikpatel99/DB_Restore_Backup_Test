using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Validators;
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
    public sealed class SecurityAdministrationService : ISecurityAdministrationService
    {
        public const int MaxPrincipalNameLength = 256;

        private const int PermissionDenied = 229;
        private const int ProcedureNotFound = 2812;

        private static readonly char[] ForbiddenPrincipalCharacters = { '%', '*', '?', ';', '[', ']', '"', '\'' };

        private readonly ISecurityRepository _repository;
        private readonly IAuthorizationService _authorization;
        private readonly IAppDatabaseConnectionFactory _appDatabase;
        private readonly IApplicationDatabaseRepository _appDatabaseStatus;
        private readonly ICurrentUserService _currentUser;
        private readonly ISecretProtector _protector;
        private readonly ISensitiveDataMasker _masker;
        private readonly AppSettings _settings;
        private readonly IAppLogger _logger;

        public SecurityAdministrationService(
            ISecurityRepository repository,
            IAuthorizationService authorization,
            IAppDatabaseConnectionFactory appDatabase,
            IApplicationDatabaseRepository appDatabaseStatus,
            ICurrentUserService currentUser,
            ISecretProtector protector,
            ISensitiveDataMasker masker,
            AppSettings settings,
            IAppLogger logger)
        {
            _repository = Guard.NotNull(repository, nameof(repository));
            _authorization = Guard.NotNull(authorization, nameof(authorization));
            _appDatabase = Guard.NotNull(appDatabase, nameof(appDatabase));
            _appDatabaseStatus = Guard.NotNull(appDatabaseStatus, nameof(appDatabaseStatus));
            _currentUser = Guard.NotNull(currentUser, nameof(currentUser));
            _protector = Guard.NotNull(protector, nameof(protector));
            _masker = Guard.NotNull(masker, nameof(masker));
            _settings = Guard.NotNull(settings, nameof(settings));
            _logger = Guard.NotNull(logger, nameof(logger)).ForContext<SecurityAdministrationService>();
        }

        public bool IsAvailable => _appDatabase.IsConfigured;

        // ------------------------------------------------------------------ policy

        public async Task<OperationResult<SecurityPolicy>> GetPolicyAsync(CancellationToken cancellationToken)
        {
            if (!IsAvailable)
            {
                return OperationResult<SecurityPolicy>.Failure(NotConfiguredMessage);
            }

            try
            {
                IReadOnlyList<AppSettingRecord> settings = await _repository.GetSettingsAsync(cancellationToken).ConfigureAwait(false);
                return OperationResult<SecurityPolicy>.Success(SecurityPolicy.FromSettings(settings));
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                return OperationResult<SecurityPolicy>.Failure(Explain(ex, "The security policy could not be read"));
            }
        }

        public async Task<OperationResult> SavePolicyAsync(SecurityPolicy policy, CancellationToken cancellationToken)
        {
            Guard.NotNull(policy, nameof(policy));
            string refusal = await RequireAsync(AppPermission.ManageSettings, "security policy", cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult.Failure(refusal);
            }

            if (policy.AuditRetentionDays < SecurityPolicy.MinAuditRetentionDays || policy.AuditRetentionDays > SecurityPolicy.MaxAuditRetentionDays)
            {
                return OperationResult.Failure("The audit retention must be between " + SecurityPolicy.MinAuditRetentionDays + " and " + SecurityPolicy.MaxAuditRetentionDays + " days.");
            }

            if (policy.DefaultRole == AppRole.None)
            {
                return OperationResult.Failure("Choose the default role.");
            }

            try
            {
                IReadOnlyList<AppSettingRecord> stored = await _repository.GetSettingsAsync(cancellationToken).ConfigureAwait(false);
                Dictionary<string, string> current = stored.Where(s => s.Key != null)
                    .GroupBy(s => s.Key, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First().Value, StringComparer.OrdinalIgnoreCase);

                int changed = 0;
                foreach (KeyValuePair<string, string> setting in policy.ToSettings())
                {
                    string old;
                    if (current.TryGetValue(setting.Key, out old) && string.Equals((old ?? string.Empty).Trim(), setting.Value, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    await _repository.SaveSettingAsync(setting.Key, setting.Value, _currentUser.UserName, _currentUser.MachineName, cancellationToken).ConfigureAwait(false);
                    changed++;
                }

                _logger.Information("Security policy saved by {User}: {Changed} value(s) changed", _currentUser.UserName, changed);
                await _authorization.RefreshAsync(cancellationToken).ConfigureAwait(false);
                return OperationResult.Success(changed == 0 ? "Nothing changed." : changed + " setting(s) saved. The change is in the audit log.");
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                return OperationResult.Failure(Explain(ex, "The security policy could not be saved"));
            }
        }

        // ------------------------------------------------------------------ roles

        public async Task<OperationResult<IReadOnlyList<RoleAssignment>>> ListAssignmentsAsync(CancellationToken cancellationToken)
        {
            if (!IsAvailable)
            {
                return OperationResult<IReadOnlyList<RoleAssignment>>.Failure(NotConfiguredMessage);
            }

            string refusal = await AuthorizeEitherAsync(AppPermission.ViewAuditLog, AppPermission.ManageRoles, "role assignments", cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult<IReadOnlyList<RoleAssignment>>.Failure(refusal);
            }

            try
            {
                return OperationResult<IReadOnlyList<RoleAssignment>>.Success(await _repository.ListAssignmentsAsync(cancellationToken).ConfigureAwait(false));
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                return OperationResult<IReadOnlyList<RoleAssignment>>.Failure(Explain(ex, "The role assignments could not be read"));
            }
        }

        public ValidationResult ValidateAssignment(RoleAssignment assignment)
        {
            var result = new ValidationResult();
            if (assignment == null)
            {
                return result.AddError("Nothing to save.");
            }

            string name = (assignment.PrincipalName ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                result.AddError("PrincipalName", "Enter a Windows account or group, for example CONTOSO\\jsmith or CONTOSO\\DBAs.");
            }
            else if (name.Length > MaxPrincipalNameLength)
            {
                result.AddError("PrincipalName", "The name is longer than " + MaxPrincipalNameLength + " characters.");
            }
            else if (name.IndexOfAny(ForbiddenPrincipalCharacters) >= 0 || name.Any(char.IsControl))
            {
                result.AddError("PrincipalName", "Enter one account or group name, without wildcards, quotes or brackets.");
            }
            else if (name.IndexOf('\\') <= 0 || name.EndsWith("\\", StringComparison.Ordinal) || name.Count(c => c == '\\') > 1)
            {
                if (assignment.PrincipalType == PrincipalType.Group)
                {
                    result.AddError("PrincipalName", "Enter the group as DOMAIN\\Group (or COMPUTER\\Group for a local group).");
                }
                else
                {
                    result.AddWarning("PrincipalName", "Windows accounts are normally written DOMAIN\\user. Without a domain the name only matches a SQL login or "
                                                       + "a name reported by the application.");
                }
            }

            if (assignment.Role == AppRole.None)
            {
                result.AddError("Role", "Choose a role.");
            }

            if ((assignment.Notes ?? string.Empty).Length > 300)
            {
                result.AddError("Notes", "The notes are longer than 300 characters.");
            }

            // While no Administrator exists everyone has full access; the first Administrator ends that. Warn when the
            // user is about to hand it to someone else and would lose the right to manage roles.
            if (result.IsValid && assignment.Role == AppRole.Administrator && _authorization.Current.Source == AccessSource.RolesNotConfigured
                && !IsCurrentUserOrGroup(name))
            {
                result.AddWarning("PrincipalName", "This is the first Administrator. From then on only Administrators can manage roles and the policy; "
                                                   + "you get your own assigned role or the default role. Assign Administrator to your own account "
                                                   + "(" + _currentUser.UserName + ") or one of your groups first to keep that access.");
            }

            return result;
        }

        public async Task<OperationResult<int>> SaveAssignmentAsync(RoleAssignment assignment, CancellationToken cancellationToken)
        {
            ValidationResult validation = ValidateAssignment(assignment);
            if (!validation.IsValid)
            {
                return OperationResult<int>.Failure(validation.Errors.First());
            }

            string refusal = await RequireAsync(AppPermission.ManageRoles, assignment.PrincipalName, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult<int>.Failure(refusal);
            }

            try
            {
                assignment.PrincipalName = assignment.PrincipalName.Trim();
                int id = await _repository.SaveAssignmentAsync(assignment, _currentUser.UserName, _currentUser.MachineName, cancellationToken).ConfigureAwait(false);
                _logger.Information("Role {Role} assigned to {Type} {Principal} by {User}", AppRoleNames.ToName(assignment.Role), assignment.PrincipalType, assignment.PrincipalName, _currentUser.UserName);
                await _authorization.RefreshAsync(cancellationToken).ConfigureAwait(false);
                return OperationResult<int>.Success(id, AppRoleNames.ToName(assignment.Role) + " assigned to " + assignment.PrincipalName + ".");
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                return OperationResult<int>.Failure(Explain(ex, "The role could not be assigned"));
            }
        }

        public async Task<OperationResult> DeleteAssignmentAsync(RoleAssignment assignment, CancellationToken cancellationToken)
        {
            Guard.NotNull(assignment, nameof(assignment));
            string refusal = await RequireAsync(AppPermission.ManageRoles, assignment.PrincipalName, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult.Failure(refusal);
            }

            try
            {
                await _repository.DeleteAssignmentAsync(assignment.AppUserRoleId, _currentUser.UserName, _currentUser.MachineName, cancellationToken).ConfigureAwait(false);
                _logger.Information("Role assignment of {Principal} removed by {User}", assignment.PrincipalName, _currentUser.UserName);
                await _authorization.RefreshAsync(cancellationToken).ConfigureAwait(false);
                return OperationResult.Success("The role assignment of " + assignment.PrincipalName + " was removed.");
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                return OperationResult.Failure(Explain(ex, "The role assignment could not be removed"));
            }
        }

        // ------------------------------------------------------------------ audit

        public async Task<OperationResult<IReadOnlyList<AuditEntry>>> SearchAuditAsync(AuditQuery query, CancellationToken cancellationToken)
        {
            if (!IsAvailable)
            {
                return OperationResult<IReadOnlyList<AuditEntry>>.Failure(NotConfiguredMessage);
            }

            string refusal = await _authorization.AuthorizeAsync(AppPermission.ViewAuditLog, "audit log", cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult<IReadOnlyList<AuditEntry>>.Failure(refusal);
            }

            if (query != null && query.FromUtc.HasValue && query.ToUtc.HasValue && query.FromUtc.Value >= query.ToUtc.Value)
            {
                return OperationResult<IReadOnlyList<AuditEntry>>.Failure("The start of the period must be before its end.");
            }

            try
            {
                return OperationResult<IReadOnlyList<AuditEntry>>.Success(await _repository.SearchAuditAsync(query ?? new AuditQuery(), cancellationToken).ConfigureAwait(false));
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                return OperationResult<IReadOnlyList<AuditEntry>>.Failure(Explain(ex, "The audit log could not be read"));
            }
        }

        public async Task<OperationResult<int>> PurgeAuditAsync(CancellationToken cancellationToken)
        {
            string refusal = await RequireAsync(AppPermission.ManageSettings, "audit log purge", cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult<int>.Failure(refusal);
            }

            int days = _authorization.Policy.AuditRetentionDays;
            try
            {
                int deleted = await _repository.PurgeAuditAsync(days, _currentUser.UserName, _currentUser.MachineName, cancellationToken).ConfigureAwait(false);
                _logger.Information("Audit log purged by {User}: {Deleted} entries older than {Days} days", _currentUser.UserName, deleted, days);
                return OperationResult<int>.Success(deleted, deleted + " audit entr" + (deleted == 1 ? "y" : "ies") + " older than " + days + " days removed.");
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                return OperationResult<int>.Failure(Explain(ex, "The audit log could not be purged"));
            }
        }

        // ------------------------------------------------------------------ self-check

        public async Task<IReadOnlyList<SecurityCheckResult>> RunSecurityChecksAsync(CancellationToken cancellationToken)
        {
            var results = new List<SecurityCheckResult>();
            UserAccess access = await _authorization.RefreshAsync(cancellationToken).ConfigureAwait(false);
            SecurityPolicy policy = _authorization.Policy;

            // 1-2. Application database credentials and transport.
            ConnectionStringFacts facts = ConnectionStringInspector.Inspect(_settings.AppDatabaseConnectionString);
            if (!_appDatabase.IsConfigured)
            {
                results.Add(new SecurityCheckResult("Application database", SecurityCheckStatus.Warning,
                    "Not configured: there are no roles, no shared audit trail and no execution history. Configure the AppDatabase connection string."));
            }
            else
            {
                if (facts.UsesIntegratedSecurity)
                {
                    results.Add(new SecurityCheckResult("Application database credentials", SecurityCheckStatus.Pass,
                        "Windows authentication: no password is stored in the configuration file."));
                }
                else if (facts.HasPassword && _settings.AppDatabaseConnectionStringProtected)
                {
                    results.Add(new SecurityCheckResult("Application database credentials", SecurityCheckStatus.Pass,
                        "SQL Server authentication; the <connectionStrings> section is encrypted with Windows DPAPI."));
                }
                else if (facts.HasPassword)
                {
                    results.Add(new SecurityCheckResult("Application database credentials", SecurityCheckStatus.Fail,
                        "The configuration file contains a SQL Server password in plain text. Use Windows authentication, or encrypt the section with "
                        + "\"DatabaseBackupRestoreTool.exe /protect-config\" (elevated)."));
                }
                else
                {
                    results.Add(new SecurityCheckResult("Application database credentials", SecurityCheckStatus.Information,
                        "SQL Server authentication without a stored password."));
                }

                if (!facts.IsEncrypted)
                {
                    results.Add(facts.IsLocalServer
                        ? new SecurityCheckResult("Application database encryption", SecurityCheckStatus.Pass, "Encrypt=" + facts.Encrypt + " on a local server: the traffic does not leave this computer.")
                        : new SecurityCheckResult("Application database encryption", SecurityCheckStatus.Warning, "Encrypt=" + facts.Encrypt + " to the remote server " + facts.DataSource
                                                                                                         + ": audit and history travel unencrypted. Use Encrypt=True (or Strict)."));
                }
                else if (facts.TrustServerCertificate && !facts.IsLocalServer)
                {
                    results.Add(new SecurityCheckResult("Application database encryption", SecurityCheckStatus.Warning,
                        "Encrypted, but TrustServerCertificate=True: the server certificate is not validated. Install a trusted certificate on " + facts.DataSource + "."));
                }
                else
                {
                    results.Add(new SecurityCheckResult("Application database encryption", SecurityCheckStatus.Pass, "The connection is encrypted."));
                }

                // 3. Schema.
                try
                {
                    AppDatabaseStatus status = await _appDatabaseStatus.GetStatusAsync(cancellationToken).ConfigureAwait(false);
                    results.Add(status.IsReady
                        ? new SecurityCheckResult("Application database schema", SecurityCheckStatus.Pass, "Schema version " + status.SchemaVersion + " on " + status.Target + ".")
                        : new SecurityCheckResult("Application database schema", SecurityCheckStatus.Fail, status.Message));
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    results.Add(new SecurityCheckResult("Application database schema", SecurityCheckStatus.Fail, _masker.Mask(ex.Message)));
                }
            }

            // 4-5. Roles.
            switch (access.Source)
            {
                case AccessSource.RolesNotConfigured:
                    results.Add(new SecurityCheckResult("Role assignments", SecurityCheckStatus.Warning,
                        "No Administrator is assigned: every user has full access. Assign Administrator to an account or group on the Roles tab."));
                    break;
                case AccessSource.Offline:
                    results.Add(new SecurityCheckResult("Role assignments", SecurityCheckStatus.Warning,
                        "Roles cannot be read: " + access.Message + " Users get the offline role " + AppRoleNames.ToName(access.EffectiveRole) + "."));
                    break;
                default:
                    results.Add(new SecurityCheckResult("Role assignments", SecurityCheckStatus.Pass,
                        "Roles are configured. " + access.Describe() + " Users without an assignment are " + AppRoleNames.ToName(policy.DefaultRole) + "."));
                    break;
            }

            if (access.Source != AccessSource.Offline)
            {
                results.Add(access.IsVerifiedIdentity
                    ? new SecurityCheckResult("Identity verification", SecurityCheckStatus.Pass, "SQL Server verifies the Windows account and groups of each user (Windows authentication).")
                    : new SecurityCheckResult("Identity verification", SecurityCheckStatus.Warning,
                        "The application database uses SQL Server authentication, so roles rely on the Windows name reported by the application. "
                        + "Use Windows authentication for verified roles."));
            }

            if (policy.DefaultRole >= AppRole.Dba && access.Source != AccessSource.Offline)
            {
                results.Add(new SecurityCheckResult("Default role", SecurityCheckStatus.Warning,
                    "Users without an assignment get " + AppRoleNames.ToName(policy.DefaultRole) + ", which can change production databases. Prefer Viewer."));
            }

            // 6-7. Production protection.
            results.Add(_settings.ProductionNamePatterns != null && _settings.ProductionNamePatterns.Count > 0
                ? new SecurityCheckResult("Production detection", SecurityCheckStatus.Pass, "Names containing " + string.Join(", ", _settings.ProductionNamePatterns) + " are production, as are profiles marked Production.")
                : new SecurityCheckResult("Production detection", SecurityCheckStatus.Warning, "ProductionNamePatterns is empty: only connection profiles marked Production are protected."));

            if (policy.AllowProductionScriptExecution && !policy.RequireBackupBeforeProductionExecution)
            {
                results.Add(new SecurityCheckResult("Production execution", SecurityCheckStatus.Warning,
                    "Scripts and data imports may change production databases without a backup first. Turn on \"Require a backup before execution on production\"."));
            }
            else
            {
                results.Add(new SecurityCheckResult("Production execution", SecurityCheckStatus.Pass, policy.AllowProductionScriptExecution
                    ? "DBAs may run scripts and data imports on production; a verified backup is always taken first."
                    : "Scripts and data imports never change production databases."));
            }

            results.Add(new SecurityCheckResult("Production restore", policy.AllowRestoreOverProduction ? SecurityCheckStatus.Information : SecurityCheckStatus.Pass,
                policy.AllowRestoreOverProduction
                    ? "DBAs may replace production databases (typed confirmation, authorisation and a safety backup are still required)."
                    : "Production databases can never be replaced by a restore."));

            // 8-9. Secrets.
            const string probeSecret = "Pr0beSecretValue2026";
            string masked = _masker.Mask("Server=x;User ID=y;Password=" + probeSecret + ";") + " " + _masker.Mask("token ghp_" + probeSecret + "abcdefghijklmnopqrstuvwxyz");
            results.Add(masked.IndexOf(probeSecret, StringComparison.Ordinal) < 0
                ? new SecurityCheckResult("Secret masking in logs", SecurityCheckStatus.Pass, "Passwords and tokens are removed from log entries, audit details and messages.")
                : new SecurityCheckResult("Secret masking in logs", SecurityCheckStatus.Fail, "A test secret was not masked."));

            try
            {
                string protectedValue = _protector.Protect(probeSecret);
                bool roundTrip = protectedValue.IndexOf(probeSecret, StringComparison.Ordinal) < 0 && _protector.Unprotect(protectedValue) == probeSecret;
                results.Add(roundTrip
                    ? new SecurityCheckResult("Password and token encryption", SecurityCheckStatus.Pass, "Windows DPAPI (current user) encrypts saved passwords and access tokens.")
                    : new SecurityCheckResult("Password and token encryption", SecurityCheckStatus.Fail, "The DPAPI test value could not be encrypted and decrypted."));
            }
            catch (Exception ex)
            {
                results.Add(new SecurityCheckResult("Password and token encryption", SecurityCheckStatus.Fail, "Windows DPAPI is not available: " + ex.Message));
            }

            // 10-12. Process and network.
            results.Add(_currentUser.IsElevatedAdministrator
                ? new SecurityCheckResult("Process privileges", SecurityCheckStatus.Warning, "The tool runs elevated as administrator. It does not need this: start it normally.")
                : new SecurityCheckResult("Process privileges", SecurityCheckStatus.Pass, "Runs without administrator rights."));

            results.Add(_settings.AllowMultipleInstances
                ? new SecurityCheckResult("Single instance", SecurityCheckStatus.Information, "AllowMultipleInstances is true. The database lock still prevents two executions against one database.")
                : new SecurityCheckResult("Single instance", SecurityCheckStatus.Pass, "One instance per Windows session."));

            SecurityProtocolType protocols = ServicePointManager.SecurityProtocol;
            bool tls12 = protocols == 0 || (protocols & SecurityProtocolType.Tls12) == SecurityProtocolType.Tls12;
            results.Add(tls12
                ? new SecurityCheckResult("GitHub transport", SecurityCheckStatus.Pass, "HTTPS with TLS 1.2 or later.")
                : new SecurityCheckResult("GitHub transport", SecurityCheckStatus.Fail, "TLS 1.2 is not enabled (" + protocols + ")."));

            return results;
        }

        public ConfigurationSummary GetConfigurationSummary()
        {
            ConnectionStringFacts facts = ConnectionStringInspector.Inspect(_settings.AppDatabaseConnectionString);
            string appDatabase = !_appDatabase.IsConfigured
                ? "(not configured)"
                : _appDatabase.DescribeTarget() + (facts.UsesIntegratedSecurity ? "  ·  Windows authentication" : "  ·  SQL Server authentication")
                  + (_settings.AppDatabaseConnectionStringProtected ? "  ·  encrypted section" : string.Empty);
            var items = new List<KeyValuePair<string, string>>
            {
                Item("Data folder", _settings.DataRootFolder),
                Item("Scripts folder", _settings.ScriptsFolder),
                Item("Logs folder", _settings.LogsFolder),
                Item("Reports folder", _settings.ReportsFolder),
                Item("Command timeout", _settings.DefaultCommandTimeoutSeconds.ToString(CultureInfo.InvariantCulture) + " s"),
                Item("Connection timeout", _settings.ConnectionTimeoutSeconds.ToString(CultureInfo.InvariantCulture) + " s"),
                Item("Log level", _settings.MinimumLogLevel),
                Item("Log retention", _settings.LogRetentionDays.ToString(CultureInfo.InvariantCulture) + " days"),
                Item("Production name patterns", _settings.ProductionNamePatterns == null || _settings.ProductionNamePatterns.Count == 0 ? "(none)" : string.Join(", ", _settings.ProductionNamePatterns)),
                Item("Multiple instances", _settings.AllowMultipleInstances ? "Allowed" : "One per Windows session"),
                Item("Offline role", _settings.OfflineRole),
                Item("Application database", appDatabase)
            };

            return new ConfigurationSummary { Items = items, ConfigurationFile = ConfigurationProtection.GetConfigurationFilePath() };
        }

        // ------------------------------------------------------------------ helpers

        private bool IsCurrentUserOrGroup(string principalName)
        {
            if (string.Equals(principalName, _currentUser.UserName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            IReadOnlyList<string> groups = _currentUser.GroupNames ?? new string[0];
            return groups.Any(g => string.Equals(g, principalName, StringComparison.OrdinalIgnoreCase));
        }

        private string NotConfiguredMessage => "The application database is not configured. Roles, the security policy and the audit log are stored there.";

        private async Task<string> RequireAsync(AppPermission permission, string target, CancellationToken cancellationToken)
        {
            if (!IsAvailable)
            {
                return NotConfiguredMessage;
            }

            return await _authorization.AuthorizeAsync(permission, target, cancellationToken).ConfigureAwait(false);
        }

        private async Task<string> AuthorizeEitherAsync(AppPermission first, AppPermission second, string target, CancellationToken cancellationToken)
        {
            if (_authorization.Has(first) || _authorization.Has(second))
            {
                return null;
            }

            return await _authorization.AuthorizeAsync(first, target, cancellationToken).ConfigureAwait(false);
        }

        private string Explain(Exception ex, string what)
        {
            var sql = ex as Microsoft.Data.SqlClient.SqlException;
            if (sql != null)
            {
                if (sql.Number == PermissionDenied)
                {
                    _logger.Warning("{What}: permission denied in the application database", what);
                    return what + ": the application database refused it. Your SQL Server login must be a member of the [DbToolAdministrator] database role "
                           + "(see the installation guide).";
                }

                if (sql.Number == ProcedureNotFound)
                {
                    return what + ": the application database schema is older than version 9. Deploy 009_Phase10_Security.sql and the scripts after it.";
                }

                if (sql.Number >= 50000)
                {
                    // Messages raised by the tool's own procedures (THROW 509xx) are written for users.
                    return sql.Message;
                }
            }

            _logger.Warning(ex, "{What}", what);
            string message = _masker.Mask(ex.Message) ?? string.Empty;
            int newline = message.IndexOfAny(new[] { '\r', '\n' });
            return what + ": " + (newline < 0 ? message : message.Substring(0, newline));
        }

        private static KeyValuePair<string, string> Item(string name, string value)
        {
            return new KeyValuePair<string, string>(name, value ?? string.Empty);
        }
    }
}
