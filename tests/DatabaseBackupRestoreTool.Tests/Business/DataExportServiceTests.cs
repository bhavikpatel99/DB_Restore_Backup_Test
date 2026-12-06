using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Reporting;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.BackupRestore;
using DatabaseBackupRestoreTool.Data.Export;
using DatabaseBackupRestoreTool.Data.SqlServer;
using DatabaseBackupRestoreTool.Tests.Fakes;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class DataExportServiceTests
    {
        private const string SecretValue = "Secret-Filter-Value-7731";

        private string _folder;
        private FakeAuthorization _authorization;
        private FakeBackupOperations _backupOperations;
        private FakeSqlTableImporter _tables;
        private FakeTableDefinitionReader _definitions;
        private FakeSqlTableExporter _exporter;
        private FakeDataOperationRepository _history;
        private FakeAppDatabase _appDatabase;
        private FakeAudit _audit;
        private ActiveConnectionContext _connection;
        private DataExportService _service;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "dbtool-exportsvc-" + Guid.NewGuid().ToString("N"));
            _authorization = new FakeAuthorization();
            _backupOperations = new FakeBackupOperations();
            _backupOperations.OtherDatabases.Add(new BackupDatabaseItem { Name = "SalesProd", State = "ONLINE", RecoveryModel = "FULL" });
            _backupOperations.OtherDatabases.Add(new BackupDatabaseItem { Name = "DatabaseBackupRestoreTool", State = "ONLINE", RecoveryModel = "FULL" });
            _tables = new FakeSqlTableImporter();
            foreach (string database in new[] { "SourceDb", "SalesProd" })
            {
                _tables.Add(CustomerTable(database));
                _tables.Add(new TableSchemaInfo
                {
                    DatabaseName = database,
                    Schema = "sales",
                    Name = "Order",
                    ObjectId = 300,
                    RowCount = 2,
                    Columns = new[]
                    {
                        new TableColumnInfo { Ordinal = 1, Name = "OrderId", TypeName = "int", IsPrimaryKey = true },
                        new TableColumnInfo { Ordinal = 2, Name = "CustomerId", TypeName = "int" }
                    }
                });
            }

            _definitions = new FakeTableDefinitionReader(_tables);
            _exporter = new FakeSqlTableExporter();
            _exporter.Add("dbo.Customer",
                new object[] { 1, "A1", "Ann", 10.50m, true },
                new object[] { 2, "B2", DBNull.Value, 0m, false },
                new object[] { 3, "C3", "O'Neil", DBNull.Value, true });
            _exporter.Add("sales.Order", new object[] { 10, 1 }, new object[] { 11, 3 });
            _history = new FakeDataOperationRepository();
            _appDatabase = new FakeAppDatabase { DatabaseName = "DatabaseBackupRestoreTool" };
            _audit = new FakeAudit();
            Connect();
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (Directory.Exists(_folder))
                {
                    Directory.Delete(_folder, true);
                }
            }
            catch (IOException)
            {
            }
        }

        private void Connect()
        {
            _connection = new ActiveConnectionContext(new TargetConnectionStringFactory(), new FakeSecretProtector());
            _connection.Set(new ActiveConnection
            {
                Settings = new ConnectionSettings { ServerName = "SQL01", DatabaseName = "SourceDb", AuthenticationType = SqlAuthenticationType.Windows, Environment = DatabaseEnvironment.Test },
                ServerInfo = new ServerConnectionInfo { ServerName = "SQL01", DatabaseName = "SourceDb" },
                Production = new ProductionAssessment()
            });
            _service = new DataExportService(_connection, _backupOperations, _tables, _definitions, _exporter, new ExportWriterFactory(), _history, _appDatabase,
                TestProduction.Detector, _authorization, _audit, new FakeCurrentUser(), new SystemClock(), new NullLogger(), new AppRuntimeInfo(Guid.NewGuid(), DateTime.UtcNow, "1.0.0"));
        }

        private static TableSchemaInfo CustomerTable(string database)
        {
            return new TableSchemaInfo
            {
                DatabaseName = database,
                Schema = "dbo",
                Name = "Customer",
                ObjectId = 101,
                RowCount = 3,
                Columns = new[]
                {
                    new TableColumnInfo { Ordinal = 1, Name = "Id", TypeName = "int", IsIdentity = true, IsPrimaryKey = true },
                    new TableColumnInfo { Ordinal = 2, Name = "Code", TypeName = "nvarchar", MaxLength = 10 },
                    new TableColumnInfo { Ordinal = 3, Name = "Name", TypeName = "nvarchar", MaxLength = 50, IsNullable = true },
                    new TableColumnInfo { Ordinal = 4, Name = "Balance", TypeName = "decimal", Precision = 10, Scale = 2, IsNullable = true },
                    new TableColumnInfo { Ordinal = 5, Name = "Active", TypeName = "bit" }
                }
            };
        }

        private ExportRequest Request(ExportFileFormat format, ExportContent content = ExportContent.DataOnly, string database = "SourceDb", params ExportTableSelection[] tables)
        {
            return new ExportRequest
            {
                DatabaseName = database,
                Tables = tables.Length > 0 ? tables.ToList() : new List<ExportTableSelection> { Customer() },
                Options = new ExportFileOptions { Format = format, Content = content, DestinationFolder = _folder },
                FileStamp = new DateTime(2026, 12, 6, 14, 30, 0)
            };
        }

        private static ExportTableSelection Customer()
        {
            return new ExportTableSelection { Schema = "dbo", Name = "Customer" };
        }

        private static ExportTableSelection Order()
        {
            return new ExportTableSelection { Schema = "sales", Name = "Order" };
        }

        private ExportPlan Plan(ExportRequest request)
        {
            OperationResult<ExportPlan> result = _service.PlanAsync(request, CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(result.Succeeded, Is.True, result.Message);
            return result.Value;
        }

        private ExportResult Export(ExportRequest request, CancellationToken token = default(CancellationToken))
        {
            return _service.ExportAsync(request, null, token).GetAwaiter().GetResult();
        }

        private string[] FilesInFolder()
        {
            return Directory.Exists(_folder) ? Directory.GetFiles(_folder).Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).ToArray() : new string[0];
        }

        // ------------------------------------------------------------------ target

        [Test]
        public void Target_offers_user_databases_and_marks_production_and_refused_ones()
        {
            ExportTarget target = _service.LoadTargetAsync(CancellationToken.None).GetAwaiter().GetResult().Value;
            Assert.That(target.ServerName, Is.EqualTo("SQL01"));
            Assert.That(target.Databases.Single(d => d.Name == "SalesProd").IsProduction, Is.True);
            Assert.That(target.Databases.Single(d => d.Name == "DatabaseBackupRestoreTool").CanExport, Is.False);
            Assert.That(target.Databases.Where(d => d.Name == "master").All(d => !d.CanExport), Is.True);
        }

        [Test]
        public void System_and_application_databases_are_refused()
        {
            Assert.That(_service.ListTablesAsync("master", CancellationToken.None).GetAwaiter().GetResult().Message, Does.Contain("system database"));
            ExportPlan plan = Plan(Request(ExportFileFormat.Csv, database: "DatabaseBackupRestoreTool"));
            Assert.That(plan.CanExport, Is.False);
            Assert.That(plan.Problems.Single(), Does.Contain("application database"));
            Assert.That(Export(Request(ExportFileFormat.Csv, database: "tempdb")).Refused, Is.True);
        }

        // ------------------------------------------------------------------ plan

        [Test]
        public void Plan_names_one_file_per_table_and_writes_nothing()
        {
            ExportPlan plan = Plan(Request(ExportFileFormat.Csv, ExportContent.StructureAndData, "SourceDb", Customer(), Order()));
            Assert.That(plan.CanExport, Is.True, string.Join(" ", plan.Problems));
            Assert.That(plan.Files.Select(f => f.FileName), Is.EqualTo(new[]
            {
                "SourceDb.dbo.Customer_20261206-143000.csv",
                "SourceDb.dbo.Customer_20261206-143000.schema.sql",
                "SourceDb.sales.Order_20261206-143000.csv",
                "SourceDb.sales.Order_20261206-143000.schema.sql"
            }));
            Assert.That(plan.Files[1].Kind, Is.EqualTo(ExportFileKind.Structure));
            Assert.That(plan.CreatesFolder, Is.True);
            Assert.That(Directory.Exists(_folder), Is.False, "Planning never writes.");
            Assert.That(_exporter.Queries, Is.Empty, "Planning never reads rows.");
        }

        [Test]
        public void Single_file_applies_to_excel_and_sql_only()
        {
            ExportRequest excel = Request(ExportFileFormat.Excel, ExportContent.DataOnly, "SourceDb", Customer(), Order());
            excel.Options.SingleFile = true;
            Assert.That(Plan(excel).Files.Select(f => f.FileName), Is.EqualTo(new[] { "SourceDb_export_20261206-143000.xlsx" }));

            ExportRequest sql = Request(ExportFileFormat.SqlInsert, ExportContent.StructureAndData, "SourceDb", Customer(), Order());
            sql.Options.SingleFile = true;
            ExportPlan sqlPlan = Plan(sql);
            Assert.That(sqlPlan.Files.Single().Kind, Is.EqualTo(ExportFileKind.StructureAndData));
            Assert.That(sqlPlan.Files.Single().Tables, Is.EqualTo(new[] { "dbo.Customer", "sales.Order" }));

            ExportRequest json = Request(ExportFileFormat.Json, ExportContent.DataOnly, "SourceDb", Customer(), Order());
            json.Options.SingleFile = true;
            Assert.That(Plan(json).Files.Count, Is.EqualTo(2), "JSON always writes one file per table.");
        }

        [Test]
        public void Plan_reports_problems_without_the_filter_values()
        {
            ExportTableSelection customer = Customer();
            customer.Columns = new List<string> { "Code", "Missing" };
            customer.Filters.Add(new ExportFilter { Column = "Balance", Operator = ExportFilterOperator.GreaterThan, Value = SecretValue });
            customer.Filters.Add(new ExportFilter { Column = "Active", Operator = ExportFilterOperator.Contains, Value = "x" });
            customer.Sort.Add(new ExportSort { Column = "Nope" });
            ExportRequest request = Request(ExportFileFormat.Csv, ExportContent.DataOnly, "SourceDb", customer);
            request.Options.Delimiter = '"';
            ExportPlan plan = Plan(request);

            Assert.That(plan.CanExport, Is.False);
            string problems = string.Join("\n", plan.Problems);
            Assert.That(problems, Does.Contain("Missing no longer exists"));
            Assert.That(problems, Does.Contain("filter 1 (Balance)"));
            Assert.That(problems, Does.Contain("works on text columns only"));
            Assert.That(problems, Does.Contain("sort column Nope"));
            Assert.That(problems, Does.Contain("delimiter"));
            Assert.That(problems, Does.Not.Contain(SecretValue));
        }

        [Test]
        public void Options_are_checked()
        {
            ExportRequest request = Request(ExportFileFormat.SqlInsert);
            request.Options.RowsPerInsert = 1001;
            request.Options.DestinationFolder = "relative\\folder";
            ExportPlan plan = Plan(request);
            Assert.That(plan.Problems, Has.Some.Contains("Rows per INSERT"));
            Assert.That(plan.Problems, Has.Some.Contains("complete folder path"));

            ExportRequest none = Request(ExportFileFormat.Csv);
            none.Tables.Clear();
            Assert.That(Plan(none).Problems, Has.Some.Contains("at least one table"));

            ExportRequest twice = Request(ExportFileFormat.Csv, ExportContent.DataOnly, "SourceDb", Customer(), Customer());
            Assert.That(Plan(twice).Problems, Has.Some.Contains("selected once"));
        }

        [Test]
        public void Sql_output_is_refused_for_names_with_line_breaks()
        {
            TableSchemaInfo odd = CustomerTable("SourceDb");
            odd.Name = "Bad\r\nGO\r\nName";
            _tables.Add(odd);
            ExportPlan plan = Plan(Request(ExportFileFormat.SqlInsert, ExportContent.DataOnly, "SourceDb", new ExportTableSelection { Schema = "dbo", Name = odd.Name }));
            Assert.That(plan.Problems.Single(), Does.Contain("line break"));
            Assert.That(Plan(Request(ExportFileFormat.Csv, ExportContent.DataOnly, "SourceDb", new ExportTableSelection { Schema = "dbo", Name = odd.Name })).CanExport, Is.True);
        }

        // ------------------------------------------------------------------ permissions

        [Test]
        public void Export_needs_the_export_permission()
        {
            _authorization.Role = AppRole.Viewer;
            ExportResult result = Export(Request(ExportFileFormat.Csv));
            Assert.That(result.Refused, Is.True);
            Assert.That(result.Message, Does.Contain("cannot"));
            Assert.That(FilesInFolder(), Is.Empty);
            TableSchemaInfo table = _tables.Tables["SourceDb|dbo.Customer"];
            Assert.That(_service.PreviewAsync("SourceDb", table, Customer(), 10, CancellationToken.None).GetAwaiter().GetResult().Succeeded, Is.False);
            Assert.That(_service.CountAsync("SourceDb", table, Customer(), CancellationToken.None).GetAwaiter().GetResult().Succeeded, Is.False);
        }

        [Test]
        public void Production_export_needs_the_dba_role()
        {
            _authorization.Role = AppRole.Developer;
            ExportResult refused = Export(Request(ExportFileFormat.Csv, database: "SalesProd"));
            Assert.That(refused.Refused, Is.True);
            Assert.That(refused.Message, Does.Contain("DBA"));

            _authorization.Role = AppRole.Dba;
            ExportResult result = Export(Request(ExportFileFormat.Csv, database: "SalesProd"));
            Assert.That(result.Status, Is.EqualTo(DataOperationStatus.Succeeded), result.Message);
            Assert.That(result.IsProduction, Is.True);
            Assert.That(_history.Started.Single().IsProduction, Is.True);
        }

        // ------------------------------------------------------------------ export

        [Test]
        public void Csv_export_writes_the_selected_columns_and_records_history_per_table()
        {
            ExportTableSelection customer = Customer();
            customer.Columns = new List<string> { "Code", "Name", "Balance" };
            ExportResult result = Export(Request(ExportFileFormat.Csv, ExportContent.DataOnly, "SourceDb", customer, Order()));

            Assert.That(result.Status, Is.EqualTo(DataOperationStatus.Succeeded), result.Message);
            Assert.That(result.TotalRows, Is.EqualTo(5));
            Assert.That(FilesInFolder(), Is.EqualTo(new[] { "SourceDb.dbo.Customer_20261206-143000.csv", "SourceDb.sales.Order_20261206-143000.csv" }));
            string csv = File.ReadAllText(Path.Combine(_folder, "SourceDb.dbo.Customer_20261206-143000.csv"), Encoding.UTF8).TrimStart('﻿');
            Assert.That(csv, Is.EqualTo("Code,Name,Balance\r\nA1,Ann,10.50\r\nB2,,0\r\nC3,O'Neil,\r\n"));

            ExportFileResult file = result.Files[0];
            Assert.That(file.Sha256, Is.EqualTo(DataExportService.Sha256Of(file.FullPath)));
            Assert.That(file.SizeBytes, Is.EqualTo(new FileInfo(file.FullPath).Length));

            Assert.That(_history.Started.Count, Is.EqualTo(2));
            Assert.That(_history.Started.All(r => r.InterruptRunningBeforeUtc.HasValue && r.InterruptRunningBeforeUtc.Value <= r.StartedUtc), Is.True,
                "Only operations older than this run are marked Interrupted, never the other tables of the same export.");
            DataOperationRecord record = _history.Completed.Single(r => r.ObjectName == "dbo.Customer");
            Assert.That(record.OperationType, Is.EqualTo(DataOperationTypes.Export));
            Assert.That(record.Status, Is.EqualTo(DataOperationStatus.Succeeded));
            Assert.That(record.RowsReturned, Is.EqualTo(3));
            Assert.That(record.SourceName, Is.EqualTo("SourceDb.dbo.Customer_20261206-143000.csv"));
            Assert.That(record.SourceFormat, Is.EqualTo("Csv"));
            Assert.That(record.FileSha256, Is.EqualTo(file.Sha256));
            Assert.That(record.FileSizeBytes, Is.EqualTo(file.SizeBytes));
            Assert.That(record.Details, Does.Contain("Columns=Code,Name,Balance"));
            Assert.That(_audit.Entries.Count(e => e.Contains("DataExport")), Is.EqualTo(2), string.Join("\n", _audit.Entries));
            Assert.That(_exporter.ConnectionStrings.All(c => c.Contains("Initial Catalog=SourceDb")), Is.True);
        }

        [Test]
        public void Filter_values_reach_the_reader_but_never_the_logs_history_audit_or_report()
        {
            var logger = new CapturingLogger();
            _service = new DataExportService(_connection, _backupOperations, _tables, _definitions, _exporter, new ExportWriterFactory(), _history, _appDatabase,
                TestProduction.Detector, _authorization, _audit, new FakeCurrentUser(), new SystemClock(), logger, null);
            ExportTableSelection customer = Customer();
            customer.Filters.Add(new ExportFilter { Column = "Name", Operator = ExportFilterOperator.Contains, Value = SecretValue });
            customer.Filters.Add(new ExportFilter { Column = "Name", Operator = ExportFilterOperator.EqualTo, Value = SecretValue });
            customer.MatchAllFilters = false;
            ExportResult result = Export(Request(ExportFileFormat.Json, ExportContent.DataOnly, "SourceDb", customer));

            Assert.That(result.Status, Is.EqualTo(DataOperationStatus.Succeeded), result.Message);
            ExportQuery query = _exporter.Queries.Last();
            Assert.That(query.Conditions.Select(c => c.Value), Is.EqualTo(new object[] { SecretValue, SecretValue }));
            Assert.That(query.MatchAll, Is.False);

            ReportDocument report = _service.BuildReport(result);
            string everything = string.Join("\n", logger.Messages) + string.Join("\n", _audit.Entries)
                                + string.Join("\n", _history.Started.Concat(_history.Completed).Select(r => r.Details + r.StatusMessage))
                                + string.Join("\n", result.Log.Select(l => l.Message)) + result.Tables[0].FilterDescription
                                + Encoding.UTF8.GetString(ReportService.Render(report, ReportFormat.Text));
            Assert.That(everything, Does.Not.Contain(SecretValue));
            Assert.That(result.Tables[0].FilterDescription, Is.EqualTo("Name contains (value) or Name equal to (value)"));
        }

        [Test]
        public void Sql_export_with_structure_writes_create_table_and_inserts_in_one_script()
        {
            ExportResult result = Export(Request(ExportFileFormat.SqlInsert, ExportContent.StructureAndData));
            Assert.That(result.Status, Is.EqualTo(DataOperationStatus.Succeeded), result.Message);
            string script = File.ReadAllText(result.Files.Single().FullPath);
            Assert.That(script.IndexOf("CREATE TABLE [dbo].[Customer]", StringComparison.Ordinal), Is.LessThan(script.IndexOf("INSERT INTO", StringComparison.Ordinal)));
            Assert.That(script, Does.Contain("SET IDENTITY_INSERT [dbo].[Customer] ON;"));
            Assert.That(script, Does.Contain("(3, N'C3', N'O''Neil', NULL, 1)"));
            Assert.That(_exporter.Queries.Single().ClrTypesAsBinary, Is.True, "SQL scripts read CLR types as binary so they can be inserted again.");
        }

        [Test]
        public void Structure_only_reads_no_rows()
        {
            ExportResult result = Export(Request(ExportFileFormat.Excel, ExportContent.StructureOnly));
            Assert.That(result.Status, Is.EqualTo(DataOperationStatus.Succeeded), result.Message);
            Assert.That(FilesInFolder(), Is.EqualTo(new[] { "SourceDb.dbo.Customer_20261206-143000.schema.sql" }));
            Assert.That(_exporter.Queries, Is.Empty);
            Assert.That(result.TotalRows, Is.EqualTo(0));
            Assert.That(result.Tables[0].Message, Does.StartWith("Structure exported"));
        }

        [Test]
        public void Existing_files_are_only_replaced_when_asked()
        {
            Directory.CreateDirectory(_folder);
            string existing = Path.Combine(_folder, "SourceDb.dbo.Customer_20261206-143000.csv");
            File.WriteAllText(existing, "keep me");

            ExportResult refused = Export(Request(ExportFileFormat.Csv));
            Assert.That(refused.Refused, Is.True);
            Assert.That(refused.Message, Does.Contain("already exist"));
            Assert.That(File.ReadAllText(existing), Is.EqualTo("keep me"));

            ExportRequest replace = Request(ExportFileFormat.Csv);
            replace.Options.OverwriteExisting = true;
            Assert.That(Export(replace).Status, Is.EqualTo(DataOperationStatus.Succeeded));
            Assert.That(File.ReadAllText(existing), Does.StartWith("﻿Id,Code"));
        }

        [Test]
        public void A_failing_table_stops_the_export_and_leaves_no_partial_file()
        {
            _exporter.Failures["sales.Order"] = new InvalidOperationException("The connection was lost.");
            ExportResult result = Export(Request(ExportFileFormat.Xml, ExportContent.DataOnly, "SourceDb", Customer(), Order()));

            Assert.That(result.Status, Is.EqualTo(DataOperationStatus.PartiallyCompleted));
            Assert.That(result.Tables[0].Status, Is.EqualTo(DataOperationStatus.Succeeded));
            Assert.That(result.Tables[1].Status, Is.EqualTo(DataOperationStatus.Failed));
            Assert.That(result.TotalRows, Is.EqualTo(3));
            Assert.That(FilesInFolder(), Is.EqualTo(new[] { "SourceDb.dbo.Customer_20261206-143000.xml" }), "Only the complete file is kept; no .partial file remains.");
            Assert.That(_history.Completed.Single(r => r.ObjectName == "sales.Order").Status, Is.EqualTo(DataOperationStatus.Failed));
        }

        [Test]
        public void Cancelling_deletes_the_incomplete_file_and_keeps_completed_ones()
        {
            using (var cancellation = new CancellationTokenSource())
            {
                int customerRows = 0;
                _exporter.AfterRow = rows =>
                {
                    if (_exporter.Queries.Last().Table.Name == "Order")
                    {
                        cancellation.Cancel();
                    }
                    else
                    {
                        customerRows++;
                    }
                };
                ExportResult result = Export(Request(ExportFileFormat.Csv, ExportContent.DataOnly, "SourceDb", Customer(), Order()), cancellation.Token);

                Assert.That(result.Status, Is.EqualTo(DataOperationStatus.Cancelled));
                Assert.That(customerRows, Is.EqualTo(3));
                Assert.That(result.Tables[0].Status, Is.EqualTo(DataOperationStatus.Succeeded));
                Assert.That(result.Tables[1].Status, Is.EqualTo(DataOperationStatus.Cancelled));
                Assert.That(FilesInFolder(), Is.EqualTo(new[] { "SourceDb.dbo.Customer_20261206-143000.csv" }));
            }
        }

        [Test]
        public void Excel_single_file_has_both_tables()
        {
            ExportRequest request = Request(ExportFileFormat.Excel, ExportContent.DataOnly, "SourceDb", Customer(), Order());
            request.Options.SingleFile = true;
            ExportResult result = Export(request);
            Assert.That(result.Status, Is.EqualTo(DataOperationStatus.Succeeded), result.Message);
            Assert.That(result.Files.Single().Tables, Is.EqualTo(new[] { "dbo.Customer", "sales.Order" }));
            using (var archive = System.IO.Compression.ZipFile.OpenRead(result.Files[0].FullPath))
            {
                Assert.That(archive.GetEntry("xl/worksheets/sheet2.xml"), Is.Not.Null);
            }

            Assert.That(_history.Completed.Select(r => r.SourceName).Distinct().Single(), Is.EqualTo(result.Files[0].FileName));
        }

        [Test]
        public void Export_without_the_application_database_still_writes_the_files()
        {
            _appDatabase.IsConfigured = false;
            ExportResult result = Export(Request(ExportFileFormat.Json));
            Assert.That(result.Status, Is.EqualTo(DataOperationStatus.Succeeded), result.Message);
            Assert.That(result.HistoryError, Does.Contain("not configured"));
            Assert.That(_history.Started, Is.Empty);
        }

        // ------------------------------------------------------------------ preview, count, report

        [Test]
        public void Preview_and_count_use_the_selection()
        {
            TableSchemaInfo table = _tables.Tables["SourceDb|dbo.Customer"];
            ExportTableSelection selection = Customer();
            selection.Columns = new List<string> { "Name", "Code" };
            selection.Filters.Add(new ExportFilter { Column = "Name", Operator = ExportFilterOperator.IsNotNull });
            selection.Sort.Add(new ExportSort { Column = "Code", Descending = true });

            ExportPreviewResult preview = _service.PreviewAsync("SourceDb", table, selection, 1, CancellationToken.None).GetAwaiter().GetResult().Value;
            Assert.That(preview.Columns.Select(c => c.Name), Is.EqualTo(new[] { "Name", "Code" }));
            Assert.That(preview.Rows.Single(), Is.EqualTo(new object[] { "Ann", "A1" }));
            Assert.That(preview.HasMoreRows, Is.True);
            Assert.That(preview.Sql, Is.EqualTo("SELECT TOP (1) [Name], [Code] FROM [dbo].[Customer] WHERE ([Name] IS NOT NULL) ORDER BY [Code] DESC;"));

            OperationResult<long> count = _service.CountAsync("SourceDb", table, selection, CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(count.Value, Is.EqualTo(2));
            Assert.That(count.Message, Does.Contain("match the filter"));
        }

        [Test]
        public void Report_lists_tables_and_files()
        {
            ExportResult result = Export(Request(ExportFileFormat.Csv, ExportContent.DataOnly, "SourceDb", Customer(), Order()));
            ReportDocument report = _service.BuildReport(result);
            Assert.That(report.Title, Is.EqualTo(ExportReportBuilder.Title));
            Assert.That(report.Status, Is.EqualTo("Succeeded"));
            string text = Encoding.UTF8.GetString(ReportService.Render(report, ReportFormat.Text));
            Assert.That(text, Does.Contain("dbo.Customer"));
            Assert.That(text, Does.Contain(result.Files[0].Sha256), "A SHA-256 (64 characters) fits in one text table cell.");
            Assert.That(ReportService.Render(report, ReportFormat.Pdf).Length, Is.GreaterThan(1000));
        }

        [Test]
        public void Only_one_export_runs_at_a_time()
        {
            using (var gate = new ManualResetEventSlim())
            {
                _exporter.AfterRow = rows => gate.Wait(5000);
                var first = _service.ExportAsync(Request(ExportFileFormat.Csv), null, CancellationToken.None);
                SpinWait.SpinUntil(() => _service.IsRunning, 2000);
                ExportResult second = Export(Request(ExportFileFormat.Json));
                gate.Set();
                Assert.That(second.Refused, Is.True);
                Assert.That(second.Message, Does.Contain("already running"));
                Assert.That(first.GetAwaiter().GetResult().Status, Is.EqualTo(DataOperationStatus.Succeeded));
                Assert.That(_service.IsRunning, Is.False);
            }
        }

        [Test]
        public void Safe_file_parts_remove_invalid_characters()
        {
            Assert.That(DataExportService.SafeFilePart("a/b:c*?"), Does.Not.Contain("/").And.Not.Contain(":").And.Not.Contain("*"));
            Assert.That(DataExportService.SafeFilePart("..."), Is.EqualTo("_"));
            Assert.That(DataExportService.SafeFilePart(new string('x', 100)).Length, Is.EqualTo(60));
        }

        /// <summary>Keeps every rendered log message (template with its property values) to check nothing secret is logged.</summary>
        private sealed class CapturingLogger : IAppLogger
        {
            private readonly List<string> _messages;

            public CapturingLogger()
                : this(new List<string>())
            {
            }

            private CapturingLogger(List<string> messages)
            {
                _messages = messages;
            }

            public IReadOnlyList<string> Messages => _messages;

            public IAppLogger ForContext<T>() { return this; }

            public IAppLogger ForContext(string sourceContext) { return this; }

            public void Debug(string messageTemplate, params object[] propertyValues) { Add(null, messageTemplate, propertyValues); }

            public void Information(string messageTemplate, params object[] propertyValues) { Add(null, messageTemplate, propertyValues); }

            public void Warning(string messageTemplate, params object[] propertyValues) { Add(null, messageTemplate, propertyValues); }

            public void Warning(Exception exception, string messageTemplate, params object[] propertyValues) { Add(exception, messageTemplate, propertyValues); }

            public void Error(string messageTemplate, params object[] propertyValues) { Add(null, messageTemplate, propertyValues); }

            public void Error(Exception exception, string messageTemplate, params object[] propertyValues) { Add(exception, messageTemplate, propertyValues); }

            public void Fatal(Exception exception, string messageTemplate, params object[] propertyValues) { Add(exception, messageTemplate, propertyValues); }

            private void Add(Exception exception, string template, object[] values)
            {
                lock (_messages)
                {
                    _messages.Add(template + " | " + string.Join(" | ", (values ?? new object[0]).Select(v => Convert.ToString(v))) + (exception == null ? string.Empty : " | " + exception));
                }
            }
        }
    }
}
