using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Reporting;

namespace DatabaseBackupRestoreTool.UI.Controls
{
    /// <summary>
    /// Builds RTF for read-only previews: T-SQL syntax colouring (keywords, comments, strings, GO separators)
    /// and unified-diff colouring. Generating RTF in one pass is much faster than colouring a RichTextBox
    /// selection by selection.
    /// </summary>
    internal static class SqlRtfRenderer
    {
        /// <summary>Larger texts are shown without colouring.</summary>
        public const int MaxHighlightChars = 400 * 1024;

        private static readonly HashSet<string> Keywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ADD", "ALTER", "AND", "AS", "ASC", "AUTHORIZATION", "BACKUP", "BEGIN", "BETWEEN", "BREAK", "BY", "CASCADE", "CASE", "CATCH",
            "CHECK", "CLOSE", "CLUSTERED", "COLLATE", "COLUMN", "COMMIT", "CONSTRAINT", "CONTINUE", "CREATE", "CROSS", "CURSOR", "DATABASE",
            "DEALLOCATE", "DECLARE", "DEFAULT", "DELETE", "DENY", "DESC", "DISTINCT", "DROP", "ELSE", "END", "EXCEPT", "EXEC", "EXECUTE",
            "EXISTS", "FETCH", "FOR", "FOREIGN", "FROM", "FULL", "FUNCTION", "GOTO", "GRANT", "GROUP", "HAVING", "IDENTITY", "IF", "IN",
            "INDEX", "INNER", "INSERT", "INTERSECT", "INTO", "IS", "JOIN", "KEY", "LEFT", "LIKE", "MERGE", "NOCHECK", "NONCLUSTERED", "NOT",
            "NULL", "OF", "OFF", "ON", "OPEN", "OR", "ORDER", "OUTER", "OUTPUT", "OVER", "PRIMARY", "PRINT", "PROC", "PROCEDURE", "RAISERROR",
            "REFERENCES", "RESTORE", "RETURN", "RETURNS", "REVOKE", "RIGHT", "ROLLBACK", "SCHEMA", "SELECT", "SET", "TABLE", "THEN", "THROW",
            "TOP", "TRAN", "TRANSACTION", "TRIGGER", "TRUNCATE", "TRY", "UNION", "UNIQUE", "UPDATE", "USE", "VALUES", "VIEW", "WHEN", "WHERE",
            "WHILE", "WITH", "NOCOUNT", "XACT_ABORT", "OUTPUT", "INT", "BIGINT", "SMALLINT", "TINYINT", "BIT", "DECIMAL", "NUMERIC", "MONEY",
            "FLOAT", "REAL", "DATE", "DATETIME", "DATETIME2", "DATETIMEOFFSET", "TIME", "CHAR", "VARCHAR", "NCHAR", "NVARCHAR", "TEXT",
            "NTEXT", "BINARY", "VARBINARY", "UNIQUEIDENTIFIER", "XML", "MAX", "ROWVERSION", "SYSNAME", "OBJECT_ID", "QUOTED_IDENTIFIER", "ANSI_NULLS"
        };

        private static readonly Color KeywordColor = Color.FromArgb(29, 78, 216);
        private static readonly Color CommentColor = Color.FromArgb(21, 128, 61);
        private static readonly Color StringColor = Color.FromArgb(185, 28, 28);
        private static readonly Color BatchColor = Color.FromArgb(124, 58, 237);
        private static readonly Color TextColor = Color.FromArgb(15, 23, 42);
        private static readonly Color MutedColor = Color.FromArgb(100, 116, 139);
        private static readonly Color WarningColor = Color.FromArgb(180, 83, 9);

        // Colour table indexes (1-based in RTF).
        private const int CText = 1, CKeyword = 2, CComment = 3, CString = 4, CBatch = 5, CMuted = 6, CWarning = 7;

