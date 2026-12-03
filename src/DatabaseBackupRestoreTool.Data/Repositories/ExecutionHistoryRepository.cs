using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.SqlServer;
using Microsoft.Data.SqlClient;
using Microsoft.Data.SqlClient.Server;

namespace DatabaseBackupRestoreTool.Data.Repositories
{
    /// <summary>Execution sessions, script results and execution logs (schema version 4).</summary>
    public interface IExecutionHistoryRepository
    {
        Task StartSessionAsync(ExecutionSessionRecord session, CancellationToken cancellationToken);

        Task SaveScriptAsync(Guid executionSessionId, ScriptExecutionRecord script, CancellationToken cancellationToken);

        Task AppendLogAsync(Guid executionSessionId, IReadOnlyList<ExecutionLogRecord> entries, CancellationToken cancellationToken);

        Task CompleteSessionAsync(ExecutionSessionRecord session, CancellationToken cancellationToken);

        Task<ExecutionSessionDetail> GetSessionAsync(Guid executionSessionId, CancellationToken cancellationToken);

        /// <summary>Most recent successful execution of each script hash on the given server and database.</summary>
        Task<IReadOnlyList<PreviousScriptExecution>> FindPreviousExecutionsAsync(string serverName, string databaseName, IEnumerable<string> fileSha256, CancellationToken cancellationToken);

        /// <summary>Sessions matching the criteria, newest first (schema version 8).</summary>
        Task<IReadOnlyList<ExecutionSessionRecord>> SearchSessionsAsync(HistorySearchCriteria criteria, CancellationToken cancellationToken);

        /// <summary>Servers and databases with execution or test history (schema version 8).</summary>
        Task<HistoryFilterValues> GetFilterValuesAsync(CancellationToken cancellationToken);
    }

    public sealed class ExecutionHistoryRepository : IExecutionHistoryRepository
    {
        /// <summary>Log entries are sent in chunks to keep each call small.</summary>
        internal const int LogChunkSize = 500;
        private const int MessageMaxLength = 4000;

        private readonly IAppDatabaseConnectionFactory _connectionFactory;

        public ExecutionHistoryRepository(IAppDatabaseConnectionFactory connectionFactory)
        {
            _connectionFactory = Guard.NotNull(connectionFactory, nameof(connectionFactory));
        }

