using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Data.SqlServer
{
    /// <summary>Opens connections to the application's own database (profiles, history, audit).</summary>
    public interface IAppDatabaseConnectionFactory
    {
        /// <summary>True when an "AppDatabase" connection string is configured.</summary>
        bool IsConfigured { get; }

        /// <summary>"Server / Database" for display. Never contains credentials.</summary>
        string DescribeTarget();

        /// <summary>Server and database names parsed from the connection string (without credentials).</summary>
        void GetTarget(out string server, out string database);

        /// <summary>Opens a new connection. The caller owns and must dispose it.</summary>
        Task<SqlConnection> OpenConnectionAsync(CancellationToken cancellationToken);
    }
}
