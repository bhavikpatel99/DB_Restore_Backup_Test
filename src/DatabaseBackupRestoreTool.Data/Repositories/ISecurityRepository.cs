using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.Repositories
{
    /// <summary>Roles, settings and audit administration in the application database (stored procedures only).</summary>
    public interface ISecurityRepository
    {
        /// <summary>
        /// usp_Security_ResolveRole. The user and group names are only used when the connection to the application database
        /// does not use Windows authentication; otherwise the server takes them from the Windows login.
        /// </summary>
        Task<RoleResolution> ResolveRoleAsync(string userName, IEnumerable<string> groupNames, CancellationToken cancellationToken);

        Task<IReadOnlyList<RoleAssignment>> ListAssignmentsAsync(CancellationToken cancellationToken);

        /// <summary>Creates or changes the assignment of the principal; returns its id. Needs [DbToolAdministrator].</summary>
        Task<int> SaveAssignmentAsync(RoleAssignment assignment, string changedBy, string machineName, CancellationToken cancellationToken);

        /// <summary>Needs [DbToolAdministrator].</summary>
        Task DeleteAssignmentAsync(int appUserRoleId, string changedBy, string machineName, CancellationToken cancellationToken);

        Task<IReadOnlyList<AppSettingRecord>> GetSettingsAsync(CancellationToken cancellationToken);

        /// <summary>Needs [DbToolAdministrator]. The procedure validates security values and audits the change.</summary>
        Task SaveSettingAsync(string key, string value, string updatedBy, string machineName, CancellationToken cancellationToken);

        Task<IReadOnlyList<AuditEntry>> SearchAuditAsync(AuditQuery query, CancellationToken cancellationToken);

        /// <summary>Needs [DbToolAdministrator]. Returns the number of deleted entries.</summary>
        Task<int> PurgeAuditAsync(int olderThanDays, string purgedBy, string machineName, CancellationToken cancellationToken);
    }
}
