using System;
using System.Collections.Generic;
using System.Text;

namespace DatabaseBackupRestoreTool.Business.SqlText
{
    /// <summary>The text after an edit and the selection to show.</summary>
    public sealed class SqlEditResult
    {
        public SqlEditResult(string text, int selectionStart, int selectionLength)
        {
            Text = text;
            SelectionStart = selectionStart;
            SelectionLength = selectionLength;
        }

        public string Text { get; }

        public int SelectionStart { get; }

        public int SelectionLength { get; }
    }

    public sealed class SqlFindOptions
    {
        public bool MatchCase { get; set; }

        public bool WholeWord { get; set; }

        public bool Backwards { get; set; }

        /// <summary>Continue from the other end of the text when nothing is found.</summary>
        public bool Wrap { get; set; } = true;
    }

    /// <summary>A range of the editor text: [Start, Start + Length).</summary>
    public struct SqlTextRange
    {
        public SqlTextRange(int start, int length)
        {
            Start = start;
            Length = length;
        }

        public int Start { get; }

        public int Length { get; }

        public int End => Start + Length;
    }

    /// <summary>
    /// Editor commands that work on plain text, so that they can be unit tested without a window: comment and
    /// uncomment, indent and outdent, auto-indent, find and replace, and the batch (GO-separated) at the caret.
    /// Line breaks are "\n" (what a RichTextBox uses); "\r\n" also works.
    /// </summary>
    public static class SqlEditing
    {
        public const string IndentUnit = "    ";
        public const string CommentPrefix = "-- ";

        /// <summary>
        /// Adds "-- " to every line the selection touches, at the smallest indentation among them (blank lines are left
        /// alone). The result selects the whole lines.
        /// </summary>
        public static SqlEditResult Comment(string text, int selectionStart, int selectionLength)
        {
            text = text ?? string.Empty;
            SqlTextRange lines = SelectedLines(text, selectionStart, selectionLength);
            List<string> parts = SplitLines(text.Substring(lines.Start, lines.Length));
            int minIndent = int.MaxValue;
            foreach (string line in parts)
            {
                if (line.Trim().Length > 0)
                {
                    minIndent = Math.Min(minIndent, LeadingWhitespace(line).Length);
                }
            }

            if (minIndent == int.MaxValue)
            {
                return new SqlEditResult(text, selectionStart, selectionLength);
            }

            var builder = new StringBuilder();
            foreach (string line in parts)
            {
                builder.Append(line.Trim().Length == 0 ? line : line.Substring(0, minIndent) + CommentPrefix + line.Substring(minIndent));
            }

            return Replace(text, lines, builder.ToString());
        }

        /// <summary>Removes the leading "--" (and one space after it) from every selected line that starts with one.</summary>
        public static SqlEditResult Uncomment(string text, int selectionStart, int selectionLength)
        {
            text = text ?? string.Empty;
            SqlTextRange lines = SelectedLines(text, selectionStart, selectionLength);
            List<string> parts = SplitLines(text.Substring(lines.Start, lines.Length));
            var builder = new StringBuilder();
            bool changed = false;
            foreach (string line in parts)
            {
                string indent = LeadingWhitespace(line);
                if (line.Length >= indent.Length + 2 && line[indent.Length] == '-' && line[indent.Length + 1] == '-')
                {
                    int remove = 2;
                    if (line.Length > indent.Length + 2 && line[indent.Length + 2] == ' ')
                    {
                        remove = 3;
                    }

                    builder.Append(indent).Append(line.Substring(indent.Length + remove));
                    changed = true;
                }
                else
                {
                    builder.Append(line);
                }
            }

            return changed ? Replace(text, lines, builder.ToString()) : new SqlEditResult(text, selectionStart, selectionLength);
        }

