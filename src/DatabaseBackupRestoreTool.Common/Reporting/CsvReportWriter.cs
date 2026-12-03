using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DatabaseBackupRestoreTool.Common.Helpers;

namespace DatabaseBackupRestoreTool.Common.Reporting
{
    /// <summary>
    /// The report's primary table as CSV (RFC 4180): UTF-8 with BOM, comma separated, CRLF, a header row, the context
    /// columns (session id, server, database...) in front of every row. Times are ISO 8601 with the UTC offset,
    /// durations in seconds. Text that a spreadsheet would treat as a formula (= + - @ tab CR) is prefixed with an
    /// apostrophe (CSV injection protection).
    /// </summary>
    public sealed class CsvReportWriter
    {
        public void Write(ReportDocument document, Stream output)
        {
            Guard.NotNull(document, nameof(document));
            Guard.NotNull(output, nameof(output));
            ReportTableSection table = document.PrimaryTable;
            using (var writer = new StreamWriter(output, new UTF8Encoding(true), 4096, true) { NewLine = "\r\n" })
            {
                var header = new List<string>(document.CsvContext.Select(c => c.Key));
                if (table != null)
                {
                    header.AddRange(table.Columns.Select(c => c.Kind == ReportColumnKind.Duration ? c.Header + " (s)" : c.Header));
                }

                writer.WriteLine(string.Join(",", header.Select(h => Quote(Protect(h)))));
                if (table == null)
                {
                    return;
                }

                foreach (ReportRow row in table.Rows)
                {
                    var cells = new List<string>(document.CsvContext.Select(c => Quote(Protect(c.Value))));
                    for (int i = 0; i < table.Columns.Count; i++)
                    {
                        object value = i < row.Values.Length ? row.Values[i] : null;
                        string text = ReportFormatting.Invariant(value, document.TimeZone);
                        cells.Add(Quote(value is string ? Protect(text) : text));
                    }

                    writer.WriteLine(string.Join(",", cells));
                }
            }
        }

        /// <summary>Prefixes text that starts like a formula, so that spreadsheets show it as text.</summary>
        internal static string Protect(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text ?? string.Empty;
            }

            char first = text[0];
            return first == '=' || first == '+' || first == '-' || first == '@' || first == '\t' || first == '\r' ? "'" + text : text;
        }

        internal static string Quote(string text)
        {
            if (text == null)
            {
                return string.Empty;
            }

            bool needs = text.IndexOfAny(new[] { ',', '"', '\r', '\n', ';' }) >= 0 || (text.Length > 0 && (char.IsWhiteSpace(text[0]) || char.IsWhiteSpace(text[text.Length - 1])));
            return needs ? "\"" + text.Replace("\"", "\"\"") + "\"" : text;
        }
    }
}
