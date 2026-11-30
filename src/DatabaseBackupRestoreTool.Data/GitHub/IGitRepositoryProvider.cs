using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.GitHub
{
    /// <summary>Login and token scopes of the caller.</summary>
    public sealed class GitIdentity
    {
        public string Login { get; set; }

        /// <summary>Classic token scopes (comma separated); empty for fine-grained tokens and apps.</summary>
        public string Scopes { get; set; }
    }

    /// <summary>A repository tree at one commit.</summary>
    public sealed class GitTree
    {
        public string Sha { get; set; }

        public IReadOnlyList<GitTreeEntry> Entries { get; set; }

        /// <summary>The provider returned only part of the tree (very large repositories).</summary>
        public bool Truncated { get; set; }
    }

    /// <summary>
    /// Read-only access to a hosted Git repository. Implementations exist per provider (GitHub today);
    /// all methods throw <see cref="GitProviderException"/> for provider and network failures.
    /// </summary>
    public interface IGitRepositoryProvider
    {
        GitProviderType Provider { get; }

        /// <summary>The authenticated identity, or null for anonymous access.</summary>
        Task<GitIdentity> GetIdentityAsync(GitApiContext context, CancellationToken cancellationToken);

        Task<GitRateLimit> GetRateLimitAsync(GitApiContext context, CancellationToken cancellationToken);

        Task<GitRepositoryInfo> GetRepositoryAsync(GitApiContext context, string owner, string repository, CancellationToken cancellationToken);

        /// <summary>
        /// Repositories visible to the token (owned, collaborator, organisation member), or - without a token -
        /// the public repositories of <paramref name="owner"/>. At most <paramref name="maxResults"/> items.
        /// </summary>
        Task<IReadOnlyList<GitRepositoryInfo>> ListRepositoriesAsync(GitApiContext context, string owner, int maxResults, CancellationToken cancellationToken);

        /// <summary>Branches with their head commits; the default branch first, then by name.</summary>
        Task<IReadOnlyList<GitBranchInfo>> ListBranchesAsync(GitApiContext context, string owner, string repository, string defaultBranch, int maxResults, CancellationToken cancellationToken);

        Task<GitCommitInfo> GetCommitAsync(GitApiContext context, string owner, string repository, string commitSha, CancellationToken cancellationToken);

        /// <summary>The complete (recursive) tree of a commit.</summary>
        Task<GitTree> GetTreeAsync(GitApiContext context, string owner, string repository, string commitSha, CancellationToken cancellationToken);

        /// <summary>
        /// Raw content of a blob. Throws <see cref="GitProviderException"/> (InvalidResponse) when the content
        /// is larger than <paramref name="maxBytes"/>. The caller verifies the blob SHA of the returned bytes.
        /// </summary>
        Task<byte[]> GetBlobAsync(GitApiContext context, string owner, string repository, string blobSha, long maxBytes, CancellationToken cancellationToken);
    }

    /// <summary>Resolves the provider implementation for a provider type.</summary>
    public interface IGitProviderFactory
    {
        IGitRepositoryProvider Get(GitProviderType provider);
    }
}