        public async Task StartSessionAsync(ExecutionSessionRecord session, CancellationToken cancellationToken)
        {
            Guard.NotNull(session, nameof(session));
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_ExecutionSession_Start"))
            {
                command.AddInput("@ExecutionSessionId", SqlDbType.UniqueIdentifier, session.ExecutionSessionId);
                command.AddInput("@ServerName", SqlDbType.NVarChar, Truncate(session.ServerName, 256), 256);
                command.AddInput("@DataSource", SqlDbType.NVarChar, Truncate(session.DataSource, 400), 400);
                command.AddInput("@DatabaseName", SqlDbType.NVarChar, Truncate(session.DatabaseName, 128), 128);
                command.AddInput("@ConnectionProfileName", SqlDbType.NVarChar, Truncate(session.ConnectionProfileName, 100), 100);
                command.AddInput("@IsProduction", SqlDbType.Bit, session.IsProduction);
                command.AddInput("@Environment", SqlDbType.NVarChar, Truncate(session.Environment, 20), 20);
                command.AddInput("@RepositoryFullName", SqlDbType.NVarChar, Truncate(session.RepositoryFullName, 201), 201);
                command.AddInput("@BranchName", SqlDbType.NVarChar, Truncate(session.BranchName, 255), 255);
                command.AddInput("@CommitSha", SqlDbType.VarChar, Truncate(session.CommitSha, 64), 64);
                command.AddInput("@ScriptFolderPath", SqlDbType.NVarChar, Truncate(session.ScriptFolderPath, 1024), 1024);
                command.AddInput("@LocalFolder", SqlDbType.NVarChar, Truncate(session.LocalFolder, 1024), 1024);
                command.AddInput("@RunMode", SqlDbType.NVarChar, session.RunMode.ToString(), 20);
                command.AddInput("@FailurePolicy", SqlDbType.NVarChar, session.FailurePolicy.ToString(), 30);
                command.AddInput("@TransactionMode", SqlDbType.NVarChar, session.TransactionMode.ToString(), 20);
                command.AddInput("@CommandTimeoutSeconds", SqlDbType.Int, session.CommandTimeoutSeconds);
                command.AddInput("@TotalScripts", SqlDbType.Int, session.TotalScripts);
                command.AddInput("@ExecutedBy", SqlDbType.NVarChar, Truncate(session.ExecutedBy, 256), 256);
                command.AddInput("@MachineName", SqlDbType.NVarChar, Truncate(session.MachineName, 128), 128);
                command.AddInput("@AppVersion", SqlDbType.NVarChar, Truncate(session.AppVersion, 50), 50);
                command.AddInput("@StartedUtc", SqlDbType.DateTime2, session.StartedUtc);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        public async Task SaveScriptAsync(Guid executionSessionId, ScriptExecutionRecord script, CancellationToken cancellationToken)
        {
            Guard.NotNull(script, nameof(script));
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_ScriptExecution_Save"))
            {
                command.AddInput("@ExecutionSessionId", SqlDbType.UniqueIdentifier, executionSessionId);
                command.AddInput("@Sequence", SqlDbType.Int, script.Sequence);
                command.AddInput("@ScriptName", SqlDbType.NVarChar, Truncate(script.ScriptName, 260), 260);
                command.AddInput("@RelativePath", SqlDbType.NVarChar, Truncate(script.RelativePath, 1024), 1024);
                command.AddInput("@LocalPath", SqlDbType.NVarChar, Truncate(script.LocalPath, 2048), 2048);
                command.AddInput("@FileSha256", SqlDbType.Char, script.FileSha256, 64);
                command.AddInput("@GitBlobSha", SqlDbType.VarChar, Truncate(script.GitBlobSha, 64), 64);
                command.AddInput("@LocalState", SqlDbType.NVarChar, Truncate(script.LocalState, 30), 30);
                command.AddInput("@Status", SqlDbType.NVarChar, script.Status.ToString(), 10);
                command.AddInput("@StartedUtc", SqlDbType.DateTime2, script.StartedUtc);
                command.AddInput("@CompletedUtc", SqlDbType.DateTime2, script.CompletedUtc);
                command.AddInput("@DurationMs", SqlDbType.BigInt, script.DurationMs);
                command.AddInput("@BatchCount", SqlDbType.Int, script.BatchCount);
                command.AddInput("@BatchesExecuted", SqlDbType.Int, script.BatchesExecuted);
                command.AddInput("@RowsAffected", SqlDbType.BigInt, script.RowsAffected);
                command.AddInput("@ErrorNumber", SqlDbType.Int, script.ErrorNumber);
                command.AddInput("@ErrorSeverity", SqlDbType.TinyInt, script.ErrorSeverity);
                command.AddInput("@ErrorState", SqlDbType.TinyInt, script.ErrorState);
                command.AddInput("@ErrorLine", SqlDbType.Int, script.ErrorLine);
                command.AddInput("@ErrorBatchNumber", SqlDbType.Int, script.ErrorBatchNumber);
                command.AddInput("@ErrorProcedure", SqlDbType.NVarChar, Truncate(script.ErrorProcedure, 128), 128);
                command.AddInput("@ErrorMessage", SqlDbType.NVarChar, Truncate(script.ErrorMessage, MessageMaxLength), MessageMaxLength);
                command.AddInput("@TransactionOutcome", SqlDbType.NVarChar, script.TransactionOutcome.HasValue ? script.TransactionOutcome.Value.ToString() : null, 20);
                command.AddInput("@SkipReason", SqlDbType.NVarChar, Truncate(script.SkipReason, 400), 400);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        public async Task AppendLogAsync(Guid executionSessionId, IReadOnlyList<ExecutionLogRecord> entries, CancellationToken cancellationToken)
        {
            if (entries == null || entries.Count == 0)
            {
                return;
            }

            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            {
                for (int offset = 0; offset < entries.Count; offset += LogChunkSize)
                {
                    List<SqlDataRecord> rows = entries.Skip(offset).Take(LogChunkSize).Select(ToLogRow).ToList();
                    using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_ExecutionLog_Append"))
                    {
                        command.AddInput("@ExecutionSessionId", SqlDbType.UniqueIdentifier, executionSessionId);
                        SqlParameter table = command.Parameters.Add("@Entries", SqlDbType.Structured);
                        table.TypeName = "dbo.ExecutionLogEntryList";
                        table.Value = rows;
                        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                    }
                }
            }
        }

        public async Task CompleteSessionAsync(ExecutionSessionRecord session, CancellationToken cancellationToken)
        {
            Guard.NotNull(session, nameof(session));
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_ExecutionSession_Complete"))
            {
                command.AddInput("@ExecutionSessionId", SqlDbType.UniqueIdentifier, session.ExecutionSessionId);
                command.AddInput("@OverallStatus", SqlDbType.NVarChar, session.OverallStatus.ToString(), 20);
                command.AddInput("@PassedScripts", SqlDbType.Int, session.PassedScripts);
                command.AddInput("@FailedScripts", SqlDbType.Int, session.FailedScripts);
                command.AddInput("@SkippedScripts", SqlDbType.Int, session.SkippedScripts);
                command.AddInput("@StatusMessage", SqlDbType.NVarChar, Truncate(session.StatusMessage, 2000), 2000);
                command.AddInput("@BackupStatus", SqlDbType.NVarChar, session.BackupStatus ?? "NotRequested", 20);
                command.AddInput("@BackupFile", SqlDbType.NVarChar, Truncate(session.BackupFile, 1024), 1024);
                command.AddInput("@CompletedUtc", SqlDbType.DateTime2, session.CompletedUtc ?? DateTime.UtcNow);
                command.AddInput("@RestoreStatus", SqlDbType.NVarChar, session.RestoreStatus ?? "NotApplicable", 20);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        public async Task<ExecutionSessionDetail> GetSessionAsync(Guid executionSessionId, CancellationToken cancellationToken)
        {
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_ExecutionSession_Get"))
            {
                command.AddInput("@ExecutionSessionId", SqlDbType.UniqueIdentifier, executionSessionId);
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        return null;
                    }

                    var detail = new ExecutionSessionDetail { Session = ReadSession(reader) };

                    var scripts = new List<ScriptExecutionRecord>();
                    await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        scripts.Add(ReadScript(reader));
                    }

                    var log = new List<ExecutionLogRecord>();
                    await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        ExecutionLogLevel level;
                        log.Add(new ExecutionLogRecord
                        {
                            LoggedUtc = reader.GetDateTime(reader.GetOrdinal("LoggedUtc")),
                            Level = Enum.TryParse(reader.GetNullableString("Level"), out level) ? level : ExecutionLogLevel.Information,
                            ScriptSequence = reader.GetNullableInt32("ScriptSequence"),
                            Message = reader.GetNullableString("Message")
                        });
                    }

                    detail.Scripts = scripts;
                    detail.Log = log;
                    return detail;
                }
            }
        }

        public async Task<IReadOnlyList<PreviousScriptExecution>> FindPreviousExecutionsAsync(string serverName, string databaseName, IEnumerable<string> fileSha256, CancellationToken cancellationToken)
        {
            List<SqlDataRecord> hashes = (fileSha256 ?? Enumerable.Empty<string>())
                .Where(h => h != null && h.Length == 64)
                .Select(h => h.ToLowerInvariant())
                .Distinct(StringComparer.Ordinal)
                .Select(ToHashRow)
                .ToList();
            var results = new List<PreviousScriptExecution>();
            if (hashes.Count == 0)
            {
                return results;
            }

            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_ScriptExecution_FindPrevious"))
            {
                command.AddInput("@ServerName", SqlDbType.NVarChar, Truncate(serverName, 256), 256);
                command.AddInput("@DatabaseName", SqlDbType.NVarChar, Truncate(databaseName, 128), 128);
                SqlParameter table = command.Parameters.Add("@Hashes", SqlDbType.Structured);
                table.TypeName = "dbo.Sha256List";
                table.Value = hashes;
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        results.Add(new PreviousScriptExecution
                        {
                            FileSha256 = reader.GetNullableString("FileSha256"),
                            ScriptName = reader.GetNullableString("ScriptName"),
                            RelativePath = reader.GetNullableString("RelativePath"),
                            ExecutionSessionId = reader.GetGuid(reader.GetOrdinal("ExecutionSessionId")),
                            StartedUtc = reader.GetDateTime(reader.GetOrdinal("StartedUtc")),
                            ExecutedBy = reader.GetNullableString("ExecutedBy"),
                            CommitSha = reader.GetNullableString("CommitSha"),
                            BranchName = reader.GetNullableString("BranchName")
                        });
                    }
                }
            }

            return results;
        }

