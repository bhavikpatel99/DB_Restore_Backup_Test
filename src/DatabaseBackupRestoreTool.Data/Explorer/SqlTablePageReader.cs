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
    /// <summary>Which rows of a table to read: one page, with optional search, filters and sort.</summary>
    public sealed class TablePageQuery
    {
        public TableSchemaInfo Table { get; set; }

        /// <summary>Filters, values already typed for their columns.</summary>
        public IReadOnlyList<ExportCondition> Conditions { get; set; } = new ExportCondition[0];

        public bool MatchAllConditions { get; set; } = true;

        /// <summary>Text looked for in every text column (OR), combined with the filters by AND. Null or empty: no search.</summary>
        public string SearchText { get; set; }

        /// <summary>User sort; the key columns are always appended so that pages do not overlap.</summary>
        public IReadOnlyList<ExportOrder> Order { get; set; } = new ExportOrder[0];

        /// <summary>Key columns that identify a row (primary key or unique key); empty when the table has none.</summary>
        public IReadOnlyList<TableColumnInfo> KeyColumns { get; set; } = new TableColumnInfo[0];

        public long Offset { get; set; }

        public int PageSize { get; set; } = TableDataPage.DefaultPageSize;

        /// <summary>Count the matching rows (COUNT_BIG when filtered; the catalog row count otherwise).</summary>
        public bool CountRows { get; set; } = true;

        public int CommandTimeoutSeconds { get; set; } = 60;

        /// <summary>The COUNT_BIG of a filtered page gets at most this long; then the total is reported as unknown.</summary>
        public int CountTimeoutSeconds { get; set; } = 15;
    }

    public interface ISqlTablePageReader
    {
        /// <summary>Reads one page with OFFSET ... FETCH. Never reads more than PageSize + 1 rows.</summary>
        Task<TableDataPage> ReadPageAsync(string connectionString, TablePageQuery query, CancellationToken cancellationToken);
    }

    /// <summary>
    /// Pages through a table with ORDER BY ... OFFSET @offset ROWS FETCH NEXT @take ROWS ONLY. Large values are cut to
    /// <see cref="TableDataPage.MaxCellLength"/> on the server (SUBSTRING), so a page never pulls whole documents or
    /// images into memory. Table and column names come from the catalog and are quoted; search, filter, offset and
    /// page size are parameters.
    /// </summary>
    public sealed class SqlTablePageReader : ISqlTablePageReader
    {
        private static readonly HashSet<string> LargeTypes = new HashSet<string>(StringComparer.Ordinal)
        {
            "text", "ntext", "image", "xml"
        };

        public async Task<TableDataPage> ReadPageAsync(string connectionString, TablePageQuery query, CancellationToken cancellationToken)
        {
            Guard.NotNull(query, nameof(query));
            Guard.NotNull(query.Table, nameof(query.Table));
            var parameters = new List<SqlParameter>();
            string where = BuildWhere(query, parameters);
            string sql = BuildSelect(query, where, parameters);
            var stopwatch = Stopwatch.StartNew();
            var page = new TableDataPage
            {
                Columns = query.Table.Columns,
                Offset = Math.Max(0, query.Offset),
                PageSize = PageSize(query.PageSize)
            };

            using (var connection = new SqlConnection(SqlScriptExecutor.PrepareConnectionString(connectionString)))
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                using (SqlCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    command.CommandTimeout = Math.Max(0, query.CommandTimeoutSeconds);
                    command.Parameters.AddRange(parameters.ToArray());
                    using (SqlDataReader reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess, cancellationToken).ConfigureAwait(false))
                    {
                        int count = query.Table.Columns.Count;
                        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            if (page.Rows.Count == page.PageSize)
                            {
                                page.HasMoreRows = true;
                                break;
                            }

                            var values = new object[count];
                            bool[] truncated = null;
                            for (int i = 0; i < count; i++)
                            {
                                object value = reader.IsDBNull(i) ? null : reader.GetValue(i);
                                if (Cut(ref value))
                                {
                                    truncated = truncated ?? new bool[count];
                                    truncated[i] = true;
                                }

                                values[i] = value;
                            }

                            page.Rows.Add(values);
                            page.TruncatedCells.Add(truncated);
                        }
                    }
                }

                if (query.CountRows)
                {
                    await CountAsync(connection, query, page, cancellationToken).ConfigureAwait(false);
                }
            }

            page.Elapsed = stopwatch.Elapsed;
            return page;
        }

        internal static int PageSize(int requested)
        {
            return requested <= 0 ? TableDataPage.DefaultPageSize : Math.Min(TableDataPage.MaxPageSize, requested);
        }

        /// <summary>True for columns read only up to <see cref="TableDataPage.MaxCellLength"/>.</summary>
        public static bool IsLargeColumn(TableColumnInfo column)
        {
            return column.MaxLength < 0 && (column.TypeName == "varchar" || column.TypeName == "nvarchar" || column.TypeName == "varbinary")
                   || LargeTypes.Contains(column.TypeName) || ExportQueryBuilder.IsClrType(column.TypeName);
        }

        internal static string BuildSelect(TablePageQuery query, string where, IList<SqlParameter> parameters)
        {
            TableSchemaInfo table = query.Table;
            if (table.Columns.Count == 0)
            {
                throw new ArgumentException("The table has no columns that can be read.");
            }

            var sql = new StringBuilder("SELECT ");
            sql.Append(string.Join(", ", table.Columns.Select(SelectExpression)));
            sql.Append(" FROM ").Append(TableScriptGenerator.QuoteName(table.Schema, table.Name));
            if (where != null)
            {
                sql.Append(" WHERE ").Append(where);
            }

            sql.Append(" ORDER BY ").Append(OrderBy(query));
            var offset = new SqlParameter("@__offset", SqlDbType.BigInt) { Value = Math.Max(0, query.Offset) };
            var take = new SqlParameter("@__take", SqlDbType.Int) { Value = PageSize(query.PageSize) + 1 };
            parameters.Add(offset);
            parameters.Add(take);
            sql.Append(" OFFSET @__offset ROWS FETCH NEXT @__take ROWS ONLY;");
            return sql.ToString();
        }

        internal static string BuildWhere(TablePageQuery query, IList<SqlParameter> parameters)
        {
            var parts = new List<string>();
            string filter = ExportQueryBuilder.BuildPredicate(query.Conditions, query.MatchAllConditions, parameters);
            if (filter != null)
            {
                parts.Add(filter);
            }

            if (!string.IsNullOrEmpty(query.SearchText))
            {
                var searchable = query.Table.Columns.Where(ExportQueryBuilder.CanUseLike).ToList();
                if (searchable.Count == 0)
                {
                    parts.Add("(1 = 0)");
                }
                else
                {
                    var conditions = searchable.Select(c => new ExportCondition { Column = c, Operator = ExportFilterOperator.Contains, Value = query.SearchText }).ToList();
                    parts.Add(ExportQueryBuilder.BuildPredicate(conditions, false, parameters));
                }
            }

            return parts.Count == 0 ? null : string.Join(" AND ", parts);
        }

        internal static string OrderBy(TablePageQuery query)
        {
            var items = new List<string>();
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ExportOrder order in query.Order ?? new ExportOrder[0])
            {
                if (ExportQueryBuilder.CanSort(order.Column) && used.Add(order.Column.Name))
                {
                    items.Add(TableScriptGenerator.QuoteName(order.Column.Name) + (order.Descending ? " DESC" : " ASC"));
                }
            }

            foreach (TableColumnInfo key in query.KeyColumns ?? new TableColumnInfo[0])
            {
                if (ExportQueryBuilder.CanSort(key) && used.Add(key.Name))
                {
                    items.Add(TableScriptGenerator.QuoteName(key.Name) + " ASC");
                }
            }

            return items.Count == 0 ? "(SELECT NULL)" : string.Join(", ", items);
        }

        private static string SelectExpression(TableColumnInfo column)
        {
            string name = TableScriptGenerator.QuoteName(column.Name);
            string length = (TableDataPage.MaxCellLength + 1).ToString(CultureInfo.InvariantCulture);
            if (ExportQueryBuilder.IsClrType(column.TypeName))
            {
                return "SUBSTRING(CONVERT(nvarchar(max), " + name + ".ToString()), 1, " + length + ") AS " + name;
            }

            if (column.TypeName == "xml")
            {
                return "SUBSTRING(CONVERT(nvarchar(max), " + name + "), 1, " + length + ") AS " + name;
            }

            return IsLargeColumn(column) ? "SUBSTRING(" + name + ", 1, " + length + ") AS " + name : name;
        }

        /// <summary>Cuts a value read one character or byte past the limit; true when it was cut.</summary>
        internal static bool Cut(ref object value)
        {
            var text = value as string;
            if (text != null && text.Length > TableDataPage.MaxCellLength)
            {
                value = text.Substring(0, TableDataPage.MaxCellLength);
                return true;
            }

            var bytes = value as byte[];
            if (bytes != null && bytes.Length > TableDataPage.MaxCellLength)
            {
                var cut = new byte[TableDataPage.MaxCellLength];
                Array.Copy(bytes, cut, cut.Length);
                value = cut;
                return true;
            }

            return false;
        }

        private static async Task CountAsync(SqlConnection connection, TablePageQuery query, TableDataPage page, CancellationToken cancellationToken)
        {
            if (!page.HasMoreRows && (page.Rows.Count > 0 || page.Offset == 0))
            {
                // The last page: the total is exact without another query.
                page.TotalRows = page.Offset + page.Rows.Count;
                return;
            }

            bool filtered = query.Conditions.Count > 0 || !string.IsNullOrEmpty(query.SearchText);
            if (!filtered)
            {
                long? catalog = await CatalogCountAsync(connection, query.Table, cancellationToken).ConfigureAwait(false);
                long seen = page.Offset + page.Rows.Count + (page.HasMoreRows ? 1 : 0);
                page.TotalRows = catalog.HasValue ? Math.Max(catalog.Value, seen) : (long?)null;
                page.TotalRowsIsEstimate = catalog.HasValue;
                return;
            }

            var parameters = new List<SqlParameter>();
            string where = BuildWhere(query, parameters);
            string sql = "SELECT COUNT_BIG(*) FROM " + TableScriptGenerator.QuoteName(query.Table.Schema, query.Table.Name) + (where == null ? string.Empty : " WHERE " + where) + ";";
            using (SqlCommand command = connection.CreateCommand())
            {
                command.CommandText = sql;
                command.CommandTimeout = Math.Max(1, query.CountTimeoutSeconds);
                command.Parameters.AddRange(parameters.ToArray());
                try
                {
                    object result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                    page.TotalRows = Convert.ToInt64(result, CultureInfo.InvariantCulture);
                }
                catch (SqlException ex) when (ex.Number == -2)
                {
                    page.TotalRows = null;
                    page.CountNote = "Counting the matching rows took longer than " + query.CountTimeoutSeconds.ToString(CultureInfo.InvariantCulture) + " s; the total is not shown.";
                }
            }
        }

        private static async Task<long?> CatalogCountAsync(SqlConnection connection, TableSchemaInfo table, CancellationToken cancellationToken)
        {
            using (SqlCommand command = connection.CreateCommand())
            {
                command.CommandText = "SELECT SUM(p.rows) FROM sys.partitions AS p WHERE p.object_id = OBJECT_ID(@name) AND p.index_id IN (0, 1);";
                command.CommandTimeout = 30;
                command.Parameters.Add(new SqlParameter("@name", SqlDbType.NVarChar, 600) { Value = TableScriptGenerator.QuoteName(table.Schema, table.Name) });
                object result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                return result == null || result is DBNull ? (long?)null : Convert.ToInt64(result, CultureInfo.InvariantCulture);
            }
        }
    }
}
