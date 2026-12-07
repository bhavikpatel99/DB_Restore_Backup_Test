using System;
using System.Collections.Generic;

namespace DatabaseBackupRestoreTool.Business.SqlText
{
    public enum SqlTokenKind
    {
        Whitespace,
        LineComment,
        BlockComment,

        /// <summary>'text' or N'text' ('' inside is an escaped quote). May span lines.</summary>
        String,

        /// <summary>[name] or "name".</summary>
        QuotedIdentifier,

        Identifier,

        /// <summary>A reserved T-SQL keyword (can never be an unquoted identifier).</summary>
        Keyword,

        /// <summary>A data type name (int, nvarchar, ...). Not reserved: it can also be a column name.</summary>
        DataType,

        /// <summary>A built-in function name (GETDATE, COUNT, ...). Not reserved.</summary>
        Function,

        /// <summary>@name or @@name.</summary>
        Variable,

        /// <summary>123, 1.5, 2E10, $12.50, 0x1F.</summary>
        Number,

        Operator,

        /// <summary>( ) , ; .</summary>
        Punctuation,

        /// <summary>A GO line (batch separator, optionally with a repeat count), without its line break.</summary>
        BatchSeparator,

        /// <summary>A character that starts no token (for example an unterminated quote's opening character never is: it
        /// becomes a String up to the end of the text).</summary>
        Unknown
    }

    public struct SqlToken
    {
        public SqlToken(SqlTokenKind kind, int start, int length)
        {
            Kind = kind;
            Start = start;
            Length = length;
        }

        public SqlTokenKind Kind { get; }

        public int Start { get; }

        public int Length { get; }

        public int End => Start + Length;

        public string TextOf(string text)
        {
            return text.Substring(Start, Length);
        }

        public bool IsTrivia => Kind == SqlTokenKind.Whitespace || Kind == SqlTokenKind.LineComment || Kind == SqlTokenKind.BlockComment;

        public override string ToString()
        {
            return Kind + "@" + Start + "+" + Length;
        }
    }

