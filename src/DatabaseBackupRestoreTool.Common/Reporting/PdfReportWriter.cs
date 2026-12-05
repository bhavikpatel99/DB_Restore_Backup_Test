using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using DatabaseBackupRestoreTool.Common.Helpers;

namespace DatabaseBackupRestoreTool.Common.Reporting
{
    /// <summary>
    /// The report as a PDF (A4 landscape) written directly, without a library: a header with the status, the field
    /// sections in two columns, the tables (wrapped cells, headers repeated on every page, status colours) and the log in
    /// a fixed-width font, with "Page n of N" in the footer. It uses the standard PDF fonts (Helvetica and Courier), so
    /// only Windows-1252 characters can be shown; others appear as '?'.
    /// </summary>
    public sealed class PdfReportWriter
    {
        internal const float PageWidth = 842f;
        internal const float PageHeight = 595f;
        internal const float Margin = 36f;
        internal const float ContentWidth = PageWidth - (2 * Margin);

        /// <summary>Content ends here (distance from the top); the footer is below.</summary>
        internal const float ContentBottom = PageHeight - 50f;

        /// <summary>Longer cells are cut with an ellipsis so a row always fits on a page.</summary>
        internal const int MaxCellLines = 40;

        public void Write(ReportDocument document, Stream output)
        {
            Guard.NotNull(document, nameof(document));
            Guard.NotNull(output, nameof(output));
            var layout = new Layout(document);
            layout.Render();
            WriteFile(document, layout.Pages, output);
        }

        // ------------------------------------------------------------------ layout

        private struct Rgb
        {
            public readonly float R;
            public readonly float G;
            public readonly float B;

            public Rgb(int hex)
            {
                R = ((hex >> 16) & 0xFF) / 255f;
                G = ((hex >> 8) & 0xFF) / 255f;
                B = (hex & 0xFF) / 255f;
            }

            public string Operands
            {
                get { return Num(R) + " " + Num(G) + " " + Num(B); }
            }
        }

        private static readonly Rgb Ink = new Rgb(0x0F172A);
        private static readonly Rgb Muted = new Rgb(0x64748B);
        private static readonly Rgb Border = new Rgb(0xCBD5E1);
        private static readonly Rgb HeaderFill = new Rgb(0xE2E8F0);
        private static readonly Rgb Zebra = new Rgb(0xF8FAFC);
        private static readonly Rgb White = new Rgb(0xFFFFFF);

        private static Rgb ToneColor(ReportTone tone, Rgb neutral)
        {
            switch (tone)
            {
                case ReportTone.Success: return new Rgb(0x15803D);
                case ReportTone.Warning: return new Rgb(0xB45309);
                case ReportTone.Danger: return new Rgb(0xB91C1C);
                case ReportTone.Info: return new Rgb(0x0369A1);
                case ReportTone.Muted: return Muted;
                default: return neutral;
            }
        }

        private sealed class Layout
        {
            private const float FieldSize = 8.5f;
            private const float FieldLine = 11.5f;
            private const float LabelWidth = 118f;
            private const float TableSize = 7.5f;
            private const float TableLine = 9.2f;
            private const float CellPadX = 3f;
            private const float CellPadY = 2.5f;
            private const float LogSize = 7f;
            private const float LogLine = 8.6f;

            private readonly ReportDocument _document;
            private StringBuilder _page;
            private float _y;

            public Layout(ReportDocument document)
            {
                _document = document;
            }

            public List<StringBuilder> Pages { get; } = new List<StringBuilder>();

            public void Render()
            {
                NewPage();
                Header();
                foreach (ReportSection section in _document.Sections)
                {
                    var fields = section as ReportFieldsSection;
                    var table = section as ReportTableSection;
                    var log = section as ReportLogSection;
                    if (fields != null)
                    {
                        Fields(fields);
                    }
                    else if (table != null)
                    {
                        Table(table);
                    }
                    else if (log != null)
                    {
                        Log(log);
                    }
                }

                Footers();
            }

            private void NewPage()
            {
                _page = new StringBuilder();
                Pages.Add(_page);
                _y = Margin;
                if (Pages.Count > 1)
                {
                    string title = Fit(_document.Title ?? "Report", PdfFont.Bold, 9f, ContentWidth * 0.7f);
                    Text(PdfFont.Bold, 9f, Margin, _y + 9f, title, Muted);
                    string status = PdfFontMetrics.Normalize(_document.Status ?? string.Empty);
                    Text(PdfFont.Bold, 9f, PageWidth - Margin - PdfFontMetrics.Width(status, PdfFont.Bold, 9f), _y + 9f, status, ToneColor(_document.StatusTone, Muted));
                    Line(Margin, _y + 14f, PageWidth - Margin, _y + 14f, Border, 0.5f);
                    _y += 24f;
                }
            }