        public static string Sql(string text)
        {
            var rtf = Begin();
            var lines = (text ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            int blockCommentDepth = 0;
            foreach (string line in lines)
            {
                if (blockCommentDepth == 0 && IsBatchSeparator(line))
                {
                    rtf.Append(@"\cf").Append(CBatch).Append(@"\b ");
                    Escape(rtf, line);
                    rtf.Append(@"\b0\cf").Append(CText).Append(@" \par").Append('\n');
                    continue;
                }

                AppendSqlLine(rtf, line, ref blockCommentDepth);
                rtf.Append(@"\par").Append('\n');
            }

            return End(rtf);
        }

        public static string Plain(string text)
        {
            var rtf = Begin();
            foreach (string line in (text ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                Escape(rtf, line);
                rtf.Append(@"\par").Append('\n');
            }

            return End(rtf);
        }

        /// <summary>Unified diff: '+' green, '-' red, '@@' purple, header lines muted.</summary>
        public static string Diff(string unified)
        {
            var rtf = Begin();
            foreach (string line in (unified ?? string.Empty).Replace("\r\n", "\n").Split('\n'))
            {
                int color = line.StartsWith("+++", StringComparison.Ordinal) || line.StartsWith("---", StringComparison.Ordinal) ? CMuted
                    : line.StartsWith("+", StringComparison.Ordinal) ? CComment
                    : line.StartsWith("-", StringComparison.Ordinal) ? CString
                    : line.StartsWith("@@", StringComparison.Ordinal) ? CBatch
                    : CText;
                rtf.Append(@"\cf").Append(color).Append(' ');
                Escape(rtf, line);
                rtf.Append(@"\par").Append('\n');
            }

            return End(rtf);
        }

        /// <summary>Execution log: errors red, warnings orange, server output (PRINT) purple, information dark.</summary>
        public static string Log(IEnumerable<ExecutionLogRecord> entries)
        {
            var rtf = Begin();
            rtf.Append(@"\fs16 ");
            foreach (ExecutionLogRecord entry in entries)
            {
                int color = entry.Level == ExecutionLogLevel.Error ? CString
                    : entry.Level == ExecutionLogLevel.Warning ? CWarning
                    : entry.Level == ExecutionLogLevel.Output ? CBatch
                    : CText;
                rtf.Append(@"\cf").Append(CMuted).Append(' ');
                Escape(rtf, entry.LoggedUtc.ToLocalTime().ToString("HH:mm:ss", CultureInfo.CurrentCulture) + "  ");
                rtf.Append(@"\cf").Append(color).Append(' ');
                if (entry.Level == ExecutionLogLevel.Error)
                {
                    rtf.Append(@"\b ");
                }

                string[] lines = (entry.Message ?? string.Empty).Replace("\r\n", "\n").Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    Escape(rtf, (i == 0 ? FormatLogPrefix(entry) : "          ") + lines[i]);
                    rtf.Append(@"\par").Append('\n');
                }

                if (entry.Level == ExecutionLogLevel.Error)
                {
                    rtf.Append(@"\b0 ");
                }
            }

            return End(rtf);
        }

        /// <summary>Plain text of a log, as saved to a file.</summary>
        public static string LogText(IEnumerable<ExecutionLogRecord> entries)
        {
            var text = new StringBuilder();
            foreach (ExecutionLogRecord entry in entries)
            {
                text.Append(entry.LoggedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture)).Append("  ")
                    .Append(entry.Level.ToString().ToUpperInvariant().PadRight(11)).Append(' ')
                    .Append(entry.ScriptSequence.HasValue ? "#" + entry.ScriptSequence.Value.ToString(CultureInfo.InvariantCulture) + "  " : string.Empty)
                    .AppendLine((entry.Message ?? string.Empty).Replace("\r\n", "\n").Replace("\n", Environment.NewLine + "    "));
            }

            return text.ToString();
        }

        /// <summary>Warnings of an execution review: titles in bold (orange when they need attention), details below.</summary>
        public static string Warnings(IEnumerable<ExecutionWarning> warnings)
        {
            var rtf = Begin();
            rtf.Append(@"\f1\fs18 ");
            bool any = false;
            foreach (ExecutionWarning warning in warnings)
            {
                any = true;
                rtf.Append(@"\li0\cf").Append(warning.Level == ExecutionWarningLevel.Attention ? CWarning : CText).Append(@"\b ");
                Escape(rtf, (warning.Level == ExecutionWarningLevel.Attention ? "\u25B2 " : "\u2022 ") + warning.Title);
                rtf.Append(@"\b0\cf").Append(CMuted).Append(@" \par").Append('\n');
                foreach (string line in (warning.Detail ?? string.Empty).Replace("\r\n", "\n").Split('\n'))
                {
                    if (line.Length == 0)
                    {
                        continue;
                    }

                    Escape(rtf, "      " + line);
                    rtf.Append(@"\par").Append('\n');
                }

                rtf.Append(@"\cf").Append(CText).Append(@"\fs8\par\fs18").Append('\n');
            }

            if (!any)
            {
                rtf.Append(@"\cf").Append(CComment).Append(' ');
                Escape(rtf, "No warnings.");
                rtf.Append(@"\par");
            }

            return End(rtf);
        }

