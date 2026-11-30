using System;
using System.Collections.Generic;
using System.Linq;
using DatabaseBackupRestoreTool.Business.Validators;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Models
{
    /// <summary>Input for repository operations.</summary>
    public sealed class RepositoryRequest
    {
        public RepositorySettings Settings { get; set; }

        /// <summary>Token typed by the user; empty means "use the saved token of ExistingProfile" or anonymous access.</summary>
        public string Token { get; set; }

        public RepositoryProfile ExistingProfile { get; set; }

        public bool RememberToken { get; set; } = true;

        public bool HasTypedToken => !string.IsNullOrWhiteSpace(Token);
    }

    /// <summary>Owner/name (and API address) parsed from a repository URL or "owner/name".</summary>
    public sealed class ParsedRepositoryLocation
    {
        public string Owner { get; set; }
        public string Name { get; set; }
        public string WebHost { get; set; }

        /// <summary>API base address for the host (api.github.com, or https://host/api/v3 for GitHub Enterprise).</summary>
        public string ApiBaseUrl { get; set; }

        /// <summary>The input contained a user name or token; it must be entered in the token field instead.</summary>
        public bool ContainedCredentials { get; set; }
    }

    /// <summary>A folder of the repository tree with the number of .sql files it contains.</summary>
    public sealed class RepositoryFolder
    {
        /// <summary>'/'-separated path; "" for the repository root.</summary>
        public string Path { get; set; }

        public string Name => Path.Length == 0 ? "/" : Path.Substring(Path.LastIndexOf('/') + 1);

        public string ParentPath => Path.Length == 0 ? null : (Path.Contains("/") ? Path.Substring(0, Path.LastIndexOf('/')) : string.Empty);

        /// <summary>.sql files in this folder and all sub-folders.</summary>
        public int SqlFileCount { get; set; }

        /// <summary>.sql files directly in this folder.</summary>
        public int DirectSqlFileCount { get; set; }

        public long SqlBytes { get; set; }
    }

    /// <summary>
    /// Repository, branch, head commit and file tree at one point in time. Tree entries whose path is not
    /// safe to map onto the local file system, and symbolic links, are excluded and listed in <see cref="UnsafePaths"/>.
    /// </summary>
    public sealed class RepositorySnapshot
    {
        private readonly Dictionary<string, RepositoryFolder> _folders;

        public RepositorySnapshot(GitRepositoryInfo repository, GitBranchInfo branch, GitCommitInfo commit,
                                  IEnumerable<GitTreeEntry> entries, bool truncated, DateTime retrievedUtc)
        {
            Repository = repository;
            Branch = branch;
            Commit = commit;
            Truncated = truncated;
            RetrievedUtc = retrievedUtc;

            var safe = new List<GitTreeEntry>();
            var unsafePaths = new List<string>();
            foreach (GitTreeEntry entry in entries ?? Enumerable.Empty<GitTreeEntry>())
            {
                if (GitNameRules.IsSafeRelativePath(entry.Path) && !entry.IsSymbolicLink)
                {
                    safe.Add(entry);
                }
                else
                {
                    unsafePaths.Add(entry.Path);
                }
            }

            Entries = safe;
            UnsafePaths = unsafePaths;
            _folders = BuildFolders(safe);
            Folders = _folders.Values.OrderBy(f => f.Path, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public GitRepositoryInfo Repository { get; }
        public GitBranchInfo Branch { get; }
        public GitCommitInfo Commit { get; }
        public IReadOnlyList<GitTreeEntry> Entries { get; }
        public IReadOnlyList<string> UnsafePaths { get; }
        public bool Truncated { get; }
        public DateTime RetrievedUtc { get; }

        /// <summary>All folders including the root (""), ordered by path.</summary>
        public IReadOnlyList<RepositoryFolder> Folders { get; }

        public string CommitSha => Commit != null && Commit.Sha != null ? Commit.Sha : (Branch == null ? null : Branch.CommitSha);

        public static bool IsSqlFile(string path)
        {
            return path != null && path.EndsWith(".sql", StringComparison.OrdinalIgnoreCase);
        }

        public bool FolderExists(string folder)
        {
            return folder != null && _folders.ContainsKey(folder);
        }

        public RepositoryFolder GetFolder(string folder)
        {
            RepositoryFolder result;
            return folder != null && _folders.TryGetValue(folder, out result) ? result : null;
        }

        /// <summary>.sql files in <paramref name="folder"/> and its sub-folders, ordered by path (ordinal, case-insensitive).</summary>
        public IReadOnlyList<GitTreeEntry> GetSqlFiles(string folder)
        {
            if (folder == null)
            {
                return new GitTreeEntry[0];
            }

            string prefix = folder.Length == 0 ? string.Empty : folder + "/";
            return Entries
                .Where(e => e.Type == GitTreeEntryType.Blob && IsSqlFile(e.Path) && e.Path.StartsWith(prefix, StringComparison.Ordinal))
                .OrderBy(e => e.Path, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static Dictionary<string, RepositoryFolder> BuildFolders(IEnumerable<GitTreeEntry> entries)
        {
            var folders = new Dictionary<string, RepositoryFolder>(StringComparer.Ordinal) { { string.Empty, new RepositoryFolder { Path = string.Empty } } };
            foreach (GitTreeEntry entry in entries)
            {
                if (entry.Type == GitTreeEntryType.Tree)
                {
                    EnsureFolder(folders, entry.Path);
                    continue;
                }

                if (entry.Type != GitTreeEntryType.Blob || !IsSqlFile(entry.Path))
                {
                    continue;
                }

                int slash = entry.Path.LastIndexOf('/');
                string parent = slash < 0 ? string.Empty : entry.Path.Substring(0, slash);
                EnsureFolder(folders, parent).DirectSqlFileCount++;
                for (string current = parent; current != null; current = Parent(current))
                {
                    RepositoryFolder folder = EnsureFolder(folders, current);
                    folder.SqlFileCount++;
                    folder.SqlBytes += entry.Size;
                }
            }

            return folders;
        }

        private static RepositoryFolder EnsureFolder(Dictionary<string, RepositoryFolder> folders, string path)
        {
            RepositoryFolder folder;
            if (!folders.TryGetValue(path, out folder))
            {
                folder = new RepositoryFolder { Path = path };
                folders[path] = folder;
                string parent = Parent(path);
                if (parent != null)
                {
                    EnsureFolder(folders, parent);
                }
            }

            return folder;
        }

        private static string Parent(string path)
        {
            if (path.Length == 0)
            {
                return null;
            }

            int slash = path.LastIndexOf('/');
            return slash < 0 ? string.Empty : path.Substring(0, slash);
        }
    }

    /// <summary>The repository selection in use (singleton context). Holds the token only DPAPI-protected.</summary>
    public sealed class ActiveRepository
    {
        public int? RepositoryProfileId { get; set; }
        public RepositorySettings Settings { get; set; }
        public string ProtectedToken { get; set; }
        public RepositorySnapshot Snapshot { get; set; }
        public DateTime ActivatedUtc { get; set; }

        public string FullName => Settings == null ? null : Settings.FullName;
        public string CommitSha => Snapshot == null ? null : Snapshot.CommitSha;
        public IReadOnlyList<GitTreeEntry> SqlFiles => Snapshot == null || Settings == null ? new GitTreeEntry[0] : Snapshot.GetSqlFiles(Settings.ScriptFolderPath);
    }

    /// <summary>Result of "Use repository", switching profiles or refreshing.</summary>
    public sealed class UseRepositoryResult
    {
        public bool Succeeded { get; set; }
        public ValidationResult Validation { get; set; }
        public ActiveRepository Repository { get; set; }
        public RepositoryProfile Profile { get; set; }
        public bool ProfileSaved { get; set; }
        public string ProfileWarning { get; set; }

        /// <summary>The saved profile needs a token that is not stored (or cannot be decrypted).</summary>
        public bool TokenRequired { get; set; }

        /// <summary>The saved script folder no longer exists on the branch.</summary>
        public bool FolderMissing { get; set; }

        /// <summary>The branch head moved since the previous refresh.</summary>
        public bool CommitChanged { get; set; }

        public string Message { get; set; }
        public string Hint { get; set; }
    }
}
