using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Validators;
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
    /// Connection workflow (steps 1-3). Rules:
    /// <list type="bullet">
    /// <item>Test Connection never saves anything.</item>
    /// <item>Make Connection validates, tests again (an untested connection is never established), then saves the profile.
    ///       If the application database is unavailable the connection is still established for this session and the
    ///       user is told the profile was not saved. A duplicate profile name stops the operation.</item>
    /// <item>Passwords are DPAPI-protected immediately; plain values never leave this method scope, never reach logs.</item>
    /// </list>
    /// </summary>
    public sealed class ConnectionService : IConnectionService
    {
        private readonly IConnectionProfileRepository _profiles;
        private readonly IAppDatabaseConnectionFactory _appDatabase;
        private readonly ISqlServerProbe _probe;
        private readonly ITargetConnectionStringFactory _connectionStrings;
        private readonly ISecretProtector _protector;
        private readonly IActiveConnectionContext _activeConnection;
        private readonly IAppSessionContext _session;
        private readonly IProductionDetector _productionDetector;
        private readonly IAuditService _audit;
        private readonly ICurrentUserService _currentUser;
        private readonly IAuthorizationService _authorization;
        private readonly IClock _clock;
        private readonly IAppLogger _logger;
        private readonly ConnectionSettingsValidator _validator = new ConnectionSettingsValidator();

        public ConnectionService(
            IConnectionProfileRepository profiles,
            IAppDatabaseConnectionFactory appDatabase,
            ISqlServerProbe probe,
            ITargetConnectionStringFactory connectionStrings,
            ISecretProtector protector,
            IActiveConnectionContext activeConnection,
            IAppSessionContext session,
            IProductionDetector productionDetector,
            IAuditService audit,
            ICurrentUserService currentUser,
            IAuthorizationService authorization,
            IClock clock,
            IAppLogger logger)
        {
            _profiles = Guard.NotNull(profiles, nameof(profiles));
            _appDatabase = Guard.NotNull(appDatabase, nameof(appDatabase));
            _probe = Guard.NotNull(probe, nameof(probe));
            _connectionStrings = Guard.NotNull(connectionStrings, nameof(connectionStrings));
            _protector = Guard.NotNull(protector, nameof(protector));
            _activeConnection = Guard.NotNull(activeConnection, nameof(activeConnection));
            _session = Guard.NotNull(session, nameof(session));
            _productionDetector = Guard.NotNull(productionDetector, nameof(productionDetector));
            _audit = Guard.NotNull(audit, nameof(audit));
            _currentUser = Guard.NotNull(currentUser, nameof(currentUser));
            _authorization = Guard.NotNull(authorization, nameof(authorization));
            _clock = Guard.NotNull(clock, nameof(clock));
            _logger = Guard.NotNull(logger, nameof(logger)).ForContext<ConnectionService>();
        }

        public bool CanSaveProfiles => _appDatabase.IsConfigured;

        public ValidationResult Validate(ConnectionRequest request, bool forSave)
        {
            Guard.NotNull(request, nameof(request));
            return _validator.Validate(request.Settings, new ConnectionValidationOptions
            {
                RequireProfileName = forSave,
                PasswordProvided = request.HasTypedPassword,
                HasSavedPassword = request.ExistingProfile != null && request.ExistingProfile.HasSavedPassword
            });
        }

        public ProductionAssessment AssessProduction(ConnectionSettings settings)
        {
            return _productionDetector.Assess(Guard.NotNull(settings, nameof(settings)));
        }

        public string DescribeConnectionString(ConnectionSettings settings)
        {
            return _connectionStrings.BuildForDisplay(Guard.NotNull(settings, nameof(settings)), ConnectionPurpose.Work);
        }

        public async Task<ConnectionTestResult> TestConnectionAsync(ConnectionRequest request, CancellationToken cancellationToken)
        {
            Guard.NotNull(request, nameof(request));
            ValidationResult validation = Validate(request, forSave: false);
            if (!validation.IsValid)
            {
                return ValidationFailure(request.Settings, validation);
            }

            string refusal = await _authorization.AuthorizeAsync(AppPermission.ConnectToDatabase, request.Settings.DisplayServer, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return new ConnectionTestResult
                {
                    Succeeded = false,
                    RequestedServer = request.Settings.DisplayServer,
                    RequestedDatabase = request.Settings.DatabaseName,
                    ErrorMessage = refusal,
                    TestedAtUtc = DateTime.UtcNow
                };
            }

            _session.Update(s => s.HasConnectionDetails = true);
            string password = await ResolvePasswordAsync(request, cancellationToken).ConfigureAwait(false);
            ConnectionTestResult result = await RunTestAsync(request.Settings, password, cancellationToken).ConfigureAwait(false);
            password = null;

            if (!result.WasCancelled)
            {
                _session.Update(s => s.ConnectionTestOutcome = result.Succeeded ? OperationOutcome.Succeeded : OperationOutcome.Failed);
                await _audit.RecordAsync(AuditCategories.Connection, "TestConnection",
                    result.Succeeded ? AuditOutcomes.Success : AuditOutcomes.Failure,
                    DescribeForAudit(request.Settings, result), CancellationToken.None).ConfigureAwait(false);
            }

            return result;
        }

        public async Task<MakeConnectionResult> MakeConnectionAsync(ConnectionRequest request, CancellationToken cancellationToken)
        {
            Guard.NotNull(request, nameof(request));
            ValidationResult validation = Validate(request, forSave: true);
            if (!validation.IsValid)
            {
                return new MakeConnectionResult { Validation = validation, Message = "Correct the highlighted fields." };
            }

            string refusal = await _authorization.AuthorizeAsync(AppPermission.ConnectToDatabase, request.Settings.DisplayServer, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return new MakeConnectionResult { Validation = validation, Message = refusal };
            }

            _session.Update(s => s.HasConnectionDetails = true);
            string password = await ResolvePasswordAsync(request, cancellationToken).ConfigureAwait(false);
            ConnectionTestResult test = await RunTestAsync(request.Settings, password, cancellationToken).ConfigureAwait(false);
            var result = new MakeConnectionResult { Test = test, Validation = validation };
            if (!test.Succeeded)
            {
                password = null;
                result.Message = test.WasCancelled ? test.ErrorMessage : "The connection could not be established: " + test.ErrorMessage;
                if (!test.WasCancelled)
                {
                    _session.Update(s => s.ConnectionTestOutcome = OperationOutcome.Failed);
                    await _audit.RecordAsync(AuditCategories.Connection, "MakeConnection", AuditOutcomes.Failure,
                        DescribeForAudit(request.Settings, test), CancellationToken.None).ConfigureAwait(false);
                }

                return result;
            }

            string protectedPassword = request.Settings.AuthenticationType == SqlAuthenticationType.SqlServer && !string.IsNullOrEmpty(password)
                ? _protector.Protect(password)
                : null;
            password = null;

            // Save the profile (best effort, except for user-correctable conflicts). Viewers connect without saving.
            string saveRefusal = _authorization.Has(AppPermission.ManageConnectionProfiles) ? null : _authorization.DescribeDenial(AppPermission.ManageConnectionProfiles);
            if (saveRefusal != null)
            {
                result.ProfileWarning = "Connected for this session only. " + saveRefusal;
            }
            else if (_appDatabase.IsConfigured)
            {
                try
                {
                    result.Profile = await SaveProfileAsync(request, protectedPassword, cancellationToken).ConfigureAwait(false);
                    result.ProfileSaved = true;
                    await TryMarkUsedAsync(result.Profile.ConnectionProfileId, true).ConfigureAwait(false);
                }
                catch (RepositoryConflictException ex)
                {
                    result.Message = ex.Message;
                    result.Validation = new ValidationResult().AddError(
                        ex.Kind == ConflictKind.DuplicateName ? ConnectionFields.ProfileName : null, ex.Message);
                    _logger.Warning("Connection profile not saved: {Reason}", ex.Message);
                    return result;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    result.ProfileWarning = "Connected, but the profile could not be saved because the application database is unavailable ("
                        + ex.Message + "). The connection is active for this session only.";
                    _logger.Warning(ex, "Connection profile could not be saved");
                }
            }
            else
            {
                result.ProfileWarning = "Connected for this session only: the application database is not configured, so profiles cannot be saved.";
            }

            ActiveConnection active = Establish(request.Settings, protectedPassword, test,
                result.Profile != null ? result.Profile.ConnectionProfileId : (request.ExistingProfile != null ? (int?)request.ExistingProfile.ConnectionProfileId : null));
            result.Connection = active;
            result.Succeeded = true;
            result.Message = "Connected to " + active.Settings.DisplayServer + " / " + active.DatabaseName + ".";

            await _audit.RecordAsync(AuditCategories.Connection, "MakeConnection", AuditOutcomes.Success,
                DescribeForAudit(request.Settings, test) + "; ProfileSaved=" + result.ProfileSaved
                + (active.IsProduction ? "; PRODUCTION" : string.Empty), CancellationToken.None).ConfigureAwait(false);
            return result;
        }

        public async Task<MakeConnectionResult> ConnectProfileAsync(int connectionProfileId, CancellationToken cancellationToken)
        {
            if (!_appDatabase.IsConfigured)
            {
                return new MakeConnectionResult { Message = "Saved profiles are not available: the application database is not configured." };
            }

            string refusal = await _authorization.AuthorizeAsync(AppPermission.ConnectToDatabase, "profile " + connectionProfileId.ToString(CultureInfo.InvariantCulture), cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return new MakeConnectionResult { Message = refusal };
            }

            ConnectionProfile profile = await _profiles.GetAsync(connectionProfileId, _currentUser.UserName, cancellationToken).ConfigureAwait(false);
            if (profile == null)
            {
                return new MakeConnectionResult { Message = "The profile no longer exists." };
            }

            if (profile.Settings.AuthenticationType == SqlAuthenticationType.SqlServer && string.IsNullOrEmpty(profile.ProtectedPassword))
            {
                return new MakeConnectionResult
                {
                    Profile = StripPassword(profile),
                    PasswordRequired = true,
                    Message = "This profile does not store a password. Enter the password and click Test Connection."
                };
            }

            string password;
            try
            {
                password = profile.ProtectedPassword == null ? null : _protector.Unprotect(profile.ProtectedPassword);
            }
            catch (System.Security.Cryptography.CryptographicException)
            {
                return new MakeConnectionResult
                {
                    Profile = StripPassword(profile),
                    PasswordRequired = true,
                    Message = "The saved password cannot be decrypted by this Windows account or computer. Enter the password again."
                };
            }

            string protectedPassword = profile.ProtectedPassword;
            ConnectionTestResult test = await RunTestAsync(profile.Settings, password, cancellationToken).ConfigureAwait(false);
            password = null;
            var result = new MakeConnectionResult { Test = test, Profile = StripPassword(profile), ProfileSaved = true };
            if (!test.WasCancelled)
            {
                await TryMarkUsedAsync(profile.ConnectionProfileId, test.Succeeded).ConfigureAwait(false);
            }

            if (!test.Succeeded)
            {
                result.Message = test.WasCancelled ? test.ErrorMessage : "Could not connect with profile '" + profile.ProfileName + "': " + test.ErrorMessage;
                if (!test.WasCancelled)
                {
                    _session.Update(s => { s.HasConnectionDetails = true; s.ConnectionTestOutcome = OperationOutcome.Failed; });
                    await _audit.RecordAsync(AuditCategories.Connection, "SwitchProfile", AuditOutcomes.Failure,
                        DescribeForAudit(profile.Settings, test), CancellationToken.None).ConfigureAwait(false);
                }

                return result;
            }

            result.Connection = Establish(profile.Settings, protectedPassword, test, profile.ConnectionProfileId);
            result.Succeeded = true;
            result.Message = "Switched to profile '" + profile.ProfileName + "'.";
            await _audit.RecordAsync(AuditCategories.Connection, "SwitchProfile", AuditOutcomes.Success,
                DescribeForAudit(profile.Settings, test) + (result.Connection.IsProduction ? "; PRODUCTION" : string.Empty),
                CancellationToken.None).ConfigureAwait(false);
            return result;
        }

        public async Task<OperationResult<IReadOnlyList<ConnectionProfile>>> GetProfilesAsync(CancellationToken cancellationToken)
        {
            if (!_appDatabase.IsConfigured)
            {
                return OperationResult<IReadOnlyList<ConnectionProfile>>.Failure("Saved profiles are not available: the application database is not configured.");
            }

            try
            {
                IReadOnlyList<ConnectionProfile> list = await _profiles.ListAsync(_currentUser.UserName, cancellationToken).ConfigureAwait(false);
                return OperationResult<IReadOnlyList<ConnectionProfile>>.Success(list);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _logger.Warning(ex, "Connection profiles could not be loaded");
                return OperationResult<IReadOnlyList<ConnectionProfile>>.Failure("Saved profiles could not be loaded from the application database.", ex.Message);
            }
        }

        public async Task<OperationResult<ConnectionProfile>> GetProfileAsync(int connectionProfileId, CancellationToken cancellationToken)
        {
            try
            {
                ConnectionProfile profile = await _profiles.GetAsync(connectionProfileId, _currentUser.UserName, cancellationToken).ConfigureAwait(false);
                return profile == null
                    ? OperationResult<ConnectionProfile>.Failure("The profile no longer exists.")
                    : OperationResult<ConnectionProfile>.Success(StripPassword(profile));
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _logger.Warning(ex, "Connection profile {ProfileId} could not be loaded", connectionProfileId);
                return OperationResult<ConnectionProfile>.Failure("The profile could not be loaded.", ex.Message);
            }
        }

        public async Task<OperationResult> DeleteProfileAsync(int connectionProfileId, CancellationToken cancellationToken)
        {
            string refusal = await _authorization.AuthorizeAsync(AppPermission.ManageConnectionProfiles,
                "profile " + connectionProfileId.ToString(CultureInfo.InvariantCulture), cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult.Failure(refusal);
            }

            try
            {
                bool deleted = await _profiles.DeleteAsync(connectionProfileId, _currentUser.UserName, cancellationToken).ConfigureAwait(false);
                await _audit.RecordAsync(AuditCategories.Connection, "DeleteProfile", deleted ? AuditOutcomes.Success : AuditOutcomes.Failure,
                    "ProfileId=" + connectionProfileId.ToString(CultureInfo.InvariantCulture), CancellationToken.None).ConfigureAwait(false);
                return deleted ? OperationResult.Success("Profile deleted.") : OperationResult.Failure("The profile no longer exists.");
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _logger.Warning(ex, "Connection profile {ProfileId} could not be deleted", connectionProfileId);
                return OperationResult.Failure("The profile could not be deleted.", ex.Message);
            }
        }

        public async Task<OperationResult<IReadOnlyList<string>>> ListDatabasesAsync(ConnectionRequest request, CancellationToken cancellationToken)
        {
            Guard.NotNull(request, nameof(request));
            ConnectionSettings serverOnly = request.Settings.Clone();
            if (string.IsNullOrWhiteSpace(serverOnly.DatabaseName))
            {
                serverOnly.DatabaseName = "master";
            }

            ValidationResult validation = Validate(new ConnectionRequest { Settings = serverOnly, Password = request.Password, ExistingProfile = request.ExistingProfile }, forSave: false);
            if (!validation.IsValid)
            {
                return OperationResult<IReadOnlyList<string>>.Failure(string.Join(Environment.NewLine, validation.Errors));
            }

            try
            {
                string password = await ResolvePasswordAsync(request, cancellationToken).ConfigureAwait(false);
                string connectionString = _connectionStrings.Build(serverOnly, password, ConnectionPurpose.ServerBrowse);
                password = null;
                IReadOnlyList<string> databases = await _probe.ListDatabasesAsync(connectionString, cancellationToken).ConfigureAwait(false);
                return OperationResult<IReadOnlyList<string>>.Success(databases);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _logger.Warning("Listing databases on {Server} failed: {Error}", serverOnly.DisplayServer, ex.Message);
                return OperationResult<IReadOnlyList<string>>.Failure("The database list could not be retrieved: " + ex.Message);
            }
        }

        public void Disconnect()
        {
            ActiveConnection previous = _activeConnection.Current;
            if (previous == null)
            {
                return;
            }

            _activeConnection.Clear();
            _session.Update(s =>
            {
                s.IsConnected = false;
                s.ConnectionProfileName = null;
                s.ServerName = null;
                s.DatabaseName = null;
                s.IsProductionDatabase = false;
            });
            _logger.Information("Disconnected from {Server} / {Database}", previous.Settings.DisplayServer, previous.DatabaseName);
            Task.Run(() => _audit.RecordAsync(AuditCategories.Connection, "Disconnect", AuditOutcomes.Info,
                "Server=" + previous.Settings.DisplayServer + "; Database=" + previous.DatabaseName));
        }

        // ------------------------------------------------------------------ internals

        private async Task<ConnectionTestResult> RunTestAsync(ConnectionSettings settings, string password, CancellationToken cancellationToken)
        {
            string connectionString = _connectionStrings.Build(settings, password, ConnectionPurpose.Test);
            _logger.Information("Testing connection to {Server} / {Database} ({Authentication}, encrypt {Encrypt})",
                settings.DisplayServer, settings.DatabaseName, settings.AuthenticationType, settings.EncryptMode);

            ConnectionTestResult result = await _probe.TestConnectionAsync(connectionString, cancellationToken).ConfigureAwait(false);
            connectionString = null;

            result.RequestedServer = settings.DisplayServer;
            result.RequestedDatabase = settings.DatabaseName;
            result.AuthenticationType = settings.AuthenticationType;
            result.EncryptMode = settings.EncryptMode;
            if (!result.Succeeded && !result.WasCancelled)
            {
                result.ErrorHint = SqlErrorAdvisor.GetConnectionHint(result.ErrorNumber, result.ErrorMessage + " " + result.ErrorMessages, settings);
                _logger.Warning("Connection test to {Server} / {Database} failed in {ElapsedMs} ms: error {ErrorNumber} {Error}",
                    settings.DisplayServer, settings.DatabaseName, (long)result.Duration.TotalMilliseconds, result.ErrorNumber, result.ErrorMessage);
            }
            else if (result.Succeeded)
            {
                _logger.Information("Connection test to {Server} / {Database} succeeded in {ElapsedMs} ms ({Version})",
                    settings.DisplayServer, settings.DatabaseName, (long)result.Duration.TotalMilliseconds,
                    result.ServerInfo == null ? "-" : result.ServerInfo.DisplayVersion);
            }

            return result;
        }

        /// <summary>Typed password first, otherwise the saved password of the existing profile.</summary>
        private async Task<string> ResolvePasswordAsync(ConnectionRequest request, CancellationToken cancellationToken)
        {
            if (request.Settings.AuthenticationType != SqlAuthenticationType.SqlServer)
            {
                return null;
            }

            if (request.HasTypedPassword)
            {
                return request.Password;
            }

            ConnectionProfile existing = request.ExistingProfile;
            if (existing == null || !existing.HasSavedPassword)
            {
                return null;
            }

            string protectedPassword = existing.ProtectedPassword;
            if (protectedPassword == null && _appDatabase.IsConfigured)
            {
                ConnectionProfile stored = await _profiles.GetAsync(existing.ConnectionProfileId, _currentUser.UserName, cancellationToken).ConfigureAwait(false);
                protectedPassword = stored == null ? null : stored.ProtectedPassword;
            }

            return protectedPassword == null ? null : _protector.Unprotect(protectedPassword);
        }

        private async Task<ConnectionProfile> SaveProfileAsync(ConnectionRequest request, string protectedPassword, CancellationToken cancellationToken)
        {
            ConnectionProfile existing = request.ExistingProfile;
            bool sqlAuth = request.Settings.AuthenticationType == SqlAuthenticationType.SqlServer;

            PasswordUpdate passwordUpdate;
            if (!sqlAuth || !request.RememberPassword)
            {
                passwordUpdate = PasswordUpdate.Clear;
            }
            else if (request.HasTypedPassword)
            {
                passwordUpdate = PasswordUpdate.Replace;
            }
            else
            {
                passwordUpdate = PasswordUpdate.Keep;
            }

            var profile = new ConnectionProfile
            {
                ConnectionProfileId = existing != null ? existing.ConnectionProfileId : 0,
                RowVersion = existing != null ? existing.RowVersion : null,
                OwnerUserName = _currentUser.UserName,
                Settings = Normalize(request.Settings),
                ProtectedPassword = passwordUpdate == PasswordUpdate.Replace ? protectedPassword : null
            };

            ConnectionProfile saved = await _profiles.SaveAsync(profile, passwordUpdate, _currentUser.UserName, cancellationToken).ConfigureAwait(false);
            _logger.Information("Connection profile '{Profile}' saved (id {ProfileId}, password {PasswordUpdate})",
                saved.ProfileName, saved.ConnectionProfileId, passwordUpdate);
            await _audit.RecordAsync(AuditCategories.Connection, existing == null ? "CreateProfile" : "UpdateProfile", AuditOutcomes.Success,
                "Profile=" + saved.ProfileName + "; Server=" + saved.Settings.DisplayServer + "; Database=" + saved.Settings.DatabaseName
                + "; Environment=" + saved.Settings.Environment + "; PasswordStored=" + saved.HasSavedPassword,
                CancellationToken.None).ConfigureAwait(false);
            return StripPassword(saved);
        }

        private ActiveConnection Establish(ConnectionSettings settings, string protectedPassword, ConnectionTestResult test, int? profileId)
        {
            var active = new ActiveConnection
            {
                ConnectionProfileId = profileId,
                Settings = Normalize(settings),
                ProtectedPassword = protectedPassword,
                ServerInfo = test.ServerInfo,
                Production = _productionDetector.Assess(settings, test.ServerInfo),
                ConnectedAtUtc = _clock.UtcNow
            };

            _activeConnection.Set(active);
            _session.Update(s =>
            {
                s.HasConnectionDetails = true;
                s.ConnectionTestOutcome = OperationOutcome.Succeeded;
                s.IsConnected = true;
                s.ConnectionProfileName = active.ProfileName;
                s.ServerName = active.Settings.DisplayServer;
                s.DatabaseName = active.DatabaseName;
                s.IsProductionDatabase = active.IsProduction;
            });
            _logger.Information("Connected to {Server} / {Database} (profile '{Profile}', production: {IsProduction})",
                active.Settings.DisplayServer, active.DatabaseName, active.ProfileName ?? "-", active.IsProduction);
            return active;
        }

        private async Task TryMarkUsedAsync(int profileId, bool succeeded)
        {
            try
            {
                await _profiles.MarkUsedAsync(profileId, _currentUser.UserName, succeeded, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.Debug("Profile usage could not be recorded: {Error}", ex.Message);
            }
        }

        private static ConnectionSettings Normalize(ConnectionSettings settings)
        {
            ConnectionSettings copy = settings.Clone();
            copy.ProfileName = Trim(copy.ProfileName);
            copy.ServerName = Trim(copy.ServerName);
            copy.InstanceName = Trim(copy.InstanceName);
            copy.DatabaseName = Trim(copy.DatabaseName);
            copy.UserName = copy.AuthenticationType == SqlAuthenticationType.SqlServer ? Trim(copy.UserName) : null;
            return copy;
        }

        private static string Trim(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static ConnectionProfile StripPassword(ConnectionProfile profile)
        {
            profile.HasSavedPassword = profile.HasSavedPassword || profile.ProtectedPassword != null;
            profile.ProtectedPassword = null;
            return profile;
        }

        private static ConnectionTestResult ValidationFailure(ConnectionSettings settings, ValidationResult validation)
        {
            return new ConnectionTestResult
            {
                Succeeded = false,
                RequestedServer = settings == null ? null : settings.DisplayServer,
                RequestedDatabase = settings == null ? null : settings.DatabaseName,
                ErrorMessage = "The connection settings are incomplete or invalid.",
                ErrorHint = string.Join(Environment.NewLine, validation.Errors.Select(e => "• " + e)),
                TestedAtUtc = DateTime.UtcNow
            };
        }

        private static string DescribeForAudit(ConnectionSettings settings, ConnectionTestResult result)
        {
            string text = string.Format(CultureInfo.InvariantCulture,
                "Profile={0}; Server={1}; Database={2}; Authentication={3}; User={4}; Encrypt={5}; DurationMs={6}",
                settings.ProfileName ?? "-", settings.DisplayServer, settings.DatabaseName, settings.AuthenticationType,
                settings.AuthenticationType == SqlAuthenticationType.SqlServer ? settings.UserName : "(Windows)",
                settings.EncryptMode, (long)result.Duration.TotalMilliseconds);
            return result.Succeeded
                ? text
                : text + string.Format(CultureInfo.InvariantCulture, "; Error={0} {1}", result.ErrorNumber, result.ErrorMessage);
        }
    }
}