        /// <summary>Check results: level 0 ok (green tick), 1 information, 2 warning (orange), 3 error (red).</summary>
        public static string Checks(IEnumerable<KeyValuePair<int, string>> items)
        {
            var rtf = Begin();
            rtf.Append(@"\f1\fs17 ");
            foreach (KeyValuePair<int, string> item in items)
            {
                int color = item.Key == 0 ? CComment : item.Key == 2 ? CWarning : item.Key == 3 ? CString : CMuted;
                string symbol = item.Key == 0 ? "\u2714" : item.Key == 2 ? "\u26A0" : item.Key == 3 ? "\u2716" : "\u2139";
                rtf.Append(@"\cf").Append(color).Append(item.Key == 3 ? @"\b " : " ");
                Escape(rtf, symbol + "  ");
                rtf.Append(@"\cf").Append(item.Key == 1 ? CMuted : CText).Append(' ');
                Escape(rtf, item.Value);
                rtf.Append(item.Key == 3 ? @"\b0" : string.Empty).Append(@"\par").Append('\n');
            }

            return End(rtf);
        }

        /// <summary>
        /// The summary of a report: title, subtitle, then each field section with its label and value (values coloured
        /// by their meaning); tables are mentioned with their row count.
        /// </summary>
        public static string ReportSummary(ReportDocument document)
        {
            var rtf = Begin();
            rtf.Append(@"\f1\fs18 ");
            rtf.Append(@"\b\fs24\cf1 ");
            Escape(rtf, document.Title ?? "Report");
            rtf.Append(@"\b0\fs18\par").Append('\n');
            if (!string.IsNullOrEmpty(document.Subtitle))
            {
                Colored(rtf, CMuted, document.Subtitle);
                rtf.Append(@"\par").Append('\n');
            }

            foreach (ReportSection section in document.Sections)
            {
                var fields = section as ReportFieldsSection;
                var table = section as ReportTableSection;
                if (fields != null)
                {
                    rtf.Append(@"\pard\sb160\sa40\b\fs20\cf1 ");
                    Escape(rtf, fields.Title ?? string.Empty);
                    rtf.Append(@"\b0\fs18\par").Append('\n');
                    // Labels are padded in a fixed-width font so the values line up in any RichTextBox (tab stops are not
                    // honoured everywhere).
                    int labelWidth = Math.Min(24, fields.Fields.Count == 0 ? 0 : fields.Fields.Max(f => (f.Label ?? string.Empty).Length) + 2);
                    foreach (ReportField field in fields.Fields)
                    {
                        string value = ReportFormatting.DisplayValue(field.Value, document.TimeZone);
                        rtf.Append(@"\pard\sa20\f0\fs17\cf").Append(CMuted).Append(' ');
                        Escape(rtf, (field.Label ?? string.Empty).PadRight(labelWidth));
                        rtf.Append(@"\f1\fs18\cf").Append(ToneColor(field.Tone, CText));
                        bool strong = field.Tone != ReportTone.Neutral && field.Tone != ReportTone.Muted;
                        rtf.Append(strong ? @"\b " : " ");
                        string[] lines = (value.Length == 0 ? "-" : value).Replace("\r\n", "\n").Split('\n');
                        for (int i = 0; i < lines.Length; i++)
                        {
                            if (i > 0)
                            {
                                rtf.Append(@"\line ");
                            }

                            Escape(rtf, lines[i]);
                        }

                        rtf.Append(strong ? @"\b0" : string.Empty).Append(@"\par").Append('\n');
                    }
                }
                else if (table != null)
                {
                    rtf.Append(@"\pard\sb160\sa40\b\fs20\cf1 ");
                    Escape(rtf, table.Title ?? string.Empty);
                    rtf.Append(@"\b0\fs18\par").Append('\n');
                    rtf.Append(@"\pard\cf").Append(CMuted).Append(' ');
                    Escape(rtf, table.Rows.Count == 0 ? table.EmptyText : table.Rows.Count.ToString("N0", CultureInfo.CurrentCulture) + " row(s): see the \"" + table.Title + "\" tab.");
                    rtf.Append(@"\par").Append('\n');
                }
            }

            rtf.Append(@"\pard\sb160\cf").Append(CMuted).Append(@"\fs16 ");
            Escape(rtf, "Generated " + ReportFormatting.DisplayValue(document.GeneratedUtc, document.TimeZone) + " by " + (document.GeneratedBy ?? "?")
                        + ". Times are " + ReportFormatting.ZoneLabel(document.TimeZone, document.GeneratedUtc) + ".");
            rtf.Append(@"\par").Append('\n');
            return End(rtf);
        }

