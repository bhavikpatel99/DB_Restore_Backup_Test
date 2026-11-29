using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.Repositories
{
    /// <summary>What to do with the stored password when a profile is saved.</summary>
    public enum PasswordUpdate
    {
        /// <summary>Leave the stored password unchanged.</summary>
        Keep,

        /// <summary>Store <see cref="ConnectionProfile.ProtectedPassword"/> (already DPAPI-protected).</summary>
        Replace,

        /// <summary>Remove the stored password.</summary>
        Clear
    }

    /// <summary>Connection profiles in dbo.ConnectionProfile, always scoped to their owner.</summary>
    public interface IConnectionProfileRepository
    {
        /// <summary>The owner's profiles, ordered by name. Protected passwords are not loaded.</summary>
        Task<IReadOnlyList<ConnectionProfile>> ListAsync(string ownerUserName, CancellationToken cancellationToken);

        /// <summary>One profile including its protected password, or null when it does not exist.</summary>
        Task<ConnectionProfile> GetAsync(int connectionProfileId, string ownerUserName, CancellationToken cancellationToken);

        /// <summary>Inserts (id 0) or updates the profile and returns the stored version.</summary>
        /// <exception cref="RepositoryConflictException">Duplicate name, concurrent change or deleted profile.</exception>
        Task<ConnectionProfile> SaveAsync(ConnectionProfile profile, PasswordUpdate passwordUpdate, string changedBy, CancellationToken cancellationToken);

        /// <summary>Deletes the profile; returns false when it did not exist.</summary>
        Task<bool> DeleteAsync(int connectionProfileId, string ownerUserName, CancellationToken cancellationToken);

        /// <summary>Records that the profile was used (and whether the connection succeeded).</summary>
        Task MarkUsedAsync(int connectionProfileId, string ownerUserName, bool connectionSucceeded, CancellationToken cancellationToken);
    }
}
