using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml;
using DatabaseBackupRestoreTool.Common.Helpers;

namespace DatabaseBackupRestoreTool.Common.Reporting
{
    /// <summary>
    /// The report as an Excel workbook (Office Open XML, .xlsx) written directly, without Excel or a library:
    /// <list type="bullet">
    /// <item>"Report": title, status and every field section;</item>
    /// <item>one sheet per table (frozen header, filter, typed numbers, dates and durations in seconds, status colours);</item>
    /// <item>"Log": time, level, source and message of every log line.</item>
    /// </list>
    /// Text is stored as text (never as a formula).
    /// </summary>
    public sealed class XlsxReportWriter
    {
        public const int MaxCellText = 32767;

        private const string MainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private const string RelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        private const string PackageRelNs = "http://schemas.openxmlformats.org/package/2006/relationships";

        // cellXfs indices of styles.xml
        private const int StyleHeader = 1;
        private const int StyleDate = 2;
        private const int StyleInteger = 3;
        private const int StyleSeconds = 4;
        private const int StyleTitle = 5;
        private const int StyleBold = 6;
        private const int StyleSuccess = 7;
        private const int StyleWarning = 8;
        private const int StyleDanger = 9;
        private const int StyleMuted = 10;
        private const int StyleInfo = 11;
        private const int StyleWrap = 12;

        public void Write(ReportDocument document, Stream output)
        {
            Guard.NotNull(document, nameof(document));
            Guard.NotNull(output, nameof(output));
            var sheets = new List<Sheet> { BuildSummary(document) };
            foreach (ReportTableSection table in document.Sections.OfType<ReportTableSection>())
            {
                sheets.Add(BuildTable(document, table));
            }

            ReportLogSection log = document.Log ?? document.Sections.OfType<ReportLogSection>().FirstOrDefault();
            if (log != null)
            {
                sheets.Add(BuildLog(document, log));
            }

            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Sheet sheet in sheets)
            {
                sheet.Name = UniqueName(SheetName(sheet.Name), names);
            }

            using (var zip = new ZipArchive(output, ZipArchiveMode.Create, true, Encoding.UTF8))
            {
                Entry(zip, "[Content_Types].xml", w => ContentTypes(w, sheets.Count));
                Entry(zip, "_rels/.rels", Relationships);
                Entry(zip, "docProps/core.xml", w => CoreProperties(w, document));
                Entry(zip, "docProps/app.xml", w => AppProperties(w, document));
                Entry(zip, "xl/workbook.xml", w => Workbook(w, sheets));
                Entry(zip, "xl/_rels/workbook.xml.rels", w => WorkbookRelationships(w, sheets.Count));
                Entry(zip, "xl/styles.xml", Styles);
                for (int i = 0; i < sheets.Count; i++)
                {
                    Sheet sheet = sheets[i];
                    Entry(zip, "xl/worksheets/sheet" + (i + 1).ToString(CultureInfo.InvariantCulture) + ".xml", w => Worksheet(w, sheet));
                }
            }
        }

        // ------------------------------------------------------------------ sheet content

        private sealed class Cell
        {
            public object Value;
            public int Style;
        }

        private sealed class Sheet
        {
            public string Name;
            public List<List<Cell>> Rows = new List<List<Cell>>();
            public List<double> Widths = new List<double>();
            public bool FrozenHeader;
            public int FilterColumns;
        }