        /// <summary>The log of a report: time, level, source and message; errors red, warnings orange.</summary>
        public static string ReportLog(IEnumerable<ReportLogLine> lines, TimeZoneInfo zone)
        {
            var rtf = Begin();
            rtf.Append(@"\fs16 ");
            foreach (ReportLogLine line in lines)
            {
                int color = ToneColor(line.Tone, CText);
                rtf.Append(@"\cf").Append(CMuted).Append(' ');
                Escape(rtf, ReportFormatting.ToZone(line.TimeUtc, zone).ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture) + "  ");
                rtf.Append(@"\cf").Append(color).Append(line.Tone == ReportTone.Danger ? @"\b " : " ");
                string prefix = (line.Level ?? string.Empty).ToUpperInvariant().PadRight(8) + (line.Source ?? string.Empty).PadRight(6);
                string[] parts = (line.Message ?? string.Empty).Replace("\r\n", "\n").Split('\n');
                for (int i = 0; i < parts.Length; i++)
                {
                    Escape(rtf, (i == 0 ? prefix : new string(' ', 14 + prefix.Length)) + parts[i]);
                    rtf.Append(@"\par").Append('\n');
                }

                if (line.Tone == ReportTone.Danger)
                {
                    rtf.Append(@"\b0 ");
                }
            }