            private void Ensure(float height)
            {
                if (_y + height > ContentBottom)
                {
                    NewPage();
                }
            }

            private void Header()
            {
                float badgeWidth = 0f;
                string status = PdfFontMetrics.Normalize(_document.Status ?? string.Empty);
                if (status.Length > 0)
                {
                    badgeWidth = PdfFontMetrics.Width(status, PdfFont.Bold, 9f) + 18f;
                    float x = PageWidth - Margin - badgeWidth;
                    Rect(x, _y, badgeWidth, 19f, ToneColor(_document.StatusTone, Muted));
                    Text(PdfFont.Bold, 9f, x + 9f, _y + 13f, status, White);
                }

                List<string> title = Wrap(_document.Title ?? "Report", PdfFont.Bold, 16f, ContentWidth - badgeWidth - 14f, 2);
                for (int i = 0; i < title.Count; i++)
                {
                    Text(PdfFont.Bold, 16f, Margin, _y + 14f + (i * 19f), title[i], Ink);
                }

                _y += 14f + ((title.Count - 1) * 19f) + 8f;
                if (!string.IsNullOrEmpty(_document.Subtitle))
                {
                    foreach (string line in Wrap(_document.Subtitle, PdfFont.Regular, 9.5f, ContentWidth - badgeWidth - 14f, 4))
                    {
                        _y += 12f;
                        Text(PdfFont.Regular, 9.5f, Margin, _y, line, Muted);
                    }
                }

                _y += 13f;
                Text(PdfFont.Regular, 8f, Margin, _y, GeneratedLine(true), Muted);
                _y += 8f;
                Line(Margin, _y, PageWidth - Margin, _y, Border, 0.75f);
                _y += 14f;
            }

            private string GeneratedLine(bool withUser)
            {
                string line = "Generated " + ReportFormatting.Display(_document.GeneratedUtc, ReportColumnKind.DateTime, _document.TimeZone)
                              + " (" + ReportFormatting.ZoneLabel(_document.TimeZone, _document.GeneratedUtc) + ")";
                if (withUser && !string.IsNullOrEmpty(_document.GeneratedBy))
                {
                    line += " by " + _document.GeneratedBy;
                }

                if (withUser)
                {
                    line += ". All times are " + ReportFormatting.ZoneLabel(_document.TimeZone, _document.GeneratedUtc) + ".";
                }

                return line;
            }

            private void SectionTitle(string title, float following)
            {
                Ensure(21f + following);
                Text(PdfFont.Bold, 11f, Margin, _y + 11f, Fit(title ?? string.Empty, PdfFont.Bold, 11f, ContentWidth), Ink);
                _y += 15f;
                Line(Margin, _y, PageWidth - Margin, _y, Border, 0.5f);
                _y += 6f;
            }

            private void Fields(ReportFieldsSection section)
            {
                const float Gap = 20f;
                float columnWidth = (ContentWidth - Gap) / 2f;
                float valueWidth = columnWidth - LabelWidth - 6f;
                SectionTitle(section.Title, FieldLine * 2f);
                for (int i = 0; i < section.Fields.Count; i += 2)
                {
                    var cells = new List<Tuple<List<string>, List<string>, ReportTone>>();
                    for (int k = i; k < Math.Min(i + 2, section.Fields.Count); k++)
                    {
                        ReportField field = section.Fields[k];
                        string value = ReportFormatting.Display(field.Value, TextReportWriter.KindOf(field.Value), _document.TimeZone);
                        cells.Add(Tuple.Create(
                            Wrap(field.Label, PdfFont.Bold, FieldSize, LabelWidth - 6f, 3),
                            Wrap(value.Length == 0 ? "—" : value, PdfFont.Regular, FieldSize, valueWidth, 14),
                            field.Tone));
                    }

                    int lines = cells.Max(c => Math.Max(c.Item1.Count, c.Item2.Count));
                    float height = (lines * FieldLine) + 3f;
                    Ensure(height);
                    for (int k = 0; k < cells.Count; k++)
                    {
                        float x = Margin + (k * (columnWidth + Gap));
                        for (int l = 0; l < cells[k].Item1.Count; l++)
                        {
                            Text(PdfFont.Bold, FieldSize, x, _y + ((l + 1) * FieldLine) - 3f, cells[k].Item1[l], Muted);
                        }

                        PdfFont font = cells[k].Item3 == ReportTone.Neutral || cells[k].Item3 == ReportTone.Muted ? PdfFont.Regular : PdfFont.Bold;
                        for (int l = 0; l < cells[k].Item2.Count; l++)
                        {
                            Text(font, FieldSize, x + LabelWidth, _y + ((l + 1) * FieldLine) - 3f, cells[k].Item2[l], ToneColor(cells[k].Item3, Ink));
                        }
                    }

                    _y += height;
                }

                _y += 10f;
            }

