using System;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Security;

namespace DatabaseBackupRestoreTool.Business.Interfaces
{
    /// <summary>
    /// Role-based access control. The role comes from the application database (dbo.AppUserRole, matched to the Windows
    /// account or its groups). Every business service checks it before changing anything; the pages use it to disable what
    /// the user cannot do. Refusals are written to the audit log.
    /// </summary>
    public interface IAuthorizationService
    {
        /// <summary>Raised after the access or the policy changed (any thread).</summary>
        event EventHandler Changed;

        UserAccess Current { get; }

        /// <summary>The security policy read with the role (defaults while offline).</summary>
        SecurityPolicy Policy { get; }

        /// <summary>Synchronous check of <see cref="Current"/>, for enabling buttons.</summary>
        bool Has(AppPermission permission);

        /// <summary>Reads the role and the policy from the application database again.</summary>
        Task<UserAccess> RefreshAsync(CancellationToken cancellationToken);

        /// <summary>
        /// Null when the user may do it; otherwise the message to show. Waits for the role when it is not known yet and
        /// re-reads it when it is old. Refusals are audited.
        /// </summary>
        Task<string> AuthorizeAsync(AppPermission permission, string target, CancellationToken cancellationToken);

        /// <summary>Role (DBA or higher) and security policy check for an operation on a production database.</summary>
        Task<string> AuthorizeProductionAsync(ProductionOperation operation, string databaseName, CancellationToken cancellationToken);

        /// <summary>Why <see cref="Current"/> does not allow the permission (for tooltips), or null when it does.</summary>
        string DescribeDenial(AppPermission permission);
    }
}