        private static Sheet BuildSummary(ReportDocument document)
        {
            var sheet = new Sheet { Name = "Report" };
            sheet.Widths.Add(30);
            sheet.Widths.Add(90);
            sheet.Rows.Add(new List<Cell> { new Cell { Value = document.Title, Style = StyleTitle } });
            if (!string.IsNullOrEmpty(document.Subtitle))
            {
                sheet.Rows.Add(new List<Cell> { new Cell { Value = document.Subtitle, Style = StyleMuted } });
            }

            sheet.Rows.Add(new List<Cell> { new Cell { Value = "Status", Style = StyleBold }, new Cell { Value = document.Status, Style = ToneStyle(document.StatusTone, 0) } });
            sheet.Rows.Add(new List<Cell> { new Cell { Value = "Generated", Style = StyleBold }, new Cell { Value = Local(document, document.GeneratedUtc), Style = StyleDate } });
            sheet.Rows.Add(new List<Cell> { new Cell { Value = "Generated by", Style = StyleBold }, new Cell { Value = document.GeneratedBy } });
            sheet.Rows.Add(new List<Cell> { new Cell { Value = "Time zone", Style = StyleBold }, new Cell { Value = ReportFormatting.ZoneLabel(document.TimeZone, document.GeneratedUtc) } });
            foreach (ReportFieldsSection section in document.Sections.OfType<ReportFieldsSection>())
            {
                sheet.Rows.Add(new List<Cell>());
                sheet.Rows.Add(new List<Cell> { new Cell { Value = section.Title, Style = StyleHeader }, new Cell { Value = null, Style = StyleHeader } });
                foreach (ReportField field in section.Fields)
                {
                    sheet.Rows.Add(new List<Cell> { new Cell { Value = field.Label, Style = StyleBold }, ValueCell(document, field.Value, field.Tone) });
                }
            }

            return sheet;
        }

        private static Sheet BuildTable(ReportDocument document, ReportTableSection table)
        {
            var sheet = new Sheet { Name = table.Title ?? "Table", FrozenHeader = true, FilterColumns = table.Columns.Count };
            sheet.Rows.Add(table.Columns.Select(c => new Cell { Value = c.Kind == ReportColumnKind.Duration ? c.Header + " (s)" : c.Header, Style = StyleHeader }).ToList());
            foreach (ReportRow row in table.Rows)
            {
                var cells = new List<Cell>();
                for (int i = 0; i < table.Columns.Count; i++)
                {
                    object value = i < row.Values.Length ? row.Values[i] : null;
                    Cell cell = ValueCell(document, value, table.Columns[i].ShowsTone ? row.Tone : ReportTone.Neutral);
                    cells.Add(cell);
                }

                sheet.Rows.Add(cells);
            }

            for (int i = 0; i < table.Columns.Count; i++)
            {
                ReportColumn column = table.Columns[i];
                int longest = table.Rows.Select(r => i < r.Values.Length ? ReportFormatting.Display(r.Values[i], column.Kind, document.TimeZone) : string.Empty)
                    .Select(t => t.Split('\n').Max(l => l.Length)).DefaultIfEmpty(0).Max();
                double width = column.Kind == ReportColumnKind.DateTime ? 20 : Math.Max(column.Header.Length + 4, Math.Min(70, longest + 2));
                sheet.Widths.Add(width);
            }

            return sheet;
        }

        private static Sheet BuildLog(ReportDocument document, ReportLogSection log)
        {
            var sheet = new Sheet { Name = log.Title ?? "Log", FrozenHeader = true, FilterColumns = 4 };
            sheet.Widths.AddRange(new double[] { 22, 12, 10, 120 });
            sheet.Rows.Add(new[] { "Time", "Level", "Source", "Message" }.Select(h => new Cell { Value = h, Style = StyleHeader }).ToList());
            foreach (ReportLogLine line in log.Lines)
            {
                sheet.Rows.Add(new List<Cell>
                {
                    new Cell { Value = Local(document, line.TimeUtc), Style = StyleDate },
                    new Cell { Value = line.Level, Style = ToneStyle(line.Tone, 0) },
                    new Cell { Value = line.Source },
                    new Cell { Value = line.Message, Style = (line.Message ?? string.Empty).Contains("\n") ? StyleWrap : 0 }
                });
            }

            return sheet;
        }