            private void Table(ReportTableSection table)
            {
                int count = table.Columns.Count;
                float totalWeight = table.Columns.Sum(c => Math.Max(0.1f, c.Weight));
                float[] widths = table.Columns.Select(c => ContentWidth * Math.Max(0.1f, c.Weight) / totalWeight).ToArray();
                List<string>[] headers = table.Columns.Select((c, i) => Wrap(c.Header, PdfFont.Bold, TableSize, widths[i] - (2 * CellPadX), 3)).ToArray();
                float headerHeight = (headers.Max(h => h.Count) * TableLine) + (2 * CellPadY);

                SectionTitle(table.Title, headerHeight + TableLine + (2 * CellPadY));
                TableHeader(headers, widths, headerHeight);
                if (table.Rows.Count == 0)
                {
                    Ensure(TableLine + (2 * CellPadY));
                    Text(PdfFont.Regular, TableSize, Margin + CellPadX, _y + CellPadY + TableLine - 2.4f, PdfFontMetrics.Normalize(table.EmptyText ?? string.Empty), Muted);
                    _y += TableLine + (2 * CellPadY);
                }

                for (int r = 0; r < table.Rows.Count; r++)
                {
                    ReportRow row = table.Rows[r];
                    var cells = new List<string>[count];
                    for (int c = 0; c < count; c++)
                    {
                        object value = c < row.Values.Length ? row.Values[c] : null;
                        cells[c] = Wrap(ReportFormatting.Display(value, table.Columns[c].Kind, _document.TimeZone), PdfFont.Regular, TableSize, widths[c] - (2 * CellPadX), MaxCellLines);
                    }

                    float height = (cells.Max(l => l.Count) * TableLine) + (2 * CellPadY);
                    if (_y + height > ContentBottom)
                    {
                        NewPage();
                        Text(PdfFont.Bold, 9f, Margin, _y + 9f, Fit((table.Title ?? string.Empty) + " (continued)", PdfFont.Bold, 9f, ContentWidth), Ink);
                        _y += 14f;
                        TableHeader(headers, widths, headerHeight);
                    }

                    if (r % 2 == 1)
                    {
                        Rect(Margin, _y, ContentWidth, height, Zebra);
                    }

                    float x = Margin;
                    for (int c = 0; c < count; c++)
                    {
                        ReportColumn column = table.Columns[c];
                        bool toned = column.ShowsTone && row.Tone != ReportTone.Neutral;
                        PdfFont font = toned && row.Tone != ReportTone.Muted ? PdfFont.Bold : PdfFont.Regular;
                        Rgb color = column.ShowsTone ? ToneColor(row.Tone, Ink) : Ink;
                        bool right = column.Kind == ReportColumnKind.Number || column.Kind == ReportColumnKind.Duration;
                        for (int l = 0; l < cells[c].Count; l++)
                        {
                            string text = cells[c][l];
                            float tx = right ? x + widths[c] - CellPadX - PdfFontMetrics.Width(text, font, TableSize) : x + CellPadX;
                            Text(font, TableSize, tx, _y + CellPadY + ((l + 1) * TableLine) - 2.4f, text, color);
                        }

                        x += widths[c];
                    }

                    _y += height;
                    Line(Margin, _y, PageWidth - Margin, _y, HeaderFill, 0.5f);
                }

                _y += 12f;
            }

