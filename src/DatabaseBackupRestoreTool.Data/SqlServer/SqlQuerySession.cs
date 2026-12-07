using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Data.SqlServer
{
    /// <summary>Creates query sessions (one per query editor tab).</summary>
    public interface ISqlQuerySessionFactory
    {
        /// <summary>Opens a new, non-pooled connection with SSMS-like SET options.</summary>
        Task<ISqlQuerySession> OpenAsync(string connectionString, CancellationToken cancellationToken);
    }

    /// <summary>
    /// The connection of one query editor tab. It stays open between executions, like a query window in SSMS, so that
    /// a transaction begun by one execution can be committed or rolled back by a later one, and temporary tables and
    /// SET options carry over. Not thread-safe: one execution at a time.
    /// </summary>
    public interface ISqlQuerySession : IDisposable
    {
        /// <summary>False once the connection was closed or broken.</summary>
        bool IsOpen { get; }

        /// <summary>The server's process id of the session (@@SPID).</summary>
        int ServerProcessId { get; }

        /// <summary>The current database (changes with USE).</summary>
        string Database { get; }

        /// <summary>
        /// Executes one batch and reads every result set. Never throws for SQL errors, timeouts or cancellation: see the
        /// outcome. Errors do not stop the batch on the client (as in SSMS); the server decides whether the batch goes on.
        /// </summary>
        /// <param name="maxRows">Rows kept per result set; the rest are read and counted.</param>
        Task<QueryBatchOutcome> ExecuteAsync(string sql, int timeoutSeconds, int maxRows, CancellationToken cancellationToken);

        /// <summary>@@TRANCOUNT, or -1 when the connection is not usable.</summary>
        Task<int> GetTransactionCountAsync();

        Task BeginTransactionAsync();

        /// <summary>Commits every open transaction level (no effect when none is open).</summary>
        Task CommitAsync();

        /// <summary>Rolls back any open transaction. False when the connection is not usable.</summary>
        Task<bool> RollbackAsync();

        /// <summary>Switches the session to another database (USE). Throws <see cref="SqlException"/> when refused.</summary>
        Task ChangeDatabaseAsync(string database, CancellationToken cancellationToken);
    }

    public sealed class SqlQuerySessionFactory : ISqlQuerySessionFactory
    {
        /// <summary>Applied when the session opens: the defaults of SQL Server Management Studio.</summary>
        internal const string SessionOptions =
            "SET ANSI_NULLS, ANSI_PADDING, ANSI_WARNINGS, ARITHABORT, CONCAT_NULL_YIELDS_NULL, QUOTED_IDENTIFIER ON; " +
            "SET NUMERIC_ROUNDABORT OFF; SET XACT_ABORT OFF; SET IMPLICIT_TRANSACTIONS OFF; SELECT @@SPID;";

        public async Task<ISqlQuerySession> OpenAsync(string connectionString, CancellationToken cancellationToken)
        {
            var connection = new SqlConnection(SqlScriptExecutor.PrepareConnectionString(connectionString));
            try
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                int spid;
                using (SqlCommand command = connection.CreateCommand())
                {
                    command.CommandText = SessionOptions;
                    command.CommandTimeout = 30;
                    spid = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture);
                }

                return new SqlQuerySession(connection, spid);
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }
    }

    internal sealed class SqlQuerySession : ISqlQuerySession
    {
        private const int ControlTimeoutSeconds = 30;
        private readonly SqlConnection _connection;
        private List<QueryMessage> _messages;
        private bool _broken;

        public SqlQuerySession(SqlConnection connection, int spid)
        {
            _connection = connection;
            ServerProcessId = spid;

            // Errors arrive as messages and do not end the reader, so the result sets and messages after an error in
            // the same batch are still shown (as in SSMS). Severity 20+ errors and timeouts still throw.
            _connection.FireInfoMessageEventOnUserErrors = true;
            _connection.InfoMessage += Connection_InfoMessage;
        }

        public bool IsOpen => !_broken && _connection.State == ConnectionState.Open;

        public int ServerProcessId { get; }

        public string Database => _connection.State == ConnectionState.Open ? _connection.Database : null;

        public async Task<QueryBatchOutcome> ExecuteAsync(string sql, int timeoutSeconds, int maxRows, CancellationToken cancellationToken)
        {
            var outcome = new QueryBatchOutcome();
            _messages = new List<QueryMessage>();
            maxRows = Math.Max(1, maxRows);
            Stopwatch stopwatch = Stopwatch.StartNew();
            long? affected = null;
            try
            {
                using (SqlCommand command = _connection.CreateCommand())
                {
                    command.CommandType = CommandType.Text;
                    command.CommandText = sql;
                    command.CommandTimeout = Math.Max(0, timeoutSeconds);
                    command.StatementCompleted += (sender, e) =>
                    {
                        AddMessage(new QueryMessage
                        {
                            Kind = QueryMessageKind.RowsAffected,
                            Text = e.RecordCount == 1 ? "(1 row affected)" : "(" + e.RecordCount.ToString(CultureInfo.InvariantCulture) + " rows affected)"
                        });
                    };

                    using (SqlDataReader reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess, cancellationToken).ConfigureAwait(false))
                    {
                        await ReadResultsAsync(reader, outcome, maxRows, cancellationToken).ConfigureAwait(false);
                        reader.Close();
                        if (reader.RecordsAffected >= 0)
                        {
                            affected = reader.RecordsAffected;
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                outcome.Cancelled = cancellationToken.IsCancellationRequested;
                outcome.TimedOut = !outcome.Cancelled && ex.Number == SqlErrorNumbers.Timeout;
                if (!outcome.Cancelled)
                {
                    foreach (SqlError error in ex.Errors)
                    {
                        AddMessage(ToMessage(error));
                    }

                    if (ex.Errors.Count == 0)
                    {
                        AddMessage(new QueryMessage { Kind = QueryMessageKind.Error, Number = ex.Number, Severity = ex.Class, State = ex.State, ServerLine = ex.LineNumber, Text = ex.Message });
                    }
                }

                _broken = _connection.State != ConnectionState.Open || ex.Class >= 20;
            }
            catch (OperationCanceledException)
            {
                outcome.Cancelled = true;
                _broken = _connection.State != ConnectionState.Open;
            }
            catch (InvalidOperationException ex)
            {
                // The server closed the connection (KILL, severe error) while the batch ran, or a value could not be read.
                outcome.Cancelled = cancellationToken.IsCancellationRequested;
                _broken = _connection.State != ConnectionState.Open;
                AddMessage(new QueryMessage { Kind = QueryMessageKind.Error, Severity = (byte)(_broken ? 20 : 16), Text = ex.Message });
            }
            finally
            {
                stopwatch.Stop();
                outcome.Duration = stopwatch.Elapsed;
            }

            if (outcome.Cancelled)
            {
                _messages.RemoveAll(m => m.Kind == QueryMessageKind.Error && (m.Severity >= 20 || m.Number == 0));
                AddMessage(new QueryMessage { Kind = QueryMessageKind.Tool, Text = "Execution was cancelled by the user." });
            }
            else if (outcome.TimedOut)
            {
                AddMessage(new QueryMessage { Kind = QueryMessageKind.Tool, Text = "The query timed out after " + timeoutSeconds.ToString(CultureInfo.InvariantCulture) + " seconds." });
            }

            outcome.ConnectionBroken = _broken;
            outcome.RowsAffected = affected;
            outcome.Messages = _messages;
            outcome.FirstError = _messages.Find(m => m.Kind == QueryMessageKind.Error);
            outcome.Succeeded = !outcome.Cancelled && !outcome.TimedOut && !_broken && outcome.FirstError == null;
            _messages = null;
            return outcome;
        }

        private async Task ReadResultsAsync(SqlDataReader reader, QueryBatchOutcome outcome, int maxRows, CancellationToken cancellationToken)
        {
            do
            {
                if (reader.FieldCount == 0)
                {
                    continue;
                }

                bool keep = outcome.ResultSets.Count < SqlQueryLimits.MaxResultSets;
                var set = new QueryResultSet { Number = outcome.ResultSets.Count + 1 };
                int fields = reader.FieldCount;
                var kinds = new ValueKind[fields];
                for (int i = 0; i < fields; i++)
                {
                    string typeName = reader.GetDataTypeName(i);
                    set.Columns.Add(new QueryResultColumn { Name = reader.GetName(i), DataTypeName = ShortTypeName(typeName) });
                    kinds[i] = KindOf(reader, i, typeName);
                }

                long count = 0;
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    count++;
                    if (!keep || set.Rows.Count >= maxRows)
                    {
                        continue;
                    }

                    var values = new object[fields];
                    for (int i = 0; i < fields; i++)
                    {
                        bool cut;
                        values[i] = ReadValue(reader, i, kinds[i], out cut);
                        if (cut)
                        {
                            set.TruncatedValues++;
                        }
                    }

                    set.Rows.Add(values);
                }

                set.TotalRows = count;
                outcome.RowsReturned += count;
                if (keep)
                {
                    outcome.ResultSets.Add(set);
                }
            }
            while (await reader.NextResultAsync(cancellationToken).ConfigureAwait(false));
        }

        private enum ValueKind
        {
            Plain,
            Text,
            Binary,
            Xml,
            Decimal,
            Unreadable
        }

        private static ValueKind KindOf(SqlDataReader reader, int ordinal, string typeName)
        {
            Type type;
            try
            {
                type = reader.GetFieldType(ordinal);
            }
            catch (Exception ex) when (ex is System.IO.FileNotFoundException || ex is TypeLoadException || ex is InvalidOperationException || ex is ArgumentException)
            {
                return ValueKind.Unreadable;
            }

            if (type == null)
            {
                return ValueKind.Unreadable;
            }

            string lower = (typeName ?? string.Empty).ToLowerInvariant();
            if (lower.EndsWith("xml", StringComparison.Ordinal))
            {
                return ValueKind.Xml;
            }

            if (type == typeof(string))
            {
                return ValueKind.Text;
            }

            if (type == typeof(decimal))
            {
                return ValueKind.Decimal;
            }

            if (type == typeof(byte[]))
            {
                // CLR types (geography, geometry, hierarchyid) are read as their serialized bytes.
                return ValueKind.Binary;
            }

            return lower.Contains("geography") || lower.Contains("geometry") || lower.Contains("hierarchyid") ? ValueKind.Binary : ValueKind.Plain;
        }

        private static object ReadValue(SqlDataReader reader, int ordinal, ValueKind kind, out bool cut)
        {
            cut = false;
            if (reader.IsDBNull(ordinal))
            {
                return DBNull.Value;
            }

            switch (kind)
            {
                case ValueKind.Text:
                case ValueKind.Xml:
                {
                    if (kind == ValueKind.Xml)
                    {
                        string xml = reader.GetSqlXml(ordinal).Value;
                        cut = xml.Length > SqlQueryLimits.MaxValueLength;
                        return cut ? xml.Substring(0, SqlQueryLimits.MaxValueLength) : xml;
                    }

                    var buffer = new char[SqlQueryLimits.MaxValueLength + 1];
                    long read = 0;
                    while (read < buffer.Length)
                    {
                        long got = reader.GetChars(ordinal, read, buffer, (int)read, buffer.Length - (int)read);
                        if (got <= 0)
                        {
                            break;
                        }

                        read += got;
                    }

                    cut = read > SqlQueryLimits.MaxValueLength;
                    return new string(buffer, 0, (int)Math.Min(read, SqlQueryLimits.MaxValueLength));
                }

                case ValueKind.Unreadable:
                    try
                    {
                        // A CLR type (geography, geometry, hierarchyid) without its assembly: its serialized bytes.
                        return ReadValue(reader, ordinal, ValueKind.Binary, out cut);
                    }
                    catch (Exception ex) when (ex is InvalidCastException || ex is InvalidOperationException || ex is System.IO.FileNotFoundException)
                    {
                        return "(value of type " + reader.GetDataTypeName(ordinal) + " cannot be shown)";
                    }

                case ValueKind.Binary:
                {
                    var buffer = new byte[SqlQueryLimits.MaxValueLength + 1];
                    long read = 0;
                    while (read < buffer.Length)
                    {
                        long got = reader.GetBytes(ordinal, read, buffer, (int)read, buffer.Length - (int)read);
                        if (got <= 0)
                        {
                            break;
                        }

                        read += got;
                    }

                    cut = read > SqlQueryLimits.MaxValueLength;
                    var bytes = new byte[Math.Min(read, SqlQueryLimits.MaxValueLength)];
                    Array.Copy(buffer, bytes, bytes.Length);
                    return bytes;
                }

                case ValueKind.Decimal:
                {
                    // Read as SqlDecimal: decimal(38) values can be beyond System.Decimal; those are shown as text.
                    System.Data.SqlTypes.SqlDecimal value = reader.GetSqlDecimal(ordinal);
                    try
                    {
                        return value.Value;
                    }
                    catch (OverflowException)
                    {
                        return value.ToString();
                    }
                }

                default:
                    return reader.GetValue(ordinal);
            }
        }

        private static string ShortTypeName(string typeName)
        {
            if (string.IsNullOrEmpty(typeName))
            {
                return string.Empty;
            }

            int dot = typeName.LastIndexOf('.');
            return dot >= 0 ? typeName.Substring(dot + 1) : typeName;
        }

        public async Task<int> GetTransactionCountAsync()
        {
            if (!IsOpen)
            {
                return -1;
            }

            try
            {
                using (SqlCommand command = CreateControlCommand("SELECT @@TRANCOUNT;"))
                {
                    return Convert.ToInt32(await command.ExecuteScalarAsync().ConfigureAwait(false), CultureInfo.InvariantCulture);
                }
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _broken = _connection.State != ConnectionState.Open;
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
            using (SqlCommand command = CreateControlCommand("WHILE @@TRANCOUNT > 0 COMMIT TRANSACTION;"))
            {
                await command.ExecuteNonQueryAsync().ConfigureAwait(false);
            }
        }

        public async Task<bool> RollbackAsync()
        {
            if (!IsOpen)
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
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _broken = _connection.State != ConnectionState.Open;
                return false;
            }
        }

        public async Task ChangeDatabaseAsync(string database, CancellationToken cancellationToken)
        {
            Guard.NotNullOrWhiteSpace(database, nameof(database));
            using (SqlCommand command = CreateControlCommand("USE " + QuoteName(database) + ";"))
            {
                // With FireInfoMessageEventOnUserErrors an error would only be a message: check the result instead.
                _messages = new List<QueryMessage>();
                try
                {
                    await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                    QueryMessage error = _messages.Find(m => m.Kind == QueryMessageKind.Error);
                    if (error != null || !string.Equals(_connection.Database, database, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException(error != null ? error.Text : "The session could not switch to database " + database + ".");
                    }
                }
                finally
                {
                    _messages = null;
                }
            }
        }

        public void Dispose()
        {
            _connection.InfoMessage -= Connection_InfoMessage;
            _connection.Dispose();
        }

        internal static string QuoteName(string name)
        {
            return "[" + name.Replace("]", "]]") + "]";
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
            foreach (SqlError error in e.Errors)
            {
                AddMessage(ToMessage(error));
            }
        }

        private void AddMessage(QueryMessage message)
        {
            List<QueryMessage> messages = _messages;
            if (messages == null)
            {
                return;
            }

            lock (messages)
            {
                if (messages.Count < SqlQueryLimits.MaxMessages)
                {
                    messages.Add(message);
                }
                else if (messages.Count == SqlQueryLimits.MaxMessages)
                {
                    messages.Add(new QueryMessage { Kind = QueryMessageKind.Tool, Text = "Further messages of this batch are not shown." });
                }
            }
        }

        private static QueryMessage ToMessage(SqlError error)
        {
            return new QueryMessage
            {
                Kind = error.Class > 10 ? QueryMessageKind.Error : QueryMessageKind.Information,
                Number = error.Number,
                Severity = error.Class,
                State = error.State,
                ServerLine = error.LineNumber,
                Procedure = string.IsNullOrEmpty(error.Procedure) ? null : error.Procedure,
                Text = error.Message
            };
        }
    }
}
