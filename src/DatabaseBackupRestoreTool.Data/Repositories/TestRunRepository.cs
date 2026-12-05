using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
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
    /// <summary>Test runs and their results (dbo.TestRun, dbo.TestCaseResult, schema version 7).</summary>
    public interface ITestRunRepository
    {
        Task StartAsync(TestRunRecord run, CancellationToken cancellationToken);

        /// <summary>Stores (or replaces, by sequence) results of a running test run.</summary>
        Task SaveResultsAsync(Guid testRunId, IEnumerable<TestCaseRecord> results, CancellationToken cancellationToken);

        /// <summary>Records the outcome; the totals are counted from the stored results.</summary>
        Task CompleteAsync(Guid testRunId, ExecutionOverallStatus status, string message, DateTime completedUtc, CancellationToken cancellationToken);

        Task<IReadOnlyList<TestRunRecord>> ListAsync(string serverName, string databaseName, int top, CancellationToken cancellationToken);

        /// <summary>A run with its results, or null.</summary>
        Task<TestRunDetail> GetAsync(Guid testRunId, CancellationToken cancellationToken);

        /// <summary>Runs matching the criteria, newest first (schema version 8).</summary>
        Task<IReadOnlyList<TestRunRecord>> SearchAsync(HistorySearchCriteria criteria, CancellationToken cancellationToken);
    }

    public sealed class TestRunRepository : ITestRunRepository
    {
        private const int ChunkSize = 500;

        private static readonly SqlMetaData[] ResultMetaData =
        {
            new SqlMetaData("Sequence", SqlDbType.Int),
            new SqlMetaData("Category", SqlDbType.NVarChar, 20),
            new SqlMetaData("TestName", SqlDbType.NVarChar, 400),
            new SqlMetaData("ObjectName", SqlDbType.NVarChar, 400),
            new SqlMetaData("ScriptPath", SqlDbType.NVarChar, 1024),
            new SqlMetaData("FileSha256", SqlDbType.Char, 64),
            new SqlMetaData("Status", SqlDbType.NVarChar, 20),
            new SqlMetaData("Expected", SqlDbType.NVarChar, 1000),
            new SqlMetaData("Actual", SqlDbType.NVarChar, 1000),
            new SqlMetaData("StartedUtc", SqlDbType.DateTime2, 0, 3),
            new SqlMetaData("DurationMs", SqlDbType.BigInt),
            new SqlMetaData("ErrorNumber", SqlDbType.Int),
            new SqlMetaData("ErrorLine", SqlDbType.Int),
            new SqlMetaData("ErrorMessage", SqlDbType.NVarChar, 2000),
            new SqlMetaData("Details", SqlDbType.NVarChar, 4000)
        };

        private readonly IAppDatabaseConnectionFactory _connectionFactory;

        public TestRunRepository(IAppDatabaseConnectionFactory connectionFactory)
        {
            _connectionFactory = Guard.NotNull(connectionFactory, nameof(connectionFactory));
        }

        public async Task StartAsync(TestRunRecord run, CancellationToken cancellationToken)
        {
            Guard.NotNull(run, nameof(run));
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_TestRun_Start"))
            {
                command.AddInput("@TestRunId", SqlDbType.UniqueIdentifier, run.TestRunId);
                command.AddInput("@ServerName", SqlDbType.NVarChar, Truncate(run.ServerName, 256), 256);
                command.AddInput("@DatabaseName", SqlDbType.NVarChar, Truncate(run.DatabaseName, 128), 128);
                command.AddInput("@IsProduction", SqlDbType.Bit, run.IsProduction);
                command.AddInput("@IsolationMode", SqlDbType.NVarChar, run.IsolationMode.ToString(), 20);
                command.AddInput("@RunMode", SqlDbType.NVarChar, run.RunMode.ToString(), 20);
                command.AddInput("@RepositoryFullName", SqlDbType.NVarChar, Truncate(run.RepositoryFullName, 200), 200);
                command.AddInput("@BranchName", SqlDbType.NVarChar, Truncate(run.BranchName, 250), 250);
                command.AddInput("@CommitSha", SqlDbType.Char, run.CommitSha != null && run.CommitSha.Length == 40 ? run.CommitSha : null, 40);
                command.AddInput("@RestoreHistoryId", SqlDbType.BigInt, run.RestoreHistoryId);
                command.AddInput("@TotalTests", SqlDbType.Int, run.TotalTests);
                command.AddInput("@ExecutedBy", SqlDbType.NVarChar, Truncate(run.ExecutedBy, 256), 256);
                command.AddInput("@MachineName", SqlDbType.NVarChar, Truncate(run.MachineName, 128), 128);
                command.AddInput("@AppVersion", SqlDbType.NVarChar, Truncate(run.AppVersion, 50), 50);
                command.AddInput("@StartedUtc", SqlDbType.DateTime2, run.StartedUtc);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        public async Task SaveResultsAsync(Guid testRunId, IEnumerable<TestCaseRecord> results, CancellationToken cancellationToken)
        {
            List<TestCaseRecord> all = (results ?? Enumerable.Empty<TestCaseRecord>()).ToList();
            if (all.Count == 0)
            {
                return;
            }

            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            {
                for (int offset = 0; offset < all.Count; offset += ChunkSize)
                {
                    using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_TestRun_SaveResults"))
                    {
                        command.AddInput("@TestRunId", SqlDbType.UniqueIdentifier, testRunId);
                        SqlParameter table = command.Parameters.Add("@Results", SqlDbType.Structured);
                        table.TypeName = "dbo.TestCaseResultList";
                        table.Value = all.Skip(offset).Take(ChunkSize).Select(ToRow).ToList();
                        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                    }
                }
            }
        }

        public async Task CompleteAsync(Guid testRunId, ExecutionOverallStatus status, string message, DateTime completedUtc, CancellationToken cancellationToken)
        {
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_TestRun_Complete"))
            {
                command.AddInput("@TestRunId", SqlDbType.UniqueIdentifier, testRunId);
                command.AddInput("@OverallStatus", SqlDbType.NVarChar, status.ToString(), 20);
                command.AddInput("@StatusMessage", SqlDbType.NVarChar, Truncate(message, 2000), 2000);
                command.AddInput("@CompletedUtc", SqlDbType.DateTime2, completedUtc);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        public async Task<IReadOnlyList<TestRunRecord>> ListAsync(string serverName, string databaseName, int top, CancellationToken cancellationToken)
        {
            var runs = new List<TestRunRecord>();
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_TestRun_List"))
            {
                command.AddInput("@ServerName", SqlDbType.NVarChar, Truncate(serverName, 256), 256);
                command.AddInput("@DatabaseName", SqlDbType.NVarChar, Truncate(databaseName, 128), 128);
                command.AddInput("@Top", SqlDbType.Int, top);
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        runs.Add(ReadRun(reader));
                    }
                }
            }

            return runs;
        }

        public async Task<IReadOnlyList<TestRunRecord>> SearchAsync(HistorySearchCriteria criteria, CancellationToken cancellationToken)
        {
            var runs = new List<TestRunRecord>();
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_TestRun_Search"))
            {
                ExecutionHistoryRepository.AddSearchParameters(command, criteria ?? new HistorySearchCriteria());
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        runs.Add(ReadRun(reader));
                    }
                }
            }

            return runs;
        }

        public async Task<TestRunDetail> GetAsync(Guid testRunId, CancellationToken cancellationToken)
        {
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_TestRun_Get"))
            {
                command.AddInput("@TestRunId", SqlDbType.UniqueIdentifier, testRunId);
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        return null;
                    }

                    var detail = new TestRunDetail { Run = ReadRun(reader) };
                    var results = new List<TestCaseRecord>();
                    await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        TestCategory category;
                        TestStatus status;
                        Enum.TryParse(reader.GetNullableString("Category"), out category);
                        Enum.TryParse(reader.GetNullableString("Status"), out status);
                        results.Add(new TestCaseRecord
                        {
                            Sequence = reader.GetInt32(reader.GetOrdinal("Sequence")),
                            Category = category,
                            TestName = reader.GetNullableString("TestName"),
                            ObjectName = reader.GetNullableString("ObjectName"),
                            ScriptPath = reader.GetNullableString("ScriptPath"),
                            FileSha256 = reader.GetNullableString("FileSha256"),
                            Status = status,
                            Expected = reader.GetNullableString("Expected"),
                            Actual = reader.GetNullableString("Actual"),
                            StartedUtc = reader.GetNullableDateTime("StartedUtc"),
                            DurationMs = GetNullableInt64(reader, "DurationMs"),
                            ErrorNumber = reader.GetNullableInt32("ErrorNumber"),
                            ErrorLine = reader.GetNullableInt32("ErrorLine"),
                            ErrorMessage = reader.GetNullableString("ErrorMessage"),
                            Details = reader.GetNullableString("Details")
                        });
                    }

                    detail.Results = results;
                    return detail;
                }
            }
        }

        private static TestRunRecord ReadRun(SqlDataReader reader)
        {
            TestIsolationMode isolation;
            ExecutionRunMode mode;
            ExecutionOverallStatus status;
            Enum.TryParse(reader.GetNullableString("IsolationMode"), out isolation);
            Enum.TryParse(reader.GetNullableString("RunMode"), out mode);
            Enum.TryParse(reader.GetNullableString("OverallStatus"), out status);
            return new TestRunRecord
            {
                TestRunId = reader.GetGuid(reader.GetOrdinal("TestRunId")),
                ServerName = reader.GetNullableString("ServerName"),
                DatabaseName = reader.GetNullableString("DatabaseName"),
                IsProduction = reader.GetBoolean(reader.GetOrdinal("IsProduction")),
                IsolationMode = isolation,
                RunMode = mode,
                RepositoryFullName = reader.GetNullableString("RepositoryFullName"),
                BranchName = reader.GetNullableString("BranchName"),
                CommitSha = reader.GetNullableString("CommitSha"),
                RestoreHistoryId = GetNullableInt64(reader, "RestoreHistoryId"),
                TotalTests = reader.GetInt32(reader.GetOrdinal("TotalTests")),
                PassedTests = reader.GetInt32(reader.GetOrdinal("PassedTests")),
                FailedTests = reader.GetInt32(reader.GetOrdinal("FailedTests")),
                WarningTests = reader.GetInt32(reader.GetOrdinal("WarningTests")),
                SkippedTests = reader.GetInt32(reader.GetOrdinal("SkippedTests")),
                OverallStatus = status,
                StatusMessage = reader.GetNullableString("StatusMessage"),
                ExecutedBy = reader.GetNullableString("ExecutedBy"),
                MachineName = reader.GetNullableString("MachineName"),
                AppVersion = reader.GetNullableString("AppVersion"),
                StartedUtc = reader.GetDateTime(reader.GetOrdinal("StartedUtc")),
                CompletedUtc = reader.GetNullableDateTime("CompletedUtc"),
                DurationMs = GetNullableInt64(reader, "DurationMs")
            };
        }

        private static SqlDataRecord ToRow(TestCaseRecord result)
        {
            var row = new SqlDataRecord(ResultMetaData);
            row.SetInt32(0, result.Sequence);
            row.SetString(1, result.Category.ToString());
            row.SetString(2, Truncate(string.IsNullOrEmpty(result.TestName) ? "(unnamed)" : result.TestName, 400));
            SetString(row, 3, result.ObjectName, 400);
            SetString(row, 4, result.ScriptPath, 1024);
            SetString(row, 5, result.FileSha256 != null && result.FileSha256.Length == 64 ? result.FileSha256 : null, 64);
            row.SetString(6, result.Status.ToString());
            SetString(row, 7, result.Expected, 1000);
            SetString(row, 8, result.Actual, 1000);
            if (result.StartedUtc.HasValue)
            {
                row.SetDateTime(9, result.StartedUtc.Value);
            }
            else
            {
                row.SetDBNull(9);
            }

            if (result.DurationMs.HasValue)
            {
                row.SetInt64(10, result.DurationMs.Value);
            }
            else
            {
                row.SetDBNull(10);
            }

            SetInt(row, 11, result.ErrorNumber);
            SetInt(row, 12, result.ErrorLine);
            SetString(row, 13, result.ErrorMessage, 2000);
            SetString(row, 14, result.Details, 4000);
            return row;
        }

        private static void SetString(SqlDataRecord row, int ordinal, string value, int maxLength)
        {
            if (value == null)
            {
                row.SetDBNull(ordinal);
            }
            else
            {
                row.SetString(ordinal, Truncate(value, maxLength));
            }
        }

        private static void SetInt(SqlDataRecord row, int ordinal, int? value)
        {
            if (value.HasValue)
            {
                row.SetInt32(ordinal, value.Value);
            }
            else
            {
                row.SetDBNull(ordinal);
            }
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
