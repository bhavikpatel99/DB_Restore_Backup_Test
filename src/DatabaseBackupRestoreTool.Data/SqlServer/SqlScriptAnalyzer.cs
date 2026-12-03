using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DatabaseBackupRestoreTool.Common.Models;
using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace DatabaseBackupRestoreTool.Data.SqlServer
{
    /// <summary>Splits scripts into batches and validates them before execution.</summary>
    public interface ISqlScriptAnalyzer
    {
        /// <param name="text">Script content.</param>
        /// <param name="serverMajorVersion">Major version of the target server (16 = SQL Server 2022), used to pick
        /// the parser. Null uses the newest parser.</param>
        SqlScriptAnalysis Analyze(string text, int? serverMajorVersion);
    }

    /// <summary>
    /// Uses the SQL Server parser (Microsoft.SqlServer.TransactSql.ScriptDom), not a regular expression:
    /// <list type="bullet">
    /// <item>GO separates batches only when it stands on its own line (optionally followed by a repeat count and a
    /// comment), exactly as in sqlcmd and SSMS. A "GO" inside a string, a comment, an identifier or in the middle of a
    /// line is not a separator.</item>
    /// <item>Each batch is parsed to report syntax errors, statements that destroy data or objects, SQLCMD commands
    /// and changes of the database context, with the line number in the script file.</item>
    /// </list>
    /// Analysis never executes anything.
    /// </summary>
    public sealed class SqlScriptAnalyzer : ISqlScriptAnalyzer
    {
        /// <summary>Scripts larger than this are split but not parsed statement by statement.</summary>
        public const int MaxAnalyzedChars = 8 * 1024 * 1024;

        /// <summary>Highest accepted "GO n" repeat count.</summary>
        public const int MaxRepeatCount = 10000;

        private const int MaxIssuesPerKind = 50;
        private const int MaxStatementPreview = 120;
        private static readonly Regex Whitespace = new Regex(@"\s+", RegexOptions.Compiled);

        public SqlScriptAnalysis Analyze(string text, int? serverMajorVersion)
        {
            text = text ?? string.Empty;
            var issues = new List<SqlScriptIssue>();
            var lines = new LineIndex(text);
            TSqlParser parser = CreateParser(serverMajorVersion);

            List<SqlBatch> batches = Split(text, parser, lines, issues);
            if (batches.Count == 0)
            {
                issues.Add(new SqlScriptIssue
                {
                    Kind = SqlScriptIssueKind.Empty,
                    Severity = SqlScriptIssueSeverity.Warning,
                    Message = "The script contains no executable statements."
                });
            }
            else if (text.Length > MaxAnalyzedChars)
            {
                issues.Add(new SqlScriptIssue
                {
                    Kind = SqlScriptIssueKind.NotAnalyzed,
                    Severity = SqlScriptIssueSeverity.Information,
                    Message = string.Format(CultureInfo.InvariantCulture,
                        "The script is larger than {0} MB, so its statements were not validated before execution.", MaxAnalyzedChars / (1024 * 1024))
                });
            }

            var objects = new List<ScriptObjectChange>();
            if (batches.Count > 0 && text.Length <= MaxAnalyzedChars)
            {
                foreach (SqlBatch batch in batches)
                {
                    AnalyzeBatch(batch, parser, issues, objects);
                }
            }

            return new SqlScriptAnalysis
            {
                Batches = batches,
                Issues = Limit(issues),
                Objects = objects,
                ParserName = DescribeParser(parser)
            };
        }

        // ------------------------------------------------------------------ batch splitting

        private static List<SqlBatch> Split(string text, TSqlParser parser, LineIndex lines, List<SqlScriptIssue> issues)
        {
            IList<ParseError> lexicalErrors;
            IList<TSqlParserToken> tokens;
            using (var reader = new StringReader(text))
            {
                tokens = parser.GetTokenStream(reader, out lexicalErrors);
            }

            if (lexicalErrors != null)
            {
                foreach (ParseError error in lexicalErrors)
                {
                    issues.Add(new SqlScriptIssue
                    {
                        Kind = SqlScriptIssueKind.Lexical,
                        Severity = SqlScriptIssueSeverity.Error,
                        Line = error.Line,
                        Message = error.Message
                    });
                }
            }

            var batches = new List<SqlBatch>();
            int batchStart = 0;
            bool hasContent = false;
            int i = 0;
            while (i < tokens.Count)
            {
                TSqlParserToken token = tokens[i];
                if (token.TokenType == TSqlTokenType.Go && IsFirstOnLine(text, token.Offset))
                {
                    int lineStart = LineStart(text, token.Offset);
                    int repeat;
                    int nextBatchStart;
                    int lastIndex = ReadSeparatorLine(text, tokens, i, lines, issues, out repeat, out nextBatchStart);
                    if (hasContent)
                    {
                        AddBatch(batches, text, lines, batchStart, lineStart, repeat);
                    }

                    batchStart = nextBatchStart;
                    hasContent = false;
                    i = lastIndex + 1;
                    continue;
                }

                if (token.TokenType == TSqlTokenType.Colon && IsFirstOnLine(text, token.Offset))
                {
                    string command = i + 1 < tokens.Count ? tokens[i + 1].Text : string.Empty;
                    issues.Add(new SqlScriptIssue
                    {
                        Kind = SqlScriptIssueKind.SqlCmdCommand,
                        Severity = SqlScriptIssueSeverity.Error,
                        Line = lines.LineOf(token.Offset),
                        Message = "SQLCMD command ':" + command + "' is not supported. Scripts run as plain T-SQL (as in SSMS without SQLCMD mode)."
                    });
                }

                if (IsContent(token))
                {
                    hasContent = true;
                }

                i++;
            }

            if (hasContent && batchStart < text.Length)
            {
                AddBatch(batches, text, lines, batchStart, text.Length, 1);
            }

            return batches;
        }

        /// <summary>
        /// Reads "GO [count] [-- comment]" up to the end of the line. Returns the index of the last token of the
        /// separator line and the offset where the next batch starts.
        /// </summary>
        private static int ReadSeparatorLine(string text, IList<TSqlParserToken> tokens, int goIndex, LineIndex lines, List<SqlScriptIssue> issues,
            out int repeat, out int nextBatchStart)
        {
            repeat = 1;
            nextBatchStart = text.Length;
            int line = lines.LineOf(tokens[goIndex].Offset);
            bool invalid = false;
            int j = goIndex + 1;
            for (; j < tokens.Count; j++)
            {
                TSqlParserToken token = tokens[j];
                if (token.TokenType == TSqlTokenType.EndOfFile)
                {
                    return j;
                }

                if (token.TokenType == TSqlTokenType.WhiteSpace)
                {
                    int newline = token.Text.IndexOf('\n');
                    if (newline >= 0)
                    {
                        nextBatchStart = token.Offset + newline + 1;
                        return j;
                    }

                    continue;
                }

                if (token.TokenType == TSqlTokenType.MultilineComment)
                {
                    if (token.Text.IndexOf('\n') >= 0)
                    {
                        // A block comment that starts on the GO line and continues: the next batch starts after it.
                        nextBatchStart = token.Offset + token.Text.Length;
                        return j;
                    }

                    continue;
                }

                if (token.TokenType == TSqlTokenType.SingleLineComment)
                {
                    continue;
                }

                if (token.TokenType == TSqlTokenType.Integer && repeat == 1 && !invalid)
                {
                    int count;
                    if (int.TryParse(token.Text, NumberStyles.None, CultureInfo.InvariantCulture, out count) && count >= 1 && count <= MaxRepeatCount)
                    {
                        repeat = count;
                        continue;
                    }

                    issues.Add(new SqlScriptIssue
                    {
                        Kind = SqlScriptIssueKind.InvalidSeparator,
                        Severity = SqlScriptIssueSeverity.Error,
                        Line = line,
                        Message = string.Format(CultureInfo.InvariantCulture, "GO repeat count must be between 1 and {0}.", MaxRepeatCount)
                    });
                    invalid = true;
                    continue;
                }

                if (!invalid)
                {
                    issues.Add(new SqlScriptIssue
                    {
                        Kind = SqlScriptIssueKind.InvalidSeparator,
                        Severity = SqlScriptIssueSeverity.Error,
                        Line = line,
                        Message = "Unexpected text after GO: '" + token.Text + "'. GO must stand on its own line, optionally followed by a repeat count."
                    });
                    invalid = true;
                }
            }

            return tokens.Count - 1;
        }

        private static void AddBatch(List<SqlBatch> batches, string text, LineIndex lines, int start, int end, int repeat)
        {
            string batchText = text.Substring(start, end - start);
            batches.Add(new SqlBatch
            {
                Number = batches.Count + 1,
                StartLine = lines.LineOf(start),
                EndLine = lines.LineOf(Math.Max(start, end - 1)),
                Text = batchText,
                RepeatCount = repeat
            });
        }

        private static bool IsContent(TSqlParserToken token)
        {
            switch (token.TokenType)
            {
                case TSqlTokenType.WhiteSpace:
                case TSqlTokenType.SingleLineComment:
                case TSqlTokenType.MultilineComment:
                case TSqlTokenType.EndOfFile:
                    return false;
                default:
                    return true;
            }
        }

        private static bool IsFirstOnLine(string text, int offset)
        {
            for (int k = offset - 1; k >= 0; k--)
            {
                char c = text[k];
                if (c == '\n')
                {
                    return true;
                }

                if (c != ' ' && c != '\t' && c != '\r' && c != '﻿')
                {
                    return false;
                }
            }

            return true;
        }

        private static int LineStart(string text, int offset)
        {
            int newline = offset > 0 ? text.LastIndexOf('\n', offset - 1) : -1;
            return newline + 1;
        }

        // ------------------------------------------------------------------ statement analysis

        private static void AnalyzeBatch(SqlBatch batch, TSqlParser parser, List<SqlScriptIssue> issues, List<ScriptObjectChange> objects)
        {
            IList<ParseError> errors;
            TSqlFragment fragment;
            using (var reader = new StringReader(batch.Text))
            {
                fragment = parser.Parse(reader, out errors);
            }

            if (errors != null && errors.Count > 0)
            {
                foreach (ParseError error in errors)
                {
                    issues.Add(new SqlScriptIssue
                    {
                        Kind = SqlScriptIssueKind.Syntax,
                        Severity = SqlScriptIssueSeverity.Warning,
                        Line = batch.ToScriptLine(error.Line),
                        Message = error.Message
                    });
                }

                return;
            }

            if (fragment != null)
            {
                fragment.Accept(new StatementVisitor(batch, issues));
                fragment.Accept(new ObjectVisitor(batch, objects));
            }
        }

        /// <summary>Collects the objects a batch creates (CREATE, CREATE OR ALTER, ALTER) or drops, in script order.</summary>
        private sealed class ObjectVisitor : TSqlFragmentVisitor
        {
            private readonly SqlBatch _batch;
            private readonly List<ScriptObjectChange> _objects;

            public ObjectVisitor(SqlBatch batch, List<ScriptObjectChange> objects)
            {
                _batch = batch;
                _objects = objects;
            }

            public override void Visit(CreateTableStatement node)
            {
                Add(node, SqlObjectType.Table, node.SchemaObjectName, false);
            }

            public override void Visit(ViewStatementBody node)
            {
                Add(node, SqlObjectType.View, node.SchemaObjectName, false);
            }

            public override void Visit(ProcedureStatementBody node)
            {
                Add(node, SqlObjectType.Procedure, node.ProcedureReference == null ? null : node.ProcedureReference.Name, false);
            }

            public override void Visit(FunctionStatementBody node)
            {
                Add(node, SqlObjectType.Function, node.Name, false);
            }

            public override void Visit(TriggerStatementBody node)
            {
                bool database = node.TriggerObject != null && node.TriggerObject.TriggerScope != TriggerScope.Normal;
                if (database && node.TriggerObject.TriggerScope == TriggerScope.AllServer)
                {
                    return;
                }

                ScriptObjectChange change = Add(node, database ? SqlObjectType.DatabaseTrigger : SqlObjectType.Trigger, node.Name, false);
                if (change != null && !database && node.TriggerObject != null && node.TriggerObject.Name != null)
                {
                    change.ParentSchema = Value(node.TriggerObject.Name.SchemaIdentifier);
                    change.ParentName = Value(node.TriggerObject.Name.BaseIdentifier);
                }
            }

            public override void Visit(CreateIndexStatement node)
            {
                AddIndex(node, node.Name, node.OnName, false);
            }

            public override void Visit(CreateColumnStoreIndexStatement node)
            {
                AddIndex(node, node.Name, node.OnName, false);
            }

            public override void Visit(CreateSchemaStatement node)
            {
                if (node.Name != null)
                {
                    _objects.Add(new ScriptObjectChange { Type = SqlObjectType.Schema, Name = node.Name.Value, Line = _batch.ToScriptLine(node.StartLine) });
                }
            }

            public override void Visit(CreateTypeStatement node)
            {
                Add(node, SqlObjectType.Type, node.Name, false);
            }

            public override void Visit(CreateSequenceStatement node)
            {
                Add(node, SqlObjectType.Sequence, node.Name, false);
            }

            public override void Visit(CreateSynonymStatement node)
            {
                Add(node, SqlObjectType.Synonym, node.Name, false);
            }

            public override void Visit(DropObjectsStatement node)
            {
                SqlObjectType? type = node is DropTableStatement ? SqlObjectType.Table
                    : node is DropViewStatement ? SqlObjectType.View
                    : node is DropProcedureStatement ? SqlObjectType.Procedure
                    : node is DropFunctionStatement ? SqlObjectType.Function
                    : node is DropTriggerStatement ? SqlObjectType.Trigger
                    : node is DropSequenceStatement ? SqlObjectType.Sequence
                    : node is DropSynonymStatement ? SqlObjectType.Synonym
                    : (SqlObjectType?)null;
                if (type == null)
                {
                    return;
                }

                foreach (SchemaObjectName name in node.Objects)
                {
                    Add(node, type.Value, name, true);
                }
            }

            public override void Visit(DropIndexStatement node)
            {
                foreach (DropIndexClauseBase clause in node.DropIndexClauses)
                {
                    var modern = clause as DropIndexClause;
                    if (modern != null)
                    {
                        AddIndex(node, modern.Index, modern.Object, true);
                    }
                }
            }

            public override void Visit(DropSchemaStatement node)
            {
                if (node.Schema != null && node.Schema.BaseIdentifier != null)
                {
                    _objects.Add(new ScriptObjectChange { Dropped = true, Type = SqlObjectType.Schema, Name = node.Schema.BaseIdentifier.Value, Line = _batch.ToScriptLine(node.StartLine) });
                }
            }

            public override void Visit(DropTypeStatement node)
            {
                Add(node, SqlObjectType.Type, node.Name, true);
            }

            private ScriptObjectChange Add(TSqlFragment node, SqlObjectType type, SchemaObjectName name, bool dropped)
            {
                if (name == null || name.BaseIdentifier == null || name.BaseIdentifier.Value.StartsWith("#", StringComparison.Ordinal)
                    || (name.DatabaseIdentifier != null && name.DatabaseIdentifier.Value.Length > 0))
                {
                    return null;
                }

                var change = new ScriptObjectChange
                {
                    Dropped = dropped,
                    Type = type,
                    Schema = Value(name.SchemaIdentifier),
                    Name = name.BaseIdentifier.Value,
                    Line = _batch.ToScriptLine(node.StartLine)
                };
                _objects.Add(change);
                return change;
            }

            private void AddIndex(TSqlFragment node, Identifier index, SchemaObjectName table, bool dropped)
            {
                if (index == null || table == null || table.BaseIdentifier == null || table.BaseIdentifier.Value.StartsWith("#", StringComparison.Ordinal))
                {
                    return;
                }

                _objects.Add(new ScriptObjectChange
                {
                    Dropped = dropped,
                    Type = SqlObjectType.Index,
                    Name = index.Value,
                    ParentSchema = Value(table.SchemaIdentifier),
                    ParentName = table.BaseIdentifier.Value,
                    Line = _batch.ToScriptLine(node.StartLine)
                });
            }

            private static string Value(Identifier identifier)
            {
                return identifier == null || string.IsNullOrEmpty(identifier.Value) ? null : identifier.Value;
            }
        }

        private sealed class StatementVisitor : TSqlFragmentVisitor
        {
            private readonly SqlBatch _batch;
            private readonly List<SqlScriptIssue> _issues;

            public StatementVisitor(SqlBatch batch, List<SqlScriptIssue> issues)
            {
                _batch = batch;
                _issues = issues;
            }

            public override void Visit(DropDatabaseStatement node)
            {
                Destructive(node, "drops a database");
            }

            public override void Visit(DropTableStatement node)
            {
                foreach (SchemaObjectName name in node.Objects)
                {
                    if (!IsTemporary(name))
                    {
                        Destructive(node, "drops a table and its data");
                        return;
                    }
                }
            }

            public override void Visit(DropSchemaStatement node)
            {
                Destructive(node, "drops a schema");
            }

            public override void Visit(TruncateTableStatement node)
            {
                if (!IsTemporary(node.TableName))
                {
                    Destructive(node, "removes all rows of a table");
                }
            }

            public override void Visit(DeleteStatement node)
            {
                DeleteSpecification spec = node.DeleteSpecification;
                if (spec != null && spec.WhereClause == null && spec.FromClause == null && !IsTemporary(spec.Target))
                {
                    Destructive(node, "DELETE without a WHERE clause removes all rows");
                }
            }

            public override void Visit(UpdateStatement node)
            {
                UpdateSpecification spec = node.UpdateSpecification;
                if (spec != null && spec.WhereClause == null && spec.FromClause == null && !IsTemporary(spec.Target))
                {
                    Destructive(node, "UPDATE without a WHERE clause changes all rows");
                }
            }

            public override void Visit(AlterTableDropTableElementStatement node)
            {
                foreach (AlterTableDropTableElement element in node.AlterTableDropTableElements)
                {
                    if (element.TableElementType == TableElementType.Column)
                    {
                        Destructive(node, "drops a column and its data");
                        return;
                    }
                }
            }

            public override void Visit(AlterDatabaseStatement node)
            {
                Destructive(node, "changes database settings");
            }

            public override void Visit(RestoreStatement node)
            {
                Destructive(node, "restores a database");
            }

            public override void Visit(ShutdownStatement node)
            {
                Destructive(node, "shuts down the SQL Server instance");
            }

            public override void Visit(KillStatement node)
            {
                Destructive(node, "terminates a session");
            }

            public override void Visit(UseStatement node)
            {
                _issues.Add(new SqlScriptIssue
                {
                    Kind = SqlScriptIssueKind.DatabaseContextChange,
                    Severity = SqlScriptIssueSeverity.Warning,
                    Line = _batch.ToScriptLine(node.StartLine),
                    Message = "USE " + (node.DatabaseName == null ? "?" : node.DatabaseName.Value)
                              + " switches to another database; the following statements of this script do not run in the connected database."
                });
            }

            private void Destructive(TSqlFragment node, string reason)
            {
                _issues.Add(new SqlScriptIssue
                {
                    Kind = SqlScriptIssueKind.Destructive,
                    Severity = SqlScriptIssueSeverity.Warning,
                    Line = _batch.ToScriptLine(node.StartLine),
                    Message = Preview(node) + " - " + reason + "."
                });
            }

            private string Preview(TSqlFragment node)
            {
                if (node.StartOffset < 0 || node.StartOffset >= _batch.Text.Length)
                {
                    return node.GetType().Name;
                }

                int length = Math.Min(Math.Min(node.FragmentLength, _batch.Text.Length - node.StartOffset), MaxStatementPreview * 2);
                string text = Whitespace.Replace(_batch.Text.Substring(node.StartOffset, Math.Max(0, length)), " ").Trim().TrimEnd(';');
                return text.Length > MaxStatementPreview ? text.Substring(0, MaxStatementPreview) + "..." : text;
            }

            private static bool IsTemporary(SchemaObjectName name)
            {
                return name != null && name.BaseIdentifier != null && name.BaseIdentifier.Value.StartsWith("#", StringComparison.Ordinal);
            }

            private static bool IsTemporary(TableReference target)
            {
                if (target is VariableTableReference)
                {
                    return true;
                }

                var named = target as NamedTableReference;
                return named != null && IsTemporary(named.SchemaObject);
            }
        }

        // ------------------------------------------------------------------ helpers

        internal static TSqlParser CreateParser(int? serverMajorVersion)
        {
            int version = serverMajorVersion ?? 17;
            if (version >= 17)
            {
                return new TSql170Parser(true);
            }

            switch (version)
            {
                case 16: return new TSql160Parser(true);
                case 15: return new TSql150Parser(true);
                case 14: return new TSql140Parser(true);
                case 13: return new TSql130Parser(true);
                case 12: return new TSql120Parser(true);
                case 11: return new TSql110Parser(true);
                default: return new TSql100Parser(true);
            }
        }

        private static string DescribeParser(TSqlParser parser)
        {
            string name = parser.GetType().Name;
            switch (name)
            {
                case "TSql170Parser": return "SQL Server 2025 grammar";
                case "TSql160Parser": return "SQL Server 2022 grammar";
                case "TSql150Parser": return "SQL Server 2019 grammar";
                case "TSql140Parser": return "SQL Server 2017 grammar";
                case "TSql130Parser": return "SQL Server 2016 grammar";
                default: return name.Replace("Parser", " grammar");
            }
        }

        private static IReadOnlyList<SqlScriptIssue> Limit(List<SqlScriptIssue> issues)
        {
            var counts = new Dictionary<SqlScriptIssueKind, int>();
            var result = new List<SqlScriptIssue>();
            foreach (SqlScriptIssue issue in issues)
            {
                int count;
                counts.TryGetValue(issue.Kind, out count);
                counts[issue.Kind] = ++count;
                if (count <= MaxIssuesPerKind)
                {
                    result.Add(issue);
                }
                else if (count == MaxIssuesPerKind + 1)
                {
                    result.Add(new SqlScriptIssue
                    {
                        Kind = issue.Kind,
                        Severity = issue.Severity,
                        Message = "Further " + issue.Kind + " findings are not listed."
                    });
                }
            }

            return result.OrderBy(issue => issue.Line).ToList();
        }

        /// <summary>Maps character offsets to 1-based line numbers.</summary>
        private sealed class LineIndex
        {
            private readonly List<int> _lineStarts = new List<int> { 0 };

            public LineIndex(string text)
            {
                for (int i = 0; i < text.Length; i++)
                {
                    if (text[i] == '\n')
                    {
                        _lineStarts.Add(i + 1);
                    }
                }
            }

            public int LineOf(int offset)
            {
                int index = _lineStarts.BinarySearch(offset);
                return index >= 0 ? index + 1 : ~index;
            }
        }
    }
}
