using System;
using System.Collections.Generic;
using System.Data.SqlTypes;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Xml.Linq;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.Export;
using DatabaseBackupRestoreTool.Data.Import;
using DatabaseBackupRestoreTool.Data.Schema;
using Microsoft.Data.SqlClient;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Data
{
    [TestFixture]
    public class ExportWriterTests
    {
        private static ExportColumn Col(string name, string type, int scale = 0, bool identity = false, bool canInsert = true)
        {
            return new ExportColumn { Name = name, TypeName = type, DisplayType = type, Scale = scale, IsIdentity = identity, CanInsert = canInsert };
        }

        private static ExportTableContext Table(params ExportColumn[] columns)
        {
            return new ExportTableContext
            {
                ServerName = "SQL01",
                DatabaseName = "Sales",
                Schema = "dbo",
                Name = "Customer",
                Columns = columns,
                ExportedUtc = new DateTime(2026, 12, 6, 10, 0, 0, DateTimeKind.Utc)
            };
        }

        /// <summary>Writes the rows with a fresh writer and returns the bytes and the writer's warnings.</summary>
        private static byte[] Write(ExportFileFormat format, ExportFileOptions options, ExportTableContext table, out IReadOnlyList<string> warnings, params object[][] rows)
        {
            var stream = new KeepOpenStream();
            using (IExportWriter writer = new ExportWriterFactory().Create(format, stream, options, "Tool 1.0"))
            {
                writer.BeginTable(table);
                foreach (object[] row in rows)
                {
                    writer.WriteRow(row);
                }

                writer.EndTable(rows.Length);
                writer.Complete();
                warnings = writer.Warnings;
            }

            return stream.ToArray();
        }

        private static string WriteText(ExportFileFormat format, ExportFileOptions options, ExportTableContext table, params object[][] rows)
        {
            IReadOnlyList<string> warnings;
            byte[] bytes = Write(format, options, table, out warnings, rows);
            return new UTF8Encoding(false).GetString(bytes).TrimStart('﻿');
        }

        // ------------------------------------------------------------------ SQL literals

        [Test]
        public void Text_literals_are_unicode_with_quotes_doubled()
        {
            bool safe;
            Assert.That(SqlLiteralFormatter.Format("O'Neil; DROP TABLE x;--", Col("Name", "nvarchar"), out safe), Is.EqualTo("N'O''Neil; DROP TABLE x;--'"));
            Assert.That(safe, Is.True);
            Assert.That(SqlLiteralFormatter.Format(string.Empty, Col("Name", "nvarchar"), out safe), Is.EqualTo("N''"));
            Assert.That(SqlLiteralFormatter.Format(DBNull.Value, Col("Name", "nvarchar"), out safe), Is.EqualTo("NULL"));
            Assert.That(SqlLiteralFormatter.Format(null, Col("Name", "nvarchar"), out safe), Is.EqualTo("NULL"));
        }

        [Test]
        public void A_value_with_a_GO_line_is_written_so_it_cannot_split_the_script()
        {
            bool safe;
            string literal = SqlLiteralFormatter.Format("first\r\nGO\r\nlast", Col("Note", "nvarchar"), out safe);
            Assert.That(safe, Is.False);
            Assert.That(literal, Is.EqualTo("N'first' + NCHAR(13) + NCHAR(10) + N'GO' + NCHAR(13) + NCHAR(10) + N'last'"));
            Assert.That(SqlLiteralFormatter.ContainsSeparatorLine(literal), Is.False);
            Assert.That(SqlLiteralFormatter.ContainsSeparatorLine("a\n  go 5"), Is.True);
            Assert.That(SqlLiteralFormatter.ContainsSeparatorLine("a\ngoal"), Is.False);
            Assert.That(SqlLiteralFormatter.ContainsSeparatorLine("GO"), Is.False, "Only a line break starts a separator line inside a value.");

            string longText = new string('x', 5000) + "\nGO";
            Assert.That(SqlLiteralFormatter.Format(longText, Col("Note", "nvarchar"), out safe), Does.StartWith("CAST(N'' AS nvarchar(max)) + "));
        }

        [Test]
        public void Numbers_dates_and_binary_are_culture_independent()
        {
            CultureInfo previous = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
            try
            {
                bool safe;
                Assert.That(SqlLiteralFormatter.Format(1234.50m, Col("Amount", "decimal", 2), out safe), Is.EqualTo("1234.50"));
                Assert.That(SqlLiteralFormatter.Format(SqlDecimal.Parse("12345678901234567890123456789.123456789"), Col("Big", "decimal", 9), out safe),
                    Is.EqualTo("12345678901234567890123456789.123456789"));
                Assert.That(SqlLiteralFormatter.Format(1.5d, Col("Ratio", "float"), out safe), Is.EqualTo("1.5E0"));
                Assert.That(SqlLiteralFormatter.Format(1e-300d, Col("Ratio", "float"), out safe), Is.EqualTo("1E-300"));
                Assert.That(SqlLiteralFormatter.Format(true, Col("Active", "bit"), out safe), Is.EqualTo("1"));
                Assert.That(SqlLiteralFormatter.Format(42L, Col("Id", "bigint"), out safe), Is.EqualTo("42"));
                Assert.That(SqlLiteralFormatter.Format(new byte[] { 0x0A, 0xFF }, Col("Data", "varbinary"), out safe), Is.EqualTo("0x0AFF"));
                Assert.That(SqlLiteralFormatter.Format(new DateTime(2024, 1, 2), Col("Day", "date"), out safe), Is.EqualTo("'2024-01-02'"));
                Assert.That(SqlLiteralFormatter.Format(new DateTime(2024, 1, 2, 3, 4, 5, 120), Col("At", "datetime"), out safe), Does.StartWith("'2024-01-02T03:04:05.12"));
                Guid id = Guid.NewGuid();
                Assert.That(SqlLiteralFormatter.Format(id, Col("Key", "uniqueidentifier"), out safe), Is.EqualTo("'" + id.ToString("D") + "'"));
                Assert.That(SqlLiteralFormatter.Format(true, Col("Any", "sql_variant"), out safe), Is.EqualTo("CAST(1 AS bit)"));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        // ------------------------------------------------------------------ CSV

        [Test]
        public void Csv_quotes_fields_that_need_it_and_tells_null_from_empty_text()
        {
            var options = new ExportFileOptions { Format = ExportFileFormat.Csv };
            ExportTableContext table = Table(Col("Id", "int"), Col("Name", "nvarchar"), Col("Note", "nvarchar"), Col("Amount", "decimal", 2));
            IReadOnlyList<string> warnings;
            byte[] bytes = Write(ExportFileFormat.Csv, options, table, out warnings,
                new object[] { 1, "Smith, Ann", "say \"hi\"", 10.50m },
                new object[] { 2, string.Empty, DBNull.Value, DBNull.Value },
                new object[] { 3, "two\r\nlines", "x", -1m });

            Assert.That(bytes.Take(3), Is.EqualTo(new byte[] { 0xEF, 0xBB, 0xBF }), "UTF-8 with BOM by default (Excel reads it as UTF-8).");
            string text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
            Assert.That(text, Is.EqualTo("Id,Name,Note,Amount\r\n1,\"Smith, Ann\",\"say \"\"hi\"\"\",10.50\r\n2,\"\",,\r\n3,\"two\r\nlines\",x,-1\r\n"));
            Assert.That(warnings, Is.Empty);
        }

        [Test]
        public void Csv_honours_delimiter_headers_null_text_and_encoding()
        {
            var options = new ExportFileOptions { Format = ExportFileFormat.Csv, Delimiter = ';', IncludeHeaders = false, NullText = "NULL", EncodingName = "utf-8-nobom" };
            string text = WriteText(ExportFileFormat.Csv, options, Table(Col("A", "int"), Col("B", "nvarchar")), new object[] { 1, DBNull.Value }, new object[] { 2, "x;y" });
            Assert.That(text, Is.EqualTo("1;NULL\r\n2;\"x;y\"\r\n"));
        }

        [Test]
        public void Csv_formula_protection_prefixes_an_apostrophe_and_warns()
        {
            var options = new ExportFileOptions { Format = ExportFileFormat.Csv, ProtectFormulas = true, EncodingName = "utf-8-nobom" };
            IReadOnlyList<string> warnings;
            byte[] bytes = Write(ExportFileFormat.Csv, options, Table(Col("Name", "nvarchar"), Col("Amount", "int")), out warnings,
                new object[] { "=1+1", -5 }, new object[] { "@SUM(A1)", 5 }, new object[] { "plain", 0 });
            Assert.That(Encoding.UTF8.GetString(bytes), Is.EqualTo("Name,Amount\r\n'=1+1,-5\r\n'@SUM(A1),5\r\nplain,0\r\n"), "Numbers are never prefixed.");
            Assert.That(warnings.Single(), Does.StartWith("2 text value(s)"));
        }

        [Test]
        public void Csv_in_windows_1252_counts_characters_that_cannot_be_written()
        {
            var options = new ExportFileOptions { Format = ExportFileFormat.Csv, EncodingName = "windows-1252" };
            IReadOnlyList<string> warnings;
            Write(ExportFileFormat.Csv, options, Table(Col("Name", "nvarchar")), out warnings, new object[] { "Zoë" }, new object[] { "陈伟" });
            Assert.That(warnings.Single(), Does.StartWith("2 character(s)"));
        }

        [Test]
        public void Csv_written_by_the_export_reads_back_with_the_import_reader()
        {
            string path = Path.Combine(Path.GetTempPath(), "dbtool-roundtrip-" + Guid.NewGuid().ToString("N") + ".csv");
            try
            {
                ExportTableContext table = Table(Col("Id", "int"), Col("Name", "nvarchar"), Col("Day", "date"), Col("Active", "bit"), Col("Data", "varbinary"));
                using (var stream = new FileStream(path, FileMode.Create))
                using (IExportWriter writer = new ExportWriterFactory().Create(ExportFileFormat.Csv, stream, new ExportFileOptions(), "Tool"))
                {
                    writer.BeginTable(table);
                    writer.WriteRow(new object[] { 1, "Ann \"A\", Smith\r\nline 2", new DateTime(2024, 12, 31), true, new byte[] { 1, 2 } });
                    writer.WriteRow(new object[] { 2, DBNull.Value, DBNull.Value, false, DBNull.Value });
                    writer.EndTable(2);
                    writer.Complete();
                }

                ImportFileInfo info = new ImportFileReaderFactory().Inspect(new ImportFileOptions { FilePath = path, Format = ImportFileFormat.Csv }, 10, CancellationToken.None);
                Assert.That(info.Columns.Select(c => c.Name), Is.EqualTo(new[] { "Id", "Name", "Day", "Active", "Data" }));
                Assert.That(info.PreviewRows.Count, Is.EqualTo(2));
                Assert.That(info.PreviewRows[0][1], Is.EqualTo("Ann \"A\", Smith\r\nline 2"));
                Assert.That(info.PreviewRows[0][2], Is.EqualTo("2024-12-31"));
                Assert.That(info.PreviewRows[0][3], Is.EqualTo("true"));
                Assert.That(info.PreviewRows[0][4], Is.EqualTo("0x0102"));
            }
            finally
            {
                File.Delete(path);
            }
        }

        /// <summary>Writes one table to a temporary file and reads it back with the import reader (preview rows).</summary>
        private static ImportFileInfo ReadBack(ExportFileFormat format, ImportFileFormat importFormat, ExportTableContext table, out IReadOnlyList<string> warnings, params object[][] rows)
        {
            string path = Path.Combine(Path.GetTempPath(), "dbtool-roundtrip-" + Guid.NewGuid().ToString("N") + ExportFileOptions.ExtensionOf(format));
            try
            {
                File.WriteAllBytes(path, Write(format, new ExportFileOptions { Format = format }, table, out warnings, rows));
                return new ImportFileReaderFactory().Inspect(new ImportFileOptions { FilePath = path, Format = importFormat, TrimValues = false, EmptyTextIsNull = false }, 10, CancellationToken.None);
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Test]
        public void Line_breaks_survive_xml_and_excel_round_trips()
        {
            ExportTableContext table = Table(Col("Id", "int"), Col("Note", "nvarchar"));
            IReadOnlyList<string> warnings;
            foreach (ExportFileFormat format in new[] { ExportFileFormat.Xml, ExportFileFormat.Excel, ExportFileFormat.Json })
            {
                var importFormat = (ImportFileFormat)Enum.Parse(typeof(ImportFileFormat), format.ToString());
                ImportFileInfo info = ReadBack(format, importFormat, table, out warnings, new object[] { 1, "line1\r\nline2\rthree\nfour" }, new object[] { 2, "" });
                Assert.That(info.PreviewRows[0][1], Is.EqualTo("line1\r\nline2\rthree\nfour"), format.ToString());
                if (format == ExportFileFormat.Excel)
                {
                    Assert.That(info.PreviewRows[1][1], Is.Null, "Excel does not tell an empty text cell from a blank one (documented)");
                }
                else
                {
                    Assert.That(info.PreviewRows[1][1], Is.EqualTo(string.Empty), format + ": an empty string stays empty");
                }
            }

            Assert.That(XlsxExportWriter.CellText("a\r\nb"), Is.EqualTo("a_x000D_\nb"));
        }

        [Test]
        public void Excel_keeps_sub_millisecond_times_exact_as_text()
        {
            ExportTableContext table = Table(Col("Id", "int"), Col("At", "datetime2", 7));
            IReadOnlyList<string> warnings;
            ImportFileInfo info = ReadBack(ExportFileFormat.Excel, ImportFileFormat.Excel, table, out warnings,
                new object[] { 1, new DateTime(2024, 1, 2, 10, 11, 12).AddTicks(3456789) }, new object[] { 2, new DateTime(2024, 1, 2, 10, 11, 12, 345) });
            Assert.That(info.PreviewRows[0][1], Is.EqualTo("2024-01-02 10:11:12.3456789"));
            Assert.That(info.PreviewRows[1][1], Is.InstanceOf<DateTime>().And.EqualTo(new DateTime(2024, 1, 2, 10, 11, 12, 345)), "millisecond values stay date cells");
            Assert.That(warnings.Single(), Does.StartWith("1 date/time value(s) have more precision than Excel keeps"));
        }

        [Test]
        public void Json_floats_with_exponents_are_read_back_exactly()
        {
            ExportTableContext table = Table(Col("Id", "int"), Col("Rate", "float"), Col("Amount", "decimal", 4));
            IReadOnlyList<string> warnings;
            ImportFileInfo info = ReadBack(ExportFileFormat.Json, ImportFileFormat.Json, table, out warnings,
                new object[] { 1, -2.5E-300, 12345678901234.5678m }, new object[] { 2, 1.7976931348623157E+308, 0.0000m }, new object[] { 3, 0.1, -0.0001m });
            Assert.That(info.PreviewRows.Select(r => r[1]), Is.EqualTo(new object[] { -2.5E-300, 1.7976931348623157E+308, 0.1m }));
            Assert.That(info.PreviewRows.Select(r => r[2]), Is.EqualTo(new object[] { 12345678901234.5678m, 0.0000m, -0.0001m }), "decimals keep their exact value");
        }

        // ------------------------------------------------------------------ JSON and XML

        [Test]
        public void Json_keeps_numbers_exact_and_null_as_null()
        {
            ExportTableContext table = Table(Col("Id", "bigint"), Col("Name", "nvarchar"), Col("Amount", "decimal", 2), Col("Big", "decimal", 9), Col("Ratio", "float"),
                Col("Active", "bit"), Col("Day", "date"));
            string json = WriteText(ExportFileFormat.Json, new ExportFileOptions { Indented = false }, table,
                new object[] { 9007199254740993L, "陈伟 \"q\"", 10.50m, SqlDecimal.Parse("12345678901234567890123456789.123456789"), 0.1d, true, new DateTime(2024, 1, 2) },
                new object[] { 2L, DBNull.Value, DBNull.Value, DBNull.Value, DBNull.Value, false, DBNull.Value });

            Assert.That(json, Does.StartWith("[{\"Id\":9007199254740993,\"Name\":\"陈伟 \\\"q\\\"\",\"Amount\":10.50,\"Big\":12345678901234567890123456789.123456789,\"Ratio\":0.1,\"Active\":true,\"Day\":\"2024-01-02\"}"));
            using (JsonDocument document = JsonDocument.Parse(json))
            {
                Assert.That(document.RootElement.GetArrayLength(), Is.EqualTo(2));
                Assert.That(document.RootElement[1].GetProperty("Name").ValueKind, Is.EqualTo(JsonValueKind.Null));
            }
        }

        [Test]
        public void Xml_encodes_names_marks_null_and_protects_invalid_characters()
        {
            ExportTableContext table = Table(Col("Order Date", "date"), Col("Note", "nvarchar"), Col("1st", "int"));
            IReadOnlyList<string> warnings;
            byte[] bytes = Write(ExportFileFormat.Xml, new ExportFileOptions(), table, out warnings,
                new object[] { new DateTime(2024, 5, 6), "a < b & c", 1 },
                new object[] { DBNull.Value, "bell\u0007", DBNull.Value });

            XDocument document;
            using (var stream = new MemoryStream(bytes))
            {
                document = XDocument.Load(stream);
            }

            XNamespace xsi = XmlExportWriter.XsiNamespace;
            XElement[] rows = document.Root.Elements("Row").ToArray();
            Assert.That(document.Root.Attribute("name").Value, Is.EqualTo("Customer"));
            Assert.That(rows[0].Element("Order_x0020_Date").Value, Is.EqualTo("2024-05-06"));
            Assert.That(rows[0].Element("Note").Value, Is.EqualTo("a < b & c"));
            Assert.That(rows[0].Element("_x0031_st").Value, Is.EqualTo("1"));
            Assert.That(rows[1].Element("Order_x0020_Date").Attribute(xsi + "nil").Value, Is.EqualTo("true"));
            Assert.That(rows[1].Element("Note").Attribute("encoding").Value, Is.EqualTo("base64"));
            Assert.That(Encoding.UTF8.GetString(Convert.FromBase64String(rows[1].Element("Note").Value)), Is.EqualTo("bell\u0007"));
            Assert.That(warnings.Single(), Does.Contain("base64"));
        }

        // ------------------------------------------------------------------ Excel

        [Test]
        public void Excel_workbook_has_a_sheet_per_table_and_keeps_long_numbers_as_text()
        {
            var stream = new KeepOpenStream();
            using (IExportWriter writer = new ExportWriterFactory().Create(ExportFileFormat.Excel, stream, new ExportFileOptions { Format = ExportFileFormat.Excel }, "Tool"))
            {
                ExportTableContext first = Table(Col("Id", "bigint"), Col("Name", "nvarchar"), Col("Day", "date"));
                writer.BeginTable(first);
                writer.WriteRow(new object[] { 1234567890123456789L, "Ann & <Bob>", new DateTime(2024, 1, 2) });
                writer.WriteRow(new object[] { 5L, DBNull.Value, DBNull.Value });
                writer.EndTable(2);
                ExportTableContext second = Table(Col("Code", "nvarchar"));
                second.Name = "Order:Lines";
                writer.BeginTable(second);
                writer.WriteRow(new object[] { "x" });
                writer.EndTable(1);
                writer.Complete();
            }

            using (var archive = new ZipArchive(new MemoryStream(stream.ToArray()), ZipArchiveMode.Read))
            {
                string workbook = Read(archive, "xl/workbook.xml");
                Assert.That(workbook, Does.Contain("name=\"Customer\""));
                Assert.That(workbook, Does.Contain("name=\"Order_Lines\""));
                string sheet = Read(archive, "xl/worksheets/sheet1.xml");
                Assert.That(sheet, Does.Contain("1234567890123456789"));
                Assert.That(sheet, Does.Contain("Ann &amp; &lt;Bob&gt;"));
                Assert.That(sheet, Does.Contain("<pane"), "The header row is frozen.");
                Assert.That(Read(archive, "[Content_Types].xml"), Does.Contain("sheet2.xml"));
            }

            Assert.That(XlsxExportWriter.SignificantDigits("1234567890123456789"), Is.EqualTo(19));
            Assert.That(XlsxExportWriter.SignificantDigits("-0.000123"), Is.EqualTo(3));
            Assert.That(XlsxExportWriter.ColumnName(0), Is.EqualTo("A"));
            Assert.That(XlsxExportWriter.ColumnName(25), Is.EqualTo("Z"));
            Assert.That(XlsxExportWriter.ColumnName(26), Is.EqualTo("AA"));
            Assert.That(XlsxExportWriter.ColumnName(16383), Is.EqualTo("XFD"));
            Assert.That(XlsxExportWriter.SheetName("'a/b'"), Is.EqualTo("a_b"));
            Assert.That(XlsxExportWriter.SheetName(new string('x', 40)).Length, Is.EqualTo(31));
            Assert.That(XlsxExportWriter.CellText("bell\u0007"), Is.EqualTo("bell_x0007_"));
            Assert.That(XlsxExportWriter.CellText("_x0041_"), Is.EqualTo("_x005F_x0041_"));
        }

        private static string Read(ZipArchive archive, string name)
        {
            ZipArchiveEntry entry = archive.GetEntry(name);
            Assert.That(entry, Is.Not.Null, name);
            using (var reader = new StreamReader(entry.Open()))
            {
                return reader.ReadToEnd();
            }
        }

        // ------------------------------------------------------------------ SQL INSERT script

        [Test]
        public void Sql_script_inserts_rows_in_batches_with_identity_insert()
        {
            var options = new ExportFileOptions { Format = ExportFileFormat.SqlInsert, RowsPerInsert = 2, StatementsPerBatch = 1 };
            ExportTableContext table = Table(Col("Id", "int", identity: true), Col("Name", "nvarchar"), Col("Total", "decimal", 2, canInsert: false));
            string script = WriteText(ExportFileFormat.SqlInsert, options, table,
                new object[] { 1, "Ann", 1m }, new object[] { 2, "O'Neil", 2m }, new object[] { 3, DBNull.Value, 3m });

            Assert.That(script, Does.Not.Match(@"(?m)^\s*USE\s"), "The script never switches databases.");
            Assert.That(script, Does.Contain("QUOTED_IDENTIFIER ON;\r\nSET NUMERIC_ROUNDABORT OFF;\r\nGO"), "Session options do not depend on the client (sqlcmd defaults to QUOTED_IDENTIFIER OFF).");
            Assert.That(script, Does.Contain("SET IDENTITY_INSERT [dbo].[Customer] ON;"));
            Assert.That(script, Does.Contain("INSERT INTO [dbo].[Customer] ([Id], [Name]) VALUES\r\n    (1, N'Ann'),\r\n    (2, N'O''Neil');\r\nGO"));
            Assert.That(script, Does.Contain("    (3, NULL);"));
            Assert.That(script, Does.Not.Contain("[Total]"), "Computed columns are left out of INSERT statements.");
            Assert.That(script.IndexOf("SET IDENTITY_INSERT [dbo].[Customer] OFF;", StringComparison.Ordinal),
                Is.GreaterThan(script.IndexOf("(3, NULL)", StringComparison.Ordinal)));
            Assert.That(script.TrimEnd(), Does.EndWith("-- End of script."));
        }

        [Test]
        public void Sql_script_without_identity_values_leaves_the_identity_column_out()
        {
            var options = new ExportFileOptions { Format = ExportFileFormat.SqlInsert, KeepIdentityValues = false };
            string script = WriteText(ExportFileFormat.SqlInsert, options, Table(Col("Id", "int", identity: true), Col("Name", "nvarchar")), new object[] { 7, "Ann" });
            Assert.That(script, Does.Not.Contain("IDENTITY_INSERT"));
            Assert.That(script, Does.Contain("INSERT INTO [dbo].[Customer] ([Name]) VALUES\r\n    (N'Ann');"));
        }

        [Test]
        public void Sql_script_comments_cannot_be_broken_by_names_with_line_breaks()
        {
            ExportTableContext table = Table(Col("Id", "int"));
            table.FilterDescription = "Id equal to (value)\r\nGO\r\nDROP TABLE x";
            string script = WriteText(ExportFileFormat.SqlInsert, new ExportFileOptions(), table, new object[] { 1 });
            Assert.That(SqlLiteralFormatter.ContainsSeparatorLine(script.Replace("\r\nGO\r\n", "\r\n")), Is.False, script);
            Assert.That(script, Does.Not.Contain("\nDROP TABLE x"));
        }

        // ------------------------------------------------------------------ query builder

        [Test]
        public void Structure_scripts_write_the_collation_of_every_character_column()
        {
            var definition = new TableDefinition
            {
                DatabaseName = "Sales",
                Schema = "dbo",
                Name = "Note",
                DatabaseCollation = "Cyrillic_General_CI_AS",
                Columns =
                {
                    new TableDefinitionColumn { Ordinal = 1, Name = "Text", TypeName = "varchar", MaxLength = 50, IsNullable = true, CollationName = "Cyrillic_General_CI_AS" },
                    new TableDefinitionColumn { Ordinal = 2, Name = "Bad", TypeName = "varchar", MaxLength = 5, IsNullable = true, CollationName = "x]; DROP TABLE y" }
                }
            };

            string script = string.Join("\r\nGO\r\n", TableScriptGenerator.ScriptTable(definition));
            Assert.That(script, Does.Contain("[Text] varchar(50) COLLATE Cyrillic_General_CI_AS NULL"), "also the database default: the target may have another code page");
            Assert.That(script, Does.Contain("[Bad] varchar(5) NULL"), "a collation name that is not a plain identifier is never written");
        }

        private static TableSchemaInfo OrderTable()
        {
            return new TableSchemaInfo
            {
                DatabaseName = "Sales",
                Schema = "sales]x",
                Name = "Order",
                Columns = new[]
                {
                    new TableColumnInfo { Ordinal = 1, Name = "Id", TypeName = "int" },
                    new TableColumnInfo { Ordinal = 2, Name = "Na]me", TypeName = "nvarchar", MaxLength = 50 },
                    new TableColumnInfo { Ordinal = 3, Name = "Amount", TypeName = "decimal", Precision = 10, Scale = 2 },
                    new TableColumnInfo { Ordinal = 4, Name = "Shape", TypeName = "geometry" }
                }
            };
        }

        [Test]
        public void Query_quotes_names_and_sends_every_value_as_a_typed_parameter()
        {
            TableSchemaInfo table = OrderTable();
            var query = new ExportQuery
            {
                Table = table,
                Columns = table.Columns.ToList(),
                Conditions = new List<ExportCondition>
                {
                    new ExportCondition { Column = table.Columns[1], Operator = ExportFilterOperator.Contains, Value = "50%_x'; DROP" },
                    new ExportCondition { Column = table.Columns[2], Operator = ExportFilterOperator.Between, Value = 1.5m, Value2 = 9.75m },
                    new ExportCondition { Column = table.Columns[0], Operator = ExportFilterOperator.IsNotNull }
                },
                MatchAll = false,
                Order = new List<ExportOrder> { new ExportOrder { Column = table.Columns[2], Descending = true } }
            };
            var parameters = new List<SqlParameter>();
            string sql = ExportQueryBuilder.Build(query, 100, parameters);

            Assert.That(sql, Does.StartWith("SELECT TOP (100) [Id], [Na]]me], [Amount], CONVERT(nvarchar(max), [Shape].ToString()) AS [Shape] FROM [sales]]x].[Order] WHERE "));
            Assert.That(sql, Does.Contain(" OR "));
            Assert.That(sql, Does.Contain("ESCAPE N'\\'"));
            Assert.That(sql, Does.EndWith(" ORDER BY [Amount] DESC;"));
            Assert.That(sql, Does.Not.Contain("DROP"), "Values are never part of the statement text.");
            Assert.That(parameters.Select(p => p.ParameterName), Is.EqualTo(new[] { "@p0", "@p1", "@p2" }));
            Assert.That(parameters[0].Value, Is.EqualTo("%" + ExportQueryBuilder.EscapeLike("50%_x'; DROP") + "%"));
            Assert.That(parameters[1].Value, Is.EqualTo(1.5m));
            Assert.That(parameters[1].SqlDbType, Is.EqualTo(System.Data.SqlDbType.Decimal));

            query.ClrTypesAsBinary = true;
            Assert.That(ExportQueryBuilder.Build(query, null, new List<SqlParameter>()), Does.Contain("CONVERT(varbinary(max), [Shape]) AS [Shape]"));
            Assert.That(ExportQueryBuilder.BuildCount(query, new List<SqlParameter>()), Does.StartWith("SELECT COUNT_BIG(*) FROM [sales]]x].[Order] WHERE "));
        }

        [Test]
        public void Like_patterns_escape_wildcards()
        {
            Assert.That(ExportQueryBuilder.EscapeLike(@"50%_[a]\"), Is.EqualTo(@"50\%\_\[a]\\"));
            Assert.That(ExportQueryBuilder.CanUseLike(new TableColumnInfo { TypeName = "nvarchar" }), Is.True);
            Assert.That(ExportQueryBuilder.CanUseLike(new TableColumnInfo { TypeName = "int" }), Is.False);
            Assert.That(ExportQueryBuilder.CanCompare(new TableColumnInfo { TypeName = "geography" }), Is.False);
            Assert.That(ExportQueryBuilder.CanSort(new TableColumnInfo { TypeName = "xml" }), Is.False);
        }

        // ------------------------------------------------------------------ CREATE TABLE script

        [Test]
        public void Table_script_creates_the_table_only_when_it_does_not_exist()
        {
            var definition = new TableDefinition
            {
                DatabaseName = "Sales",
                Schema = "sales",
                Name = "Or]der",
                DatabaseCollation = "SQL_Latin1_General_CP1_CI_AS",
                Columns =
                {
                    new TableDefinitionColumn { Ordinal = 1, Name = "Id", TypeName = "int", IsIdentity = true, IdentitySeed = "1", IdentityIncrement = "1" },
                    new TableDefinitionColumn { Ordinal = 2, Name = "Code", TypeName = "nvarchar", MaxLength = 20, CollationName = "Latin1_General_CS_AS" },
                    new TableDefinitionColumn { Ordinal = 3, Name = "Amount", TypeName = "decimal", Precision = 18, Scale = 2, IsNullable = true, DefaultName = "DF_Amount", DefaultDefinition = "((0))" },
                    new TableDefinitionColumn { Ordinal = 4, Name = "Total", TypeName = "decimal", IsComputed = true, ComputedDefinition = "([Amount]*(2))", IsPersisted = true }
                },
                Indexes =
                {
                    new TableIndexDefinition { Name = "PK_Order", IsPrimaryKey = true, IsUnique = true, IsClustered = true, KeyColumns = { new TableIndexColumn { Name = "Id" } } },
                    new TableIndexDefinition { Name = "IX_Code", IsUnique = true, KeyColumns = { new TableIndexColumn { Name = "Code", Descending = true } }, FilterDefinition = "([Code] IS NOT NULL)" }
                },
                ForeignKeys =
                {
                    new TableForeignKeyDefinition { Name = "FK_Order_Customer", Columns = { "Code" }, ReferencedSchema = "dbo", ReferencedTable = "Customer", ReferencedColumns = { "Code" }, DeleteAction = "CASCADE" }
                }
            };

            string script = string.Join("\r\nGO\r\n", TableScriptGenerator.ScriptTable(definition));
            Assert.That(script, Does.Contain("IF SCHEMA_ID(N'sales') IS NULL"));
            Assert.That(script, Does.Contain("IF OBJECT_ID(N'[sales].[Or]]der]', N'U') IS NULL"));
            Assert.That(script, Does.Contain("[Id] int IDENTITY(1, 1) NOT NULL"));
            Assert.That(script, Does.Contain("[Code] nvarchar(20) COLLATE Latin1_General_CS_AS NOT NULL"));
            Assert.That(script, Does.Contain("[Amount] decimal(18, 2) NULL CONSTRAINT [DF_Amount] DEFAULT ((0))"));
            Assert.That(script, Does.Contain("[Total] AS ([Amount]*(2)) PERSISTED"));
            Assert.That(script, Does.Contain("CONSTRAINT [PK_Order] PRIMARY KEY CLUSTERED ([Id] ASC)"));
            Assert.That(script, Does.Contain("CREATE UNIQUE NONCLUSTERED INDEX [IX_Code] ON [sales].[Or]]der] ([Code] DESC) WHERE ([Code] IS NOT NULL)"));
            Assert.That(script, Does.Not.Contain("DROP "));

            string foreignKeys = string.Join("\r\n", TableScriptGenerator.ScriptForeignKeys(definition));
            Assert.That(foreignKeys, Does.Contain("FOREIGN KEY ([Code]) REFERENCES [dbo].[Customer] ([Code]) ON DELETE CASCADE"));
        }

        /// <summary>A memory stream that survives the writer disposing it, so the bytes can be read afterwards.</summary>
        private sealed class KeepOpenStream : MemoryStream
        {
            protected override void Dispose(bool disposing)
            {
            }
        }
    }
}
