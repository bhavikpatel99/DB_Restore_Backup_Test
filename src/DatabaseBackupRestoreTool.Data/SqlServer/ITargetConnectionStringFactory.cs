using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.SqlServer
{
    /// <summary>Builds connection strings for target SQL Servers from <see cref="ConnectionSettings"/>.</summary>
    public interface ITargetConnectionStringFactory
    {
        /// <summary>
        /// Builds the connection string. <paramref name="password"/> is used only for SQL Server
        /// authentication. The result contains the password: never log or display it; use
        /// <see cref="BuildForDisplay"/> instead.
        /// </summary>
        string Build(ConnectionSettings settings, string password, ConnectionPurpose purpose);

        /// <summary>The connection string with the password replaced by a mask, safe to show and log.</summary>
        string BuildForDisplay(ConnectionSettings settings, ConnectionPurpose purpose);
    }
}
