using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.SqlServer
{
    /// <summary>Read-only checks against a target SQL Server.</summary>
    public interface ISqlServerProbe
    {
        /// <summary>
        /// Opens a connection and reads server information. Never throws for connection failures:
        /// they are returned in the result (error number, masked message and details).
        /// </summary>
        Task<ConnectionTestResult> TestConnectionAsync(string connectionString, CancellationToken cancellationToken);

        /// <summary>Online databases the login can access (user databases first). Throws on failure.</summary>
        Task<IReadOnlyList<string>> ListDatabasesAsync(string serverConnectionString, CancellationToken cancellationToken);
    }
}
