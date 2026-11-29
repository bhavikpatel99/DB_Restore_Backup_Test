using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using DatabaseBackupRestoreTool.Common.Constants;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.SqlServer;

namespace DatabaseBackupRestoreTool.Data.Repositories
{
    /// <summary>Calls dbo.usp_App_GetSchemaInfo to determine the state of the application database.</summary>
    public sealed class ApplicationDatabaseRepository : IApplicationDatabaseRepository
    {
        private readonly IAppDatabaseConnectionFactory _connectionFactory;
        private readonly ISensitiveDataMasker _masker;
        private readonly IAppLogger _logger;

        public ApplicationDatabaseRepository(IAppDatabaseConnectionFactory connectionFactory, ISensitiveDataMasker masker, IAppLogger logger)
        {
            _connectionFactory = Guard.NotNull(connectionFactory, nameof(connectionFactory));
            _masker = Guard.NotNull(masker, nameof(masker));
            _logger = Guard.NotNull(logger, nameof(logger)).ForContext<ApplicationDatabaseRepository>();
        }

        public async Task<AppDatabaseStatus> GetStatusAsync(CancellationToken cancellationToken)
        {
            var status = new AppDatabaseStatus { Target = _connectionFactory.DescribeTarget() };
            if (!_connectionFactory.IsConfigured)
            {
                status.State = AppDatabaseState.NotConfigured;
                status.Message = "The '" + AppConstants.AppDatabaseConnectionStringName + "' connection string is not configured in the application configuration file.";
                return status;
            }

            Stopwatch stopwatch = Stopwatch.StartNew();
            try
            {
                using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
                using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_App_GetSchemaInfo"))
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        status.SchemaVersion = reader.GetNullableInt32("SchemaVersion");
                        status.SchemaAppliedUtc = reader.GetNullableDateTime("SchemaAppliedUtc");
                        status.ServerName = reader.GetNullableString("ServerName");
                        status.DatabaseName = reader.GetNullableString("DatabaseName");
                        status.SqlServerVersion = reader.GetNullableString("ProductVersion");
                        status.SqlServerEdition = reader.GetNullableString("Edition");
                    }
                }

                if (!status.SchemaVersion.HasValue)
                {
                    status.State = AppDatabaseState.NotInitialized;
                    status.Message = "The application database schema has not been deployed (no schema version recorded).";
                }
                else if (status.SchemaVersion.Value < AppConstants.ExpectedAppDatabaseSchemaVersion)
                {
                    status.State = AppDatabaseState.OutdatedSchema;
                    status.Message = string.Format(
                        "Schema version {0} is deployed but this application requires version {1}. Run the pending scripts in database\\ApplicationDatabase.",
                        status.SchemaVersion.Value, AppConstants.ExpectedAppDatabaseSchemaVersion);
                }
                else
                {
                    status.State = AppDatabaseState.Ready;
                    status.Message = "Application database is ready.";
                }
            }
            catch (SqlException ex) when (ex.Number == SqlErrorNumbers.CannotOpenDatabase || ex.Number == SqlErrorNumbers.StoredProcedureNotFound)
            {
                status.State = AppDatabaseState.NotInitialized;
                status.Message = ex.Number == SqlErrorNumbers.CannotOpenDatabase
                    ? "The application database does not exist or the current login cannot open it. Deploy it with the scripts in database\\ApplicationDatabase."
                    : "The application database exists but its schema has not been deployed. Run the scripts in database\\ApplicationDatabase.";
                _logger.Warning("Application database not initialised ({ErrorNumber}): {Message}", ex.Number, ex.Message);
            }
            catch (SqlException ex)
            {
                status.State = AppDatabaseState.Unreachable;
                status.Message = _masker.Mask(string.Format("SQL Server error {0}: {1}", ex.Number, ex.Message));
                _logger.Warning("Application database unreachable ({ErrorNumber}): {Message}", ex.Number, ex.Message);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is TimeoutException || ex is DllNotFoundException || ex is TypeInitializationException)
            {
                status.State = AppDatabaseState.Unreachable;
                status.Message = _masker.Mask(ex.Message);
                _logger.Warning(ex, "Application database check failed");
            }
            finally
            {
                status.CheckDuration = stopwatch.Elapsed;
            }

            return status;
        }
    }
}
