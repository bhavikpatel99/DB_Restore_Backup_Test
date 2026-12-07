using System;
using System.Collections.Generic;
using System.Text;

namespace DatabaseBackupRestoreTool.Business.SqlText
{
    /// <summary>
    /// Formats T-SQL for reading. The formatter only ever changes:
    /// <list type="bullet">
    /// <item>whitespace between tokens (line breaks, indentation, single spaces), and</item>
    /// <item>the letter case of <b>reserved</b> keywords (upper case), which can never be identifiers.</item>
    /// </list>
    /// Everything else is kept exactly: identifiers (their case matters in case-sensitive databases), strings, numbers,
    /// comments (a line comment always keeps its own line end) and GO lines. Two tokens are only written next to each
    /// other when they cannot merge into a different token. So the formatted text runs exactly like the original;
    /// the unit tests check this property on every sample.
    /// </summary>
    public static class SqlFormatter
    {
        private const int IndentSize = 4;

        private static readonly HashSet<string> StatementStarters = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "SELECT", "INSERT", "UPDATE", "DELETE", "MERGE", "DECLARE", "SET", "IF", "ELSE", "WHILE", "RETURN", "PRINT", "EXEC",
            "EXECUTE", "CREATE", "ALTER", "DROP", "TRUNCATE", "GRANT", "DENY", "REVOKE", "USE", "RAISERROR", "THROW", "COMMIT",
            "ROLLBACK", "SAVE", "OPEN", "CLOSE", "FETCH", "DEALLOCATE", "WAITFOR", "GOTO", "BREAK", "CONTINUE", "BACKUP",
            "RESTORE", "DBCC", "KILL", "CHECKPOINT", "RECONFIGURE", "SHUTDOWN", "BEGIN", "END"
        };

