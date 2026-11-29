using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.SqlServer;

namespace DatabaseBackupRestoreTool.Data.Repositories
{
    public sealed class AuditLogRepository : IAuditLogRepository
    {
        private readonly IAppDatabaseConnectionFactory _connectionFactory;

        public AuditLogRepository(IAppDatabaseConnectionFactory connectionFactory)
        {
            _connectionFactory = Guard.NotNull(connectionFactory, nameof(connectionFactory));
        }

        public async Task<long> InsertAsync(AuditEntry entry, CancellationToken cancellationToken)
        {
            Guard.NotNull(entry, nameof(entry));
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_AuditLog_Insert"))
            {
                command.AddInput("@EventTimeUtc", SqlDbType.DateTime2, entry.EventTimeUtc == default(DateTime) ? DateTime.UtcNow : entry.EventTimeUtc);
                command.AddInput("@UserName", SqlDbType.NVarChar, Truncate(entry.UserName, 256), 256);
                command.AddInput("@MachineName", SqlDbType.NVarChar, Truncate(entry.MachineName, 128), 128);
                command.AddInput("@Category", SqlDbType.NVarChar, Truncate(entry.Category, 50), 50);
                command.AddInput("@Action", SqlDbType.NVarChar, Truncate(entry.Action, 200), 200);
                command.AddInput("@Details", SqlDbType.NVarChar, entry.Details, -1);
                command.AddInput("@Outcome", SqlDbType.NVarChar, Truncate(entry.Outcome, 20), 20);
                command.AddInput("@CorrelationId", SqlDbType.UniqueIdentifier, entry.CorrelationId == Guid.Empty ? (object)null : entry.CorrelationId);
                SqlParameter id = command.AddOutput("@AuditLogId", SqlDbType.BigInt);

                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                return id.Value == DBNull.Value ? 0L : Convert.ToInt64(id.Value);
            }
        }

        public async Task<IReadOnlyList<AuditEntry>> GetRecentAsync(int top, CancellationToken cancellationToken)
        {
            var results = new List<AuditEntry>();
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_AuditLog_GetRecent"))
            {
                command.AddInput("@Top", SqlDbType.Int, Math.Max(1, Math.Min(top, 1000)));
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        results.Add(new AuditEntry
                        {
                            AuditLogId = reader.GetInt64(reader.GetOrdinal("AuditLogId")),
                            EventTimeUtc = reader.GetDateTime(reader.GetOrdinal("EventTimeUtc")),
                            UserName = reader.GetNullableString("UserName"),
                            MachineName = reader.GetNullableString("MachineName"),
                            Category = reader.GetNullableString("Category"),
                            Action = reader.GetNullableString("Action"),
                            Details = reader.GetNullableString("Details"),
                            Outcome = reader.GetNullableString("Outcome"),
                            CorrelationId = reader.IsDBNull(reader.GetOrdinal("CorrelationId")) ? Guid.Empty : reader.GetGuid(reader.GetOrdinal("CorrelationId"))
                        });
                    }
                }
            }

            return results;
        }

        private static string Truncate(string value, int maxLength)
        {
            return value == null || value.Length <= maxLength ? value : value.Substring(0, maxLength);
        }
    }
}
