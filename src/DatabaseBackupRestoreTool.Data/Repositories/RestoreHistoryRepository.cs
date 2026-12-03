using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.SqlServer;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Data.Repositories
{
    /// <summary>Restores done with the tool (dbo.RestoreHistory, schema version 6).</summary>
    public interface IRestoreHistoryRepository
    {
        /// <summary>Records a running restore and returns its id.</summary>
        Task<long> StartAsync(RestoreHistoryRecord record, CancellationToken cancellationToken);

        Task CompleteAsync(RestoreHistoryRecord record, CancellationToken cancellationToken);

        Task<IReadOnlyList<RestoreHistoryRecord>> ListAsync(string serverName, string databaseName, int top, CancellationToken cancellationToken);
    }

    public sealed class RestoreHistoryRepository : IRestoreHistoryRepository
    {
        private readonly IAppDatabaseConnectionFactory _connectionFactory;

        public RestoreHistoryRepository(IAppDatabaseConnectionFactory connectionFactory)
        {
            _connectionFactory = Guard.NotNull(connectionFactory, nameof(connectionFactory));
        }

        public async Task<long> StartAsync(RestoreHistoryRecord record, CancellationToken cancellationToken)
        {
            Guard.NotNull(record, nameof(record));
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_RestoreHistory_Start"))
            {
                command.AddInput("@ServerName", SqlDbType.NVarChar, Truncate(record.ServerName, 256), 256);
                command.AddInput("@SourceFilePath", SqlDbType.NVarChar, Truncate(record.SourceFilePath, 1024), 1024);
                command.AddInput("@BackupSetPosition", SqlDbType.Int, record.BackupSetPosition);
                command.AddInput("@BackupType", SqlDbType.NVarChar, record.BackupType.ToString(), 20);
                command.AddInput("@SourceServerName", SqlDbType.NVarChar, Truncate(record.SourceServerName, 256), 256);
                command.AddInput("@SourceDatabaseName", SqlDbType.NVarChar, Truncate(record.SourceDatabaseName, 128), 128);
                command.AddInput("@BackupFinishDate", SqlDbType.DateTime2, record.BackupFinishDate);
                command.AddInput("@SourceBackupHistoryId", SqlDbType.BigInt, record.SourceBackupHistoryId);
                command.AddInput("@TargetDatabaseName", SqlDbType.NVarChar, Truncate(record.TargetDatabaseName, 128), 128);
                command.AddInput("@ReplacedExisting", SqlDbType.Bit, record.ReplacedExisting);
                command.AddInput("@IsProductionTarget", SqlDbType.Bit, record.IsProductionTarget);
                command.AddInput("@WithRecovery", SqlDbType.Bit, record.WithRecovery);
                command.AddInput("@SafetyBackupHistoryId", SqlDbType.BigInt, record.SafetyBackupHistoryId);
                command.AddInput("@SafetyBackupFile", SqlDbType.NVarChar, Truncate(record.SafetyBackupFile, 1024), 1024);
                command.AddInput("@AuthorizedBy", SqlDbType.NVarChar, Truncate(record.AuthorizedBy, 256), 256);
                command.AddInput("@ExecutedBy", SqlDbType.NVarChar, Truncate(record.ExecutedBy, 256), 256);
                command.AddInput("@MachineName", SqlDbType.NVarChar, Truncate(record.MachineName, 128), 128);
                command.AddInput("@StartedUtc", SqlDbType.DateTime2, record.StartedUtc);
                SqlParameter id = command.AddOutput("@RestoreHistoryId", SqlDbType.BigInt);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                return Convert.ToInt64(id.Value, CultureInfo.InvariantCulture);
            }
        }

        public async Task CompleteAsync(RestoreHistoryRecord record, CancellationToken cancellationToken)
        {
            Guard.NotNull(record, nameof(record));
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_RestoreHistory_Complete"))
            {
                command.AddInput("@RestoreHistoryId", SqlDbType.BigInt, record.RestoreHistoryId);
                command.AddInput("@Status", SqlDbType.NVarChar, record.Status.ToString(), 20);
                command.AddInput("@CompletedUtc", SqlDbType.DateTime2, record.CompletedUtc ?? DateTime.UtcNow);
                command.AddInput("@VerificationStatus", SqlDbType.NVarChar, record.VerificationStatus.ToString(), 20);
                command.AddInput("@VerificationMessage", SqlDbType.NVarChar, Truncate(record.VerificationMessage, 2000), 2000);
                command.AddInput("@ErrorNumber", SqlDbType.Int, record.ErrorNumber);
                command.AddInput("@ErrorMessage", SqlDbType.NVarChar, Truncate(record.ErrorMessage, 2000), 2000);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        public async Task<IReadOnlyList<RestoreHistoryRecord>> ListAsync(string serverName, string databaseName, int top, CancellationToken cancellationToken)
        {
            var records = new List<RestoreHistoryRecord>();
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_RestoreHistory_List"))
            {
                command.AddInput("@ServerName", SqlDbType.NVarChar, Truncate(serverName, 256), 256);
                command.AddInput("@DatabaseName", SqlDbType.NVarChar, Truncate(databaseName, 128), 128);
                command.AddInput("@Top", SqlDbType.Int, top);
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        BackupType type;
                        RestoreStatus status;
                        BackupVerificationStatus verification;
                        Enum.TryParse(reader.GetNullableString("BackupType"), out type);
                        Enum.TryParse(reader.GetNullableString("Status"), out status);
                        Enum.TryParse(reader.GetNullableString("VerificationStatus"), out verification);
                        records.Add(new RestoreHistoryRecord
                        {
                            RestoreHistoryId = reader.GetInt64(reader.GetOrdinal("RestoreHistoryId")),
                            ServerName = reader.GetNullableString("ServerName"),
                            SourceFilePath = reader.GetNullableString("SourceFilePath"),
                            BackupSetPosition = reader.GetNullableInt32("BackupSetPosition") ?? 1,
                            BackupType = type,
                            SourceServerName = reader.GetNullableString("SourceServerName"),
                            SourceDatabaseName = reader.GetNullableString("SourceDatabaseName"),
                            BackupFinishDate = reader.GetNullableDateTime("BackupFinishDate"),
                            SourceBackupHistoryId = GetNullableInt64(reader, "SourceBackupHistoryId"),
                            TargetDatabaseName = reader.GetNullableString("TargetDatabaseName"),
                            ReplacedExisting = reader.GetBoolean(reader.GetOrdinal("ReplacedExisting")),
                            IsProductionTarget = reader.GetBoolean(reader.GetOrdinal("IsProductionTarget")),
                            WithRecovery = reader.GetBoolean(reader.GetOrdinal("WithRecovery")),
                            SafetyBackupHistoryId = GetNullableInt64(reader, "SafetyBackupHistoryId"),
                            SafetyBackupFile = reader.GetNullableString("SafetyBackupFile"),
                            Status = status,
                            StartedUtc = reader.GetDateTime(reader.GetOrdinal("StartedUtc")),
                            CompletedUtc = reader.GetNullableDateTime("CompletedUtc"),
                            DurationMs = GetNullableInt64(reader, "DurationMs"),
                            VerificationStatus = verification,
                            VerificationMessage = reader.GetNullableString("VerificationMessage"),
                            ErrorNumber = reader.GetNullableInt32("ErrorNumber"),
                            ErrorMessage = reader.GetNullableString("ErrorMessage"),
                            AuthorizedBy = reader.GetNullableString("AuthorizedBy"),
                            ExecutedBy = reader.GetNullableString("ExecutedBy"),
                            MachineName = reader.GetNullableString("MachineName")
                        });
                    }
                }
            }

            return records;
        }

        private static long? GetNullableInt64(SqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? (long?)null : Convert.ToInt64(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
        }

        private static string Truncate(string value, int maxLength)
        {
            return value == null || value.Length <= maxLength ? value : value.Substring(0, maxLength);
        }
    }
}
