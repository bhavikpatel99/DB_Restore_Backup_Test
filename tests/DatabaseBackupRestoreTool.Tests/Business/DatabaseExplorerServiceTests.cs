using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.BackupRestore;
using DatabaseBackupRestoreTool.Data.Explorer;
using DatabaseBackupRestoreTool.Data.Export;
using DatabaseBackupRestoreTool.Data.SqlServer;
using DatabaseBackupRestoreTool.Tests.Fakes;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class DatabaseExplorerServiceTests
    {
        private const string Secret = "Secret-Row-Value-5150";

        private string _folder;
        private FakeAuthorization _authorization;
        private FakeBackupOperations _backupOperations;
        private FakeSqlTableImporter _tables;
        private FakeTableDefinitionReader _definitions;
        private FakeDatabaseBrowser _browser;
        private FakeTablePageReader _pages;
        private FakeTableEditor _editor;
        private FakeDataOperationRepository _history;
        private FakeAppDatabase _appDatabase;
        private FakeAudit _audit;
        private FakeBackupService _backup;
        private CapturingLogger _logger;
        private ActiveConnectionContext _connection;
        private DatabaseExplorerService _service;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "dbtool-explorer-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            _authorization = new FakeAuthorization(AppRole.Developer);
            _backupOperations = new FakeBackupOperations();
            _backupOperations.OtherDatabases.Add(new BackupDatabaseItem { Name = "SalesProd", State = "ONLINE", RecoveryModel = "FULL" });
            _backupOperations.OtherDatabases.Add(new BackupDatabaseItem { Name = "DatabaseBackupRestoreTool", State = "ONLINE", RecoveryModel = "FULL" });
            _backupOperations.OtherDatabases.Add(new BackupDatabaseItem { Name = "Archive", State = "OFFLINE", RecoveryModel = "SIMPLE" });
            _tables = new FakeSqlTableImporter();
            foreach (string database in new[] { "SourceDb", "SalesProd", "master" })
            {
                _tables.Add(Customers(database));
                _tables.Add(new TableSchemaInfo
                {
                    DatabaseName = database,
                    Schema = "dbo",
                    Name = "Tags",
                    ObjectId = 200,
                    UniqueKeys = new[] { (IReadOnlyList<string>)new[] { "Code" } },
                    Columns = new[]
                    {
                        new TableColumnInfo { Ordinal = 1, Name = "Code", TypeName = "char", MaxLength = 5 },
                        new TableColumnInfo { Ordinal = 2, Name = "Label", TypeName = "nvarchar", MaxLength = 50, IsNullable = true }
                    }
                });
                _tables.Add(new TableSchemaInfo
                {
                    DatabaseName = database,
                    Schema = "dbo",
                    Name = "Heap",
                    ObjectId = 300,
                    Columns = new[] { new TableColumnInfo { Ordinal = 1, Name = "A", TypeName = "int", IsNullable = true } }
                });
            }

            _definitions = new FakeTableDefinitionReader(_tables);
            _browser = new FakeDatabaseBrowser();
            _browser.Contents = new DatabaseContents
            {
                DatabaseName = "SourceDb",
                Objects = new[] { new ExplorerObject { ObjectId = 100, Schema = "dbo", Name = "Customers", Kind = ExplorerObjectKind.Table, TypeCode = "U" } }
            };
            _browser.Details[100] = new ExplorerObjectDetails
            {
                Object = _browser.Contents.Objects[0],
                IncomingForeignKeys = { new ExplorerIncomingForeignKey { Name = "FK_Orders_Customers", ReferencingSchema = "sales", ReferencingTable = "Orders", DeleteAction = "CASCADE" } }
            };
            _pages = new FakeTablePageReader();
            _pages.Rows.Add(new object[] { 1, "Ann", "ann@example.test", 10.5m, new byte[] { 0, 0, 0, 0, 0, 0, 7, 209 }, 3 });
            _pages.Rows.Add(new object[] { 2, Secret, null, 0m, new byte[] { 0, 0, 0, 0, 0, 0, 7, 210 }, 6 });
            _editor = new FakeTableEditor();
            _history = new FakeDataOperationRepository();
            _appDatabase = new FakeAppDatabase { DatabaseName = "DatabaseBackupRestoreTool" };
            _audit = new FakeAudit();
            _backup = new FakeBackupService();
            _logger = new CapturingLogger();
            _connection = new ActiveConnectionContext(new TargetConnectionStringFactory(), new FakeSecretProtector());
            _connection.Set(new ActiveConnection
            {
                Settings = new ConnectionSettings { ServerName = "SQL01", DatabaseName = "SourceDb", AuthenticationType = SqlAuthenticationType.Windows, Environment = DatabaseEnvironment.Test },
                ServerInfo = new ServerConnectionInfo { ServerName = "SQL01", DatabaseName = "SourceDb", ProductVersion = "16.0.4135.4", CanBackupDatabase = true },
                Production = new ProductionAssessment()
            });
            _service = new DatabaseExplorerService(_connection, _backupOperations, _browser, _tables, _definitions, _pages, _editor, new ExportWriterFactory(), _history,
                _appDatabase, TestProduction.Detector, _authorization, _audit, new FakeCurrentUser(), new SystemClock(), _logger,
                new AppRuntimeInfo(Guid.NewGuid(), DateTime.UtcNow, "1.0.0"), _backup);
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

        private static TableSchemaInfo Customers(string database)
        {
            return new TableSchemaInfo
            {
                DatabaseName = database,
                Schema = "dbo",
                Name = "Customers",
                ObjectId = 100,
                RowCount = 2,
                TriggerCount = 1,
                Columns = new[]
                {
                    new TableColumnInfo { Ordinal = 1, Name = "CustomerId", TypeName = "int", IsIdentity = true, IsPrimaryKey = true },
                    new TableColumnInfo { Ordinal = 2, Name = "Name", TypeName = "nvarchar", MaxLength = 100 },
                    new TableColumnInfo { Ordinal = 3, Name = "Email", TypeName = "varchar", MaxLength = 200, IsNullable = true },
                    new TableColumnInfo { Ordinal = 4, Name = "Balance", TypeName = "decimal", Precision = 12, Scale = 2, HasDefault = true },
                    new TableColumnInfo { Ordinal = 5, Name = "RowVer", TypeName = "timestamp" },
                    new TableColumnInfo { Ordinal = 6, Name = "NameLength", TypeName = "int", IsComputed = true, IsNullable = true }
                }
            };
        }

        private ExplorerTableInfo Load(string database = "SourceDb", string table = "Customers")
        {
            OperationResult<ExplorerTableInfo> result = _service.LoadTableAsync(database, "dbo", table, CancellationToken.None).GetAwaiter().GetResult();
            Assert.That(result.Succeeded, Is.True, result.Message);
            return result.Value;
        }

        private OperationResult<TableDataPage> Read(TableDataRequest request)
        {
            return _service.ReadPageAsync(request, CancellationToken.None).GetAwaiter().GetResult();
        }

        private TableSavePlan Plan(ExplorerTableInfo table, params TableRowEdit[] rows)
        {
            return _service.PlanSaveAsync(new TableSaveRequest { Table = table, Rows = rows.ToList() }, CancellationToken.None).GetAwaiter().GetResult();
        }

        private TableSaveResult Save(TableSavePlan plan, string confirmation = null)
        {
            return _service.SaveAsync(plan, confirmation, null, CancellationToken.None).GetAwaiter().GetResult();
        }

        private TableRowEdit Update(int row, int column, object value)
        {
            object[] original = _pages.Rows[row].ToArray();
            object[] values = original.ToArray();
            values[column] = value;
            var changed = new bool[original.Length];
            changed[column] = true;
            return new TableRowEdit { Kind = TableRowEditKind.Update, RowNumber = row + 1, OriginalValues = original, Values = values, Changed = changed };
        }

        private void UseProduction(AppRole role = AppRole.Dba)
        {
            _authorization.Role = role;
        }

        // ------------------------------------------------------------------ structure

        [Test]
        public void Server_lists_databases_with_production_and_read_only_markers()
        {
            _authorization.Role = AppRole.Viewer;
            OperationResult<ExplorerServer> result = _service.LoadServerAsync(CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True, result.Message);
            ExplorerServer server = result.Value;
            Assert.That(server.ServerName, Is.EqualTo("SQL01"));
            Assert.That(server.Databases.Single(d => d.Name == "SalesProd").IsProduction, Is.True);
            Assert.That(server.Databases.Single(d => d.Name == "master").DataRefusal, Does.Contain("system database"));
            Assert.That(server.Databases.Single(d => d.Name == "master").IsSystem, Is.True);
            Assert.That(server.Databases.Single(d => d.Name == "DatabaseBackupRestoreTool").DataRefusal, Does.Contain("application database"));
            Assert.That(server.Databases.Single(d => d.Name == "Archive").IsOnline, Is.False);
            Assert.That(server.Databases.First().IsSystem, Is.False, "user databases first");
        }

        [Test]
        public void Without_a_connection_nothing_is_read()
        {
            _connection.Clear();
            Assert.That(_service.LoadServerAsync(CancellationToken.None).GetAwaiter().GetResult().Message, Is.EqualTo(DatabaseExplorerService.NotConnected));
            Assert.That(_service.LoadDatabaseAsync("SourceDb", CancellationToken.None).GetAwaiter().GetResult().Message, Is.EqualTo(DatabaseExplorerService.NotConnected));
            Assert.That(_browser.ConnectionStrings, Is.Empty);
        }

        [Test]
        public void Without_a_role_the_structure_is_refused()
        {
            _authorization.Role = AppRole.None;
            OperationResult<DatabaseContents> result = _service.LoadDatabaseAsync("SourceDb", CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Message, Does.Contain("browse database structures"));
            Assert.That(_browser.ConnectionStrings, Is.Empty);
        }

        [Test]
        public void Database_contents_use_the_active_connection_with_the_database_selected()
        {
            OperationResult<DatabaseContents> result = _service.LoadDatabaseAsync("SourceDb", CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True);
            Assert.That(_browser.ConnectionStrings.Single(), Does.Contain("Initial Catalog=SourceDb").And.Contain("SQL01"));
        }

        [Test]
        public void A_missing_object_asks_for_a_refresh()
        {
            OperationResult<ExplorerObjectDetails> result = _service.LoadObjectAsync("SourceDb", new ExplorerObject { ObjectId = 999, Schema = "dbo", Name = "Gone", Kind = ExplorerObjectKind.View },
                CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Message, Does.Contain("no longer exists").And.Contain("Refresh"));
        }

        [Test]
        public void Table_info_chooses_the_primary_key_and_lists_edit_notes()
        {
            ExplorerTableInfo table = Load();

            Assert.That(table.KeyColumns.Select(c => c.Name), Is.EqualTo(new[] { "CustomerId" }));
            Assert.That(table.KeyDescription, Does.StartWith("Primary key"));
            Assert.That(table.RowVersionColumn.Name, Is.EqualTo("RowVer"));
            Assert.That(table.CanEdit, Is.True);
            Assert.That(table.EditNotes, Has.Some.Contains("trigger"));
            Assert.That(table.EditNotes, Has.Some.Contains("ON DELETE CASCADE"));
            Assert.That(table.Definition, Is.Not.Null);
        }

        [Test]
        public void A_unique_key_identifies_rows_when_there_is_no_primary_key()
        {
            ExplorerTableInfo table = Load(table: "Tags");

            Assert.That(table.KeyColumns.Select(c => c.Name), Is.EqualTo(new[] { "Code" }));
            Assert.That(table.KeyDescription, Does.StartWith("Unique key"));
            Assert.That(table.CanEdit, Is.True);
            Assert.That(table.EditNotes, Has.Some.Contains("No rowversion column"));
        }

        [Test]
        public void A_table_without_keys_is_read_only()
        {
            ExplorerTableInfo table = Load(table: "Heap");

            Assert.That(table.CanViewData, Is.True);
            Assert.That(table.CanEdit, Is.False);
            Assert.That(table.EditRefusal, Does.Contain("no primary key or unique key"));
        }

        [Test]
        public void System_database_tables_show_structure_only()
        {
            ExplorerTableInfo table = Load("master");

            Assert.That(table.CanViewData, Is.False);
            Assert.That(table.CanEdit, Is.False);
            OperationResult<TableDataPage> page = Read(new TableDataRequest { Table = table });
            Assert.That(page.Succeeded, Is.False);
            Assert.That(page.Message, Does.Contain("system database"));
            Assert.That(_pages.Queries, Is.Empty);
        }

        // ------------------------------------------------------------------ data pages

        [Test]
        public void Viewers_see_structure_but_not_rows()
        {
            ExplorerTableInfo table = Load();
            _authorization.Role = AppRole.Viewer;

            OperationResult<TableDataPage> page = Read(new TableDataRequest { Table = table });

            Assert.That(page.Succeeded, Is.False);
            Assert.That(page.Message, Does.Contain("view table data"));
            Assert.That(_service.CanViewData, Is.False);
            Assert.That(_pages.Queries, Is.Empty);
        }

        [Test]
        public void A_page_passes_typed_filters_search_sort_key_and_paging_without_logging_values()
        {
            ExplorerTableInfo table = Load();
            OperationResult<TableDataPage> page = Read(new TableDataRequest
            {
                Table = table,
                SearchText = Secret,
                Filters = { new ExportFilter { Column = "Balance", Operator = ExportFilterOperator.GreaterThan, Value = "12.5" } },
                Sort = { new ExportSort { Column = "Name", Descending = true } },
                Offset = 200,
                PageSize = 100
            });

            Assert.That(page.Succeeded, Is.True, page.Message);
            TablePageQuery query = _pages.Queries.Single();
            Assert.That(query.SearchText, Is.EqualTo(Secret));
            Assert.That(query.Conditions.Single().Value, Is.EqualTo(12.5m));
            Assert.That(query.Order.Single().Column.Name, Is.EqualTo("Name"));
            Assert.That(query.KeyColumns.Single().Name, Is.EqualTo("CustomerId"));
            Assert.That(query.Offset, Is.EqualTo(200));
            Assert.That(query.PageSize, Is.EqualTo(100));
            Assert.That(_pages.ConnectionStrings.Single(), Does.Contain("Initial Catalog=SourceDb"));
            Assert.That(_logger.Messages, Has.Some.Contains("Balance"));
            Assert.That(string.Join("\n", _logger.Messages), Does.Not.Contain(Secret).And.Not.Contain("12.5"));
        }

        [Test]
        public void An_invalid_filter_is_reported_without_reading()
        {
            ExplorerTableInfo table = Load();
            OperationResult<TableDataPage> page = Read(new TableDataRequest
            {
                Table = table,
                Filters = { new ExportFilter { Column = "Balance", Operator = ExportFilterOperator.EqualTo, Value = "abc" } }
            });

            Assert.That(page.Succeeded, Is.False);
            Assert.That(page.Message, Does.Contain("filter 1 (Balance)").And.Not.Contain("dbo.Customers: "));
            Assert.That(_pages.Queries, Is.Empty);
        }

        [Test]
        public void Production_rows_need_the_dba_role_and_are_audited_once()
        {
            ExplorerTableInfo table = Load("SalesProd");
            Assert.That(table.IsProduction, Is.True);

            OperationResult<TableDataPage> refused = Read(new TableDataRequest { Table = table });
            Assert.That(refused.Succeeded, Is.False);
            Assert.That(refused.Message, Does.Contain("DBA"));

            UseProduction();
            Assert.That(Read(new TableDataRequest { Table = table }).Succeeded, Is.True);
            Assert.That(Read(new TableDataRequest { Table = table, Offset = 200 }).Succeeded, Is.True);
            Assert.That(_audit.Entries.Count(e => e.Contains("ViewTableData")), Is.EqualTo(1));
            Assert.That(_audit.Entries.Single(e => e.Contains("ViewTableData")), Does.Contain("SalesProd").And.Contain("dbo.Customers"));
        }

        [Test]
        public void Read_errors_hide_row_values()
        {
            ExplorerTableInfo table = Load();
            _pages.Failure = new InvalidOperationException("Conversion failed when converting the nvarchar value '" + Secret + "' to data type int.");

            OperationResult<TableDataPage> page = Read(new TableDataRequest { Table = table });

            Assert.That(page.Succeeded, Is.False);
            Assert.That(page.Message, Does.Not.Contain(Secret));
            Assert.That(string.Join("\n", _logger.Messages), Does.Not.Contain(Secret));
        }

        // ------------------------------------------------------------------ cells

        [Test]
        public void Cell_values_are_validated_for_the_column_type()
        {
            ExplorerTableInfo table = Load();
            TableColumnInfo balance = table.Table.Find("Balance");
            TableColumnInfo email = table.Table.Find("Email");
            TableColumnInfo name = table.Table.Find("Name");

            Assert.That(_service.ValidateCell(balance, "12.34").Value, Is.EqualTo(12.34m));
            Assert.That(_service.ValidateCell(balance, "abc").Error, Does.Contain("Balance"));
            Assert.That(_service.ValidateCell(balance, "1234567890123").Error, Does.Contain("digits"));
            Assert.That(_service.ValidateCell(balance, string.Empty).Error, Does.Contain("Enter a value"));
            Assert.That(_service.ValidateCell(balance, null).Error, Does.Contain("does not allow NULL"));
            Assert.That(_service.ValidateCell(email, null).IsValid, Is.True);
            Assert.That(_service.ValidateCell(email, null).Value, Is.Null);
            Assert.That(_service.ValidateCell(name, string.Empty).Value, Is.EqualTo(string.Empty), "empty text is not NULL");
            Assert.That(_service.ValidateCell(name, "  padded ").Value, Is.EqualTo("  padded "), "text is kept exactly");
            Assert.That(_service.ValidateCell(name, new string('x', 101)).Error, Does.Contain("101"));
        }

        [Test]
        public void Cell_text_round_trips_through_validation()
        {
            var columns = new[]
            {
                new TableColumnInfo { Name = "D", TypeName = "datetime2", Scale = 7 },
                new TableColumnInfo { Name = "T", TypeName = "datetime", Scale = 3 },
                new TableColumnInfo { Name = "O", TypeName = "datetimeoffset", Scale = 7 },
                new TableColumnInfo { Name = "B", TypeName = "varbinary", MaxLength = 10 },
                new TableColumnInfo { Name = "G", TypeName = "uniqueidentifier" },
                new TableColumnInfo { Name = "F", TypeName = "float" },
                new TableColumnInfo { Name = "X", TypeName = "bit" },
                new TableColumnInfo { Name = "M", TypeName = "time", Scale = 7 }
            };
            var values = new object[]
            {
                new DateTime(2026, 3, 4, 5, 6, 7).AddTicks(1234567), new DateTime(2026, 3, 4, 5, 6, 7, 123), new DateTimeOffset(2026, 3, 4, 5, 6, 7, TimeSpan.FromHours(2)),
                new byte[] { 1, 2, 255 }, Guid.Parse("b9a5c7f4-1d1e-4c2a-9a63-0f3f0f6c9e11"), 0.1 + 0.2, true, new TimeSpan(0, 13, 45, 1, 500)
            };
            for (int i = 0; i < columns.Length; i++)
            {
                string text = _service.CellText(values[i], columns[i]);
                CellValidation check = _service.ValidateCell(columns[i], text);
                Assert.That(check.IsValid, Is.True, columns[i].Name + ": " + text + " -> " + check.Error);
                Assert.That(check.Value, Is.EqualTo(values[i]), columns[i].Name + ": " + text);
            }

            Assert.That(_service.CellText(null, columns[0]), Is.Null);
        }

        [Test]
        public void Read_only_cells_give_a_reason()
        {
            ExplorerTableInfo table = Load();
            Assert.That(_service.ReadOnlyReason(table, table.Table.Find("CustomerId"), false, false), Does.Contain("Identity"));
            Assert.That(_service.ReadOnlyReason(table, table.Table.Find("CustomerId"), true, false), Does.Contain("generates"));
            Assert.That(_service.ReadOnlyReason(table, table.Table.Find("RowVer"), false, false), Does.Contain("rowversion"));
            Assert.That(_service.ReadOnlyReason(table, table.Table.Find("NameLength"), false, false), Does.Contain("Computed"));
            Assert.That(_service.ReadOnlyReason(table, table.Table.Find("Name"), false, true), Does.Contain("4,000"));
            Assert.That(_service.ReadOnlyReason(table, table.Table.Find("Name"), false, false), Is.Null);
            Assert.That(_service.ReadOnlyReason(table, new TableColumnInfo { Name = "P", TypeName = "geography" }, false, false), Does.Contain("Query Editor"));
            Assert.That(_service.ReadOnlyReason(Load(table: "Heap"), new TableColumnInfo { Name = "A", TypeName = "int" }, false, false), Does.Contain("no primary key"));
        }

        // ------------------------------------------------------------------ plan

        [Test]
        public void An_update_matches_on_the_key_and_the_rowversion()
        {
            ExplorerTableInfo table = Load();
            TableSavePlan plan = Plan(table, Update(0, 1, "Anna"));

            Assert.That(plan.CanSave, Is.True, string.Join(" | ", plan.BlockingErrors));
            TableRowChange change = plan.Changes.Single();
            Assert.That(change.Kind, Is.EqualTo(TableRowChangeKind.Update));
            Assert.That(change.Values.Select(v => v.Column.Name), Is.EqualTo(new[] { "Name" }));
            Assert.That(change.Match.Select(m => m.Column.Name), Is.EqualTo(new[] { "CustomerId", "RowVer" }));
            Assert.That(change.Match[0].Value, Is.EqualTo(1));
            Assert.That(plan.MatchDescription, Is.EqualTo("PrimaryKey+RowVersion"));
            Assert.That(plan.NeedsConfirmation, Is.False, "one changed row on a test database is saved without a question");
            Assert.That(plan.ConfirmationText, Is.Null);
            Assert.That(plan.Summary.First(), Does.Contain("Change 1 row").And.Contain("Name"));
        }

        [Test]
        public void Without_a_rowversion_updates_check_the_original_values_of_changed_columns()
        {
            ExplorerTableInfo table = Load(table: "Tags");
            var edit = new TableRowEdit
            {
                Kind = TableRowEditKind.Update,
                RowNumber = 4,
                OriginalValues = new object[] { "AAAAA", null },
                Values = new object[] { "AAAAA", "first" },
                Changed = new[] { false, true }
            };

            TableSavePlan plan = Plan(table, edit);

            Assert.That(plan.CanSave, Is.True, string.Join(" | ", plan.BlockingErrors));
            TableRowChange change = plan.Changes.Single();
            Assert.That(change.Match.Select(m => m.Column.Name), Is.EqualTo(new[] { "Code", "Label" }));
            Assert.That(change.Match[1].Value, Is.Null, "a NULL original value is matched with IS NULL");
            Assert.That(plan.MatchDescription, Is.EqualTo("UniqueKey+OriginalValues"));
        }

        [Test]
        public void Deletes_without_a_rowversion_check_every_comparable_value()
        {
            ExplorerTableInfo table = Load(table: "Tags");
            TableSavePlan plan = Plan(table, new TableRowEdit { Kind = TableRowEditKind.Delete, RowNumber = 1, OriginalValues = new object[] { "AAAAA", "x" } });

            Assert.That(plan.Changes.Single().Match.Select(m => m.Column.Name), Is.EqualTo(new[] { "Code", "Label" }));
            Assert.That(plan.NeedsConfirmation, Is.True, "deleting always asks");
        }

        [Test]
        public void Inserts_leave_out_generated_columns_and_need_required_values()
        {
            ExplorerTableInfo table = Load();
            var missing = new TableRowEdit { Kind = TableRowEditKind.Insert, RowNumber = 3, Values = new object[6], Changed = new bool[6] };
            TableSavePlan refused = Plan(table, missing);
            Assert.That(refused.CanSave, Is.False);
            Assert.That(refused.BlockingErrors.Single(), Does.Contain("Row 3").And.Contain("Name"));

            var insert = new TableRowEdit
            {
                Kind = TableRowEditKind.Insert,
                RowNumber = 3,
                Values = new object[] { null, "New", null, null, null, null },
                Changed = new[] { false, true, true, false, false, false }
            };
            TableSavePlan plan = Plan(table, insert);
            Assert.That(plan.CanSave, Is.True, string.Join(" | ", plan.BlockingErrors));
            Assert.That(plan.Changes.Single().Values.Select(v => v.Column.Name), Is.EqualTo(new[] { "Name", "Email" }));
            Assert.That(plan.Changes.Single().Match, Is.Empty);
        }

        [Test]
        public void Invalid_edits_block_saving_with_row_and_column_but_no_values()
        {
            ExplorerTableInfo table = Load();
            TableRowEdit identity = Update(0, 0, 5);
            TableRowEdit nullName = Update(1, 1, null);
            TableRowEdit tooLong = Update(0, 2, Secret + new string('x', 300));

            TableSavePlan plan = Plan(table, identity, nullName, tooLong);

            Assert.That(plan.CanSave, Is.False);
            Assert.That(plan.BlockingErrors, Has.Some.Contains("Row 1: CustomerId").And.Some.Contains("Identity"));
            Assert.That(plan.BlockingErrors, Has.Some.Contains("Row 2: Name does not allow NULL"));
            Assert.That(plan.BlockingErrors, Has.Some.Contains("Row 1: Email"));
            Assert.That(string.Join("\n", plan.BlockingErrors), Does.Not.Contain(Secret));
            Assert.That(Save(plan).Status, Is.EqualTo(TableSaveStatus.Refused));
            Assert.That(_editor.Plans, Is.Empty);
        }

        [Test]
        public void A_truncated_key_value_cannot_identify_the_row()
        {
            ExplorerTableInfo table = Load(table: "Tags");
            TableSavePlan plan = Plan(table, new TableRowEdit { Kind = TableRowEditKind.Delete, RowNumber = 2, OriginalValues = new object[] { "AAAAA", "x" }, OriginalTruncated = new[] { true, false } });

            Assert.That(plan.BlockingErrors.Single(), Does.Contain("cannot be identified"));
        }

        [Test]
        public void Unchanged_rows_are_not_saved()
        {
            ExplorerTableInfo table = Load();
            TableRowEdit edit = Update(0, 1, "Ann");
            edit.Changed = new bool[6];

            TableSavePlan plan = Plan(table, edit);

            Assert.That(plan.Total, Is.EqualTo(0));
            Assert.That(plan.BlockingErrors.Single(), Does.Contain("no changes"));
        }

        [Test]
        public void Read_only_tables_and_viewers_cannot_plan_changes()
        {
            Assert.That(Plan(Load(table: "Heap"), new TableRowEdit { Kind = TableRowEditKind.Delete, RowNumber = 1, OriginalValues = new object[] { 1 } }).BlockingErrors.Single(),
                Does.Contain("no primary key"));
            ExplorerTableInfo table = Load();
            _authorization.Role = AppRole.Viewer;
            Assert.That(Plan(table, Update(0, 1, "x")).BlockingErrors.Single(), Does.Contain("view table data"));
        }

        [Test]
        public void Production_changes_need_dba_policy_confirmation_and_backup()
        {
            ExplorerTableInfo table = Load("SalesProd");
            Assert.That(Plan(table, Update(0, 1, "x")).BlockingErrors.Single(), Does.Contain("DBA"));

            UseProduction();
            _authorization.CurrentPolicy = new SecurityPolicy { AllowProductionScriptExecution = false };
            Assert.That(Plan(table, Update(0, 1, "x")).BlockingErrors.Single(), Does.Contain("security policy"));

            _authorization.CurrentPolicy = new SecurityPolicy { AllowProductionScriptExecution = true, RequireBackupBeforeProductionExecution = true };
            TableSavePlan plan = Plan(table, Update(0, 1, "x"));
            Assert.That(plan.CanSave, Is.True, string.Join(" | ", plan.BlockingErrors));
            Assert.That(plan.NeedsConfirmation, Is.True);
            Assert.That(plan.ConfirmationText, Is.EqualTo("SalesProd"));
            Assert.That(plan.BackupRequired, Is.True);
            Assert.That(plan.BackupFolder, Is.EqualTo(@"D:\Backup"));

            TableSaveResult wrong = Save(plan, "salesprod ");
            Assert.That(wrong.Status, Is.EqualTo(TableSaveStatus.Refused));
            Assert.That(wrong.Message, Does.Contain("Type the database name"));
            Assert.That(_backup.BackedUp, Is.Empty);

            TableSaveResult saved = Save(plan, "SalesProd");
            Assert.That(saved.Succeeded, Is.True, saved.Message);
            Assert.That(_backup.BackedUp.Single(), Is.EqualTo("SalesProd"));
            Assert.That(_history.Completed.Single().IsProduction, Is.True);
            Assert.That(_history.Completed.Single().Details, Does.Contain("Backup=yes"));
        }

        [Test]
        public void A_failed_backup_saves_nothing()
        {
            ExplorerTableInfo table = Load("SalesProd");
            UseProduction();
            _authorization.CurrentPolicy = new SecurityPolicy { AllowProductionScriptExecution = true, RequireBackupBeforeProductionExecution = true };
            _backup.Status = BackupStatus.Failed;

            TableSaveResult result = Save(Plan(table, Update(0, 1, "x")), "SalesProd");

            Assert.That(result.Status, Is.EqualTo(TableSaveStatus.Refused));
            Assert.That(result.Message, Does.Contain("Nothing was saved").And.Contain("backup"));
            Assert.That(_editor.Plans, Is.Empty);
        }

        [Test]
        public void Without_a_backup_folder_production_changes_are_blocked()
        {
            ExplorerTableInfo table = Load("SalesProd");
            UseProduction();
            _authorization.CurrentPolicy = new SecurityPolicy { AllowProductionScriptExecution = true, RequireBackupBeforeProductionExecution = true };
            _backup.Folder = null;

            TableSavePlan plan = Plan(table, Update(0, 1, "x"));

            Assert.That(plan.CanSave, Is.False);
            Assert.That(plan.BlockingErrors.Single(), Does.Contain("no backup folder"));
        }

        // ------------------------------------------------------------------ save

        [Test]
        public void Saving_records_history_and_audit_with_counts_and_column_names_only()
        {
            ExplorerTableInfo table = Load();
            TableRowEdit change = Update(0, 1, Secret);
            var delete = new TableRowEdit { Kind = TableRowEditKind.Delete, RowNumber = 2, OriginalValues = _pages.Rows[1].ToArray() };
            TableSavePlan plan = Plan(table, change, delete);
            Assert.That(plan.NeedsConfirmation, Is.True);

            TableSaveResult result = Save(plan);

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(result.Updated, Is.EqualTo(1));
            Assert.That(result.Deleted, Is.EqualTo(1));
            Assert.That(result.Message, Does.Contain("1 row changed, 1 row deleted"));
            Assert.That(_editor.ConnectionStrings.Single(), Does.Contain("Initial Catalog=SourceDb"));
            DataOperationRecord record = _history.Completed.Single();
            Assert.That(record.OperationType, Is.EqualTo(DataOperationTypes.TableEdit));
            Assert.That(record.ObjectName, Is.EqualTo("dbo.Customers"));
            Assert.That(record.Status, Is.EqualTo(DataOperationStatus.Succeeded));
            Assert.That(record.RowsUpdated, Is.EqualTo(1));
            Assert.That(record.RowsDeleted, Is.EqualTo(1));
            Assert.That(record.RowsAffected, Is.EqualTo(2));
            Assert.That(record.Details, Does.Contain("Columns=Name"));
            string everything = record.Details + record.StatusMessage + string.Join("\n", _audit.Entries) + string.Join("\n", _logger.Messages);
            Assert.That(everything, Does.Not.Contain(Secret).And.Not.Contain("ann@example.test"));
            Assert.That(_audit.Entries, Has.Some.Contains("EditTableData/Success"));
        }

        [Test]
        public void A_conflict_saves_nothing_and_names_the_row()
        {
            ExplorerTableInfo table = Load();
            _editor.Behavior = plan => new TableEditOutcome { Conflict = true, ConflictRows = 0, FailedChange = plan.Changes.Last() };

            TableSaveResult result = Save(Plan(table, Update(0, 1, "x"), Update(1, 1, "y")));

            Assert.That(result.Status, Is.EqualTo(TableSaveStatus.Conflict));
            Assert.That(result.FailedRowNumber, Is.EqualTo(2));
            Assert.That(result.Message, Does.Contain("Row 2 was changed or deleted by someone else").And.Contain("Nothing was saved"));
            Assert.That(_history.Completed.Single().Status, Is.EqualTo(DataOperationStatus.Failed));
            Assert.That(_audit.Entries, Has.Some.Contains("EditTableData/Failure"));
        }

        [Test]
        public void Sql_errors_are_redacted_and_explained()
        {
            ExplorerTableInfo table = Load();
            _editor.Behavior = plan => new TableEditOutcome
            {
                SqlErrorNumber = 2627,
                ErrorMessage = "Violation of UNIQUE KEY constraint 'UQ_Email'. Cannot insert duplicate key in object 'dbo.Customers'. The duplicate key value is (" + Secret + ").",
                FailedChange = plan.Changes.First()
            };

            TableSaveResult result = Save(Plan(table, Update(0, 2, "b@example.test")));

            Assert.That(result.Status, Is.EqualTo(TableSaveStatus.Failed));
            Assert.That(result.ErrorNumber, Is.EqualTo(2627));
            Assert.That(result.Message, Does.Contain("Row 1 failed (Msg 2627)").And.Contain("Another row already has this key value").And.Not.Contain(Secret));
            Assert.That(_history.Completed.Single().ErrorMessage, Does.Not.Contain(Secret));
            Assert.That(string.Join("\n", _audit.Entries) + string.Join("\n", _logger.Messages), Does.Not.Contain(Secret));
        }

        [Test]
        public void Saving_rechecks_the_role()
        {
            ExplorerTableInfo table = Load();
            TableSavePlan plan = Plan(table, Update(0, 1, "x"));
            _authorization.Role = AppRole.Viewer;

            TableSaveResult result = Save(plan);

            Assert.That(result.Status, Is.EqualTo(TableSaveStatus.Refused));
            Assert.That(_editor.Plans, Is.Empty);
        }

        [Test]
        public void Without_an_application_database_the_save_still_runs_and_says_it_is_not_recorded()
        {
            _appDatabase.IsConfigured = false;
            ExplorerTableInfo table = Load();

            TableSaveResult result = Save(Plan(table, Update(0, 1, "x")));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.HistoryError, Does.Contain("not recorded"));
            Assert.That(_history.Started, Is.Empty);
        }

        // ------------------------------------------------------------------ export, copy, script

        [Test]
        public void Selected_rows_are_exported_and_recorded_with_a_hash()
        {
            ExplorerTableInfo table = Load();
            string path = Path.Combine(_folder, "selected.csv");

            OperationResult<TableRowsExportResult> result = _service.ExportRowsAsync(new TableRowsExportRequest
            {
                Table = table,
                Columns = { "CustomerId", "Name" },
                Rows = { new object[] { 1, "Ann" }, new object[] { 2, null } },
                FilePath = path,
                Options = new ExportFileOptions { Format = ExportFileFormat.Csv }
            }, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.True, result.Message);
            Assert.That(File.ReadAllText(path), Does.Contain("CustomerId,Name").And.Contain("1,Ann"));
            Assert.That(File.Exists(path + ".partial"), Is.False);
            DataOperationRecord record = _history.Completed.Single();
            Assert.That(record.OperationType, Is.EqualTo(DataOperationTypes.Export));
            Assert.That(record.Mode, Is.EqualTo("SelectedRows"));
            Assert.That(record.SourceName, Is.EqualTo("selected.csv"));
            Assert.That(record.FileSha256, Is.EqualTo(result.Value.Sha256).And.Length.EqualTo(64));
            Assert.That(record.RowsReturned, Is.EqualTo(2));
            Assert.That(_audit.Entries, Has.Some.Contains("ExportTableRows"));
        }

        [Test]
        public void Partly_loaded_values_are_not_exported()
        {
            ExplorerTableInfo table = Load();
            string path = Path.Combine(_folder, "cut.csv");

            OperationResult<TableRowsExportResult> result = _service.ExportRowsAsync(new TableRowsExportRequest
            {
                Table = table,
                Columns = { "Name" },
                Rows = { new object[] { "x" } },
                TruncatedCells = 1,
                FilePath = path,
                Options = new ExportFileOptions { Format = ExportFileFormat.Csv }
            }, CancellationToken.None).GetAwaiter().GetResult();

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Message, Does.Contain("Data Export"));
            Assert.That(File.Exists(path), Is.False);
        }

        [Test]
        public void Copy_text_is_tab_separated_with_exact_values()
        {
            ExplorerTableInfo table = Load();
            string text = _service.CopyText(table.Table.Columns.Take(4).ToArray(), new[] { new object[] { 1, "A\tB\r\nC", null, 10.5m } }, true);

            Assert.That(text, Is.EqualTo("CustomerId\tName\tEmail\tBalance\r\n1\tA B C\t\t10.5\r\n"));
        }

        [Test]
        public void The_query_editor_script_is_a_quoted_select_top_ordered_by_the_key()
        {
            ExplorerTableInfo table = Load();
            string script = _service.BuildSelectScript(table, 1000);

            Assert.That(script, Does.Contain("SELECT TOP (1000)").And.Contain("[CustomerId],").And.Contain("FROM [dbo].[Customers]").And.Contain("ORDER BY [CustomerId];"));
            Assert.That(_service.BuildSelectScript(table, int.MaxValue), Does.Contain("TOP (100000)"));
        }

        [Test]
        public void Permissions_for_the_explorer_follow_the_role_matrix()
        {
            Assert.That(RolePermissions.Has(AppRole.Viewer, AppPermission.BrowseDatabases), Is.True);
            Assert.That(RolePermissions.Has(AppRole.Viewer, AppPermission.ViewTableData), Is.False);
            Assert.That(RolePermissions.Has(AppRole.Developer, AppPermission.ViewTableData), Is.True);
            Assert.That(RolePermissions.Has(AppRole.Developer, AppPermission.EditTableData), Is.True);
            Assert.That(RolePermissions.Describe(AppPermission.EditTableData), Is.EqualTo("change table data"));
        }

        /// <summary>Keeps every rendered log message to check that no value is logged.</summary>
        private sealed class CapturingLogger : IAppLogger
        {
            private readonly List<string> _messages = new List<string>();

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
