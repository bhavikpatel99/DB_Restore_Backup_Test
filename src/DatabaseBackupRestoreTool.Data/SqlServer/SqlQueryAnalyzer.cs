using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace DatabaseBackupRestoreTool.Data.SqlServer
{
    /// <summary>Checks query editor text before it runs.</summary>
    public interface ISqlQueryAnalyzer
    {
        /// <param name="text">The text that would run (the selection, the current batch or the whole editor).</param>
        /// <param name="firstLine">1-based editor line where <paramref name="text"/> starts (for line numbers).</param>
        /// <param name="serverMajorVersion">Major version of the server (picks the parser); null for the newest.</param>
        SqlQueryAnalysis Analyze(string text, int firstLine, int? serverMajorVersion);
    }

    /// <summary>
    /// Analysis of query editor text with the SQL Server parser (ScriptDom). Builds on <see cref="ISqlScriptAnalyzer"/>
    /// (GO batches, SQLCMD commands, destructive statements, USE) and adds what the editor needs:
    /// <list type="bullet">
    /// <item>every top-level statement with its kind and line;</item>
    /// <item>whether each statement can only read (the read-only mode whitelist): SELECT (without INTO a permanent
    /// table), variables, SET options, PRINT, control flow, cursors, temporary tables and table variables, and a few
    /// read-only system procedures. EXEC of anything else, OPENROWSET, OPENQUERY, OPENDATASOURCE, NEXT VALUE FOR and
    /// transaction statements are not read-only;</item>
    /// <item>every DROP (not only DROP TABLE) as a destructive statement that needs confirmation;</item>
    /// <item>the databases named by USE and the objects that are changed (for the history).</item>
    /// </list>
    /// Nothing is executed.
    /// </summary>
    public sealed class SqlQueryAnalyzer : ISqlQueryAnalyzer
    {
        /// <summary>System procedures that only read and may run in read-only mode.</summary>
        public static readonly IReadOnlyCollection<string> ReadOnlyProcedures = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "sp_help", "sp_helptext", "sp_helpindex", "sp_helpconstraint", "sp_columns", "sp_tables", "sp_who", "sp_who2",
            "sp_helpdb", "sp_helpfile", "sp_helpfilegroup", "sp_helprotect", "sp_helpuser", "sp_helprole", "sp_helprolemember",
            "sp_depends", "sp_describe_first_result_set", "sp_describe_undeclared_parameters", "sp_server_info", "sp_stored_procedures",
            "sp_pkeys", "sp_fkeys", "sp_statistics", "sp_special_columns", "sp_sproc_columns", "sp_helpstats", "sp_helptrigger",
            "sp_lock", "sp_databases"
        };

        private const int MaxFindingsPerKind = 50;
        private readonly ISqlScriptAnalyzer _scripts;

        public SqlQueryAnalyzer(ISqlScriptAnalyzer scripts)
        {
            _scripts = Guard.NotNull(scripts, nameof(scripts));
        }

        public SqlQueryAnalysis Analyze(string text, int firstLine, int? serverMajorVersion)
        {
            text = text ?? string.Empty;
            int lineOffset = Math.Max(1, firstLine) - 1;
            SqlScriptAnalysis script = _scripts.Analyze(text, serverMajorVersion);

            var warnings = new List<QueryWarning>();
            var errors = new List<QueryWarning>();
            bool parsed = true;

            // A SQLCMD line (":r C:\x.sql") is not T-SQL, so the lexer also complains about it; report only the clear
            // "SQLCMD command ... is not supported" for that line.
            var sqlCmdLines = new HashSet<int>(script.Issues.Where(i => i.Kind == SqlScriptIssueKind.SqlCmdCommand).Select(i => i.Line));
            foreach (SqlScriptIssue issue in script.Issues)
            {
                if ((issue.Kind == SqlScriptIssueKind.Lexical || issue.Kind == SqlScriptIssueKind.Syntax) && sqlCmdLines.Contains(issue.Line))
                {
                    continue;
                }

                int line = issue.Line > 0 ? issue.Line + lineOffset : 0;
                switch (issue.Kind)
                {
                    case SqlScriptIssueKind.Lexical:
                    case SqlScriptIssueKind.SqlCmdCommand:
                    case SqlScriptIssueKind.InvalidSeparator:
                    case SqlScriptIssueKind.Empty:
                        errors.Add(new QueryWarning { Kind = QueryWarningKind.Invalid, Line = line, Message = issue.Message });
                        break;
                    case SqlScriptIssueKind.Syntax:
                        parsed = false;
                        Add(warnings, QueryWarningKind.NotParsed, line, "Syntax: " + issue.Message);
                        break;
                    case SqlScriptIssueKind.NotAnalyzed:
                        parsed = false;
                        Add(warnings, QueryWarningKind.NotParsed, line, issue.Message);
                        break;
                    case SqlScriptIssueKind.Destructive:
                        bool noWhere = issue.Message.IndexOf("without a WHERE clause", StringComparison.OrdinalIgnoreCase) >= 0;
                        Add(warnings, noWhere ? QueryWarningKind.NoWhereClause : QueryWarningKind.Destructive, line, issue.Message);
                        break;
                    case SqlScriptIssueKind.DatabaseContextChange:
                        Add(warnings, QueryWarningKind.DatabaseChange, line, issue.Message);
                        break;
                }
            }

            var batches = script.Batches.Select(b => new QueryBatch
            {
                Number = b.Number,
                StartLine = b.StartLine + lineOffset,
                Text = b.Text,
                RepeatCount = b.RepeatCount
            }).ToList();

            var statements = new List<QueryStatementInfo>();
            var violations = new List<QueryWarning>();
            var useDatabases = new List<string>();
            var modified = new List<string>();
            foreach (ScriptObjectChange change in script.Objects)
            {
                AddName(modified, change.Type == SqlObjectType.Index || (change.Type == SqlObjectType.Trigger && change.ParentName != null)
                    ? Join(change.ParentSchema, change.ParentName)
                    : change.Type == SqlObjectType.Schema ? change.Name : Join(change.Schema, change.Name));
            }

            if (errors.Count == 0 && text.Length <= SqlScriptAnalyzer.MaxAnalyzedChars)
            {
                TSqlParser parser = SqlScriptAnalyzer.CreateParser(serverMajorVersion);
                foreach (SqlBatch batch in script.Batches)
                {
                    IList<ParseError> parseErrors;
                    TSqlFragment fragment;
                    using (var reader = new StringReader(batch.Text))
                    {
                        fragment = parser.Parse(reader, out parseErrors);
                    }

                    if (parseErrors != null && parseErrors.Count > 0)
                    {
                        // The statements cannot be classified, but a USE must still be found (its database is authorized).
                        parsed = false;
                        foreach (string database in UseTargetsFromTokens(parser, batch.Text))
                        {
                            if (!useDatabases.Contains(database, StringComparer.OrdinalIgnoreCase))
                            {
                                useDatabases.Add(database);
                            }
                        }

                        continue;
                    }

                    var tree = fragment as TSqlScript;
                    if (tree == null)
                    {
                        continue;
                    }

                    var visitor = new DetailVisitor();
                    fragment.Accept(visitor);
                    foreach (string database in visitor.UseDatabases)
                    {
                        if (!useDatabases.Contains(database, StringComparer.OrdinalIgnoreCase))
                        {
                            useDatabases.Add(database);
                        }
                    }

                    foreach (string name in visitor.Written)
                    {
                        AddName(modified, name);
                    }

                    foreach (TSqlFragment drop in visitor.OtherDrops)
                    {
                        Add(warnings, QueryWarningKind.Destructive, batch.ToScriptLine(drop.StartLine) + lineOffset, Preview(batch.Text, drop) + " - drops an object.");
                    }

                    foreach (TSqlBatch parsedBatch in tree.Batches)
                    {
                        foreach (TSqlStatement statement in parsedBatch.Statements)
                        {
                            int line = batch.ToScriptLine(statement.StartLine) + lineOffset;
                            string reason = ReadOnlyRefusal(statement);
                            statements.Add(new QueryStatementInfo
                            {
                                BatchNumber = batch.Number,
                                Line = line,
                                Kind = KindOf(statement),
                                ReadOnlySafe = reason == null
                            });
                            if (reason != null && violations.Count < MaxFindingsPerKind)
                            {
                                violations.Add(new QueryWarning { Kind = QueryWarningKind.ReadOnlyViolation, Line = line, Message = reason });
                            }
                        }
                    }
                }
            }

            if (!parsed)
            {
                statements.Clear();
                violations.Clear();
                violations.Add(new QueryWarning
                {
                    Kind = QueryWarningKind.ReadOnlyViolation,
                    Message = "The text could not be parsed, so read-only mode cannot check what it does."
                });
            }

            return new SqlQueryAnalysis
            {
                Batches = batches,
                Statements = statements,
                Warnings = warnings.OrderBy(w => w.Line).ToList(),
                Errors = errors,
                ReadOnlyViolations = violations,
                UseDatabases = useDatabases,
                ModifiedObjects = modified,
                Parsed = parsed
            };
        }

        // ------------------------------------------------------------------ read-only whitelist

        /// <summary>Null when the statement can only read; otherwise why read-only mode refuses it.</summary>
        internal static string ReadOnlyRefusal(TSqlStatement statement)
        {
            if (statement == null)
            {
                return null;
            }

            var external = new ExternalAccessVisitor();
            statement.Accept(external);
            if (external.Found != null)
            {
                return KindOf(statement) + " uses " + external.Found + ", which is not allowed in read-only mode.";
            }

            switch (statement)
            {
                case SelectStatement select:
                    return select.Into == null || IsTemporary(select.Into) ? null : "SELECT INTO creates a table, which is not allowed in read-only mode.";
                case DeclareVariableStatement _:
                case DeclareTableVariableStatement _:
                case SetVariableStatement _:
                case SetOnOffStatement _:
                case SetTransactionIsolationLevelStatement _:
                case SetRowCountStatement _:
                case SetTextSizeStatement _:
                case SetErrorLevelStatement _:
                case SetCommandStatement _:
                case PrintStatement _:
                case RaiseErrorStatement _:
                case ThrowStatement _:
                case ReturnStatement _:
                case BreakStatement _:
                case ContinueStatement _:
                case GoToStatement _:
                case LabelStatement _:
                case DeclareCursorStatement _:
                case OpenCursorStatement _:
                case FetchCursorStatement _:
                case CloseCursorStatement _:
                case DeallocateCursorStatement _:
                    return null;
                case WaitForStatement waitFor:
                    return waitFor.Statement == null ? null : "WAITFOR with RECEIVE or GET CONVERSATION GROUP is not allowed in read-only mode.";
                case IfStatement ifStatement:
                    return ReadOnlyRefusal(ifStatement.ThenStatement) ?? ReadOnlyRefusal(ifStatement.ElseStatement);
                case WhileStatement whileStatement:
                    return ReadOnlyRefusal(whileStatement.Statement);
                case BeginEndBlockStatement block:
                    return FirstRefusal(block.StatementList);
                case TryCatchStatement tryCatch:
                    return FirstRefusal(tryCatch.TryStatements) ?? FirstRefusal(tryCatch.CatchStatements);
                case CreateTableStatement create:
                    return IsTemporary(create.SchemaObjectName) ? null : Refuse(statement);
                case DropTableStatement drop:
                    return drop.Objects.All(IsTemporary) ? null : Refuse(statement);
                case InsertStatement insert:
                    return insert.InsertSpecification != null && IsTemporaryTarget(insert.InsertSpecification.Target)
                           && !(insert.InsertSpecification.InsertSource is ExecuteInsertSource)
                           && OutputIsTemporary(insert.InsertSpecification.OutputIntoClause)
                        ? null
                        : Refuse(statement);
                case UpdateStatement update:
                    return update.UpdateSpecification != null && IsTemporaryTarget(update.UpdateSpecification.Target)
                           && OutputIsTemporary(update.UpdateSpecification.OutputIntoClause)
                        ? null
                        : Refuse(statement);
                case DeleteStatement delete:
                    return delete.DeleteSpecification != null && IsTemporaryTarget(delete.DeleteSpecification.Target)
                           && OutputIsTemporary(delete.DeleteSpecification.OutputIntoClause)
                        ? null
                        : Refuse(statement);
                case TruncateTableStatement truncate:
                    return IsTemporary(truncate.TableName) ? null : Refuse(statement);
                case CreateIndexStatement index:
                    return IsTemporary(index.OnName) ? null : Refuse(statement);
                case ExecuteStatement execute:
                    return IsReadOnlyProcedure(execute) ? null : "EXEC is not allowed in read-only mode: a procedure or dynamic SQL can change data.";
                case BeginTransactionStatement _:
                case CommitTransactionStatement _:
                case RollbackTransactionStatement _:
                case SaveTransactionStatement _:
                    return "Transaction statements are not allowed in read-only mode (read-only queries run in a transaction that is always rolled back).";
                case UseStatement _:
                    return "USE is not allowed in read-only mode.";
                default:
                    return Refuse(statement);
            }
        }

        private static string Refuse(TSqlStatement statement)
        {
            return KindOf(statement) + " can change the database, so it is not allowed in read-only mode.";
        }

        private static string FirstRefusal(StatementList list)
        {
            if (list == null)
            {
                return null;
            }

            foreach (TSqlStatement statement in list.Statements)
            {
                string reason = ReadOnlyRefusal(statement);
                if (reason != null)
                {
                    return reason;
                }
            }

            return null;
        }

        private static bool IsReadOnlyProcedure(ExecuteStatement execute)
        {
            var procedure = execute.ExecuteSpecification?.ExecutableEntity as ExecutableProcedureReference;
            SchemaObjectName name = procedure?.ProcedureReference?.ProcedureReference?.Name;
            if (name == null || name.BaseIdentifier == null || execute.ExecuteSpecification.LinkedServer != null)
            {
                return false;
            }

            if (name.DatabaseIdentifier != null && !string.IsNullOrEmpty(name.DatabaseIdentifier.Value)
                && !string.Equals(name.DatabaseIdentifier.Value, "master", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string schema = name.SchemaIdentifier?.Value;
            return ReadOnlyProcedures.Contains(name.BaseIdentifier.Value)
                   && (string.IsNullOrEmpty(schema) || string.Equals(schema, "sys", StringComparison.OrdinalIgnoreCase) || string.Equals(schema, "dbo", StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsTemporary(SchemaObjectName name)
        {
            return name != null && name.BaseIdentifier != null && name.BaseIdentifier.Value.StartsWith("#", StringComparison.Ordinal);
        }

        private static bool IsTemporaryTarget(TableReference target)
        {
            if (target is VariableTableReference)
            {
                return true;
            }

            var named = target as NamedTableReference;
            return named != null && IsTemporary(named.SchemaObject);
        }

        private static bool OutputIsTemporary(OutputIntoClause output)
        {
            return output == null || IsTemporaryTarget(output.IntoTable);
        }

        /// <summary>A short name for the kind of statement: SELECT, INSERT, CREATE PROCEDURE, ...</summary>
        internal static string KindOf(TSqlStatement statement)
        {
            switch (statement)
            {
                case SelectStatement select:
                    return select.Into == null ? "SELECT" : "SELECT INTO";
                case InsertStatement _:
                    return "INSERT";
                case UpdateStatement _:
                    return "UPDATE";
                case DeleteStatement _:
                    return "DELETE";
                case MergeStatement _:
                    return "MERGE";
                case TruncateTableStatement _:
                    return "TRUNCATE TABLE";
                case ExecuteStatement _:
                    return "EXEC";
                case BeginTransactionStatement _:
                    return "BEGIN TRAN";
                case CommitTransactionStatement _:
                    return "COMMIT";
                case RollbackTransactionStatement _:
                    return "ROLLBACK";
                case SaveTransactionStatement _:
                    return "SAVE TRAN";
                case DeclareVariableStatement _:
                case DeclareTableVariableStatement _:
                case DeclareCursorStatement _:
                    return "DECLARE";
                case SetVariableStatement _:
                case SetOnOffStatement _:
                case SetTransactionIsolationLevelStatement _:
                case SetRowCountStatement _:
                case SetTextSizeStatement _:
                case SetCommandStatement _:
                    return "SET";
                case BeginEndBlockStatement _:
                    return "BEGIN...END";
                case TryCatchStatement _:
                    return "TRY...CATCH";
                case null:
                    return string.Empty;
            }

            string name = statement.GetType().Name;
            if (name.EndsWith("Statement", StringComparison.Ordinal))
            {
                name = name.Substring(0, name.Length - "Statement".Length);
            }

            var words = new List<string>();
            var word = new StringBuilder();
            foreach (char c in name)
            {
                if (char.IsUpper(c) && word.Length > 0)
                {
                    words.Add(word.ToString().ToUpperInvariant());
                    word.Clear();
                }

                word.Append(c);
            }

            if (word.Length > 0)
            {
                words.Add(word.ToString().ToUpperInvariant());
            }

            int take = words.Count >= 2 && words[1] == "OR" ? 4 : 2;
            return string.Join(" ", words.Take(take));
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Databases after USE in a batch the parser could not parse (token scan; comments and strings ignored).</summary>
        private static IEnumerable<string> UseTargetsFromTokens(TSqlParser parser, string text)
        {
            IList<ParseError> errors;
            IList<TSqlParserToken> tokens;
            using (var reader = new StringReader(text))
            {
                tokens = parser.GetTokenStream(reader, out errors);
            }

            var significant = tokens.Where(t => t.TokenType != TSqlTokenType.WhiteSpace && t.TokenType != TSqlTokenType.SingleLineComment
                                                && t.TokenType != TSqlTokenType.MultilineComment).ToList();
            for (int i = 0; i + 1 < significant.Count; i++)
            {
                if (significant[i].TokenType != TSqlTokenType.Use)
                {
                    continue;
                }

                TSqlParserToken name = significant[i + 1];
                string value = name.Text;
                if (name.TokenType == TSqlTokenType.QuotedIdentifier && value.Length >= 2)
                {
                    value = value.Substring(1, value.Length - 2).Replace(value[0] == '[' ? "]]" : "\"\"", value[0] == '[' ? "]" : "\"");
                }
                else if (name.TokenType != TSqlTokenType.Identifier)
                {
                    // USE followed by a keyword or a variable: report it so that it is never silently allowed.
                    value = "(" + value + ")";
                }

                yield return value;
            }
        }

        private static void Add(List<QueryWarning> list, QueryWarningKind kind, int line, string message)
        {
            if (list.Count(w => w.Kind == kind) < MaxFindingsPerKind)
            {
                list.Add(new QueryWarning { Kind = kind, Line = line, Message = message });
            }
        }

        private static void AddName(List<string> names, string name)
        {
            if (!string.IsNullOrEmpty(name) && names.Count < 100 && !names.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                names.Add(name);
            }
        }

        private static string Join(string schema, string name)
        {
            return string.IsNullOrEmpty(name) ? null : string.IsNullOrEmpty(schema) ? name : schema + "." + name;
        }

        private static string Preview(string text, TSqlFragment node)
        {
            if (node.StartOffset < 0 || node.StartOffset >= text.Length)
            {
                return KindOf(node as TSqlStatement);
            }

            int length = Math.Min(Math.Min(node.FragmentLength, text.Length - node.StartOffset), 240);
            string preview = string.Join(" ", text.Substring(node.StartOffset, Math.Max(0, length)).Split((char[])null, StringSplitOptions.RemoveEmptyEntries)).TrimEnd(';');
            return preview.Length > 120 ? preview.Substring(0, 120) + "..." : preview;
        }

        /// <summary>Finds USE targets, written tables and DROP statements that the script analyzer does not report.</summary>
        private sealed class DetailVisitor : TSqlFragmentVisitor
        {
            public readonly List<string> UseDatabases = new List<string>();
            public readonly List<string> Written = new List<string>();
            public readonly List<TSqlFragment> OtherDrops = new List<TSqlFragment>();

            public override void Visit(UseStatement node)
            {
                if (node.DatabaseName != null && !string.IsNullOrEmpty(node.DatabaseName.Value))
                {
                    UseDatabases.Add(node.DatabaseName.Value);
                }
            }

            public override void Visit(InsertSpecification node)
            {
                AddTarget(node.Target);
            }

            public override void Visit(UpdateSpecification node)
            {
                AddTarget(node.Target);
            }

            public override void Visit(DeleteSpecification node)
            {
                AddTarget(node.Target);
            }

            public override void Visit(MergeSpecification node)
            {
                AddTarget(node.Target);
            }

            public override void Visit(TruncateTableStatement node)
            {
                AddName(node.TableName);
            }

            public override void Visit(SelectStatement node)
            {
                if (node.Into != null)
                {
                    AddName(node.Into);
                }
            }

            public override void Visit(TSqlStatement node)
            {
                // DROP DATABASE, DROP TABLE and DROP SCHEMA are reported by the script analyzer; every other DROP here.
                string type = node.GetType().Name;
                if (type.StartsWith("Drop", StringComparison.Ordinal) && !(node is DropDatabaseStatement) && !(node is DropTableStatement)
                    && !(node is DropSchemaStatement) && !IsTemporaryDrop(node))
                {
                    OtherDrops.Add(node);
                }
            }

            private static bool IsTemporaryDrop(TSqlStatement node)
            {
                var objects = node as DropObjectsStatement;
                return objects != null && objects.Objects.Count > 0 && objects.Objects.All(IsTemporary);
            }

            private void AddTarget(TableReference target)
            {
                var named = target as NamedTableReference;
                if (named != null)
                {
                    AddName(named.SchemaObject);
                }
            }

            private void AddName(SchemaObjectName name)
            {
                if (name == null || name.BaseIdentifier == null || IsTemporary(name))
                {
                    return;
                }

                if (name.DatabaseIdentifier != null && !string.IsNullOrEmpty(name.DatabaseIdentifier.Value))
                {
                    Written.Add(name.DatabaseIdentifier.Value + "." + (name.SchemaIdentifier?.Value ?? string.Empty) + "." + name.BaseIdentifier.Value);
                    return;
                }

                Written.Add(Join(name.SchemaIdentifier?.Value, name.BaseIdentifier.Value));
            }
        }

        /// <summary>Finds access to other servers and data sources and sequence use, which read-only mode refuses.</summary>
        private sealed class ExternalAccessVisitor : TSqlFragmentVisitor
        {
            public string Found { get; private set; }

            public override void Visit(TSqlFragment node)
            {
                if (Found != null)
                {
                    return;
                }

                string type = node.GetType().Name;
                if (type.StartsWith("OpenRowset", StringComparison.Ordinal) || node is BulkOpenRowset || node is InternalOpenRowset)
                {
                    Found = "OPENROWSET";
                }
                else if (node is OpenQueryTableReference)
                {
                    Found = "OPENQUERY";
                }
                else if (node is AdHocTableReference || node is AdHocDataSource)
                {
                    Found = "OPENDATASOURCE";
                }
                else if (node is NextValueForExpression)
                {
                    Found = "NEXT VALUE FOR (it advances a sequence)";
                }
                else if (node is SchemaObjectName name && name.ServerIdentifier != null && !string.IsNullOrEmpty(name.ServerIdentifier.Value))
                {
                    Found = "a linked server (" + name.ServerIdentifier.Value + ")";
                }
            }
        }
    }
}
