using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DatabaseBackupRestoreTool.Common.Helpers;

namespace DatabaseBackupRestoreTool.Common.Reporting
{
    /// <summary>
    /// The report as plain text (UTF-8 with BOM): fields aligned, tables in fixed-width columns (long values wrap), and
    /// the detailed log. With <c>logOnly</c>, only the header and the log ("Export Logs to TXT").
    /// </summary>
    public sealed class TextReportWriter
    {
        public const int PageWidth = 132;

        /// <summary>Tables may be wider than the page: a file viewer scrolls, and narrow columns cut every value.</summary>
        public const int TableWidth = 200;

        private const int MaxColumnWidth = 60;
        private readonly bool _logOnly;

        public TextReportWriter(bool logOnly = false)
        {
            _logOnly = logOnly;
        }

        public void Write(ReportDocument document, Stream output)
        {
            Guard.NotNull(document, nameof(document));
            Guard.NotNull(output, nameof(output));
            using (var writer = new StreamWriter(output, new UTF8Encoding(true), 4096, true) { NewLine = "\r\n" })
            {
                WriteHeader(writer, document);
                if (_logOnly)
                {
                    WriteLog(writer, document, document.Log ?? new ReportLogSection());
                    return;
                }

                foreach (ReportSection section in document.Sections)
                {
                    writer.WriteLine();
                    writer.WriteLine(section.Title ?? string.Empty);
                    writer.WriteLine(new string('-', Math.Max(3, (section.Title ?? string.Empty).Length)));
                    var fields = section as ReportFieldsSection;
                    var table = section as ReportTableSection;
                    var log = section as ReportLogSection;
                    if (fields != null)
                    {
                        WriteFields(writer, document, fields);
                    }
                    else if (table != null)
                    {
                        WriteTable(writer, document, table);
                    }
                    else if (log != null)
                    {
                        WriteLog(writer, document, log);
                    }
                }
            }
        }

        private void WriteHeader(TextWriter writer, ReportDocument document)
        {
            writer.WriteLine(new string('=', PageWidth));
            writer.WriteLine((document.Title ?? "Report") + (_logOnly ? " - log" : string.Empty));
            if (!string.IsNullOrEmpty(document.Subtitle))
            {
                writer.WriteLine(document.Subtitle);
            }

            if (!string.IsNullOrEmpty(document.Status))
            {
                writer.WriteLine("Status: " + document.Status);
            }

            writer.WriteLine("Generated " + ReportFormatting.Display(document.GeneratedUtc, ReportColumnKind.DateTime, document.TimeZone)
                             + " by " + (document.GeneratedBy ?? "?") + (string.IsNullOrEmpty(document.Producer) ? string.Empty : " with " + document.Producer)
                             + ". Times are " + ReportFormatting.ZoneLabel(document.TimeZone, document.GeneratedUtc) + ".");
            writer.WriteLine(new string('=', PageWidth));
        }

        private static void WriteFields(TextWriter writer, ReportDocument document, ReportFieldsSection section)
        {
            int labelWidth = section.Fields.Count == 0 ? 0 : Math.Min(32, section.Fields.Max(f => (f.Label ?? string.Empty).Length) + 2);
            foreach (ReportField field in section.Fields)
            {
                string value = ReportFormatting.Display(field.Value, KindOf(field.Value), document.TimeZone);
                List<string> lines = Wrap(value, PageWidth - labelWidth);
                writer.WriteLine((field.Label ?? string.Empty).PadRight(labelWidth) + (lines.Count > 0 ? lines[0] : string.Empty));
                foreach (string line in lines.Skip(1))
                {
                    writer.WriteLine(new string(' ', labelWidth) + line);
                }
            }
        }

        private static void WriteTable(TextWriter writer, ReportDocument document, ReportTableSection table)
        {
            if (table.Rows.Count == 0)
            {
                writer.WriteLine(table.EmptyText);
                return;
            }

            List<string[]> cells = table.Rows.Select(r => table.Columns.Select((c, i) => ReportFormatting.Display(i < r.Values.Length ? r.Values[i] : null, c.Kind, document.TimeZone)
                                                                                         .Replace("\r", string.Empty)).ToArray()).ToList();
            int[] widths = ColumnWidths(table, cells);
            WriteRow(writer, table.Columns.Select(c => c.Header).ToArray(), widths, table);
            writer.WriteLine(string.Join("  ", widths.Select(w => new string('-', w))).TrimEnd());
            foreach (string[] row in cells)
            {
                WriteRow(writer, row, widths, table);
            }
        }

