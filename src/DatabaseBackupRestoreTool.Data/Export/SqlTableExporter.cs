using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlTypes;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Data.Export
{
    /// <summary>The first rows of a table, for the preview.</summary>
    public sealed class ExportPreview
    {
        public IReadOnlyList<string> Columns { get; set; } = new string[0];

        public IList<object[]> Rows { get; set; } = new List<object[]>();

        /// <summary>True when the table has more rows than were read.</summary>
        public bool HasMoreRows { get; set; }
    }

    /// <summary>How an export read ended.</summary>
    public sealed class ExportReadOutcome
    {
        public long Rows { get; set; }

        public bool Cancelled { get; set; }
    }

    /// <summary>Reads table rows for the Data Export module (read-only: SELECT statements only).</summary>
    public interface ISqlTableExporter
    {
        Task<ExportPreview> PreviewAsync(string connectionString, ExportQuery query, int rows, CancellationToken cancellationToken);

        /// <summary>The number of rows the filter selects (SELECT COUNT_BIG(*)).</summary>
        Task<long> CountAsync(string connectionString, ExportQuery query, CancellationToken cancellationToken);

        /// <summary>
        /// Streams the rows to <paramref name="onRow"/> (one array per row, reused: copy it to keep it). Never holds more than
        /// one row in memory. Throws SqlException for SQL errors; cancellation ends the read and is reported in the outcome.
        /// </summary>
        Task<ExportReadOutcome> ReadAsync(string connectionString, ExportQuery query, Action<object[]> onRow, CancellationToken cancellationToken);
    }

    /// <summary>
    /// Runs the SELECT built by <see cref="ExportQueryBuilder"/> with a data reader in sequential access mode. Decimal
    /// values are read as <see cref="SqlDecimal"/> when they do not fit .NET's decimal (more than 28-29 digits), so every
    /// digit is kept. The connection is a normal (pooled) connection from the connection manager's connection string.
    /// </summary>
    public sealed class SqlTableExporter : ISqlTableExporter
    {
        public async Task<ExportPreview> PreviewAsync(string connectionString, ExportQuery query, int rows, CancellationToken cancellationToken)
        {
            Guard.NotNull(query, nameof(query));
            var preview = new ExportPreview { Columns = query.Columns.Select(c => c.Name).ToArray() };
            await ReadCoreAsync(connectionString, query, rows + 1, values =>
            {
                if (preview.Rows.Count < rows)
                {
                    preview.Rows.Add((object[])values.Clone());
                }
                else
                {
                    preview.HasMoreRows = true;
                }
            }, cancellationToken, false).ConfigureAwait(false);
            return preview;
        }

        public async Task<long> CountAsync(string connectionString, ExportQuery query, CancellationToken cancellationToken)
        {
            Guard.NotNull(query, nameof(query));
            var parameters = new List<SqlParameter>();
            string sql = ExportQueryBuilder.BuildCount(query, parameters);
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                using (var command = new SqlCommand(sql, connection) { CommandTimeout = Math.Max(0, query.CommandTimeoutSeconds) })
                {
                    command.Parameters.AddRange(parameters.ToArray());
                    object result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                    return Convert.ToInt64(result, System.Globalization.CultureInfo.InvariantCulture);
                }
            }
        }

        public Task<ExportReadOutcome> ReadAsync(string connectionString, ExportQuery query, Action<object[]> onRow, CancellationToken cancellationToken)
        {
            Guard.NotNull(query, nameof(query));
            Guard.NotNull(onRow, nameof(onRow));
            return ReadCoreAsync(connectionString, query, null, onRow, cancellationToken, true);
        }

        private static async Task<ExportReadOutcome> ReadCoreAsync(string connectionString, ExportQuery query, int? top, Action<object[]> onRow, CancellationToken cancellationToken, bool reportCancel)
        {
            var parameters = new List<SqlParameter>();
            string sql = ExportQueryBuilder.Build(query, top, parameters);
            var outcome = new ExportReadOutcome();
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                using (var command = new SqlCommand(sql, connection) { CommandTimeout = Math.Max(0, query.CommandTimeoutSeconds) })
                {
                    command.Parameters.AddRange(parameters.ToArray());
                    using (SqlDataReader reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess, cancellationToken).ConfigureAwait(false))
                    {
                        int count = reader.FieldCount;
                        bool[] decimals = new bool[count];
                        for (int i = 0; i < count; i++)
                        {
                            string typeName = reader.GetDataTypeName(i);
                            decimals[i] = string.Equals(typeName, "decimal", StringComparison.OrdinalIgnoreCase) || string.Equals(typeName, "numeric", StringComparison.OrdinalIgnoreCase);
                        }

                        var values = new object[count];
                        try
                        {
                            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                            {
                                for (int i = 0; i < count; i++)
                                {
                                    values[i] = decimals[i] ? ReadDecimal(reader, i) : reader.GetValue(i);
                                }

                                onRow(values);
                                outcome.Rows++;
                                if (cancellationToken.IsCancellationRequested)
                                {
                                    break;
                                }
                            }
                        }
                        catch (OperationCanceledException) when (reportCancel)
                        {
                            outcome.Cancelled = true;
                            command.Cancel();
                            return outcome;
                        }

                        if (cancellationToken.IsCancellationRequested)
                        {
                            if (!reportCancel)
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                            }

                            outcome.Cancelled = true;
                            command.Cancel();
                        }
                    }
                }
            }

            return outcome;
        }

        private static object ReadDecimal(SqlDataReader reader, int ordinal)
        {
            if (reader.IsDBNull(ordinal))
            {
                return DBNull.Value;
            }

            SqlDecimal value = reader.GetSqlDecimal(ordinal);
            if (value.Scale <= 28)
            {
                try
                {
                    return value.Value;
                }
                catch (OverflowException)
                {
                    // More digits than System.Decimal holds: kept as SqlDecimal (written from its exact text).
                }
            }

            return value;
        }
    }
}
