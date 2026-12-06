using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Data.Import
{
    /// <summary>What the importer does with the staged rows. Built by the business layer from the user's choices.</summary>
    public sealed class SqlImportPlan
    {
        public TableSchemaInfo Table { get; set; }

        /// <summary>Destination columns that receive values, in staging order.</summary>
        public IReadOnlyList<TableColumnInfo> Columns { get; set; } = new TableColumnInfo[0];

        /// <summary>Columns that identify a record (Update, Upsert; Insert Only duplicate check). Subset of <see cref="Columns"/>.</summary>
        public IReadOnlyList<string> KeyColumns { get; set; } = new string[0];

        /// <summary>
        /// Columns whose empty values mean "column default" (insert) or "keep the current value" (update). The position in
        /// this list is the bit in <see cref="StagedRow.DefaultMask"/>. At most 63.
        /// </summary>
        public IReadOnlyList<string> DefaultableColumns { get; set; } = new string[0];

        public ImportMode Mode { get; set; }

        public ImportTransactionMode TransactionMode { get; set; }

        public ImportExistingRowHandling ExistingRows { get; set; }

        /// <summary>The identity column is in <see cref="Columns"/> and its values are inserted (IDENTITY_INSERT).</summary>
        public bool KeepIdentity { get; set; }

        public int BatchSize { get; set; } = 5000;

        public int CommandTimeoutSeconds { get; set; } = 300;
    }

    /// <summary>One converted record: values aligned with <see cref="SqlImportPlan.Columns"/> (null = NULL).</summary>
    public sealed class StagedRow
    {
        public long RowNumber { get; set; }

        public object[] Values { get; set; }

        /// <summary>Bit n set: the value of <see cref="SqlImportPlan.DefaultableColumns"/>[n] was empty.</summary>
        public long DefaultMask { get; set; }
    }

    public sealed class SqlImportProgress
    {
        public string Message { get; set; }

        public int Batch { get; set; }

        public long RowsSent { get; set; }

        public long Inserted { get; set; }

        public long Updated { get; set; }

        public long Deleted { get; set; }

        public long Skipped { get; set; }
    }

    public sealed class SqlImportOutcome
    {
        public bool Succeeded { get; set; }

        public bool Cancelled { get; set; }

        /// <summary>The open transaction was rolled back (everything in all-or-nothing mode, the failed batch per batch).</summary>
        public bool RolledBack { get; set; }

        public long RowsSent { get; set; }

        public long Inserted { get; set; }

        public long Updated { get; set; }

        public long Deleted { get; set; }

        /// <summary>Insert Only: rows whose key already existed (skipped).</summary>
        public long SkippedExisting { get; set; }

        /// <summary>Update Existing: rows whose key was not found (skipped).</summary>
        public long NotFound { get; set; }

        public int Batches { get; set; }

        public int BatchesCommitted { get; set; }

        /// <summary>Rows of the committed batches (per-batch mode).</summary>
        public long RowsCommitted { get; set; }

        public int? ErrorNumber { get; set; }

        public string ErrorMessage { get; set; }

        /// <summary>The rows of the batch that failed.</summary>
        public long? FailedFirstRow { get; set; }

        public long? FailedLastRow { get; set; }

        /// <summary>Insert Only with "fail on existing keys": the first row whose key exists.</summary>
        public long? ConflictRowNumber { get; set; }

        public IList<string> Log { get; } = new List<string>();
    }

    /// <summary>Rows whose key exists in the table (validation, nothing is changed).</summary>
    public sealed class KeyCheckResult
    {
        public long RowsChecked { get; set; }

        public long Matched { get; set; }

        /// <summary>Row numbers of matched rows (at most <see cref="SqlTableImporter.MaxListedRows"/>).</summary>
        public IReadOnlyList<long> MatchedRows { get; set; } = new long[0];

        /// <summary>Row numbers of rows without a match (at most <see cref="SqlTableImporter.MaxListedRows"/>).</summary>
        public IReadOnlyList<long> UnmatchedRows { get; set; } = new long[0];

        /// <summary>Keys that match more than one row in the table.</summary>
        public long AmbiguousRows { get; set; }
    }

    /// <summary>Tables, their structure, and the import itself, on a target database.</summary>
    public interface ISqlTableImporter
    {
        Task<IReadOnlyList<ImportTableItem>> ListTablesAsync(string connectionString, CancellationToken cancellationToken);

        /// <summary>The table's columns and keys; null when the table does not exist.</summary>
        Task<TableSchemaInfo> GetTableAsync(string connectionString, string schema, string table, CancellationToken cancellationToken);

        /// <summary>Stages the key values in a temporary table and compares them with the table. Changes nothing.</summary>
        Task<KeyCheckResult> CheckKeysAsync(string connectionString, SqlImportPlan plan, IEnumerable<StagedRow> rows, CancellationToken cancellationToken);

        /// <summary>Imports the rows. Never throws for SQL errors or cancellation: see the outcome.</summary>
        Task<SqlImportOutcome> ImportAsync(string connectionString, SqlImportPlan plan, IEnumerable<StagedRow> rows, IProgress<SqlImportProgress> progress, CancellationToken cancellationToken);
    }

    /// <summary>
    /// The import engine. Rows are sent with <see cref="SqlBulkCopy"/> in batches to a session temporary table whose
    /// columns have the destination types; set-based statements then apply each batch to the table (insert, update,
    /// insert-or-update, or delete-all-then-insert) inside a transaction. Values are never part of SQL text; table and
    /// column names come from the SQL Server catalog and are quoted like QUOTENAME. An exclusive application lock
    /// prevents two imports into the same table at the same time.
    /// </summary>
    public sealed class SqlTableImporter : ISqlTableImporter
    {
        public const int MaxListedRows = 1000;
        internal const string StageTable = "#DbToolImport";
        internal const string RowColumn = "__DbToolRow";
        internal const string MaskColumn = "__DbToolMask";

        private static readonly Regex CollationName = new Regex("^[A-Za-z0-9_]+$", RegexOptions.CultureInvariant);

        private static readonly HashSet<string> PlainTypes = new HashSet<string>(StringComparer.Ordinal)
        {
            "bigint", "int", "smallint", "tinyint", "bit", "money", "smallmoney", "float", "real", "date", "datetime", "smalldatetime", "uniqueidentifier", "sql_variant"
        };

        private const string ListTablesSql = @"
SELECT s.name AS SchemaName, t.name AS TableName,
       (SELECT SUM(p.rows) FROM sys.partitions AS p WHERE p.object_id = t.object_id AND p.index_id IN (0, 1)) AS TableRows
FROM sys.tables AS t
INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
WHERE t.is_ms_shipped = 0
  AND ISNULL(OBJECTPROPERTY(t.object_id, 'TableTemporalType'), 0) <> 1
ORDER BY s.name, t.name;";

        private const string TableSql = @"
DECLARE @id int = OBJECT_ID(QUOTENAME(@Schema) + N'.' + QUOTENAME(@Table), N'U');
SELECT t.object_id, s.name AS SchemaName, t.name AS TableName,
       (SELECT SUM(p.rows) FROM sys.partitions AS p WHERE p.object_id = t.object_id AND p.index_id IN (0, 1)) AS TableRows,
       (SELECT COUNT(*) FROM sys.triggers AS tr WHERE tr.parent_id = t.object_id AND tr.is_disabled = 0) AS TriggerCount,
       (SELECT COUNT(*) FROM sys.foreign_keys AS fk WHERE fk.referenced_object_id = t.object_id AND fk.parent_object_id <> t.object_id) AS ReferencedBy,
       ISNULL(OBJECTPROPERTY(t.object_id, 'TableTemporalType'), 0) AS TemporalType,
       ISNULL(OBJECTPROPERTY(t.object_id, 'TableIsMemoryOptimized'), 0) AS MemoryOptimized
FROM sys.tables AS t
INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
WHERE t.object_id = @id;

SELECT c.column_id, c.name,
       CASE WHEN ut.is_user_defined = 0 OR ut.is_assembly_type = 1 THEN ut.name ELSE TYPE_NAME(c.system_type_id) END AS TypeName,
       CASE WHEN ut.is_user_defined = 1 AND ut.is_assembly_type = 0 THEN ut.name END AS UserTypeName,
       c.max_length, c.precision, c.scale, c.is_nullable, c.is_identity, c.is_computed, c.collation_name,
       ISNULL(COLUMNPROPERTY(c.object_id, c.name, 'GeneratedAlwaysType'), 0) AS GeneratedAlways,
       dc.definition AS DefaultDefinition,
       CASE WHEN EXISTS (SELECT 1 FROM sys.indexes AS i
                         INNER JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
                         WHERE i.object_id = c.object_id AND i.is_primary_key = 1 AND ic.column_id = c.column_id) THEN 1 ELSE 0 END AS IsPrimaryKey
FROM sys.columns AS c
INNER JOIN sys.types AS ut ON ut.user_type_id = c.user_type_id
LEFT JOIN sys.default_constraints AS dc ON dc.object_id = c.default_object_id
WHERE c.object_id = @id
ORDER BY c.column_id;

SELECT i.index_id, c.name
FROM sys.indexes AS i
INNER JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
WHERE i.object_id = @id AND i.is_unique = 1 AND i.is_primary_key = 0 AND i.has_filter = 0 AND ic.is_included_column = 0
ORDER BY i.index_id, ic.key_ordinal;";

        public async Task<IReadOnlyList<ImportTableItem>> ListTablesAsync(string connectionString, CancellationToken cancellationToken)
        {
            var tables = new List<ImportTableItem>();
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                using (var command = new SqlCommand(ListTablesSql, connection) { CommandTimeout = 60 })
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        tables.Add(new ImportTableItem
                        {
                            Schema = reader.GetString(0),
                            Name = reader.GetString(1),
                            RowCount = reader.IsDBNull(2) ? (long?)null : Convert.ToInt64(reader.GetValue(2), CultureInfo.InvariantCulture)
                        });
                    }
                }
            }

            return tables;
        }

        public async Task<TableSchemaInfo> GetTableAsync(string connectionString, string schema, string table, CancellationToken cancellationToken)
        {
            Guard.NotNullOrWhiteSpace(schema, nameof(schema));
            Guard.NotNullOrWhiteSpace(table, nameof(table));
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                using (var command = new SqlCommand(TableSql, connection) { CommandTimeout = 60 })
                {
                    command.Parameters.Add("@Schema", SqlDbType.NVarChar, 128).Value = schema;
                    command.Parameters.Add("@Table", SqlDbType.NVarChar, 128).Value = table;
                    using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                    {
                        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            return null;
                        }

                        var info = new TableSchemaInfo
                        {
                            DatabaseName = connection.Database,
                            ObjectId = reader.GetInt32(0),
                            Schema = reader.GetString(1),
                            Name = reader.GetString(2),
                            RowCount = reader.IsDBNull(3) ? (long?)null : Convert.ToInt64(reader.GetValue(3), CultureInfo.InvariantCulture),
                            TriggerCount = Convert.ToInt32(reader.GetValue(4), CultureInfo.InvariantCulture),
                            ReferencedByCount = Convert.ToInt32(reader.GetValue(5), CultureInfo.InvariantCulture),
                            IsSystemVersioned = Convert.ToInt32(reader.GetValue(6), CultureInfo.InvariantCulture) == 2,
                            IsMemoryOptimized = Convert.ToInt32(reader.GetValue(7), CultureInfo.InvariantCulture) == 1
                        };

                        await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                        var columns = new List<TableColumnInfo>();
                        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            string type = reader.GetString(2).ToLowerInvariant();
                            int maxLength = Convert.ToInt32(reader.GetValue(4), CultureInfo.InvariantCulture);
                            if (type == "sysname")
                            {
                                type = "nvarchar";
                            }

                            if (maxLength > 0 && (type == "nchar" || type == "nvarchar"))
                            {
                                maxLength /= 2;
                            }

                            columns.Add(new TableColumnInfo
                            {
                                Ordinal = reader.GetInt32(0),
                                Name = reader.GetString(1),
                                TypeName = type,
                                UserTypeName = reader.IsDBNull(3) ? null : reader.GetString(3),
                                MaxLength = maxLength,
                                Precision = Convert.ToInt32(reader.GetValue(5), CultureInfo.InvariantCulture),
                                Scale = Convert.ToInt32(reader.GetValue(6), CultureInfo.InvariantCulture),
                                IsNullable = reader.GetBoolean(7),
                                IsIdentity = reader.GetBoolean(8),
                                IsComputed = reader.GetBoolean(9),
                                CollationName = reader.IsDBNull(10) ? null : reader.GetString(10),
                                IsGeneratedAlways = Convert.ToInt32(reader.GetValue(11), CultureInfo.InvariantCulture) > 0,
                                DefaultDefinition = reader.IsDBNull(12) ? null : reader.GetString(12),
                                HasDefault = !reader.IsDBNull(12),
                                IsPrimaryKey = Convert.ToInt32(reader.GetValue(13), CultureInfo.InvariantCulture) == 1
                            });
                        }

                        info.Columns = columns;
                        await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                        var keys = new Dictionary<int, List<string>>();
                        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            int index = reader.GetInt32(0);
                            List<string> key;
                            if (!keys.TryGetValue(index, out key))
                            {
                                key = new List<string>();
                                keys[index] = key;
                            }

                            key.Add(reader.GetString(1));
                        }

                        info.UniqueKeys = keys.Values.Select(k => (IReadOnlyList<string>)k).ToArray();
                        return info;
                    }
                }
            }
        }

        public async Task<KeyCheckResult> CheckKeysAsync(string connectionString, SqlImportPlan plan, IEnumerable<StagedRow> rows, CancellationToken cancellationToken)
        {
            Guard.NotNull(plan, nameof(plan));
            if (plan.KeyColumns.Count == 0)
            {
                throw new ArgumentException("Key columns are required.", nameof(plan));
            }

            TableColumnInfo[] keyColumns = plan.KeyColumns.Select(k => plan.Columns.First(c => Same(c.Name, k))).ToArray();
            int[] keyIndexes = keyColumns.Select(k => IndexOf(plan.Columns, k.Name)).ToArray();
            var result = new KeyCheckResult();
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                await ExecuteAsync(connection, null, CreateStageSql(keyColumns), plan.CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false);
                DataTable table = CreateStageDataTable(keyColumns);
                foreach (IReadOnlyList<StagedRow> batch in Batches(rows, Math.Max(1000, plan.BatchSize)))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    table.Clear();
                    foreach (StagedRow row in batch)
                    {
                        object[] values = new object[keyColumns.Length + 2];
                        values[0] = row.RowNumber;
                        values[1] = 0L;
                        for (int i = 0; i < keyIndexes.Length; i++)
                        {
                            values[i + 2] = row.Values[keyIndexes[i]] ?? DBNull.Value;
                        }

                        table.Rows.Add(values);
                    }

                    await BulkCopyAsync(connection, null, table, plan.CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false);
                    result.RowsChecked += batch.Count;
                }

                string target = QuoteTable(plan.Table);
                string match = KeyMatch(plan.KeyColumns);
                string sql = "SELECT COUNT(*) FROM " + StageTable + " AS s WHERE EXISTS (SELECT 1 FROM " + target + " AS t WHERE " + match + ");\n"
                             + "SELECT TOP (" + MaxListedRows + ") s." + Quote(RowColumn) + " FROM " + StageTable + " AS s WHERE EXISTS (SELECT 1 FROM " + target + " AS t WHERE " + match + ") ORDER BY s." + Quote(RowColumn) + ";\n"
                             + "SELECT TOP (" + MaxListedRows + ") s." + Quote(RowColumn) + " FROM " + StageTable + " AS s WHERE NOT EXISTS (SELECT 1 FROM " + target + " AS t WHERE " + match + ") ORDER BY s." + Quote(RowColumn) + ";\n"
                             + "SELECT COUNT(*) FROM " + StageTable + " AS s WHERE (SELECT COUNT(*) FROM " + target + " AS t WHERE " + match + ") > 1;";
                using (var command = new SqlCommand(sql, connection) { CommandTimeout = plan.CommandTimeoutSeconds })
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    await reader.ReadAsync(cancellationToken).ConfigureAwait(false);
                    result.Matched = Convert.ToInt64(reader.GetValue(0), CultureInfo.InvariantCulture);
                    result.MatchedRows = await ReadRowNumbersAsync(reader, cancellationToken).ConfigureAwait(false);
                    result.UnmatchedRows = await ReadRowNumbersAsync(reader, cancellationToken).ConfigureAwait(false);
                    await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                    await reader.ReadAsync(cancellationToken).ConfigureAwait(false);
                    result.AmbiguousRows = Convert.ToInt64(reader.GetValue(0), CultureInfo.InvariantCulture);
                }
            }

            return result;
        }

        public async Task<SqlImportOutcome> ImportAsync(string connectionString, SqlImportPlan plan, IEnumerable<StagedRow> rows, IProgress<SqlImportProgress> progress, CancellationToken cancellationToken)
        {
            Guard.NotNull(plan, nameof(plan));
            Guard.NotNull(rows, nameof(rows));
            var outcome = new SqlImportOutcome();
            string target = QuoteTable(plan.Table);
            bool identityInsert = false;
            SqlTransaction transaction = null;
            IReadOnlyList<StagedRow> currentBatch = null;
            SqlConnection connection = null;
            bool locked = false;
            try
            {
                // A session of its own, not from the pool: closing it must end the application lock, the staging table
                // and IDENTITY_INSERT at once. A pooled session keeps them until it is reused.
                connection = new SqlConnection(new SqlConnectionStringBuilder(connectionString) { Pooling = false }.ConnectionString);
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                await VerifyTableAsync(connection, plan, cancellationToken).ConfigureAwait(false);
                await AcquireLockAsync(connection, plan, cancellationToken).ConfigureAwait(false);
                locked = true;
                await ExecuteAsync(connection, null, CreateStageSql(plan.Columns), plan.CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false);
                Log(outcome, progress, "Staging table created; " + plan.Columns.Count + " column(s), batches of " + plan.BatchSize.ToString("N0", CultureInfo.InvariantCulture) + " rows.");

                bool allOrNothing = plan.TransactionMode == ImportTransactionMode.AllOrNothing || plan.Mode == ImportMode.ReplaceData;
                if (allOrNothing)
                {
                    transaction = connection.BeginTransaction(IsolationLevel.ReadCommitted);
                    Log(outcome, progress, "Transaction started (all or nothing).");
                }

                if (plan.Mode == ImportMode.ReplaceData)
                {
                    outcome.Deleted = await RowCountAsync(connection, transaction, "DELETE FROM " + target + ";", plan.CommandTimeoutSeconds, null, cancellationToken).ConfigureAwait(false);
                    Log(outcome, progress, outcome.Deleted.ToString("N0", CultureInfo.InvariantCulture) + " existing row(s) deleted from " + plan.Table.FullName + " (inside the transaction).");
                }

                if (plan.KeepIdentity && plan.Mode != ImportMode.UpdateExisting)
                {
                    await ExecuteAsync(connection, null, "SET IDENTITY_INSERT " + target + " ON;", plan.CommandTimeoutSeconds, cancellationToken, transaction).ConfigureAwait(false);
                    identityInsert = true;
                    Log(outcome, progress, "IDENTITY_INSERT is ON: the identity values of the file are kept.");
                }

                DataTable stage = CreateStageDataTable(plan.Columns);
                foreach (IReadOnlyList<StagedRow> batch in Batches(rows, plan.BatchSize))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    currentBatch = batch;
                    outcome.Batches++;
                    if (!allOrNothing)
                    {
                        transaction = connection.BeginTransaction(IsolationLevel.ReadCommitted);
                    }

                    stage.Clear();
                    foreach (StagedRow row in batch)
                    {
                        var values = new object[plan.Columns.Count + 2];
                        values[0] = row.RowNumber;
                        values[1] = row.DefaultMask;
                        for (int i = 0; i < plan.Columns.Count; i++)
                        {
                            values[i + 2] = row.Values[i] ?? DBNull.Value;
                        }

                        stage.Rows.Add(values);
                    }

                    await BulkCopyAsync(connection, transaction, stage, plan.CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false);
                    outcome.RowsSent += batch.Count;
                    BatchCounts counts = await ApplyBatchAsync(connection, transaction, plan, batch.Count, cancellationToken).ConfigureAwait(false);
                    await ExecuteAsync(connection, transaction, "TRUNCATE TABLE " + StageTable + ";", plan.CommandTimeoutSeconds, cancellationToken).ConfigureAwait(false);
                    if (counts.ConflictRow.HasValue)
                    {
                        outcome.ConflictRowNumber = counts.ConflictRow;
                        throw new ImportRejectedException("Row " + counts.ConflictRow.Value.ToString(CultureInfo.InvariantCulture)
                                                          + ": a record with the same key already exists in " + plan.Table.FullName + ". Nothing was imported from this batch.");
                    }

                    if (counts.Ambiguous)
                    {
                        throw new ImportRejectedException("The key columns (" + string.Join(", ", plan.KeyColumns) + ") match more than one existing record, so the update would change "
                                                          + counts.Updated + " records for " + counts.Matched + " row(s). Choose key columns that identify one record.");
                    }

                    outcome.Inserted += counts.Inserted;
                    outcome.Updated += counts.Updated;
                    outcome.SkippedExisting += counts.SkippedExisting;
                    outcome.NotFound += counts.NotFound;
                    if (!allOrNothing)
                    {
                        transaction.Commit();
                        transaction.Dispose();
                        transaction = null;
                        outcome.BatchesCommitted++;
                        outcome.RowsCommitted += batch.Count;
                    }

                    currentBatch = null;
                    Log(outcome, progress, "Batch " + outcome.Batches + ": " + batch.Count.ToString("N0", CultureInfo.InvariantCulture) + " row(s) sent; "
                                           + Describe(counts) + (allOrNothing ? string.Empty : " Committed."),
                        outcome.Batches);
                }

                if (identityInsert)
                {
                    await ExecuteAsync(connection, null, "SET IDENTITY_INSERT " + target + " OFF;", plan.CommandTimeoutSeconds, cancellationToken, transaction).ConfigureAwait(false);
                    identityInsert = false;
                }

                if (allOrNothing)
                {
                    transaction.Commit();
                    transaction.Dispose();
                    transaction = null;
                    outcome.BatchesCommitted = outcome.Batches;
                    outcome.RowsCommitted = outcome.RowsSent;
                    Log(outcome, progress, "Transaction committed.");
                }

                outcome.Succeeded = true;
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException))
            {
                bool cancelled = cancellationToken.IsCancellationRequested || ex is OperationCanceledException;
                outcome.Cancelled = cancelled;
                var sqlError = ex as SqlException;
                outcome.ErrorNumber = cancelled ? (int?)null : sqlError?.Number;
                outcome.ErrorMessage = cancelled ? "The import was cancelled." : Describe(ex);
                if (currentBatch != null && currentBatch.Count > 0)
                {
                    outcome.FailedFirstRow = currentBatch[0].RowNumber;
                    outcome.FailedLastRow = currentBatch[currentBatch.Count - 1].RowNumber;
                }

                if (transaction != null)
                {
                    try
                    {
                        transaction.Rollback();
                        outcome.RolledBack = true;
                    }
                    catch (Exception rollbackError) when (rollbackError is InvalidOperationException || rollbackError is SqlException)
                    {
                        // The server already rolled back (for example after a severe error or a broken connection).
                        outcome.RolledBack = true;
                    }

                    transaction.Dispose();
                    transaction = null;
                }

                if (plan.TransactionMode == ImportTransactionMode.AllOrNothing || plan.Mode == ImportMode.ReplaceData)
                {
                    outcome.Inserted = outcome.Updated = outcome.Deleted = outcome.SkippedExisting = outcome.NotFound = 0;
                    outcome.BatchesCommitted = 0;
                    outcome.RowsCommitted = 0;
                }

                Log(outcome, progress, (cancelled ? "Cancelled. " : "Failed: " + outcome.ErrorMessage + " ") + (outcome.RolledBack
                    ? (outcome.BatchesCommitted > 0 ? "The current batch was rolled back; " + outcome.BatchesCommitted + " earlier batch(es) stay committed." : "Everything was rolled back; the table is unchanged.")
                    : string.Empty));
            }
            finally
            {
                if (connection != null)
                {
                    if (identityInsert && connection.State == ConnectionState.Open)
                    {
                        try
                        {
                            await ExecuteAsync(connection, null, "SET IDENTITY_INSERT " + target + " OFF;", 30, CancellationToken.None).ConfigureAwait(false);
                        }
                        catch (SqlException)
                        {
                            // Closing the (unpooled) connection ends the setting as well.
                        }
                    }

                    if (locked && connection.State == ConnectionState.Open)
                    {
                        try
                        {
                            using (var release = new SqlCommand("EXEC sys.sp_releaseapplock @Resource = @Resource, @LockOwner = N'Session';", connection) { CommandTimeout = 30 })
                            {
                                release.Parameters.Add("@Resource", SqlDbType.NVarChar, 255).Value = LockResource(plan.Table);
                                await release.ExecuteNonQueryAsync(CancellationToken.None).ConfigureAwait(false);
                            }
                        }
                        catch (SqlException)
                        {
                            // Closing the (unpooled) connection releases the lock as well.
                        }
                    }

                    connection.Dispose();
                }
            }

            return outcome;
        }

        // ------------------------------------------------------------------ batch statements

        private sealed class BatchCounts
        {
            public long Inserted;
            public long Updated;
            public long Matched;
            public long SkippedExisting;
            public long NotFound;
            public long? ConflictRow;
            public bool Ambiguous;
        }

        private static async Task<BatchCounts> ApplyBatchAsync(SqlConnection connection, SqlTransaction transaction, SqlImportPlan plan, int rowCount, CancellationToken cancellationToken)
        {
            var counts = new BatchCounts();
            string target = QuoteTable(plan.Table);
            bool hasKeys = plan.KeyColumns.Count > 0;
            string match = hasKeys ? KeyMatch(plan.KeyColumns) : null;
            int timeout = plan.CommandTimeoutSeconds;
            switch (plan.Mode)
            {
                case ImportMode.InsertOnly:
                    if (hasKeys && plan.ExistingRows == ImportExistingRowHandling.Fail)
                    {
                        object first = await ScalarAsync(connection, transaction,
                            "SELECT TOP (1) s." + Quote(RowColumn) + " FROM " + StageTable + " AS s WHERE EXISTS (SELECT 1 FROM " + target + " AS t WHERE " + match + ") ORDER BY s." + Quote(RowColumn) + ";",
                            timeout, cancellationToken).ConfigureAwait(false);
                        if (first != null && first != DBNull.Value)
                        {
                            counts.ConflictRow = Convert.ToInt64(first, CultureInfo.InvariantCulture);
                            return counts;
                        }
                    }

                    counts.Inserted = await InsertAsync(connection, transaction, plan, hasKeys ? match : null, cancellationToken).ConfigureAwait(false);
                    counts.SkippedExisting = rowCount - counts.Inserted;
                    break;

                case ImportMode.UpdateExisting:
                    counts.Matched = Convert.ToInt64(await ScalarAsync(connection, transaction,
                        "SELECT COUNT(*) FROM " + StageTable + " AS s WHERE EXISTS (SELECT 1 FROM " + target + " AS t WHERE " + match + ");", timeout, cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture);
                    counts.Updated = await UpdateAsync(connection, transaction, plan, match, cancellationToken).ConfigureAwait(false);
                    counts.NotFound = rowCount - counts.Matched;
                    counts.Ambiguous = counts.Updated > counts.Matched;
                    break;

                case ImportMode.Upsert:
                    counts.Matched = Convert.ToInt64(await ScalarAsync(connection, transaction,
                        "SELECT COUNT(*) FROM " + StageTable + " AS s WHERE EXISTS (SELECT 1 FROM " + target + " AS t WITH (UPDLOCK, HOLDLOCK) WHERE " + match + ");", timeout, cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture);
                    counts.Updated = await UpdateAsync(connection, transaction, plan, match, cancellationToken).ConfigureAwait(false);
                    counts.Ambiguous = counts.Updated > counts.Matched;
                    if (!counts.Ambiguous)
                    {
                        counts.Inserted = await InsertAsync(connection, transaction, plan, match, cancellationToken).ConfigureAwait(false);
                    }

                    break;

                case ImportMode.ReplaceData:
                    counts.Inserted = await InsertAsync(connection, transaction, plan, null, cancellationToken).ConfigureAwait(false);
                    break;
            }

            return counts;
        }

        /// <summary>
        /// INSERT ... SELECT from the staging table, once per combination of "use the default" columns (a column left out
        /// of the column list gets its default). With <paramref name="match"/>, rows whose key exists are left out.
        /// </summary>
        private static async Task<long> InsertAsync(SqlConnection connection, SqlTransaction transaction, SqlImportPlan plan, string match, CancellationToken cancellationToken)
        {
            string target = QuoteTable(plan.Table);
            string notExists = match == null ? string.Empty : " AND NOT EXISTS (SELECT 1 FROM " + target + " AS t WITH (UPDLOCK, HOLDLOCK) WHERE " + match + ")";
            var masks = new List<long>();
            if (plan.DefaultableColumns.Count == 0)
            {
                masks.Add(0);
            }
            else
            {
                using (var command = new SqlCommand("SELECT DISTINCT s." + Quote(MaskColumn) + " FROM " + StageTable + " AS s WHERE 1 = 1" + notExists + ";", connection, transaction) { CommandTimeout = plan.CommandTimeoutSeconds })
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        masks.Add(reader.GetInt64(0));
                    }
                }
            }

            long inserted = 0;
            foreach (long mask in masks)
            {
                TableColumnInfo[] columns = plan.Columns.Where(c => !IsDefaulted(plan, c.Name, mask)).ToArray();
                if (columns.Length == 0)
                {
                    throw new ImportRejectedException("Some rows have no values at all (every column would get its default). Map at least one column with values.");
                }

                string columnList = string.Join(", ", columns.Select(c => Quote(c.Name)));
                string sql = "INSERT INTO " + target + " (" + columnList + ")\nSELECT " + string.Join(", ", columns.Select(c => "s." + Quote(c.Name)))
                             + "\nFROM " + StageTable + " AS s\nWHERE s." + Quote(MaskColumn) + " = @Mask" + notExists + "\nORDER BY s." + Quote(RowColumn) + ";";
                inserted += await RowCountAsync(connection, transaction, sql, plan.CommandTimeoutSeconds, mask, cancellationToken).ConfigureAwait(false);
            }

            return inserted;
        }

        /// <summary>UPDATE ... FROM the staging table; a "default" column keeps its current value.</summary>
        private static async Task<long> UpdateAsync(SqlConnection connection, SqlTransaction transaction, SqlImportPlan plan, string match, CancellationToken cancellationToken)
        {
            TableColumnInfo[] columns = plan.Columns.Where(c => !plan.KeyColumns.Any(k => Same(k, c.Name)) && !c.IsIdentity).ToArray();
            if (columns.Length == 0)
            {
                throw new ImportRejectedException("There is nothing to update: every mapped column is a key column.");
            }

            var assignments = new List<string>();
            foreach (TableColumnInfo column in columns)
            {
                int bit = IndexOf(plan.DefaultableColumns, column.Name);
                string value = bit < 0
                    ? "s." + Quote(column.Name)
                    : "CASE WHEN s." + Quote(MaskColumn) + " & " + (1L << bit).ToString(CultureInfo.InvariantCulture) + " <> 0 THEN t." + Quote(column.Name) + " ELSE s." + Quote(column.Name) + " END";
                assignments.Add("t." + Quote(column.Name) + " = " + value);
            }

            string sql = "UPDATE t SET " + string.Join(",\n    ", assignments) + "\nFROM " + QuoteTable(plan.Table) + " AS t\nINNER JOIN " + StageTable + " AS s ON " + match + ";";
            return await RowCountAsync(connection, transaction, sql, plan.CommandTimeoutSeconds, null, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Runs one INSERT, UPDATE or DELETE and returns the rows it changed. ROWCOUNT_BIG() counts the statement only;
        /// the "rows affected" of ExecuteNonQuery would add the rows that triggers change in other tables.
        /// </summary>
        private static async Task<long> RowCountAsync(SqlConnection connection, SqlTransaction transaction, string statement, int timeoutSeconds, long? mask, CancellationToken cancellationToken)
        {
            using (var command = new SqlCommand("SET NOCOUNT ON;\n" + statement + "\nSELECT ROWCOUNT_BIG();", connection, transaction) { CommandTimeout = timeoutSeconds })
            {
                if (mask.HasValue)
                {
                    command.Parameters.Add("@Mask", SqlDbType.BigInt).Value = mask.Value;
                }

                object count = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                return Convert.ToInt64(count, CultureInfo.InvariantCulture);
            }
        }

        private static bool IsDefaulted(SqlImportPlan plan, string column, long mask)
        {
            int bit = IndexOf(plan.DefaultableColumns, column);
            return bit >= 0 && (mask & (1L << bit)) != 0;
        }

        private static string Describe(BatchCounts counts)
        {
            var parts = new List<string>();
            if (counts.Inserted > 0 || (counts.Updated == 0 && counts.NotFound == 0))
            {
                parts.Add(counts.Inserted.ToString("N0", CultureInfo.InvariantCulture) + " inserted");
            }

            if (counts.Updated > 0 || counts.Matched > 0)
            {
                parts.Add(counts.Updated.ToString("N0", CultureInfo.InvariantCulture) + " updated");
            }

            if (counts.SkippedExisting > 0)
            {
                parts.Add(counts.SkippedExisting.ToString("N0", CultureInfo.InvariantCulture) + " skipped (key exists)");
            }

            if (counts.NotFound > 0)
            {
                parts.Add(counts.NotFound.ToString("N0", CultureInfo.InvariantCulture) + " skipped (key not found)");
            }

            return string.Join(", ", parts) + ".";
        }

        // ------------------------------------------------------------------ staging and helpers

        /// <summary>CREATE TABLE for the staging table: row number, default mask and the columns with their target types (nullable).</summary>
        internal static string CreateStageSql(IReadOnlyList<TableColumnInfo> columns)
        {
            foreach (TableColumnInfo column in columns)
            {
                if (Same(column.Name, RowColumn) || Same(column.Name, MaskColumn))
                {
                    throw new ImportRejectedException("The table has a column named " + column.Name + ", which the import tool reserves for itself.");
                }
            }

            var sql = new StringBuilder();
            sql.Append("IF OBJECT_ID(N'tempdb..").Append(StageTable).Append("') IS NOT NULL DROP TABLE ").Append(StageTable).Append(";\n");
            sql.Append("CREATE TABLE ").Append(StageTable).Append(" (").Append(Quote(RowColumn)).Append(" bigint NOT NULL, ").Append(Quote(MaskColumn)).Append(" bigint NOT NULL");
            foreach (TableColumnInfo column in columns)
            {
                sql.Append(", ").Append(Quote(column.Name)).Append(' ').Append(StageType(column)).Append(" NULL");
            }

            sql.Append(");");
            return sql.ToString();
        }

        /// <summary>The staging type of a column: the target type; xml and CLR types are staged as text and converted on insert.</summary>
        internal static string StageType(TableColumnInfo column)
        {
            string length = column.MaxLength < 0 ? "max" : column.MaxLength.ToString(CultureInfo.InvariantCulture);
            string collate = column.CollationName != null && CollationName.IsMatch(column.CollationName) ? " COLLATE " + column.CollationName : string.Empty;
            switch (column.TypeName)
            {
                case "char":
                case "varchar":
                case "nchar":
                case "nvarchar":
                    return column.TypeName + "(" + length + ")" + collate;
                case "binary":
                case "varbinary":
                    return column.TypeName + "(" + length + ")";
                case "text":
                    return "varchar(max)" + collate;
                case "ntext":
                    return "nvarchar(max)" + collate;
                case "image":
                    return "varbinary(max)";
                case "decimal":
                case "numeric":
                    return "decimal(" + column.Precision.ToString(CultureInfo.InvariantCulture) + ", " + column.Scale.ToString(CultureInfo.InvariantCulture) + ")";
                case "datetime2":
                case "time":
                case "datetimeoffset":
                    return column.TypeName + "(" + column.Scale.ToString(CultureInfo.InvariantCulture) + ")";
                case "xml":
                case "hierarchyid":
                case "geometry":
                case "geography":
                    return "nvarchar(max)";
                default:
                    if (PlainTypes.Contains(column.TypeName))
                    {
                        return column.TypeName;
                    }

                    throw new ImportRejectedException("The column " + column.Name + " has the type " + column.TypeName + ", which cannot be imported.");
            }
        }

        /// <summary>The .NET type a staged value has for a column.</summary>
        public static Type ClrType(TableColumnInfo column)
        {
            switch (column.TypeName)
            {
                case "bigint": return typeof(long);
                case "int": return typeof(int);
                case "smallint": return typeof(short);
                case "tinyint": return typeof(byte);
                case "bit": return typeof(bool);
                case "decimal":
                case "numeric":
                case "money":
                case "smallmoney": return typeof(decimal);
                case "float": return typeof(double);
                case "real": return typeof(float);
                case "date":
                case "datetime":
                case "datetime2":
                case "smalldatetime": return typeof(DateTime);
                case "datetimeoffset": return typeof(DateTimeOffset);
                case "time": return typeof(TimeSpan);
                case "uniqueidentifier": return typeof(Guid);
                case "binary":
                case "varbinary":
                case "image": return typeof(byte[]);
                case "sql_variant": return typeof(object);
                default: return typeof(string);
            }
        }

        private static DataTable CreateStageDataTable(IReadOnlyList<TableColumnInfo> columns)
        {
            var table = new DataTable("Stage") { Locale = CultureInfo.InvariantCulture };
            table.Columns.Add(RowColumn, typeof(long));
            table.Columns.Add(MaskColumn, typeof(long));
            foreach (TableColumnInfo column in columns)
            {
                table.Columns.Add(column.Name, ClrType(column));
            }

            return table;
        }

        private static async Task BulkCopyAsync(SqlConnection connection, SqlTransaction transaction, DataTable table, int timeoutSeconds, CancellationToken cancellationToken)
        {
            using (var bulk = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
            {
                bulk.DestinationTableName = StageTable;
                bulk.BulkCopyTimeout = timeoutSeconds;
                foreach (DataColumn column in table.Columns)
                {
                    bulk.ColumnMappings.Add(column.ColumnName, column.ColumnName);
                }

                await bulk.WriteToServerAsync(table, cancellationToken).ConfigureAwait(false);
            }
        }

        private static async Task VerifyTableAsync(SqlConnection connection, SqlImportPlan plan, CancellationToken cancellationToken)
        {
            using (var command = new SqlCommand("SELECT OBJECT_ID(QUOTENAME(@Schema) + N'.' + QUOTENAME(@Table), N'U');", connection) { CommandTimeout = 30 })
            {
                command.Parameters.Add("@Schema", SqlDbType.NVarChar, 128).Value = plan.Table.Schema;
                command.Parameters.Add("@Table", SqlDbType.NVarChar, 128).Value = plan.Table.Name;
                object id = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                if (id == null || id == DBNull.Value || Convert.ToInt32(id, CultureInfo.InvariantCulture) != plan.Table.ObjectId)
                {
                    throw new ImportRejectedException("The table " + plan.Table.FullName + " was dropped or re-created since it was read. Select it again.");
                }
            }
        }

        private static async Task AcquireLockAsync(SqlConnection connection, SqlImportPlan plan, CancellationToken cancellationToken)
        {
            using (var command = new SqlCommand("DECLARE @r int; EXEC @r = sys.sp_getapplock @Resource = @Resource, @LockMode = N'Exclusive', @LockOwner = N'Session', @LockTimeout = 0; SELECT @r;", connection) { CommandTimeout = 30 })
            {
                command.Parameters.Add("@Resource", SqlDbType.NVarChar, 255).Value = LockResource(plan.Table);
                object result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                if (Convert.ToInt32(result, CultureInfo.InvariantCulture) < 0)
                {
                    throw new ImportRejectedException("Another import into " + plan.Table.FullName + " is running (on this or another computer). Wait until it has finished.");
                }
            }
        }

        /// <summary>Application lock resource for imports into a table (at most 255 characters).</summary>
        internal static string LockResource(TableSchemaInfo table)
        {
            string resource = "DatabaseBackupRestoreTool.Import:" + table.ObjectId.ToString(CultureInfo.InvariantCulture) + ":" + table.FullName;
            return resource.Length > 255 ? resource.Substring(0, 255) : resource;
        }

        private static async Task<int> ExecuteAsync(SqlConnection connection, SqlTransaction transaction, string sql, int timeoutSeconds, CancellationToken cancellationToken, SqlTransaction ambient = null)
        {
            using (var command = new SqlCommand(sql, connection, transaction ?? ambient) { CommandTimeout = timeoutSeconds })
            {
                return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        private static async Task<object> ScalarAsync(SqlConnection connection, SqlTransaction transaction, string sql, int timeoutSeconds, CancellationToken cancellationToken)
        {
            using (var command = new SqlCommand(sql, connection, transaction) { CommandTimeout = timeoutSeconds })
            {
                return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        private static async Task<IReadOnlyList<long>> ReadRowNumbersAsync(SqlDataReader reader, CancellationToken cancellationToken)
        {
            await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
            var rows = new List<long>();
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                rows.Add(reader.GetInt64(0));
            }

            return rows;
        }

        private static IEnumerable<IReadOnlyList<StagedRow>> Batches(IEnumerable<StagedRow> rows, int size)
        {
            size = Math.Max(1, size);
            var batch = new List<StagedRow>(Math.Min(size, 10000));
            foreach (StagedRow row in rows)
            {
                batch.Add(row);
                if (batch.Count >= size)
                {
                    yield return batch;
                    batch = new List<StagedRow>(Math.Min(size, 10000));
                }
            }

            if (batch.Count > 0)
            {
                yield return batch;
            }
        }

        private static void Log(SqlImportOutcome outcome, IProgress<SqlImportProgress> progress, string message, int batch = 0)
        {
            outcome.Log.Add(message);
            progress?.Report(new SqlImportProgress
            {
                Message = message,
                Batch = batch,
                RowsSent = outcome.RowsSent,
                Inserted = outcome.Inserted,
                Updated = outcome.Updated,
                Deleted = outcome.Deleted,
                Skipped = outcome.SkippedExisting + outcome.NotFound
            });
        }

        private static string Describe(Exception ex)
        {
            var sql = ex as SqlException;
            if (sql != null)
            {
                string first = sql.Errors.Count > 0 ? sql.Errors[0].Message : sql.Message;
                return "SQL error " + sql.Number.ToString(CultureInfo.InvariantCulture) + ": " + DataValueRedactor.Redact(first);
            }

            return DataValueRedactor.Redact(ex.Message);
        }

        /// <summary>QUOTENAME for a name from the catalog: [name] with ] doubled.</summary>
        internal static string Quote(string name)
        {
            return "[" + name.Replace("]", "]]") + "]";
        }

        internal static string QuoteTable(TableSchemaInfo table)
        {
            return Quote(table.Schema) + "." + Quote(table.Name);
        }

        private static string KeyMatch(IEnumerable<string> keyColumns)
        {
            return string.Join(" AND ", keyColumns.Select(k => "t." + Quote(k) + " = s." + Quote(k)));
        }

        private static bool Same(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        private static int IndexOf(IReadOnlyList<TableColumnInfo> columns, string name)
        {
            for (int i = 0; i < columns.Count; i++)
            {
                if (Same(columns[i].Name, name))
                {
                    return i;
                }
            }

            return -1;
        }

        private static int IndexOf(IReadOnlyList<string> names, string name)
        {
            for (int i = 0; i < names.Count; i++)
            {
                if (Same(names[i], name))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>The import was stopped for a reason the user can act on (not a SQL error).</summary>
        private sealed class ImportRejectedException : Exception
        {
            public ImportRejectedException(string message)
                : base(message)
            {
            }
        }
    }
}
