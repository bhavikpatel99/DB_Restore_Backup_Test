using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.Export;
using DatabaseBackupRestoreTool.Data.Schema;

namespace DatabaseBackupRestoreTool.Tests.Fakes
{
    /// <summary>Table definitions by schema.name; a table without one gets a definition built from its columns.</summary>
    internal sealed class FakeTableDefinitionReader : ITableDefinitionReader
    {
        private readonly FakeSqlTableImporter _tables;

        public FakeTableDefinitionReader(FakeSqlTableImporter tables)
        {
            _tables = tables;
        }

        public Dictionary<string, TableDefinition> Definitions { get; } = new Dictionary<string, TableDefinition>(StringComparer.OrdinalIgnoreCase);

        public int Calls { get; private set; }

        public Task<TableDefinition> ReadAsync(string connectionString, string schema, string table, CancellationToken cancellationToken)
        {
            Calls++;
            cancellationToken.ThrowIfCancellationRequested();
            TableDefinition definition;
            if (Definitions.TryGetValue(schema + "." + table, out definition))
            {
                return Task.FromResult(definition);
            }

            TableSchemaInfo info = _tables == null ? null
                : _tables.Tables.Values.FirstOrDefault(t => string.Equals(t.Schema, schema, StringComparison.OrdinalIgnoreCase) && string.Equals(t.Name, table, StringComparison.OrdinalIgnoreCase));
            if (info == null)
            {
                return Task.FromResult<TableDefinition>(null);
            }

            definition = new TableDefinition
            {
                DatabaseName = info.DatabaseName,
                Schema = info.Schema,
                Name = info.Name,
                ObjectId = info.ObjectId,
                DatabaseCollation = "SQL_Latin1_General_CP1_CI_AS",
                RowCount = info.RowCount,
                Columns = info.Columns.Select(c => new TableDefinitionColumn
                {
                    Ordinal = c.Ordinal,
                    Name = c.Name,
                    TypeName = c.TypeName,
                    MaxLength = c.MaxLength,
                    Precision = c.Precision,
                    Scale = c.Scale,
                    IsNullable = c.IsNullable,
                    IsIdentity = c.IsIdentity,
                    IdentitySeed = c.IsIdentity ? "1" : null,
                    IdentityIncrement = c.IsIdentity ? "1" : null,
                    CollationName = c.CollationName,
                    DefaultDefinition = c.DefaultDefinition
                }).ToList()
            };
            string[] key = info.Columns.Where(c => c.IsPrimaryKey).Select(c => c.Name).ToArray();
            if (key.Length > 0)
            {
                definition.Indexes.Add(new TableIndexDefinition
                {
                    Name = "PK_" + info.Name,
                    IsPrimaryKey = true,
                    IsUnique = true,
                    IsClustered = true,
                    KeyColumns = key.Select(k => new TableIndexColumn { Name = k }).ToList()
                });
            }

            return Task.FromResult(definition);
        }
    }

    /// <summary>
    /// Rows per table (schema.name, all columns in table order). Projects the query's columns; equality and IS NULL filters
    /// are applied so tests can check that filters reach the reader. Records every query.
    /// </summary>
    internal sealed class FakeSqlTableExporter : ISqlTableExporter
    {
        public Dictionary<string, List<object[]>> Rows { get; } = new Dictionary<string, List<object[]>>(StringComparer.OrdinalIgnoreCase);

        public List<ExportQuery> Queries { get; } = new List<ExportQuery>();

        public List<string> ConnectionStrings { get; } = new List<string>();

        /// <summary>Thrown when the named table is read.</summary>
        public Dictionary<string, Exception> Failures { get; } = new Dictionary<string, Exception>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Cancels (as the real reader does: outcome Cancelled) after this many rows of any table.</summary>
        public long? CancelAfterRows { get; set; }

        /// <summary>Called after each row (for example to cancel a token).</summary>
        public Action<long> AfterRow { get; set; }

        public void Add(string table, params object[][] rows)
        {
            List<object[]> list;
            if (!Rows.TryGetValue(table, out list))
            {
                list = new List<object[]>();
                Rows.Add(table, list);
            }

            list.AddRange(rows);
        }

        public Task<ExportPreview> PreviewAsync(string connectionString, ExportQuery query, int rows, CancellationToken cancellationToken)
        {
            Record(connectionString, query);
            List<object[]> selected = Select(query).ToList();
            return Task.FromResult(new ExportPreview
            {
                Columns = query.Columns.Select(c => c.Name).ToArray(),
                Rows = selected.Take(rows).ToList(),
                HasMoreRows = selected.Count > rows
            });
        }

        public Task<long> CountAsync(string connectionString, ExportQuery query, CancellationToken cancellationToken)
        {
            Record(connectionString, query);
            return Task.FromResult((long)Select(query).Count());
        }

        public Task<ExportReadOutcome> ReadAsync(string connectionString, ExportQuery query, Action<object[]> onRow, CancellationToken cancellationToken)
        {
            Record(connectionString, query);
            Exception failure;
            if (Failures.TryGetValue(query.Table.FullName, out failure))
            {
                throw failure;
            }

            var outcome = new ExportReadOutcome();
            foreach (object[] row in Select(query))
            {
                if (cancellationToken.IsCancellationRequested || (CancelAfterRows.HasValue && outcome.Rows >= CancelAfterRows.Value))
                {
                    outcome.Cancelled = true;
                    break;
                }

                onRow(row);
                outcome.Rows++;
                AfterRow?.Invoke(outcome.Rows);
            }

            return Task.FromResult(outcome);
        }

        private void Record(string connectionString, ExportQuery query)
        {
            ConnectionStrings.Add(connectionString);
            Queries.Add(query);
        }

        private IEnumerable<object[]> Select(ExportQuery query)
        {
            List<object[]> rows;
            if (!Rows.TryGetValue(query.Table.FullName, out rows))
            {
                yield break;
            }

            int[] indexes = query.Columns.Select(c => query.Table.Columns.ToList().FindIndex(t => t.Name == c.Name)).ToArray();
            foreach (object[] row in rows)
            {
                if (!Matches(query, row))
                {
                    continue;
                }

                yield return indexes.Select(i => row[i]).ToArray();
            }
        }

        private static bool Matches(ExportQuery query, object[] row)
        {
            if (query.Conditions.Count == 0)
            {
                return true;
            }

            var results = new List<bool>();
            foreach (ExportCondition condition in query.Conditions)
            {
                int index = query.Table.Columns.ToList().FindIndex(c => c.Name == condition.Column.Name);
                object value = row[index];
                bool isNull = value == null || value is DBNull;
                switch (condition.Operator)
                {
                    case ExportFilterOperator.IsNull:
                        results.Add(isNull);
                        break;
                    case ExportFilterOperator.IsNotNull:
                        results.Add(!isNull);
                        break;
                    case ExportFilterOperator.EqualTo:
                        results.Add(!isNull && Equals(value, condition.Value));
                        break;
                    case ExportFilterOperator.NotEqualTo:
                        results.Add(!isNull && !Equals(value, condition.Value));
                        break;
                    case ExportFilterOperator.Contains:
                        results.Add(!isNull && value.ToString().IndexOf((string)condition.Value, StringComparison.OrdinalIgnoreCase) >= 0);
                        break;
                    default:
                        results.Add(true);
                        break;
                }
            }

            return query.MatchAll ? results.All(r => r) : results.Any(r => r);
        }
    }
}
