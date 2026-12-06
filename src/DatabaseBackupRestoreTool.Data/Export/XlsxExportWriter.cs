using System;
using System.Collections.Generic;
using System.Data.SqlTypes;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.Export
{
    /// <summary>
    /// An Excel workbook (.xlsx, Office Open XML) written row by row into the zip package, so the memory use does not
    /// grow with the table. One sheet per table; a table with more rows than a sheet holds (1,048,576 including the
    /// header) continues on "Name (2)", "Name (3)" and so on.
    /// <list type="bullet">
    /// <item>Numbers are numeric cells, unless they have more than 15 significant digits (Excel would round them): those
    /// are text cells so that nothing is lost.</item>
    /// <item>Dates from 1900-03-01 on are date cells; earlier dates, values with more precision than a millisecond (Excel keeps
    /// no more), datetimeoffset, time, uniqueidentifier and binary are text.</item>
    /// <item>Carriage returns are written as _x000D_, as Excel does, so CR LF line breaks are kept (XML readers turn a raw
    /// CR LF into LF).</item>
    /// <item>Text is always a text cell (inline string), never a formula. Text longer than a cell holds (32,767
    /// characters) is cut, with a warning.</item>
    /// </list>
    /// </summary>
    public sealed class XlsxExportWriter : IExportWriter
    {
        public const int MaxSheetRows = 1048576;
        public const int MaxCellText = 32767;

        private const string MainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private const string RelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        private const string PackageRelNs = "http://schemas.openxmlformats.org/package/2006/relationships";

        private const int StyleHeader = 1;
        private const int StyleDate = 2;
        private const int StyleDateTime = 3;
        private const int StyleDateTimeFraction = 4;

        private static readonly DateTime FirstExcelDate = new DateTime(1900, 3, 1);
        private static readonly Regex EscapeLike = new Regex("_x[0-9A-Fa-f]{4}_", RegexOptions.CultureInvariant);

        private readonly Stream _output;
        private readonly ZipArchive _zip;
        private readonly ExportFileOptions _options;
        private readonly string _producer;
        private readonly WarningCounter _warnings = new WarningCounter();
        private readonly List<SheetInfo> _sheets = new List<SheetInfo>();
        private readonly HashSet<string> _sheetNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly StringBuilder _cellReference = new StringBuilder(12);

        private ExportTableContext _table;
        private string[] _columnLetters;
        private Stream _sheetStream;
        private XmlWriter _sheet;
        private int _sheetRow;
        private int _part;
        private DateTime _createdUtc;
        private bool _completed;

        public XlsxExportWriter(Stream output, ExportFileOptions options, string producer)
        {
            _output = Guard.NotNull(output, nameof(output));
            _options = Guard.NotNull(options, nameof(options));
            _producer = string.IsNullOrEmpty(producer) ? "Database Backup Restore Tool" : producer;
            _zip = new ZipArchive(output, ZipArchiveMode.Create, true, Encoding.UTF8);
            _createdUtc = DateTime.UtcNow;
        }

        public IReadOnlyList<string> Warnings => _warnings.ToList();

        public void BeginTable(ExportTableContext table)
        {
            Guard.NotNull(table, nameof(table));
            if (_sheet != null)
            {
                throw new InvalidOperationException("End the previous table first.");
            }

            _table = table;
            _createdUtc = table.ExportedUtc == default(DateTime) ? _createdUtc : table.ExportedUtc;
            _columnLetters = Enumerable.Range(0, table.Columns.Count).Select(ColumnName).ToArray();
            _part = 1;
            OpenSheet();
        }

        public void WriteRow(object[] values)
        {
            if (_sheetRow >= MaxSheetRows)
            {
                CloseSheet();
                _part++;
                OpenSheet();
                _warnings.Add("{0} table(s) have more rows than an Excel sheet holds; they continue on further sheets named \"(2)\", \"(3)\" and so on.");
            }

            _sheetRow++;
            string row = _sheetRow.ToString(CultureInfo.InvariantCulture);
            _sheet.WriteStartElement("row", MainNs);
            _sheet.WriteAttributeString("r", row);
            for (int i = 0; i < values.Length; i++)
            {
                WriteCell(_columnLetters[i] + row, values[i], _table.Columns[i]);
            }

            _sheet.WriteEndElement();
        }

        public void EndTable(long rows)
        {
            CloseSheet();
            _table = null;
        }

        public void Complete()
        {
            if (_completed)
            {
                return;
            }

            if (_sheet != null)
            {
                CloseSheet();
            }

            if (_sheets.Count == 0)
            {
                throw new InvalidOperationException("A workbook needs at least one table.");
            }

            Entry("[Content_Types].xml", ContentTypes);
            Entry("_rels/.rels", PackageRelationships);
            Entry("docProps/core.xml", CoreProperties);
            Entry("docProps/app.xml", AppProperties);
            Entry("xl/workbook.xml", Workbook);
            Entry("xl/_rels/workbook.xml.rels", WorkbookRelationships);
            Entry("xl/styles.xml", Styles);
            _zip.Dispose();
            _completed = true;
        }

        public void Dispose()
        {
            if (_sheet != null)
            {
                _sheet.Dispose();
                _sheetStream.Dispose();
                _sheet = null;
            }

            if (!_completed)
            {
                _zip.Dispose();
                _completed = true;
            }

            _output.Dispose();
        }

        /// <summary>A, B, ..., Z, AA, AB, ... for a zero-based column index.</summary>
        internal static string ColumnName(int index)
        {
            var name = new StringBuilder();
            int n = index + 1;
            while (n > 0)
            {
                int remainder = (n - 1) % 26;
                name.Insert(0, (char)('A' + remainder));
                n = (n - 1) / 26;
            }

            return name.ToString();
        }

        /// <summary>A valid sheet name: at most 31 characters, none of []:*?/\, not starting or ending with an apostrophe.</summary>
        internal static string SheetName(string name)
        {
            var text = new StringBuilder();
            foreach (char c in name ?? string.Empty)
            {
                text.Append("[]:*?/\\".IndexOf(c) >= 0 || char.IsControl(c) ? '_' : c);
            }

            string result = text.ToString().Trim().Trim('\'');
            if (result.Length == 0)
            {
                result = "Sheet";
            }

            return result.Length > 31 ? result.Substring(0, 31) : result;
        }

        /// <summary>
        /// Text for a cell: characters XML cannot hold are written as _xHHHH_ (Excel decodes them), and text that already
        /// looks like such an escape gets its underscore escaped so that it reads back unchanged.
        /// </summary>
        internal static string CellText(string text)
        {
            text = EscapeLike.Replace(text, m => "_x005F" + m.Value);
            if (XmlExportWriter.IsXmlSafe(text) && text.IndexOf('\r') < 0)
            {
                return text;
            }

            var builder = new StringBuilder(text.Length + 16);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    builder.Append(c).Append(text[i + 1]);
                    i++;
                }
                else if (XmlConvert.IsXmlChar(c) && c != '\r')
                {
                    builder.Append(c);
                }
                else
                {
                    builder.Append("_x").Append(((int)c).ToString("X4", CultureInfo.InvariantCulture)).Append('_');
                }
            }

            return builder.ToString();
        }

        private void OpenSheet()
        {
            string baseName = string.Equals(_table.Schema, "dbo", StringComparison.OrdinalIgnoreCase) ? _table.Name : _table.Schema + "." + _table.Name;
            string name = UniqueSheetName(_part == 1 ? baseName : baseName + " (" + _part.ToString(CultureInfo.InvariantCulture) + ")");
            var info = new SheetInfo { Name = name, Number = _sheets.Count + 1 };
            _sheets.Add(info);
            ZipArchiveEntry entry = _zip.CreateEntry("xl/worksheets/sheet" + info.Number.ToString(CultureInfo.InvariantCulture) + ".xml", CompressionLevel.Fastest);
            _sheetStream = entry.Open();
            _sheet = XmlWriter.Create(_sheetStream, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = false });
            _sheet.WriteStartDocument(true);
            _sheet.WriteStartElement("worksheet", MainNs);
            _sheet.WriteAttributeString("xmlns", "r", null, RelNs);

            _sheet.WriteStartElement("sheetViews", MainNs);
            _sheet.WriteStartElement("sheetView", MainNs);
            if (info.Number == 1)
            {
                _sheet.WriteAttributeString("tabSelected", "1");
            }

            _sheet.WriteAttributeString("workbookViewId", "0");
            if (_options.IncludeHeaders)
            {
                _sheet.WriteStartElement("pane", MainNs);
                _sheet.WriteAttributeString("ySplit", "1");
                _sheet.WriteAttributeString("topLeftCell", "A2");
                _sheet.WriteAttributeString("activePane", "bottomLeft");
                _sheet.WriteAttributeString("state", "frozen");
                _sheet.WriteEndElement();
            }

            _sheet.WriteEndElement();
            _sheet.WriteEndElement();

            _sheet.WriteStartElement("sheetFormatPr", MainNs);
            _sheet.WriteAttributeString("defaultRowHeight", "15");
            _sheet.WriteEndElement();

            if (_table.Columns.Count > 0)
            {
                _sheet.WriteStartElement("cols", MainNs);
                for (int i = 0; i < _table.Columns.Count; i++)
                {
                    _sheet.WriteStartElement("col", MainNs);
                    string index = (i + 1).ToString(CultureInfo.InvariantCulture);
                    _sheet.WriteAttributeString("min", index);
                    _sheet.WriteAttributeString("max", index);
                    _sheet.WriteAttributeString("width", Width(_table.Columns[i]).ToString("0.##", CultureInfo.InvariantCulture));
                    _sheet.WriteAttributeString("customWidth", "1");
                    _sheet.WriteEndElement();
                }

                _sheet.WriteEndElement();
            }

            _sheet.WriteStartElement("sheetData", MainNs);
            _sheetRow = 0;
            if (_options.IncludeHeaders)
            {
                _sheetRow = 1;
                _sheet.WriteStartElement("row", MainNs);
                _sheet.WriteAttributeString("r", "1");
                for (int i = 0; i < _table.Columns.Count; i++)
                {
                    WriteText(_columnLetters[i] + "1", _table.Columns[i].Name, StyleHeader);
                }

                _sheet.WriteEndElement();
            }
        }

        private void CloseSheet()
        {
            _sheet.WriteEndElement(); // sheetData
            SheetInfo info = _sheets[_sheets.Count - 1];
            if (_options.IncludeHeaders && _table.Columns.Count > 0 && _sheetRow > 1)
            {
                info.FilterRange = "$A$1:$" + _columnLetters[_columnLetters.Length - 1] + "$" + _sheetRow.ToString(CultureInfo.InvariantCulture);
                _sheet.WriteStartElement("autoFilter", MainNs);
                _sheet.WriteAttributeString("ref", "A1:" + _columnLetters[_columnLetters.Length - 1] + _sheetRow.ToString(CultureInfo.InvariantCulture));
                _sheet.WriteEndElement();
            }

            _sheet.WriteEndElement(); // worksheet
            _sheet.WriteEndDocument();
            _sheet.Dispose();
            _sheetStream.Dispose();
            _sheet = null;
            _sheetStream = null;
        }

        private void WriteCell(string reference, object value, ExportColumn column)
        {
            if (value == null || value is DBNull)
            {
                return;
            }

            if (value is bool)
            {
                _sheet.WriteStartElement("c", MainNs);
                _sheet.WriteAttributeString("r", reference);
                _sheet.WriteAttributeString("t", "b");
                _sheet.WriteElementString("v", MainNs, (bool)value ? "1" : "0");
                _sheet.WriteEndElement();
                return;
            }

            if (ExportValueText.IsNumber(value))
            {
                string number = ExportValueText.ToText(value, column, ' ');
                if (SignificantDigits(number) <= 15 || value is double || value is float)
                {
                    WriteNumber(reference, number, 0);
                }
                else
                {
                    WriteText(reference, number, 0);
                    _warnings.Add("{0} number(s) have more than 15 significant digits; they are text cells so that Excel does not round them.");
                }

                return;
            }

            if (value is DateTime)
            {
                var date = (DateTime)value;
                bool subMillisecond = date.Ticks % TimeSpan.TicksPerMillisecond != 0;
                if (subMillisecond)
                {
                    _warnings.Add("{0} date/time value(s) have more precision than Excel keeps (milliseconds); they are text cells so that the value is exact.");
                }

                if (date >= FirstExcelDate && !subMillisecond)
                {
                    int style = column.TypeName == "date" ? StyleDate
                        : column.TypeName == "datetime" || (column.TypeName == "datetime2" && column.Scale > 0) ? StyleDateTimeFraction
                        : StyleDateTime;
                    WriteNumber(reference, date.ToOADate().ToString("R", CultureInfo.InvariantCulture), style);
                }
                else
                {
                    WriteText(reference, ExportValueText.DateTimeText(date, column, ' '), 0);
                }

                return;
            }

            string text = value as string ?? ExportValueText.ToText(value, column, ' ');
            if (text.Length > MaxCellText)
            {
                text = text.Substring(0, MaxCellText);
                _warnings.Add("{0} value(s) are longer than an Excel cell holds (32,767 characters) and were cut. Use CSV, JSON, XML or SQL to keep them complete.");
            }

            WriteText(reference, text, 0);
        }

        private void WriteNumber(string reference, string number, int style)
        {
            _sheet.WriteStartElement("c", MainNs);
            _sheet.WriteAttributeString("r", reference);
            if (style != 0)
            {
                _sheet.WriteAttributeString("s", style.ToString(CultureInfo.InvariantCulture));
            }

            _sheet.WriteElementString("v", MainNs, number);
            _sheet.WriteEndElement();
        }

        private void WriteText(string reference, string text, int style)
        {
            _sheet.WriteStartElement("c", MainNs);
            _sheet.WriteAttributeString("r", reference);
            if (style != 0)
            {
                _sheet.WriteAttributeString("s", style.ToString(CultureInfo.InvariantCulture));
            }

            _sheet.WriteAttributeString("t", "inlineStr");
            _sheet.WriteStartElement("is", MainNs);
            _sheet.WriteStartElement("t", MainNs);
            string cell = CellText(text);
            if (cell.Length > 0 && (char.IsWhiteSpace(cell[0]) || char.IsWhiteSpace(cell[cell.Length - 1]) || cell.IndexOf('\n') >= 0))
            {
                _sheet.WriteAttributeString("xml", "space", "http://www.w3.org/XML/1998/namespace", "preserve");
            }

            _sheet.WriteString(cell);
            _sheet.WriteEndElement();
            _sheet.WriteEndElement();
            _sheet.WriteEndElement();
        }

        internal static int SignificantDigits(string number)
        {
            int digits = 0;
            bool leading = true;
            int trailingZeros = 0;
            bool afterPoint = false;
            foreach (char c in number)
            {
                if (c == 'E' || c == 'e')
                {
                    break;
                }

                if (c == '.')
                {
                    afterPoint = true;
                    continue;
                }

                if (c < '0' || c > '9')
                {
                    continue;
                }

                if (leading && c == '0')
                {
                    continue;
                }

                leading = false;
                digits++;
                trailingZeros = c == '0' ? trailingZeros + 1 : 0;
            }

            // Trailing zeros after the decimal point do not count (12.500 has 3 significant digits).
            return afterPoint ? digits - trailingZeros : digits;
        }

        private static double Width(ExportColumn column)
        {
            int header = (column.Name ?? string.Empty).Length + 2;
            int content;
            switch (column.TypeName)
            {
                case "bit":
                    content = 7;
                    break;
                case "tinyint":
                case "smallint":
                case "int":
                    content = 10;
                    break;
                case "bigint":
                case "decimal":
                case "numeric":
                case "money":
                case "smallmoney":
                case "float":
                case "real":
                    content = 14;
                    break;
                case "date":
                    content = 12;
                    break;
                case "datetime":
                case "datetime2":
                case "smalldatetime":
                    content = 22;
                    break;
                case "datetimeoffset":
                    content = 32;
                    break;
                case "uniqueidentifier":
                    content = 38;
                    break;
                default:
                    content = 24;
                    break;
            }

            return Math.Min(60, Math.Max(header, content));
        }

        private string UniqueSheetName(string name)
        {
            string candidate = SheetName(name);
            int counter = 2;
            while (!_sheetNames.Add(candidate))
            {
                string suffix = " (" + counter.ToString(CultureInfo.InvariantCulture) + ")";
                string stem = SheetName(name);
                candidate = (stem.Length + suffix.Length > 31 ? stem.Substring(0, 31 - suffix.Length) : stem) + suffix;
                counter++;
            }

            return candidate;
        }

        private void Entry(string name, Action<XmlWriter> write)
        {
            ZipArchiveEntry entry = _zip.CreateEntry(name, CompressionLevel.Optimal);
            using (Stream stream = entry.Open())
            using (XmlWriter writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = false }))
            {
                writer.WriteStartDocument(true);
                write(writer);
                writer.WriteEndDocument();
            }
        }

        private void ContentTypes(XmlWriter w)
        {
            const string Ns = "http://schemas.openxmlformats.org/package/2006/content-types";
            w.WriteStartElement("Types", Ns);
            Default(w, Ns, "rels", "application/vnd.openxmlformats-package.relationships+xml");
            Default(w, Ns, "xml", "application/xml");
            Override(w, Ns, "/xl/workbook.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml");
            Override(w, Ns, "/xl/styles.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml");
            Override(w, Ns, "/docProps/core.xml", "application/vnd.openxmlformats-package.core-properties+xml");
            Override(w, Ns, "/docProps/app.xml", "application/vnd.openxmlformats-officedocument.extended-properties+xml");
            foreach (SheetInfo sheet in _sheets)
            {
                Override(w, Ns, "/xl/worksheets/sheet" + sheet.Number.ToString(CultureInfo.InvariantCulture) + ".xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml");
            }

            w.WriteEndElement();
        }

        private static void Default(XmlWriter w, string ns, string extension, string contentType)
        {
            w.WriteStartElement("Default", ns);
            w.WriteAttributeString("Extension", extension);
            w.WriteAttributeString("ContentType", contentType);
            w.WriteEndElement();
        }

        private static void Override(XmlWriter w, string ns, string part, string contentType)
        {
            w.WriteStartElement("Override", ns);
            w.WriteAttributeString("PartName", part);
            w.WriteAttributeString("ContentType", contentType);
            w.WriteEndElement();
        }

        private static void PackageRelationships(XmlWriter w)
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

        private void CoreProperties(XmlWriter w)
        {
            const string Cp = "http://schemas.openxmlformats.org/package/2006/metadata/core-properties";
            const string Dc = "http://purl.org/dc/elements/1.1/";
            const string DcTerms = "http://purl.org/dc/terms/";
            const string Xsi = "http://www.w3.org/2001/XMLSchema-instance";
            w.WriteStartElement("cp", "coreProperties", Cp);
            w.WriteAttributeString("xmlns", "dc", null, Dc);
            w.WriteAttributeString("xmlns", "dcterms", null, DcTerms);
            w.WriteAttributeString("xmlns", "xsi", null, Xsi);
            w.WriteElementString("dc", "title", Dc, "Data export");
            w.WriteStartElement("dcterms", "created", DcTerms);
            w.WriteAttributeString("xsi", "type", Xsi, "dcterms:W3CDTF");
            w.WriteString(DateTime.SpecifyKind(_createdUtc, DateTimeKind.Utc).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture));
            w.WriteEndElement();
            w.WriteEndElement();
        }

        private void AppProperties(XmlWriter w)
        {
            const string Ns = "http://schemas.openxmlformats.org/officeDocument/2006/extended-properties";
            w.WriteStartElement("Properties", Ns);
            w.WriteElementString("Application", Ns, CellText(_producer));
            w.WriteEndElement();
        }

        private void Workbook(XmlWriter w)
        {
            w.WriteStartElement("workbook", MainNs);
            w.WriteAttributeString("xmlns", "r", null, RelNs);
            w.WriteStartElement("sheets", MainNs);
            foreach (SheetInfo sheet in _sheets)
            {
                w.WriteStartElement("sheet", MainNs);
                w.WriteAttributeString("name", CellText(sheet.Name));
                w.WriteAttributeString("sheetId", sheet.Number.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("id", RelNs, "rId" + sheet.Number.ToString(CultureInfo.InvariantCulture));
                w.WriteEndElement();
            }

            w.WriteEndElement();
            SheetInfo[] filtered = _sheets.Where(s => s.FilterRange != null).ToArray();
            if (filtered.Length > 0)
            {
                w.WriteStartElement("definedNames", MainNs);
                foreach (SheetInfo sheet in filtered)
                {
                    w.WriteStartElement("definedName", MainNs);
                    w.WriteAttributeString("name", "_xlnm._FilterDatabase");
                    w.WriteAttributeString("localSheetId", (sheet.Number - 1).ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("hidden", "1");
                    w.WriteString("'" + sheet.Name.Replace("'", "''") + "'!" + sheet.FilterRange);
                    w.WriteEndElement();
                }

                w.WriteEndElement();
            }

            w.WriteEndElement();
        }

        private void WorkbookRelationships(XmlWriter w)
        {
            w.WriteStartElement("Relationships", PackageRelNs);
            foreach (SheetInfo sheet in _sheets)
            {
                string number = sheet.Number.ToString(CultureInfo.InvariantCulture);
                Relationship(w, "rId" + number, "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet", "worksheets/sheet" + number + ".xml");
            }

            Relationship(w, "rId" + (_sheets.Count + 1).ToString(CultureInfo.InvariantCulture), "http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles", "styles.xml");
            w.WriteEndElement();
        }

        private static void Styles(XmlWriter w)
        {
            w.WriteStartElement("styleSheet", MainNs);
            w.WriteStartElement("numFmts", MainNs);
            w.WriteAttributeString("count", "3");
            NumberFormat(w, 164, "yyyy-mm-dd");
            NumberFormat(w, 165, "yyyy-mm-dd hh:mm:ss");
            NumberFormat(w, 166, "yyyy-mm-dd hh:mm:ss.000");
            w.WriteEndElement();

            w.WriteStartElement("fonts", MainNs);
            w.WriteAttributeString("count", "2");
            Font(w, false);
            Font(w, true);
            w.WriteEndElement();

            w.WriteStartElement("fills", MainNs);
            w.WriteAttributeString("count", "3");
            Fill(w, "none", null);
            Fill(w, "gray125", null);
            Fill(w, "solid", "FFE7ECF3");
            w.WriteEndElement();

            w.WriteStartElement("borders", MainNs);
            w.WriteAttributeString("count", "1");
            w.WriteStartElement("border", MainNs);
            foreach (string side in new[] { "left", "right", "top", "bottom", "diagonal" })
            {
                w.WriteStartElement(side, MainNs);
                w.WriteEndElement();
            }

            w.WriteEndElement();
            w.WriteEndElement();

            w.WriteStartElement("cellStyleXfs", MainNs);
            w.WriteAttributeString("count", "1");
            Xf(w, 0, 0, 0, false);
            w.WriteEndElement();

            w.WriteStartElement("cellXfs", MainNs);
            w.WriteAttributeString("count", "5");
            Xf(w, 0, 0, 0, true);
            Xf(w, 0, 1, 2, true);
            Xf(w, 164, 0, 0, true);
            Xf(w, 165, 0, 0, true);
            Xf(w, 166, 0, 0, true);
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

        private static void NumberFormat(XmlWriter w, int id, string code)
        {
            w.WriteStartElement("numFmt", MainNs);
            w.WriteAttributeString("numFmtId", id.ToString(CultureInfo.InvariantCulture));
            w.WriteAttributeString("formatCode", code);
            w.WriteEndElement();
        }

        private static void Font(XmlWriter w, bool bold)
        {
            w.WriteStartElement("font", MainNs);
            if (bold)
            {
                w.WriteStartElement("b", MainNs);
                w.WriteEndElement();
            }

            w.WriteStartElement("sz", MainNs);
            w.WriteAttributeString("val", "11");
            w.WriteEndElement();
            w.WriteStartElement("name", MainNs);
            w.WriteAttributeString("val", "Calibri");
            w.WriteEndElement();
            w.WriteStartElement("family", MainNs);
            w.WriteAttributeString("val", "2");
            w.WriteEndElement();
            w.WriteEndElement();
        }

        private static void Fill(XmlWriter w, string pattern, string color)
        {
            w.WriteStartElement("fill", MainNs);
            w.WriteStartElement("patternFill", MainNs);
            w.WriteAttributeString("patternType", pattern);
            if (color != null)
            {
                w.WriteStartElement("fgColor", MainNs);
                w.WriteAttributeString("rgb", color);
                w.WriteEndElement();
                w.WriteStartElement("bgColor", MainNs);
                w.WriteAttributeString("indexed", "64");
                w.WriteEndElement();
            }

            w.WriteEndElement();
            w.WriteEndElement();
        }

        private static void Xf(XmlWriter w, int numFmt, int font, int fill, bool withXfId)
        {
            w.WriteStartElement("xf", MainNs);
            w.WriteAttributeString("numFmtId", numFmt.ToString(CultureInfo.InvariantCulture));
            w.WriteAttributeString("fontId", font.ToString(CultureInfo.InvariantCulture));
            w.WriteAttributeString("fillId", fill.ToString(CultureInfo.InvariantCulture));
            w.WriteAttributeString("borderId", "0");
            if (withXfId)
            {
                w.WriteAttributeString("xfId", "0");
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
            }

            w.WriteEndElement();
        }

        private sealed class SheetInfo
        {
            public string Name;
            public int Number;
            public string FilterRange;
        }
    }
}
