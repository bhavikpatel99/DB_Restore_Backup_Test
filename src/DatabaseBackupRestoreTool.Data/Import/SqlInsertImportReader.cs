using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DatabaseBackupRestoreTool.Common.Models;
using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace DatabaseBackupRestoreTool.Data.Import
{
    /// <summary>
    /// SQL INSERT scripts: the INSERT ... VALUES statements of one table are parsed with the SQL Server parser and their
    /// literal values become records. <b>The script is never executed.</b> Other statements (UPDATE, DELETE, EXEC, ...)
    /// are ignored and listed. Values must be literals (numbers, strings, NULL, binary, DEFAULT, or CAST/CONVERT of a
    /// literal); anything else (GETDATE(), variables, subqueries) is reported as an invalid value, never evaluated.
    /// The script is parsed in memory, so its size is limited to <see cref="MaxFileBytes"/>.
    /// </summary>
    public sealed class SqlInsertImportReader : ImportRowReaderBase
    {
        public const long MaxFileBytes = 200L * 1024 * 1024;

        private static readonly HashSet<string> QuietlyIgnored = new HashSet<string>(StringComparer.Ordinal)
        {
            "SetIdentityInsertStatement", "PredicateSetStatement", "UseStatement", "PrintStatement", "BeginTransactionStatement",
            "CommitTransactionStatement", "RollbackTransactionStatement", "BeginEndBlockStatement", "GoToStatement", "SetOnOffStatement"
        };

        private readonly List<PendingRow> _rows = new List<PendingRow>();
        private readonly IList<TSqlParserToken> _tokens;
        private int _position = -1;

        public SqlInsertImportReader(ImportFileOptions options)
            : base(options)
        {
            var info = new FileInfo(options.FilePath);
            if (info.Length > MaxFileBytes)
            {
                throw new ImportFileException("The SQL script is larger than " + (MaxFileBytes / (1024 * 1024)) + " MB. Split it, or export the data as CSV for very large imports.");
            }

            Encoding encoding = CsvImportReader.ResolveEncoding(options.FilePath, options.EncodingName);
            EffectiveOptions.EncodingName = encoding.WebName;
            TSqlFragment fragment;
            IList<ParseError> errors;
            using (var reader = new StreamReader(options.FilePath, encoding, true))
            {
                fragment = new TSql170Parser(true).Parse(reader, out errors);
            }

            if (errors != null && errors.Count > 0)
            {
                ParseError first = errors[0];
                throw new ImportFileException("The SQL script has " + errors.Count + " syntax error(s); the first on line "
                                              + first.Line.ToString(CultureInfo.InvariantCulture) + ": " + first.Message);
            }

            _tokens = fragment.ScriptTokenStream;
            var inserts = new List<KeyValuePair<string, InsertSpecification>>();
            var tables = new List<string>();
            var ignored = new SortedDictionary<string, int>(StringComparer.Ordinal);
            var script = fragment as TSqlScript;
            IEnumerable<TSqlStatement> statements = script == null
                ? Enumerable.Empty<TSqlStatement>()
                : script.Batches.SelectMany(b => b.Statements);
            foreach (TSqlStatement statement in statements)
            {
                var insert = statement as InsertStatement;
                string table = insert == null ? null : TableName(insert.InsertSpecification);
                if (table != null && insert.InsertSpecification.InsertSource is ValuesInsertSource)
                {
                    if (!tables.Contains(table, StringComparer.OrdinalIgnoreCase))
                    {
                        tables.Add(table);
                    }

                    inserts.Add(new KeyValuePair<string, InsertSpecification>(table, insert.InsertSpecification));
                    continue;
                }

                string kind = statement.GetType().Name;
                if (!QuietlyIgnored.Contains(kind))
                {
                    string label = insert != null ? "INSERT (not VALUES)" : Describe(kind);
                    int count;
                    ignored.TryGetValue(label, out count);
                    ignored[label] = count + 1;
                }
            }

            Choices = tables;
            if (tables.Count == 0)
            {
                throw new ImportFileException("The script contains no INSERT ... VALUES statements.");
            }

            string selected = string.IsNullOrWhiteSpace(options.SqlSourceTable)
                ? tables[0]
                : tables.FirstOrDefault(t => string.Equals(t, options.SqlSourceTable.Trim(), StringComparison.OrdinalIgnoreCase));
            if (selected == null)
            {
                throw new ImportFileException("The script has no INSERT statements for '" + options.SqlSourceTable + "'. Tables: " + string.Join(", ", tables) + ".");
            }

            EffectiveOptions.SqlSourceTable = selected;
            if (ignored.Count > 0)
            {
                AddWarning(ignored.Values.Sum() + " statement(s) that are not INSERT ... VALUES were ignored (never executed): "
                           + string.Join(", ", ignored.Select(p => p.Key + (p.Value > 1 ? " ×" + p.Value.ToString(CultureInfo.InvariantCulture) : string.Empty))) + ".");
            }

            if (tables.Count > 1)
            {
                AddWarning("The script inserts into " + tables.Count + " tables; only the rows for " + selected + " are read. Choose another table under 'Source table'.");
            }

            var names = new List<string>();
            var nameIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (InsertSpecification insert in inserts.Where(i => string.Equals(i.Key, selected, StringComparison.OrdinalIgnoreCase)).Select(i => i.Value))
            {
                var source = (ValuesInsertSource)insert.InsertSource;
                int width = source.RowValues.Count == 0 ? 0 : source.RowValues.Max(r => r.ColumnValues.Count);
                var map = new int[width];
                for (int i = 0; i < width; i++)
                {
                    string name = insert.Columns.Count > 0
                        ? (i < insert.Columns.Count ? ColumnName(insert.Columns[i]) : "Column" + (i + 1).ToString(CultureInfo.InvariantCulture))
                        : "Column" + (i + 1).ToString(CultureInfo.InvariantCulture);
                    int index;
                    if (!nameIndex.TryGetValue(name, out index))
                    {
                        index = names.Count;
                        nameIndex[name] = index;
                        names.Add(name);
                    }

                    map[i] = index;
                }

                if (insert.Columns.Count == 0)
                {
                    AddWarning("Some INSERT statements have no column list: their values are matched to the table's columns by position.");
                }

                foreach (RowValue row in source.RowValues)
                {
                    _rows.Add(new PendingRow { Row = row, Map = map, ColumnCount = insert.Columns.Count });
                }
            }

            Columns = names.Select((n, i) => new ImportSourceColumn(i, n)).ToArray();
        }

        public override bool Read()
        {
            _position++;
            if (_position >= _rows.Count)
            {
                Values = null;
                return false;
            }

            PendingRow pending = _rows[_position];
            RowNumber = _position + 1;
            Location = "line " + pending.Row.StartLine.ToString(CultureInfo.InvariantCulture);
            Problem = pending.ColumnCount > 0 && pending.Row.ColumnValues.Count != pending.ColumnCount
                ? "The row has " + pending.Row.ColumnValues.Count + " values, but the INSERT names " + pending.ColumnCount + " columns."
                : null;
            var values = new object[Columns.Count];
            for (int i = 0; i < pending.Row.ColumnValues.Count && i < pending.Map.Length; i++)
            {
                values[pending.Map[i]] = ToValue(pending.Row.ColumnValues[i]);
            }

            Values = values;
            return true;
        }

        private static string TableName(InsertSpecification insert)
        {
            var named = insert.Target as NamedTableReference;
            if (named == null || named.SchemaObject == null || named.SchemaObject.BaseIdentifier == null)
            {
                return null;
            }

            string schema = named.SchemaObject.SchemaIdentifier == null ? null : named.SchemaObject.SchemaIdentifier.Value;
            return string.IsNullOrEmpty(schema) ? named.SchemaObject.BaseIdentifier.Value : schema + "." + named.SchemaObject.BaseIdentifier.Value;
        }

        private static string ColumnName(ColumnReferenceExpression column)
        {
            IList<Identifier> parts = column.MultiPartIdentifier == null ? null : column.MultiPartIdentifier.Identifiers;
            return parts == null || parts.Count == 0 ? "?" : parts[parts.Count - 1].Value;
        }

        private static string Describe(string statementType)
        {
            string name = statementType.EndsWith("Statement", StringComparison.Ordinal) ? statementType.Substring(0, statementType.Length - "Statement".Length) : statementType;
            var text = new StringBuilder();
            foreach (char c in name)
            {
                if (char.IsUpper(c) && text.Length > 0)
                {
                    text.Append(' ');
                }

                text.Append(char.ToUpperInvariant(c));
            }

            return text.ToString();
        }

        /// <summary>The literal value of an expression; an unsupported expression is returned as such, never evaluated.</summary>
        internal object ToValue(ScalarExpression expression)
        {
            switch (expression)
            {
                case NullLiteral _:
                    return null;
                case DefaultLiteral _:
                    return ImportSpecialValue.Default;
                case IntegerLiteral integer:
                    long whole;
                    if (long.TryParse(integer.Value, NumberStyles.None, CultureInfo.InvariantCulture, out whole))
                    {
                        return whole;
                    }

                    return decimal.Parse(integer.Value, NumberStyles.None, CultureInfo.InvariantCulture);
                case NumericLiteral numeric:
                    decimal number;
                    return decimal.TryParse(numeric.Value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out number)
                        ? (object)number
                        : double.Parse(numeric.Value, NumberStyles.Float, CultureInfo.InvariantCulture);
                case RealLiteral real:
                    return double.Parse(real.Value, NumberStyles.Float, CultureInfo.InvariantCulture);
                case MoneyLiteral money:
                    return decimal.Parse(money.Value.TrimStart('$', '£', '€', '¥'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
                case StringLiteral text:
                    return text.Value;
                case BinaryLiteral binary:
                    return ParseHex(binary.Value) ?? (object)ImportSpecialValue.Unsupported(binary.Value);
                case UnaryExpression unary when unary.UnaryExpressionType == UnaryExpressionType.Negative || unary.UnaryExpressionType == UnaryExpressionType.Positive:
                    object inner = ToValue(unary.Expression);
                    if (unary.UnaryExpressionType == UnaryExpressionType.Positive)
                    {
                        return inner;
                    }

                    if (inner is long l)
                    {
                        return -l;
                    }

                    if (inner is decimal d)
                    {
                        return -d;
                    }

                    if (inner is double f)
                    {
                        return -f;
                    }

                    return ImportSpecialValue.Unsupported(Text(expression));
                case ParenthesisExpression parenthesis:
                    return ToValue(parenthesis.Expression);
                case CastCall cast:
                    return Literal(cast.Parameter, expression);
                case ConvertCall convert when convert.Style == null:
                    return Literal(convert.Parameter, expression);
                case TryCastCall tryCast:
                    return Literal(tryCast.Parameter, expression);
                default:
                    return ImportSpecialValue.Unsupported(Text(expression));
            }
        }

        private object Literal(ScalarExpression parameter, ScalarExpression whole)
        {
            object value = ToValue(parameter);
            return value is ImportSpecialValue special && !special.IsDefault ? ImportSpecialValue.Unsupported(Text(whole)) : value;
        }

        private string Text(TSqlFragment fragment)
        {
            if (_tokens == null || fragment.FirstTokenIndex < 0)
            {
                return "?";
            }

            var text = new StringBuilder();
            for (int i = fragment.FirstTokenIndex; i <= fragment.LastTokenIndex && i < _tokens.Count && text.Length < 120; i++)
            {
                text.Append(_tokens[i].Text);
            }

            return text.Length > 100 ? text.ToString(0, 100) + "..." : text.ToString();
        }

        private static byte[] ParseHex(string literal)
        {
            string hex = literal.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? literal.Substring(2) : literal;
            if (hex.Length % 2 == 1)
            {
                hex = "0" + hex;
            }

            var bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                if (!byte.TryParse(hex.Substring(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out bytes[i]))
                {
                    return null;
                }
            }

            return bytes;
        }

        private sealed class PendingRow
        {
            public RowValue Row { get; set; }

            public int[] Map { get; set; }

            public int ColumnCount { get; set; }
        }
    }
}
