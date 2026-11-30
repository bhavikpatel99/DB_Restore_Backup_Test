using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.GitHub;
using DatabaseBackupRestoreTool.Data.Repositories;

namespace DatabaseBackupRestoreTool.Tests.Fakes
{
    internal sealed class FakeGitProvider : IGitRepositoryProvider, IGitProviderFactory
    {
        public const string HeadSha = "0123456789abcdef0123456789abcdef01234567";

        public GitProviderType Provider => GitProviderType.GitHub;

        public List<string> TokensSeen { get; } = new List<string>();

        public GitRepositoryInfo Repository { get; set; } = new GitRepositoryInfo { Owner = "contoso", Name = "db-scripts", FullName = "contoso/db-scripts", DefaultBranch = "main", IsPrivate = true, CanPull = true };

        public List<GitBranchInfo> Branches { get; } = new List<GitBranchInfo>
        {
            new GitBranchInfo { Name = "main", CommitSha = HeadSha, IsDefault = true },
            new GitBranchInfo { Name = "feature/new-tables", CommitSha = "fedcba9876543210fedcba9876543210fedcba98" }
        };

        public List<GitTreeEntry> Tree { get; } = new List<GitTreeEntry>
        {
            new GitTreeEntry { Path = "README.md", Type = GitTreeEntryType.Blob, Size = 10, Sha = "a" },
            new GitTreeEntry { Path = "database", Type = GitTreeEntryType.Tree },
            new GitTreeEntry { Path = "database/scripts", Type = GitTreeEntryType.Tree },
            new GitTreeEntry { Path = "database/scripts/01_CreateTables.sql", Type = GitTreeEntryType.Blob, Size = 100, Sha = "b" },
            new GitTreeEntry { Path = "database/scripts/02_Indexes.sql", Type = GitTreeEntryType.Blob, Size = 50, Sha = "c" }
        };

        public GitProviderException Failure { get; set; }

        public IGitRepositoryProvider Get(GitProviderType provider)
        {
            return this;
        }

        private void Check(GitApiContext context)
        {
            TokensSeen.Add(context.Token);
            if (Failure != null)
            {
                throw Failure;
            }
        }

        public Task<GitIdentity> GetIdentityAsync(GitApiContext context, CancellationToken cancellationToken)
        {
            Check(context);
            return Task.FromResult(context.HasToken ? new GitIdentity { Login = "octo-dev", Scopes = "repo" } : null);
        }

        public Task<GitRateLimit> GetRateLimitAsync(GitApiContext context, CancellationToken cancellationToken)
        {
            Check(context);
            return Task.FromResult(new GitRateLimit { Limit = 5000, Remaining = 4999 });
        }

        public Task<GitRepositoryInfo> GetRepositoryAsync(GitApiContext context, string owner, string repository, CancellationToken cancellationToken)
        {
            Check(context);
            if (!string.Equals(owner + "/" + repository, Repository.FullName, StringComparison.OrdinalIgnoreCase))
            {
                throw new GitProviderException(GitErrorKind.NotFound, "Not found.");
            }

            return Task.FromResult(Repository);
        }

        public Task<IReadOnlyList<GitRepositoryInfo>> ListRepositoriesAsync(GitApiContext context, string owner, int maxResults, CancellationToken cancellationToken)
        {
            Check(context);
            return Task.FromResult<IReadOnlyList<GitRepositoryInfo>>(new[] { Repository });
        }

        public Task<IReadOnlyList<GitBranchInfo>> ListBranchesAsync(GitApiContext context, string owner, string repository, string defaultBranch, int maxResults, CancellationToken cancellationToken)
        {
            Check(context);
            return Task.FromResult<IReadOnlyList<GitBranchInfo>>(Branches.ToList());
        }

        public Task<GitCommitInfo> GetCommitAsync(GitApiContext context, string owner, string repository, string commitSha, CancellationToken cancellationToken)
        {
            Check(context);
            return Task.FromResult(new GitCommitInfo { Sha = commitSha, Message = "Add scripts\n\ndetails", AuthorName = "Dev" });
        }

        public Task<GitTree> GetTreeAsync(GitApiContext context, string owner, string repository, string commitSha, CancellationToken cancellationToken)
        {
            Check(context);
            return Task.FromResult(new GitTree { Sha = commitSha, Entries = Tree.ToList() });
        }

        /// <summary>Blob contents by SHA (tests add content with <see cref="AddFile"/>).</summary>
        public Dictionary<string, byte[]> Blobs { get; } = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

        public List<string> BlobRequests { get; } = new List<string>();

