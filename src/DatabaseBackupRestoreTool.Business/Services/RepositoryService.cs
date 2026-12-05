using System;
using System.Collections.Generic;
using System.Diagnostics;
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
using DatabaseBackupRestoreTool.Data.GitHub;
using DatabaseBackupRestoreTool.Data.Repositories;
using DatabaseBackupRestoreTool.Data.SqlServer;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>
    /// Repository selection (workflow steps 4-6). Tokens are DPAPI-protected as soon as they are kept,
    /// never logged or audited, and sent only to the configured API host. Nothing is downloaded or executed here.
    /// </summary>
    public sealed class RepositoryService : IRepositoryService
    {
        public const int MaxRepositories = 500;
        public const int MaxBranches = 1000;

        private readonly IGitProviderFactory _providers;
        private readonly IRepositoryProfileRepository _profiles;
        private readonly IAppDatabaseConnectionFactory _appDatabase;
        private readonly ISecretProtector _protector;
        private readonly IActiveRepositoryContext _activeRepository;
        private readonly IAppSessionContext _session;
        private readonly IAuditService _audit;
        private readonly ICurrentUserService _currentUser;
        private readonly IAuthorizationService _authorization;
        private readonly IClock _clock;
        private readonly IAppLogger _logger;
        private readonly RepositorySettingsValidator _validator = new RepositorySettingsValidator();

        public RepositoryService(
            IGitProviderFactory providers,
            IRepositoryProfileRepository profiles,
            IAppDatabaseConnectionFactory appDatabase,
            ISecretProtector protector,
            IActiveRepositoryContext activeRepository,
            IAppSessionContext session,
            IAuditService audit,
            ICurrentUserService currentUser,
            IAuthorizationService authorization,
            IClock clock,
            IAppLogger logger)
        {
            _providers = Guard.NotNull(providers, nameof(providers));
            _profiles = Guard.NotNull(profiles, nameof(profiles));
            _appDatabase = Guard.NotNull(appDatabase, nameof(appDatabase));
            _protector = Guard.NotNull(protector, nameof(protector));
            _activeRepository = Guard.NotNull(activeRepository, nameof(activeRepository));
            _session = Guard.NotNull(session, nameof(session));
            _audit = Guard.NotNull(audit, nameof(audit));
            _currentUser = Guard.NotNull(currentUser, nameof(currentUser));
            _authorization = Guard.NotNull(authorization, nameof(authorization));
            _clock = Guard.NotNull(clock, nameof(clock));
            _logger = Guard.NotNull(logger, nameof(logger)).ForContext<RepositoryService>();
        }

        public bool CanSaveProfiles => _appDatabase.IsConfigured;

        public ValidationResult Validate(RepositoryRequest request, RepositoryOperation operation)
        {
            Guard.NotNull(request, nameof(request));
            return _validator.Validate(request.Settings, operation, request.Token, request.ExistingProfile != null && request.ExistingProfile.HasSavedToken);
        }

        public ParsedRepositoryLocation ParseLocation(string input)
        {
            ParsedRepositoryLocation location;
            return RepositoryUrlParser.TryParse(input, out location) ? location : null;
        }

        public async Task<GitConnectionTestResult> TestConnectionAsync(RepositoryRequest request, CancellationToken cancellationToken)
        {
            Guard.NotNull(request, nameof(request));
            var result = new GitConnectionTestResult();
            ValidationResult validation = Validate(request, RepositoryOperation.Test);
            if (!validation.IsValid)
            {
                result.ErrorKind = "Validation";
                result.ErrorMessage = "The repository settings are incomplete or invalid.";
                result.ErrorHint = string.Join(Environment.NewLine, validation.Errors.Select(e => "• " + e));
                return result;
            }

            RepositorySettings s = request.Settings;
            Stopwatch stopwatch = Stopwatch.StartNew();
            GitApiContext context = null;
            try
            {
                context = await CreateContextAsync(request, cancellationToken).ConfigureAwait(false);
                IGitRepositoryProvider provider = _providers.Get(s.Provider);

                GitIdentity identity = await provider.GetIdentityAsync(context, cancellationToken).ConfigureAwait(false);
                if (identity != null)
                {
                    result.AuthenticatedUser = identity.Login;
                    result.TokenScopes = identity.Scopes;
                }

                result.RateLimit = await provider.GetRateLimitAsync(context, cancellationToken).ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(s.RepositoryOwner) && !string.IsNullOrWhiteSpace(s.RepositoryName))
                {
                    result.Repository = await provider.GetRepositoryAsync(context, s.RepositoryOwner.Trim(), s.RepositoryName.Trim(), cancellationToken).ConfigureAwait(false);
                    result.Branches = await provider.ListBranchesAsync(context, s.RepositoryOwner.Trim(), s.RepositoryName.Trim(),
                        result.Repository.DefaultBranch, MaxBranches, cancellationToken).ConfigureAwait(false);
                }

                result.Succeeded = true;
                _logger.Information("Repository connection test to {Api} succeeded (user {User}, repository {Repository}, {Branches} branches)",
                    context.ApiBaseUri.Host, result.AuthenticatedUser ?? "anonymous", s.FullName ?? "-", result.Branches == null ? 0 : result.Branches.Count);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                result.WasCancelled = true;
                result.ErrorMessage = "The repository test was cancelled.";
            }
            catch (GitProviderException ex)
            {
                FillError(result, ex, context, s);
            }
            finally
            {
                result.Duration = stopwatch.Elapsed;
            }

            if (!result.WasCancelled)
            {
                await _audit.RecordAsync(AuditCategories.Repository, "TestRepositoryConnection",
                    result.Succeeded ? AuditOutcomes.Success : AuditOutcomes.Failure,
                    DescribeForAudit(s, result.AuthenticatedUser) + (result.Succeeded ? string.Empty : "; Error=" + result.ErrorKind + " " + result.ErrorMessage),
                    CancellationToken.None).ConfigureAwait(false);
            }

            return result;
        }

        public Task<OperationResult<IReadOnlyList<GitRepositoryInfo>>> ListRepositoriesAsync(RepositoryRequest request, CancellationToken cancellationToken)
        {
            return RunAsync(request, RepositoryOperation.ListRepositories, cancellationToken, (provider, context, s) =>
                provider.ListRepositoriesAsync(context, (s.RepositoryOwner ?? string.Empty).Trim(), MaxRepositories, cancellationToken));
        }

        public Task<OperationResult<IReadOnlyList<GitBranchInfo>>> ListBranchesAsync(RepositoryRequest request, CancellationToken cancellationToken)
        {
            return RunAsync(request, RepositoryOperation.ListBranches, cancellationToken, async (provider, context, s) =>
            {
                GitRepositoryInfo repository = await provider.GetRepositoryAsync(context, s.RepositoryOwner.Trim(), s.RepositoryName.Trim(), cancellationToken).ConfigureAwait(false);
                return await provider.ListBranchesAsync(context, s.RepositoryOwner.Trim(), s.RepositoryName.Trim(), repository.DefaultBranch, MaxBranches, cancellationToken).ConfigureAwait(false);
            });
        }

        public Task<OperationResult<RepositorySnapshot>> LoadContentsAsync(RepositoryRequest request, CancellationToken cancellationToken)
        {
            return RunAsync(request, RepositoryOperation.LoadContents, cancellationToken,
                (provider, context, s) => LoadSnapshotAsync(provider, context, s, cancellationToken));
        }

        public async Task<UseRepositoryResult> UseRepositoryAsync(RepositoryRequest request, RepositorySnapshot snapshot, CancellationToken cancellationToken)
        {
            Guard.NotNull(request, nameof(request));
            ValidationResult validation = Validate(request, RepositoryOperation.Save);
            RepositorySettings settings = Normalize(request.Settings);
            if (validation.IsValid && !Matches(snapshot, settings))
            {
                validation.AddError(RepositoryFields.Branch, "Load the branch contents (repository, branch) before using the selection.");
            }
            else if (validation.IsValid && !snapshot.FolderExists(settings.ScriptFolderPath))
            {
                validation.AddError(RepositoryFields.ScriptFolder, "The folder '" + settings.ScriptFolderPath + "' does not exist on branch " + settings.BranchName + ".");
            }

            if (!validation.IsValid)
            {
                return new UseRepositoryResult { Validation = validation, Message = "Correct the highlighted fields." };
            }

            string refusal = await _authorization.AuthorizeAsync(AppPermission.ManageRepositories, settings.RepositoryOwner + "/" + settings.RepositoryName, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return new UseRepositoryResult { Validation = validation, Message = refusal };
            }

            string token = await ResolveTokenAsync(request, cancellationToken).ConfigureAwait(false);
            string protectedToken = string.IsNullOrEmpty(token) ? null : _protector.Protect(token);
            token = null;

            var result = new UseRepositoryResult { Validation = validation };
            if (_appDatabase.IsConfigured)
            {
                try
                {
                    result.Profile = await SaveProfileAsync(request, settings, protectedToken, snapshot.CommitSha, cancellationToken).ConfigureAwait(false);
                    result.ProfileSaved = true;
                }
                catch (RepositoryConflictException ex)
                {
                    result.Message = ex.Message;
                    result.Validation = new ValidationResult().AddError(ex.Kind == ConflictKind.DuplicateName ? RepositoryFields.ProfileName : null, ex.Message);
                    return result;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    result.ProfileWarning = "The repository is selected, but the profile could not be saved because the application database is unavailable ("
                                            + ex.Message + "). The selection is active for this session only.";
                    _logger.Warning(ex, "Repository profile could not be saved");
                }
            }
            else
            {
                result.ProfileWarning = "Selected for this session only: the application database is not configured, so repository profiles cannot be saved.";
            }

            result.Repository = Activate(settings, protectedToken, snapshot, result.Profile == null ? (int?)null : result.Profile.RepositoryProfileId);
            result.Succeeded = true;
            result.Message = string.Format(CultureInfo.CurrentCulture, "Using {0} @ {1}, folder '{2}' ({3} SQL script(s), commit {4}).",
                settings.FullName, settings.BranchName, DisplayFolder(settings.ScriptFolderPath), result.Repository.SqlFiles.Count, FormatHelper.ShortSha(snapshot.CommitSha));
            await _audit.RecordAsync(AuditCategories.Repository, "UseRepository", AuditOutcomes.Success,
                DescribeForAudit(settings, null) + "; Folder=" + DisplayFolder(settings.ScriptFolderPath) + "; Commit=" + snapshot.CommitSha
                + "; SqlFiles=" + result.Repository.SqlFiles.Count + "; ProfileSaved=" + result.ProfileSaved, CancellationToken.None).ConfigureAwait(false);
            return result;
        }

        public async Task<UseRepositoryResult> ActivateProfileAsync(int repositoryProfileId, CancellationToken cancellationToken)
        {
            if (!_appDatabase.IsConfigured)
            {
                return new UseRepositoryResult { Message = "Saved repositories are not available: the application database is not configured." };
            }

            RepositoryProfile profile = await _profiles.GetAsync(repositoryProfileId, _currentUser.UserName, cancellationToken).ConfigureAwait(false);
            if (profile == null)
            {
                return new UseRepositoryResult { Message = "The repository profile no longer exists." };
            }

            string protectedToken = profile.ProtectedToken;
            string token = null;
            if (protectedToken != null)
            {
                try
                {
                    token = _protector.Unprotect(protectedToken);
                }
                catch (System.Security.Cryptography.CryptographicException)
                {
                    return new UseRepositoryResult
                    {
                        Profile = StripToken(profile),
                        TokenRequired = true,
                        Message = "The saved access token cannot be decrypted by this Windows account or computer. Enter the token again."
                    };
                }
            }

            UseRepositoryResult result = await RefreshAsync(profile.Settings, token, protectedToken, profile.RepositoryProfileId, profile.LastCommitSha, cancellationToken).ConfigureAwait(false);
            result.Profile = StripToken(profile);
            result.ProfileSaved = true;
            if (!result.Succeeded && result.Hint != null && !profile.HasSavedToken && result.Message.IndexOf("not found", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                result.TokenRequired = true;
            }

            return result;
        }

        public async Task<UseRepositoryResult> RefreshActiveAsync(CancellationToken cancellationToken)
        {
            ActiveRepository active = _activeRepository.Current;
            if (active == null)
            {
                return new UseRepositoryResult { Message = "No repository is selected." };
            }

            string token = active.ProtectedToken == null ? null : _protector.Unprotect(active.ProtectedToken);
            return await RefreshAsync(active.Settings, token, active.ProtectedToken, active.RepositoryProfileId, active.CommitSha, cancellationToken).ConfigureAwait(false);
        }

        public async Task<OperationResult<IReadOnlyList<RepositoryProfile>>> GetProfilesAsync(CancellationToken cancellationToken)
        {
            if (!_appDatabase.IsConfigured)
            {
                return OperationResult<IReadOnlyList<RepositoryProfile>>.Failure("Saved repositories are not available: the application database is not configured.");
            }

            try
            {
                return OperationResult<IReadOnlyList<RepositoryProfile>>.Success(
                    await _profiles.ListAsync(_currentUser.UserName, cancellationToken).ConfigureAwait(false));
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _logger.Warning(ex, "Repository profiles could not be loaded");
                return OperationResult<IReadOnlyList<RepositoryProfile>>.Failure("Saved repositories could not be loaded from the application database.", ex.Message);
            }
        }

        public async Task<OperationResult> DeleteProfileAsync(int repositoryProfileId, CancellationToken cancellationToken)
        {
            string refusal = await _authorization.AuthorizeAsync(AppPermission.ManageRepositories,
                "repository profile " + repositoryProfileId.ToString(CultureInfo.InvariantCulture), cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult.Failure(refusal);
            }

            try
            {
                bool deleted = await _profiles.DeleteAsync(repositoryProfileId, _currentUser.UserName, cancellationToken).ConfigureAwait(false);
                await _audit.RecordAsync(AuditCategories.Repository, "DeleteRepositoryProfile", deleted ? AuditOutcomes.Success : AuditOutcomes.Failure,
                    "ProfileId=" + repositoryProfileId.ToString(CultureInfo.InvariantCulture), CancellationToken.None).ConfigureAwait(false);
                return deleted ? OperationResult.Success("Repository profile deleted.") : OperationResult.Failure("The repository profile no longer exists.");
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _logger.Warning(ex, "Repository profile {ProfileId} could not be deleted", repositoryProfileId);
                return OperationResult.Failure("The repository profile could not be deleted.", ex.Message);
            }
        }

        public void ClearSelection()
        {
            ActiveRepository previous = _activeRepository.Current;
            if (previous == null)
            {
                return;
            }

            _activeRepository.Clear();
            _session.Update(s =>
            {
                s.RepositoryFullName = null;
                s.BranchName = null;
                s.ScriptFolderPath = null;
                s.CommitSha = null;
                s.LastSyncUtc = null;
                s.DownloadedScriptCount = 0;
                s.SelectedScriptCount = 0;
            });
            _logger.Information("Repository selection {Repository} cleared", previous.FullName);
        }

        // ------------------------------------------------------------------ internals

        private async Task<UseRepositoryResult> RefreshAsync(RepositorySettings settings, string token, string protectedToken, int? profileId,
                                                             string previousCommitSha, CancellationToken cancellationToken)
        {
            var result = new UseRepositoryResult();
            GitApiContext context = null;
            try
            {
                context = new GitApiContext(settings.ApiBaseUrl, token);
                RepositorySnapshot snapshot = await LoadSnapshotAsync(_providers.Get(settings.Provider), context, settings, cancellationToken).ConfigureAwait(false);
                if (!snapshot.FolderExists(settings.ScriptFolderPath))
                {
                    result.FolderMissing = true;
                    result.Message = "The script folder '" + DisplayFolder(settings.ScriptFolderPath) + "' no longer exists on branch " + settings.BranchName + ". Select another folder.";
                    return result;
                }

                result.CommitChanged = previousCommitSha != null && !string.Equals(previousCommitSha, snapshot.CommitSha, StringComparison.OrdinalIgnoreCase);
                result.Repository = Activate(Normalize(settings), protectedToken, snapshot, profileId);
                result.Succeeded = true;
                result.Message = string.Format(CultureInfo.CurrentCulture, "{0} @ {1}: commit {2}{3}, {4} SQL script(s) in '{5}'.",
                    settings.FullName, settings.BranchName, FormatHelper.ShortSha(snapshot.CommitSha), result.CommitChanged ? " (new commits since last refresh)" : string.Empty,
                    result.Repository.SqlFiles.Count, DisplayFolder(settings.ScriptFolderPath));

                if (profileId.HasValue && _appDatabase.IsConfigured)
                {
                    try
                    {
                        await _profiles.MarkRefreshedAsync(profileId.Value, _currentUser.UserName, snapshot.CommitSha, CancellationToken.None).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        _logger.Debug("Repository refresh could not be recorded: {Error}", ex.Message);
                    }
                }

                await _audit.RecordAsync(AuditCategories.Repository, "RefreshRepository", AuditOutcomes.Success,
                    DescribeForAudit(settings, null) + "; Commit=" + snapshot.CommitSha + "; CommitChanged=" + result.CommitChanged, CancellationToken.None).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                result.Message = "Cancelled.";
            }
            catch (GitProviderException ex)
            {
                result.Message = ex.Message;
                result.Hint = GitErrorAdvisor.GetHint(ex, context != null && context.HasToken, context == null ? null : context.ApiBaseUri.Host);
                result.TokenRequired = ex.Kind == GitErrorKind.Unauthorized;
                _logger.Warning("Refreshing {Repository} failed: {Kind} {Error}", settings.FullName, ex.Kind, ex.Message);
            }

            return result;
        }

        private async Task<RepositorySnapshot> LoadSnapshotAsync(IGitRepositoryProvider provider, GitApiContext context, RepositorySettings settings, CancellationToken cancellationToken)
        {
            string owner = settings.RepositoryOwner.Trim();
            string name = settings.RepositoryName.Trim();
            string branchName = settings.BranchName.Trim();

            GitRepositoryInfo repository = await provider.GetRepositoryAsync(context, owner, name, cancellationToken).ConfigureAwait(false);
            IReadOnlyList<GitBranchInfo> branches = await provider.ListBranchesAsync(context, owner, name, repository.DefaultBranch, MaxBranches, cancellationToken).ConfigureAwait(false);
            GitBranchInfo branch = branches.FirstOrDefault(b => string.Equals(b.Name, branchName, StringComparison.Ordinal));
            if (branch == null || !GitNameRules.IsValidCommitSha(branch.CommitSha))
            {
                throw new GitProviderException(GitErrorKind.NotFound, "Branch '" + branchName + "' was not found in " + repository.FullName + ".");
            }

            GitCommitInfo commit = await provider.GetCommitAsync(context, owner, name, branch.CommitSha, cancellationToken).ConfigureAwait(false);
            GitTree tree = await provider.GetTreeAsync(context, owner, name, branch.CommitSha, cancellationToken).ConfigureAwait(false);
            var snapshot = new RepositorySnapshot(repository, branch, commit, tree.Entries, tree.Truncated, _clock.UtcNow);
            if (snapshot.UnsafePaths.Count > 0)
            {
                _logger.Warning("{Count} repository path(s) in {Repository} were ignored because they are not safe local paths (first: {Path})",
                    snapshot.UnsafePaths.Count, repository.FullName, snapshot.UnsafePaths[0]);
            }

            _logger.Information("Loaded {Repository} @ {Branch} commit {Sha}: {Entries} entries, {Folders} folders{Truncated}",
                repository.FullName, branchName, FormatHelper.ShortSha(branch.CommitSha), snapshot.Entries.Count, snapshot.Folders.Count,
                snapshot.Truncated ? " (TRUNCATED by provider)" : string.Empty);
            return snapshot;
        }

        private async Task<OperationResult<T>> RunAsync<T>(RepositoryRequest request, RepositoryOperation operation, CancellationToken cancellationToken,
                                                           Func<IGitRepositoryProvider, GitApiContext, RepositorySettings, Task<T>> action)
        {
            Guard.NotNull(request, nameof(request));
            ValidationResult validation = Validate(request, operation);
            if (!validation.IsValid)
            {
                return OperationResult<T>.Failure(string.Join(Environment.NewLine, validation.Errors));
            }

            GitApiContext context = null;
            try
            {
                context = await CreateContextAsync(request, cancellationToken).ConfigureAwait(false);
                T value = await action(_providers.Get(request.Settings.Provider), context, request.Settings).ConfigureAwait(false);
                return OperationResult<T>.Success(value);
            }
            catch (GitProviderException ex)
            {
                _logger.Warning("{Operation} for {Repository} failed: {Kind} {Error}", operation, request.Settings.FullName ?? "-", ex.Kind, ex.Message);
                return OperationResult<T>.Failure(ex.Message, GitErrorAdvisor.GetHint(ex, context != null && context.HasToken, context == null ? null : context.ApiBaseUri.Host));
            }
        }

        private async Task<GitApiContext> CreateContextAsync(RepositoryRequest request, CancellationToken cancellationToken)
        {
            string token = await ResolveTokenAsync(request, cancellationToken).ConfigureAwait(false);
            return new GitApiContext(request.Settings.ApiBaseUrl, token);
        }

        /// <summary>Typed token first; otherwise the saved token of the existing profile; otherwise anonymous.</summary>
        private async Task<string> ResolveTokenAsync(RepositoryRequest request, CancellationToken cancellationToken)
        {
            if (request.HasTypedToken)
            {
                return request.Token.Trim();
            }

            RepositoryProfile existing = request.ExistingProfile;
            if (existing == null || !existing.HasSavedToken)
            {
                return null;
            }

            string protectedToken = existing.ProtectedToken;
            if (protectedToken == null && _appDatabase.IsConfigured)
            {
                RepositoryProfile stored = await _profiles.GetAsync(existing.RepositoryProfileId, _currentUser.UserName, cancellationToken).ConfigureAwait(false);
                protectedToken = stored == null ? null : stored.ProtectedToken;
            }

            return protectedToken == null ? null : _protector.Unprotect(protectedToken);
        }

        private async Task<RepositoryProfile> SaveProfileAsync(RepositoryRequest request, RepositorySettings settings, string protectedToken, string commitSha, CancellationToken cancellationToken)
        {
            RepositoryProfile existing = request.ExistingProfile;
            PasswordUpdate tokenUpdate = !request.RememberToken ? PasswordUpdate.Clear
                : request.HasTypedToken ? PasswordUpdate.Replace
                : PasswordUpdate.Keep;

            var profile = new RepositoryProfile
            {
                RepositoryProfileId = existing != null ? existing.RepositoryProfileId : 0,
                RowVersion = existing != null ? existing.RowVersion : null,
                OwnerUserName = _currentUser.UserName,
                Settings = settings,
                ProtectedToken = tokenUpdate == PasswordUpdate.Replace ? protectedToken : null,
                LastCommitSha = commitSha
            };

            RepositoryProfile saved = await _profiles.SaveAsync(profile, tokenUpdate, _currentUser.UserName, cancellationToken).ConfigureAwait(false);
            await _audit.RecordAsync(AuditCategories.Repository, existing == null ? "CreateRepositoryProfile" : "UpdateRepositoryProfile", AuditOutcomes.Success,
                "Profile=" + saved.ProfileName + "; " + DescribeForAudit(saved.Settings, null) + "; TokenStored=" + saved.HasSavedToken, CancellationToken.None).ConfigureAwait(false);
            return StripToken(saved);
        }

        private ActiveRepository Activate(RepositorySettings settings, string protectedToken, RepositorySnapshot snapshot, int? profileId)
        {
            var active = new ActiveRepository
            {
                RepositoryProfileId = profileId,
                Settings = settings,
                ProtectedToken = protectedToken,
                Snapshot = snapshot,
                ActivatedUtc = _clock.UtcNow
            };

            ActiveRepository previous = _activeRepository.Current;
            bool sameScripts = previous != null
                               && string.Equals(previous.FullName, active.FullName, StringComparison.OrdinalIgnoreCase)
                               && string.Equals(previous.Settings.BranchName, settings.BranchName, StringComparison.Ordinal)
                               && string.Equals(previous.Settings.ScriptFolderPath, settings.ScriptFolderPath, StringComparison.Ordinal)
                               && string.Equals(previous.CommitSha, snapshot.CommitSha, StringComparison.OrdinalIgnoreCase);

            _activeRepository.Set(active);
            _session.Update(s =>
            {
                s.RepositoryFullName = active.FullName;
                s.BranchName = settings.BranchName;
                s.ScriptFolderPath = DisplayFolder(settings.ScriptFolderPath);
                s.CommitSha = snapshot.CommitSha;
                s.LastSyncUtc = snapshot.RetrievedUtc;
                if (!sameScripts)
                {
                    // A different repository, branch, folder or commit invalidates downloaded scripts and selections.
                    s.DownloadedScriptCount = 0;
                    s.SelectedScriptCount = 0;
                }
            });
            _logger.Information("Repository selection: {Repository} @ {Branch}, folder '{Folder}', commit {Sha}, {Count} SQL script(s)",
                active.FullName, settings.BranchName, DisplayFolder(settings.ScriptFolderPath), FormatHelper.ShortSha(snapshot.CommitSha), active.SqlFiles.Count);
            return active;
        }

        private void FillError(GitConnectionTestResult result, GitProviderException ex, GitApiContext context, RepositorySettings settings)
        {
            result.ErrorKind = ex.Kind.ToString();
            result.StatusCode = ex.StatusCode.HasValue ? (int?)ex.StatusCode.Value : null;
            result.ErrorMessage = ex.Message;
            result.ErrorHint = GitErrorAdvisor.GetHint(ex, context != null && context.HasToken, context == null ? null : context.ApiBaseUri.Host);
            _logger.Warning("Repository connection test for {Repository} failed: {Kind} {Error}", settings.FullName ?? "-", ex.Kind, ex.Message);
        }

        private static bool Matches(RepositorySnapshot snapshot, RepositorySettings settings)
        {
            return snapshot != null && snapshot.Repository != null && snapshot.Branch != null
                   && string.Equals(snapshot.Repository.FullName, settings.FullName, StringComparison.OrdinalIgnoreCase)
                   && string.Equals(snapshot.Branch.Name, settings.BranchName, StringComparison.Ordinal);
        }

        private static RepositorySettings Normalize(RepositorySettings settings)
        {
            RepositorySettings copy = settings.Clone();
            copy.ProfileName = string.IsNullOrWhiteSpace(copy.ProfileName) ? null : copy.ProfileName.Trim();
            copy.ApiBaseUrl = (copy.ApiBaseUrl ?? GitHubDefaults.ApiBaseUrl).Trim().TrimEnd('/');
            copy.RepositoryOwner = (copy.RepositoryOwner ?? string.Empty).Trim();
            copy.RepositoryName = (copy.RepositoryName ?? string.Empty).Trim();
            copy.BranchName = (copy.BranchName ?? string.Empty).Trim();
            copy.ScriptFolderPath = GitNameRules.NormalizeFolder(copy.ScriptFolderPath);
            return copy;
        }

        private static RepositoryProfile StripToken(RepositoryProfile profile)
        {
            profile.HasSavedToken = profile.HasSavedToken || profile.ProtectedToken != null;
            profile.ProtectedToken = null;
            return profile;
        }

        public static string DisplayFolder(string folder)
        {
            return string.IsNullOrEmpty(folder) ? "/" : folder;
        }

        private static string DescribeForAudit(RepositorySettings settings, string user)
        {
            return string.Format(CultureInfo.InvariantCulture, "Provider={0}; Api={1}; Repository={2}; Branch={3}{4}",
                settings.Provider, settings.ApiBaseUrl, settings.FullName ?? "-", settings.BranchName ?? "-",
                user == null ? string.Empty : "; GitUser=" + user);
        }
    }
}
