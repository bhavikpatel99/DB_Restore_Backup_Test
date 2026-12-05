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
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Reporting;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.Import;
using DatabaseBackupRestoreTool.Data.SqlServer;
using DatabaseBackupRestoreTool.Tests.Fakes;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class DataImportServiceTests
    {
        private string _folder;
        private FakeAuthorization _authorization;
        private FakeBackupOperations _backupOperations;
        private FakeSqlTableImporter _importer;
        private FakeDataOperationRepository _history;
        private FakeAppDatabase _appDatabase;
        private FakeAudit _audit;
        private ActiveConnectionContext _connection;
        private DataImportService _service;
        private TableSchemaInfo _customer;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "dbtool-importsvc-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            _authorization = new FakeAuthorization();
            _backupOperations = new FakeBackupOperations();
            _backupOperations.OtherDatabases.Add(new BackupDatabaseItem { Name = "SalesProd", State = "ONLINE", RecoveryModel = "FULL" });
            _backupOperations.OtherDatabases.Add(new BackupDatabaseItem { Name = "DatabaseBackupRestoreTool", State = "ONLINE", RecoveryModel = "FULL" });
            _backupOperations.OtherDatabases.Add(new BackupDatabaseItem { Name = "Archive", State = "OFFLINE", RecoveryModel = "FULL" });
            _importer = new FakeSqlTableImporter();
            _customer = _importer.Add(CustomerTable("TargetDb"));
            _importer.Add(CustomerTable("SalesProd"));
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
                Directory.Delete(_folder, true);
            }
            catch (IOException)
            {
            }
        }

        private void Connect(string database = "TargetDb")
        {
            _connection = new ActiveConnectionContext(new TargetConnectionStringFactory(), new FakeSecretProtector());
            _connection.Set(new ActiveConnection
            {
                Settings = new ConnectionSettings { ServerName = "SQL01", DatabaseName = database, AuthenticationType = SqlAuthenticationType.Windows, Environment = DatabaseEnvironment.Test },
                ServerInfo = new ServerConnectionInfo { ServerName = "SQL01", DatabaseName = database, CanBackupDatabase = true },
                Production = new ProductionAssessment()
            });
            var session = new AppSessionContext();
            var backup = new BackupService(_connection, _backupOperations, new FakeBackupHistory(), _appDatabase, new FakeUserPreferences(), session, _audit, new FakeCurrentUser(),
                _authorization, TestProduction.Detector, new SystemClock(), new NullLogger());
            _service = new DataImportService(_connection, new ImportFileReaderFactory(), _importer, _backupOperations, _history, _appDatabase, TestProduction.Detector,
                _authorization, _audit, new FakeCurrentUser(), new SystemClock(), new NullLogger(), new AppRuntimeInfo(Guid.NewGuid(), DateTime.UtcNow, "1.0.0"), backup);
        }

        private static TableSchemaInfo CustomerTable(string database)
        {
            return new TableSchemaInfo
            {
                DatabaseName = database,
                Schema = "dbo",
                Name = "Customer",
                ObjectId = database == "TargetDb" ? 101 : 202,
                RowCount = 40,
                Columns = new[]
                {
                    new TableColumnInfo { Ordinal = 1, Name = "Id", TypeName = "int", IsIdentity = true, IsPrimaryKey = true },
                    new TableColumnInfo { Ordinal = 2, Name = "Code", TypeName = "nvarchar", MaxLength = 10, CollationName = "SQL_Latin1_General_CP1_CI_AS" },
                    new TableColumnInfo { Ordinal = 3, Name = "Name", TypeName = "nvarchar", MaxLength = 50, IsNullable = true, CollationName = "SQL_Latin1_General_CP1_CI_AS" },
                    new TableColumnInfo { Ordinal = 4, Name = "Balance", TypeName = "decimal", Precision = 10, Scale = 2, HasDefault = true, DefaultDefinition = "((0))" },
                    new TableColumnInfo { Ordinal = 5, Name = "Created", TypeName = "datetime2", Scale = 7, IsNullable = true },
                    new TableColumnInfo { Ordinal = 6, Name = "RowVer", TypeName = "timestamp" }
                },
                UniqueKeys = new IReadOnlyList<string>[] { new[] { "Code" } }
            };
        }

        private string Csv(string content, string name = "customers.csv")
        {
            string path = Path.Combine(_folder, name);
            File.WriteAllText(path, content, new UTF8Encoding(false));
            return path;
        }

        private const string GoodCsv = "Code,Name,Balance,Created\nA1,Ann,10.50,2024-01-02\nB2,Bob,,2024-02-03\nC3,,7,\n";

        private ImportRequest Request(string path, ImportMode mode = ImportMode.InsertOnly, string database = "TargetDb", ImportFileFormat format = ImportFileFormat.Csv,
                                      ImportIdentityHandling identity = ImportIdentityHandling.GenerateNew)
        {
            TableSchemaInfo table = database == "TargetDb" ? _customer : _importer.Tables[database + "|dbo.Customer"];
            var file = new ImportFileOptions { FilePath = path, Format = format };
            ImportFileInfo info = new ImportFileReaderFactory().Inspect(file, 100, CancellationToken.None);
            return new ImportRequest
            {
                DatabaseName = database,
                Table = table,
                File = file,
                Mode = mode,
                Identity = identity,
                Mappings = _service.AutoMap(table, info.Columns, mode, identity)
            };
        }

        private ImportValidationReport Validate(ImportRequest request)
        {
            OperationResult<ImportValidationReport> result = _service.ValidateAsync(request, null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(result.Succeeded, Is.True, result.Message);
            return result.Value;
        }

        private ImportResult Import(ImportValidationReport plan, string typed = null, bool backup = false)
        {
            return _service.ImportAsync(plan, new ImportConfirmation { TypedConfirmation = typed, CreateBackup = backup }, null, CancellationToken.None).GetAwaiter().GetResult();
        }

        // ------------------------------------------------------------------ target

        [Test]
        public void Target_lists_databases_and_refuses_system_and_tool_databases()
        {
            OperationResult<ImportTarget> result = _service.LoadTargetAsync(CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(result.Succeeded, Is.True, result.Message);
            ImportTarget target = result.Value;
            Assert.That(target.ServerName, Is.EqualTo("SQL01"));
            Assert.That(target.Databases.Where(d => d.CanImport).Select(d => d.Name), Is.EquivalentTo(new[] { "TargetDb", "SalesProd" }));
            Assert.That(target.Databases.Single(d => d.Name == "master").Refusal, Does.Contain("system database"));
            Assert.That(target.Databases.Single(d => d.Name == "DatabaseBackupRestoreTool").Refusal, Does.Contain("own application database"));
            Assert.That(target.Databases.Single(d => d.Name == "SalesProd").IsProduction, Is.True);
            Assert.That(target.Databases.Single(d => d.Name == "Archive").CanImport, Is.False, "offline");
        }

        [Test]
        public void Tables_are_read_with_the_target_database_in_the_connection_string()
        {
            OperationResult<IReadOnlyList<ImportTableItem>> tables = _service.ListTablesAsync("SalesProd", CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(tables.Succeeded, Is.True);
            Assert.That(_importer.ConnectionStrings.Last(), Does.Contain("Initial Catalog=SalesProd"));
            Assert.That(_service.ListTablesAsync("master", CancellationToken.None).GetAwaiter().GetResult().Message, Does.Contain("system database"));
            Assert.That(_service.ListTablesAsync("DatabaseBackupRestoreTool", CancellationToken.None).GetAwaiter().GetResult().Succeeded, Is.False);

            OperationResult<ImportTableDetails> details = _service.GetTableAsync("TargetDb", "dbo", "Customer", CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(details.Value.Notes, Has.Some.Contains("Identity column: Id"));
            Assert.That(details.Value.Notes, Has.Some.Contains("RowVer (rowversion column)"));
            Assert.That(_service.GetTableAsync("TargetDb", "dbo", "Missing", CancellationToken.None).GetAwaiter().GetResult().Message, Does.Contain("does not exist"));
        }

        [Test]
        public void Not_connected()
        {
            _connection.Clear();
            Assert.That(_service.LoadTargetAsync(CancellationToken.None).GetAwaiter().GetResult().Message, Does.Contain("No database connection"));
        }

        // ------------------------------------------------------------------ mapping

        [Test]
        public void Auto_map_matches_names_keys_and_empty_handling()
        {
            var columns = new[] { new ImportSourceColumn(0, "ID"), new ImportSourceColumn(1, "code"), new ImportSourceColumn(2, "Full_Name"), new ImportSourceColumn(3, "BALANCE"), new ImportSourceColumn(4, "created ") };
            IList<ImportColumnMapping> insert = _service.AutoMap(_customer, columns, ImportMode.InsertOnly, ImportIdentityHandling.GenerateNew);
            Assert.That(insert.Select(m => m.TargetColumn), Is.EqualTo(new[] { "Id", "Code", "Name", "Balance", "Created" }), "rowversion is not offered");
            Assert.That(insert.Single(m => m.TargetColumn == "Id").SourceColumn, Is.Null, "identity gets new values");
            Assert.That(insert.Single(m => m.TargetColumn == "Code").SourceColumn, Is.EqualTo("code"));
            Assert.That(insert.Single(m => m.TargetColumn == "Name").SourceColumn, Is.Null);
            Assert.That(insert.Single(m => m.TargetColumn == "Balance").SourceColumn, Is.EqualTo("BALANCE"));
            Assert.That(insert.Single(m => m.TargetColumn == "Created").SourceColumn, Is.EqualTo("created "));
            Assert.That(insert.Single(m => m.TargetColumn == "Code").IsKey, Is.True, "unique key when the primary key is not mapped");
            Assert.That(insert.Single(m => m.TargetColumn == "Balance").EmptyValues, Is.EqualTo(ImportEmptyValueHandling.ColumnDefault));
            Assert.That(insert.Single(m => m.TargetColumn == "Created").EmptyValues, Is.EqualTo(ImportEmptyValueHandling.Null));
            Assert.That(insert.Single(m => m.TargetColumn == "Code").EmptyValues, Is.EqualTo(ImportEmptyValueHandling.Error));

            IList<ImportColumnMapping> update = _service.AutoMap(_customer, columns, ImportMode.UpdateExisting, ImportIdentityHandling.GenerateNew);
            Assert.That(update.Single(m => m.TargetColumn == "Id").SourceColumn, Is.EqualTo("ID"));
            Assert.That(update.Where(m => m.IsKey).Select(m => m.TargetColumn), Is.EqualTo(new[] { "Id" }), "primary key first");
        }

        // ------------------------------------------------------------------ validation

        [Test]
        public void Valid_file_is_ready_and_nothing_is_changed()
        {
            ImportValidationReport plan = Validate(Request(Csv(GoodCsv)));
            Assert.That(plan.CanImport, Is.True, plan.CannotImportReason);
            Assert.That(plan.RowsRead, Is.EqualTo(3));
            Assert.That(plan.ValidRows, Is.EqualTo(3));
            Assert.That(plan.KeysChecked, Is.True);
            Assert.That(plan.ExpectedInserts, Is.EqualTo(3));
            Assert.That(plan.FileSha256, Has.Length.EqualTo(64));
            Assert.That(plan.FileSha256, Is.EqualTo(plan.FileSha256.ToLowerInvariant()));
            Assert.That(plan.RequiresTypedConfirmation, Is.False);
            Assert.That(_importer.ImportCalls, Is.EqualTo(0));
            Assert.That(_history.Started, Is.Empty);
        }

        [Test]
        public void Invalid_rows_are_listed_with_their_location()
        {
            string csv = "Code,Name,Balance,Created\nA1,Ann,abc,2024-01-02\nTOOLONGCODE1,Bob,1,\n,NoCode,1,\nA1,Again,1,\nD4,Dan,1,yesterday\nE5,Eve,1\n";
            ImportValidationReport plan = Validate(Request(Csv(csv)));
            Assert.That(plan.RowsRead, Is.EqualTo(6));
            Assert.That(plan.InvalidRows, Is.EqualTo(5));
            Assert.That(plan.ValidRows, Is.EqualTo(1));
            Assert.That(plan.CanImport, Is.False);
            Assert.That(plan.CannotImportReason, Does.Contain("5 row(s) are invalid"));
            Assert.That(plan.Issues.Single(i => i.RowNumber == 1).Message, Is.EqualTo("The value is not a number."), "messages never quote the value");
            Assert.That(plan.Issues.Single(i => i.RowNumber == 1).Location, Is.EqualTo("line 2"));
            Assert.That(plan.Issues.Single(i => i.RowNumber == 1).Value, Is.EqualTo("abc"));
            Assert.That(plan.Issues.Single(i => i.RowNumber == 2).Column, Is.EqualTo("Code"));
            Assert.That(plan.Issues.Single(i => i.RowNumber == 3).Message, Does.Contain("key column is empty"));
            Assert.That(plan.Issues.Any(i => i.RowNumber == 4), Is.False, "row 1 is invalid and left out, so row 4 is the only A1 and can be imported");
            Assert.That(plan.Issues.Single(i => i.RowNumber == 6).Message, Does.Contain("value(s)"));
            Assert.That(plan.IssueSummary, Is.Not.Empty);

            ImportRequest skip = Request(Csv(csv));
            skip.InvalidRows = ImportInvalidRowHandling.SkipRow;
            ImportValidationReport skipping = Validate(skip);
            Assert.That(skipping.CanImport, Is.True);
            Assert.That(skipping.Warnings, Has.Some.Contains("invalid row(s) will be left out"));
        }

        [Test]
        public void Duplicate_keys_follow_the_column_collation()
        {
            ImportValidationReport plan = Validate(Request(Csv("Code,Name\nab,1\nAB ,2\n")));
            Assert.That(plan.DuplicateKeyRows, Is.EqualTo(1), "case-insensitive collation and trailing spaces");
        }

        [Test]
        public void Missing_required_column_blocks_the_import()
        {
            ImportValidationReport plan = Validate(Request(Csv("Name,Balance\nAnn,1\n")));
            Assert.That(plan.BlockingErrors, Has.Some.Contains("Code is required"));
            Assert.That(plan.CanImport, Is.False);
            Assert.That(plan.RowsRead, Is.EqualTo(0), "rows are not read while the mapping is invalid");
        }

        [Test]
        public void Identity_rules()
        {
            ImportRequest request = Request(Csv("Id,Code\n5,A\n"), identity: ImportIdentityHandling.KeepSourceValues);
            ImportValidationReport keep = Validate(request);
            Assert.That(keep.BlockingErrors, Is.Empty, string.Join(" ", keep.BlockingErrors));
            Assert.That(keep.EnginePlan.KeepIdentity, Is.True);

            ImportRequest generate = Request(Csv("Id,Code\n5,A\n"), identity: ImportIdentityHandling.KeepSourceValues);
            generate.Identity = ImportIdentityHandling.GenerateNew;
            Assert.That(Validate(generate).BlockingErrors, Has.Some.Contains("gets new values from SQL Server"));
        }

        [Test]
        public void Update_needs_keys_and_values()
        {
            ImportRequest request = Request(Csv("Code,Name\nA,Ann\n"), ImportMode.UpdateExisting);
            foreach (ImportColumnMapping mapping in request.Mappings)
            {
                mapping.IsKey = false;
            }

            Assert.That(Validate(request).BlockingErrors, Has.Some.Contains("Choose the key columns"));

            ImportRequest onlyKeys = Request(Csv("Code\nA\n"), ImportMode.UpdateExisting);
            Assert.That(Validate(onlyKeys).BlockingErrors, Has.Some.Contains("besides the key columns"));
        }

        [Test]
        public void Existing_keys_are_skipped_or_stop_the_import()
        {
            _importer.ExistingKeys.Add("A1");
            ImportValidationReport skip = Validate(Request(Csv(GoodCsv)));
            Assert.That(skip.CanImport, Is.True);
            Assert.That(skip.ExpectedInserts, Is.EqualTo(2));
            Assert.That(skip.ExpectedSkips, Is.EqualTo(1));

            ImportRequest fail = Request(Csv(GoodCsv));
            fail.ExistingRows = ImportExistingRowHandling.Fail;
            ImportValidationReport failing = Validate(fail);
            Assert.That(failing.BlockingErrors, Has.Some.Contains("already exists").And.Contains("row 1"));
        }

        [Test]
        public void Update_and_upsert_expectations_and_ambiguous_keys()
        {
            _importer.ExistingKeys.Add("A1");
            ImportValidationReport update = Validate(Request(Csv(GoodCsv), ImportMode.UpdateExisting));
            Assert.That(update.ExpectedUpdates, Is.EqualTo(1));
            Assert.That(update.ExpectedSkips, Is.EqualTo(2));
            Assert.That(update.Warnings, Has.Some.Contains("no matching record"));

            ImportValidationReport upsert = Validate(Request(Csv(GoodCsv), ImportMode.Upsert));
            Assert.That(upsert.ExpectedUpdates, Is.EqualTo(1));
            Assert.That(upsert.ExpectedInserts, Is.EqualTo(2));

            _importer.AmbiguousKeys.Add("A1");
            Assert.That(Validate(Request(Csv(GoodCsv), ImportMode.UpdateExisting)).BlockingErrors, Has.Some.Contains("more than one record"));
        }

        [Test]
        public void Replace_data_needs_the_table_name_typed()
        {
            ImportRequest request = Request(Csv(GoodCsv), ImportMode.ReplaceData);
            request.TransactionMode = ImportTransactionMode.PerBatch;
            ImportValidationReport plan = Validate(request);
            Assert.That(plan.ExpectedDeletes, Is.EqualTo(40));
            Assert.That(plan.ConfirmationText, Is.EqualTo("dbo.Customer"));
            Assert.That(plan.EnginePlan.TransactionMode, Is.EqualTo(ImportTransactionMode.AllOrNothing));
            Assert.That(plan.Warnings[0], Does.Contain("deletes all 40"));
            Assert.That(plan.BackupRecommended, Is.True);

            ImportResult refused = Import(plan, "Customer");
            Assert.That(refused.Status, Is.EqualTo(DataOperationStatus.Failed));
            Assert.That(refused.Message, Does.Contain("Type dbo.Customer exactly"));
            Assert.That(_importer.ImportCalls, Is.EqualTo(0));

            ImportResult done = Import(plan, "dbo.Customer");
            Assert.That(done.Status, Is.EqualTo(DataOperationStatus.Succeeded), done.Message);
            Assert.That(done.Deleted, Is.EqualTo(40));
        }

        [Test]
        public void Previous_import_of_the_same_file_is_reported()
        {
            ImportValidationReport first = Validate(Request(Csv(GoodCsv)));
            _history.Previous = new DataOperationRecord { FileSha256 = first.FileSha256, StartedUtc = DateTime.UtcNow.AddDays(-1), ExecutedBy = "someone", Status = DataOperationStatus.Succeeded };
            ImportValidationReport second = Validate(Request(Csv(GoodCsv)));
            Assert.That(second.PreviousImport, Is.Not.Null);
            Assert.That(second.Warnings[0], Does.Contain("already imported"));
        }

        [Test]
        public void Sql_default_keyword_uses_the_column_default()
        {
            string path = Path.Combine(_folder, "c.sql");
            File.WriteAllText(path, "INSERT INTO dbo.Customer (Code, Name, Balance) VALUES (N'A', N'Ann', DEFAULT), (N'B', DEFAULT, 5);");
            ImportValidationReport plan = Validate(Request(path, format: ImportFileFormat.SqlInsert));
            Assert.That(plan.CanImport, Is.True, plan.CannotImportReason);
            ImportResult result = Import(plan);
            Assert.That(result.Status, Is.EqualTo(DataOperationStatus.Succeeded));
            int balanceBit = plan.EnginePlan.DefaultableColumns.ToList().IndexOf("Balance");
            Assert.That(balanceBit, Is.GreaterThanOrEqualTo(0));
            Assert.That(_importer.Imported[0].DefaultMask & (1L << balanceBit), Is.Not.EqualTo(0));
            int nameIndex = plan.EnginePlan.Columns.ToList().FindIndex(c => c.Name == "Name");
            Assert.That(_importer.Imported[1].Values[nameIndex], Is.Null, "DEFAULT on a nullable column without a default is NULL");
        }

        // ------------------------------------------------------------------ import

        [Test]
        public void Import_sends_typed_values_records_history_and_audits_without_values()
        {
            ImportValidationReport plan = Validate(Request(Csv(GoodCsv)));
            ImportResult result = Import(plan);
            Assert.That(result.Status, Is.EqualTo(DataOperationStatus.Succeeded), result.Message);
            Assert.That(result.Inserted, Is.EqualTo(3));
            Assert.That(_importer.Imported.Count, Is.EqualTo(3));
            Assert.That(_importer.LastPlan.Columns.Select(c => c.Name), Is.EqualTo(new[] { "Code", "Name", "Balance", "Created" }));
            Assert.That(_importer.Imported[0].Values[2], Is.EqualTo(10.50m));
            Assert.That(_importer.Imported[0].Values[3], Is.EqualTo(new DateTime(2024, 1, 2)));
            Assert.That(_importer.Imported[1].DefaultMask, Is.EqualTo(1L), "Bob's empty balance gets the column default");
            Assert.That(_importer.Imported[2].Values[1], Is.Null, "empty name is NULL");
            Assert.That(_importer.ConnectionStrings.Last(), Does.Contain("Initial Catalog=TargetDb"));

            Assert.That(_history.Started.Single().Status, Is.EqualTo(DataOperationStatus.Running));
            DataOperationRecord completed = _history.Completed.Single();
            Assert.That(completed.Status, Is.EqualTo(DataOperationStatus.Succeeded));
            Assert.That(completed.RowsInserted, Is.EqualTo(3));
            Assert.That(completed.SourceName, Is.EqualTo("customers.csv"));
            Assert.That(completed.ObjectName, Is.EqualTo("dbo.Customer"));
            Assert.That(completed.Details, Does.Contain("Code<Code").And.Not.Contain("Ann"));
            string audit = string.Join("\n", _audit.Entries);
            Assert.That(audit, Does.Contain("DataImport/ImportData/Success"));
            Assert.That(audit, Does.Not.Contain("Ann").And.Not.Contain("10.5").And.Not.Contain(_folder));
        }

        [Test]
        public void Stored_issues_never_contain_values()
        {
            ImportRequest request = Request(Csv("Code,Name,Balance\nA,Secret-Value-1,abc\nB,Bo,1\n"));
            request.InvalidRows = ImportInvalidRowHandling.SkipRow;
            ImportValidationReport plan = Validate(request);
            Assert.That(plan.Issues.Single().Value, Is.EqualTo("abc"), "shown to the user");
            ImportResult result = Import(plan);
            Assert.That(result.Status, Is.EqualTo(DataOperationStatus.CompletedWithWarnings));
            Assert.That(result.Rejected, Is.EqualTo(1));
            Assert.That(result.Inserted, Is.EqualTo(1));
            IReadOnlyList<ImportIssue> stored = _history.Issues[result.Id];
            Assert.That(stored.Single().Value, Is.Null);
            Assert.That(stored.Single().Message, Does.Contain("not a number"));
        }

        [Test]
        public void A_validation_is_used_once()
        {
            ImportValidationReport plan = Validate(Request(Csv(GoodCsv)));
            Assert.That(Import(plan).Status, Is.EqualTo(DataOperationStatus.Succeeded));
            ImportResult again = Import(plan);
            Assert.That(again.Status, Is.EqualTo(DataOperationStatus.Failed));
            Assert.That(again.Message, Does.Contain("already used"));
            Assert.That(_importer.ImportCalls, Is.EqualTo(1));
        }

        [Test]
        public void Changed_file_table_or_settings_are_refused()
        {
            string path = Csv(GoodCsv);
            ImportValidationReport plan = Validate(Request(path));
            File.AppendAllText(path, "D4,Dan,1,\n");
            Assert.That(Import(plan).Message, Does.Contain("file changed"));

            ImportValidationReport second = Validate(Request(path));
            _customer.Columns = _customer.Columns.Concat(new[] { new TableColumnInfo { Ordinal = 7, Name = "Extra", TypeName = "int", IsNullable = true } }).ToArray();
            Assert.That(Import(second).Message, Does.Contain("columns of dbo.Customer changed"));

            _customer = _importer.Add(CustomerTable("TargetDb"));
            ImportValidationReport third = Validate(Request(path));
            third.Request.BatchSize = 100;
            Assert.That(Import(third).Message, Does.Contain("settings changed"));
            Assert.That(_importer.ImportCalls, Is.EqualTo(0));
        }

        [Test]
        public void Switching_the_connection_is_refused()
        {
            ImportValidationReport plan = Validate(Request(Csv(GoodCsv)));
            _connection.Set(new ActiveConnection
            {
                Settings = new ConnectionSettings { ServerName = "SQL02", DatabaseName = "TargetDb", AuthenticationType = SqlAuthenticationType.Windows },
                ServerInfo = new ServerConnectionInfo { ServerName = "SQL02", DatabaseName = "TargetDb" },
                Production = new ProductionAssessment()
            });
            Assert.That(Import(plan).Message, Does.Contain("active connection changed"));
        }

        [Test]
        public void Roles_and_production_rules()
        {
            _authorization.Role = AppRole.Viewer;
            OperationResult<ImportValidationReport> viewer = _service.ValidateAsync(Request(Csv(GoodCsv)), null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(viewer.Succeeded, Is.False);
            Assert.That(viewer.Message, Does.Contain("cannot import data"));

            _authorization.Role = AppRole.Developer;
            OperationResult<ImportValidationReport> developerProduction = _service.ValidateAsync(Request(Csv(GoodCsv), database: "SalesProd"), null, CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(developerProduction.Succeeded, Is.False);
            Assert.That(developerProduction.Message, Does.Contain("DBA"));

            _authorization.Role = AppRole.Dba;
            _authorization.CurrentPolicy = SecurityPolicy.Defaults;
            _authorization.CurrentPolicy.AllowProductionScriptExecution = false;
            Assert.That(_service.ValidateAsync(Request(Csv(GoodCsv), database: "SalesProd"), null, CancellationToken.None).GetAwaiter().GetResult().Message,
                Does.Contain("security policy"));
        }

        [Test]
        public void Production_import_needs_typed_confirmation_and_a_backup()
        {
            _authorization.Role = AppRole.Dba;
            ImportValidationReport plan = Validate(Request(Csv(GoodCsv), database: "SalesProd"));
            Assert.That(plan.IsProduction, Is.True);
            Assert.That(plan.BackupRequired, Is.True);
            Assert.That(plan.BackupAvailable, Is.True, plan.BackupUnavailableReason);
            Assert.That(plan.ConfirmationText, Is.EqualTo("SalesProd"));

            Assert.That(Import(plan, "SalesProd", backup: false).Message, Does.Contain("requires a verified backup"));
            ImportResult result = Import(plan, "SalesProd", backup: true);
            Assert.That(result.Status, Is.EqualTo(DataOperationStatus.Succeeded), result.Message);
            Assert.That(result.Backup, Is.Not.Null);
            Assert.That(result.Backup.Succeeded, Is.True, result.Backup.Message);
            Assert.That(_backupOperations.Commands.Single().DatabaseName, Is.EqualTo("SalesProd"));
            Assert.That(_history.Completed.Single().IsProduction, Is.True);
        }

        [Test]
        public void Failed_backup_stops_the_import()
        {
            _authorization.Role = AppRole.Dba;
            _backupOperations.BackupBehavior = command => new SqlCommandOutcome { Succeeded = false, Errors = new[] { new SqlServerMessage { Number = 3201, Message = "Cannot open backup device." } } };
            ImportValidationReport plan = Validate(Request(Csv(GoodCsv), database: "SalesProd"));
            ImportResult result = Import(plan, "SalesProd", backup: true);
            Assert.That(result.Status, Is.EqualTo(DataOperationStatus.Failed));
            Assert.That(result.Message, Does.Contain("Nothing was imported"));
            Assert.That(_importer.ImportCalls, Is.EqualTo(0));
            Assert.That(_history.Completed.Single().Status, Is.EqualTo(DataOperationStatus.Failed));
        }

        [Test]
        public void Engine_failures_map_to_statuses_and_hints()
        {
            _importer.Behavior = (plan, rows) => new SqlImportOutcome
            {
                ErrorNumber = 2627, ErrorMessage = "SQL error 2627: Violation of UNIQUE KEY constraint 'UQ_Code'. The duplicate key value is (A1).", RolledBack = true, Batches = 1, FailedFirstRow = 1, FailedLastRow = 3
            };
            ImportResult failed = Import(Validate(Request(Csv(GoodCsv))));
            Assert.That(failed.Status, Is.EqualTo(DataOperationStatus.Failed));
            Assert.That(failed.ErrorMessage, Does.Contain("UQ_Code").And.Contain("(value hidden)").And.Not.Contain("(A1)"));
            Assert.That(failed.Message + _history.Completed.Single().ErrorMessage + string.Join("\n", _audit.Entries), Does.Not.Contain("(A1)"));
            Assert.That(failed.Message, Does.Contain("Everything was rolled back"));
            Assert.That(failed.Hint, Does.Contain("already exists"));
            Assert.That(_history.Issues[failed.Id][0].Message, Does.Contain("2627").And.Not.Contain("(A1)"));

            _importer.Behavior = (plan, rows) => new SqlImportOutcome { ErrorNumber = 547, ErrorMessage = "SQL error 547", RolledBack = true, Batches = 3, BatchesCommitted = 2, RowsCommitted = 2, Inserted = 2 };
            ImportRequest perBatch = Request(Csv(GoodCsv));
            perBatch.TransactionMode = ImportTransactionMode.PerBatch;
            ImportResult partial = Import(Validate(perBatch));
            Assert.That(partial.Status, Is.EqualTo(DataOperationStatus.PartiallyCompleted));
            Assert.That(partial.Message, Does.Contain("stay committed"));
            Assert.That(partial.ChangedData, Is.True);

            _importer.Behavior = (plan, rows) => new SqlImportOutcome { Cancelled = true, ErrorMessage = "The import was cancelled.", RolledBack = true };
            Assert.That(Import(Validate(Request(Csv(GoodCsv)))).Status, Is.EqualTo(DataOperationStatus.Cancelled));
        }

        [Test]
        public void History_without_application_database()
        {
            _appDatabase.IsConfigured = false;
            ImportResult result = Import(Validate(Request(Csv(GoodCsv))));
            Assert.That(result.Status, Is.EqualTo(DataOperationStatus.Succeeded));
            Assert.That(result.HistoryError, Does.Contain("not configured"));
            Assert.That(_service.SearchHistoryAsync(null, CancellationToken.None).GetAwaiter().GetResult().Succeeded, Is.False);
        }

        [Test]
        public void History_search_and_detail()
        {
            ImportResult result = Import(Validate(Request(Csv(GoodCsv))));
            OperationResult<IReadOnlyList<DataOperationRecord>> search = _service.SearchHistoryAsync(new DataOperationSearchCriteria { OperationType = DataOperationTypes.Import }, CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(search.Value.Single().DataOperationId, Is.EqualTo(result.Id));
            Assert.That(_service.GetHistoryAsync(result.Id, CancellationToken.None).GetAwaiter().GetResult().Value.Operation.Status, Is.EqualTo(DataOperationStatus.Succeeded));
        }

        // ------------------------------------------------------------------ reports

        [Test]
        public void Reports_render_in_every_format()
        {
            ImportRequest request = Request(Csv("Code,Name,Balance\nA,Ann,abc\nB,Bo,1\n"));
            request.InvalidRows = ImportInvalidRowHandling.SkipRow;
            ImportValidationReport plan = Validate(request);
            ReportDocument validation = _service.BuildValidationReport(plan);
            Assert.That(validation.Title, Is.EqualTo(ImportReportBuilder.ValidationTitle));
            Assert.That(validation.PrimaryTable.Columns.Select(c => c.Header), Does.Contain("Value"));

            ImportResult result = Import(plan);
            ReportDocument report = _service.BuildResultReport(result);
            Assert.That(report.Status, Is.EqualTo("Completed with warnings"));
            Assert.That(report.PrimaryTable.Columns.Select(c => c.Header), Does.Not.Contain("Value"), "the import report never lists values");
            Assert.That(report.Log.Lines, Is.Not.Empty);
            foreach (ReportFormat format in new[] { ReportFormat.Pdf, ReportFormat.Excel, ReportFormat.Csv, ReportFormat.Text })
            {
                Assert.That(ReportService.Render(report, format).Length, Is.GreaterThan(100), format.ToString());
                Assert.That(ReportService.Render(validation, format).Length, Is.GreaterThan(100), format.ToString());
            }

            string text = Encoding.UTF8.GetString(ReportService.Render(report, ReportFormat.Text));
            Assert.That(text, Does.Not.Contain("abc"));
            Assert.That(text, Does.Contain("dbo.Customer"));

            ImportResult clean = Import(Validate(Request(Csv(GoodCsv, "clean.csv"))));
            string csv = Encoding.UTF8.GetString(ReportService.Render(_service.BuildResultReport(clean), ReportFormat.Csv));
            string[] lines = csv.Trim().Split('\n');
            Assert.That(lines.Length, Is.EqualTo(2), "a clean import's CSV holds one result row");
            Assert.That(lines[0], Does.Contain("Inserted"));
            Assert.That(lines[1], Does.Contain("Succeeded").And.Contain(",3,"));
        }

        [Test]
        public void Export_writes_the_file()
        {
            ImportValidationReport plan = Validate(Request(Csv(GoodCsv)));
            string path = Path.Combine(_folder, "out", "report.pdf");
            OperationResult<string> result = _service.ExportReportAsync(_service.BuildValidationReport(plan), ReportFormat.Pdf, path, CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(File.Exists(path), Is.True);
        }
    }
}