            private void TableHeader(List<string>[] headers, float[] widths, float height)
            {
                Rect(Margin, _y, ContentWidth, height, HeaderFill);
                float x = Margin;
                for (int c = 0; c < headers.Length; c++)
                {
                    for (int l = 0; l < headers[c].Count; l++)
                    {
                        Text(PdfFont.Bold, TableSize, x + CellPadX, _y + CellPadY + ((l + 1) * TableLine) - 2.4f, headers[c][l], Ink);
                    }

                    x += widths[c];
                }

                _y += height;
            }

            private void Log(ReportLogSection log)
            {
                SectionTitle(log.Title ?? "Log", LogLine * 2f);
                if (log.Lines.Count == 0)
                {
                    Text(PdfFont.Regular, 8f, Margin, _y + 9f, "No log entries.", Muted);
                    _y += 14f;
                    return;
                }

                int maxChars = (int)(ContentWidth / (LogSize * 0.6f));
                foreach (ReportLogLine line in log.Lines)
                {
                    string prefix = ReportFormatting.ToZone(line.TimeUtc, _document.TimeZone).ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture)
                                    + "  " + (line.Level ?? string.Empty).ToUpperInvariant().PadRight(11)
                                    + (string.IsNullOrEmpty(line.Source) ? string.Empty : "[" + line.Source + "] ");
                    prefix = PdfFontMetrics.Normalize(prefix);
                    int indent = Math.Min(prefix.Length, 40);
                    string message = PdfFontMetrics.Normalize(line.Message ?? string.Empty);
                    List<string> first = TextReportWriter.Wrap(message, maxChars - prefix.Length);
                    var output = new List<string> { prefix + first[0] };
                    string rest = string.Join("\n", first.Skip(1));
                    if (rest.Length > 0)
                    {
                        output.AddRange(TextReportWriter.Wrap(rest, maxChars - indent).Select(l => new string(' ', indent) + l));
                    }

                    Rgb color = ToneColor(line.Tone, Ink);
                    foreach (string text in output)
                    {
                        Ensure(LogLine);
                        Text(PdfFont.Mono, LogSize, Margin, _y + LogLine - 2f, text, color);
                        _y += LogLine;
                    }
                }

                _y += 10f;
            }

            private void Footers()
            {
                string producer = Fit(_document.Producer ?? string.Empty, PdfFont.Regular, 7.5f, ContentWidth / 3f);
                string generated = PdfFontMetrics.Normalize(GeneratedLine(false));
                for (int i = 0; i < Pages.Count; i++)
                {
                    _page = Pages[i];
                    float top = PageHeight - 34f;
                    Line(Margin, top, PageWidth - Margin, top, Border, 0.5f);
                    Text(PdfFont.Regular, 7.5f, Margin, top + 11f, producer, Muted);
                    Text(PdfFont.Regular, 7.5f, (PageWidth - PdfFontMetrics.Width(generated, PdfFont.Regular, 7.5f)) / 2f, top + 11f, generated, Muted);
                    string number = "Page " + (i + 1).ToString(CultureInfo.InvariantCulture) + " of " + Pages.Count.ToString(CultureInfo.InvariantCulture);
                    Text(PdfFont.Regular, 7.5f, PageWidth - Margin - PdfFontMetrics.Width(number, PdfFont.Regular, 7.5f), top + 11f, number, Muted);
                }
            }

            // -------------------------------------------------------------- drawing (y is measured from the top)

            private void Text(PdfFont font, float size, float x, float baseline, string text, Rgb color)
            {
                if (string.IsNullOrEmpty(text))
                {
                    return;
                }

                _page.Append("BT /").Append(FontName(font)).Append(' ').Append(Num(size)).Append(" Tf ")
                    .Append(color.Operands).Append(" rg ")
                    .Append(Num(x)).Append(' ').Append(Num(PageHeight - baseline)).Append(" Td (")
                    .Append(Escape(text)).Append(") Tj ET\n");
            }

            private void Rect(float x, float top, float width, float height, Rgb fill)
            {
                _page.Append(fill.Operands).Append(" rg ")
                    .Append(Num(x)).Append(' ').Append(Num(PageHeight - top - height)).Append(' ')
                    .Append(Num(width)).Append(' ').Append(Num(height)).Append(" re f\n");
            }

            private void Line(float x1, float y1, float x2, float y2, Rgb stroke, float width)
            {
                _page.Append(Num(width)).Append(" w ").Append(stroke.Operands).Append(" RG ")
                    .Append(Num(x1)).Append(' ').Append(Num(PageHeight - y1)).Append(" m ")
                    .Append(Num(x2)).Append(' ').Append(Num(PageHeight - y2)).Append(" l S\n");
            }
        }

