using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Data.SqlServer
{
    /// <summary>Opens connections for executing script batches against the target database.</summary>
    public interface ISqlScriptExecutor
    {
        /// <summary>
        /// Opens a new, non-pooled connection. Every script gets its own connection, so SET options, temporary
        /// tables and the database context of one script never leak into the next.
        /// </summary>
        Task<ISqlExecutionConnection> OpenAsync(string connectionString, CancellationToken cancellationToken);

        /// <summary>
        /// Takes the exclusive execution lock of the target database (sp_getapplock, session owned) on a separate
        /// connection. Returns null when another session holds it. Dispose the result to release the lock.
        /// </summary>
        Task<IDisposable> TryAcquireExecutionLockAsync(string connectionString, string resource, CancellationToken cancellationToken);
    }

    /// <summary>One connection used to execute the batches of one script.</summary>
    public interface ISqlExecutionConnection : IDisposable
    {
        /// <summary>PRINT output and other informational messages (severity 10 or lower).</summary>
        event EventHandler<SqlServerMessage> MessageReceived;

        /// <summary>Current database of the connection (changes when a script runs USE).</summary>
        string Database { get; }

        /// <summary>Executes one batch. Never throws for SQL errors, timeouts or cancellation: see the outcome.</summary>
        Task<SqlBatchOutcome> ExecuteBatchAsync(string sql, int timeoutSeconds, CancellationToken cancellationToken);

        /// <summary>Returns @@TRANCOUNT, or -1 if the connection is no longer usable.</summary>
        Task<int> GetTransactionCountAsync();

        Task BeginTransactionAsync();

        /// <summary>Commits the open transaction (no effect when none is open).</summary>
        Task CommitAsync();

        /// <summary>Rolls back any open transaction. Returns false when the connection is no longer usable.</summary>
        Task<bool> RollbackAsync();
    }

    public sealed class SqlScriptExecutor : ISqlScriptExecutor
    {
        public const string DefaultLockResource = "DatabaseBackupRestoreTool.ScriptExecution";
        private const int ControlTimeoutSeconds = 30;

        public async Task<ISqlExecutionConnection> OpenAsync(string connectionString, CancellationToken cancellationToken)
        {
            SqlConnection connection = new SqlConnection(PrepareConnectionString(connectionString));
            try
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                return new SqlExecutionConnection(connection);
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        public async Task<IDisposable> TryAcquireExecutionLockAsync(string connectionString, string resource, CancellationToken cancellationToken)
        {
            Guard.NotNullOrWhiteSpace(resource, nameof(resource));
            var connection = new SqlConnection(PrepareConnectionString(connectionString));
            try
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                using (SqlCommand command = connection.CreateCommand())
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.CommandText = "sys.sp_getapplock";
                    command.CommandTimeout = ControlTimeoutSeconds;
                    command.Parameters.Add(new SqlParameter("@Resource", SqlDbType.NVarChar, 255) { Value = resource });
                    command.Parameters.Add(new SqlParameter("@LockMode", SqlDbType.VarChar, 32) { Value = "Exclusive" });
                    command.Parameters.Add(new SqlParameter("@LockOwner", SqlDbType.VarChar, 32) { Value = "Session" });
                    command.Parameters.Add(new SqlParameter("@LockTimeout", SqlDbType.Int) { Value = 0 });
                    command.Parameters.Add(new SqlParameter("@DbPrincipal", SqlDbType.NVarChar, 128) { Value = "public" });
                    SqlParameter result = command.Parameters.Add(new SqlParameter("@Result", SqlDbType.Int) { Direction = ParameterDirection.ReturnValue });
                    await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

                    int code = result.Value == DBNull.Value ? -999 : Convert.ToInt32(result.Value);
                    if (code >= 0)
                    {
                        return connection;
                    }

                    connection.Dispose();
                    if (code == -1)
                    {
                        return null;
                    }

                    throw new InvalidOperationException("sp_getapplock returned " + code + ".");
                }
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        /// <summary>Script connections are not pooled, so closing them ends the session on the server.</summary>
        internal static string PrepareConnectionString(string connectionString)
        {
            Guard.NotNullOrWhiteSpace(connectionString, nameof(connectionString));
            var builder = new SqlConnectionStringBuilder(connectionString)
            {
                Pooling = false,
                MultipleActiveResultSets = false
            };
            return builder.ConnectionString;
        }

        private sealed class SqlExecutionConnection : ISqlExecutionConnection
        {
            private readonly SqlConnection _connection;

            public SqlExecutionConnection(SqlConnection connection)
            {
                _connection = connection;
                _connection.FireInfoMessageEventOnUserErrors = false;
                _connection.InfoMessage += Connection_InfoMessage;
            }

            public event EventHandler<SqlServerMessage> MessageReceived;

            public string Database => _connection.State == ConnectionState.Open ? _connection.Database : null;

            public async Task<SqlBatchOutcome> ExecuteBatchAsync(string sql, int timeoutSeconds, CancellationToken cancellationToken)
            {
                var outcome = new SqlBatchOutcome();
                Stopwatch stopwatch = Stopwatch.StartNew();
                try
                {
                    using (SqlCommand command = _connection.CreateCommand())
                    {
                        command.CommandType = CommandType.Text;
                        command.CommandText = sql;
                        command.CommandTimeout = Math.Max(0, timeoutSeconds);
                        using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                        {
                            do
                            {
                                if (reader.FieldCount > 0)
                                {
                                    outcome.ResultSets++;
                                }

                                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                                {
                                    outcome.RowsReturned++;
                                }
                            }
                            while (await reader.NextResultAsync(cancellationToken).ConfigureAwait(false));

                            reader.Close();
                            outcome.RowsAffected = reader.RecordsAffected >= 0 ? reader.RecordsAffected : (long?)null;
                        }
                    }

                    outcome.Succeeded = true;
                }
                catch (SqlException ex)
                {
                    outcome.Errors = Convert(ex);
                    outcome.Error = FirstError(outcome.Errors);
                    outcome.Cancelled = cancellationToken.IsCancellationRequested;
                    outcome.TimedOut = !outcome.Cancelled && ex.Number == SqlErrorNumbers.Timeout;
                    outcome.ConnectionBroken = _connection.State != ConnectionState.Open || ex.Class >= 20;
                }
                catch (OperationCanceledException)
                {
                    outcome.Cancelled = true;
                    outcome.ConnectionBroken = _connection.State != ConnectionState.Open;
                }
                catch (InvalidOperationException ex)
                {
                    // The connection was closed by the server (for example KILL) while the batch was running.
                    outcome.Error = new SqlServerMessage { Severity = 20, Message = ex.Message };
                    outcome.Errors = new[] { outcome.Error };
                    outcome.Cancelled = cancellationToken.IsCancellationRequested;
                    outcome.ConnectionBroken = true;
                }
                finally
                {
                    stopwatch.Stop();
                    outcome.Duration = stopwatch.Elapsed;
                }

                if (outcome.Cancelled)
                {
                    // The server reports a cancelled command as "A severe error occurred..."; report what really happened.
                    outcome.Error = new SqlServerMessage { Severity = 11, Message = "Execution was cancelled by the user." };
                    outcome.Errors = new[] { outcome.Error };
                }

                return outcome;
            }

            public async Task<int> GetTransactionCountAsync()
            {
                if (_connection.State != ConnectionState.Open)
                {
                    return -1;
                }

                try
                {
                    using (SqlCommand command = CreateControlCommand("SELECT @@TRANCOUNT;"))
                    {
                        object value = await command.ExecuteScalarAsync().ConfigureAwait(false);
                        return System.Convert.ToInt32(value);
                    }
                }
                catch (SqlException)
                {
                    return -1;
                }
                catch (InvalidOperationException)
                {
                    return -1;
                }
            }

            public async Task BeginTransactionAsync()
            {
                using (SqlCommand command = CreateControlCommand("BEGIN TRANSACTION;"))
                {
                    await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                }
            }

            public async Task CommitAsync()
            {
                using (SqlCommand command = CreateControlCommand("IF @@TRANCOUNT > 0 COMMIT TRANSACTION;"))
                {
                    await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                }
            }

            public async Task<bool> RollbackAsync()
            {
                if (_connection.State != ConnectionState.Open)
                {
                    return false;
                }

                try
                {
                    using (SqlCommand command = CreateControlCommand("IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;"))
                    {
                        await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                        return true;
                    }
                }
                catch (SqlException)
                {
                    return false;
                }
                catch (InvalidOperationException)
                {
                    return false;
                }
            }

            public void Dispose()
            {
                _connection.InfoMessage -= Connection_InfoMessage;
                _connection.Dispose();
            }

            private SqlCommand CreateControlCommand(string sql)
            {
                SqlCommand command = _connection.CreateCommand();
                command.CommandType = CommandType.Text;
                command.CommandText = sql;
                command.CommandTimeout = ControlTimeoutSeconds;
                return command;
            }

            private void Connection_InfoMessage(object sender, SqlInfoMessageEventArgs e)
            {
                EventHandler<SqlServerMessage> handler = MessageReceived;
                if (handler == null)
                {
                    return;
                }

                foreach (SqlError error in e.Errors)
                {
                    handler(this, ToMessage(error));
                }
            }

            private static IReadOnlyList<SqlServerMessage> Convert(SqlException ex)
            {
                var messages = new List<SqlServerMessage>();
                foreach (SqlError error in ex.Errors)
                {
                    messages.Add(ToMessage(error));
                }

                if (messages.Count == 0)
                {
                    messages.Add(new SqlServerMessage { Number = ex.Number, Severity = ex.Class, State = ex.State, LineNumber = ex.LineNumber, Procedure = ex.Procedure, Message = ex.Message });
                }

                return messages;
            }

            private static SqlServerMessage FirstError(IReadOnlyList<SqlServerMessage> messages)
            {
                foreach (SqlServerMessage message in messages)
                {
                    if (message.Severity > 10)
                    {
                        return message;
                    }
                }

                return messages.Count > 0 ? messages[0] : null;
            }

            private static SqlServerMessage ToMessage(SqlError error)
            {
                return new SqlServerMessage
                {
                    Number = error.Number,
                    Severity = error.Class,
                    State = error.State,
                    LineNumber = error.LineNumber,
                    Procedure = string.IsNullOrEmpty(error.Procedure) ? null : error.Procedure,
                    Message = error.Message
                };
            }
        }
    }
}
