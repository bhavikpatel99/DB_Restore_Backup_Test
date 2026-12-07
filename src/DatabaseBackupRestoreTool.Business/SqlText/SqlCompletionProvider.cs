using System;
using System.Collections.Generic;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.SqlText
{
    public enum SqlCompletionKind
    {
        Column,
        Variable,
        Table,
        View,
        Procedure,
        Function,
        Synonym,
        Schema,
        Keyword
    }

    public sealed class SqlCompletionItem
    {
        public SqlCompletionItem(string insertText, SqlCompletionKind kind, string detail)
        {
            InsertText = insertText;
            Kind = kind;
            Detail = detail ?? string.Empty;
        }

        /// <summary>The text that replaces the word being typed (quoted with [] when the name needs it).</summary>
        public string InsertText { get; }

        public SqlCompletionKind Kind { get; }

        /// <summary>Where the item comes from, for example the table of a column or the schema of a table.</summary>
        public string Detail { get; }

        public override string ToString()
        {
            return InsertText;
        }
    }

    public sealed class SqlCompletionResult
    {
        public static readonly SqlCompletionResult None = new SqlCompletionResult(0, 0, new SqlCompletionItem[0]);

        public SqlCompletionResult(int replaceStart, int replaceLength, IList<SqlCompletionItem> items)
        {
            ReplaceStart = replaceStart;
            ReplaceLength = replaceLength;
            Items = items;
        }

        /// <summary>Start of the word being typed (the text that an accepted item replaces).</summary>
        public int ReplaceStart { get; }

        public int ReplaceLength { get; }

        public IList<SqlCompletionItem> Items { get; }
    }

    /// <summary>
    /// Basic code completion: keywords, schemas, objects, columns of the tables the current batch refers to, and
    /// variables. After "schema." it offers that schema's objects; after "table." or "alias." that table's columns.
    /// Inside strings and comments it offers nothing. Works on the text only (no connection): the names come from a
    /// <see cref="SqlCompletionCatalog"/> read once per database.
    /// </summary>
    public static class SqlCompletionProvider
    {
        public const int MaxItems = 200;

        private static readonly HashSet<string> TableIntroducers = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "FROM", "JOIN", "UPDATE", "INTO", "APPLY", ",", "MERGE", "USING", "DELETE", "TABLE"
        };

        public static SqlCompletionResult GetCompletions(string text, int caret, SqlCompletionCatalog catalog)
        {
            text = text ?? string.Empty;
            catalog = catalog ?? SqlCompletionCatalog.Empty;
            caret = Math.Max(0, Math.Min(caret, text.Length));
            SqlTextRange batch = SqlEditing.CurrentBatch(text, caret);
            string batchText = text.Substring(batch.Start, batch.Length);
            int local = caret - batch.Start;
            List<SqlToken> tokens = SqlLexer.Tokenize(batchText);
            if (IsInsideStringOrComment(tokens, batchText, local))
            {
                return SqlCompletionResult.None;
            }

            // The word being typed.
            int wordStart = local;
            while (wordStart > 0 && (SqlLexer.IsIdentifierPart(batchText[wordStart - 1]) || batchText[wordStart - 1] == '['))
            {
                wordStart--;
                if (batchText[wordStart] == '[')
                {
                    break;
                }
            }

            string prefix = batchText.Substring(wordStart, local - wordStart);
            string match = prefix.TrimStart('[');
            var items = new List<SqlCompletionItem>();
            if (match.StartsWith("@", StringComparison.Ordinal) || (wordStart > 0 && batchText[wordStart - 1] == '@'))
            {
                if (!match.StartsWith("@", StringComparison.Ordinal))
                {
                    wordStart--;
                    match = "@" + match;
                    prefix = "@" + prefix;
                }

                AddVariables(items, tokens, batchText, match, local);
                return Result(batch.Start + wordStart, prefix.Length, items);
            }

            List<string> qualifier = Qualifier(batchText, wordStart);
            List<TableReference> references = FindTableReferences(tokens, batchText, catalog);
            if (qualifier != null)
            {
                AddQualified(items, qualifier, references, catalog, match);
                return Result(batch.Start + wordStart, prefix.Length, items);
            }

            var seenColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (TableReference reference in references)
            {
                foreach (string column in reference.Object.Columns)
                {
                    if (Matches(column, match) && seenColumns.Add(column))
                    {
                        items.Add(new SqlCompletionItem(Quote(column), SqlCompletionKind.Column, reference.Object.Schema + "." + reference.Object.Name));
                    }
                }
            }

            AddVariables(items, tokens, batchText, match, local);
            foreach (SqlCatalogObject item in catalog.Objects.OrderBy(o => o.Name, StringComparer.OrdinalIgnoreCase))
            {
                if (Matches(item.Name, match))
                {
                    items.Add(new SqlCompletionItem(Quote(item.Name), KindOf(item.Kind), item.Schema));
                }
            }

            foreach (string schema in catalog.Schemas.OrderBy(s => s, StringComparer.OrdinalIgnoreCase))
            {
                if (Matches(schema, match))
                {
                    items.Add(new SqlCompletionItem(Quote(schema), SqlCompletionKind.Schema, "schema"));
                }
            }

            if (!prefix.StartsWith("[", StringComparison.Ordinal))
            {
                foreach (string keyword in SqlKeywords.CompletionKeywords)
                {
                    if (Matches(keyword, match))
                    {
                        items.Add(new SqlCompletionItem(keyword, SqlCompletionKind.Keyword, "keyword"));
                    }
                }
            }

            return Result(batch.Start + wordStart, prefix.Length, items);
        }

        /// <summary>Puts a name in [] when it is not a regular identifier or is a reserved keyword.</summary>
        public static string Quote(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return "[]";
            }

            bool regular = SqlLexer.IsIdentifierStart(name[0]) && name[0] != '#' && !SqlKeywords.IsReserved(name);
            for (int i = 1; regular && i < name.Length; i++)
            {
                regular = char.IsLetterOrDigit(name[i]) || name[i] == '_' || name[i] == '#' || name[i] == '$';
            }

            return regular ? name : "[" + name.Replace("]", "]]") + "]";
        }

        private static SqlCompletionResult Result(int start, int length, List<SqlCompletionItem> items)
        {
            if (items.Count > MaxItems)
            {
                items.RemoveRange(MaxItems, items.Count - MaxItems);
            }

            return new SqlCompletionResult(start, length, items);
        }

        private static bool Matches(string name, string prefix)
        {
            return name != null && (prefix.Length == 0 || name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsInsideStringOrComment(List<SqlToken> tokens, string text, int caret)
        {
            foreach (SqlToken token in tokens)
            {
                if (token.Start >= caret)
                {
                    break;
                }

                if (caret > token.End || (caret == token.End && token.Kind != SqlTokenKind.LineComment && !IsUnterminated(token, text)))
                {
                    continue;
                }

                if (token.Kind == SqlTokenKind.LineComment || token.Kind == SqlTokenKind.BlockComment || token.Kind == SqlTokenKind.String)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsUnterminated(SqlToken token, string text)
        {
            string value = token.TextOf(text);
            switch (token.Kind)
            {
                case SqlTokenKind.String:
                {
                    int i = value.IndexOf('\'') + 1;
                    while (i < value.Length)
                    {
                        if (value[i] == '\'')
                        {
                            if (i + 1 < value.Length && value[i + 1] == '\'')
                            {
                                i += 2;
                                continue;
                            }

                            return false;
                        }

                        i++;
                    }

                    return true;
                }

                case SqlTokenKind.BlockComment:
                    return !value.EndsWith("*/", StringComparison.Ordinal) || value.Length < 4;
                default:
                    return false;
            }
        }

        /// <summary>The name parts before "." at <paramref name="wordStart"/> ("dbo." gives [dbo]; "dbo.T." gives [dbo, T]).</summary>
        private static List<string> Qualifier(string text, int wordStart)
        {
            if (wordStart == 0 || text[wordStart - 1] != '.')
            {
                return null;
            }

            var parts = new List<string>();
            int position = wordStart - 1;
            while (position >= 0 && text[position] == '.' && parts.Count < 3)
            {
                int end = position;
                int start;
                if (end > 0 && text[end - 1] == ']')
                {
                    start = text.LastIndexOf('[', end - 1);
                    if (start < 0)
                    {
                        break;
                    }

                    parts.Insert(0, text.Substring(start + 1, end - start - 2).Replace("]]", "]"));
                }
                else
                {
                    start = end;
                    while (start > 0 && SqlLexer.IsIdentifierPart(text[start - 1]))
                    {
                        start--;
                    }

                    if (start == end)
                    {
                        break;
                    }

                    parts.Insert(0, text.Substring(start, end - start));
                }

                position = start - 1;
            }

            return parts.Count == 0 ? null : parts;
        }

        private static void AddQualified(List<SqlCompletionItem> items, List<string> qualifier, List<TableReference> references, SqlCompletionCatalog catalog, string match)
        {
            string last = qualifier[qualifier.Count - 1];
            SqlCatalogObject table = null;
            if (qualifier.Count >= 2)
            {
                table = Find(catalog, qualifier[qualifier.Count - 2], last);
            }
            else
            {
                TableReference reference = references.FirstOrDefault(r => string.Equals(r.Alias, last, StringComparison.OrdinalIgnoreCase))
                    ?? references.FirstOrDefault(r => r.Alias == null && string.Equals(r.Object.Name, last, StringComparison.OrdinalIgnoreCase));
                table = reference?.Object;
            }

            if (table != null)
            {
                foreach (string column in table.Columns)
                {
                    if (Matches(column, match))
                    {
                        items.Add(new SqlCompletionItem(Quote(column), SqlCompletionKind.Column, table.Schema + "." + table.Name));
                    }
                }

                return;
            }

            if (qualifier.Count == 1)
            {
                // A schema: its objects. A table without an alias that is not in the batch: its columns.
                foreach (SqlCatalogObject item in catalog.Objects.Where(o => string.Equals(o.Schema, last, StringComparison.OrdinalIgnoreCase)).OrderBy(o => o.Name, StringComparer.OrdinalIgnoreCase))
                {
                    if (Matches(item.Name, match))
                    {
                        items.Add(new SqlCompletionItem(Quote(item.Name), KindOf(item.Kind), item.Schema));
                    }
                }

                if (items.Count == 0)
                {
                    SqlCatalogObject single = Find(catalog, null, last);
                    if (single != null)
                    {
                        foreach (string column in single.Columns.Where(c => Matches(c, match)))
                        {
                            items.Add(new SqlCompletionItem(Quote(column), SqlCompletionKind.Column, single.Schema + "." + single.Name));
                        }
                    }
                }
            }
        }

        private static void AddVariables(List<SqlCompletionItem> items, List<SqlToken> tokens, string text, string match, int caret)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (SqlToken token in tokens)
            {
                if (token.Kind != SqlTokenKind.Variable || (token.Start <= caret && token.End >= caret))
                {
                    continue;
                }

                string name = token.TextOf(text);
                if (name.StartsWith("@@", StringComparison.Ordinal) || name.Length < 2)
                {
                    continue;
                }

                if (Matches(name, match.Length == 0 ? string.Empty : (match.StartsWith("@", StringComparison.Ordinal) ? match : "@" + match)) && seen.Add(name))
                {
                    items.Add(new SqlCompletionItem(name, SqlCompletionKind.Variable, "variable"));
                }
            }
        }

        private sealed class TableReference
        {
            public SqlCatalogObject Object;
            public string Alias;
        }

        /// <summary>Tables and views named after FROM, JOIN, UPDATE, INTO, APPLY, MERGE, USING or a comma, with their aliases.</summary>
        private static List<TableReference> FindTableReferences(List<SqlToken> tokens, string text, SqlCompletionCatalog catalog)
        {
            var references = new List<TableReference>();
            if (catalog.Objects.Count == 0)
            {
                return references;
            }

            List<SqlToken> significant = SqlLexer.Significant(tokens);
            for (int i = 1; i < significant.Count; i++)
            {
                if (!TableIntroducers.Contains(significant[i - 1].TextOf(text)))
                {
                    continue;
                }

                var parts = new List<string>();
                int j = i;
                while (j < significant.Count && IsNamePart(significant[j]))
                {
                    parts.Add(Unquote(significant[j].TextOf(text)));
                    if (j + 1 < significant.Count && significant[j + 1].TextOf(text) == ".")
                    {
                        j += 2;
                        continue;
                    }

                    j++;
                    break;
                }

                if (parts.Count == 0)
                {
                    continue;
                }

                SqlCatalogObject item = Find(catalog, parts.Count >= 2 ? parts[parts.Count - 2] : null, parts[parts.Count - 1]);
                if (item == null || item.Columns.Count == 0)
                {
                    continue;
                }

                string alias = null;
                if (j < significant.Count && string.Equals(significant[j].TextOf(text), "AS", StringComparison.OrdinalIgnoreCase))
                {
                    j++;
                }

                if (j < significant.Count && (significant[j].Kind == SqlTokenKind.Identifier || significant[j].Kind == SqlTokenKind.QuotedIdentifier))
                {
                    alias = Unquote(significant[j].TextOf(text));
                }

                references.Add(new TableReference { Object = item, Alias = alias });
            }

            return references;
        }

        private static bool IsNamePart(SqlToken token)
        {
            return token.Kind == SqlTokenKind.Identifier || token.Kind == SqlTokenKind.QuotedIdentifier || token.Kind == SqlTokenKind.DataType || token.Kind == SqlTokenKind.Function;
        }

        private static string Unquote(string name)
        {
            if (name.Length >= 2 && name[0] == '[' && name[name.Length - 1] == ']')
            {
                return name.Substring(1, name.Length - 2).Replace("]]", "]");
            }

            if (name.Length >= 2 && name[0] == '"' && name[name.Length - 1] == '"')
            {
                return name.Substring(1, name.Length - 2).Replace("\"\"", "\"");
            }

            return name;
        }

        private static SqlCatalogObject Find(SqlCompletionCatalog catalog, string schema, string name)
        {
            IEnumerable<SqlCatalogObject> candidates = catalog.Objects.Where(o => string.Equals(o.Name, name, StringComparison.OrdinalIgnoreCase));
            if (schema != null)
            {
                return candidates.FirstOrDefault(o => string.Equals(o.Schema, schema, StringComparison.OrdinalIgnoreCase));
            }

            List<SqlCatalogObject> list = candidates.ToList();
            return list.FirstOrDefault(o => string.Equals(o.Schema, "dbo", StringComparison.OrdinalIgnoreCase)) ?? list.FirstOrDefault();
        }

        private static SqlCompletionKind KindOf(SqlCatalogObjectKind kind)
        {
            switch (kind)
            {
                case SqlCatalogObjectKind.View:
                    return SqlCompletionKind.View;
                case SqlCatalogObjectKind.Procedure:
                    return SqlCompletionKind.Procedure;
                case SqlCatalogObjectKind.Function:
                case SqlCatalogObjectKind.TableFunction:
                    return SqlCompletionKind.Function;
                case SqlCatalogObjectKind.Synonym:
                    return SqlCompletionKind.Synonym;
                default:
                    return SqlCompletionKind.Table;
            }
        }
    }
}