    /// <summary>
    /// A fast T-SQL tokenizer for the editor: syntax colouring, formatting, completion and batch boundaries. It never
    /// fails: every character belongs to exactly one token, and the tokens cover the text without gaps, so the
    /// text can always be rebuilt from them. It follows the SQL Server rules that matter for colouring and for
    /// keeping text intact: nested block comments, '' and ]] escapes, N'' strings, and GO only on a line of its own
    /// (optionally with a repeat count and a comment), as in sqlcmd and SSMS.
    /// </summary>
    public static class SqlLexer
    {
        public static List<SqlToken> Tokenize(string text)
        {
            text = text ?? string.Empty;
            var tokens = new List<SqlToken>(Math.Max(16, text.Length / 4));
            int i = 0;
            int n = text.Length;
            bool lineStart = true;
            while (i < n)
            {
                if (lineStart)
                {
                    int goEnd = MatchBatchSeparator(text, i);
                    if (goEnd > i)
                    {
                        // Leading whitespace of the GO line stays whitespace.
                        int goStart = i;
                        while (goStart < goEnd && (text[goStart] == ' ' || text[goStart] == '\t'))
                        {
                            goStart++;
                        }

                        if (goStart > i)
                        {
                            tokens.Add(new SqlToken(SqlTokenKind.Whitespace, i, goStart - i));
                        }

                        tokens.Add(new SqlToken(SqlTokenKind.BatchSeparator, goStart, goEnd - goStart));
                        i = goEnd;
                        lineStart = false;
                        continue;
                    }
                }

                char c = text[i];
                int start = i;
                SqlTokenKind kind;
                if (c == '\r' || c == '\n' || c == ' ' || c == '\t' || c == '\f' || c == '\v' || char.IsWhiteSpace(c))
                {
                    while (i < n && char.IsWhiteSpace(text[i]))
                    {
                        if (text[i] == '\n')
                        {
                            i++;
                            break;
                        }

                        i++;
                    }

                    tokens.Add(new SqlToken(SqlTokenKind.Whitespace, start, i - start));
                    lineStart = text[i - 1] == '\n';
                    continue;
                }

                if (c == '-' && i + 1 < n && text[i + 1] == '-')
                {
                    i += 2;
                    while (i < n && text[i] != '\n' && text[i] != '\r')
                    {
                        i++;
                    }

                    kind = SqlTokenKind.LineComment;
                }
                else if (c == '/' && i + 1 < n && text[i + 1] == '*')
                {
                    i = EndOfBlockComment(text, i);
                    kind = SqlTokenKind.BlockComment;
                }
                else if (c == '\'')
                {
                    i = EndOfQuoted(text, i, '\'');
                    kind = SqlTokenKind.String;
                }
                else if ((c == 'N' || c == 'n') && i + 1 < n && text[i + 1] == '\'')
                {
                    i = EndOfQuoted(text, i + 1, '\'');
                    kind = SqlTokenKind.String;
                }
                else if (c == '[')
                {
                    i = EndOfQuoted(text, i, ']');
                    kind = SqlTokenKind.QuotedIdentifier;
                }
                else if (c == '"')
                {
                    i = EndOfQuoted(text, i, '"');
                    kind = SqlTokenKind.QuotedIdentifier;
                }
                else if (c == '@')
                {
                    i++;
                    if (i < n && text[i] == '@')
                    {
                        i++;
                    }

                    while (i < n && IsIdentifierPart(text[i]))
                    {
                        i++;
                    }

                    kind = SqlTokenKind.Variable;
                }
                else if (c == '0' && i + 1 < n && (text[i + 1] == 'x' || text[i + 1] == 'X'))
                {
                    i += 2;
                    while (i < n && IsHexDigit(text[i]))
                    {
                        i++;
                    }

                    kind = SqlTokenKind.Number;
                }
                else if (char.IsDigit(c) || (c == '.' && i + 1 < n && char.IsDigit(text[i + 1])) || (c == '$' && i + 1 < n && (char.IsDigit(text[i + 1]) || text[i + 1] == '.')))
                {
                    i = EndOfNumber(text, i);
                    kind = SqlTokenKind.Number;
                }
                else if (IsIdentifierStart(c) || (c == '$' && i + 1 < n && char.IsLetter(text[i + 1])))
                {
                    // $action, $identity, $rowguid, $partition are pseudo-columns: one identifier.
                    i++;
                    while (i < n && IsIdentifierPart(text[i]))
                    {
                        i++;
                    }

                    kind = Classify(text.Substring(start, i - start));
                }
                else if (c == '(' || c == ')' || c == ',' || c == ';' || c == '.')
                {
                    i++;
                    kind = SqlTokenKind.Punctuation;
                }
                else if (IsOperatorChar(c))
                {
                    i++;
                    // Two-character operators: <> != !< !> <= >= += -= *= /= %= &= |= ^= ::
                    if (i < n)
                    {
                        char d = text[i];
                        if ((d == '=' && "<>!+-*/%&|^".IndexOf(c) >= 0) || (c == '<' && d == '>') || (c == '!' && (d == '<' || d == '>')) || (c == ':' && d == ':'))
                        {
                            // "-=" and "/=" would never start a comment: comments were checked above.
                            i++;
                        }
                    }

                    kind = SqlTokenKind.Operator;
                }
                else
                {
                    i++;
                    kind = SqlTokenKind.Unknown;
                }

                tokens.Add(new SqlToken(kind, start, i - start));
                lineStart = false;
            }

            return tokens;
        }

        /// <summary>The tokens without whitespace and comments.</summary>
        public static List<SqlToken> Significant(IEnumerable<SqlToken> tokens)
        {
            var list = new List<SqlToken>();
            foreach (SqlToken token in tokens)
            {
                if (!token.IsTrivia)
                {
                    list.Add(token);
                }
            }

            return list;
        }

        public static SqlTokenKind Classify(string word)
        {
            if (SqlKeywords.IsReserved(word))
            {
                return SqlTokenKind.Keyword;
            }

            if (SqlKeywords.IsDataType(word))
            {
                return SqlTokenKind.DataType;
            }

            return SqlKeywords.IsFunction(word) ? SqlTokenKind.Function : SqlTokenKind.Identifier;
        }

