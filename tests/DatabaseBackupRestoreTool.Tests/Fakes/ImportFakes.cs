using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.Import;
using DatabaseBackupRestoreTool.Data.Repositories;

namespace DatabaseBackupRestoreTool.Tests.Fakes
{
    /// <summary>The import engine without SQL Server: tables in memory, rows recorded, outcomes scripted.</summary>
    internal sealed class FakeSqlTableImporter : ISqlTableImporter
    {
        public Dictionary<string, TableSchemaInfo> Tables { get; } = new Dictionary<string, TableSchemaInfo>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Key values (joined with '|') that exist in the table, for the key check.</summary>
        public HashSet<string> ExistingKeys { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public HashSet<string> AmbiguousKeys { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public List<string> ConnectionStrings { get; } = new List<string>();

        public SqlImportPlan LastPlan { get; private set; }

        public List<StagedRow> Imported { get; } = new List<StagedRow>();

        public int ImportCalls { get; private set; }

        public Func<SqlImportPlan, IReadOnlyList<StagedRow>, SqlImportOutcome> Behavior { get; set; }

        /// <summary>Tables keyed by "database|schema.table"; the database comes from the connection string.</summary>
        public TableSchemaInfo Add(TableSchemaInfo table)
        {
            Tables[table.DatabaseName + "|" + table.FullName] = table;
            return table;
        }

        public Task<IReadOnlyList<ImportTableItem>> ListTablesAsync(string connectionString, CancellationToken cancellationToken)
        {
            ConnectionStrings.Add(connectionString);
            string database = DatabaseOf(connectionString);
            return Task.FromResult<IReadOnlyList<ImportTableItem>>(Tables.Values.Where(t => string.Equals(t.DatabaseName, database, StringComparison.OrdinalIgnoreCase))
                .Select(t => new ImportTableItem { Schema = t.Schema, Name = t.Name, RowCount = t.RowCount }).ToList());
        }

        public Task<TableSchemaInfo> GetTableAsync(string connectionString, string schema, string table, CancellationToken cancellationToken)
        {
            ConnectionStrings.Add(connectionString);
            TableSchemaInfo info;
            Tables.TryGetValue(DatabaseOf(connectionString) + "|" + schema + "." + table, out info);
            return Task.FromResult(info);
        }

        private static string DatabaseOf(string connectionString)
        {
            System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(connectionString ?? string.Empty, @"Initial Catalog=([^;]+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return match.Success ? match.Groups[1].Value.Trim() : string.Empty;
        }

        public Task<KeyCheckResult> CheckKeysAsync(string connectionString, SqlImportPlan plan, IEnumerable<StagedRow> rows, CancellationToken cancellationToken)
        {
            int[] keyIndexes = plan.KeyColumns.Select(k => plan.Columns.ToList().FindIndex(c => string.Equals(c.Name, k, StringComparison.OrdinalIgnoreCase))).ToArray();
            var result = new KeyCheckResult();
            var matched = new List<long>();
            var unmatched = new List<long>();
            foreach (StagedRow row in rows)
            {
                result.RowsChecked++;
                string key = Key(row, keyIndexes);
                if (ExistingKeys.Contains(key))
                {
                    result.Matched++;
                    matched.Add(row.RowNumber);
                }
                else
                {
                    unmatched.Add(row.RowNumber);
                }

                if (AmbiguousKeys.Contains(key))
                {
                    result.AmbiguousRows++;
                }
            }

            result.MatchedRows = matched;
            result.UnmatchedRows = unmatched;
            return Task.FromResult(result);
        }

        public Task<SqlImportOutcome> ImportAsync(string connectionString, SqlImportPlan plan, IEnumerable<StagedRow> rows, IProgress<SqlImportProgress> progress, CancellationToken cancellationToken)
        {
            ImportCalls++;
            LastPlan = plan;
            SqlImportOutcome outcome;
            try
            {
                List<StagedRow> list = rows.ToList();
                Imported.AddRange(list);
                progress?.Report(new SqlImportProgress { Message = "Batch 1: " + list.Count + " row(s) sent.", Batch = 1, RowsSent = list.Count });
                outcome = Behavior != null ? Behavior(plan, list) : Default(plan, list);
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException))
            {
                outcome = new SqlImportOutcome { Cancelled = ex is OperationCanceledException, ErrorMessage = ex.Message, RolledBack = true };
            }

            return Task.FromResult(outcome);
        }

        private SqlImportOutcome Default(SqlImportPlan plan, List<StagedRow> rows)
        {
            int[] keyIndexes = plan.KeyColumns.Select(k => plan.Columns.ToList().FindIndex(c => string.Equals(c.Name, k, StringComparison.OrdinalIgnoreCase))).ToArray();
            var outcome = new SqlImportOutcome { Succeeded = true, RowsSent = rows.Count, Batches = 1, BatchesCommitted = 1, RowsCommitted = rows.Count };
            foreach (StagedRow row in rows)
            {
                bool exists = keyIndexes.Length > 0 && ExistingKeys.Contains(Key(row, keyIndexes));
                switch (plan.Mode)
                {
                    case ImportMode.InsertOnly:
                        if (exists)
                        {
                            outcome.SkippedExisting++;
                        }
                        else
                        {
                            outcome.Inserted++;
                        }

                        break;
                    case ImportMode.UpdateExisting:
                        if (exists)
                        {
                            outcome.Updated++;
                        }
                        else
                        {
                            outcome.NotFound++;
                        }

                        break;
                    case ImportMode.Upsert:
                        if (exists)
                        {
                            outcome.Updated++;
                        }
                        else
                        {
                            outcome.Inserted++;
                        }

                        break;
                    default:
                        outcome.Inserted++;
                        break;
                }
            }

            if (plan.Mode == ImportMode.ReplaceData)
            {
                outcome.Deleted = plan.Table.RowCount ?? 0;
            }

            return outcome;
        }

        public static string Key(StagedRow row, int[] keyIndexes)
        {
            return string.Join("|", keyIndexes.Select(i => Convert.ToString(row.Values[i], CultureInfo.InvariantCulture)));
        }
    }

    internal sealed class FakeDataOperationRepository : IDataOperationRepository
    {
        public List<DataOperationRecord> Started { get; } = new List<DataOperationRecord>();

        public List<DataOperationRecord> Completed { get; } = new List<DataOperationRecord>();

        public Dictionary<Guid, IReadOnlyList<ImportIssue>> Issues { get; } = new Dictionary<Guid, IReadOnlyList<ImportIssue>>();

        public DataOperationRecord Previous { get; set; }

        public bool FailStart { get; set; }

        public DataOperationSearchCriteria LastCriteria { get; private set; }

        public Task StartAsync(DataOperationRecord record, CancellationToken cancellationToken)
        {
            if (FailStart)
            {
                throw new InvalidOperationException("history unavailable");
            }

            Started.Add(Copy(record));
            return Task.FromResult(0);
        }

        public Task CompleteAsync(DataOperationRecord record, CancellationToken cancellationToken)
        {
            Completed.Add(Copy(record));
            return Task.FromResult(0);
        }

        public Task SaveIssuesAsync(Guid dataOperationId, IReadOnlyList<ImportIssue> issues, CancellationToken cancellationToken)
        {
            Issues[dataOperationId] = issues.ToList();
            return Task.FromResult(0);
        }

        public Task<IReadOnlyList<DataOperationRecord>> SearchAsync(DataOperationSearchCriteria criteria, CancellationToken cancellationToken)
        {
            LastCriteria = criteria;
            return Task.FromResult<IReadOnlyList<DataOperationRecord>>(Completed
                .Where(r => criteria == null || string.IsNullOrEmpty(criteria.OperationType) || r.OperationType == criteria.OperationType)
                .OrderByDescending(r => r.StartedUtc).ToList()); // newest first, like usp_DataOperation_Search
        }

        public Task<DataOperationDetail> GetAsync(Guid dataOperationId, CancellationToken cancellationToken)
        {
            DataOperationRecord record = Completed.FirstOrDefault(r => r.DataOperationId == dataOperationId);
            IReadOnlyList<ImportIssue> issues;
            Issues.TryGetValue(dataOperationId, out issues);
            return Task.FromResult(record == null ? null : new DataOperationDetail { Operation = record, Issues = issues ?? new ImportIssue[0] });
        }

        public Task<DataOperationRecord> FindPreviousAsync(string operationType, string serverName, string databaseName, string objectName, string fileSha256, CancellationToken cancellationToken)
        {
            return Task.FromResult(Previous != null && Previous.FileSha256 == fileSha256 ? Previous : null);
        }

        private static DataOperationRecord Copy(DataOperationRecord record)
        {
            return (DataOperationRecord)typeof(object).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(record, null);
        }
    }
}
