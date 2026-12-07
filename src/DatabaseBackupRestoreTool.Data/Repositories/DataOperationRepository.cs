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
    /// <summary>The central data-operation history (dbo.DataOperation, schema version 10; file hash on completion since version 11).</summary>
    public interface IDataOperationRepository
    {
        Task StartAsync(DataOperationRecord record, CancellationToken cancellationToken);

        Task CompleteAsync(DataOperationRecord record, CancellationToken cancellationToken);

        /// <summary>Stores the issues (row number, location, column and message; never values). At most 1000.</summary>
        Task SaveIssuesAsync(Guid dataOperationId, IReadOnlyList<ImportIssue> issues, CancellationToken cancellationToken);

        Task<IReadOnlyList<DataOperationRecord>> SearchAsync(DataOperationSearchCriteria criteria, CancellationToken cancellationToken);

        /// <summary>The operation with its issues, or null.</summary>
        Task<DataOperationDetail> GetAsync(Guid dataOperationId, CancellationToken cancellationToken);

        /// <summary>The latest completed operation that applied the same file to the same object, or null.</summary>
        Task<DataOperationRecord> FindPreviousAsync(string operationType, string serverName, string databaseName, string objectName, string fileSha256, CancellationToken cancellationToken);
    }

    public sealed class DataOperationRepository : IDataOperationRepository
    {
        public const int MaxIssues = 1000;

        private readonly IAppDatabaseConnectionFactory _connectionFactory;

        public DataOperationRepository(IAppDatabaseConnectionFactory connectionFactory)
        {
            _connectionFactory = Guard.NotNull(connectionFactory, nameof(connectionFactory));
        }

        public async Task StartAsync(DataOperationRecord record, CancellationToken cancellationToken)
        {
            Guard.NotNull(record, nameof(record));
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_DataOperation_Start"))
            {
                command.AddInput("@DataOperationId", SqlDbType.UniqueIdentifier, record.DataOperationId);
                command.AddInput("@OperationType", SqlDbType.NVarChar, record.OperationType, 30);
                command.AddInput("@ServerName", SqlDbType.NVarChar, Truncate(record.ServerName, 256), 256);
                command.AddInput("@DatabaseName", SqlDbType.NVarChar, Truncate(record.DatabaseName, 128), 128);
                command.AddInput("@ObjectName", SqlDbType.NVarChar, Truncate(record.ObjectName, 1000), 1000);
                command.AddInput("@IsProduction", SqlDbType.Bit, record.IsProduction);
                command.AddInput("@SourceName", SqlDbType.NVarChar, Truncate(FileNameOnly(record.SourceName), 260), 260);
                command.AddInput("@SourceFormat", SqlDbType.NVarChar, Truncate(record.SourceFormat, 20), 20);
                command.AddInput("@FileSha256", SqlDbType.Char, record.FileSha256, 64);
                command.AddInput("@FileSizeBytes", SqlDbType.BigInt, record.FileSizeBytes);
                command.AddInput("@Mode", SqlDbType.NVarChar, Truncate(record.Mode, 30), 30);
                command.AddInput("@TransactionMode", SqlDbType.NVarChar, Truncate(record.TransactionMode, 30), 30);
                command.AddInput("@BatchSize", SqlDbType.Int, record.BatchSize);
                command.AddInput("@Details", SqlDbType.NVarChar, Truncate(record.Details, 4000), 4000);
                command.AddInput("@ExecutedBy", SqlDbType.NVarChar, Truncate(record.ExecutedBy, 256), 256);
                command.AddInput("@MachineName", SqlDbType.NVarChar, Truncate(record.MachineName, 128), 128);
                command.AddInput("@AppVersion", SqlDbType.NVarChar, Truncate(record.AppVersion, 50), 50);
                command.AddInput("@StartedUtc", SqlDbType.DateTime2, record.StartedUtc);
                command.AddInput("@InterruptRunningBeforeUtc", SqlDbType.DateTime2, record.InterruptRunningBeforeUtc);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        public async Task CompleteAsync(DataOperationRecord record, CancellationToken cancellationToken)
        {
            Guard.NotNull(record, nameof(record));
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_DataOperation_Complete"))
            {
                command.AddInput("@DataOperationId", SqlDbType.UniqueIdentifier, record.DataOperationId);
                command.AddInput("@Status", SqlDbType.NVarChar, record.Status.ToString(), 30);
                command.AddInput("@StatusMessage", SqlDbType.NVarChar, Truncate(record.StatusMessage, 2000), 2000);
                command.AddInput("@RowsRead", SqlDbType.BigInt, record.RowsRead);
                command.AddInput("@RowsInserted", SqlDbType.BigInt, record.RowsInserted);
                command.AddInput("@RowsUpdated", SqlDbType.BigInt, record.RowsUpdated);
                command.AddInput("@RowsDeleted", SqlDbType.BigInt, record.RowsDeleted);
                command.AddInput("@RowsSkipped", SqlDbType.BigInt, record.RowsSkipped);
                command.AddInput("@RowsRejected", SqlDbType.BigInt, record.RowsRejected);
                command.AddInput("@RowsReturned", SqlDbType.BigInt, record.RowsReturned);
                command.AddInput("@ErrorNumber", SqlDbType.Int, record.ErrorNumber);
                command.AddInput("@ErrorMessage", SqlDbType.NVarChar, Truncate(record.ErrorMessage, 2000), 2000);
                command.AddInput("@BackupHistoryId", SqlDbType.BigInt, record.BackupHistoryId);
                command.AddInput("@CompletedUtc", SqlDbType.DateTime2, record.CompletedUtc ?? DateTime.UtcNow);
                command.AddInput("@FileSha256", SqlDbType.Char, string.IsNullOrEmpty(record.FileSha256) ? null : record.FileSha256.ToLowerInvariant(), 64);
                command.AddInput("@FileSizeBytes", SqlDbType.BigInt, record.FileSizeBytes);
                command.AddInput("@RowsAffected", SqlDbType.BigInt, record.RowsAffected);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        public async Task SaveIssuesAsync(Guid dataOperationId, IReadOnlyList<ImportIssue> issues, CancellationToken cancellationToken)
        {
            if (issues == null || issues.Count == 0)
            {
                return;
            }

            var table = new DataTable { Locale = CultureInfo.InvariantCulture };
            table.Columns.Add("Sequence", typeof(int));
            table.Columns.Add("Severity", typeof(string));
            table.Columns.Add("RowNumber", typeof(long));
            table.Columns.Add("Location", typeof(string));
            table.Columns.Add("ColumnName", typeof(string));
            table.Columns.Add("Message", typeof(string));
            for (int i = 0; i < issues.Count && i < MaxIssues; i++)
            {
                ImportIssue issue = issues[i];
                table.Rows.Add(i + 1, issue.Severity.ToString(), issue.RowNumber > 0 ? (object)issue.RowNumber : DBNull.Value,
                    (object)Truncate(issue.Location, 100) ?? DBNull.Value, (object)Truncate(issue.Column, 128) ?? DBNull.Value, Truncate(issue.Message, 1000) ?? string.Empty);
            }

            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_DataOperation_SaveIssues"))
            {
                command.AddInput("@DataOperationId", SqlDbType.UniqueIdentifier, dataOperationId);
                SqlParameter parameter = command.Parameters.Add("@Issues", SqlDbType.Structured);
                parameter.TypeName = "dbo.DataOperationIssueList";
                parameter.Value = table;
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        public async Task<IReadOnlyList<DataOperationRecord>> SearchAsync(DataOperationSearchCriteria criteria, CancellationToken cancellationToken)
        {
            criteria = criteria ?? new DataOperationSearchCriteria();
            var records = new List<DataOperationRecord>();
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_DataOperation_Search"))
            {
                command.AddInput("@OperationType", SqlDbType.NVarChar, Blank(criteria.OperationType), 30);
                command.AddInput("@ServerName", SqlDbType.NVarChar, Truncate(Blank(criteria.ServerName), 256), 256);
                command.AddInput("@DatabaseName", SqlDbType.NVarChar, Truncate(Blank(criteria.DatabaseName), 128), 128);
                command.AddInput("@ObjectName", SqlDbType.NVarChar, Truncate(Blank(criteria.ObjectName), 1000), 1000);
                command.AddInput("@Status", SqlDbType.NVarChar, criteria.Status.HasValue ? criteria.Status.Value.ToString() : null, 30);
                command.AddInput("@FromUtc", SqlDbType.DateTime2, criteria.FromUtc);
                command.AddInput("@ToUtc", SqlDbType.DateTime2, criteria.ToUtc);
                command.AddInput("@Text", SqlDbType.NVarChar, Truncate(Blank(criteria.Text), 200), 200);
                command.AddInput("@Top", SqlDbType.Int, Math.Max(1, Math.Min(2000, criteria.Top)));
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        records.Add(ReadRecord(reader));
                    }
                }
            }

            return records;
        }

        public async Task<DataOperationDetail> GetAsync(Guid dataOperationId, CancellationToken cancellationToken)
        {
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_DataOperation_Get"))
            {
                command.AddInput("@DataOperationId", SqlDbType.UniqueIdentifier, dataOperationId);
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        return null;
                    }

                    var detail = new DataOperationDetail { Operation = ReadRecord(reader) };
                    await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                    var issues = new List<ImportIssue>();
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        ImportIssueSeverity severity;
                        Enum.TryParse(reader.GetNullableString("Severity"), out severity);
                        issues.Add(new ImportIssue
                        {
                            Severity = severity,
                            RowNumber = GetNullableInt64(reader, "RowNumber") ?? 0,
                            Location = reader.GetNullableString("Location"),
                            Column = reader.GetNullableString("ColumnName"),
                            Message = reader.GetNullableString("Message")
                        });
                    }

                    detail.Issues = issues;
                    return detail;
                }
            }
        }

        public async Task<DataOperationRecord> FindPreviousAsync(string operationType, string serverName, string databaseName, string objectName, string fileSha256, CancellationToken cancellationToken)
        {
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_DataOperation_FindPrevious"))
            {
                command.AddInput("@OperationType", SqlDbType.NVarChar, operationType, 30);
                command.AddInput("@ServerName", SqlDbType.NVarChar, Truncate(serverName, 256), 256);
                command.AddInput("@DatabaseName", SqlDbType.NVarChar, Truncate(databaseName, 128), 128);
                command.AddInput("@ObjectName", SqlDbType.NVarChar, Truncate(objectName, 1000), 1000);
                command.AddInput("@FileSha256", SqlDbType.Char, fileSha256, 64);
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? ReadRecord(reader) : null;
                }
            }
        }

        private static DataOperationRecord ReadRecord(SqlDataReader reader)
        {
            DataOperationStatus status;
            Enum.TryParse(reader.GetNullableString("Status"), out status);
            return new DataOperationRecord
            {
                DataOperationId = reader.GetGuid(reader.GetOrdinal("DataOperationId")),
                OperationType = reader.GetNullableString("OperationType"),
                ServerName = reader.GetNullableString("ServerName"),
                DatabaseName = reader.GetNullableString("DatabaseName"),
                ObjectName = reader.GetNullableString("ObjectName"),
                IsProduction = reader.GetBoolean(reader.GetOrdinal("IsProduction")),
                SourceName = reader.GetNullableString("SourceName"),
                SourceFormat = reader.GetNullableString("SourceFormat"),
                FileSha256 = reader.GetNullableString("FileSha256"),
                FileSizeBytes = GetNullableInt64(reader, "FileSizeBytes"),
                Mode = reader.GetNullableString("Mode"),
                TransactionMode = reader.GetNullableString("TransactionMode"),
                BatchSize = reader.GetNullableInt32("BatchSize"),
                Status = status,
                StatusMessage = reader.GetNullableString("StatusMessage"),
                RowsRead = GetNullableInt64(reader, "RowsRead"),
                RowsInserted = GetNullableInt64(reader, "RowsInserted"),
                RowsUpdated = GetNullableInt64(reader, "RowsUpdated"),
                RowsDeleted = GetNullableInt64(reader, "RowsDeleted"),
                RowsSkipped = GetNullableInt64(reader, "RowsSkipped"),
                RowsRejected = GetNullableInt64(reader, "RowsRejected"),
                RowsReturned = GetNullableInt64(reader, "RowsReturned"),
                ErrorNumber = reader.GetNullableInt32("ErrorNumber"),
                ErrorMessage = reader.GetNullableString("ErrorMessage"),
                Details = reader.GetNullableString("Details"),
                BackupHistoryId = GetNullableInt64(reader, "BackupHistoryId"),
                ExecutedBy = reader.GetNullableString("ExecutedBy"),
                MachineName = reader.GetNullableString("MachineName"),
                AppVersion = reader.GetNullableString("AppVersion"),
                StartedUtc = reader.GetDateTime(reader.GetOrdinal("StartedUtc")),
                CompletedUtc = reader.GetNullableDateTime("CompletedUtc"),
                DurationMs = GetNullableInt64(reader, "DurationMs"),
                RowsAffected = HasColumn(reader, "RowsAffected") ? GetNullableInt64(reader, "RowsAffected") : null
            };
        }

        private static bool HasColumn(SqlDataReader reader, string column)
        {
            for (int i = 0; i < reader.FieldCount; i++)
            {
                if (string.Equals(reader.GetName(i), column, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static long? GetNullableInt64(SqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? (long?)null : Convert.ToInt64(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
        }

        private static string FileNameOnly(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return name;
            }

            int slash = Math.Max(name.LastIndexOf('\\'), name.LastIndexOf('/'));
            return slash >= 0 ? name.Substring(slash + 1) : name;
        }

        private static string Blank(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static string Truncate(string value, int length)
        {
            return value == null || value.Length <= length ? value : value.Substring(0, length);
        }
    }
}
