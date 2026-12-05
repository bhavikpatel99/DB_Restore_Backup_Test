using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.Import;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Data
{
    [TestFixture]
    public class ImportReaderTests
    {
        private readonly ImportFileReaderFactory _factory = new ImportFileReaderFactory();
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "dbtool-import-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                Directory.Delete(_folder, true);
            }
            catch (IOException)
            {
            }
        }

        private string Write(string name, string content, Encoding encoding = null)
        {
            string path = Path.Combine(_folder, name);
            File.WriteAllText(path, content, encoding ?? new UTF8Encoding(false));
            return path;
        }

        private List<object[]> ReadAll(ImportFileOptions options, out IReadOnlyList<ImportSourceColumn> columns, List<string> problems = null, List<string> locations = null)
        {
            var rows = new List<object[]>();
            using (IImportRowReader reader = _factory.Open(options))
            {
                columns = reader.Columns;
                while (reader.Read())
                {
                    rows.Add(reader.Values);
                    problems?.Add(reader.Problem);
                    locations?.Add(reader.Location);
                }
            }

            return rows;
        }

        // ------------------------------------------------------------------ factory

        [TestCase("a.xlsx", ImportFileFormat.Excel)]
        [TestCase("a.XLS", ImportFileFormat.Excel)]
        [TestCase("a.csv", ImportFileFormat.Csv)]
        [TestCase("a.tsv", ImportFileFormat.Csv)]
        [TestCase("a.json", ImportFileFormat.Json)]
        [TestCase("a.xml", ImportFileFormat.Xml)]
        [TestCase("a.sql", ImportFileFormat.SqlInsert)]
        public void Formats_are_detected_by_extension(string name, ImportFileFormat expected)
        {
            Assert.That(_factory.DetectFormat(name), Is.EqualTo(expected));
        }

        [Test]
        public void Unknown_extensions_and_missing_files()
        {
            Assert.That(_factory.DetectFormat("a.docx"), Is.Null);
            Assert.Throws<ImportFileException>(() => _factory.Open(new ImportFileOptions { FilePath = Path.Combine(_folder, "missing.csv"), Format = ImportFileFormat.Csv }));
        }

        // ------------------------------------------------------------------ CSV

        [Test]
        public void Csv_with_quotes_line_breaks_and_doubled_quotes()
        {
            string path = Write("a.csv", "Id,Name,Note\r\n1,\"Smith, John\",\"line1\nline2\"\r\n2,\"say \"\"hi\"\"\",\r\n");
            IReadOnlyList<ImportSourceColumn> columns;
            var locations = new List<string>();
            List<object[]> rows = ReadAll(new ImportFileOptions { FilePath = path, Format = ImportFileFormat.Csv }, out columns, locations: locations);
            Assert.That(columns.Select(c => c.Name), Is.EqualTo(new[] { "Id", "Name", "Note" }));
            Assert.That(rows.Count, Is.EqualTo(2));
            Assert.That(rows[0], Is.EqualTo(new object[] { "1", "Smith, John", "line1\nline2" }));
            Assert.That(rows[1], Is.EqualTo(new object[] { "2", "say \"hi\"", "" }));
            Assert.That(locations, Is.EqualTo(new[] { "line 2", "line 4" }));
        }

        [TestCase(";")]
        [TestCase("\t")]
        [TestCase("|")]
        public void Csv_delimiter_is_detected(string delimiter)
        {
            string path = Write("a.csv", "A" + delimiter + "B" + delimiter + "C\n1" + delimiter + "2,5" + delimiter + "3\n");
            ImportFileInfo info = _factory.Inspect(new ImportFileOptions { FilePath = path, Format = ImportFileFormat.Csv }, 100, CancellationToken.None);
            Assert.That(info.EffectiveOptions.Delimiter, Is.EqualTo(delimiter[0]));
            Assert.That(info.Columns.Count, Is.EqualTo(3));
            Assert.That(info.PreviewRows[0][1], Is.EqualTo("2,5"));
        }

        [Test]
        public void Csv_encoding_is_detected()
        {
            string utf8 = Write("u.csv", "Name\nZoë\n");
            string latin = Path.Combine(_folder, "l.csv");
            File.WriteAllBytes(latin, Encoding.GetEncoding(1252).GetBytes("Name\nZoë\n"));
            string bom = Write("b.csv", "Name\nZoë\n", new UTF8Encoding(true));
            foreach (string path in new[] { utf8, latin, bom })
            {
                ImportFileInfo info = _factory.Inspect(new ImportFileOptions { FilePath = path, Format = ImportFileFormat.Csv }, 10, CancellationToken.None);
                Assert.That(info.PreviewRows[0][0], Is.EqualTo("Zoë"), path);
                Assert.That(info.Columns[0].Name, Is.EqualTo("Name"), path);
            }
        }

        [Test]
        public void Csv_rows_with_the_wrong_number_of_fields_are_reported()
        {
            string path = Write("a.csv", "A,B\n1\n1,2,3\n1,2,\n\n4,5\n");
            IReadOnlyList<ImportSourceColumn> columns;
            var problems = new List<string>();
            List<object[]> rows = ReadAll(new ImportFileOptions { FilePath = path, Format = ImportFileFormat.Csv }, out columns, problems);
            Assert.That(rows.Count, Is.EqualTo(4), "the empty line is skipped");
            Assert.That(problems[0], Does.Contain("1 value(s)"));
            Assert.That(problems[1], Does.Contain("3 values"));
            Assert.That(problems[2], Is.Null, "a trailing empty field is tolerated");
            Assert.That(problems[3], Is.Null);
        }

        [Test]
        public void Csv_without_header_and_with_duplicate_or_blank_names()
        {
            string path = Write("a.csv", "x,y\n");
            IReadOnlyList<ImportSourceColumn> columns;
            List<object[]> rows = ReadAll(new ImportFileOptions { FilePath = path, Format = ImportFileFormat.Csv, HasHeaderRow = false }, out columns);
            Assert.That(columns.Select(c => c.Name), Is.EqualTo(new[] { "Column1", "Column2" }));
            Assert.That(rows.Count, Is.EqualTo(1));

            string named = Write("b.csv", "A,,A\n1,2,3\n");
            ReadAll(new ImportFileOptions { FilePath = named, Format = ImportFileFormat.Csv }, out columns);
            Assert.That(columns.Select(c => c.Name), Is.EqualTo(new[] { "A", "Column2", "A_2" }));
        }

        [Test]
        public void Csv_unclosed_quote_is_an_error()
        {
            string path = Write("a.csv", "A\n\"open\n");
            IReadOnlyList<ImportSourceColumn> columns;
            Assert.Throws<ImportFileException>(() => ReadAll(new ImportFileOptions { FilePath = path, Format = ImportFileFormat.Csv }, out columns));
        }

        [Test]
        public void Preview_is_limited()
        {
            var text = new StringBuilder("N\n");
            for (int i = 0; i < 250; i++)
            {
                text.Append(i).Append('\n');
            }

            ImportFileInfo info = _factory.Inspect(new ImportFileOptions { FilePath = Write("a.csv", text.ToString()), Format = ImportFileFormat.Csv }, ImportFileOptions.DefaultPreviewRows, CancellationToken.None);
            Assert.That(info.PreviewRows.Count, Is.EqualTo(100));
            Assert.That(info.HasMoreRows, Is.True);
        }

        // ------------------------------------------------------------------ JSON

        [Test]
        public void Json_array_of_objects_with_nested_values()
        {
            string path = Write("a.json", "[{\"id\":1,\"name\":\"A\",\"price\":1.25,\"ok\":true,\"address\":{\"city\":\"Oslo\"},\"tags\":[1,2]},{\"id\":2,\"name\":null,\"extra\":\"x\"}]");
            IReadOnlyList<ImportSourceColumn> columns;
            List<object[]> rows = ReadAll(new ImportFileOptions { FilePath = path, Format = ImportFileFormat.Json }, out columns);
            string[] names = columns.Select(c => c.Name).ToArray();
            Assert.That(names, Is.SupersetOf(new[] { "id", "name", "price", "ok", "address.city", "tags", "extra" }));
            object[] first = rows[0];
            Assert.That(first[Array.IndexOf(names, "id")], Is.EqualTo(1L));
            Assert.That(first[Array.IndexOf(names, "price")], Is.EqualTo(1.25m));
            Assert.That(first[Array.IndexOf(names, "ok")], Is.EqualTo(true));
            Assert.That(first[Array.IndexOf(names, "address.city")], Is.EqualTo("Oslo"));
            Assert.That(first[Array.IndexOf(names, "tags")], Is.EqualTo("[1,2]"));
            Assert.That(rows[1][Array.IndexOf(names, "name")], Is.Null);
            Assert.That(rows[1][Array.IndexOf(names, "extra")], Is.EqualTo("x"));
        }

        [Test]
        public void Json_records_are_found_inside_a_wrapper_and_by_path()
        {
            string path = Write("a.json", "{\"meta\":{\"count\":2},\"data\":{\"items\":[{\"a\":1},{\"a\":2}]},\"other\":[{\"b\":1}]}");
            ImportFileInfo info = _factory.Inspect(new ImportFileOptions { FilePath = path, Format = ImportFileFormat.Json }, 100, CancellationToken.None);
            Assert.That(info.JsonArrayPaths, Is.EqualTo(new[] { "data.items", "other" }));
            Assert.That(info.EffectiveOptions.JsonArrayPath, Is.EqualTo("data.items"));
            Assert.That(info.PreviewRows.Count, Is.EqualTo(2));

            ImportFileInfo other = _factory.Inspect(new ImportFileOptions { FilePath = path, Format = ImportFileFormat.Json, JsonArrayPath = "other" }, 100, CancellationToken.None);
            Assert.That(other.Columns.Single().Name, Is.EqualTo("b"));
            Assert.Throws<ImportFileException>(() => _factory.Inspect(new ImportFileOptions { FilePath = path, Format = ImportFileFormat.Json, JsonArrayPath = "meta" }, 100, CancellationToken.None));
        }

        [Test]
        public void Invalid_json_is_reported()
        {
            Assert.Throws<ImportFileException>(() => _factory.Inspect(new ImportFileOptions { FilePath = Write("a.json", "[{\"a\":1,}"), Format = ImportFileFormat.Json }, 10, CancellationToken.None));
        }

        // ------------------------------------------------------------------ XML

        [Test]
        public void Xml_records_with_attributes_children_and_nil()
        {
            string path = Write("a.xml", "<?xml version=\"1.0\"?>\n<Customers xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\">\n"
                                         + "  <Customer id=\"1\"><Name>Ann</Name><Address><City>Oslo</City></Address></Customer>\n"
                                         + "  <Customer id=\"2\"><Name xsi:nil=\"true\"/></Customer>\n</Customers>");
            IReadOnlyList<ImportSourceColumn> columns;
            var locations = new List<string>();
            List<object[]> rows = ReadAll(new ImportFileOptions { FilePath = path, Format = ImportFileFormat.Xml }, out columns, locations: locations);
            string[] names = columns.Select(c => c.Name).ToArray();
            Assert.That(names, Is.SupersetOf(new[] { "id", "Name", "Address.City" }));
            Assert.That(rows.Count, Is.EqualTo(2));
            Assert.That(rows[0][Array.IndexOf(names, "Name")], Is.EqualTo("Ann"));
            Assert.That(rows[0][Array.IndexOf(names, "Address.City")], Is.EqualTo("Oslo"));
            Assert.That(rows[1][Array.IndexOf(names, "Name")], Is.Null);
            Assert.That(locations[0], Does.StartWith("record 1 (line 3"));
        }

        [Test]
        public void Xml_with_a_dtd_is_refused()
        {
            string path = Write("a.xml", "<?xml version=\"1.0\"?><!DOCTYPE r [<!ENTITY x SYSTEM \"file:///etc/passwd\">]><r><row><a>&x;</a></row></r>");
            Assert.Throws<ImportFileException>(() => _factory.Inspect(new ImportFileOptions { FilePath = path, Format = ImportFileFormat.Xml }, 10, CancellationToken.None));
        }

        // ------------------------------------------------------------------ SQL INSERT

        [Test]
        public void Sql_insert_values_are_parsed_never_executed()
        {
            string path = Write("a.sql", "SET NOCOUNT ON;\nDROP TABLE dbo.Customer;\n"
                                         + "INSERT INTO dbo.Customer (Id, Name, Balance, Created, Photo, Flag) VALUES (1, N'O''Brien', -12.50, '2024-01-02', 0x0A0B, DEFAULT), (2, NULL, CAST('3.5' AS decimal(5,1)), GETDATE(), NULL, 1);\n"
                                         + "INSERT INTO dbo.Other (X) VALUES (9);\n");
            ImportFileInfo info = _factory.Inspect(new ImportFileOptions { FilePath = path, Format = ImportFileFormat.SqlInsert }, 100, CancellationToken.None);
            Assert.That(info.SqlTables, Is.EqualTo(new[] { "dbo.Customer", "dbo.Other" }));
            Assert.That(info.Columns.Select(c => c.Name), Is.EqualTo(new[] { "Id", "Name", "Balance", "Created", "Photo", "Flag" }));
            Assert.That(info.Warnings.Any(w => w.Contains("never executed") && w.Contains("DROP TABLE")), Is.True, string.Join(" | ", info.Warnings));
            object[] first = info.PreviewRows[0];
            Assert.That(first[0], Is.EqualTo(1L));
            Assert.That(first[1], Is.EqualTo("O'Brien"));
            Assert.That(first[2], Is.EqualTo(-12.50m));
            Assert.That(first[3], Is.EqualTo("2024-01-02"));
            Assert.That(first[4], Is.EqualTo(new byte[] { 10, 11 }));
            Assert.That(((ImportSpecialValue)first[5]).IsDefault, Is.True);
            object[] second = info.PreviewRows[1];
            Assert.That(second[1], Is.Null);
            Assert.That(second[2], Is.EqualTo("3.5").Or.EqualTo(3.5m));
            Assert.That(second[3], Is.InstanceOf<ImportSpecialValue>());
            Assert.That(((ImportSpecialValue)second[3]).IsDefault, Is.False);

            ImportFileInfo other = _factory.Inspect(new ImportFileOptions { FilePath = path, Format = ImportFileFormat.SqlInsert, SqlSourceTable = "dbo.Other" }, 100, CancellationToken.None);
            Assert.That(other.PreviewRows.Single()[0], Is.EqualTo(9L));
        }

        [Test]
        public void Sql_script_without_inserts_or_with_syntax_errors()
        {
            Assert.Throws<ImportFileException>(() => _factory.Inspect(new ImportFileOptions { FilePath = Write("a.sql", "SELECT 1;"), Format = ImportFileFormat.SqlInsert }, 10, CancellationToken.None));
            Assert.Throws<ImportFileException>(() => _factory.Inspect(new ImportFileOptions { FilePath = Write("b.sql", "INSERT INTO t VALUES (1"), Format = ImportFileFormat.SqlInsert }, 10, CancellationToken.None));
        }

        // ------------------------------------------------------------------ Excel

        [Test]
        public void Excel_workbook_sheets_and_values()
        {
            string path = Path.Combine(_folder, "a.xlsx");
            WriteWorkbook(path, new[]
            {
                new[] { "<c r=\"A1\" t=\"inlineStr\"><is><t>Id</t></is></c><c r=\"B1\" t=\"inlineStr\"><is><t>Name</t></is></c><c r=\"C1\" t=\"inlineStr\"><is><t>Amount</t></is></c>",
                        "<c r=\"A2\"><v>1</v></c><c r=\"B2\" t=\"inlineStr\"><is><t>Ann</t></is></c><c r=\"C2\"><v>12.5</v></c>",
                        "",
                        "<c r=\"A4\"><v>2</v></c><c r=\"B4\" t=\"inlineStr\"><is><t>Bob</t></is></c>" },
                new[] { "<c r=\"A1\" t=\"inlineStr\"><is><t>Other</t></is></c>", "<c r=\"A2\" t=\"inlineStr\"><is><t>x</t></is></c>" }
            });

            ImportFileInfo info = _factory.Inspect(new ImportFileOptions { FilePath = path, Format = ImportFileFormat.Excel }, 100, CancellationToken.None);
            Assert.That(info.Sheets, Is.EqualTo(new[] { "Data", "Second" }));
            Assert.That(info.EffectiveOptions.SheetName, Is.EqualTo("Data"));
            Assert.That(info.Columns.Select(c => c.Name), Is.EqualTo(new[] { "Id", "Name", "Amount" }));
            Assert.That(info.PreviewRows.Count, Is.EqualTo(2), "the empty row is skipped");
            Assert.That(info.PreviewRows[0][0], Is.EqualTo(1d));
            Assert.That(info.PreviewRows[0][1], Is.EqualTo("Ann"));
            Assert.That(info.PreviewRows[0][2], Is.EqualTo(12.5d));
            Assert.That(info.PreviewRows[1][2], Is.Null);

            var locations = new List<string>();
            IReadOnlyList<ImportSourceColumn> columns;
            ReadAll(new ImportFileOptions { FilePath = path, Format = ImportFileFormat.Excel }, out columns, locations: locations);
            Assert.That(locations, Is.EqualTo(new[] { "row 2", "row 4" }));

            ImportFileInfo second = _factory.Inspect(new ImportFileOptions { FilePath = path, Format = ImportFileFormat.Excel, SheetName = "Second" }, 100, CancellationToken.None);
            Assert.That(second.Columns.Single().Name, Is.EqualTo("Other"));
            Assert.Throws<ImportFileException>(() => _factory.Inspect(new ImportFileOptions { FilePath = path, Format = ImportFileFormat.Excel, SheetName = "Nope" }, 100, CancellationToken.None));
        }

        [Test]
        public void Not_a_workbook_is_reported()
        {
            Assert.Throws<ImportFileException>(() => _factory.Inspect(new ImportFileOptions { FilePath = Write("a.xlsx", "not a zip"), Format = ImportFileFormat.Excel }, 10, CancellationToken.None));
        }

        /// <summary>A minimal .xlsx: one worksheet per entry ("Data", "Second"), rows of inline-string or number cells.</summary>
        private static void WriteWorkbook(string path, IList<string[]> sheets)
        {
            string[] names = { "Data", "Second" };
            using (var stream = File.Create(path))
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                Add(zip, "[Content_Types].xml", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">"
                    + "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/>"
                    + "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>"
                    + string.Concat(sheets.Select((s, i) => "<Override PartName=\"/xl/worksheets/sheet" + (i + 1) + ".xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>"))
                    + "</Types>");
                Add(zip, "_rels/.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
                    + "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
                Add(zip, "xl/workbook.xml", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" "
                    + "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets>"
                    + string.Concat(sheets.Select((s, i) => "<sheet name=\"" + names[i] + "\" sheetId=\"" + (i + 1) + "\" r:id=\"rId" + (i + 1) + "\"/>"))
                    + "</sheets></workbook>");
                Add(zip, "xl/_rels/workbook.xml.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
                    + string.Concat(sheets.Select((s, i) => "<Relationship Id=\"rId" + (i + 1) + "\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet" + (i + 1) + ".xml\"/>"))
                    + "</Relationships>");
                for (int i = 0; i < sheets.Count; i++)
                {
                    var data = new StringBuilder();
                    for (int r = 0; r < sheets[i].Length; r++)
                    {
                        if (sheets[i][r].Length > 0)
                        {
                            data.Append("<row r=\"").Append(r + 1).Append("\">").Append(sheets[i][r]).Append("</row>");
                        }
                    }

                    Add(zip, "xl/worksheets/sheet" + (i + 1) + ".xml", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>"
                        + data + "</sheetData></worksheet>");
                }
            }
        }

        private static void Add(ZipArchive zip, string name, string content)
        {
            using (var writer = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false)))
            {
                writer.Write(content);
            }
        }
    }
}