        private static readonly HashSet<string> ClauseKeywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "FROM", "WHERE", "GROUP", "HAVING", "ORDER", "UNION", "EXCEPT", "INTERSECT", "VALUES", "OPTION", "INTO", "USING",
            "WHEN", "OUTPUT", "JOIN", "INNER", "LEFT", "RIGHT", "FULL", "CROSS", "OUTER", "WINDOW"
        };

        /// <summary>Reserved keywords written like functions: no space before "(".</summary>
        private static readonly HashSet<string> FunctionLikeKeywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "COALESCE", "NULLIF", "CONVERT", "TRY_CONVERT", "LEFT", "RIGHT", "OPENQUERY", "OPENROWSET", "OPENDATASOURCE", "OPENXML",
            "CONTAINS", "FREETEXT", "CONTAINSTABLE", "FREETEXTTABLE", "IDENTITY", "USER", "SESSION_USER", "SYSTEM_USER", "CURRENT_USER"
        };

        private static readonly HashSet<string> JoinPrefixes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "INNER", "LEFT", "RIGHT", "FULL", "OUTER", "CROSS", "LOOP", "HASH", "MERGE", "REMOTE"
        };

        /// <summary>Upper-cases the reserved keywords and changes nothing else.</summary>
        public static string UppercaseKeywords(string text)
        {
            text = text ?? string.Empty;
            var builder = new StringBuilder(text.Length);
            foreach (SqlToken token in SqlLexer.Tokenize(text))
            {
                string value = token.TextOf(text);
                builder.Append(token.Kind == SqlTokenKind.Keyword ? value.ToUpperInvariant() : value);
            }

            return builder.ToString();
        }

        public static string Format(string text)
        {
            text = text ?? string.Empty;
            if (text.Trim().Length == 0)
            {
                return text;
            }

            return new Writer(text).Run();
        }

        private enum ContextKind
        {
            Statement,
            Block,
            Subquery,
            InlineParen,
            ListParen,
            Case
        }

        private sealed class Context
        {
            public ContextKind Kind;

            /// <summary>Indent level of the context's own lines.</summary>
            public int Indent;

            /// <summary>Indent of the line the context closes on (for parentheses and blocks).</summary>
            public int CloseIndent;

            public string Clause;
            public bool BetweenPending;

            public bool IsStatementLike => Kind == ContextKind.Statement || Kind == ContextKind.Block || Kind == ContextKind.Subquery;
        }

        private sealed class Writer
        {
            private readonly string _text;
            private readonly List<SqlToken> _tokens;
            private readonly string _newLine;
            private readonly StringBuilder _out;
            private readonly List<Context> _stack = new List<Context>();
            private readonly List<SqlToken> _emitted = new List<SqlToken>();

            private bool _lineHasContent;
            private int _lineIndent;
            private bool _mustBreak;
            private bool _atStatementStart = true;
            private string _lastText;
            private SqlTokenKind _lastKind = SqlTokenKind.Whitespace;

            public Writer(string text)
            {
                _text = text;
                _tokens = SqlLexer.Tokenize(text);
                _newLine = text.Contains("\r\n") ? "\r\n" : "\n";
                _out = new StringBuilder(text.Length + text.Length / 4);
                _stack.Add(new Context { Kind = ContextKind.Statement, Indent = 0 });
            }

            private Context Top => _stack[_stack.Count - 1];

            public string Run()
            {
                for (int i = 0; i < _tokens.Count; i++)
                {
                    SqlToken token = _tokens[i];
                    if (token.Kind == SqlTokenKind.Whitespace)
                    {
                        continue;
                    }

                    int newlinesBefore = NewlinesBefore(i);
                    switch (token.Kind)
                    {
                        case SqlTokenKind.LineComment:
                            if (newlinesBefore > 0 || !_lineHasContent)
                            {
                                Break(PendingIndent(), newlinesBefore > 1);
                            }

                            Write(token, true);
                            _mustBreak = true;
                            continue;
                        case SqlTokenKind.BlockComment:
                            if (newlinesBefore > 0 && _lineHasContent)
                            {
                                Break(PendingIndent(), newlinesBefore > 1);
                            }

                            Write(token, true);
                            if (NewlinesAfter(i) > 0)
                            {
                                _mustBreak = true;
                            }

                            continue;
                        case SqlTokenKind.BatchSeparator:
                            Break(0, newlinesBefore > 1);
                            Write(token, false);
                            _mustBreak = true;
                            _stack.RemoveRange(1, _stack.Count - 1);
                            _stack[0].Clause = null;
                            _stack[0].BetweenPending = false;
                            _atStatementStart = true;
                            continue;
                    }

                    Significant(i, token, newlinesBefore);
                }

                string result = TrimLineEnds(_out.ToString());
                bool endsWithNewLine = _text.EndsWith("\n", StringComparison.Ordinal);
                result = result.TrimEnd('\r', '\n');
                return endsWithNewLine ? result + _newLine : result;
            }

            private void Significant(int index, SqlToken token, int newlinesBefore)
            {
                string value = token.TextOf(_text);
                string word = token.Kind == SqlTokenKind.Keyword || token.Kind == SqlTokenKind.Identifier ? value.ToUpperInvariant() : null;
                bool keyword = token.Kind == SqlTokenKind.Keyword;
                bool blank = newlinesBefore > 1;
                Context top = Top;

                if (token.Kind == SqlTokenKind.Punctuation)
                {
                    Punctuation(index, token, value);
                    return;
                }

                if (word == "END" && keyword)
                {
                    End(token, blank);
                    return;
                }

                if (word == "CASE" && keyword)
                {
                    Write(token, true);
                    _stack.Add(new Context { Kind = ContextKind.Case, Indent = top.Indent });
                    return;
                }

                if (top.IsStatementLike && (keyword || IsContextualStarter(word)))
                {
                    if (word == "BEGIN" && !IsBeginTransaction(index))
                    {
                        Break(top.Indent, blank);
                        Write(token, true);
                        string next = NextWord(index);
                        if (next == "TRY" || next == "CATCH")
                        {
                            _pendingBlock = true;
                            return;
                        }

                        OpenBlock();
                        return;
                    }

                    if (StartsStatement(word, index))
                    {
                        Break(top.Indent, blank || (_atStatementStart && blank));
                        Write(token, true);
                        top.Clause = word;
                        top.BetweenPending = false;
                        _atStatementStart = word == "ELSE";
                        return;
                    }

                    if (StartsClause(word, index))
                    {
                        Break(top.Indent, blank);
                        Write(token, true);
                        top.Clause = word == "INNER" || word == "LEFT" || word == "RIGHT" || word == "FULL" || word == "CROSS" || word == "OUTER" ? "JOIN" : word;
                        top.BetweenPending = false;
                        _atStatementStart = false;
                        return;
                    }

                    if ((word == "AND" || word == "OR") && (top.Clause == "WHERE" || top.Clause == "HAVING"))
                    {
                        if (word == "AND" && top.BetweenPending)
                        {
                            top.BetweenPending = false;
                        }
                        else
                        {
                            Break(top.Indent + 1, false);
                        }

                        Write(token, true);
                        return;
                    }
                }

                if (word == "BETWEEN" && keyword)
                {
                    top.BetweenPending = true;
                }
                else if (word == "AND" && keyword && top.BetweenPending)
                {
                    top.BetweenPending = false;
                }

                if (_pendingBlock && (word == "TRY" || word == "CATCH"))
                {
                    Write(token, true);
                    _pendingBlock = false;
                    OpenBlock();
                    return;
                }

                if (newlinesBefore > 0 && !_lineHasContent)
                {
                    Break(top.Indent, blank);
                }

                Write(token, true);
                _atStatementStart = false;
            }

            private bool _pendingBlock;

            private void OpenBlock()
            {
                Context top = Top;
                _stack.Add(new Context { Kind = ContextKind.Block, Indent = top.Indent + 1, CloseIndent = top.Indent });
                _mustBreak = true;
                _atStatementStart = true;
            }

            private void End(SqlToken token, bool blank)
            {
                int caseIndex = -1;
                int blockIndex = -1;
                for (int s = _stack.Count - 1; s > 0; s--)
                {
                    if (_stack[s].Kind == ContextKind.Case)
                    {
                        caseIndex = s;
                        break;
                    }

                    if (_stack[s].Kind == ContextKind.Block)
                    {
                        blockIndex = s;
                        break;
                    }
                }

                if (caseIndex > 0)
                {
                    _stack.RemoveRange(caseIndex, _stack.Count - caseIndex);
                    Write(token, true);
                    return;
                }

                if (blockIndex > 0)
                {
                    int indent = _stack[blockIndex].CloseIndent;
                    _stack.RemoveRange(blockIndex, _stack.Count - blockIndex);
                    Break(indent, blank);
                    Write(token, true);
                    _atStatementStart = true;
                    string next = NextWordAfter(token);
                    if (next != "TRY" && next != "CATCH")
                    {
                        _mustBreak = true;
                    }

                    return;
                }

                // Unbalanced END: keep it on a line of its own.
                Break(Top.Indent, blank);
                Write(token, true);
                _mustBreak = true;
            }

            private void Punctuation(int index, SqlToken token, string value)
            {
                Context top = Top;
                switch (value)
                {
                    case "(":
                    {
                        bool subquery = IsSubqueryStart(index);
                        bool list = !subquery && IsColumnListStart();
                        Write(token, SpaceBeforeParen());
                        if (subquery)
                        {
                            _stack.Add(new Context { Kind = ContextKind.Subquery, Indent = _lineIndent + 1, CloseIndent = _lineIndent });
                            _mustBreak = true;
                            _atStatementStart = true;
                        }
                        else if (list)
                        {
                            _stack.Add(new Context { Kind = ContextKind.ListParen, Indent = _lineIndent + 1, CloseIndent = _lineIndent });
                            _mustBreak = true;
                        }
                        else
                        {
                            _stack.Add(new Context { Kind = ContextKind.InlineParen, Indent = top.Indent });
                        }

                        return;
                    }

                    case ")":
                    {
                        int open = -1;
                        for (int s = _stack.Count - 1; s > 0; s--)
                        {
                            ContextKind kind = _stack[s].Kind;
                            if (kind == ContextKind.Subquery || kind == ContextKind.InlineParen || kind == ContextKind.ListParen)
                            {
                                open = s;
                                break;
                            }

                            if (kind == ContextKind.Block)
                            {
                                break;
                            }
                        }

                        if (open > 0)
                        {
                            Context closing = _stack[open];
                            _stack.RemoveRange(open, _stack.Count - open);
                            if (closing.Kind != ContextKind.InlineParen)
                            {
                                Break(closing.CloseIndent, false);
                            }
                        }

                        Write(token, false);
                        _atStatementStart = false;
                        return;
                    }

                    case ",":
                        Write(token, false);
                        if (top.Kind == ContextKind.ListParen)
                        {
                            _mustBreakIndent = top.Indent;
                            _mustBreak = true;
                        }
                        else if (top.IsStatementLike && (top.Clause == "SELECT" || top.Clause == "SET" || top.Clause == "DECLARE" || top.Clause == "VALUES"))
                        {
                            _mustBreakIndent = top.Indent + 1;
                            _mustBreak = true;
                        }
                        else if (top.IsStatementLike && top.Clause == "WITH")
                        {
                            _mustBreakIndent = top.Indent;
                            _mustBreak = true;
                        }

                        return;
                    case ";":
                        Write(token, false);
                        if (top.IsStatementLike)
                        {
                            top.Clause = null;
                            top.BetweenPending = false;
                            _mustBreak = true;
                            _atStatementStart = true;
                        }

                        return;
                    default:
                        // "."
                        Write(token, false);
                        return;
                }
            }

            private int _mustBreakIndent = -1;

            /// <summary>The indent of the next line: the one a pending list break asks for, else the context's.</summary>
            private int PendingIndent()
            {
                return _mustBreak && _mustBreakIndent >= 0 ? _mustBreakIndent : Top.Indent;
            }

            private bool StartsStatement(string word, int index)
            {
                if (word == "WITH")
                {
                    return _atStatementStart;
                }

                if (!StatementStarters.Contains(word))
                {
                    return false;
                }

                string previous = PreviousWord();
                string clause = Top.Clause;
                if ((clause == "GRANT" || clause == "DENY" || clause == "REVOKE")
                    && (previous == "GRANT" || previous == "DENY" || previous == "REVOKE" || previous == "," || previous == "ON" || previous == "TO" || previous == "FROM"))
                {
                    return false; // GRANT SELECT, INSERT, EXECUTE ON ...
                }

                if (word == "IF" && previous == "ELSE")
                {
                    return false; // ELSE IF stays on one line (handled by the caller)
                }

                switch (word)
                {
                    case "SELECT":
                        // INSERT INTO t SELECT ... and UNION SELECT start a new line; "(SELECT" is handled as a subquery.
                        return true;
                    case "INSERT":
                    case "UPDATE":
                    case "DELETE":
                        return previous != "THEN" && previous != "ON" && previous != "FOR" && previous != "INSTEAD" && previous != "AFTER" && previous != "OF" && previous != ",";
                    case "SET":
                        return previous != "DELETE" && previous != "UPDATE" || Top.Clause == "UPDATE";
                    case "FETCH":
                        return previous != "ROWS" && previous != "ROW";
                    case "EXEC":
                    case "EXECUTE":
                        return previous != "WITH" && previous != "INSERT" && previous != ")" && previous != "AS";
                    case "DROP":
                    case "ALTER":
                    case "CREATE":
                        return previous != "WITH" && previous != "TO" && previous != ",";
                    case "OPEN":
                    case "CLOSE":
                        return previous != "SYMMETRIC" && previous != "MASTER";
                    case "RETURN":
                        return previous != "RETURNS";
                    default:
                        return true;
                }
            }

            private bool StartsClause(string word, int index)
            {
                if (!ClauseKeywords.Contains(word))
                {
                    return false;
                }

                string previous = PreviousWord();
                string next = NextWord(index);
                switch (word)
                {
                    case "FROM":
                        return previous != "DELETE" && previous != "DISTINCT" && previous != "SYSTEM_TIME";
                    case "INTO":
                        return previous != "INSERT" && previous != "MERGE";
                    case "JOIN":
                        return !JoinPrefixes.Contains(previous ?? string.Empty);
                    case "LEFT":
                    case "RIGHT":
                    case "FULL":
                        return next == "JOIN" || next == "OUTER" || next == "LOOP" || next == "HASH" || next == "MERGE";
                    case "INNER":
                        return true;
                    case "CROSS":
                        return next == "JOIN" || next == "APPLY";
                    case "OUTER":
                        return next == "APPLY";
                    case "WHEN":
                        return true;
                    case "OUTPUT":
                        return Top.Clause == "INSERT" || Top.Clause == "UPDATE" || Top.Clause == "DELETE" || Top.Clause == "MERGE" || Top.Clause == "SET" || Top.Clause == "WHERE" || Top.Clause == "INTO" || Top.Clause == "USING" || Top.Clause == "WHEN" || Top.Clause == "VALUES";
                    case "UNION":
                    case "EXCEPT":
                    case "INTERSECT":
                        return true;
                    case "ORDER":
                    case "GROUP":
                        return next == "BY";
                    case "WINDOW":
                        return Top.Clause == "HAVING" || Top.Clause == "GROUP" || Top.Clause == "WHERE" || Top.Clause == "FROM";
                    default:
                        return true;
                }
            }

            private static bool IsContextualStarter(string word)
            {
                return word == "THROW" || word == "OUTPUT" || word == "WINDOW";
            }

            private bool IsBeginTransaction(int index)
            {
                string next = NextWord(index);
                return next == "TRAN" || next == "TRANSACTION" || next == "DISTRIBUTED" || next == "DIALOG" || next == "CONVERSATION";
            }

            private bool IsSubqueryStart(int index)
            {
                string next = NextWord(index);
                return next == "SELECT" || next == "WITH";
            }

            /// <summary>"(" after CREATE TABLE name, DECLARE @t TABLE or RETURNS @t TABLE: one element per line.</summary>
            private bool IsColumnListStart()
            {
                int n = _emitted.Count;
                if (n == 0)
                {
                    return false;
                }

                SqlToken last = _emitted[n - 1];
                if (last.Kind == SqlTokenKind.Keyword && string.Equals(last.TextOf(_text), "TABLE", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                // Walk back over a dotted name.
                int i = n - 1;
                while (i >= 0)
                {
                    SqlToken t = _emitted[i];
                    if (t.Kind == SqlTokenKind.Identifier || t.Kind == SqlTokenKind.QuotedIdentifier || t.Kind == SqlTokenKind.DataType || t.Kind == SqlTokenKind.Function)
                    {
                        i--;
                        if (i >= 0 && _emitted[i].Kind == SqlTokenKind.Punctuation && _emitted[i].TextOf(_text) == ".")
                        {
                            i--;
                            continue;
                        }

                        break;
                    }

                    return false;
                }

                if (i < 1 || _emitted[i].Kind != SqlTokenKind.Keyword || !string.Equals(_emitted[i].TextOf(_text), "TABLE", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                string before = _emitted[i - 1].TextOf(_text).ToUpperInvariant();
                return before == "CREATE";
            }

            private bool SpaceBeforeParen()
            {
                if (_lastText == null)
                {
                    return true;
                }

                switch (_lastKind)
                {
                    case SqlTokenKind.Function:
                    case SqlTokenKind.DataType:
                        return false;
                    case SqlTokenKind.Identifier:
                    case SqlTokenKind.QuotedIdentifier:
                        // Keep the author's choice: "dbo.f(x)" and "INSERT INTO t (a)".
                        return _lastWasSeparated;
                    case SqlTokenKind.Keyword:
                        return !FunctionLikeKeywords.Contains(_lastText);
                    case SqlTokenKind.Punctuation:
                        return _lastText == "," || _lastText == ")";
                    default:
                        return true;
                }
            }

            private bool _lastWasSeparated;

            private string PreviousWord()
            {
                return _lastText == null ? null : _lastText.ToUpperInvariant();
            }

            private string NextWord(int index)
            {
                for (int j = index + 1; j < _tokens.Count; j++)
                {
                    SqlToken t = _tokens[j];
                    if (t.IsTrivia)
                    {
                        continue;
                    }

                    return t.TextOf(_text).ToUpperInvariant();
                }

                return null;
            }

            private string NextWordAfter(SqlToken token)
            {
                int index = _tokens.FindIndex(t => t.Start == token.Start);
                return index < 0 ? null : NextWord(index);
            }

            private int NewlinesBefore(int index)
            {
                int count = 0;
                for (int j = index - 1; j >= 0 && _tokens[j].Kind == SqlTokenKind.Whitespace; j--)
                {
                    count += CountNewlines(_tokens[j]);
                }

                return count;
            }

            private int NewlinesAfter(int index)
            {
                int count = 0;
                for (int j = index + 1; j < _tokens.Count && _tokens[j].Kind == SqlTokenKind.Whitespace; j++)
                {
                    count += CountNewlines(_tokens[j]);
                }

                return count + (index + 1 >= _tokens.Count ? 1 : 0);
            }

            private int CountNewlines(SqlToken whitespace)
            {
                int count = 0;
                for (int k = whitespace.Start; k < whitespace.End; k++)
                {
                    if (_text[k] == '\n')
                    {
                        count++;
                    }
                }

                return count;
            }

            private void Break(int indent, bool blankLine)
            {
                _mustBreak = false;
                _mustBreakIndent = -1;
                if (_lineHasContent)
                {
                    _out.Append(_newLine);
                    if (blankLine)
                    {
                        _out.Append(_newLine);
                    }
                }

                _lineHasContent = false;
                _lineIndent = Math.Max(0, indent);
            }

            private void Write(SqlToken token, bool spaceBefore)
            {
                string value = token.TextOf(_text);
                if (token.Kind == SqlTokenKind.Keyword)
                {
                    value = value.ToUpperInvariant();
                }
                else if (token.Kind == SqlTokenKind.BatchSeparator)
                {
                    value = value.Trim();
                }

                if (_mustBreak)
                {
                    Break(_mustBreakIndent >= 0 ? _mustBreakIndent : Top.Indent, false);
                }

                if (!_lineHasContent)
                {
                    _out.Append(' ', _lineIndent * IndentSize);
                    _out.Append(value);
                    _lineHasContent = true;
                }
                else
                {
                    bool space = spaceBefore && NeedsSpace(token, value);
                    if (!space && !CanJoin(_lastText, value))
                    {
                        space = true;
                    }

                    if (space)
                    {
                        _out.Append(' ');
                    }

                    _out.Append(value);
                }

                _lastWasSeparated = IsSeparatedFromNext(token);
                _lastText = value;
                _lastKind = token.Kind;
                _emitted.Add(token);
            }

            private bool IsSeparatedFromNext(SqlToken token)
            {
                int end = token.End;
                return end < _text.Length && char.IsWhiteSpace(_text[end]);
            }

            /// <summary>Spacing between two tokens on one line.</summary>
            private bool NeedsSpace(SqlToken token, string value)
            {
                if (_lastText == null)
                {
                    return false;
                }

                if (_lastText == "(" || _lastText == "." || _lastText == "::" || value == "::" || value == "." || value == ")")
                {
                    return false;
                }

                // A character the lexer does not know: keep the author's spacing around it.
                if (token.Kind == SqlTokenKind.Unknown)
                {
                    return token.Start > 0 && char.IsWhiteSpace(_text[token.Start - 1]);
                }

                if (_lastKind == SqlTokenKind.Unknown)
                {
                    return _lastWasSeparated;
                }

                if (token.Kind == SqlTokenKind.Operator && (value == "-" || value == "+" || value == "~") == false)
                {
                    return true;
                }

                // Unary + - ~: no space after them when they follow an operator, "(", ",", a keyword or nothing.
                if (_lastKind == SqlTokenKind.Operator && (_lastText == "-" || _lastText == "+" || _lastText == "~") && IsUnaryPosition())
                {
                    return false;
                }

                return true;
            }

            private bool IsUnaryPosition()
            {
                int n = _emitted.Count;
                if (n < 2)
                {
                    return true;
                }

                SqlToken before = _emitted[n - 2];
                string text = before.TextOf(_text);
                if (before.Kind == SqlTokenKind.Operator)
                {
                    return true;
                }

                if (before.Kind == SqlTokenKind.Punctuation)
                {
                    return text == "(" || text == "," || text == ";";
                }

                if (before.Kind == SqlTokenKind.Keyword)
                {
                    string upper = text.ToUpperInvariant();
                    return upper != "END" && upper != "NULL";
                }

                return false;
            }

            /// <summary>True when writing <paramref name="next"/> right after <paramref name="previous"/> lexes as the same two tokens.</summary>
            private static bool CanJoin(string previous, string next)
            {
                if (previous == null || next.Length == 0)
                {
                    return true;
                }

                char a = previous[previous.Length - 1];
                char b = next[0];
                if (SqlLexer.IsIdentifierPart(a) && (SqlLexer.IsIdentifierPart(b) || b == '\'' || b == '"' || b == '['))
                {
                    return false;
                }

                string joined = previous.Length > 64 || next.Length > 64
                    ? previous.Substring(Math.Max(0, previous.Length - 2)) + next.Substring(0, Math.Min(2, next.Length))
                    : previous + next;
                int split = previous.Length > 64 || next.Length > 64 ? Math.Min(2, previous.Length) : previous.Length;
                List<SqlToken> tokens = SqlLexer.Tokenize(joined);
                return tokens.Count >= 2 && tokens[0].Length == split && tokens[0].Kind != SqlTokenKind.Whitespace;
            }

            private static string TrimLineEnds(string text)
            {
                var builder = new StringBuilder(text.Length);
                int start = 0;
                while (start <= text.Length)
                {
                    int end = text.IndexOf('\n', start);
                    if (end < 0)
                    {
                        builder.Append(text.Substring(start).TrimEnd(' ', '\t'));
                        break;
                    }

                    int contentEnd = end > start && text[end - 1] == '\r' ? end - 1 : end;
                    builder.Append(text, start, contentEnd - start);
                    int trim = builder.Length;
                    while (trim > 0 && (builder[trim - 1] == ' ' || builder[trim - 1] == '\t'))
                    {
                        trim--;
                    }

                    builder.Length = trim;
                    builder.Append(text, contentEnd, end + 1 - contentEnd);
                    start = end + 1;
                }

                return builder.ToString();
            }
        }
    }
}