        /// <summary>Adds (or, with <paramref name="outdent"/>, removes) one indentation step on every selected line.</summary>
        public static SqlEditResult Indent(string text, int selectionStart, int selectionLength, bool outdent)
        {
            text = text ?? string.Empty;
            SqlTextRange lines = SelectedLines(text, selectionStart, selectionLength);
            List<string> parts = SplitLines(text.Substring(lines.Start, lines.Length));
            var builder = new StringBuilder();
            foreach (string line in parts)
            {
                if (!outdent)
                {
                    builder.Append(line.Trim().Length == 0 ? line : IndentUnit + line);
                    continue;
                }

                int remove = 0;
                if (line.Length > 0 && line[0] == '\t')
                {
                    remove = 1;
                }
                else
                {
                    while (remove < IndentUnit.Length && remove < line.Length && line[remove] == ' ')
                    {
                        remove++;
                    }
                }

                builder.Append(line.Substring(remove));
            }

            return Replace(text, lines, builder.ToString());
        }

        /// <summary>
        /// The indentation for a new line typed at <paramref name="caret"/>: the indentation of the current line, one step
        /// more after BEGIN or an open parenthesis at the end of the text before the caret.
        /// </summary>
        public static string AutoIndent(string text, int caret)
        {
            text = text ?? string.Empty;
            caret = Clamp(caret, 0, text.Length);
            int lineStart = LineStartOf(text, caret);
            string before = text.Substring(lineStart, caret - lineStart);
            string indent = LeadingWhitespace(before);
            List<SqlToken> tokens = SqlLexer.Significant(SqlLexer.Tokenize(before));
            if (tokens.Count > 0)
            {
                string last = tokens[tokens.Count - 1].TextOf(before);
                if (last == "(" || string.Equals(last, "BEGIN", StringComparison.OrdinalIgnoreCase)
                    || (tokens.Count >= 2 && string.Equals(tokens[tokens.Count - 2].TextOf(before), "BEGIN", StringComparison.OrdinalIgnoreCase)
                        && (string.Equals(last, "TRY", StringComparison.OrdinalIgnoreCase) || string.Equals(last, "CATCH", StringComparison.OrdinalIgnoreCase))))
                {
                    indent += IndentUnit;
                }
            }

            return indent;
        }

        /// <summary>The next match of <paramref name="search"/> from <paramref name="from"/> (backwards: before it), or -1.</summary>
        public static int Find(string text, string search, int from, SqlFindOptions options)
        {
            text = text ?? string.Empty;
            options = options ?? new SqlFindOptions();
            if (string.IsNullOrEmpty(search) || search.Length > text.Length)
            {
                return -1;
            }

            from = Clamp(from, 0, text.Length);
            int found = options.Backwards ? FindBackward(text, search, from, options) : FindForward(text, search, from, options);
            if (found < 0 && options.Wrap)
            {
                found = options.Backwards ? FindBackward(text, search, text.Length, options) : FindForward(text, search, 0, options);
            }

            return found;
        }

        /// <summary>Replaces every match; returns the new text and the number of replacements.</summary>
        public static string ReplaceAll(string text, string search, string replacement, SqlFindOptions options, out int count)
        {
            text = text ?? string.Empty;
            replacement = replacement ?? string.Empty;
            count = 0;
            if (string.IsNullOrEmpty(search))
            {
                return text;
            }

            var forward = new SqlFindOptions { MatchCase = options != null && options.MatchCase, WholeWord = options != null && options.WholeWord, Wrap = false };
            var builder = new StringBuilder(text.Length);
            int position = 0;
            while (true)
            {
                int match = FindForward(text, search, position, forward);
                if (match < 0)
                {
                    break;
                }

                builder.Append(text, position, match - position).Append(replacement);
                position = match + search.Length;
                count++;
            }

            builder.Append(text, position, text.Length - position);
            return builder.ToString();
        }

        public static bool IsMatchAt(string text, string search, int index, SqlFindOptions options)
        {
            if (string.IsNullOrEmpty(search) || index < 0 || index + search.Length > text.Length)
            {
                return false;
            }

            StringComparison comparison = options != null && options.MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            if (string.Compare(text, index, search, 0, search.Length, comparison) != 0)
            {
                return false;
            }

            if (options == null || !options.WholeWord)
            {
                return true;
            }

            bool startOk = index == 0 || !SqlLexer.IsIdentifierPart(text[index - 1]) || !SqlLexer.IsIdentifierPart(search[0]);
            int end = index + search.Length;
            bool endOk = end >= text.Length || !SqlLexer.IsIdentifierPart(text[end]) || !SqlLexer.IsIdentifierPart(search[search.Length - 1]);
            return startOk && endOk;
        }