            return End(rtf);
        }

        /// <summary>Plain text of report log lines (when RTF cannot be shown).</summary>
        public static string ReportLogText(IEnumerable<ReportLogLine> lines, TimeZoneInfo zone)
        {
            var text = new StringBuilder();
            foreach (ReportLogLine line in lines)
            {
                text.Append(ReportFormatting.ToZone(line.TimeUtc, zone).ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture)).Append("  ")
                    .Append((line.Level ?? string.Empty).ToUpperInvariant().PadRight(8)).Append((line.Source ?? string.Empty).PadRight(6))
                    .AppendLine((line.Message ?? string.Empty).Replace("\r\n", "\n").Replace("\n", Environment.NewLine + "    "));
            }

            return text.ToString();
        }

        private static int ToneColor(ReportTone tone, int neutral)
        {
            switch (tone)
            {
                case ReportTone.Success: return CComment;
                case ReportTone.Danger: return CString;
                case ReportTone.Warning: return CWarning;
                case ReportTone.Muted: return CMuted;
                case ReportTone.Info: return CKeyword;
                default: return neutral;
            }
        }

        private static string FormatLogPrefix(ExecutionLogRecord entry)
        {
            string level = entry.Level == ExecutionLogLevel.Output ? "OUT " : entry.Level == ExecutionLogLevel.Information ? "INFO" : entry.Level == ExecutionLogLevel.Warning ? "WARN" : "ERR ";
            return level + "  " + (entry.ScriptSequence.HasValue ? ("#" + entry.ScriptSequence.Value.ToString(CultureInfo.InvariantCulture)).PadRight(5) : "     ") + " ";
        }

        internal static bool IsBatchSeparator(string line)
        {
            string trimmed = line.Trim();
            if (!trimmed.StartsWith("GO", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string rest = trimmed.Substring(2).Trim();
            int count;
            return rest.Length == 0 || int.TryParse(rest, NumberStyles.None, CultureInfo.InvariantCulture, out count);
        }

        private static void AppendSqlLine(StringBuilder rtf, string line, ref int blockCommentDepth)
        {
            int i = 0;
            while (i < line.Length)
            {
                if (blockCommentDepth > 0)
                {
                    int start = i;
                    while (i < line.Length && blockCommentDepth > 0)
                    {
                        if (i + 1 < line.Length && line[i] == '/' && line[i + 1] == '*') { blockCommentDepth++; i += 2; }
                        else if (i + 1 < line.Length && line[i] == '*' && line[i + 1] == '/') { blockCommentDepth--; i += 2; }
                        else { i++; }
                    }

                    Colored(rtf, CComment, line.Substring(start, i - start));
                    continue;
                }

                char c = line[i];
                if (c == '-' && i + 1 < line.Length && line[i + 1] == '-')
                {
                    Colored(rtf, CComment, line.Substring(i));
                    return;
                }

                if (c == '/' && i + 1 < line.Length && line[i + 1] == '*')
                {
                    blockCommentDepth = 1;
                    int start = i;
                    i += 2;
                    while (i < line.Length && blockCommentDepth > 0)
                    {
                        if (i + 1 < line.Length && line[i] == '/' && line[i + 1] == '*') { blockCommentDepth++; i += 2; }
                        else if (i + 1 < line.Length && line[i] == '*' && line[i + 1] == '/') { blockCommentDepth--; i += 2; }
                        else { i++; }
                    }

                    Colored(rtf, CComment, line.Substring(start, i - start));
                    continue;
                }

                if (c == '\'' || ((c == 'N' || c == 'n') && i + 1 < line.Length && line[i + 1] == '\''))
                {
                    int start = i;
                    i += c == '\'' ? 1 : 2;
                    while (i < line.Length)
                    {
                        if (line[i] == '\'' && i + 1 < line.Length && line[i + 1] == '\'') { i += 2; continue; }
                        if (line[i] == '\'') { i++; break; }
                        i++;
                    }

                    Colored(rtf, CString, line.Substring(start, i - start));
                    continue;
                }

                if (char.IsLetter(c) || c == '_' || c == '@' || c == '#')
                {
                    int start = i;
                    while (i < line.Length && (char.IsLetterOrDigit(line[i]) || line[i] == '_' || line[i] == '@' || line[i] == '#' || line[i] == '$'))
                    {
                        i++;
                    }

                    string word = line.Substring(start, i - start);
                    if (Keywords.Contains(word))
                    {
                        Colored(rtf, CKeyword, word);
                    }
                    else
                    {
                        Escape(rtf, word);
                    }

                    continue;
                }

                if (c == '[')
                {
                    int start = i;
                    int close = line.IndexOf(']', i + 1);
                    i = close < 0 ? line.Length : close + 1;
                    Escape(rtf, line.Substring(start, i - start));
                    continue;
                }

                Escape(rtf, c.ToString());
                i++;
            }
        }

        private static StringBuilder Begin()
        {
            var rtf = new StringBuilder(4096);
            rtf.Append(@"{\rtf1\ansi\deff0{\fonttbl{\f0\fmodern Consolas;}{\f1\fswiss Segoe UI;}}");
            rtf.Append(@"{\colortbl ;");
            foreach (Color color in new[] { TextColor, KeywordColor, CommentColor, StringColor, BatchColor, MutedColor, WarningColor })
            {
                rtf.AppendFormat(CultureInfo.InvariantCulture, @"\red{0}\green{1}\blue{2};", color.R, color.G, color.B);
            }

            rtf.Append(@"}\f0\fs18\cf1 ");
            return rtf;
        }

        private static string End(StringBuilder rtf)
        {
            return rtf.Append('}').ToString();
        }

        private static void Colored(StringBuilder rtf, int color, string text)
        {
            rtf.Append(@"\cf").Append(color).Append(' ');
            Escape(rtf, text);
            rtf.Append(@"\cf").Append(CText).Append(' ');
        }

        private static void Escape(StringBuilder rtf, string text)
        {
            foreach (char c in text)
            {
                switch (c)
                {
                    case '\\': rtf.Append(@"\\"); break;
                    case '{': rtf.Append(@"\{"); break;
                    case '}': rtf.Append(@"\}"); break;
                    case '\t': rtf.Append(@"\tab "); break;
                    default:
                        if (c < 0x20)
                        {
                            break;
                        }

                        if (c < 0x80)
                        {
                            rtf.Append(c);
                        }
                        else
                        {
                            rtf.Append(@"\u").Append(((short)c).ToString(CultureInfo.InvariantCulture)).Append('?');
                        }

                        break;
                }
            }
        }
    }
}