        public static bool IsIdentifierStart(char c)
        {
            return char.IsLetter(c) || c == '_' || c == '#';
        }

        public static bool IsIdentifierPart(char c)
        {
            return char.IsLetterOrDigit(c) || c == '_' || c == '#' || c == '@' || c == '$';
        }

        /// <summary>
        /// When a GO batch separator line starts at <paramref name="lineStart"/>, the end of it (before the line break);
        /// otherwise <paramref name="lineStart"/>. The line is: optional spaces, GO, optional spaces and a repeat count,
        /// optional spaces and a -- comment.
        /// </summary>
        public static int MatchBatchSeparator(string text, int lineStart)
        {
            int n = text.Length;
            int i = lineStart;
            while (i < n && (text[i] == ' ' || text[i] == '\t'))
            {
                i++;
            }

            if (i + 1 >= n || (text[i] != 'G' && text[i] != 'g') || (text[i + 1] != 'O' && text[i + 1] != 'o'))
            {
                return lineStart;
            }

            i += 2;
            if (i < n && IsIdentifierPart(text[i]))
            {
                return lineStart; // GOTO, GOAL, ...
            }

            int j = i;
            while (j < n && (text[j] == ' ' || text[j] == '\t'))
            {
                j++;
            }

            if (j < n && char.IsDigit(text[j]) && j > i)
            {
                while (j < n && char.IsDigit(text[j]))
                {
                    j++;
                }

                while (j < n && (text[j] == ' ' || text[j] == '\t'))
                {
                    j++;
                }
            }

            if (j + 1 < n && text[j] == '-' && text[j + 1] == '-')
            {
                while (j < n && text[j] != '\n' && text[j] != '\r')
                {
                    j++;
                }
            }

            if (j < n && text[j] != '\n' && text[j] != '\r')
            {
                return lineStart; // something else follows on the line
            }

            return j;
        }

        private static int EndOfBlockComment(string text, int i)
        {
            int n = text.Length;
            int depth = 0;
            while (i < n)
            {
                if (text[i] == '/' && i + 1 < n && text[i + 1] == '*')
                {
                    depth++;
                    i += 2;
                }
                else if (text[i] == '*' && i + 1 < n && text[i + 1] == '/')
                {
                    depth--;
                    i += 2;
                    if (depth == 0)
                    {
                        return i;
                    }
                }
                else
                {
                    i++;
                }
            }

            return n;
        }

        /// <summary>From an opening quote at <paramref name="i"/> to after the closing one (doubled quotes are escapes).</summary>
        private static int EndOfQuoted(string text, int i, char close)
        {
            int n = text.Length;
            i++;
            while (i < n)
            {
                if (text[i] == close)
                {
                    if (i + 1 < n && text[i + 1] == close)
                    {
                        i += 2;
                        continue;
                    }

                    return i + 1;
                }

                i++;
            }

            return n;
        }

        private static int EndOfNumber(string text, int i)
        {
            int n = text.Length;
            if (text[i] == '$')
            {
                i++;
            }

            while (i < n && char.IsDigit(text[i]))
            {
                i++;
            }

            if (i < n && text[i] == '.')
            {
                i++;
                while (i < n && char.IsDigit(text[i]))
                {
                    i++;
                }
            }

            if (i < n && (text[i] == 'e' || text[i] == 'E'))
            {
                int j = i + 1;
                if (j < n && (text[j] == '+' || text[j] == '-'))
                {
                    j++;
                }

                if (j < n && char.IsDigit(text[j]))
                {
                    i = j;
                    while (i < n && char.IsDigit(text[i]))
                    {
                        i++;
                    }
                }
            }

            return i;
        }

        private static bool IsHexDigit(char c)
        {
            return (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
        }

        private static bool IsOperatorChar(char c)
        {
            return "+-*/%=<>!&|^~:".IndexOf(c) >= 0;
        }
    }
}