        private static Cell ValueCell(ReportDocument document, object value, ReportTone tone)
        {
            if (value is DateTime)
            {
                return new Cell { Value = Local(document, (DateTime)value), Style = StyleDate };
            }

            if (value is TimeSpan)
            {
                return new Cell { Value = ((TimeSpan)value).TotalSeconds, Style = StyleSeconds };
            }

            if (value is long || value is int)
            {
                return new Cell { Value = Convert.ToDouble(value, CultureInfo.InvariantCulture), Style = ToneStyle(tone, StyleInteger) };
            }

            if (value is decimal || value is double || value is float)
            {
                return new Cell { Value = Convert.ToDouble(value, CultureInfo.InvariantCulture), Style = ToneStyle(tone, 0) };
            }

            string text = value == null ? null : value.ToString();
            return new Cell { Value = text, Style = ToneStyle(tone, text != null && text.Contains("\n") ? StyleWrap : 0) };
        }

        /// <summary>Dates are stored as local (report zone) date serials; Excel has no time zones.</summary>
        private static LocalDate Local(ReportDocument document, DateTime utc)
        {
            return new LocalDate { Value = ReportFormatting.ToZone(utc, document.TimeZone) };
        }

        private sealed class LocalDate
        {
            public DateTime Value;
        }

        private static int ToneStyle(ReportTone tone, int fallback)
        {
            switch (tone)
            {
                case ReportTone.Success: return StyleSuccess;
                case ReportTone.Warning: return StyleWarning;
                case ReportTone.Danger: return StyleDanger;
                case ReportTone.Muted: return StyleMuted;
                case ReportTone.Info: return StyleInfo;
                default: return fallback;
            }
        }

        // ------------------------------------------------------------------ parts