        public async Task<IReadOnlyList<ExecutionSessionRecord>> SearchSessionsAsync(HistorySearchCriteria criteria, CancellationToken cancellationToken)
        {
            criteria = criteria ?? new HistorySearchCriteria();
            var sessions = new List<ExecutionSessionRecord>();
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_ExecutionSession_Search"))
            {
                AddSearchParameters(command, criteria);
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        sessions.Add(ReadSession(reader));
                    }
                }
            }

            return sessions;
        }

        public async Task<HistoryFilterValues> GetFilterValuesAsync(CancellationToken cancellationToken)
        {
            var servers = new List<string>();
            var databases = new List<string>();
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_History_GetFilterValues"))
            using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
            {
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    servers.Add(reader.GetNullableString("ServerName"));
                }

                await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    databases.Add(reader.GetNullableString("DatabaseName"));
                }
            }

            return new HistoryFilterValues
            {
                Servers = servers.Where(v => !string.IsNullOrEmpty(v)).ToList(),
                Databases = databases.Where(v => !string.IsNullOrEmpty(v)).ToList()
            };
        }

        /// <summary>Parameters shared by usp_ExecutionSession_Search and usp_TestRun_Search; values are only ever passed as parameters.</summary>
        internal static void AddSearchParameters(SqlCommand command, HistorySearchCriteria criteria)
        {
            command.AddInput("@ServerName", SqlDbType.NVarChar, Blank(Truncate(criteria.ServerName, 256)), 256);
            command.AddInput("@DatabaseName", SqlDbType.NVarChar, Blank(Truncate(criteria.DatabaseName, 128)), 128);
            command.AddInput("@OverallStatus", SqlDbType.NVarChar, criteria.OverallStatus.HasValue ? criteria.OverallStatus.Value.ToString() : null, 20);
            command.AddInput("@FromUtc", SqlDbType.DateTime2, criteria.FromUtc);
            command.AddInput("@ToUtc", SqlDbType.DateTime2, criteria.ToUtc);
            command.AddInput("@Text", SqlDbType.NVarChar, Blank(Truncate(criteria.Text == null ? null : criteria.Text.Trim(), 200)), 200);
            command.AddInput("@Top", SqlDbType.Int, Math.Max(1, Math.Min(HistorySearchCriteria.MaxTop, criteria.Top <= 0 ? HistorySearchCriteria.DefaultTop : criteria.Top)));
        }

        private static string Blank(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }

        private static readonly SqlMetaData[] LogRowMetaData =
        {
            new SqlMetaData("LoggedUtc", SqlDbType.DateTime2, 0, 3),
            new SqlMetaData("Level", SqlDbType.NVarChar, 11),
            new SqlMetaData("ScriptSequence", SqlDbType.Int),
            new SqlMetaData("Message", SqlDbType.NVarChar, MessageMaxLength)
        };

        private static readonly SqlMetaData[] HashRowMetaData =
        {
            new SqlMetaData("FileSha256", SqlDbType.Char, 64)
        };

        private static SqlDataRecord ToLogRow(ExecutionLogRecord entry)
        {
            var row = new SqlDataRecord(LogRowMetaData);
            row.SetDateTime(0, entry.LoggedUtc == default(DateTime) ? DateTime.UtcNow : entry.LoggedUtc);
            row.SetString(1, entry.Level.ToString());
            if (entry.ScriptSequence.HasValue)
            {
                row.SetInt32(2, entry.ScriptSequence.Value);
            }
            else
            {
                row.SetDBNull(2);
            }

            row.SetString(3, Truncate(entry.Message ?? string.Empty, MessageMaxLength));
            return row;
        }

        private static SqlDataRecord ToHashRow(string hash)
        {
            var row = new SqlDataRecord(HashRowMetaData);
            row.SetString(0, hash);
            return row;
        }

        private static ExecutionSessionRecord ReadSession(SqlDataReader reader)
        {
            ExecutionRunMode runMode;
            ExecutionFailurePolicy policy;
            ExecutionTransactionMode transactionMode;
            ExecutionOverallStatus overall;
            Enum.TryParse(reader.GetNullableString("RunMode"), out runMode);
            Enum.TryParse(reader.GetNullableString("FailurePolicy"), out policy);
            Enum.TryParse(reader.GetNullableString("TransactionMode"), out transactionMode);
            Enum.TryParse(reader.GetNullableString("OverallStatus"), out overall);
            int durationOrdinal = reader.GetOrdinal("DurationMs");
            return new ExecutionSessionRecord
            {
                ExecutionSessionId = reader.GetGuid(reader.GetOrdinal("ExecutionSessionId")),
                ServerName = reader.GetNullableString("ServerName"),
                DataSource = reader.GetNullableString("DataSource"),
                DatabaseName = reader.GetNullableString("DatabaseName"),
                ConnectionProfileName = reader.GetNullableString("ConnectionProfileName"),
                IsProduction = reader.GetBoolean(reader.GetOrdinal("IsProduction")),
                Environment = reader.GetNullableString("Environment"),
                RepositoryFullName = reader.GetNullableString("RepositoryFullName"),
                BranchName = reader.GetNullableString("BranchName"),
                CommitSha = reader.GetNullableString("CommitSha"),
                ScriptFolderPath = reader.GetNullableString("ScriptFolderPath"),
                LocalFolder = reader.GetNullableString("LocalFolder"),
                RunMode = runMode,
                FailurePolicy = policy,
                TransactionMode = transactionMode,
                CommandTimeoutSeconds = reader.GetInt32(reader.GetOrdinal("CommandTimeoutSeconds")),
                TotalScripts = reader.GetInt32(reader.GetOrdinal("TotalScripts")),
                PassedScripts = reader.GetInt32(reader.GetOrdinal("PassedScripts")),
                FailedScripts = reader.GetInt32(reader.GetOrdinal("FailedScripts")),
                SkippedScripts = reader.GetInt32(reader.GetOrdinal("SkippedScripts")),
                BackupStatus = reader.GetNullableString("BackupStatus"),
                BackupFile = reader.GetNullableString("BackupFile"),
                RestoreStatus = reader.GetNullableString("RestoreStatus"),
                OverallStatus = overall,
                StatusMessage = reader.GetNullableString("StatusMessage"),
                ExecutedBy = reader.GetNullableString("ExecutedBy"),
                MachineName = reader.GetNullableString("MachineName"),
                AppVersion = reader.GetNullableString("AppVersion"),
                StartedUtc = reader.GetDateTime(reader.GetOrdinal("StartedUtc")),
                CompletedUtc = reader.GetNullableDateTime("CompletedUtc"),
                DurationMs = reader.IsDBNull(durationOrdinal) ? (long?)null : reader.GetInt64(durationOrdinal)
            };
        }

        private static ScriptExecutionRecord ReadScript(SqlDataReader reader)
        {
            ScriptExecutionStatus status;
            ScriptTransactionOutcome outcome;
            Enum.TryParse(reader.GetNullableString("Status"), out status);
            string outcomeText = reader.GetNullableString("TransactionOutcome");
            return new ScriptExecutionRecord
            {
                Sequence = reader.GetInt32(reader.GetOrdinal("Sequence")),
                ScriptName = reader.GetNullableString("ScriptName"),
                RelativePath = reader.GetNullableString("RelativePath"),
                LocalPath = reader.GetNullableString("LocalPath"),
                FileSha256 = reader.GetNullableString("FileSha256"),
                GitBlobSha = reader.GetNullableString("GitBlobSha"),
                LocalState = reader.GetNullableString("LocalState"),
                Status = status,
                StartedUtc = reader.GetNullableDateTime("StartedUtc"),
                CompletedUtc = reader.GetNullableDateTime("CompletedUtc"),
                DurationMs = GetNullableInt64(reader, "DurationMs"),
                BatchCount = reader.GetInt32(reader.GetOrdinal("BatchCount")),
                BatchesExecuted = reader.GetInt32(reader.GetOrdinal("BatchesExecuted")),
                RowsAffected = GetNullableInt64(reader, "RowsAffected"),
                ErrorNumber = reader.GetNullableInt32("ErrorNumber"),
                ErrorSeverity = (byte?)reader.GetNullableInt32("ErrorSeverity"),
                ErrorState = (byte?)reader.GetNullableInt32("ErrorState"),
                ErrorLine = reader.GetNullableInt32("ErrorLine"),
                ErrorBatchNumber = reader.GetNullableInt32("ErrorBatchNumber"),
                ErrorProcedure = reader.GetNullableString("ErrorProcedure"),
                ErrorMessage = reader.GetNullableString("ErrorMessage"),
                TransactionOutcome = outcomeText != null && Enum.TryParse(outcomeText, out outcome) ? outcome : (ScriptTransactionOutcome?)null,
                SkipReason = reader.GetNullableString("SkipReason")
            };
        }

        private static long? GetNullableInt64(SqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? (long?)null : Convert.ToInt64(reader.GetValue(ordinal));
        }

        private static string Truncate(string value, int maxLength)
        {
            return value == null || value.Length <= maxLength ? value : value.Substring(0, maxLength);
        }
    }
}
