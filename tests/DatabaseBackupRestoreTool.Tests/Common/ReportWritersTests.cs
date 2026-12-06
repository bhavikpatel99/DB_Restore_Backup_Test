using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using DatabaseBackupRestoreTool.Common.Reporting;
using DatabaseBackupRestoreTool.Tests.Fakes;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Common
{
    [TestFixture]
    public class ReportWritersTests
    {
        private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

        // ------------------------------------------------------------------ CSV

        [Test]
        public void Csv_HasBomHeaderContextAndOneLinePerRow()
        {
            byte[] bytes = Write(new CsvReportWriter().Write, ReportSamples.Document());

            Assert.That(bytes.Take(3), Is.EqualTo(new byte[] { 0xEF, 0xBB, 0xBF }));
            string[] lines = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3).Split(new[] { "\r\n" }, StringSplitOptions.None);
            Assert.That(lines[0], Is.EqualTo("Session ID,#,Script,Start time,Duration (s),Status,Message"));
            Assert.That(lines.Length, Is.EqualTo(5), "header, 3 rows and the empty line after the last CRLF");
            Assert.That(lines[1], Does.StartWith("abc,1,Script_1.sql,2026-03-14T09:30:01.000+00:00,0.250,Passed,"));
            Assert.That(lines[4], Is.Empty);
        }

        [Test]
        public void Csv_QuotesSeparatorsAndPrefixesFormulas()
        {
            string text = Encoding.UTF8.GetString(Write(new CsvReportWriter().Write, ReportSamples.Document()));

            StringAssert.Contains("\"ok, \"\"quoted\"\"\"", text);
            StringAssert.Contains("\"'=HYPERLINK(\"\"http://example.invalid\"\")\"", text);
            Assert.That(text, Does.Not.Contain(",=HYPERLINK"));
        }

        [TestCase("=1+1", "'=1+1")]
        [TestCase("+SUM(A1)", "'+SUM(A1)")]
        [TestCase("-2", "'-2")]
        [TestCase("@cmd", "'@cmd")]
        [TestCase("plain", "plain")]
        [TestCase("", "")]
        public void Csv_Protect(string input, string expected)
        {
            Assert.That(CsvReportWriter.Protect(input), Is.EqualTo(expected));
        }

        [Test]
        public void Csv_NumbersAreNotPrefixedEvenWhenNegative()
        {
            var document = ReportSamples.Document(1);
            document.PrimaryTable.Rows.Clear();
            document.PrimaryTable.Rows.Add(new ReportRow(ReportTone.Neutral, -5L, "x", null, null, "Passed", null));

            string text = Encoding.UTF8.GetString(Write(new CsvReportWriter().Write, document));

            StringAssert.Contains("abc,-5,x,,,Passed,", text);
        }

        [Test]
        public void Csv_WithoutTableWritesOnlyTheHeader()
        {
            var document = ReportSamples.Document();
            document.PrimaryTable = null;

            string text = Encoding.UTF8.GetString(Write(new CsvReportWriter().Write, document)).TrimStart('﻿');

            Assert.That(text, Is.EqualTo("Session ID\r\n"));
        }

        // ------------------------------------------------------------------ TXT

        [Test]
        public void Text_ContainsHeaderFieldsTableAndLog()
        {
            string text = Encoding.UTF8.GetString(Write(new TextReportWriter().Write, ReportSamples.Document()));

            StringAssert.Contains("Sample report", text);
            StringAssert.Contains("Status: Partial success", text);
            StringAssert.Contains("Times are UTC+00:00.", text);
            Assert.That(text, Does.Match(@"Server\s+SQLTEST01"));
            Assert.That(text, Does.Match(@"Duration\s+7\.5 s"));
            StringAssert.Contains("Script_2.sql", text);
            StringAssert.Contains("2026-03-14 09:30:01.000  ERROR      [#2] Msg 2601", text);
            StringAssert.Contains(new string(' ', 25) + "second line", text);
        }

        [Test]
        public void Text_LogOnlyLeavesOutFieldsAndTables()
        {
            string text = Encoding.UTF8.GetString(Write(new TextReportWriter(true).Write, ReportSamples.Document()));

            StringAssert.Contains("Sample report - log", text);
            StringAssert.Contains("Msg 2601", text);
            Assert.That(text, Does.Not.Contain("Script_2.sql"));
        }

        [Test]
        public void Text_LinesStayWithinThePageWidth()
        {
            var document = ReportSamples.Document();
            document.PrimaryTable.Rows.Add(new ReportRow(ReportTone.Neutral, 9L, new string('x', 300), null, null, "Passed", string.Join(" ", Enumerable.Repeat("word", 80))));

            string text = Encoding.UTF8.GetString(Write(new TextReportWriter().Write, document)).TrimStart('﻿');
            string tablePart = text.Substring(text.IndexOf("Scripts", StringComparison.Ordinal));
            tablePart = tablePart.Substring(0, tablePart.IndexOf("\r\nLog", StringComparison.Ordinal));

            Assert.That(tablePart.Split(new[] { "\r\n" }, StringSplitOptions.None).Max(l => l.Length), Is.LessThanOrEqualTo(TextReportWriter.TableWidth));
        }

        [Test]
        public void Text_WideTablesShrinkTheWidestColumnsAndKeepHeaderWords()
        {
            var table = new ReportTableSection();
            table.Column("#", ReportColumnKind.Number).Column("Rows affected", ReportColumnKind.Number).Column("Script").Column("Message", ReportColumnKind.Text, 3f);
            var cells = new[] { new[] { "1", "12", new string('s', 40), new string('m', 400) }, new[] { "2", "3", "short.sql", "x" } };

            int[] widths = TextReportWriter.ColumnWidths(table, cells);

            Assert.That(widths[0], Is.EqualTo(3));
            Assert.That(widths[1], Is.EqualTo(13), "fits: natural width");
            Assert.That(widths[2], Is.EqualTo(40));
            Assert.That(widths[3], Is.EqualTo(64), "capped (a SHA-256 fits)");

            table.Columns.Clear();
            foreach (int i in Enumerable.Range(0, 12))
            {
                table.Column("Rows affected " + i, ReportColumnKind.Text);
            }

            int[] many = TextReportWriter.ColumnWidths(table, new[] { Enumerable.Range(0, 12).Select(i => new string('v', 60)).ToArray() });
            Assert.That(many.Sum() + (2 * 11), Is.LessThanOrEqualTo(TextReportWriter.TableWidth));
            Assert.That(many.Min(), Is.GreaterThanOrEqualTo("affected".Length), "a header word is never split");
        }

        [Test]
        public void Text_WrapKeepsLineBreaksAndCutsLongWords()
        {
            Assert.That(TextReportWriter.Wrap("one two three", 7), Is.EqualTo(new[] { "one two", "three" }));
            Assert.That(TextReportWriter.Wrap("abcdefghij", 4), Is.EqualTo(new[] { "abcd", "efgh", "ij" }));
            Assert.That(TextReportWriter.Wrap("a\r\nb", 10), Is.EqualTo(new[] { "a", "b" }));
            Assert.That(TextReportWriter.Wrap("database/RecruitmentDB/02_SeedData.sql", 18), Is.EqualTo(new[] { "database/", "RecruitmentDB/", "02_SeedData.sql" }));
        }

        // ------------------------------------------------------------------ XLSX

        [Test]
        public void Xlsx_IsAZipWithWorkbookStylesAndOneSheetPerPart()
        {
            using (ZipArchive zip = OpenXlsx(ReportSamples.Document()))
            {
                string[] names = zip.Entries.Select(e => e.FullName).ToArray();
                Assert.That(names, Does.Contain("[Content_Types].xml"));
                Assert.That(names, Does.Contain("xl/workbook.xml"));
                Assert.That(names, Does.Contain("xl/styles.xml"));

                XDocument workbook = Xml(zip, "xl/workbook.xml");
                string[] sheets = workbook.Descendants(Main + "sheet").Select(s => (string)s.Attribute("name")).ToArray();
                Assert.That(sheets, Is.EqualTo(new[] { "Report", "Scripts", "Log" }));
                foreach (int i in Enumerable.Range(1, sheets.Length))
                {
                    Assert.That(names, Does.Contain("xl/worksheets/sheet" + i + ".xml"));
                }
            }
        }

        [Test]
        public void Xlsx_TableSheetHasFrozenHeaderFilterAndTypedCells()
        {
            using (ZipArchive zip = OpenXlsx(ReportSamples.Document()))
            {
                XDocument sheet = Xml(zip, "xl/worksheets/sheet2.xml");
                XElement pane = sheet.Descendants(Main + "pane").Single();
                Assert.That((string)pane.Attribute("state"), Is.EqualTo("frozen"));
                Assert.That((string)sheet.Descendants(Main + "autoFilter").Single().Attribute("ref"), Is.EqualTo("A1:F4"));

                XElement[] row2 = sheet.Descendants(Main + "row").Single(r => (string)r.Attribute("r") == "2").Elements(Main + "c").ToArray();
                Assert.That(row2[0].Element(Main + "v").Value, Is.EqualTo("1"), "numbers are numbers");
                Assert.That((string)row2[1].Attribute("t"), Is.EqualTo("inlineStr"));
                double serial = double.Parse(row2[2].Element(Main + "v").Value, System.Globalization.CultureInfo.InvariantCulture);
                Assert.That(DateTime.FromOADate(serial), Is.EqualTo(ReportSamples.Start.AddSeconds(1)).Within(TimeSpan.FromMilliseconds(5)), "dates are serials in the report's zone");
                Assert.That(row2[3].Element(Main + "v").Value, Is.EqualTo("0.25"), "durations are seconds");

                XDocument workbook = Xml(zip, "xl/workbook.xml");
                Assert.That(workbook.Descendants(Main + "definedName").Any(d => (string)d.Attribute("name") == "_xlnm._FilterDatabase"), Is.True);
            }
        }

        [Test]
        public void Xlsx_FormulaLikeTextStaysText()
        {
            using (ZipArchive zip = OpenXlsx(ReportSamples.Document()))
            {
                XDocument sheet = Xml(zip, "xl/worksheets/sheet2.xml");
                Assert.That(sheet.Descendants(Main + "f"), Is.Empty, "no formulas are ever written");
                Assert.That(sheet.Descendants(Main + "t").Any(t => t.Value.StartsWith("=HYPERLINK", StringComparison.Ordinal)), Is.True);
            }
        }

        [Test]
        public void Xlsx_RemovesCharactersInvalidInXml()
        {
            var document = ReportSamples.Document(1);
            document.PrimaryTable.Rows.Add(new ReportRow(ReportTone.Neutral, 2L, "bad\u0001\u0008name", null, null, "Passed", "x￿y"));

            using (ZipArchive zip = OpenXlsx(document))
            {
                XDocument sheet = Xml(zip, "xl/worksheets/sheet2.xml");
                Assert.That(sheet.Descendants(Main + "t").Any(t => t.Value == "badname"), Is.True);
            }
        }

        [TestCase(0, "A")]
        [TestCase(25, "Z")]
        [TestCase(26, "AA")]
        [TestCase(701, "ZZ")]
        [TestCase(702, "AAA")]
        public void Xlsx_ColumnName(int index, string expected)
        {
            Assert.That(XlsxReportWriter.ColumnName(index), Is.EqualTo(expected));
        }

        [TestCase("Scripts", "Scripts")]
        [TestCase("a/b\\c?d*e[f]g:h", "a_b_c_d_e_f_g_h")]
        [TestCase("'quoted'", "quoted")]
        [TestCase("", "Sheet")]
        [TestCase("A name that is much longer than thirty-one characters", "A name that is much longer than")]
        public void Xlsx_SheetName(string input, string expected)
        {
            Assert.That(XlsxReportWriter.SheetName(input), Is.EqualTo(expected));
        }

        // ------------------------------------------------------------------ PDF

        [Test]
        public void Pdf_HasValidStructureAndCrossReferenceOffsets()
        {
            byte[] bytes = Write(new PdfReportWriter().Write, ReportSamples.Document());
            string text = Encoding.GetEncoding(28591).GetString(bytes);

            Assert.That(text, Does.StartWith("%PDF-1."));
            Assert.That(text.TrimEnd(), Does.EndWith("%%EOF"));
            int startXref = int.Parse(Regex.Match(text, @"startxref\s+(\d+)").Groups[1].Value);
            Assert.That(text.Substring(startXref, 4), Is.EqualTo("xref"));

            // Every offset in the table points at "n 0 obj".
            MatchCollection entries = Regex.Matches(text.Substring(startXref), @"(\d{10}) 00000 n");
            Assert.That(entries.Count, Is.GreaterThanOrEqualTo(8));
            int number = 1;
            foreach (Match entry in entries)
            {
                int offset = int.Parse(entry.Groups[1].Value);
                Assert.That(text.Substring(offset), Does.StartWith(number + " 0 obj"), "object " + number);
                number++;
            }

            StringAssert.Contains("/Type /Catalog", text);
            StringAssert.Contains("/BaseFont /Helvetica", text);
            StringAssert.Contains("/FlateDecode", text);
        }

        [Test]
        public void Pdf_LongTablesFlowOntoMorePagesWithPageNumbers()
        {
            byte[] small = Write(new PdfReportWriter().Write, ReportSamples.Document(3));
            byte[] large = Write(new PdfReportWriter().Write, ReportSamples.Document(200));

            Assert.That(PageCount(small), Is.EqualTo(1));
            int pages = PageCount(large);
            Assert.That(pages, Is.GreaterThan(3));
            string content = AllContent(large);
            StringAssert.Contains("Page 1 of " + pages, content);
            StringAssert.Contains("Page " + pages + " of " + pages, content);
            StringAssert.Contains("Scripts \\(continued\\)", content);
        }

        [Test]
        public void Pdf_ContentShowsValuesAndEscapesParentheses()
        {
            var document = ReportSamples.Document(1);
            document.Title = "Report (draft) \\ test";

            string content = AllContent(Write(new PdfReportWriter().Write, document));

            StringAssert.Contains("Report \\(draft\\) \\\\ test", content);
            StringAssert.Contains("SQLTEST01", content);
            StringAssert.Contains("Script_1.sql", content);
        }

        [Test]
        public void Pdf_ZlibStreamsInflateBackToTheInput()
        {
            byte[] input = Encoding.ASCII.GetBytes(string.Concat(Enumerable.Repeat("BT /F1 9 Tf (hello) Tj ET\n", 50)));

            byte[] zlib = PdfReportWriter.Zlib(input);

            Assert.That(zlib[0], Is.EqualTo(0x78));
            Assert.That((zlib[0] * 256 + zlib[1]) % 31, Is.EqualTo(0), "zlib header check bits");
            Assert.That(Inflate(zlib), Is.EqualTo(input));
            uint adler = (uint)(zlib[zlib.Length - 4] << 24 | zlib[zlib.Length - 3] << 16 | zlib[zlib.Length - 2] << 8 | zlib[zlib.Length - 1]);
            Assert.That(adler, Is.EqualTo(Adler32(input)));
        }

        [Test]
        public void Pdf_WrapBreaksPathsAfterSeparatorsAndLimitsLines()
        {
            var lines = PdfReportWriter.Wrap("database/RecruitmentDB/03_StoredProcedures.sql", PdfFont.Regular, 7.5f, 90f, 10);

            Assert.That(lines.Count, Is.GreaterThan(1));
            Assert.That(string.Concat(lines), Is.EqualTo("database/RecruitmentDB/03_StoredProcedures.sql"));
            Assert.That(lines.All(l => PdfFontMetrics.Width(l, PdfFont.Regular, 7.5f) <= 90f + 0.01f), Is.True);

            var limited = PdfReportWriter.Wrap(string.Join(" ", Enumerable.Repeat("word", 200)), PdfFont.Regular, 8f, 60f, 3);
            Assert.That(limited.Count, Is.EqualTo(3));
            Assert.That(limited[2], Does.EndWith("\u2026"));
        }

        [Test]
        public void Pdf_TextOutsideWindows1252BecomesQuestionMarks()
        {
            byte[] encoded = PdfFontMetrics.Encode("a€b中\tc");

            Assert.That(encoded, Is.EqualTo(new byte[] { (byte)'a', 0x80, (byte)'b', (byte)'?', (byte)' ', (byte)'c' }));
        }

        // ------------------------------------------------------------------ formatting

        [Test]
        public void Formatting_SafeFileStemAndExtension()
        {
            Assert.That(ReportFormatting.SafeFileStem("Execution_Recruit DB:1/2"), Is.EqualTo("Execution_Recruit_DB_1_2"));
            Assert.That(ReportFormatting.SafeFileStem("..."), Is.EqualTo("Report"));
            Assert.That(ReportFormatting.SafeFileStem(new string('a', 200)).Length, Is.EqualTo(120));
            Assert.That(ReportFormatting.Extension(ReportFormat.Excel), Is.EqualTo(".xlsx"));
            Assert.That(ReportFormatting.Extension(ReportFormat.LogText), Is.EqualTo(".txt"));
        }

        [Test]
        public void Formatting_InvariantUsesTheZoneOffset()
        {
            TimeZoneInfo plusTwo = TimeZoneInfo.CreateCustomTimeZone("Test+2", TimeSpan.FromHours(2), "Test+2", "Test+2");

            Assert.That(ReportFormatting.Invariant(ReportSamples.Start, plusTwo), Is.EqualTo("2026-03-14T11:30:00.000+02:00"));
            Assert.That(ReportFormatting.Display(ReportSamples.Start, ReportColumnKind.DateTime, plusTwo), Is.EqualTo("2026-03-14 11:30:00"));
            Assert.That(ReportFormatting.ZoneLabel(plusTwo, ReportSamples.Start), Is.EqualTo("UTC+02:00"));
            Assert.That(ReportFormatting.Invariant(TimeSpan.FromMilliseconds(1500), plusTwo), Is.EqualTo("1.500"));
        }

        // ------------------------------------------------------------------ helpers

        private static byte[] Write(Action<ReportDocument, Stream> write, ReportDocument document)
        {
            using (var stream = new MemoryStream())
            {
                write(document, stream);
                return stream.ToArray();
            }
        }

        private static ZipArchive OpenXlsx(ReportDocument document)
        {
            return new ZipArchive(new MemoryStream(Write(new XlsxReportWriter().Write, document)), ZipArchiveMode.Read);
        }

        private static XDocument Xml(ZipArchive zip, string name)
        {
            using (Stream stream = zip.GetEntry(name).Open())
            {
                return XDocument.Load(stream);
            }
        }

        private static int PageCount(byte[] pdf)
        {
            return Regex.Matches(Encoding.GetEncoding(28591).GetString(pdf), @"/Type /Page\b").Count;
        }

        /// <summary>All page content streams, inflated.</summary>
        private static string AllContent(byte[] pdf)
        {
            string text = Encoding.GetEncoding(28591).GetString(pdf);
            var content = new StringBuilder();
            foreach (Match match in Regex.Matches(text, @"/Length (\d+)[^>]*>>\s*stream\r?\n"))
            {
                int length = int.Parse(match.Groups[1].Value);
                int start = match.Index + match.Length;
                byte[] data = new byte[length];
                Array.Copy(pdf, start, data, 0, length);
                content.Append(Encoding.GetEncoding(1252).GetString(Inflate(data)));
            }

            return content.ToString();
        }

        private static byte[] Inflate(byte[] zlib)
        {
            using (var input = new MemoryStream(zlib, 2, zlib.Length - 6))
            using (var deflate = new DeflateStream(input, CompressionMode.Decompress))
            using (var output = new MemoryStream())
            {
                deflate.CopyTo(output);
                return output.ToArray();
            }
        }

        private static uint Adler32(byte[] data)
        {
            uint a = 1, b = 0;
            foreach (byte value in data)
            {
                a = (a + value) % 65521;
                b = (b + a) % 65521;
            }

            return (b << 16) | a;
        }
    }
}