        private static void Entry(ZipArchive zip, string name, Action<XmlWriter> write)
        {
            ZipArchiveEntry entry = zip.CreateEntry(name, CompressionLevel.Optimal);
            using (Stream stream = entry.Open())
            using (XmlWriter writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = false }))
            {
                writer.WriteStartDocument(true);
                write(writer);
                writer.WriteEndDocument();
            }
        }

        private static void ContentTypes(XmlWriter w, int sheetCount)
        {
            const string Ns = "http://schemas.openxmlformats.org/package/2006/content-types";
            w.WriteStartElement("Types", Ns);
            Default(w, Ns, "rels", "application/vnd.openxmlformats-package.relationships+xml");
            Default(w, Ns, "xml", "application/xml");
            Override(w, Ns, "/xl/workbook.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml");
            Override(w, Ns, "/xl/styles.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml");
            Override(w, Ns, "/docProps/core.xml", "application/vnd.openxmlformats-package.core-properties+xml");
            Override(w, Ns, "/docProps/app.xml", "application/vnd.openxmlformats-officedocument.extended-properties+xml");
            for (int i = 1; i <= sheetCount; i++)
            {
                Override(w, Ns, "/xl/worksheets/sheet" + i.ToString(CultureInfo.InvariantCulture) + ".xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml");
            }

            w.WriteEndElement();
        }

        private static void Default(XmlWriter w, string ns, string extension, string type)
        {
            w.WriteStartElement("Default", ns);
            w.WriteAttributeString("Extension", extension);
            w.WriteAttributeString("ContentType", type);
            w.WriteEndElement();
        }

        private static void Override(XmlWriter w, string ns, string part, string type)
        {
            w.WriteStartElement("Override", ns);
            w.WriteAttributeString("PartName", part);
            w.WriteAttributeString("ContentType", type);
            w.WriteEndElement();
        }

        private static void Relationships(XmlWriter w)
        {
            w.WriteStartElement("Relationships", PackageRelNs);
            Relationship(w, "rId1", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument", "xl/workbook.xml");
            Relationship(w, "rId2", "http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties", "docProps/core.xml");
            Relationship(w, "rId3", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/extended-properties", "docProps/app.xml");
            w.WriteEndElement();
        }

        private static void Relationship(XmlWriter w, string id, string type, string target)
        {
            w.WriteStartElement("Relationship", PackageRelNs);
            w.WriteAttributeString("Id", id);
            w.WriteAttributeString("Type", type);
            w.WriteAttributeString("Target", target);
            w.WriteEndElement();
        }

        private static void CoreProperties(XmlWriter w, ReportDocument document)
        {
            const string Cp = "http://schemas.openxmlformats.org/package/2006/metadata/core-properties";
            const string Dc = "http://purl.org/dc/elements/1.1/";
            const string DcTerms = "http://purl.org/dc/terms/";
            const string Xsi = "http://www.w3.org/2001/XMLSchema-instance";
            w.WriteStartElement("cp", "coreProperties", Cp);
            w.WriteAttributeString("xmlns", "dc", null, Dc);
            w.WriteAttributeString("xmlns", "dcterms", null, DcTerms);
            w.WriteAttributeString("xmlns", "xsi", null, Xsi);
            w.WriteElementString("dc", "title", Dc, ReportFormatting.XmlSafe(document.Title ?? "Report"));
            w.WriteElementString("dc", "creator", Dc, ReportFormatting.XmlSafe(document.GeneratedBy ?? string.Empty));
            w.WriteStartElement("dcterms", "created", DcTerms);
            w.WriteAttributeString("xsi", "type", Xsi, "dcterms:W3CDTF");
            w.WriteString(DateTime.SpecifyKind(document.GeneratedUtc, DateTimeKind.Utc).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture));
            w.WriteEndElement();
            w.WriteEndElement();
        }

        private static void AppProperties(XmlWriter w, ReportDocument document)
        {
            const string Ns = "http://schemas.openxmlformats.org/officeDocument/2006/extended-properties";
            w.WriteStartElement("Properties", Ns);
            w.WriteElementString("Application", Ns, ReportFormatting.XmlSafe(document.Producer ?? "Database Backup Restore Tool"));
            w.WriteEndElement();
        }

        private static void Workbook(XmlWriter w, IList<Sheet> sheets)
        {
            w.WriteStartElement("workbook", MainNs);
            w.WriteAttributeString("xmlns", "r", null, RelNs);
            w.WriteStartElement("sheets", MainNs);
            for (int i = 0; i < sheets.Count; i++)
            {
                w.WriteStartElement("sheet", MainNs);
                w.WriteAttributeString("name", sheets[i].Name);
                w.WriteAttributeString("sheetId", (i + 1).ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("id", RelNs, "rId" + (i + 1).ToString(CultureInfo.InvariantCulture));
                w.WriteEndElement();
            }

            w.WriteEndElement();
            List<int> filtered = Enumerable.Range(0, sheets.Count).Where(i => sheets[i].FilterColumns > 0 && sheets[i].Rows.Count > 1).ToList();
            if (filtered.Count > 0)
            {
                w.WriteStartElement("definedNames", MainNs);
                foreach (int i in filtered)
                {
                    w.WriteStartElement("definedName", MainNs);
                    w.WriteAttributeString("name", "_xlnm._FilterDatabase");
                    w.WriteAttributeString("localSheetId", i.ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("hidden", "1");
                    w.WriteString("'" + sheets[i].Name.Replace("'", "''") + "'!$A$1:$" + ColumnName(sheets[i].FilterColumns - 1) + "$" + sheets[i].Rows.Count.ToString(CultureInfo.InvariantCulture));
                    w.WriteEndElement();
                }

                w.WriteEndElement();
            }

            w.WriteEndElement();
        }

        private static void WorkbookRelationships(XmlWriter w, int sheetCount)
        {
            w.WriteStartElement("Relationships", PackageRelNs);
            for (int i = 1; i <= sheetCount; i++)
            {
                Relationship(w, "rId" + i.ToString(CultureInfo.InvariantCulture), "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet",
                    "worksheets/sheet" + i.ToString(CultureInfo.InvariantCulture) + ".xml");
            }

            Relationship(w, "rId" + (sheetCount + 1).ToString(CultureInfo.InvariantCulture), "http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles", "styles.xml");
            w.WriteEndElement();
        }

        private static void Styles(XmlWriter w)
        {
            w.WriteStartElement("styleSheet", MainNs);
            w.WriteStartElement("numFmts", MainNs);
            w.WriteAttributeString("count", "2");
            NumFmt(w, 164, "yyyy-mm-dd hh:mm:ss");
            NumFmt(w, 165, "0.000");
            w.WriteEndElement();

            // fonts: 0 normal, 1 bold, 2 title, 3 green, 4 amber, 5 red, 6 grey, 7 blue
            w.WriteStartElement("fonts", MainNs);
            w.WriteAttributeString("count", "8");
            Font(w, false, 11, null);
            Font(w, true, 11, null);
            Font(w, true, 14, null);
            Font(w, true, 11, "FF15803D");
            Font(w, true, 11, "FFB45309");
            Font(w, true, 11, "FFB91C1C");
            Font(w, false, 11, "FF64748B");
            Font(w, false, 11, "FF0369A1");
            w.WriteEndElement();

            w.WriteStartElement("fills", MainNs);
            w.WriteAttributeString("count", "3");
            w.WriteStartElement("fill", MainNs);
            w.WriteStartElement("patternFill", MainNs);
            w.WriteAttributeString("patternType", "none");
            w.WriteEndElement();
            w.WriteEndElement();
            w.WriteStartElement("fill", MainNs);
            w.WriteStartElement("patternFill", MainNs);
            w.WriteAttributeString("patternType", "gray125");
            w.WriteEndElement();
            w.WriteEndElement();
            w.WriteStartElement("fill", MainNs);
            w.WriteStartElement("patternFill", MainNs);
            w.WriteAttributeString("patternType", "solid");
            w.WriteStartElement("fgColor", MainNs);
            w.WriteAttributeString("rgb", "FFE2E8F0");
            w.WriteEndElement();
            w.WriteEndElement();
            w.WriteEndElement();
            w.WriteEndElement();

            w.WriteStartElement("borders", MainNs);
            w.WriteAttributeString("count", "1");
            w.WriteStartElement("border", MainNs);
            foreach (string side in new[] { "left", "right", "top", "bottom", "diagonal" })
            {
                w.WriteElementString(side, MainNs, string.Empty);
            }

            w.WriteEndElement();
            w.WriteEndElement();

            w.WriteStartElement("cellStyleXfs", MainNs);
            w.WriteAttributeString("count", "1");
            Xf(w, 0, 0, 0, false, false);
            w.WriteEndElement();

            // cellXfs: order must match the Style* constants
            w.WriteStartElement("cellXfs", MainNs);
            w.WriteAttributeString("count", "13");
            Xf(w, 0, 0, 0, true, false);      // 0 default
            Xf(w, 0, 1, 2, true, false);      // 1 header
            Xf(w, 164, 0, 0, true, false);    // 2 date
            Xf(w, 3, 0, 0, true, false);      // 3 integer
            Xf(w, 165, 0, 0, true, false);    // 4 seconds
            Xf(w, 0, 2, 0, true, false);      // 5 title
            Xf(w, 0, 1, 0, true, false);      // 6 bold
            Xf(w, 0, 3, 0, true, false);      // 7 success
            Xf(w, 0, 4, 0, true, false);      // 8 warning
            Xf(w, 0, 5, 0, true, false);      // 9 danger
            Xf(w, 0, 6, 0, true, false);      // 10 muted
            Xf(w, 0, 7, 0, true, false);      // 11 info
            Xf(w, 0, 0, 0, true, true);       // 12 wrap
            w.WriteEndElement();

            w.WriteStartElement("cellStyles", MainNs);
            w.WriteAttributeString("count", "1");
            w.WriteStartElement("cellStyle", MainNs);
            w.WriteAttributeString("name", "Normal");
            w.WriteAttributeString("xfId", "0");
            w.WriteAttributeString("builtinId", "0");
            w.WriteEndElement();
            w.WriteEndElement();
            w.WriteEndElement();
        }

        private static void NumFmt(XmlWriter w, int id, string code)
        {
            w.WriteStartElement("numFmt", MainNs);
            w.WriteAttributeString("numFmtId", id.ToString(CultureInfo.InvariantCulture));
            w.WriteAttributeString("formatCode", code);
            w.WriteEndElement();
        }

        private static void Font(XmlWriter w, bool bold, int size, string color)
        {
            w.WriteStartElement("font", MainNs);
            if (bold)
            {
                w.WriteElementString("b", MainNs, string.Empty);
            }

            w.WriteStartElement("sz", MainNs);
            w.WriteAttributeString("val", size.ToString(CultureInfo.InvariantCulture));
            w.WriteEndElement();
            if (color != null)
            {
                w.WriteStartElement("color", MainNs);
                w.WriteAttributeString("rgb", color);
                w.WriteEndElement();
            }

            w.WriteStartElement("name", MainNs);
            w.WriteAttributeString("val", "Calibri");
            w.WriteEndElement();
            w.WriteStartElement("family", MainNs);
            w.WriteAttributeString("val", "2");
            w.WriteEndElement();
            w.WriteEndElement();
        }

        private static void Xf(XmlWriter w, int numFmt, int font, int fill, bool withXfId, bool wrap)
        {
            w.WriteStartElement("xf", MainNs);
            w.WriteAttributeString("numFmtId", numFmt.ToString(CultureInfo.InvariantCulture));
            w.WriteAttributeString("fontId", font.ToString(CultureInfo.InvariantCulture));
            w.WriteAttributeString("fillId", fill.ToString(CultureInfo.InvariantCulture));
            w.WriteAttributeString("borderId", "0");
            if (withXfId)
            {
                w.WriteAttributeString("xfId", "0");
            }

            if (numFmt != 0)
            {
                w.WriteAttributeString("applyNumberFormat", "1");
            }

            if (font != 0)
            {
                w.WriteAttributeString("applyFont", "1");
            }

            if (fill != 0)
            {
                w.WriteAttributeString("applyFill", "1");
            }

            if (wrap)
            {
                w.WriteAttributeString("applyAlignment", "1");
                w.WriteStartElement("alignment", MainNs);
                w.WriteAttributeString("wrapText", "1");
                w.WriteAttributeString("vertical", "top");
                w.WriteEndElement();
            }

            w.WriteEndElement();
        }

        private static void Worksheet(XmlWriter w, Sheet sheet)
        {
            w.WriteStartElement("worksheet", MainNs);
            w.WriteAttributeString("xmlns", "r", null, RelNs);
            w.WriteStartElement("sheetViews", MainNs);
            w.WriteStartElement("sheetView", MainNs);
            w.WriteAttributeString("workbookViewId", "0");
            if (sheet.FrozenHeader)
            {
                w.WriteStartElement("pane", MainNs);
                w.WriteAttributeString("ySplit", "1");
                w.WriteAttributeString("topLeftCell", "A2");
                w.WriteAttributeString("activePane", "bottomLeft");
                w.WriteAttributeString("state", "frozen");
                w.WriteEndElement();
            }

            w.WriteEndElement();
            w.WriteEndElement();
            w.WriteStartElement("sheetFormatPr", MainNs);
            w.WriteAttributeString("defaultRowHeight", "15");
            w.WriteEndElement();
            if (sheet.Widths.Count > 0)
            {
                w.WriteStartElement("cols", MainNs);
                for (int i = 0; i < sheet.Widths.Count; i++)
                {
                    w.WriteStartElement("col", MainNs);
                    w.WriteAttributeString("min", (i + 1).ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("max", (i + 1).ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("width", sheet.Widths[i].ToString("0.##", CultureInfo.InvariantCulture));
                    w.WriteAttributeString("customWidth", "1");
                    w.WriteEndElement();
                }

                w.WriteEndElement();
            }

            w.WriteStartElement("sheetData", MainNs);
            for (int r = 0; r < sheet.Rows.Count; r++)
            {
                w.WriteStartElement("row", MainNs);
                w.WriteAttributeString("r", (r + 1).ToString(CultureInfo.InvariantCulture));
                for (int c = 0; c < sheet.Rows[r].Count; c++)
                {
                    WriteCell(w, sheet.Rows[r][c], ColumnName(c) + (r + 1).ToString(CultureInfo.InvariantCulture));
                }

                w.WriteEndElement();
            }

            w.WriteEndElement();
            if (sheet.FilterColumns > 0 && sheet.Rows.Count > 1)
            {
                w.WriteStartElement("autoFilter", MainNs);
                w.WriteAttributeString("ref", "A1:" + ColumnName(sheet.FilterColumns - 1) + sheet.Rows.Count.ToString(CultureInfo.InvariantCulture));
                w.WriteEndElement();
            }

            w.WriteEndElement();
        }

        private static void WriteCell(XmlWriter w, Cell cell, string reference)
        {
            w.WriteStartElement("c", MainNs);
            w.WriteAttributeString("r", reference);
            if (cell.Style != 0)
            {
                w.WriteAttributeString("s", cell.Style.ToString(CultureInfo.InvariantCulture));
            }

            object value = cell.Value;
            var date = value as LocalDate;
            if (date != null)
            {
                w.WriteElementString("v", MainNs, date.Value.ToOADate().ToString("R", CultureInfo.InvariantCulture));
            }
            else if (value is double)
            {
                w.WriteElementString("v", MainNs, ((double)value).ToString("R", CultureInfo.InvariantCulture));
            }
            else if (value != null)
            {
                string text = ReportFormatting.XmlSafe(value.ToString());
                if (text.Length > MaxCellText)
                {
                    text = text.Substring(0, MaxCellText - 3) + "...";
                }

                w.WriteAttributeString("t", "inlineStr");
                w.WriteStartElement("is", MainNs);
                w.WriteStartElement("t", MainNs);
                w.WriteAttributeString("xml", "space", null, "preserve");
                w.WriteString(text);
                w.WriteEndElement();
                w.WriteEndElement();
            }

            w.WriteEndElement();
        }

        // ------------------------------------------------------------------ helpers

        internal static string ColumnName(int index)
        {
            var name = new StringBuilder();
            index++;
            while (index > 0)
            {
                int remainder = (index - 1) % 26;
                name.Insert(0, (char)('A' + remainder));
                index = (index - 1) / 26;
            }

            return name.ToString();
        }

        /// <summary>Excel sheet names: at most 31 characters, none of : \ / ? * [ ], not starting or ending with an apostrophe.</summary>
        internal static string SheetName(string name)
        {
            var builder = new StringBuilder();
            foreach (char c in ReportFormatting.XmlSafe(name ?? "Sheet"))
            {
                builder.Append(":\\/?*[]".IndexOf(c) >= 0 || char.IsControl(c) ? '_' : c);
            }

            string result = builder.ToString().Trim().Trim('\'');
            if (result.Length == 0)
            {
                result = "Sheet";
            }

            return result.Length > 31 ? result.Substring(0, 31) : result;
        }

        private static string UniqueName(string name, HashSet<string> used)
        {
            string candidate = name;
            for (int i = 2; !used.Add(candidate); i++)
            {
                string suffix = " (" + i.ToString(CultureInfo.InvariantCulture) + ")";
                candidate = (name.Length + suffix.Length > 31 ? name.Substring(0, 31 - suffix.Length) : name) + suffix;
            }

            return candidate;
        }
    }
}
