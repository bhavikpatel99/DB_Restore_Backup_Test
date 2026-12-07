using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Constants;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.BackupRestore;
using DatabaseBackupRestoreTool.Data.Explorer;
using DatabaseBackupRestoreTool.Data.Export;
using DatabaseBackupRestoreTool.Data.Import;
using DatabaseBackupRestoreTool.Data.Repositories;
using DatabaseBackupRestoreTool.Data.Schema;
using DatabaseBackupRestoreTool.Data.SqlServer;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>
    /// The Database Explorer. Rules:
    /// <list type="bullet">
    /// <item>Only the active connection's server, through the connection manager's connection string.</item>
    /// <item>Structure (catalog views): BrowseDatabases (Viewer). Rows: ViewTableData (Developer); production databases
    /// also need the DBA role. System databases and the tool's own database: structure only.</item>
    /// <item>Rows are read a page at a time (OFFSET/FETCH) with large values cut at 4,000 characters; never a whole table.</item>
    /// <item>Edits: EditTableData; production follows the script-execution policy, needs the database name typed and the
    /// backup the policy requires. Every change is validated first and saved in one transaction with parameterized
    /// INSERT/UPDATE/DELETE that must each touch exactly one row, matched by key plus rowversion or original values.</item>
    /// <item>Logs, audit entries and the history hold table and column names and counts, never row values, search text or
    /// filter values.</item>
    /// </list>
    /// </summary>
    public sealed class DatabaseExplorerService : IDatabaseExplorerService
    {
        public const string NotConnected = "No database connection is active. Connect to the server in Database Connections first.";

        /// <summary>The longest SELECT TOP the Query Editor hand-off writes.</summary>
        public const int MaxScriptRows = 100000;

        private static readonly HashSet<string> NotEditableTypes = new HashSet<string>(StringComparer.Ordinal)
        {
            "text", "ntext", "image", "sql_variant", "hierarchyid", "geography", "geometry"
        };

        private readonly IActiveConnectionContext _activeConnection;
        private readonly ISqlBackupOperations _serverOperations;
        private readonly ISqlDatabaseBrowser _browser;
        private readonly ISqlTableImporter _tables;
        private readonly ITableDefinitionReader _definitions;
        private readonly ISqlTablePageReader _pages;
        private readonly ISqlTableEditor _editor;
        private readonly IExportWriterFactory _writers;
        private readonly IDataOperationRepository _history;
        private readonly IAppDatabaseConnectionFactory _appDatabase;
        private readonly IProductionDetector _productionDetector;
        private readonly IAuthorizationService _authorization;
        private readonly IAuditService _audit;
        private readonly ICurrentUserService _currentUser;
        private readonly IClock _clock;
        private readonly IAppLogger _logger;
        private readonly IBackupService _backup;
        private readonly string _appVersion;
        private readonly DateTime? _instanceStartedUtc;
        private readonly ImportValueConverter _converter = new ImportValueConverter(new ImportFileOptions { CultureName = string.Empty, TrimValues = false, EmptyTextIsNull = false });
        private readonly HashSet<string> _auditedViews = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private int _saving;

        public DatabaseExplorerService(
            IActiveConnectionContext activeConnection,
            ISqlBackupOperations serverOperations,
            ISqlDatabaseBrowser browser,
            ISqlTableImporter tables,
            ITableDefinitionReader definitions,
            ISqlTablePageReader pages,
            ISqlTableEditor editor,
            IExportWriterFactory writers,
            IDataOperationRepository history,
            IAppDatabaseConnectionFactory appDatabase,
            IProductionDetector productionDetector,
            IAuthorizationService authorization,
            IAuditService audit,
            ICurrentUserService currentUser,
            IClock clock,
            IAppLogger logger,
            AppRuntimeInfo runtime = null,
            IBackupService backup = null)
        {
            _activeConnection = Guard.NotNull(activeConnection, nameof(activeConnection));
            _serverOperations = Guard.NotNull(serverOperations, nameof(serverOperations));
            _browser = Guard.NotNull(browser, nameof(browser));
            _tables = Guard.NotNull(tables, nameof(tables));
            _definitions = Guard.NotNull(definitions, nameof(definitions));
            _pages = Guard.NotNull(pages, nameof(pages));
            _editor = Guard.NotNull(editor, nameof(editor));
            _writers = Guard.NotNull(writers, nameof(writers));
            _history = Guard.NotNull(history, nameof(history));
            _appDatabase = Guard.NotNull(appDatabase, nameof(appDatabase));
            _productionDetector = Guard.NotNull(productionDetector, nameof(productionDetector));
            _authorization = Guard.NotNull(authorization, nameof(authorization));
            _audit = Guard.NotNull(audit, nameof(audit));
            _currentUser = Guard.NotNull(currentUser, nameof(currentUser));
            _clock = Guard.NotNull(clock, nameof(clock));
            _logger = Guard.NotNull(logger, nameof(logger)).ForContext<DatabaseExplorerService>();
            _backup = backup;
            _appVersion = runtime == null ? null : runtime.Version;
            _instanceStartedUtc = runtime == null ? (DateTime?)null : runtime.StartedUtc;
        }

        public bool CanViewData => _authorization.Has(AppPermission.ViewTableData);

        public bool CanEditData => _authorization.Has(AppPermission.EditTableData);

        // ------------------------------------------------------------------ structure

        public async Task<OperationResult<ExplorerServer>> LoadServerAsync(CancellationToken cancellationToken)
        {
            ActiveConnection connection = _activeConnection.Current;
            if (connection == null)
            {
                return OperationResult<ExplorerServer>.Failure(NotConnected);
            }

            string refusal = await _authorization.AuthorizeAsync(AppPermission.BrowseDatabases, ServerNameOf(connection), cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult<ExplorerServer>.Failure(refusal);
            }

            try
            {
                string connectionString = _activeConnection.BuildConnectionString(ConnectionPurpose.Work);
                IReadOnlyList<BackupDatabaseItem> databases = await _serverOperations.ListDatabasesAsync(connectionString, cancellationToken).ConfigureAwait(false);
                return OperationResult<ExplorerServer>.Success(new ExplorerServer
                {
                    ServerName = ServerNameOf(connection),
                    ProfileName = connection.ProfileName,
                    ConnectedDatabase = connection.DatabaseName,
                    ProductVersion = connection.ServerInfo == null ? null : connection.ServerInfo.ProductVersion,
                    Databases = databases
                        .Select(d => Describe(connection, d))
                        .OrderBy(d => d.IsSystem)
                        .ThenBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
                        .ToArray()
                });
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Listing the databases for the explorer failed");
                return OperationResult<ExplorerServer>.Failure("The server could not be queried: " + FirstLine(ex.Message));
            }
        }

        private ExplorerDatabaseItem Describe(ActiveConnection connection, BackupDatabaseItem database)
        {
            bool system = database.IsSystem || RestorePathRules.IsSystemDatabase(database.Name);
            bool tool = IsToolDatabase(database.Name);
            return new ExplorerDatabaseItem
            {
                Name = database.Name,
                State = database.State,
                IsSystem = system,
                IsToolDatabase = tool,
                IsProduction = _productionDetector.AssessDatabase(connection.Settings, database.Name).IsProduction,
                DataRefusal = DataRefusalFor(database.Name),
                EditRefusal = EditRefusalFor(database.Name)
            };
        }

        public async Task<OperationResult<DatabaseContents>> LoadDatabaseAsync(string databaseName, CancellationToken cancellationToken)
        {
            string refusal = await CheckBrowseAsync(databaseName, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult<DatabaseContents>.Failure(refusal);
            }

            try
            {
                DatabaseContents contents = await _browser.ReadContentsAsync(ConnectionStringFor(databaseName), cancellationToken).ConfigureAwait(false);
                _logger.Debug("Explorer: {Count} objects of {Database} listed", contents.Objects.Count, databaseName);
                return OperationResult<DatabaseContents>.Success(contents, contents.Truncated
                    ? "The database has more than " + DatabaseContents.MaxObjects.ToString("N0", CultureInfo.InvariantCulture) + " objects; only the first are listed. Use the filter box to find others."
                    : null);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Reading the objects of {Database} failed", databaseName);
                return OperationResult<DatabaseContents>.Failure("The objects of " + databaseName + " could not be read: " + FirstLine(ex.Message));
            }
        }

        public async Task<OperationResult<ExplorerObjectDetails>> LoadObjectAsync(string databaseName, ExplorerObject obj, CancellationToken cancellationToken)
        {
            if (obj == null)
            {
                return OperationResult<ExplorerObjectDetails>.Failure("Select an object.");
            }

            string refusal = await CheckBrowseAsync(databaseName, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult<ExplorerObjectDetails>.Failure(refusal);
            }

            try
            {
                ExplorerObjectDetails details = await _browser.ReadObjectAsync(ConnectionStringFor(databaseName), obj.Kind, obj.ObjectId, cancellationToken).ConfigureAwait(false);
                return details == null
                    ? OperationResult<ExplorerObjectDetails>.Failure(obj.FullName + " no longer exists in " + databaseName + ". Refresh the tree.")
                    : OperationResult<ExplorerObjectDetails>.Success(details);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Reading {Object} of {Database} failed", obj.FullName, databaseName);
                return OperationResult<ExplorerObjectDetails>.Failure(obj.FullName + " could not be read: " + FirstLine(ex.Message));
            }
        }

        public async Task<OperationResult<ExplorerTableInfo>> LoadTableAsync(string databaseName, string schema, string table, CancellationToken cancellationToken)
        {
            string refusal = await CheckBrowseAsync(databaseName, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult<ExplorerTableInfo>.Failure(refusal);
            }

            if (string.IsNullOrWhiteSpace(schema) || string.IsNullOrWhiteSpace(table))
            {
                return OperationResult<ExplorerTableInfo>.Failure("Select a table.");
            }

            string connectionString = ConnectionStringFor(databaseName);
            TableSchemaInfo info;
            try
            {
                info = await _tables.GetTableAsync(connectionString, schema, table, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Reading the table {Schema}.{Table} of {Database} failed", schema, table, databaseName);
                return OperationResult<ExplorerTableInfo>.Failure("The table could not be read: " + FirstLine(ex.Message));
            }

            if (info == null)
            {
                return OperationResult<ExplorerTableInfo>.Failure("The table " + schema + "." + table + " no longer exists in " + databaseName + " or is not visible to this login. Refresh the tree.");
            }

            var result = new ExplorerTableInfo
            {
                ServerName = ServerNameOf(_activeConnection.Current),
                DatabaseName = databaseName,
                IsProduction = IsProduction(databaseName),
                Table = info
            };
            var notes = new List<string>();
            try
            {
                result.Definition = await _definitions.ReadAsync(connectionString, schema, table, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Reading the indexes and constraints of {Schema}.{Table} failed", schema, table);
                notes.Add("Indexes and constraints could not be read: " + FirstLine(ex.Message));
            }

            try
            {
                result.Details = await _browser.ReadObjectAsync(connectionString, ExplorerObjectKind.Table, info.ObjectId, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Reading the properties of {Schema}.{Table} failed", schema, table);
                notes.Add("Properties and dependencies could not be read: " + FirstLine(ex.Message));
            }

            ChooseKey(result);
            result.RowVersionColumn = info.Columns.FirstOrDefault(c => c.IsRowVersion);
            result.DataRefusal = DataRefusalFor(databaseName);
            result.EditRefusal = EditRefusalFor(databaseName) ?? TableEditRefusal(result);
            notes.InsertRange(0, EditNotes(result));
            result.EditNotes = notes;
            return OperationResult<ExplorerTableInfo>.Success(result);
        }

        /// <summary>The primary key, else the first unique key whose columns can all be compared.</summary>
        internal static void ChooseKey(ExplorerTableInfo table)
        {
            TableSchemaInfo info = table.Table;
            if (info.PrimaryKey.Count > 0)
            {
                table.KeyColumns = info.PrimaryKey;
                TableIndexDefinition pk = table.Definition == null ? null : table.Definition.PrimaryKey;
                table.KeyDescription = "Primary key " + (pk == null ? string.Empty : pk.Name + " ") + "(" + string.Join(", ", info.PrimaryKey.Select(c => c.Name)) + ")";
                return;
            }

            foreach (IReadOnlyList<string> key in info.UniqueKeys)
            {
                List<TableColumnInfo> columns = key.Select(info.Find).ToList();
                if (columns.Count > 0 && columns.All(c => c != null && ExportQueryBuilder.CanCompare(c)))
                {
                    table.KeyColumns = columns;
                    TableIndexDefinition index = table.Definition == null
                        ? null
                        : table.Definition.Indexes.FirstOrDefault(i => i.IsUnique && i.FilterDefinition == null
                                                                       && i.KeyColumns.Select(k => k.Name).SequenceEqual(key, StringComparer.OrdinalIgnoreCase));
                    table.KeyDescription = "Unique key " + (index == null ? string.Empty : index.Name + " ") + "(" + string.Join(", ", columns.Select(c => c.Name)) + ")";
                    return;
                }
            }

            table.KeyColumns = new TableColumnInfo[0];
            table.KeyDescription = null;
        }

        /// <summary>Why the rows of this table cannot be changed, or null.</summary>
        internal static string TableEditRefusal(ExplorerTableInfo table)
        {
            if (table.KeyColumns.Count == 0)
            {
                return "The table has no primary key or unique key, so a changed row cannot be identified safely. Edit it with an UPDATE in the Query Editor.";
            }

            if (IsHistoryTable(table))
            {
                return "This is the history table of a system-versioned (temporal) table; SQL Server maintains its rows.";
            }

            return null;
        }

        private static bool IsHistoryTable(ExplorerTableInfo table)
        {
            ExplorerProperty temporal = table.Details == null ? null : table.Details.Properties.FirstOrDefault(p => p.Name == "Temporal");
            return temporal != null && temporal.Value != null && temporal.Value.StartsWith("History", StringComparison.OrdinalIgnoreCase);
        }

        internal static IEnumerable<string> EditNotes(ExplorerTableInfo table)
        {
            TableSchemaInfo info = table.Table;
            if (info.TriggerCount > 0)
            {
                yield return info.TriggerCount.ToString(CultureInfo.InvariantCulture) + " enabled trigger(s) run when rows are inserted, changed or deleted.";
            }

            if (info.IsSystemVersioned)
            {
                yield return "System-versioned table: SQL Server keeps the previous versions of changed and deleted rows in its history table.";
            }

            if (table.Details != null)
            {
                foreach (ExplorerIncomingForeignKey fk in table.Details.IncomingForeignKeys.Where(f => !f.IsDisabled))
                {
                    if (fk.DeleteAction == "CASCADE")
                    {
                        yield return "Deleting a row also deletes its rows in " + fk.ReferencingSchema + "." + fk.ReferencingTable + " (" + fk.Name + ", ON DELETE CASCADE).";
                    }
                    else if (fk.DeleteAction == "SET_NULL" || fk.DeleteAction == "SET_DEFAULT")
                    {
                        yield return "Deleting a row changes " + fk.ReferencingSchema + "." + fk.ReferencingTable + " (" + fk.Name + ", ON DELETE " + fk.DeleteAction.Replace('_', ' ') + ").";
                    }
                }
            }

            if (table.RowVersionColumn == null && table.KeyColumns.Count > 0)
            {
                yield return "No rowversion column: changes are checked against the values as read, so a row changed by someone else is not overwritten.";
            }
        }

        // ------------------------------------------------------------------ data pages

        public async Task<OperationResult<TableDataPage>> ReadPageAsync(TableDataRequest request, CancellationToken cancellationToken)
        {
            if (request == null || request.Table == null || request.Table.Table == null)
            {
                return OperationResult<TableDataPage>.Failure("Select a table.");
            }

            ExplorerTableInfo table = request.Table;
            string refusal = await CheckViewAsync(table.DatabaseName, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult<TableDataPage>.Failure(refusal);
            }

            var problems = new List<string>();
            var notes = new List<string>();
            ExportQuery parsed = DataExportService.BuildQuery(table.Table, new ExportTableSelection
            {
                Schema = table.Table.Schema,
                Name = table.Table.Name,
                Filters = request.Filters ?? new List<ExportFilter>(),
                MatchAllFilters = request.MatchAllFilters,
                Sort = request.Sort ?? new List<ExportSort>()
            }, false, 0, problems, notes);
            if (problems.Count > 0)
            {
                return OperationResult<TableDataPage>.Failure(string.Join(Environment.NewLine, problems.Select(p => p.Substring(Math.Min(p.Length, table.Table.FullName.Length + 2)))));
            }

            var query = new TablePageQuery
            {
                Table = table.Table,
                Conditions = parsed.Conditions,
                MatchAllConditions = request.MatchAllFilters,
                SearchText = string.IsNullOrEmpty(request.SearchText) ? null : request.SearchText,
                Order = parsed.Order,
                KeyColumns = table.KeyColumns,
                Offset = Math.Max(0, request.Offset),
                PageSize = request.PageSize,
                CountRows = request.CountRows
            };
            try
            {
                TableDataPage page = await _pages.ReadPageAsync(ConnectionStringFor(table.DatabaseName), query, cancellationToken).ConfigureAwait(false);
                _logger.Information("Explorer: read {Rows} row(s) of {Database}.{Table} from row {Offset} (filters on {Columns}, search {Search}, sort {Sort}) in {Ms} ms",
                    page.Rows.Count, table.DatabaseName, table.FullName, page.Offset,
                    request.Filters == null || request.Filters.Count == 0 ? "none" : string.Join(",", request.Filters.Select(f => f.Column)),
                    string.IsNullOrEmpty(request.SearchText) ? "no" : "yes",
                    query.Order.Count == 0 ? "key" : string.Join(",", query.Order.Select(o => o.Column.Name + (o.Descending ? " desc" : string.Empty))),
                    (long)page.Elapsed.TotalMilliseconds);
                if (table.IsProduction)
                {
                    await AuditViewOnceAsync(table).ConfigureAwait(false);
                }

                return OperationResult<TableDataPage>.Success(page, notes.Count == 0 ? null : string.Join(" ", notes));
            }
            catch (OperationCanceledException)
            {
                return OperationResult<TableDataPage>.Failure("Cancelled.");
            }
            catch (SqlException ex) when (ex.Number == -2)
            {
                return OperationResult<TableDataPage>.Failure("Reading the page took too long (timeout). Narrow the search or filters, or sort by an indexed column.");
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException || ex is ArgumentException)
            {
                string message = DataValueRedactor.Redact(FirstLine(ex.Message));
                _logger.Warning("Explorer: reading {Database}.{Table} failed: {ErrorType}: {Error}", table.DatabaseName, table.FullName, ex.GetType().Name, message);
                return OperationResult<TableDataPage>.Failure("The rows could not be read: " + message);
            }
        }

        private async Task AuditViewOnceAsync(ExplorerTableInfo table)
        {
            string key = table.ServerName + "|" + table.DatabaseName + "|" + table.FullName;
            lock (_auditedViews)
            {
                if (!_auditedViews.Add(key))
                {
                    return;
                }
            }

            await _audit.RecordAsync(AuditCategories.DatabaseExplorer, "ViewTableData", AuditOutcomes.Info,
                "Server=" + table.ServerName + "; Database=" + table.DatabaseName + "; Table=" + table.FullName + "; Production=True").ConfigureAwait(false);
        }

        // ------------------------------------------------------------------ cells

        public CellValidation ValidateCell(TableColumnInfo column, string text)
        {
            Guard.NotNull(column, nameof(column));
            if (text == null)
            {
                return column.IsNullable
                    ? new CellValidation()
                    : new CellValidation { Error = column.Name + " does not allow NULL." };
            }

            if (text.Length == 0 && !ImportValueConverter.IsTextType(column.TypeName))
            {
                return new CellValidation { Error = "Enter a value for " + column.Name + (column.IsNullable ? ", or press Ctrl+0 for NULL." : ".") };
            }

            ImportValueResult result = _converter.Convert(text, column);
            switch (result.Kind)
            {
                case ImportValueKind.Value:
                    return new CellValidation { Value = result.Value, Warning = result.Warning };
                case ImportValueKind.Empty:
                    return new CellValidation { Value = string.Empty };
                case ImportValueKind.Error:
                    return new CellValidation { Error = column.Name + ": " + result.Error };
                default:
                    return new CellValidation { Error = column.Name + ": enter a literal value." };
            }
        }

        public string ReadOnlyReason(ExplorerTableInfo table, TableColumnInfo column, bool inserting, bool truncated)
        {
            if (table != null && !table.CanEdit)
            {
                return table.DataRefusal ?? table.EditRefusal;
            }

            if (column.IsComputed)
            {
                return "Computed column: SQL Server calculates the value.";
            }

            if (column.IsRowVersion)
            {
                return "rowversion column: SQL Server sets the value.";
            }

            if (column.IsGeneratedAlways)
            {
                return "Generated column: SQL Server sets the value.";
            }

            if (column.IsIdentity)
            {
                return inserting ? "Identity column: SQL Server generates the value." : "Identity column: the value cannot be changed.";
            }

            if (NotEditableTypes.Contains(column.TypeName))
            {
                return column.DisplayType + " values cannot be edited here; use the Query Editor.";
            }

            if (truncated)
            {
                return "The value is longer than " + TableDataPage.MaxCellLength.ToString("N0", CultureInfo.InvariantCulture) + " characters and only its beginning is loaded; edit it in the Query Editor.";
            }

            return null;
        }

        public string CellText(object value, TableColumnInfo column)
        {
            if (value == null || value is DBNull)
            {
                return null;
            }

            return ExportValueText.ToText(value, DataExportService.ToExportColumn(column), ' ');
        }

        // ------------------------------------------------------------------ save

        public async Task<TableSavePlan> PlanSaveAsync(TableSaveRequest request, CancellationToken cancellationToken)
        {
            var plan = new TableSavePlan();
            if (request == null || request.Table == null || request.Table.Table == null)
            {
                plan.BlockingErrors.Add("Select a table.");
                return plan;
            }

            ExplorerTableInfo table = request.Table;
            TableSchemaInfo info = table.Table;
            plan.ServerName = table.ServerName;
            plan.DatabaseName = table.DatabaseName;
            plan.TableName = info.FullName;
            plan.Table = info;
            plan.IsProduction = IsProduction(table.DatabaseName);
            ActiveConnection connection = _activeConnection.Current;
            if (connection == null)
            {
                plan.BlockingErrors.Add(NotConnected);
                return plan;
            }

            string refusal = DataRefusalFor(table.DatabaseName) ?? EditRefusalFor(table.DatabaseName) ?? TableEditRefusal(table);
            if (refusal != null)
            {
                plan.BlockingErrors.Add(refusal);
                return plan;
            }

            refusal = await AuthorizeEditAsync(table.DatabaseName, plan.IsProduction, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                plan.BlockingErrors.Add(refusal);
                return plan;
            }

            plan.MatchDescription = (info.PrimaryKey.Count > 0 ? "PrimaryKey" : "UniqueKey") + (table.RowVersionColumn != null ? "+RowVersion" : "+OriginalValues");
            var changes = new List<TableRowChange>();
            var changedColumns = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (TableRowEdit row in request.Rows ?? new List<TableRowEdit>())
            {
                TableRowChange change = BuildChange(table, row, plan.BlockingErrors, changedColumns);
                if (change != null)
                {
                    changes.Add(change);
                }
            }

            plan.Changes = changes;
            plan.Inserts = changes.Count(c => c.Kind == TableRowChangeKind.Insert);
            plan.Updates = changes.Count(c => c.Kind == TableRowChangeKind.Update);
            plan.Deletes = changes.Count(c => c.Kind == TableRowChangeKind.Delete);
            plan.ChangedColumns = changedColumns.ToList();
            if (plan.Total == 0 && plan.BlockingErrors.Count == 0)
            {
                plan.BlockingErrors.Add("There are no changes to save.");
            }

            if (plan.Inserts > 0)
            {
                plan.Summary.Add("Insert " + Rows(plan.Inserts) + ".");
            }

            if (plan.Updates > 0)
            {
                plan.Summary.Add("Change " + Rows(plan.Updates) + (plan.ChangedColumns.Count == 0 ? "." : " (columns " + string.Join(", ", plan.ChangedColumns) + ")."));
            }

            if (plan.Deletes > 0)
            {
                plan.Summary.Add("Delete " + Rows(plan.Deletes) + ".");
            }

            plan.Summary.Add("All changes are saved in one transaction: if any row fails, nothing is saved.");
            foreach (string note in EditNotes(table))
            {
                if (plan.Deletes > 0 || !note.StartsWith("Deleting", StringComparison.Ordinal))
                {
                    plan.Warnings.Add(note);
                }
            }

            if (plan.IsProduction && plan.Total > 0)
            {
                plan.ConfirmationText = table.DatabaseName;
                plan.BackupRequired = _authorization.Policy.RequireBackupBeforeProductionExecution;
                if (plan.BackupRequired)
                {
                    await PrepareBackupAsync(plan, connection, cancellationToken).ConfigureAwait(false);
                }
            }

            return plan;
        }

        /// <summary>One change, or null (an update without changed columns, or an invalid row: errors are added).</summary>
        private TableRowChange BuildChange(ExplorerTableInfo table, TableRowEdit row, IList<string> errors, ISet<string> changedColumns)
        {
            IReadOnlyList<TableColumnInfo> columns = table.Table.Columns;
            string where = "Row " + row.RowNumber.ToString(CultureInfo.InvariantCulture) + ": ";
            var change = new TableRowChange
            {
                Kind = row.Kind == TableRowEditKind.Insert ? TableRowChangeKind.Insert : row.Kind == TableRowEditKind.Update ? TableRowChangeKind.Update : TableRowChangeKind.Delete,
                RowNumber = row.RowNumber
            };
            int errorCount = errors.Count;
            if (row.Kind != TableRowEditKind.Delete)
            {
                if (row.Values == null || row.Values.Length != columns.Count || row.Changed == null || row.Changed.Length != columns.Count)
                {
                    errors.Add(where + "the row does not match the table's columns. Refresh the data.");
                    return null;
                }

                for (int i = 0; i < columns.Count; i++)
                {
                    TableColumnInfo column = columns[i];
                    if (!row.Changed[i])
                    {
                        if (row.Kind == TableRowEditKind.Insert && column.IsRequired)
                        {
                            errors.Add(where + "enter a value for " + column.Name + " (it does not allow NULL and has no default).");
                        }

                        continue;
                    }

                    bool truncated = row.Kind == TableRowEditKind.Update && row.OriginalTruncated != null && i < row.OriginalTruncated.Length && row.OriginalTruncated[i];
                    string readOnly = ReadOnlyReason(null, column, row.Kind == TableRowEditKind.Insert, truncated);
                    if (readOnly != null)
                    {
                        errors.Add(where + column.Name + ": " + readOnly);
                        continue;
                    }

                    object value = row.Values[i];
                    if (value == null || value is DBNull)
                    {
                        if (!column.IsNullable)
                        {
                            errors.Add(where + column.Name + " does not allow NULL.");
                            continue;
                        }

                        value = null;
                    }
                    else
                    {
                        ImportValueResult check = _converter.Convert(value, column);
                        if (check.Kind == ImportValueKind.Error)
                        {
                            errors.Add(where + column.Name + ": " + check.Error);
                            continue;
                        }

                        value = check.Kind == ImportValueKind.Value ? check.Value : value;
                    }

                    change.Values.Add(new TableCellValue(column, value));
                }

                if (row.Kind == TableRowEditKind.Update && change.Values.Count == 0 && errors.Count == errorCount)
                {
                    return null;
                }
            }

            if (row.Kind != TableRowEditKind.Insert)
            {
                string matchError = BuildMatch(table, row, change);
                if (matchError != null)
                {
                    errors.Add(where + matchError);
                }
            }

            if (errors.Count != errorCount)
            {
                return null;
            }

            if (row.Kind == TableRowEditKind.Update)
            {
                foreach (TableCellValue value in change.Values)
                {
                    changedColumns.Add(value.Column.Name);
                }
            }

            return change;
        }

        /// <summary>
        /// The WHERE values of an update or delete: the key columns as read, plus the rowversion; without a rowversion,
        /// the original values of the changed columns (update) or of every comparable column (delete).
        /// </summary>
        private static string BuildMatch(ExplorerTableInfo table, TableRowEdit row, TableRowChange change)
        {
            IReadOnlyList<TableColumnInfo> columns = table.Table.Columns;
            if (row.OriginalValues == null || row.OriginalValues.Length != columns.Count)
            {
                return "the original values are missing. Refresh the data.";
            }

            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (TableColumnInfo key in table.KeyColumns)
            {
                int index = IndexOf(columns, key.Name);
                if (index < 0 || IsTruncated(row, index))
                {
                    return "the key column " + key.Name + " cannot be read completely; the row cannot be identified.";
                }

                change.Match.Add(new TableCellValue(columns[index], Original(row, index)));
                used.Add(key.Name);
            }

            if (table.RowVersionColumn != null)
            {
                int index = IndexOf(columns, table.RowVersionColumn.Name);
                if (index >= 0)
                {
                    change.Match.Add(new TableCellValue(columns[index], Original(row, index)));
                    return null;
                }
            }

            IEnumerable<int> others = row.Kind == TableRowEditKind.Update
                ? change.Values.Select(v => IndexOf(columns, v.Column.Name))
                : Enumerable.Range(0, columns.Count);
            foreach (int index in others)
            {
                TableColumnInfo column = columns[index];
                if (used.Contains(column.Name) || !ExportQueryBuilder.CanCompare(column) || column.IsComputed || IsTruncated(row, index))
                {
                    continue;
                }

                change.Match.Add(new TableCellValue(column, Original(row, index)));
                used.Add(column.Name);
            }

            return null;
        }

        private static object Original(TableRowEdit row, int index)
        {
            object value = row.OriginalValues[index];
            return value is DBNull ? null : value;
        }

        private static bool IsTruncated(TableRowEdit row, int index)
        {
            return row.OriginalTruncated != null && index < row.OriginalTruncated.Length && row.OriginalTruncated[index];
        }

        private static int IndexOf(IReadOnlyList<TableColumnInfo> columns, string name)
        {
            for (int i = 0; i < columns.Count; i++)
            {
                if (string.Equals(columns[i].Name, name, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        private async Task PrepareBackupAsync(TableSavePlan plan, ActiveConnection connection, CancellationToken cancellationToken)
        {
            string unavailable = null;
            if (_backup == null)
            {
                unavailable = "backups are not available in this configuration";
            }
            else if (connection.ServerInfo != null && !connection.ServerInfo.CanBackupDatabase
                     && string.Equals(connection.DatabaseName, plan.DatabaseName, StringComparison.OrdinalIgnoreCase))
            {
                unavailable = "the login has no BACKUP DATABASE permission on " + plan.DatabaseName;
            }
            else
            {
                try
                {
                    plan.BackupFolder = await _backup.GetPreExecutionFolderAsync(cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
                {
                    _logger.Warning(ex, "Reading the backup folder failed");
                }

                if (string.IsNullOrEmpty(plan.BackupFolder))
                {
                    unavailable = "no backup folder is known for this server; set one on the Database Backup page";
                }
            }

            if (unavailable != null)
            {
                plan.BlockingErrors.Add("The security policy requires a backup before changing a production database, but no backup is possible: " + unavailable + ".");
            }
        }

        public async Task<TableSaveResult> SaveAsync(TableSavePlan plan, string confirmationText, IProgress<string> progress, CancellationToken cancellationToken)
        {
            Guard.NotNull(plan, nameof(plan));
            var result = new TableSaveResult { Id = plan.Id };
            DateTime started = _clock.UtcNow;
            string refusal = await CheckBeforeSaveAsync(plan, confirmationText, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                result.Status = TableSaveStatus.Refused;
                result.Message = refusal;
                _logger.Warning("Explorer: saving {Database}.{Table} refused: {Reason}", plan.DatabaseName, plan.TableName, refusal);
                return result;
            }

            if (Interlocked.CompareExchange(ref _saving, 1, 0) != 0)
            {
                result.Status = TableSaveStatus.Refused;
                result.Message = "Another save is still running.";
                return result;
            }

            DataOperationRecord record = null;
            bool historyStarted = false;
            try
            {
                if (plan.BackupRequired)
                {
                    progress?.Report("Backing up " + plan.DatabaseName + " before the change (full, copy-only, verified)...");
                    BackupResult backup;
                    try
                    {
                        backup = await _backup.BackupBeforeExecutionAsync(plan.DatabaseName, plan.BackupFolder, null, null, cancellationToken).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (!(ex is OutOfMemoryException))
                    {
                        _logger.Warning(ex, "The backup before saving table edits failed unexpectedly");
                        backup = new BackupResult { Status = BackupStatus.Failed, DatabaseName = plan.DatabaseName, Message = "The backup FAILED: " + FirstLine(ex.Message) };
                    }

                    result.Backup = backup;
                    if (!backup.Succeeded || backup.Verification == BackupVerificationStatus.Failed)
                    {
                        result.Status = cancellationToken.IsCancellationRequested ? TableSaveStatus.Cancelled : TableSaveStatus.Refused;
                        result.Message = "Nothing was saved: the backup the security policy requires did not complete. "
                                         + (backup.Status == BackupStatus.Cancelled ? "The backup was cancelled." : backup.Succeeded ? "The backup could not be verified: " + backup.VerificationMessage : backup.Message);
                        return Finish(result, started);
                    }
                }

                record = NewRecord(plan, result, started);
                historyStarted = await StartHistoryAsync(record, result, cancellationToken).ConfigureAwait(false);
                progress?.Report("Saving " + Rows(plan.Total) + " to " + plan.TableName + "...");
                TableEditOutcome outcome = await _editor.ApplyAsync(ConnectionStringFor(plan.DatabaseName), new TableEditPlan { Table = plan.Table, Changes = plan.Changes }, cancellationToken).ConfigureAwait(false);
                Apply(plan, outcome, result);
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException))
            {
                string message = DataValueRedactor.Redact(FirstLine(ex.Message));
                _logger.Error("Explorer: saving {Database}.{Table} failed unexpectedly: {ErrorType}: {Error}", plan.DatabaseName, plan.TableName, ex.GetType().Name, message);
                result.Status = TableSaveStatus.Failed;
                result.Message = "Saving failed unexpectedly; nothing was saved: " + message;
            }
            finally
            {
                Interlocked.Exchange(ref _saving, 0);
            }

            Finish(result, started);
            if (historyStarted)
            {
                await CompleteHistoryAsync(record, result).ConfigureAwait(false);
            }

            await _audit.RecordAsync(AuditCategories.DatabaseExplorer, "EditTableData",
                result.Succeeded ? AuditOutcomes.Success : AuditOutcomes.Failure, AuditDetails(plan, result)).ConfigureAwait(false);
            if (result.Succeeded)
            {
                _logger.Information("Explorer: {Inserted} inserted, {Updated} changed, {Deleted} deleted in {Database}.{Table} (columns {Columns}) in {Ms} ms",
                    result.Inserted, result.Updated, result.Deleted, plan.DatabaseName, plan.TableName, string.Join(",", plan.ChangedColumns), (long)result.Duration.TotalMilliseconds);
            }
            else
            {
                _logger.Warning("Explorer: saving {Database}.{Table} {Status}: {Message}", plan.DatabaseName, plan.TableName, result.Status, result.Message);
            }

            return result;
        }

        private async Task<string> CheckBeforeSaveAsync(TableSavePlan plan, string confirmationText, CancellationToken cancellationToken)
        {
            if (!plan.CanSave)
            {
                return plan.BlockingErrors.Count > 0 ? plan.BlockingErrors[0] : "There are no changes to save.";
            }

            if (_activeConnection.Current == null)
            {
                return NotConnected;
            }

            // The checks of the plan are repeated: the connection, role or policy may have changed since.
            string refusal = DataRefusalFor(plan.DatabaseName) ?? EditRefusalFor(plan.DatabaseName);
            if (refusal != null)
            {
                return refusal;
            }

            bool production = IsProduction(plan.DatabaseName);
            if (production != plan.IsProduction)
            {
                return "The production status of " + plan.DatabaseName + " changed. Review the changes again.";
            }

            refusal = await AuthorizeEditAsync(plan.DatabaseName, production, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return refusal;
            }

            if (production && !string.Equals((confirmationText ?? string.Empty).Trim(), plan.DatabaseName, StringComparison.Ordinal))
            {
                return "Type the database name " + plan.DatabaseName + " to confirm changing the production database.";
            }

            if (production && _authorization.Policy.RequireBackupBeforeProductionExecution && !plan.BackupRequired)
            {
                return "The security policy now requires a backup first. Review the changes again.";
            }

            return null;
        }

        private static void Apply(TableSavePlan plan, TableEditOutcome outcome, TableSaveResult result)
        {
            if (outcome.Succeeded)
            {
                result.Status = TableSaveStatus.Succeeded;
                result.Inserted = outcome.Inserted;
                result.Updated = outcome.Updated;
                result.Deleted = outcome.Deleted;
                result.Message = "Saved: " + Describe(outcome.Inserted, outcome.Updated, outcome.Deleted) + " in " + plan.TableName + ".";
                return;
            }

            result.FailedRowNumber = outcome.FailedChange == null ? (int?)null : outcome.FailedChange.RowNumber;
            string row = result.FailedRowNumber.HasValue ? "Row " + result.FailedRowNumber.Value.ToString(CultureInfo.InvariantCulture) : "A row";
            if (outcome.Cancelled)
            {
                result.Status = TableSaveStatus.Cancelled;
                result.Message = "Cancelled; nothing was saved.";
            }
            else if (outcome.Conflict)
            {
                result.Status = TableSaveStatus.Conflict;
                result.Message = outcome.ConflictRows == 0
                    ? row + " was changed or deleted by someone else since it was read (or a trigger prevented the change). Nothing was saved. Refresh the data and make the change again."
                    : row + " matched " + outcome.ConflictRows.ToString(CultureInfo.InvariantCulture) + " rows instead of one. Nothing was saved.";
            }
            else
            {
                result.Status = TableSaveStatus.Failed;
                result.ErrorNumber = outcome.SqlErrorNumber;
                string message = DataValueRedactor.Redact(outcome.ErrorMessage ?? "unknown error");
                result.Message = row + " failed" + (outcome.SqlErrorNumber.HasValue ? " (Msg " + outcome.SqlErrorNumber.Value.ToString(CultureInfo.InvariantCulture) + ")" : string.Empty)
                                 + ": " + message + Hint(outcome.SqlErrorNumber) + " Nothing was saved.";
            }
        }

        private static string Hint(int? number)
        {
            switch (number)
            {
                case 2627:
                case 2601:
                    return " Another row already has this key value.";
                case 547:
                    return " The value is not allowed by a foreign key or check constraint, or other rows still refer to this row.";
                case 515:
                    return " A column that does not allow NULL got no value.";
                case 1205:
                    return " The change was chosen as a deadlock victim; try again.";
                case 229:
                case 230:
                    return " The login has no permission for this change.";
                default:
                    return string.Empty;
            }
        }

        private TableSaveResult Finish(TableSaveResult result, DateTime started)
        {
            result.Duration = _clock.UtcNow - started;
            return result;
        }

        private DataOperationRecord NewRecord(TableSavePlan plan, TableSaveResult result, DateTime started)
        {
            return new DataOperationRecord
            {
                DataOperationId = result.Id,
                OperationType = DataOperationTypes.TableEdit,
                ServerName = plan.ServerName,
                DatabaseName = plan.DatabaseName,
                ObjectName = plan.TableName,
                IsProduction = plan.IsProduction,
                SourceFormat = "Grid",
                Mode = "RowEdit",
                TransactionMode = "AllOrNothing",
                Status = DataOperationStatus.Running,
                Details = HistoryDetails(plan),
                ExecutedBy = _currentUser.UserName,
                MachineName = _currentUser.MachineName,
                AppVersion = _appVersion,
                StartedUtc = started,
                InterruptRunningBeforeUtc = _instanceStartedUtc ?? started
            };
        }

        /// <summary>Counts and column names only; never values.</summary>
        internal static string HistoryDetails(TableSavePlan plan)
        {
            string details = "Inserts=" + plan.Inserts.ToString(CultureInfo.InvariantCulture)
                             + "; Updates=" + plan.Updates.ToString(CultureInfo.InvariantCulture)
                             + "; Deletes=" + plan.Deletes.ToString(CultureInfo.InvariantCulture)
                             + "; Columns=" + (plan.ChangedColumns.Count == 0 ? "none" : string.Join(",", plan.ChangedColumns))
                             + "; Match=" + (plan.MatchDescription ?? "-")
                             + "; Backup=" + (plan.BackupRequired ? "yes" : "no");
            return details.Length > 4000 ? details.Substring(0, 3997) + "..." : details;
        }

        private static string AuditDetails(TableSavePlan plan, TableSaveResult result)
        {
            return "Id=" + plan.Id.ToString("D") + "; Server=" + plan.ServerName + "; Database=" + plan.DatabaseName + "; Table=" + plan.TableName
                   + "; Production=" + plan.IsProduction + "; Status=" + result.Status + "; " + HistoryDetails(plan)
                   + (result.Succeeded ? string.Empty : "; Message=" + Truncate(result.Message, 500));
        }

        private async Task<bool> StartHistoryAsync(DataOperationRecord record, TableSaveResult result, CancellationToken cancellationToken)
        {
            if (!_appDatabase.IsConfigured)
            {
                result.HistoryError = "The change is not recorded because the application database is not configured.";
                return false;
            }

            try
            {
                await _history.StartAsync(record, cancellationToken).ConfigureAwait(false);
                return true;
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Recording table edit {Id} in the history failed", record.DataOperationId);
                result.HistoryError = "The change could not be recorded in the application database: " + FirstLine(ex.Message);
                return false;
            }
        }

        private async Task CompleteHistoryAsync(DataOperationRecord record, TableSaveResult result)
        {
            record.Status = result.Status == TableSaveStatus.Succeeded ? DataOperationStatus.Succeeded
                : result.Status == TableSaveStatus.Cancelled ? DataOperationStatus.Cancelled
                : DataOperationStatus.Failed;
            record.StatusMessage = Truncate(result.Message, 2000);
            record.RowsInserted = result.Inserted;
            record.RowsUpdated = result.Updated;
            record.RowsDeleted = result.Deleted;
            record.RowsAffected = result.Inserted + result.Updated + result.Deleted;
            record.ErrorNumber = result.ErrorNumber;
            record.ErrorMessage = result.Succeeded ? null : Truncate(result.Message, 2000);
            record.BackupHistoryId = result.Backup == null ? null : result.Backup.HistoryId;
            record.CompletedUtc = record.StartedUtc + result.Duration;
            record.DurationMs = (long)result.Duration.TotalMilliseconds;
            try
            {
                await _history.CompleteAsync(record, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Completing table edit {Id} in the history failed", record.DataOperationId);
                result.HistoryError = "The result could not be recorded in the application database: " + FirstLine(ex.Message);
            }
        }

        // ------------------------------------------------------------------ export, copy, script

        public async Task<OperationResult<TableRowsExportResult>> ExportRowsAsync(TableRowsExportRequest request, CancellationToken cancellationToken)
        {
            if (request == null || request.Table == null || request.Table.Table == null)
            {
                return OperationResult<TableRowsExportResult>.Failure("Select a table.");
            }

            ExplorerTableInfo table = request.Table;
            if (request.Rows == null || request.Rows.Count == 0)
            {
                return OperationResult<TableRowsExportResult>.Failure("Select the rows to export.");
            }

            if (request.TruncatedCells > 0)
            {
                return OperationResult<TableRowsExportResult>.Failure(request.TruncatedCells.ToString("N0", CultureInfo.InvariantCulture)
                    + " selected value(s) are longer than " + TableDataPage.MaxCellLength.ToString("N0", CultureInfo.InvariantCulture)
                    + " characters and only partly loaded. Use Data Export to export complete values.");
            }

            if (string.IsNullOrWhiteSpace(request.FilePath) || !Path.IsPathRooted(request.FilePath))
            {
                return OperationResult<TableRowsExportResult>.Failure("Choose the file to write.");
            }

            string refusal = await CheckViewAsync(table.DatabaseName, cancellationToken).ConfigureAwait(false)
                             ?? await _authorization.AuthorizeAsync(AppPermission.ExportData, table.DatabaseName, cancellationToken).ConfigureAwait(false);
            bool production = IsProduction(table.DatabaseName);
            if (refusal == null && production)
            {
                refusal = await _authorization.AuthorizeProductionAsync(ProductionOperation.DataExport, table.DatabaseName, cancellationToken).ConfigureAwait(false);
            }

            if (refusal != null)
            {
                return OperationResult<TableRowsExportResult>.Failure(refusal);
            }

            var columns = new List<TableColumnInfo>();
            foreach (string name in request.Columns ?? new List<string>())
            {
                TableColumnInfo column = table.Table.Find(name);
                if (column == null)
                {
                    return OperationResult<TableRowsExportResult>.Failure("The column " + name + " no longer exists. Refresh the data.");
                }

                columns.Add(column);
            }

            if (columns.Count == 0)
            {
                return OperationResult<TableRowsExportResult>.Failure("Select at least one column.");
            }

            ExportFileOptions options = (request.Options ?? new ExportFileOptions()).Clone();
            var result = new TableRowsExportResult { FilePath = request.FilePath };
            ExportColumn[] exportColumns = columns.Select(c =>
            {
                ExportColumn column = DataExportService.ToExportColumn(c);
                if (column.IsClrType && options.Format == ExportFileFormat.SqlInsert)
                {
                    // The grid holds the text form of CLR values; INSERT scripts need the binary form.
                    column.CanInsert = false;
                }

                return column;
            }).ToArray();
            if (options.Format == ExportFileFormat.SqlInsert && exportColumns.Any(c => c.IsClrType))
            {
                result.Warnings.Add("hierarchyid, geography and geometry columns are left out of the INSERT statements: " + string.Join(", ", exportColumns.Where(c => c.IsClrType).Select(c => c.Name)) + ".");
            }

            var record = new DataOperationRecord
            {
                DataOperationId = Guid.NewGuid(),
                OperationType = DataOperationTypes.Export,
                ServerName = table.ServerName,
                DatabaseName = table.DatabaseName,
                ObjectName = table.FullName,
                IsProduction = production,
                SourceName = Path.GetFileName(request.FilePath),
                SourceFormat = options.Format.ToString(),
                Mode = "SelectedRows",
                Details = "Source=Database Explorer; Rows=" + request.Rows.Count.ToString(CultureInfo.InvariantCulture) + "; Columns=" + string.Join(",", columns.Select(c => c.Name)),
                Status = DataOperationStatus.Running,
                ExecutedBy = _currentUser.UserName,
                MachineName = _currentUser.MachineName,
                AppVersion = _appVersion,
                StartedUtc = _clock.UtcNow,
                InterruptRunningBeforeUtc = _instanceStartedUtc ?? _clock.UtcNow
            };
            string partial = request.FilePath + DataExportService.PartialSuffix;
            string producer = ReportService.ProductName + (string.IsNullOrEmpty(_appVersion) ? string.Empty : " " + _appVersion);
            try
            {
                using (IExportWriter writer = _writers.Create(options.Format, new FileStream(partial, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16), options, producer))
                {
                    writer.BeginTable(new ExportTableContext
                    {
                        ServerName = table.ServerName,
                        DatabaseName = table.DatabaseName,
                        Schema = table.Table.Schema,
                        Name = table.Table.Name,
                        Columns = exportColumns,
                        IncludeData = true,
                        FilterDescription = "Rows selected in the Database Explorer",
                        ExportedUtc = record.StartedUtc
                    });
                    foreach (object[] row in request.Rows)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        writer.WriteRow(row);
                        result.Rows++;
                    }

                    writer.EndTable(result.Rows);
                    writer.Complete();
                    foreach (string warning in writer.Warnings)
                    {
                        result.Warnings.Add(warning);
                    }
                }

                if (File.Exists(request.FilePath))
                {
                    File.Delete(request.FilePath);
                }

                File.Move(partial, request.FilePath);
                result.SizeBytes = new FileInfo(request.FilePath).Length;
                result.Sha256 = DataExportService.Sha256Of(request.FilePath);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException || ex is InvalidOperationException
                                       || ex is ArgumentException || ex is NotSupportedException || ex is OperationCanceledException)
            {
                TryDelete(partial);
                _logger.Warning("Explorer: exporting rows of {Table} to {File} failed: {ErrorType}: {Error}", table.FullName, Path.GetFileName(request.FilePath), ex.GetType().Name, FirstLine(ex.Message));
                return OperationResult<TableRowsExportResult>.Failure(ex is OperationCanceledException ? "Cancelled; no file was written." : "The file could not be written: " + FirstLine(ex.Message));
            }

            if (_appDatabase.IsConfigured)
            {
                try
                {
                    await _history.StartAsync(record, CancellationToken.None).ConfigureAwait(false);
                    record.Status = result.Warnings.Count > 0 ? DataOperationStatus.CompletedWithWarnings : DataOperationStatus.Succeeded;
                    record.StatusMessage = result.Rows.ToString("N0", CultureInfo.InvariantCulture) + " selected row(s) exported.";
                    record.RowsRead = result.Rows;
                    record.RowsReturned = result.Rows;
                    record.FileSha256 = result.Sha256;
                    record.FileSizeBytes = result.SizeBytes;
                    record.CompletedUtc = _clock.UtcNow;
                    record.DurationMs = (long)(record.CompletedUtc.Value - record.StartedUtc).TotalMilliseconds;
                    await _history.CompleteAsync(record, CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
                {
                    _logger.Warning(ex, "Recording the export of selected rows failed");
                    result.HistoryError = "The export could not be recorded in the application database: " + FirstLine(ex.Message);
                }
            }

            await _audit.RecordAsync(AuditCategories.DataExport, "ExportTableRows", AuditOutcomes.Success,
                "Server=" + table.ServerName + "; Database=" + table.DatabaseName + "; Table=" + table.FullName + "; Production=" + production
                + "; Rows=" + result.Rows.ToString(CultureInfo.InvariantCulture) + "; Format=" + options.Format + "; File=" + Path.GetFileName(request.FilePath)).ConfigureAwait(false);
            _logger.Information("Explorer: {Rows} selected row(s) of {Database}.{Table} exported to {File} ({Format})", result.Rows, table.DatabaseName, table.FullName, Path.GetFileName(request.FilePath), options.Format);
            return OperationResult<TableRowsExportResult>.Success(result);
        }

        public string CopyText(IReadOnlyList<TableColumnInfo> columns, IEnumerable<object[]> rows, bool includeHeaders)
        {
            Guard.NotNull(columns, nameof(columns));
            var text = new StringBuilder();
            if (includeHeaders)
            {
                text.Append(string.Join("\t", columns.Select(c => Clean(c.Name)))).Append("\r\n");
            }

            foreach (object[] row in rows ?? new object[0][])
            {
                var cells = new string[columns.Count];
                for (int i = 0; i < columns.Count; i++)
                {
                    cells[i] = i < row.Length ? Clean(CellText(row[i], columns[i]) ?? string.Empty) : string.Empty;
                }

                text.Append(string.Join("\t", cells)).Append("\r\n");
            }

            return text.ToString();
        }

        /// <summary>Tabs and line breaks would break the clipboard grid; they become spaces.</summary>
        private static string Clean(string text)
        {
            return text.IndexOfAny(new[] { '\t', '\r', '\n' }) < 0 ? text : text.Replace("\r\n", " ").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
        }

        public string BuildSelectScript(ExplorerTableInfo table, int top)
        {
            Guard.NotNull(table, nameof(table));
            int rows = Math.Max(1, Math.Min(MaxScriptRows, top));
            var script = new StringBuilder();
            script.Append("-- ").Append(table.DatabaseName).Append('.').Append(table.FullName).Append(" (from the Database Explorer; not run yet)\r\n");
            script.Append("SELECT TOP (").Append(rows.ToString(CultureInfo.InvariantCulture)).Append(")\r\n    ");
            script.Append(string.Join(",\r\n    ", table.Table.Columns.Select(c => TableScriptGenerator.QuoteName(c.Name))));
            script.Append("\r\nFROM ").Append(TableScriptGenerator.QuoteName(table.Table.Schema, table.Table.Name));
            if (table.KeyColumns.Count > 0)
            {
                script.Append("\r\nORDER BY ").Append(string.Join(", ", table.KeyColumns.Select(c => TableScriptGenerator.QuoteName(c.Name))));
            }

            return script.Append(";\r\n").ToString();
        }

        // ------------------------------------------------------------------ checks

        private async Task<string> CheckBrowseAsync(string databaseName, CancellationToken cancellationToken)
        {
            if (_activeConnection.Current == null)
            {
                return NotConnected;
            }

            if (string.IsNullOrWhiteSpace(databaseName))
            {
                return "Select a database.";
            }

            return await _authorization.AuthorizeAsync(AppPermission.BrowseDatabases, databaseName, cancellationToken).ConfigureAwait(false);
        }

        private async Task<string> CheckViewAsync(string databaseName, CancellationToken cancellationToken)
        {
            string refusal = await CheckBrowseAsync(databaseName, cancellationToken).ConfigureAwait(false) ?? DataRefusalFor(databaseName);
            if (refusal != null)
            {
                return refusal;
            }

            refusal = await _authorization.AuthorizeAsync(AppPermission.ViewTableData, databaseName, cancellationToken).ConfigureAwait(false);
            if (refusal == null && IsProduction(databaseName))
            {
                refusal = await _authorization.AuthorizeProductionAsync(ProductionOperation.TableData, databaseName, cancellationToken).ConfigureAwait(false);
            }

            return refusal;
        }

        private async Task<string> AuthorizeEditAsync(string databaseName, bool production, CancellationToken cancellationToken)
        {
            string refusal = await CheckViewAsync(databaseName, cancellationToken).ConfigureAwait(false)
                             ?? await _authorization.AuthorizeAsync(AppPermission.EditTableData, databaseName, cancellationToken).ConfigureAwait(false);
            if (refusal == null && production)
            {
                refusal = await _authorization.AuthorizeProductionAsync(ProductionOperation.TableDataChange, databaseName, cancellationToken).ConfigureAwait(false);
            }

            return refusal;
        }

        /// <summary>System databases and the tool database: structure only.</summary>
        internal string DataRefusalFor(string databaseName)
        {
            if (RestorePathRules.IsSystemDatabase(databaseName))
            {
                return databaseName + " is a system database. The explorer shows its structure only; query it in the Query Editor (read-only there).";
            }

            if (IsToolDatabase(databaseName))
            {
                return databaseName + " is the tool's own application database. Its history is shown on the history and report pages.";
            }

            return null;
        }

        internal string EditRefusalFor(string databaseName)
        {
            return DataRefusalFor(databaseName);
        }

        private bool IsToolDatabase(string databaseName)
        {
            string appServer, appDatabase;
            _appDatabase.GetTarget(out appServer, out appDatabase);
            return !string.IsNullOrEmpty(appDatabase) && string.Equals(appDatabase, databaseName, StringComparison.OrdinalIgnoreCase);
        }

        private bool IsProduction(string databaseName)
        {
            ActiveConnection connection = _activeConnection.Current;
            return connection != null && _productionDetector.AssessDatabase(connection.Settings, databaseName).IsProduction;
        }

        /// <summary>A connection string for a database of the active server (never logged or displayed).</summary>
        private string ConnectionStringFor(string databaseName)
        {
            var builder = new SqlConnectionStringBuilder(_activeConnection.BuildConnectionString(ConnectionPurpose.Work)) { InitialCatalog = databaseName };
            return builder.ConnectionString;
        }

        private static string ServerNameOf(ActiveConnection connection)
        {
            if (connection == null)
            {
                return null;
            }

            return connection.ServerInfo != null && !string.IsNullOrEmpty(connection.ServerInfo.ServerName)
                ? connection.ServerInfo.ServerName
                : connection.Settings.DisplayServer;
        }

        private void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                _logger.Debug("Deleting the incomplete file {File} failed: {Error}", Path.GetFileName(path), ex.Message);
            }
        }

        internal static string Describe(int inserted, int updated, int deleted)
        {
            var parts = new List<string>();
            if (inserted > 0)
            {
                parts.Add(Rows(inserted) + " inserted");
            }

            if (updated > 0)
            {
                parts.Add(Rows(updated) + " changed");
            }

            if (deleted > 0)
            {
                parts.Add(Rows(deleted) + " deleted");
            }

            return parts.Count == 0 ? "no rows changed" : string.Join(", ", parts);
        }

        private static string Rows(long count)
        {
            return count.ToString("N0", CultureInfo.InvariantCulture) + (count == 1 ? " row" : " rows");
        }

        private static string Truncate(string text, int max)
        {
            return text == null || text.Length <= max ? text : text.Substring(0, max - 3) + "...";
        }

        private static string FirstLine(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }

            int end = text.IndexOfAny(new[] { '\r', '\n' });
            return end < 0 ? text : text.Substring(0, end);
        }
    }
}