        // ------------------------------------------------------------------ text helpers

        private static readonly char[] BreakAfter = { '/', '\\', '_', '-', '.', ',', ';' };

        private static string FontName(PdfFont font)
        {
            return font == PdfFont.Bold ? "F2" : font == PdfFont.Mono ? "F3" : "F1";
        }

        /// <summary>Wraps text to a width in points at spaces (longer words are cut); at most <paramref name="maxLines"/>, the last ending in "...".</summary>
        internal static List<string> Wrap(string text, PdfFont font, float size, float width, int maxLines)
        {
            var lines = new List<string>();
            string normalized = PdfFontMetrics.Normalize(text);
            foreach (string paragraph in normalized.Split('\n'))
            {
                string line = string.Empty;
                foreach (string word in paragraph.TrimEnd().Split(' '))
                {
                    string candidate = line.Length == 0 ? word : line + " " + word;
                    if (PdfFontMetrics.Width(candidate, font, size) <= width)
                    {
                        line = candidate;
                        continue;
                    }

                    if (line.Length > 0)
                    {
                        lines.Add(line);
                    }

                    line = word;
                    while (line.Length > 1 && PdfFontMetrics.Width(line, font, size) > width)
                    {
                        int fit = 1;
                        while (fit < line.Length && PdfFontMetrics.Width(line.Substring(0, fit + 1), font, size) <= width)
                        {
                            fit++;
                        }

                        // Paths and names break after a separator when there is one in the second half of the line.
                        int separator = line.Substring(0, fit).LastIndexOfAny(BreakAfter);
                        if (separator >= fit / 2 && separator < fit - 1)
                        {
                            fit = separator + 1;
                        }

                        lines.Add(line.Substring(0, fit));
                        line = line.Substring(fit);
                    }
                }

                lines.Add(line);
            }

            while (lines.Count > 1 && lines[lines.Count - 1].Length == 0)
            {
                lines.RemoveAt(lines.Count - 1);
            }

            if (lines.Count > maxLines)
            {
                lines.RemoveRange(maxLines, lines.Count - maxLines);
                lines[maxLines - 1] = Fit(lines[maxLines - 1] + "…", font, size, width, true);
            }

            return lines;
        }

        /// <summary>One line of text, cut with an ellipsis to the width.</summary>
        internal static string Fit(string text, PdfFont font, float size, float width, bool forceEllipsis = false)
        {
            string line = PdfFontMetrics.Normalize((text ?? string.Empty).Replace("\r", " ").Replace("\n", " "));
            if (!forceEllipsis && PdfFontMetrics.Width(line, font, size) <= width)
            {
                return line;
            }

            string body = line.TrimEnd('…');
            while (body.Length > 0 && PdfFontMetrics.Width(body + "…", font, size) > width)
            {
                body = body.Substring(0, body.Length - 1);
            }

            return body + "…";
        }

        /// <summary>A PDF literal string body: Windows-1252 bytes, with \ ( ) escaped and bytes outside ASCII in octal.</summary>
        internal static string Escape(string text)
        {
            var builder = new StringBuilder(text.Length + 8);
            foreach (byte b in PdfFontMetrics.Encode(text))
            {
                if (b == '\\' || b == '(' || b == ')')
                {
                    builder.Append('\\').Append((char)b);
                }
                else if (b < 32 || b > 126)
                {
                    builder.Append('\\').Append(Convert.ToString(b, 8).PadLeft(3, '0'));
                }
                else
                {
                    builder.Append((char)b);
                }
            }

            return builder.ToString();
        }

