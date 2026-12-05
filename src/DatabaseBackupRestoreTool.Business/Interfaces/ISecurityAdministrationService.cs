using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Validators;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Interfaces
{
    /// <summary>
    /// The Settings page: security policy, role assignments, audit log and the security self-check.
    /// Changes need the Administrator role in the tool and the [DbToolAdministrator] role in the application database;
    /// the stored procedures validate and audit every change.
    /// </summary>
    public interface ISecurityAdministrationService
    {
        /// <summary>The application database is configured (policy, roles and audit are stored there).</summary>
        bool IsAvailable { get; }

        Task<OperationResult<SecurityPolicy>> GetPolicyAsync(CancellationToken cancellationToken);

        /// <summary>Saves the values that differ from the stored policy (Administrator).</summary>
        Task<OperationResult> SavePolicyAsync(SecurityPolicy policy, CancellationToken cancellationToken);

        /// <summary>Role assignments (DBA or Administrator).</summary>
        Task<OperationResult<IReadOnlyList<RoleAssignment>>> ListAssignmentsAsync(CancellationToken cancellationToken);

        ValidationResult ValidateAssignment(RoleAssignment assignment);

        /// <summary>Creates or changes the role of a Windows account or group (Administrator).</summary>
        Task<OperationResult<int>> SaveAssignmentAsync(RoleAssignment assignment, CancellationToken cancellationToken);

        /// <summary>Removes an assignment (Administrator). The last Administrator cannot be removed.</summary>
        Task<OperationResult> DeleteAssignmentAsync(RoleAssignment assignment, CancellationToken cancellationToken);

        /// <summary>Audit log search (DBA or Administrator).</summary>
        Task<OperationResult<IReadOnlyList<AuditEntry>>> SearchAuditAsync(AuditQuery query, CancellationToken cancellationToken);

        /// <summary>Removes audit entries older than the policy's retention (Administrator). Returns the number removed.</summary>
        Task<OperationResult<int>> PurgeAuditAsync(CancellationToken cancellationToken);

        /// <summary>Checks the configuration, the application database and the policy for security problems.</summary>
        Task<IReadOnlyList<SecurityCheckResult>> RunSecurityChecksAsync(CancellationToken cancellationToken);

        /// <summary>The local configuration (App.config) without secrets.</summary>
        ConfigurationSummary GetConfigurationSummary();
    }
}
