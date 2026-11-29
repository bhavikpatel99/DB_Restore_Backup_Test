using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.Repositories
{
    /// <summary>Persists and reads audit-trail entries (dbo.AuditLog) through stored procedures.</summary>
    public interface IAuditLogRepository
    {
        /// <summary>Inserts the entry and returns its new AuditLogId.</summary>
        Task<long> InsertAsync(AuditEntry entry, CancellationToken cancellationToken);

        /// <summary>Returns the most recent entries, newest first.</summary>
        Task<IReadOnlyList<AuditEntry>> GetRecentAsync(int top, CancellationToken cancellationToken);
    }
}