        /// <summary>Corrupts the next download of this blob SHA (integrity test).</summary>
        public HashSet<string> CorruptBlobs { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Adds (or replaces) a file in the tree with real content and a correct blob SHA.</summary>
        public GitTreeEntry AddFile(string path, string content)
        {
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(content);
            string sha = DatabaseBackupRestoreTool.Common.Helpers.GitBlobHasher.ComputeBlobSha(bytes);
            Tree.RemoveAll(e => e.Path == path);
            var entry = new GitTreeEntry { Path = path, Type = GitTreeEntryType.Blob, Size = bytes.Length, Sha = sha, Mode = "100644" };
            Tree.Add(entry);
            Blobs[sha] = bytes;
            return entry;
        }

        public Task<byte[]> GetBlobAsync(GitApiContext context, string owner, string repository, string blobSha, long maxBytes, CancellationToken cancellationToken)
        {
            Check(context);
            BlobRequests.Add(blobSha);
            byte[] content;
            if (!Blobs.TryGetValue(blobSha, out content))
            {
                throw new GitProviderException(GitErrorKind.NotFound, "Blob not found.");
            }

            if (content.Length > maxBytes)
            {
                throw new GitProviderException(GitErrorKind.InvalidResponse, "Too large.");
            }

            if (CorruptBlobs.Contains(blobSha))
            {
                return Task.FromResult(System.Text.Encoding.UTF8.GetBytes("tampered content"));
            }

            return Task.FromResult((byte[])content.Clone());
        }
    }

    internal sealed class FakeRepositoryProfileRepository : IRepositoryProfileRepository
    {
        private int _nextId = 1;

        public Dictionary<int, RepositoryProfile> Profiles { get; } = new Dictionary<int, RepositoryProfile>();
        public List<PasswordUpdate> TokenUpdates { get; } = new List<PasswordUpdate>();
        public List<string> Refreshed { get; } = new List<string>();
        public Exception SaveException { get; set; }

        public Task<IReadOnlyList<RepositoryProfile>> ListAsync(string ownerUserName, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<RepositoryProfile>>(Profiles.Values.Where(p => p.OwnerUserName == ownerUserName).Select(p => Copy(p, false)).ToList());
        }

        public Task<RepositoryProfile> GetAsync(int id, string ownerUserName, CancellationToken cancellationToken)
        {
            RepositoryProfile p;
            return Task.FromResult(Profiles.TryGetValue(id, out p) && p.OwnerUserName == ownerUserName ? Copy(p, true) : null);
        }

        public Task<RepositoryProfile> SaveAsync(RepositoryProfile profile, PasswordUpdate tokenUpdate, string changedBy, CancellationToken cancellationToken)
        {
            if (SaveException != null)
            {
                throw SaveException;
            }

            TokenUpdates.Add(tokenUpdate);
            RepositoryProfile stored = Copy(profile, true);
            RepositoryProfile existing;
            if (profile.RepositoryProfileId > 0 && Profiles.TryGetValue(profile.RepositoryProfileId, out existing))
            {
                stored.ProtectedToken = tokenUpdate == PasswordUpdate.Keep ? existing.ProtectedToken : tokenUpdate == PasswordUpdate.Clear ? null : profile.ProtectedToken;
            }
            else
            {
                stored.RepositoryProfileId = _nextId++;
                stored.ProtectedToken = tokenUpdate == PasswordUpdate.Replace ? profile.ProtectedToken : null;
            }

            stored.HasSavedToken = stored.ProtectedToken != null;
            Profiles[stored.RepositoryProfileId] = stored;
            return Task.FromResult(Copy(stored, false));
        }

        public Task<bool> DeleteAsync(int id, string ownerUserName, CancellationToken cancellationToken)
        {
            return Task.FromResult(Profiles.Remove(id));
        }

        public Task<byte[]> MarkRefreshedAsync(int id, string ownerUserName, string commitSha, CancellationToken cancellationToken)
        {
            Refreshed.Add(commitSha);
            RepositoryProfile p;
            if (Profiles.TryGetValue(id, out p))
            {
                p.LastCommitSha = commitSha;
            }

            return Task.FromResult(new byte[8]);
        }

        private static RepositoryProfile Copy(RepositoryProfile p, bool withToken)
        {
            return new RepositoryProfile
            {
                RepositoryProfileId = p.RepositoryProfileId,
                OwnerUserName = p.OwnerUserName,
                Settings = p.Settings.Clone(),
                ProtectedToken = withToken ? p.ProtectedToken : null,
                HasSavedToken = p.HasSavedToken || p.ProtectedToken != null,
                LastCommitSha = p.LastCommitSha,
                RowVersion = p.RowVersion
            };
        }
    }
}