        /// <summary>
        /// The batch (the text between GO lines) that contains <paramref name="caret"/>. A caret on a GO line belongs to
        /// the batch before it. The range never includes GO lines.
        /// </summary>
        public static SqlTextRange CurrentBatch(string text, int caret)
        {
            text = text ?? string.Empty;
            caret = Clamp(caret, 0, text.Length);
            int start = 0;
            foreach (SqlToken token in SqlLexer.Tokenize(text))
            {
                if (token.Kind != SqlTokenKind.BatchSeparator)
                {
                    continue;
                }

                int goLineStart = LineStartOf(text, token.Start);
                if (caret <= token.End)
                {
                    return new SqlTextRange(start, goLineStart - start);
                }

                start = token.End;
                if (start < text.Length && text[start] == '\r')
                {
                    start++;
                }

                if (start < text.Length && text[start] == '\n')
                {
                    start++;
                }
            }

            return new SqlTextRange(start, text.Length - start);
        }

        /// <summary>Zero-based line number of <paramref name="offset"/>.</summary>
        public static int LineOf(string text, int offset)
        {
            text = text ?? string.Empty;
            offset = Clamp(offset, 0, text.Length);
            int line = 0;
            for (int i = 0; i < offset; i++)
            {
                if (text[i] == '\n')
                {
                    line++;
                }
            }

            return line;
        }

        public static int LineStartOf(string text, int offset)
        {
            offset = Clamp(offset, 0, text.Length);
            int start = offset > 0 ? text.LastIndexOf('\n', offset - 1) : -1;
            return start + 1;
        }

        /// <summary>Whole lines touched by a selection (a selection that ends at the start of a line does not include that line).</summary>
        public static SqlTextRange SelectedLines(string text, int selectionStart, int selectionLength)
        {
            text = text ?? string.Empty;
            int start = Clamp(selectionStart, 0, text.Length);
            int end = Clamp(selectionStart + Math.Max(0, selectionLength), start, text.Length);
            if (end > start && text[end - 1] == '\n')
            {
                end--;
            }

            int lineStart = LineStartOf(text, start);
            int lineEnd = text.IndexOf('\n', end);
            lineEnd = lineEnd < 0 ? text.Length : lineEnd;
            if (lineEnd > lineStart && text[lineEnd - 1] == '\r')
            {
                lineEnd--;
            }

            return new SqlTextRange(lineStart, lineEnd - lineStart);
        }

        private static SqlEditResult Replace(string text, SqlTextRange range, string replacement)
        {
            string result = text.Substring(0, range.Start) + replacement + text.Substring(range.End);
            return new SqlEditResult(result, range.Start, replacement.Length);
        }

        /// <summary>Splits keeping the line breaks with their lines, so joining the parts gives the text back.</summary>
        private static List<string> SplitLines(string text)
        {
            var lines = new List<string>();
            int start = 0;
            while (start <= text.Length)
            {
                int end = text.IndexOf('\n', start);
                if (end < 0)
                {
                    lines.Add(text.Substring(start));
                    break;
                }

                lines.Add(text.Substring(start, end + 1 - start));
                start = end + 1;
            }

            return lines;
        }

        private static string LeadingWhitespace(string line)
        {
            int i = 0;
            while (i < line.Length && (line[i] == ' ' || line[i] == '\t'))
            {
                i++;
            }

            return line.Substring(0, i);
        }

        private static int FindForward(string text, string search, int from, SqlFindOptions options)
        {
            for (int i = from; i + search.Length <= text.Length; i++)
            {
                if (IsMatchAt(text, search, i, options))
                {
                    return i;
                }
            }

            return -1;
        }

        private static int FindBackward(string text, string search, int before, SqlFindOptions options)
        {
            for (int i = Math.Min(before - 1, text.Length - search.Length); i >= 0; i--)
            {
                if (IsMatchAt(text, search, i, options))
                {
                    return i;
                }
            }

            return -1;
        }

        private static int Clamp(int value, int min, int max)
        {
            return value < min ? min : value > max ? max : value;
        }
    }
}
