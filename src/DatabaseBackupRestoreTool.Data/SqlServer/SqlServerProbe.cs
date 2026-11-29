using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.SqlServer
{
    /// <summary>
    /// Connection tests and server browsing. Only fixed, parameterless queries are sent; nothing typed by
    /// the user is ever concatenated into SQL.
    /// </summary>
    public sealed class SqlServerProbe : ISqlServerProbe
    {
        /// <summary>
        /// Reads server facts and the login's effective rights. sys.dm_exec_connections needs VIEW SERVER STATE;
        /// without it the encryption flag is simply reported as unknown.
        /// </summary>
        internal const string ServerInfoQuery = @"
SET NOCOUNT ON;
DECLARE @encrypt nvarchar(40) = NULL;
BEGIN TRY
    SELECT @encrypt = CAST(encrypt_option AS nvarchar(40)) FROM sys.dm_exec_connections WHERE session_id = @@SPID;
END TRY
BEGIN CATCH
    SET @encrypt = NULL;
END CATCH;
SELECT
    ServerName         = CAST(@@SERVERNAME AS nvarchar(256)),
    DatabaseName       = DB_NAME(),
    ProductVersion     = CAST(SERVERPROPERTY(N'ProductVersion') AS nvarchar(128)),
    ProductLevel       = CAST(SERVERPROPERTY(N'ProductLevel') AS nvarchar(128)),
    ProductUpdateLevel = CAST(SERVERPROPERTY(N'ProductUpdateLevel') AS nvarchar(128)),
    Edition            = CAST(SERVERPROPERTY(N'Edition') AS nvarchar(128)),
    EngineEdition      = CAST(SERVERPROPERTY(N'EngineEdition') AS int),
    LoginName          = SUSER_SNAME(),
    AuthScheme         = CAST(CONNECTIONPROPERTY(N'auth_scheme') AS nvarchar(40)),
    NetTransport       = CAST(CONNECTIONPROPERTY(N'net_transport') AS nvarchar(40)),
    EncryptOption      = @encrypt,
    IsSysAdmin         = CAST(CASE WHEN IS_SRVROLEMEMBER(N'sysadmin') = 1 THEN 1 ELSE 0 END AS bit),
    IsDbOwner          = CAST(CASE WHEN IS_MEMBER(N'db_owner') = 1 THEN 1 ELSE 0 END AS bit),
    CanBackup          = CAST(CASE WHEN IS_SRVROLEMEMBER(N'sysadmin') = 1 OR IS_MEMBER(N'db_owner') = 1
                                     OR IS_MEMBER(N'db_backupoperator') = 1 THEN 1 ELSE 0 END AS bit),
    IsReadOnly         = CAST(CASE WHEN CAST(DATABASEPROPERTYEX(DB_NAME(), N'Updateability') AS nvarchar(20)) = N'READ_ONLY'
                                   THEN 1 ELSE 0 END AS bit);";

        internal const string ListDatabasesQuery = @"
SET NOCOUNT ON;
SELECT name
FROM sys.databases
WHERE state_desc = N'ONLINE' AND HAS_DBACCESS(name) = 1
ORDER BY CASE WHEN database_id <= 4 THEN 1 ELSE 0 END, name;";

        private readonly ISensitiveDataMasker _masker;
        private readonly IAppLogger _logger;

        public SqlServerProbe(ISensitiveDataMasker masker, IAppLogger logger)
        {
            _masker = Guard.NotNull(masker, nameof(masker));
            _logger = Guard.NotNull(logger, nameof(logger)).ForContext<SqlServerProbe>();
        }

        public async Task<ConnectionTestResult> TestConnectionAsync(string connectionString, CancellationToken cancellationToken)
        {
            var result = new ConnectionTestResult { TestedAtUtc = DateTime.UtcNow };
            Stopwatch stopwatch = Stopwatch.StartNew();
            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                    using (SqlCommand command = connection.CreateCommand())
                    {
                        command.CommandText = ServerInfoQuery;
                        command.CommandTimeout = 30;
                        using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                        {
                            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                            {
                                result.ServerInfo = ReadServerInfo(reader);
                            }
                        }
                    }
                }

                result.Succeeded = true;
            }
            catch (Exception ex) when (cancellationToken.IsCancellationRequested)
            {
                result.WasCancelled = true;
                result.ErrorMessage = "The connection test was cancelled.";
                _logger.Debug("Connection test cancelled ({ErrorType})", ex.GetType().Name);
            }
            catch (SqlException ex)
            {
                result.ErrorNumber = ex.Number;
                result.ErrorMessage = _masker.Mask(ex.Message);
                result.ErrorDetails = _masker.Mask(DescribeSqlException(ex));
                result.ErrorMessages = _masker.Mask(CollectMessages(ex));
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException || ex is TimeoutException
                                       || ex is DllNotFoundException || ex is TypeInitializationException || ex is System.ComponentModel.Win32Exception)
            {
                result.ErrorNumber = 0;
                result.ErrorMessage = _masker.Mask(ex.Message);
                result.ErrorDetails = _masker.Mask(ex.ToString());
                result.ErrorMessages = _masker.Mask(CollectMessages(ex));
            }
            finally
            {
                result.Duration = stopwatch.Elapsed;
            }

            return result;
        }

        public async Task<IReadOnlyList<string>> ListDatabasesAsync(string serverConnectionString, CancellationToken cancellationToken)
        {
            var databases = new List<string>();
            using (var connection = new SqlConnection(serverConnectionString))
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                using (SqlCommand command = connection.CreateCommand())
                {
                    command.CommandText = ListDatabasesQuery;
                    command.CommandTimeout = 30;
                    using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            databases.Add(reader.GetString(0));
                        }
                    }
                }
            }

            return databases;
        }

        private static ServerConnectionInfo ReadServerInfo(SqlDataReader reader)
        {
            return new ServerConnectionInfo
            {
                ServerName = reader.GetNullableString("ServerName"),
                DatabaseName = reader.GetNullableString("DatabaseName"),
                ProductVersion = reader.GetNullableString("ProductVersion"),
                ProductLevel = reader.GetNullableString("ProductLevel"),
                ProductUpdateLevel = reader.GetNullableString("ProductUpdateLevel"),
                Edition = reader.GetNullableString("Edition"),
                EngineEdition = reader.GetNullableInt32("EngineEdition"),
                LoginName = reader.GetNullableString("LoginName"),
                AuthScheme = reader.GetNullableString("AuthScheme"),
                NetTransport = reader.GetNullableString("NetTransport"),
                EncryptOption = reader.GetNullableString("EncryptOption"),
                IsSysAdmin = reader.GetBoolean(reader.GetOrdinal("IsSysAdmin")),
                IsDbOwner = reader.GetBoolean(reader.GetOrdinal("IsDbOwner")),
                CanBackupDatabase = reader.GetBoolean(reader.GetOrdinal("CanBackup")),
                IsReadOnlyDatabase = reader.GetBoolean(reader.GetOrdinal("IsReadOnly"))
            };
        }

        /// <summary>Type names and messages of the exception chain, without stack traces.</summary>
        internal static string CollectMessages(Exception ex)
        {
            var text = new StringBuilder();
            for (Exception current = ex; current != null; current = current.InnerException)
            {
                text.Append(current.GetType().Name).Append(": ").Append(current.Message).Append(" | ");
            }

            return text.ToString();
        }

        private static string DescribeSqlException(SqlException ex)
        {
            var text = new StringBuilder();
            text.AppendFormat("SqlException {0} (class {1}, state {2}): {3}", ex.Number, ex.Class, ex.State, ex.Message).AppendLine();
            foreach (SqlError error in ex.Errors)
            {
                text.AppendFormat("  Error {0}, class {1}, state {2}, server '{3}': {4}", error.Number, error.Class, error.State, error.Server, error.Message).AppendLine();
            }

            for (Exception inner = ex.InnerException; inner != null; inner = inner.InnerException)
            {
                text.AppendFormat("  Inner {0}: {1}", inner.GetType().Name, inner.Message).AppendLine();
            }

            if (ex.ClientConnectionId != Guid.Empty)
            {
                text.AppendFormat("  ClientConnectionId: {0}", ex.ClientConnectionId).AppendLine();
            }

            return text.ToString();
        }
    }
}
