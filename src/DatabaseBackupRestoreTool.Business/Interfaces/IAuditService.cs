using System.Threading;
using System.Threading.Tasks;

namespace DatabaseBackupRestoreTool.Business.Interfaces
{
    /// <summary>
    /// Records audit-trail events. Writes to the application database when available and always to the
    /// application log. Never throws: auditing problems must not break the user's operation.
    /// </summary>
    public interface IAuditService
    {
        Task RecordAsync(string category, string action, string outcome, string details = null, CancellationToken cancellationToken = default(CancellationToken));
    }
}
