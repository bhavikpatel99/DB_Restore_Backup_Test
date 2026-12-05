using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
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
using DatabaseBackupRestoreTool.Data.GitHub;
using DatabaseBackupRestoreTool.Data.LocalScripts;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>
    /// Keeps &lt;ScriptsFolder&gt;\&lt;Repository&gt;\&lt;Branch&gt; in step with the selected repository folder.
    /// Rules:
    /// <list type="bullet">
    /// <item>Files are compared by Git blob SHA (local content vs. manifest vs. repository).</item>
    /// <item>Downloads are verified against their blob SHA before they are written; writes are atomic and confined to the folder.</item>
    /// <item>Local edits are never overwritten and local files never deleted without explicit confirmation per file.</item>
    /// <item>A folder that belongs to another repository folder or server is archived (renamed), never deleted.</item>
    /// <item>Nothing is executed.</item>
    /// </list>
    /// </summary>
    public sealed class ScriptWorkspaceService : IScriptWorkspaceService
    {
        /// <summary>Largest script that is downloaded or read (SQL scripts are far smaller in practice).</summary>
        public const long MaxScriptBytes = 25L * 1024 * 1024;

        /// <summary>Largest content shown in the preview.</summary>
        public const int MaxPreviewChars = 2 * 1024 * 1024;

        private const int DownloadParallelism = 4;

        private readonly IActiveRepositoryContext _activeRepository;
        private readonly IGitProviderFactory _providers;
        private readonly ILocalScriptStore _store;
        private readonly AppSettings _settings;
        private readonly IAppSessionContext _session;
        private readonly IAuditService _audit;
        private readonly ICurrentUserService _currentUser;
        private readonly IAuthorizationService _authorization;
        private readonly IClock _clock;
        private readonly IAppLogger _logger;
        private readonly object _sync = new object();

        private ScriptWorkspace _current;
        private List<string> _selected = new List<string>();
        private string _selectionRoot;

        public ScriptWorkspaceService(
            IActiveRepositoryContext activeRepository,
            IGitProviderFactory providers,
            ILocalScriptStore store,
            AppSettings settings,
            IAppSessionContext session,
            IAuditService audit,
            ICurrentUserService currentUser,
            IAuthorizationService authorization,
            IClock clock,
            IAppLogger logger)
        {
            _activeRepository = Guard.NotNull(activeRepository, nameof(activeRepository));
            _providers = Guard.NotNull(providers, nameof(providers));
            _store = Guard.NotNull(store, nameof(store));
            _settings = Guard.NotNull(settings, nameof(settings));
            _session = Guard.NotNull(session, nameof(session));
            _audit = Guard.NotNull(audit, nameof(audit));
            _currentUser = Guard.NotNull(currentUser, nameof(currentUser));
            _authorization = Guard.NotNull(authorization, nameof(authorization));
            _clock = Guard.NotNull(clock, nameof(clock));
            _logger = Guard.NotNull(logger, nameof(logger)).ForContext<ScriptWorkspaceService>();
        }

        public event EventHandler WorkspaceChanged;

        public ScriptWorkspace Current
        {
            get
            {
                lock (_sync)
                {
                    return _current;
                }
            }
        }

        public IReadOnlyList<string> SelectedPaths
        {
            get
            {
                lock (_sync)
                {
                    return _selected.ToList();
                }
            }
        }

        public string GetLocalRoot()
        {
            ActiveRepository active = _activeRepository.Current;
            return active == null ? null : ResolveLocalRoot(active);
        }

        public async Task<OperationResult<ScriptWorkspace>> ScanAsync(CancellationToken cancellationToken)
        {
            ActiveRepository active = _activeRepository.Current;
            if (active == null || active.Snapshot == null)
            {
                return OperationResult<ScriptWorkspace>.Failure("No repository is selected. Select a repository, branch and script folder in Repository Management first.");
            }

            try
            {
                ScriptWorkspace workspace = await Task.Run(() => Scan(active, cancellationToken), cancellationToken).ConfigureAwait(false);
                Publish(workspace);
                return OperationResult<ScriptWorkspace>.Success(workspace);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Scanning the local scripts folder failed");
                return OperationResult<ScriptWorkspace>.Failure("The local scripts folder could not be read: " + ex.Message);
            }
        }

        public SyncPlan BuildPlan(ScriptWorkspace workspace)
        {
            Guard.NotNull(workspace, nameof(workspace));
            if (workspace.ManifestMismatch)
            {
                // After archiving, every repository file is downloaded fresh.
                return new SyncPlan { Workspace = workspace, Downloads = workspace.Files.Where(f => f.InRepository).ToList() };
            }

            return new SyncPlan
            {
                Workspace = workspace,
                Downloads = workspace.Files.Where(f => f.State == ScriptSyncState.NotDownloaded || f.State == ScriptSyncState.MissingLocally
                                                       || f.State == ScriptSyncState.ChangedInRepository).ToList(),
                LocalChanges = workspace.Files.Where(f => f.State == ScriptSyncState.ModifiedLocally || f.State == ScriptSyncState.Conflict).ToList(),
                RemovedFromRepository = workspace.Files.Where(f => f.State == ScriptSyncState.DeletedInRepository).ToList()
            };
        }

        public async Task<SyncResult> DownloadAsync(SyncPlan plan, SyncDecisions decisions, IProgress<SyncProgress> progress, CancellationToken cancellationToken)
        {
            Guard.NotNull(plan, nameof(plan));
            decisions = decisions ?? new SyncDecisions();
            ScriptWorkspace workspace = plan.Workspace;
            ActiveRepository active = workspace.Repository;
            string root = workspace.LocalRoot;
            var result = new SyncResult { CommitSha = active.CommitSha, LocalRoot = root };
            Stopwatch stopwatch = Stopwatch.StartNew();

            string refusal = await _authorization.AuthorizeAsync(AppPermission.DownloadScripts, active.FullName, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                result.Message = refusal;
                result.Failed.Add(new KeyValuePair<string, string>(root, refusal));
                return result;
            }

            if (plan.RequiresArchive)
            {
                if (!decisions.ArchiveExistingFolder)
                {
                    result.Message = "The local folder belongs to a different repository folder. Nothing was downloaded.";
                    result.Failed.Add(new KeyValuePair<string, string>(root, "Archiving the existing folder was not confirmed."));
                    return result;
                }

                result.ArchivedTo = await Task.Run(() => _store.ArchiveFolder(root), cancellationToken).ConfigureAwait(false);
                _logger.Information("Local scripts folder {Folder} archived to {Archive}", root, result.ArchivedTo);
                await _audit.RecordAsync(AuditCategories.Scripts, "ArchiveLocalScripts", AuditOutcomes.Info,
                    "Folder=" + root + "; ArchivedTo=" + result.ArchivedTo + "; Reason=" + workspace.MismatchReason, CancellationToken.None).ConfigureAwait(false);
            }

            var toDownload = plan.Downloads.ToList();
            foreach (ScriptFileInfo file in plan.LocalChanges)
            {
                if (decisions.OverwriteLocalChanges.Contains(file.RelativePath) && file.InRepository)
                {
                    toDownload.Add(file);
                }
                else
                {
                    result.KeptLocal.Add(file.RelativePath);
                }
            }

            GitApiContext context = _activeRepository.CreateApiContext();
            IGitRepositoryProvider provider = _providers.Get(active.Settings.Provider);
            ScriptManifest manifest = plan.RequiresArchive || workspace.Manifest == null ? NewManifest(active) : workspace.Manifest;
            var manifestFiles = manifest.Files.ToDictionary(f => f.RelativePath, StringComparer.Ordinal);
            var manifestLock = new object();
            int completed = 0;

            using (var throttle = new SemaphoreSlim(DownloadParallelism))
            {
                var tasks = toDownload.Select(async file =>
                {
                    await throttle.WaitAsync(cancellationToken).ConfigureAwait(false);
                    try
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        byte[] content = await provider.GetBlobAsync(context, active.Settings.RepositoryOwner, active.Settings.RepositoryName,
                            file.RepositoryBlobSha, MaxScriptBytes, cancellationToken).ConfigureAwait(false);
                        string actualSha = GitBlobHasher.ComputeBlobSha(content);
                        if (!string.Equals(actualSha, file.RepositoryBlobSha, StringComparison.OrdinalIgnoreCase))
                        {
                            throw new InvalidDataException("Integrity check failed: downloaded content does not match blob " + FormatHelper.ShortSha(file.RepositoryBlobSha) + ".");
                        }

                        await Task.Run(() => _store.WriteFileAtomic(root, file.RelativePath, content), cancellationToken).ConfigureAwait(false);
                        lock (manifestLock)
                        {
                            manifestFiles[file.RelativePath] = new ScriptManifestFile
                            {
                                RelativePath = file.RelativePath,
                                BlobSha = file.RepositoryBlobSha,
                                Size = content.Length,
                                CommitSha = active.CommitSha,
                                DownloadedUtc = _clock.UtcNow
                            };
                            if (!plan.RequiresArchive && (file.State == ScriptSyncState.ModifiedLocally || file.State == ScriptSyncState.Conflict))
                            {
                                result.Overwritten.Add(file.RelativePath);
                            }
                            else
                            {
                                result.Downloaded.Add(file.RelativePath);
                            }
                        }
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        // Recorded once below.
                    }
                    catch (Exception ex) when (ex is GitProviderException || ex is IOException || ex is UnauthorizedAccessException
                                               || ex is InvalidOperationException || ex is InvalidDataException)
                    {
                        lock (manifestLock)
                        {
                            result.Failed.Add(new KeyValuePair<string, string>(file.RelativePath, ex.Message));
                        }

                        _logger.Warning("Download of {Script} failed: {Error}", file.RelativePath, ex.Message);
                    }
                    finally
                    {
                        throttle.Release();
                        int done = Interlocked.Increment(ref completed);
                        if (progress != null)
                        {
                            progress.Report(new SyncProgress(done, toDownload.Count, file.RelativePath));
                        }
                    }
                }).ToList();

                try
                {
                    await Task.WhenAll(tasks).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    // Handled through the cancellation flag.
                }
            }

            result.Cancelled = cancellationToken.IsCancellationRequested;

            if (!result.Cancelled)
            {
                foreach (ScriptFileInfo file in plan.RemovedFromRepository)
                {
                    if (!decisions.DeleteRemovedFiles.Contains(file.RelativePath))
                    {
                        result.KeptLocal.Add(file.RelativePath);
                        continue;
                    }

                    try
                    {
                        await Task.Run(() => _store.DeleteFile(root, file.RelativePath)).ConfigureAwait(false);
                        manifestFiles.Remove(file.RelativePath);
                        result.Deleted.Add(file.RelativePath);
                    }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException)
                    {
                        result.Failed.Add(new KeyValuePair<string, string>(file.RelativePath, ex.Message));
                    }
                }
            }

            // Files already up to date are recorded with the current commit as well.
            foreach (ScriptFileInfo file in workspace.Files.Where(f => f.State == ScriptSyncState.UpToDate && !plan.RequiresArchive))
            {
                manifestFiles[file.RelativePath] = new ScriptManifestFile
                {
                    RelativePath = file.RelativePath,
                    BlobSha = file.RepositoryBlobSha,
                    Size = file.RepositorySize ?? 0,
                    CommitSha = active.CommitSha,
                    DownloadedUtc = manifestFiles.ContainsKey(file.RelativePath) ? manifestFiles[file.RelativePath].DownloadedUtc : _clock.UtcNow
                };
            }

            // Forget entries for scripts that no longer exist in the repository or on disk.
            var known = new HashSet<string>(workspace.Files.Select(f => f.RelativePath), StringComparer.Ordinal);
            foreach (string stale in manifestFiles.Keys.Where(k => !known.Contains(k)).ToList())
            {
                manifestFiles.Remove(stale);
            }

            manifest.RepositoryFullName = active.FullName;
            manifest.ApiBaseUrl = active.Settings.ApiBaseUrl;
            manifest.BranchName = active.Settings.BranchName;
            manifest.ScriptFolderPath = active.Settings.ScriptFolderPath;
            manifest.CommitSha = active.CommitSha;
            manifest.DownloadedUtc = _clock.UtcNow;
            manifest.DownloadedBy = _currentUser.UserName;
            manifest.Files = manifestFiles.Values.OrderBy(f => f.RelativePath, NaturalStringComparer.Instance).ToList();
            await Task.Run(() => _store.WriteManifest(root, manifest)).ConfigureAwait(false);

            result.Duration = stopwatch.Elapsed;
            result.Message = string.Format(CultureInfo.CurrentCulture, "{0} downloaded, {1} overwritten, {2} deleted, {3} kept local, {4} failed{5} (commit {6}, {7}).",
                result.Downloaded.Count, result.Overwritten.Count, result.Deleted.Count, result.KeptLocal.Count, result.Failed.Count,
                result.Cancelled ? ", cancelled" : string.Empty, FormatHelper.ShortSha(active.CommitSha), FormatHelper.FormatDuration(result.Duration));
            _logger.Information("Script download for {Repository} @ {Branch} into {Folder}: {Summary}", active.FullName, active.Settings.BranchName, root, result.Message);
            await _audit.RecordAsync(AuditCategories.Scripts, "DownloadScripts",
                result.Succeeded ? AuditOutcomes.Success : AuditOutcomes.Failure,
                "Repository=" + active.FullName + "; Branch=" + active.Settings.BranchName + "; Folder=" + RepositoryService.DisplayFolder(active.Settings.ScriptFolderPath)
                + "; Commit=" + active.CommitSha + "; Local=" + root + "; " + result.Message
                + (result.Overwritten.Count > 0 ? "; Overwritten=" + string.Join(",", result.Overwritten) : string.Empty)
                + (result.Deleted.Count > 0 ? "; Deleted=" + string.Join(",", result.Deleted) : string.Empty),
                CancellationToken.None).ConfigureAwait(false);

            await ScanAsync(CancellationToken.None).ConfigureAwait(false);
            return result;
        }

        public async Task<OperationResult<ScriptPreview>> PreviewAsync(ScriptFileInfo file, CancellationToken cancellationToken)
        {
            Guard.NotNull(file, nameof(file));
            try
            {
                ScriptWorkspace workspace = Current;
                byte[] content;
                string source;
                if (file.LocalExists && workspace != null)
                {
                    content = await Task.Run(() => _store.ReadFile(workspace.LocalRoot, file.RelativePath, MaxScriptBytes), cancellationToken).ConfigureAwait(false);
                    source = "Local file";
                }
                else if (file.InRepository)
                {
                    content = await DownloadVerifiedAsync(file, cancellationToken).ConfigureAwait(false);
                    source = "Repository (commit " + FormatHelper.ShortSha(_activeRepository.Current.CommitSha) + ")";
                }
                else
                {
                    return OperationResult<ScriptPreview>.Failure("The script is neither available locally nor in the repository.");
                }

                DecodedText decoded = TextFileDecoder.Decode(content);
                string text = decoded.Text;
                bool truncated = text.Length > MaxPreviewChars;
                return OperationResult<ScriptPreview>.Success(new ScriptPreview
                {
                    File = file,
                    Text = truncated ? text.Substring(0, MaxPreviewChars) : text,
                    Truncated = truncated,
                    EncodingName = decoded.EncodingName,
                    LineCount = TextDiff.SplitLines(text).Length,
                    Size = content.Length,
                    Source = source
                });
            }
            catch (GitProviderException ex)
            {
                return OperationResult<ScriptPreview>.Failure(ex.Message, GitErrorAdvisor.GetHint(ex, true, null));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException || ex is InvalidDataException)
            {
                return OperationResult<ScriptPreview>.Failure("The script could not be read: " + ex.Message);
            }
        }

        public async Task<OperationResult<ScriptComparison>> CompareAsync(ScriptFileInfo file, CancellationToken cancellationToken)
        {
            Guard.NotNull(file, nameof(file));
            ScriptWorkspace workspace = Current;
            if (!file.LocalExists || !file.InRepository || workspace == null)
            {
                return OperationResult<ScriptComparison>.Failure("Comparison needs both a local copy and a repository version of the script.");
            }

            try
            {
                byte[] local = await Task.Run(() => _store.ReadFile(workspace.LocalRoot, file.RelativePath, MaxScriptBytes), cancellationToken).ConfigureAwait(false);
                byte[] remote = await DownloadVerifiedAsync(file, cancellationToken).ConfigureAwait(false);
                DecodedText localText = TextFileDecoder.Decode(local);
                DecodedText remoteText = TextFileDecoder.Decode(remote);
                var comparison = new ScriptComparison
                {
                    File = file,
                    LocalEncoding = localText.EncodingName,
                    RepositoryEncoding = remoteText.EncodingName,
                    Identical = local.SequenceEqual(remote)
                };

                if (!comparison.Identical)
                {
                    string[] remoteLines = TextDiff.SplitLines(remoteText.Text);
                    string[] localLines = TextDiff.SplitLines(localText.Text);
                    comparison.LineEndingsOnly = remoteLines.SequenceEqual(localLines, StringComparer.Ordinal);
                    if (!comparison.LineEndingsOnly)
                    {
                        TextDiff.Result diff = TextDiff.Unified(remoteLines, localLines,
                            "repository/" + file.RelativePath + " (commit " + FormatHelper.ShortSha(_activeRepository.Current.CommitSha) + ")",
                            "local/" + file.RelativePath);
                        comparison.TooLargeForDiff = diff.TooLarge;
                        comparison.UnifiedDiff = diff.Unified;
                        comparison.AddedLines = diff.Added;
                        comparison.RemovedLines = diff.Removed;
                    }
                }

                return OperationResult<ScriptComparison>.Success(comparison);
            }
            catch (GitProviderException ex)
            {
                return OperationResult<ScriptComparison>.Failure(ex.Message, GitErrorAdvisor.GetHint(ex, true, null));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException || ex is InvalidDataException)
            {
                return OperationResult<ScriptComparison>.Failure("The script could not be compared: " + ex.Message);
            }
        }

        public IReadOnlyList<string> SetSelection(IEnumerable<string> relativePaths)
        {
            ScriptWorkspace workspace = Current;
            List<string> selection;
            lock (_sync)
            {
                var requested = new HashSet<string>(relativePaths ?? Enumerable.Empty<string>(), StringComparer.Ordinal);
                selection = workspace == null
                    ? new List<string>()
                    : workspace.Files.Where(f => f.LocalExists && requested.Contains(f.RelativePath)).OrderBy(f => f.Order).Select(f => f.RelativePath).ToList();
                _selected = selection;
            }

            _session.Update(s => s.SelectedScriptCount = selection.Count);
            RaiseChanged();
            return selection;
        }

        // ------------------------------------------------------------------ internals

        private async Task<byte[]> DownloadVerifiedAsync(ScriptFileInfo file, CancellationToken cancellationToken)
        {
            ActiveRepository active = _activeRepository.Current;
            if (active == null)
            {
                throw new InvalidOperationException("No repository is selected.");
            }

            byte[] content = await _providers.Get(active.Settings.Provider).GetBlobAsync(_activeRepository.CreateApiContext(),
                active.Settings.RepositoryOwner, active.Settings.RepositoryName, file.RepositoryBlobSha, MaxScriptBytes, cancellationToken).ConfigureAwait(false);
            if (!string.Equals(GitBlobHasher.ComputeBlobSha(content), file.RepositoryBlobSha, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("Integrity check failed for " + file.RelativePath + ".");
            }

            return content;
        }

        /// <summary>&lt;ScriptsFolder&gt;\&lt;Repository&gt;\&lt;Branch&gt;, disambiguated when another owner or branch already uses the folder.</summary>
        internal string ResolveLocalRoot(ActiveRepository active)
        {
            RepositorySettings s = active.Settings;
            string repositoryFolder = PathHelper.SanitizeFileName(s.RepositoryName, "repository");
            string branchFolder = PathHelper.SanitizeFileName(s.BranchName.Replace('/', '_'), "branch");

            string root = Path.Combine(_settings.ScriptsFolder, repositoryFolder, branchFolder);
            string problem;
            ScriptManifest manifest = _store.ReadManifest(root, out problem);
            if (manifest != null && !string.Equals(manifest.RepositoryFullName, s.FullName, StringComparison.OrdinalIgnoreCase))
            {
                repositoryFolder = PathHelper.SanitizeFileName(s.RepositoryName + " (" + s.RepositoryOwner + ")", "repository");
                root = Path.Combine(_settings.ScriptsFolder, repositoryFolder, branchFolder);
                manifest = _store.ReadManifest(root, out problem);
            }

            if (manifest != null && !string.Equals(manifest.BranchName, s.BranchName, StringComparison.Ordinal))
            {
                root = Path.Combine(_settings.ScriptsFolder, repositoryFolder, branchFolder + "_" + ShortHash(s.BranchName));
            }

            return Path.GetFullPath(root);
        }

        private ScriptWorkspace Scan(ActiveRepository active, CancellationToken cancellationToken)
        {
            string root = ResolveLocalRoot(active);
            var problems = new List<string>();
            string manifestProblem;
            ScriptManifest manifest = _store.ReadManifest(root, out manifestProblem);
            if (manifestProblem != null)
            {
                problems.Add(manifestProblem);
            }

            var workspace = new ScriptWorkspace { Repository = active, LocalRoot = root, Manifest = manifest, ScannedUtc = _clock.UtcNow };
            if (manifest != null)
            {
                if (!string.Equals(manifest.ScriptFolderPath ?? string.Empty, active.Settings.ScriptFolderPath ?? string.Empty, StringComparison.Ordinal))
                {
                    workspace.ManifestMismatch = true;
                    workspace.MismatchReason = "The local folder holds scripts from repository folder '" + RepositoryService.DisplayFolder(manifest.ScriptFolderPath)
                                               + "', not '" + RepositoryService.DisplayFolder(active.Settings.ScriptFolderPath) + "'.";
                }
                else if (!SameHost(manifest.ApiBaseUrl, active.Settings.ApiBaseUrl))
                {
                    workspace.ManifestMismatch = true;
                    workspace.MismatchReason = "The local folder holds scripts downloaded from another Git server (" + manifest.ApiBaseUrl + ").";
                }
            }

            string prefix = string.IsNullOrEmpty(active.Settings.ScriptFolderPath) ? string.Empty : active.Settings.ScriptFolderPath + "/";
            Dictionary<string, GitTreeEntry> repository = active.SqlFiles.ToDictionary(e => e.Path.Substring(prefix.Length), StringComparer.Ordinal);
            Dictionary<string, ScriptManifestFile> manifestFiles = manifest == null || workspace.ManifestMismatch
                ? new Dictionary<string, ScriptManifestFile>(StringComparer.Ordinal)
                : manifest.Files.GroupBy(f => f.RelativePath, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            Dictionary<string, LocalScriptFile> local = _store.ListSqlFiles(root).ToDictionary(f => f.RelativePath, StringComparer.Ordinal);

            var files = new List<ScriptFileInfo>();
            foreach (string path in repository.Keys.Union(local.Keys, StringComparer.Ordinal))
            {
                cancellationToken.ThrowIfCancellationRequested();
                GitTreeEntry repo;
                LocalScriptFile localFile;
                ScriptManifestFile recorded;
                repository.TryGetValue(path, out repo);
                local.TryGetValue(path, out localFile);
                manifestFiles.TryGetValue(path, out recorded);

                var info = new ScriptFileInfo
                {
                    RelativePath = path,
                    RepositoryPath = repo == null ? null : repo.Path,
                    RepositoryBlobSha = repo == null ? null : repo.Sha,
                    RepositorySize = repo == null ? (long?)null : repo.Size,
                    ManifestBlobSha = recorded == null ? null : recorded.BlobSha
                };

                if (localFile != null)
                {
                    info.LocalExists = true;
                    info.LocalFullPath = localFile.FullPath;
                    info.LocalSize = localFile.Size;
                    info.LocalModifiedUtc = localFile.LastWriteUtc;
                    info.LocalReadOnly = localFile.IsReadOnly;
                    try
                    {
                        info.LocalBlobSha = GitBlobHasher.ComputeBlobSha(_store.ReadFile(root, path, MaxScriptBytes));
                    }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                    {
                        problems.Add(path + ": " + ex.Message);
                    }
                }

                info.State = DetermineState(info, workspace.ManifestMismatch);
                files.Add(info);
            }

            List<string> customOrder = manifest == null || workspace.ManifestMismatch ? null : manifest.ExecutionOrder;
            workspace.Files = ApplyExecutionOrder(files, customOrder);
            workspace.HasCustomOrder = customOrder != null && customOrder.Count > 0;

            workspace.Problems = problems;
            _logger.Information("Scanned {Folder}: {Total} script(s), {UpToDate} up to date, {NotDownloaded} not downloaded, {Changed} changed in repository, {Modified} modified locally, {Conflicts} conflicts",
                root, workspace.Files.Count, workspace.Count(ScriptSyncState.UpToDate), workspace.Count(ScriptSyncState.NotDownloaded),
                workspace.Count(ScriptSyncState.ChangedInRepository), workspace.Count(ScriptSyncState.ModifiedLocally), workspace.Count(ScriptSyncState.Conflict));
            return workspace;
        }

        /// <summary>
        /// Natural order of the relative paths, unless the user chose an order: listed scripts first in that order,
        /// then the others (for example scripts added to the repository later) in natural order.
        /// </summary>
        internal static List<ScriptFileInfo> ApplyExecutionOrder(IEnumerable<ScriptFileInfo> files, IList<string> customOrder)
        {
            List<ScriptFileInfo> natural = files.OrderBy(f => f.RelativePath, NaturalStringComparer.Instance).ToList();
            List<ScriptFileInfo> ordered = natural;
            if (customOrder != null && customOrder.Count > 0)
            {
                var rank = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (string path in customOrder)
                {
                    if (path != null && !rank.ContainsKey(path))
                    {
                        rank[path] = rank.Count;
                    }
                }

                ordered = natural
                    .Select((file, index) => new { File = file, Key = rank.ContainsKey(file.RelativePath) ? rank[file.RelativePath] : rank.Count + index })
                    .OrderBy(x => x.Key)
                    .Select(x => x.File)
                    .ToList();
            }

            for (int i = 0; i < ordered.Count; i++)
            {
                ordered[i].Order = i + 1;
            }

            return ordered;
        }

        public async Task<OperationResult<ScriptWorkspace>> SetExecutionOrderAsync(IReadOnlyList<string> orderedPaths, CancellationToken cancellationToken)
        {
            ActiveRepository active = _activeRepository.Current;
            if (active == null)
            {
                return OperationResult<ScriptWorkspace>.Failure("No repository is selected.");
            }

            string refusal = await _authorization.AuthorizeAsync(AppPermission.DownloadScripts, "execution order", cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult<ScriptWorkspace>.Failure(refusal);
            }

            string root = ResolveLocalRoot(active);
            string problem;
            ScriptManifest manifest = await Task.Run(() => _store.ReadManifest(root, out problem), cancellationToken).ConfigureAwait(false);
            ScriptWorkspace workspace = Current;
            if (manifest == null || workspace == null || workspace.ManifestMismatch || !string.Equals(workspace.LocalRoot, root, StringComparison.OrdinalIgnoreCase))
            {
                return OperationResult<ScriptWorkspace>.Failure("Download the scripts before changing their execution order.");
            }

            List<string> order = null;
            if (orderedPaths != null)
            {
                var known = new HashSet<string>(workspace.Files.Select(f => f.RelativePath), StringComparer.Ordinal);
                order = orderedPaths.Where(p => p != null && known.Contains(p)).Distinct(StringComparer.Ordinal).ToList();
                List<string> natural = workspace.Files.Select(f => f.RelativePath).OrderBy(p => p, NaturalStringComparer.Instance).ToList();
                if (order.Count == 0 || order.SequenceEqual(natural.Take(order.Count), StringComparer.Ordinal) && order.Count == natural.Count)
                {
                    order = null;
                }
            }

            manifest.ExecutionOrder = order;
            await Task.Run(() => _store.WriteManifest(root, manifest), cancellationToken).ConfigureAwait(false);
            _logger.Information("Execution order for {Folder} {Change}", root, order == null ? "reset to the natural order" : "changed by the user");
            return await ScanAsync(cancellationToken).ConfigureAwait(false);
        }

        internal static ScriptSyncState DetermineState(ScriptFileInfo file, bool manifestMismatch)
        {
            if (file.InRepository)
            {
                if (!file.LocalExists)
                {
                    return file.ManifestBlobSha != null ? ScriptSyncState.MissingLocally : ScriptSyncState.NotDownloaded;
                }

                if (string.Equals(file.LocalBlobSha, file.RepositoryBlobSha, StringComparison.OrdinalIgnoreCase))
                {
                    return ScriptSyncState.UpToDate;
                }

                string baseline = manifestMismatch ? null : file.ManifestBlobSha;
                bool localChanged = baseline == null || !string.Equals(file.LocalBlobSha, baseline, StringComparison.OrdinalIgnoreCase);
                bool repositoryChanged = baseline != null && !string.Equals(file.RepositoryBlobSha, baseline, StringComparison.OrdinalIgnoreCase);
                if (repositoryChanged && !localChanged)
                {
                    return ScriptSyncState.ChangedInRepository;
                }

                return repositoryChanged ? ScriptSyncState.Conflict : ScriptSyncState.ModifiedLocally;
            }

            return file.ManifestBlobSha != null ? ScriptSyncState.DeletedInRepository : ScriptSyncState.LocalOnly;
        }

        private void Publish(ScriptWorkspace workspace)
        {
            List<string> selection;
            lock (_sync)
            {
                bool sameFolder = string.Equals(_selectionRoot, workspace.LocalRoot, StringComparison.OrdinalIgnoreCase);
                _current = workspace;
                _selectionRoot = workspace.LocalRoot;
                var available = new HashSet<string>(workspace.Files.Where(f => f.LocalExists).Select(f => f.RelativePath), StringComparer.Ordinal);
                _selected = sameFolder ? _selected.Where(available.Contains).ToList() : new List<string>();
                selection = _selected;
            }

            _session.Update(s =>
            {
                s.DownloadedScriptCount = workspace.AvailableCount;
                s.SelectedScriptCount = selection.Count;
                if (workspace.Manifest != null && !workspace.ManifestMismatch)
                {
                    s.LastSyncUtc = workspace.Manifest.DownloadedUtc;
                }
            });
            RaiseChanged();
        }

        private ScriptManifest NewManifest(ActiveRepository active)
        {
            return new ScriptManifest
            {
                RepositoryFullName = active.FullName,
                ApiBaseUrl = active.Settings.ApiBaseUrl,
                BranchName = active.Settings.BranchName,
                ScriptFolderPath = active.Settings.ScriptFolderPath
            };
        }

        private static bool SameHost(string first, string second)
        {
            Uri a;
            Uri b;
            return Uri.TryCreate(first ?? string.Empty, UriKind.Absolute, out a) && Uri.TryCreate(second ?? string.Empty, UriKind.Absolute, out b)
                ? string.Equals(a.Host, b.Host, StringComparison.OrdinalIgnoreCase)
                : string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
        }

        private static string ShortHash(string value)
        {
            using (SHA1 sha1 = SHA1.Create())
            {
                byte[] hash = sha1.ComputeHash(Encoding.UTF8.GetBytes(value));
                return BitConverter.ToString(hash, 0, 3).Replace("-", string.Empty).ToLowerInvariant();
            }
        }

        private void RaiseChanged()
        {
            EventHandler handler = WorkspaceChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }
}
