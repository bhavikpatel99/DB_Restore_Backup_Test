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
    /// <summary>Backups taken with the tool (dbo.BackupHistory, schema version 5).</summary>
    public interface IBackupHistoryRepository
    {
        /// <summary>Records a running backup and returns its id.</summary>
        Task<long> StartAsync(BackupHistoryRecord record, CancellationToken cancellationToken);

        Task CompleteAsync(BackupHistoryRecord record, CancellationToken cancellationToken);

        Task<IReadOnlyList<BackupHistoryRecord>> ListAsync(string serverName, string databaseName, int top, CancellationToken cancellationToken);
    }

    public sealed class BackupHistoryRepository : IBackupHistoryRepository
    {
        private readonly IAppDatabaseConnectionFactory _connectionFactory;

        public BackupHistoryRepository(IAppDatabaseConnectionFactory connectionFactory)
        {
            _connectionFactory = Guard.NotNull(connectionFactory, nameof(connectionFactory));
        }

        public async Task<long> StartAsync(BackupHistoryRecord record, CancellationToken cancellationToken)
        {
            Guard.NotNull(record, nameof(record));
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_BackupHistory_Start"))
            {
                command.AddInput("@ServerName", SqlDbType.NVarChar, Truncate(record.ServerName, 256), 256);
                command.AddInput("@DatabaseName", SqlDbType.NVarChar, Truncate(record.DatabaseName, 128), 128);
                command.AddInput("@BackupType", SqlDbType.NVarChar, record.BackupType.ToString(), 20);
                command.AddInput("@IsCopyOnly", SqlDbType.Bit, record.IsCopyOnly);
                command.AddInput("@Purpose", SqlDbType.NVarChar, record.Purpose.ToString(), 20);
                command.AddInput("@FilePath", SqlDbType.NVarChar, Truncate(record.FilePath, 1024), 1024);
                command.AddInput("@IsCompressed", SqlDbType.Bit, record.IsCompressed);
                command.AddInput("@HasChecksum", SqlDbType.Bit, record.HasChecksum);
                command.AddInput("@ExecutionSessionId", SqlDbType.UniqueIdentifier, record.ExecutionSessionId);
                command.AddInput("@ExecutedBy", SqlDbType.NVarChar, Truncate(record.ExecutedBy, 256), 256);
                command.AddInput("@MachineName", SqlDbType.NVarChar, Truncate(record.MachineName, 128), 128);
                command.AddInput("@StartedUtc", SqlDbType.DateTime2, record.StartedUtc);
                SqlParameter id = command.AddOutput("@BackupHistoryId", SqlDbType.BigInt);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                return Convert.ToInt64(id.Value, CultureInfo.InvariantCulture);
            }
        }

        public async Task CompleteAsync(BackupHistoryRecord record, CancellationToken cancellationToken)
        {
            Guard.NotNull(record, nameof(record));
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_BackupHistory_Complete"))
            {
                command.AddInput("@BackupHistoryId", SqlDbType.BigInt, record.BackupHistoryId);
                command.AddInput("@Status", SqlDbType.NVarChar, record.Status.ToString(), 20);
                command.AddInput("@CompletedUtc", SqlDbType.DateTime2, record.CompletedUtc ?? DateTime.UtcNow);
                command.AddInput("@BackupSizeBytes", SqlDbType.BigInt, record.BackupSizeBytes);
                command.AddInput("@CompressedSizeBytes", SqlDbType.BigInt, record.CompressedSizeBytes);
                command.AddInput("@BackupSetPosition", SqlDbType.Int, record.BackupSetPosition);
                AddLsn(command, "@FirstLsn", record.FirstLsn);
                AddLsn(command, "@LastLsn", record.LastLsn);
                command.AddInput("@VerificationStatus", SqlDbType.NVarChar, record.VerificationStatus.ToString(), 20);
                command.AddInput("@VerificationMessage", SqlDbType.NVarChar, Truncate(record.VerificationMessage, 1000), 1000);
                command.AddInput("@ErrorNumber", SqlDbType.Int, record.ErrorNumber);
                command.AddInput("@ErrorMessage", SqlDbType.NVarChar, Truncate(record.ErrorMessage, 2000), 2000);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        public async Task<IReadOnlyList<BackupHistoryRecord>> ListAsync(string serverName, string databaseName, int top, CancellationToken cancellationToken)
        {
            var records = new List<BackupHistoryRecord>();
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_BackupHistory_List"))
            {
                command.AddInput("@ServerName", SqlDbType.NVarChar, Truncate(serverName, 256), 256);
                command.AddInput("@DatabaseName", SqlDbType.NVarChar, Truncate(databaseName, 128), 128);
                command.AddInput("@Top", SqlDbType.Int, top);
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        BackupType type;
                        BackupPurpose purpose;
                        BackupStatus status;
                        BackupVerificationStatus verification;
                        Enum.TryParse(reader.GetNullableString("BackupType"), out type);
                        Enum.TryParse(reader.GetNullableString("Purpose"), out purpose);
                        Enum.TryParse(reader.GetNullableString("Status"), out status);
                        Enum.TryParse(reader.GetNullableString("VerificationStatus"), out verification);
                        int session = reader.GetOrdinal("ExecutionSessionId");
                        records.Add(new BackupHistoryRecord
                        {
                            BackupHistoryId = reader.GetInt64(reader.GetOrdinal("BackupHistoryId")),
                            ServerName = reader.GetNullableString("ServerName"),
                            DatabaseName = reader.GetNullableString("DatabaseName"),
                            BackupType = type,
                            IsCopyOnly = reader.GetBoolean(reader.GetOrdinal("IsCopyOnly")),
                            Purpose = purpose,
                            FilePath = reader.GetNullableString("FilePath"),
                            IsCompressed = reader.GetBoolean(reader.GetOrdinal("IsCompressed")),
                            HasChecksum = reader.GetBoolean(reader.GetOrdinal("HasChecksum")),
                            Status = status,
                            StartedUtc = reader.GetDateTime(reader.GetOrdinal("StartedUtc")),
                            CompletedUtc = reader.GetNullableDateTime("CompletedUtc"),
                            DurationMs = GetNullableInt64(reader, "DurationMs"),
                            BackupSizeBytes = GetNullableInt64(reader, "BackupSizeBytes"),
                            CompressedSizeBytes = GetNullableInt64(reader, "CompressedSizeBytes"),
                            BackupSetPosition = reader.GetNullableInt32("BackupSetPosition"),
                            FirstLsn = GetNullableDecimal(reader, "FirstLsn"),
                            LastLsn = GetNullableDecimal(reader, "LastLsn"),
                            VerificationStatus = verification,
                            VerificationMessage = reader.GetNullableString("VerificationMessage"),
                            ErrorNumber = reader.GetNullableInt32("ErrorNumber"),
                            ErrorMessage = reader.GetNullableString("ErrorMessage"),
                            ExecutionSessionId = reader.IsDBNull(session) ? (Guid?)null : reader.GetGuid(session),
                            ExecutedBy = reader.GetNullableString("ExecutedBy"),
                            MachineName = reader.GetNullableString("MachineName")
                        });
                    }
                }
            }

            return records;
        }

        private static void AddLsn(SqlCommand command, string name, decimal? value)
        {
            var parameter = new SqlParameter(name, SqlDbType.Decimal) { Precision = 25, Scale = 0, Value = (object)value ?? DBNull.Value };
            command.Parameters.Add(parameter);
        }

        private static long? GetNullableInt64(SqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? (long?)null : Convert.ToInt64(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
        }

        private static decimal? GetNullableDecimal(SqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? (decimal?)null : Convert.ToDecimal(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
        }

        private static string Truncate(string value, int maxLength)
        {
            return value == null || value.Length <= maxLength ? value : value.Substring(0, maxLength);
        }
    }
}
