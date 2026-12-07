using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.Schema;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Data.Export
{
    /// <summary>A filter condition with its value already converted to the column's .NET type.</summary>
    public sealed class ExportCondition
    {
        public TableColumnInfo Column { get; set; }

        public ExportFilterOperator Operator { get; set; }

        /// <summary>Typed value, or the text of a LIKE operator.</summary>
        public object Value { get; set; }

        /// <summary>Typed upper bound of Between.</summary>
        public object Value2 { get; set; }
    }

    public sealed class ExportOrder
    {
        public TableColumnInfo Column { get; set; }

        public bool Descending { get; set; }
    }

    /// <summary>What to read from one table.</summary>
    public sealed class ExportQuery
    {
        public TableSchemaInfo Table { get; set; }

        /// <summary>The columns to read, in output order.</summary>
        public IReadOnlyList<TableColumnInfo> Columns { get; set; } = new TableColumnInfo[0];

        public IReadOnlyList<ExportCondition> Conditions { get; set; } = new ExportCondition[0];

        public bool MatchAll { get; set; } = true;

        public IReadOnlyList<ExportOrder> Order { get; set; } = new ExportOrder[0];

        /// <summary>
        /// True for SQL scripts: hierarchyid, geography and geometry are read as binary (inserted back as 0x...).
        /// False: they are read as text (ToString: hierarchy path or well-known text).
        /// </summary>
        public bool ClrTypesAsBinary { get; set; }

        public int CommandTimeoutSeconds { get; set; } = 300;
    }

    /// <summary>
    /// Builds the SELECT of an export: column list, WHERE and ORDER BY. Table and column names come from the SQL Server
    /// catalog and are quoted; every filter value is a typed parameter (LIKE patterns have their wildcards escaped).
    /// </summary>
    public static class ExportQueryBuilder
    {
        private static readonly HashSet<string> NoCompare = new HashSet<string>(StringComparer.Ordinal)
        {
            "text", "ntext", "image", "xml", "geography", "geometry", "hierarchyid", "sql_variant"
        };

        private static readonly HashSet<string> NoSort = new HashSet<string>(StringComparer.Ordinal)
        {
            "text", "ntext", "image", "xml", "geography", "geometry"
        };

        private static readonly HashSet<string> LikeTypes = new HashSet<string>(StringComparer.Ordinal)
        {
            "char", "varchar", "nchar", "nvarchar", "text", "ntext"
        };

        public static bool IsClrType(string typeName)
        {
            return typeName == "hierarchyid" || typeName == "geography" || typeName == "geometry";
        }

        /// <summary>True when = &lt; &gt; and Between work on the column.</summary>
        public static bool CanCompare(TableColumnInfo column)
        {
            return !NoCompare.Contains(column.TypeName);
        }

        public static bool CanUseLike(TableColumnInfo column)
        {
            return LikeTypes.Contains(column.TypeName);
        }

        public static bool CanSort(TableColumnInfo column)
        {
            return !NoSort.Contains(column.TypeName);
        }

        /// <summary>The SELECT text and its parameters. <paramref name="top"/> limits the rows (preview), or null.</summary>
        public static string Build(ExportQuery query, int? top, IList<SqlParameter> parameters)
        {
            Guard.NotNull(query, nameof(query));
            Guard.NotNull(parameters, nameof(parameters));
            if (query.Columns.Count == 0)
            {
                throw new ArgumentException("Select at least one column.");
            }

            var sql = new StringBuilder("SELECT ");
            if (top.HasValue)
            {
                sql.Append("TOP (").Append(Math.Max(0, top.Value).ToString(CultureInfo.InvariantCulture)).Append(") ");
            }

            sql.Append(string.Join(", ", query.Columns.Select(c => SelectExpression(c, query.ClrTypesAsBinary))));
            sql.Append(" FROM ").Append(TableScriptGenerator.QuoteName(query.Table.Schema, query.Table.Name));
            AppendWhere(sql, query, parameters);
            if (query.Order.Count > 0)
            {
                sql.Append(" ORDER BY ").Append(string.Join(", ", query.Order.Select(o => TableScriptGenerator.QuoteName(o.Column.Name) + (o.Descending ? " DESC" : " ASC"))));
            }

            return sql.Append(';').ToString();
        }

        /// <summary>SELECT COUNT_BIG(*) with the same filter.</summary>
        public static string BuildCount(ExportQuery query, IList<SqlParameter> parameters)
        {
            var sql = new StringBuilder("SELECT COUNT_BIG(*) FROM ").Append(TableScriptGenerator.QuoteName(query.Table.Schema, query.Table.Name));
            AppendWhere(sql, query, parameters);
            return sql.Append(';').ToString();
        }

        /// <summary>LIKE pattern text with %, _, [ and the escape character itself escaped (ESCAPE N'\').</summary>
        public static string EscapeLike(string text)
        {
            return (text ?? string.Empty).Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[");
        }

        private static string SelectExpression(TableColumnInfo column, bool clrAsBinary)
        {
            string name = TableScriptGenerator.QuoteName(column.Name);
            if (!IsClrType(column.TypeName))
            {
                return name;
            }

            return (clrAsBinary ? "CONVERT(varbinary(max), " + name + ")" : "CONVERT(nvarchar(max), " + name + ".ToString())") + " AS " + name;
        }

        private static void AppendWhere(StringBuilder sql, ExportQuery query, IList<SqlParameter> parameters)
        {
            if (query.Conditions.Count == 0)
            {
                return;
            }

            var parts = new List<string>();
            foreach (ExportCondition condition in query.Conditions)
            {
                parts.Add(Condition(condition, parameters));
            }

            sql.Append(" WHERE ").Append(string.Join(query.MatchAll ? " AND " : " OR ", parts));
        }

        /// <summary>
        /// The conditions joined with AND (or OR) inside parentheses, values added to <paramref name="parameters"/>;
        /// null when there are no conditions. Used by the Database Explorer to combine filters with its search.
        /// </summary>
        public static string BuildPredicate(IReadOnlyList<ExportCondition> conditions, bool matchAll, IList<SqlParameter> parameters)
        {
            Guard.NotNull(parameters, nameof(parameters));
            if (conditions == null || conditions.Count == 0)
            {
                return null;
            }

            return "(" + string.Join(matchAll ? " AND " : " OR ", conditions.Select(c => Condition(c, parameters))) + ")";
        }

        /// <summary>
        /// A parameter typed like the column for a value written to it or compared with it (xml included); returns the
        /// parameter name. Throws for types that take no value (text, ntext, image, sql_variant, CLR types).
        /// </summary>
        public static string ValueParameter(TableColumnInfo column, object value, IList<SqlParameter> parameters)
        {
            Guard.NotNull(column, nameof(column));
            Guard.NotNull(parameters, nameof(parameters));
            if (column.TypeName == "xml")
            {
                var parameter = new SqlParameter(NextName(parameters), SqlDbType.Xml) { Value = value ?? DBNull.Value };
                parameters.Add(parameter);
                return parameter.ParameterName;
            }

            return Typed(column, value, parameters);
        }

        private static string Condition(ExportCondition condition, IList<SqlParameter> parameters)
        {
            TableColumnInfo column = condition.Column;
            string name = TableScriptGenerator.QuoteName(column.Name);
            switch (condition.Operator)
            {
                case ExportFilterOperator.IsNull:
                    return "(" + name + " IS NULL)";
                case ExportFilterOperator.IsNotNull:
                    return "(" + name + " IS NOT NULL)";
                case ExportFilterOperator.Contains:
                    return "(" + name + " LIKE " + Like(column, "%" + EscapeLike(Convert.ToString(condition.Value, CultureInfo.InvariantCulture)) + "%", parameters) + " ESCAPE N'\\')";
                case ExportFilterOperator.NotContains:
                    return "(" + name + " NOT LIKE " + Like(column, "%" + EscapeLike(Convert.ToString(condition.Value, CultureInfo.InvariantCulture)) + "%", parameters) + " ESCAPE N'\\')";
                case ExportFilterOperator.StartsWith:
                    return "(" + name + " LIKE " + Like(column, EscapeLike(Convert.ToString(condition.Value, CultureInfo.InvariantCulture)) + "%", parameters) + " ESCAPE N'\\')";
                case ExportFilterOperator.EndsWith:
                    return "(" + name + " LIKE " + Like(column, "%" + EscapeLike(Convert.ToString(condition.Value, CultureInfo.InvariantCulture)), parameters) + " ESCAPE N'\\')";
                case ExportFilterOperator.Between:
                    return "(" + name + " BETWEEN " + Typed(column, condition.Value, parameters) + " AND " + Typed(column, condition.Value2, parameters) + ")";
                default:
                    return "(" + name + " " + Comparison(condition.Operator) + " " + Typed(column, condition.Value, parameters) + ")";
            }
        }

        private static string Comparison(ExportFilterOperator op)
        {
            switch (op)
            {
                case ExportFilterOperator.EqualTo:
                    return "=";
                case ExportFilterOperator.NotEqualTo:
                    return "<>";
                case ExportFilterOperator.GreaterThan:
                    return ">";
                case ExportFilterOperator.GreaterThanOrEqualTo:
                    return ">=";
                case ExportFilterOperator.LessThan:
                    return "<";
                case ExportFilterOperator.LessThanOrEqualTo:
                    return "<=";
                default:
                    throw new ArgumentOutOfRangeException(nameof(op));
            }
        }

        private static string Like(TableColumnInfo column, string pattern, IList<SqlParameter> parameters)
        {
            bool unicode = column.TypeName == "nchar" || column.TypeName == "nvarchar" || column.TypeName == "ntext";
            var parameter = new SqlParameter(NextName(parameters), unicode ? SqlDbType.NVarChar : SqlDbType.VarChar, -1) { Value = pattern };
            parameters.Add(parameter);
            return parameter.ParameterName;
        }

        private static string Typed(TableColumnInfo column, object value, IList<SqlParameter> parameters)
        {
            var parameter = new SqlParameter { ParameterName = NextName(parameters), Value = value ?? DBNull.Value };
            switch (column.TypeName)
            {
                case "bigint":
                    parameter.SqlDbType = SqlDbType.BigInt;
                    break;
                case "int":
                    parameter.SqlDbType = SqlDbType.Int;
                    break;
                case "smallint":
                    parameter.SqlDbType = SqlDbType.SmallInt;
                    break;
                case "tinyint":
                    parameter.SqlDbType = SqlDbType.TinyInt;
                    break;
                case "bit":
                    parameter.SqlDbType = SqlDbType.Bit;
                    break;
                case "decimal":
                case "numeric":
                    parameter.SqlDbType = SqlDbType.Decimal;
                    parameter.Precision = (byte)Math.Max(1, Math.Min(38, column.Precision));
                    parameter.Scale = (byte)Math.Max(0, Math.Min(38, column.Scale));
                    break;
                case "money":
                    parameter.SqlDbType = SqlDbType.Money;
                    break;
                case "smallmoney":
                    parameter.SqlDbType = SqlDbType.SmallMoney;
                    break;
                case "float":
                    parameter.SqlDbType = SqlDbType.Float;
                    break;
                case "real":
                    parameter.SqlDbType = SqlDbType.Real;
                    break;
                case "date":
                    parameter.SqlDbType = SqlDbType.Date;
                    break;
                case "datetime":
                    parameter.SqlDbType = SqlDbType.DateTime;
                    break;
                case "smalldatetime":
                    parameter.SqlDbType = SqlDbType.SmallDateTime;
                    break;
                case "datetime2":
                    parameter.SqlDbType = SqlDbType.DateTime2;
                    parameter.Scale = (byte)Math.Max(0, Math.Min(7, column.Scale));
                    break;
                case "datetimeoffset":
                    parameter.SqlDbType = SqlDbType.DateTimeOffset;
                    parameter.Scale = (byte)Math.Max(0, Math.Min(7, column.Scale));
                    break;
                case "time":
                    parameter.SqlDbType = SqlDbType.Time;
                    parameter.Scale = (byte)Math.Max(0, Math.Min(7, column.Scale));
                    break;
                case "uniqueidentifier":
                    parameter.SqlDbType = SqlDbType.UniqueIdentifier;
                    break;
                case "char":
                case "varchar":
                    parameter.SqlDbType = SqlDbType.VarChar;
                    parameter.Size = Size(column, value);
                    break;
                case "nchar":
                case "nvarchar":
                    parameter.SqlDbType = SqlDbType.NVarChar;
                    parameter.Size = Size(column, value);
                    break;
                case "binary":
                case "varbinary":
                case "timestamp":
                case "rowversion":
                    parameter.SqlDbType = SqlDbType.VarBinary;
                    parameter.Size = -1;
                    break;
                default:
                    throw new ArgumentException("The column " + column.Name + " (" + column.TypeName + ") cannot be compared with a value.");
            }

            parameters.Add(parameter);
            return parameter.ParameterName;
        }

        /// <summary>Never shorter than the value: a parameter size smaller than the value would cut it silently.</summary>
        private static int Size(TableColumnInfo column, object value)
        {
            int length = value is string ? ((string)value).Length : 0;
            if (column.MaxLength < 0 || length > 4000)
            {
                return -1;
            }

            return Math.Max(Math.Max(1, column.MaxLength), length);
        }

        private static string NextName(IList<SqlParameter> parameters)
        {
            return "@p" + parameters.Count.ToString(CultureInfo.InvariantCulture);
        }
    }
}
