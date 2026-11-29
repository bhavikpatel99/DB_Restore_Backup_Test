using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.Repositories
{
    /// <summary>Health and schema information of the application database.</summary>
    public interface IApplicationDatabaseRepository
    {
        /// <summary>Checks connectivity and the deployed schema version. Never throws for expected failures.</summary>
        Task<AppDatabaseStatus> GetStatusAsync(CancellationToken cancellationToken);
    }
}