        private static string Num(float value)
        {
            return Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);
        }

        // ------------------------------------------------------------------ file structure

        private static void WriteFile(ReportDocument document, IList<StringBuilder> pages, Stream output)
        {
            int objectCount = 6 + (2 * pages.Count);
            var offsets = new long[objectCount + 1];
            var buffer = new MemoryStream();

            Ascii(buffer, "%PDF-1.4\n");
            buffer.Write(new byte[] { 0x25, 0xE2, 0xE3, 0xCF, 0xD3, 0x0A }, 0, 6);

            Action<int, string> obj = (number, body) =>
            {
                offsets[number] = buffer.Position;
                Ascii(buffer, number.ToString(CultureInfo.InvariantCulture) + " 0 obj\n" + body + "\nendobj\n");
            };

            obj(1, "<< /Type /Catalog /Pages 2 0 R >>");
            obj(2, "<< /Type /Pages /Kids [" + string.Join(" ", Enumerable.Range(0, pages.Count).Select(i => Ref(7 + (2 * i)))) + "] /Count "
                   + pages.Count.ToString(CultureInfo.InvariantCulture) + " >>");
            obj(3, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
            obj(4, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");
            obj(5, "<< /Type /Font /Subtype /Type1 /BaseFont /Courier /Encoding /WinAnsiEncoding >>");
            obj(6, "<< /Title " + TextString(document.Title ?? "Report")
                   + " /Author " + TextString(document.GeneratedBy ?? string.Empty)
                   + " /Subject " + TextString(document.Subtitle ?? string.Empty)
                   + " /Creator " + TextString(document.Producer ?? "Database Backup Restore Tool")
                   + " /Producer " + TextString(document.Producer ?? "Database Backup Restore Tool")
                   + " /CreationDate (D:" + DateTime.SpecifyKind(document.GeneratedUtc, DateTimeKind.Utc).ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture) + "Z) >>");

            for (int i = 0; i < pages.Count; i++)
            {
                int pageNumber = 7 + (2 * i);
                obj(pageNumber, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + Num(PageWidth) + " " + Num(PageHeight) + "]"
                                + " /Resources << /Font << /F1 3 0 R /F2 4 0 R /F3 5 0 R >> >> /Contents " + Ref(pageNumber + 1) + " >>");

                byte[] content = Zlib(Encoding.ASCII.GetBytes(pages[i].ToString()));
                offsets[pageNumber + 1] = buffer.Position;
                Ascii(buffer, (pageNumber + 1).ToString(CultureInfo.InvariantCulture) + " 0 obj\n<< /Length " + content.Length.ToString(CultureInfo.InvariantCulture)
                              + " /Filter /FlateDecode >>\nstream\n");
                buffer.Write(content, 0, content.Length);
                Ascii(buffer, "\nendstream\nendobj\n");
            }

            long xref = buffer.Position;
            var table = new StringBuilder();
            table.Append("xref\n0 ").Append((objectCount + 1).ToString(CultureInfo.InvariantCulture)).Append('\n');
            table.Append("0000000000 65535 f \n");
            for (int i = 1; i <= objectCount; i++)
            {
                table.Append(offsets[i].ToString("D10", CultureInfo.InvariantCulture)).Append(" 00000 n \n");
            }

            table.Append("trailer\n<< /Size ").Append((objectCount + 1).ToString(CultureInfo.InvariantCulture)).Append(" /Root 1 0 R /Info 6 0 R >>\n");
            table.Append("startxref\n").Append(xref.ToString(CultureInfo.InvariantCulture)).Append("\n%%EOF\n");
            Ascii(buffer, table.ToString());

            buffer.Position = 0;
            buffer.CopyTo(output);
        }

        private static string Ref(int number)
        {
            return number.ToString(CultureInfo.InvariantCulture) + " 0 R";
        }

        private static void Ascii(Stream stream, string text)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(text);
            stream.Write(bytes, 0, bytes.Length);
        }

        /// <summary>A PDF text string in UTF-16BE (any Unicode text in the document information).</summary>
        private static string TextString(string text)
        {
            var builder = new StringBuilder("<FEFF");
            foreach (char c in ReportFormatting.XmlSafe(text))
            {
                builder.Append(((int)c).ToString("X4", CultureInfo.InvariantCulture));
            }

            return builder.Append('>').ToString();
        }

        /// <summary>zlib format (RFC 1950) as FlateDecode expects: header, raw deflate data, Adler-32 checksum.</summary>
        internal static byte[] Zlib(byte[] data)
        {
            using (var stream = new MemoryStream())
            {
                stream.WriteByte(0x78);
                stream.WriteByte(0x9C);
                using (var deflate = new DeflateStream(stream, CompressionLevel.Optimal, true))
                {
                    deflate.Write(data, 0, data.Length);
                }

                uint a = 1;
                uint b = 0;
                foreach (byte value in data)
                {
                    a = (a + value) % 65521;
                    b = (b + a) % 65521;
                }

                uint adler = (b << 16) | a;
                stream.WriteByte((byte)(adler >> 24));
                stream.WriteByte((byte)(adler >> 16));
                stream.WriteByte((byte)(adler >> 8));
                stream.WriteByte((byte)adler);
                return stream.ToArray();
            }
        }
    }
}
