using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Constants;
using DatabaseBackupRestoreTool.Common.Helpers;

namespace DatabaseBackupRestoreTool.Data.SqlServer
{
    /// <summary>
    /// Builds connections from the "AppDatabase" connection string in App.config. The configured
    /// connect timeout and an identifying Application Name are applied to every connection.
    /// </summary>
    public sealed class AppDatabaseConnectionFactory : IAppDatabaseConnectionFactory
    {
        private readonly string _connectionString;
        private readonly string _server;
        private readonly string _database;

        public AppDatabaseConnectionFactory(AppSettings settings)
        {
            Guard.NotNull(settings, nameof(settings));
            if (string.IsNullOrWhiteSpace(settings.AppDatabaseConnectionString))
            {
                return;
            }

            try
            {
                var builder = new SqlConnectionStringBuilder(settings.AppDatabaseConnectionString)
                {
                    ApplicationName = AppConstants.SqlApplicationName,
                    ConnectTimeout = settings.ConnectionTimeoutSeconds
                };
                _connectionString = builder.ConnectionString;
                _server = builder.DataSource;
                _database = builder.InitialCatalog;
            }
            catch (ArgumentException)
            {
                // Malformed connection string: treated as "not configured"; reported by the settings validator.
                _connectionString = null;
            }
        }

        public bool IsConfigured => _connectionString != null;

        public string DescribeTarget()
        {
            if (!IsConfigured)
            {
                return "Not configured";
            }

            return string.Format("{0} / {1}", _server, string.IsNullOrEmpty(_database) ? "(default database)" : _database);
        }

        public void GetTarget(out string server, out string database)
        {
            server = _server;
            database = _database;
        }

        public async Task<SqlConnection> OpenConnectionAsync(CancellationToken cancellationToken)
        {
            if (!IsConfigured)
            {
                throw new InvalidOperationException("The application database connection string ('"
                    + AppConstants.AppDatabaseConnectionStringName + "') is not configured.");
            }

            var connection = new SqlConnection(_connectionString);
            try
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                return connection;
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }
    }
}