        /// <summary>
        /// Natural widths; while the table is wider than <see cref="TableWidth"/>, the widest column loses a character
        /// (no column becomes narrower than the longest word of its header).
        /// </summary>
        internal static int[] ColumnWidths(ReportTableSection table, IList<string[]> cells)
        {
            int count = table.Columns.Count;
            var widths = new int[count];
            var minimums = new int[count];
            for (int i = 0; i < count; i++)
            {
                string header = table.Columns[i].Header ?? string.Empty;
                minimums[i] = Math.Max(3, header.Split(' ').Max(w => w.Length));
                int longest = cells.Count == 0 ? 0 : cells.Max(r => r[i].Split('\n').Max(l => l.Length));
                widths[i] = Math.Max(minimums[i], Math.Min(MaxColumnWidth, Math.Max(header.Length, longest)));
            }

            int available = TableWidth - (2 * (count - 1));
            while (widths.Sum() > available)
            {
                int index = -1;
                for (int i = 0; i < count; i++)
                {
                    if (widths[i] > minimums[i] && (index < 0 || widths[i] > widths[index]
                                                    || (widths[i] == widths[index] && table.Columns[i].Weight < table.Columns[index].Weight)))
                    {
                        index = i;
                    }
                }

                if (index < 0)
                {
                    break;
                }

                widths[index]--;
            }

            return widths;
        }

        private static void WriteRow(TextWriter writer, string[] values, int[] widths, ReportTableSection table)
        {
            List<List<string>> wrapped = values.Select((v, i) => Wrap(v, widths[i])).ToList();
            int height = Math.Max(1, wrapped.Max(w => w.Count));
            for (int line = 0; line < height; line++)
            {
                var parts = new List<string>();
                for (int i = 0; i < widths.Length; i++)
                {
                    string text = line < wrapped[i].Count ? wrapped[i][line] : string.Empty;
                    bool right = table.Columns[i].Kind == ReportColumnKind.Number || table.Columns[i].Kind == ReportColumnKind.Duration;
                    parts.Add(right ? text.PadLeft(widths[i]) : text.PadRight(widths[i]));
                }

                writer.WriteLine(string.Join("  ", parts).TrimEnd());
            }
        }

        private static void WriteLog(TextWriter writer, ReportDocument document, ReportLogSection log)
        {
            if (log.Lines.Count == 0)
            {
                writer.WriteLine("No log entries.");
                return;
            }

            foreach (ReportLogLine line in log.Lines)
            {
                string prefix = ReportFormatting.ToZone(line.TimeUtc, document.TimeZone).ToString("yyyy-MM-dd HH:mm:ss.fff", System.Globalization.CultureInfo.InvariantCulture)
                                + "  " + (line.Level ?? string.Empty).ToUpperInvariant().PadRight(11)
                                + (string.IsNullOrEmpty(line.Source) ? string.Empty : "[" + line.Source + "] ");
                string[] messageLines = (line.Message ?? string.Empty).Replace("\r", string.Empty).Split('\n');
                writer.WriteLine(prefix + messageLines[0]);
                foreach (string continuation in messageLines.Skip(1))
                {
                    writer.WriteLine(new string(' ', 25) + continuation);
                }
            }
        }

        private static readonly char[] PathSeparators = { '/', '\\' };

        private static readonly char[] BreakAfter = { '/', '\\', '_', '-', '.', ',', ';' };

        internal static ReportColumnKind KindOf(object value)
        {
            return value is DateTime ? ReportColumnKind.DateTime : value is TimeSpan ? ReportColumnKind.Duration
                : value is long || value is int || value is decimal || value is double ? ReportColumnKind.Number : ReportColumnKind.Text;
        }

        /// <summary>Wraps text at spaces to the width; longer words are cut. Existing line breaks are kept.</summary>
        internal static List<string> Wrap(string text, int width)
        {
            var lines = new List<string>();
            width = Math.Max(1, width);
            foreach (string paragraph in (text ?? string.Empty).Replace("\r", string.Empty).Split('\n'))
            {
                string rest = paragraph.TrimEnd();
                if (rest.Length == 0)
                {
                    lines.Add(string.Empty);
                    continue;
                }

                while (rest.Length > width)
                {
                    int cut = rest.LastIndexOf(' ', width);
                    if (cut <= 0)
                    {
                        // A long word (a path, a name): break after its last separator, unless that leaves a very short line.
                        int separator = rest.LastIndexOfAny(PathSeparators, width - 1);
                        if (separator < width / 3)
                        {
                            separator = rest.LastIndexOfAny(BreakAfter, width - 1);
                        }

                        cut = separator >= width / 3 ? separator + 1 : width;
                    }

                    lines.Add(rest.Substring(0, cut).TrimEnd());
                    rest = rest.Substring(cut).TrimStart();
                }

                lines.Add(rest);
            }

            while (lines.Count > 1 && lines[lines.Count - 1].Length == 0)
            {
                lines.RemoveAt(lines.Count - 1);
            }

            return lines;
        }
    }
}
