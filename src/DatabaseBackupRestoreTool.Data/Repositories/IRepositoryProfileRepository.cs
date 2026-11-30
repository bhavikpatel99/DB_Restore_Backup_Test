using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.Repositories
{
    /// <summary>Saved repository selections in dbo.RepositoryProfile, always scoped to their owner.</summary>
    public interface IRepositoryProfileRepository
    {
        /// <summary>The owner's profiles ordered by name; tokens are not loaded.</summary>
        Task<IReadOnlyList<RepositoryProfile>> ListAsync(string ownerUserName, CancellationToken cancellationToken);

        /// <summary>One profile including its protected token, or null.</summary>
        Task<RepositoryProfile> GetAsync(int repositoryProfileId, string ownerUserName, CancellationToken cancellationToken);

        /// <summary>Inserts (id 0) or updates; <paramref name="tokenUpdate"/> works like <see cref="PasswordUpdate"/>.</summary>
        /// <exception cref="RepositoryConflictException">Duplicate name, concurrent change or deleted profile.</exception>
        Task<RepositoryProfile> SaveAsync(RepositoryProfile profile, PasswordUpdate tokenUpdate, string changedBy, CancellationToken cancellationToken);

        Task<bool> DeleteAsync(int repositoryProfileId, string ownerUserName, CancellationToken cancellationToken);

        /// <summary>Records the branch head seen at a refresh; returns the new row version (null when not found).</summary>
        Task<byte[]> MarkRefreshedAsync(int repositoryProfileId, string ownerUserName, string commitSha, CancellationToken cancellationToken);
    }
}
