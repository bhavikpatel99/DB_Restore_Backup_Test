using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.Export;
using DatabaseBackupRestoreTool.Data.Schema;
using DatabaseBackupRestoreTool.Data.SqlServer;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Data.Explorer
{
    public enum TableRowChangeKind
    {
        Insert,
        Update,
        Delete
    }

    /// <summary>A column with a typed value (already validated for the column's type).</summary>
    public sealed class TableCellValue
    {
        public TableCellValue(TableColumnInfo column, object value)
        {
            Column = column;
            Value = value;
        }

        public TableColumnInfo Column { get; }

        /// <summary>The value; null means SQL NULL.</summary>
        public object Value { get; }
    }

    /// <summary>One pending row change of the Database Explorer's edit mode.</summary>
    public sealed class TableRowChange
    {
        public TableRowChangeKind Kind { get; set; }

        /// <summary>A number the user recognises (row of the grid), for messages.</summary>
        public int RowNumber { get; set; }

        /// <summary>
        /// Update and Delete: the columns that must still hold these original values (key columns, plus the rowversion
        /// or the original values of the changed columns). The statement must match exactly one row.
        /// </summary>
        public IList<TableCellValue> Match { get; set; } = new List<TableCellValue>();

        /// <summary>Insert: the values supplied (other columns take their defaults). Update: the new values.</summary>
        public IList<TableCellValue> Values { get; set; } = new List<TableCellValue>();
    }

    public sealed class TableEditPlan
    {
        public TableSchemaInfo Table { get; set; }

        public IReadOnlyList<TableRowChange> Changes { get; set; } = new TableRowChange[0];

        public int CommandTimeoutSeconds { get; set; } = 60;
    }

    public sealed class TableEditOutcome
    {
        public bool Succeeded { get; set; }

        public bool Cancelled { get; set; }

        /// <summary>A statement matched no row (changed or deleted by someone else) or more than one row.</summary>
        public bool Conflict { get; set; }

        /// <summary>Rows the statement matched when <see cref="Conflict"/> is true.</summary>
        public int ConflictRows { get; set; }

        /// <summary>Counts of the committed changes (0 when nothing was committed).</summary>
        public int Inserted { get; set; }

        public int Updated { get; set; }

        public int Deleted { get; set; }

        /// <summary>The change that failed or conflicted; null on success.</summary>
        public TableRowChange FailedChange { get; set; }

        public int? SqlErrorNumber { get; set; }

        /// <summary>The SQL Server message, unredacted: the caller redacts values before showing or logging it.</summary>
        public string ErrorMessage { get; set; }

        public TimeSpan Elapsed { get; set; }

        public int Total => Inserted + Updated + Deleted;
    }

    public interface ISqlTableEditor
    {
        /// <summary>Applies all changes in one transaction; any error or conflict rolls every change back. Never throws for SQL errors.</summary>
        Task<TableEditOutcome> ApplyAsync(string connectionString, TableEditPlan plan, CancellationToken cancellationToken);
    }

    /// <summary>
    /// Applies the explorer's row edits with parameterized INSERT, UPDATE and DELETE statements inside one transaction
    /// (XACT_ABORT ON). Each statement records the rows it touched with OUTPUT 1 INTO a table variable, which counts
    /// correctly even when the table has triggers, and must touch exactly one row; otherwise everything is rolled back.
    /// Names come from the catalog and are quoted; every value is a typed parameter.
    /// </summary>
    public sealed class SqlTableEditor : ISqlTableEditor
    {
        public async Task<TableEditOutcome> ApplyAsync(string connectionString, TableEditPlan plan, CancellationToken cancellationToken)
        {
            Guard.NotNull(plan, nameof(plan));
            Guard.NotNull(plan.Table, nameof(plan.Table));
            var outcome = new TableEditOutcome();
            var stopwatch = Stopwatch.StartNew();
            int inserted = 0, updated = 0, deleted = 0;
            SqlConnection connection = null;
            SqlTransaction transaction = null;
            TableRowChange current = null;
            try
            {
                connection = new SqlConnection(new SqlConnectionStringBuilder(SqlScriptExecutor.PrepareConnectionString(connectionString)) { Pooling = false }.ConnectionString);
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                using (SqlCommand setup = connection.CreateCommand())
                {
                    setup.CommandText = "SET XACT_ABORT ON; SET NOCOUNT ON;";
                    await setup.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                }

                transaction = connection.BeginTransaction(IsolationLevel.ReadCommitted);
                foreach (TableRowChange change in plan.Changes)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    current = change;
                    var parameters = new List<SqlParameter>();
                    string sql = BuildStatement(plan.Table, change, parameters);
                    using (SqlCommand command = connection.CreateCommand())
                    {
                        command.Transaction = transaction;
                        command.CommandText = sql;
                        command.CommandTimeout = Math.Max(0, plan.CommandTimeoutSeconds);
                        command.Parameters.AddRange(parameters.ToArray());
                        object result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                        int rows = result == null || result is DBNull ? 0 : Convert.ToInt32(result, CultureInfo.InvariantCulture);
                        if (rows != 1)
                        {
                            Rollback(transaction);
                            transaction = null;
                            outcome.Conflict = true;
                            outcome.ConflictRows = rows;
                            outcome.FailedChange = change;
                            outcome.Elapsed = stopwatch.Elapsed;
                            return outcome;
                        }
                    }

                    switch (change.Kind)
                    {
                        case TableRowChangeKind.Insert:
                            inserted++;
                            break;
                        case TableRowChangeKind.Update:
                            updated++;
                            break;
                        default:
                            deleted++;
                            break;
                    }
                }

                cancellationToken.ThrowIfCancellationRequested();
                transaction.Commit();
                transaction = null;
                outcome.Succeeded = true;
                outcome.Inserted = inserted;
                outcome.Updated = updated;
                outcome.Deleted = deleted;
            }
            catch (OperationCanceledException)
            {
                Rollback(transaction);
                outcome.Cancelled = true;
                outcome.FailedChange = current;
            }
            catch (SqlException ex)
            {
                Rollback(transaction);
                if (cancellationToken.IsCancellationRequested)
                {
                    outcome.Cancelled = true;
                }
                else
                {
                    outcome.SqlErrorNumber = ex.Number;
                    outcome.ErrorMessage = ex.Message;
                }

                outcome.FailedChange = current;
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                Rollback(transaction);
                outcome.ErrorMessage = ex.Message;
                outcome.FailedChange = current;
            }
            finally
            {
                transaction?.Dispose();
                connection?.Dispose();
            }

            outcome.Elapsed = stopwatch.Elapsed;
            return outcome;
        }

        /// <summary>The statement for one change, ending with SELECT COUNT(*) of the rows it touched.</summary>
        internal static string BuildStatement(TableSchemaInfo table, TableRowChange change, IList<SqlParameter> parameters)
        {
            string target = TableScriptGenerator.QuoteName(table.Schema, table.Name);
            var sql = new StringBuilder("DECLARE @__rows TABLE (x int NOT NULL);\n");
            switch (change.Kind)
            {
                case TableRowChangeKind.Insert:
                    if (change.Values.Count == 0)
                    {
                        sql.Append("INSERT INTO ").Append(target).Append(" OUTPUT 1 INTO @__rows (x) DEFAULT VALUES;");
                    }
                    else
                    {
                        sql.Append("INSERT INTO ").Append(target).Append(" (")
                           .Append(string.Join(", ", change.Values.Select(v => TableScriptGenerator.QuoteName(v.Column.Name))))
                           .Append(") OUTPUT 1 INTO @__rows (x) VALUES (")
                           .Append(string.Join(", ", change.Values.Select(v => ExportQueryBuilder.ValueParameter(v.Column, v.Value, parameters))))
                           .Append(");");
                    }

                    break;
                case TableRowChangeKind.Update:
                    if (change.Values.Count == 0)
                    {
                        throw new ArgumentException("Row " + change.RowNumber.ToString(CultureInfo.InvariantCulture) + " has no changed values.");
                    }

                    RequireMatch(change);
                    sql.Append("UPDATE ").Append(target).Append(" SET ")
                       .Append(string.Join(", ", change.Values.Select(v => TableScriptGenerator.QuoteName(v.Column.Name) + " = " + ExportQueryBuilder.ValueParameter(v.Column, v.Value, parameters))))
                       .Append(" OUTPUT 1 INTO @__rows (x) WHERE ").Append(Where(change, parameters)).Append(';');
                    break;
                default:
                    RequireMatch(change);
                    sql.Append("DELETE FROM ").Append(target).Append(" OUTPUT 1 INTO @__rows (x) WHERE ").Append(Where(change, parameters)).Append(';');
                    break;
            }

            sql.Append("\nSELECT COUNT(*) FROM @__rows;");
            return sql.ToString();
        }

        private static void RequireMatch(TableRowChange change)
        {
            if (change.Match.Count == 0)
            {
                // Never an UPDATE or DELETE without a WHERE clause.
                throw new ArgumentException("Row " + change.RowNumber.ToString(CultureInfo.InvariantCulture) + " cannot be identified: no key columns.");
            }
        }

        private static string Where(TableRowChange change, IList<SqlParameter> parameters)
        {
            return string.Join(" AND ", change.Match.Select(m => m.Value == null
                ? TableScriptGenerator.QuoteName(m.Column.Name) + " IS NULL"
                : TableScriptGenerator.QuoteName(m.Column.Name) + " = " + ExportQueryBuilder.ValueParameter(m.Column, m.Value, parameters)));
        }

        private static void Rollback(SqlTransaction transaction)
        {
            if (transaction == null)
            {
                return;
            }

            try
            {
                transaction.Rollback();
            }
            catch (InvalidOperationException)
            {
                // Already rolled back by XACT_ABORT or a broken connection.
            }
            catch (SqlException)
            {
                // The connection is gone; SQL Server rolls the transaction back.
            }
        }
    }
}
