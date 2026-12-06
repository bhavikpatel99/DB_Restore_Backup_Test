using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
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
using DatabaseBackupRestoreTool.Common.Reporting;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.BackupRestore;
using DatabaseBackupRestoreTool.Data.Export;
using DatabaseBackupRestoreTool.Data.Import;
using DatabaseBackupRestoreTool.Data.Repositories;
using DatabaseBackupRestoreTool.Data.Schema;
using DatabaseBackupRestoreTool.Data.SqlServer;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>
    /// The Data Export workflow. Rules:
    /// <list type="bullet">
    /// <item>Only databases of the active connection's server (its connection string from the connection manager); never
    /// system databases or the tool's own database.</item>
    /// <item>The ExportData permission; on production databases also the DBA role.</item>
    /// <item>Read-only: SELECT statements built from catalog names with every filter value as a typed parameter.</item>
    /// <item>Everything is checked before the first file is written. Files are written as name.partial and renamed when
    /// complete, so an interrupted export never leaves a file that looks complete. Existing files are replaced only when
    /// the user chose to.</item>
    /// <item>Logs, audit entries and the history hold table and column names, operators, counts and file names, never row
    /// values or filter values.</item>
    /// </list>
    /// </summary>
    public sealed class DataExportService : IDataExportService
    {
        public const int MaxPreviewRows = 1000;
        internal const int ProgressEveryRows = 2000;
        internal const string PartialSuffix = ".partial";

        private const string NotConnected = "No database connection is active. Connect to the server in Database Connections first.";

        private readonly IActiveConnectionContext _activeConnection;
        private readonly ISqlBackupOperations _serverOperations;
        private readonly ISqlTableImporter _tables;
        private readonly ITableDefinitionReader _definitions;
        private readonly ISqlTableExporter _exporter;
        private readonly IExportWriterFactory _writers;
        private readonly IDataOperationRepository _history;
        private readonly IAppDatabaseConnectionFactory _appDatabase;
        private readonly IProductionDetector _productionDetector;
        private readonly IAuthorizationService _authorization;
        private readonly IAuditService _audit;
        private readonly ICurrentUserService _currentUser;
        private readonly IClock _clock;
        private readonly IAppLogger _logger;
        private readonly string _appVersion;
        private readonly DateTime? _instanceStartedUtc;
        private int _running;

        public DataExportService(
            IActiveConnectionContext activeConnection,
            ISqlBackupOperations serverOperations,
            ISqlTableImporter tables,
            ITableDefinitionReader definitions,
            ISqlTableExporter exporter,
            IExportWriterFactory writers,
            IDataOperationRepository history,
            IAppDatabaseConnectionFactory appDatabase,
            IProductionDetector productionDetector,
            IAuthorizationService authorization,
            IAuditService audit,
            ICurrentUserService currentUser,
            IClock clock,
            IAppLogger logger,
            AppRuntimeInfo runtime = null)
        {
            _activeConnection = Guard.NotNull(activeConnection, nameof(activeConnection));
            _serverOperations = Guard.NotNull(serverOperations, nameof(serverOperations));
            _tables = Guard.NotNull(tables, nameof(tables));
            _definitions = Guard.NotNull(definitions, nameof(definitions));
            _exporter = Guard.NotNull(exporter, nameof(exporter));
            _writers = Guard.NotNull(writers, nameof(writers));
            _history = Guard.NotNull(history, nameof(history));
            _appDatabase = Guard.NotNull(appDatabase, nameof(appDatabase));
            _productionDetector = Guard.NotNull(productionDetector, nameof(productionDetector));
            _authorization = Guard.NotNull(authorization, nameof(authorization));
            _audit = Guard.NotNull(audit, nameof(audit));
            _currentUser = Guard.NotNull(currentUser, nameof(currentUser));
            _clock = Guard.NotNull(clock, nameof(clock));
            _logger = Guard.NotNull(logger, nameof(logger)).ForContext<DataExportService>();
            _appVersion = runtime == null ? null : runtime.Version;
            _instanceStartedUtc = runtime == null ? (DateTime?)null : runtime.StartedUtc;
        }

        public event EventHandler RunningChanged;

        public bool IsRunning => Volatile.Read(ref _running) == 1;

        // ------------------------------------------------------------------ target and tables

        public async Task<OperationResult<ExportTarget>> LoadTargetAsync(CancellationToken cancellationToken)
        {
            ActiveConnection connection = _activeConnection.Current;
            if (connection == null)
            {
                return OperationResult<ExportTarget>.Failure(NotConnected);
            }

            try
            {
                string connectionString = _activeConnection.BuildConnectionString(ConnectionPurpose.Work);
                IReadOnlyList<BackupDatabaseItem> databases = await _serverOperations.ListDatabasesAsync(connectionString, cancellationToken).ConfigureAwait(false);
                return OperationResult<ExportTarget>.Success(new ExportTarget
                {
                    ServerName = ServerNameOf(connection),
                    ProfileName = connection.ProfileName,
                    ConnectedDatabase = connection.DatabaseName,
                    Databases = databases
                        .Select(d => new ExportDatabaseItem
                        {
                            Name = d.Name,
                            State = d.State,
                            Refusal = RefusalFor(d.Name),
                            IsProduction = _productionDetector.AssessDatabase(connection.Settings, d.Name).IsProduction
                        })
                        .OrderBy(d => d.Refusal != null)
                        .ThenBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
                        .ToArray()
                });
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Listing the databases for an export failed");
                return OperationResult<ExportTarget>.Failure("The server could not be queried: " + FirstLine(ex.Message));
            }
        }

        public async Task<OperationResult<IReadOnlyList<ImportTableItem>>> ListTablesAsync(string databaseName, CancellationToken cancellationToken)
        {
            string refusal = CheckDatabase(databaseName);
            if (refusal != null)
            {
                return OperationResult<IReadOnlyList<ImportTableItem>>.Failure(refusal);
            }

            try
            {
                IReadOnlyList<ImportTableItem> tables = await _tables.ListTablesAsync(ConnectionStringFor(databaseName), cancellationToken).ConfigureAwait(false);
                return OperationResult<IReadOnlyList<ImportTableItem>>.Success(tables);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Listing the tables of {Database} failed", databaseName);
                return OperationResult<IReadOnlyList<ImportTableItem>>.Failure("The tables of " + databaseName + " could not be listed: " + FirstLine(ex.Message));
            }
        }

        public async Task<OperationResult<ExportTableDetails>> GetTableAsync(string databaseName, string schema, string table, CancellationToken cancellationToken)
        {
            string refusal = CheckDatabase(databaseName);
            if (refusal != null)
            {
                return OperationResult<ExportTableDetails>.Failure(refusal);
            }

            if (string.IsNullOrWhiteSpace(schema) || string.IsNullOrWhiteSpace(table))
            {
                return OperationResult<ExportTableDetails>.Failure("Select a table.");
            }

            try
            {
                TableSchemaInfo info = await _tables.GetTableAsync(ConnectionStringFor(databaseName), schema, table, cancellationToken).ConfigureAwait(false);
                if (info == null)
                {
                    return OperationResult<ExportTableDetails>.Failure("The table " + schema + "." + table + " does not exist in " + databaseName + " or is not visible to this login.");
                }

                return OperationResult<ExportTableDetails>.Success(new ExportTableDetails
                {
                    Table = info,
                    IsProduction = IsProduction(databaseName),
                    Notes = DescribeTable(info)
                });
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Reading the table {Schema}.{Table} of {Database} failed", schema, table, databaseName);
                return OperationResult<ExportTableDetails>.Failure("The table could not be read: " + FirstLine(ex.Message));
            }
        }

        internal static IReadOnlyList<string> DescribeTable(TableSchemaInfo table)
        {
            var notes = new List<string>();
            notes.Add(table.Columns.Count + " column(s); " + (table.RowCount.HasValue ? "about " + Count(table.RowCount.Value) + " row(s)." : "row count unknown."));
            if (table.PrimaryKey.Count > 0)
            {
                notes.Add("Primary key: " + string.Join(", ", table.PrimaryKey.Select(c => c.Name)) + ".");
            }

            if (table.IdentityColumn != null)
            {
                notes.Add("Identity column: " + table.IdentityColumn.Name + ".");
            }

            string[] generated = table.Columns.Where(c => !c.CanImport).Select(c => c.Name).ToArray();
            if (generated.Length > 0)
            {
                notes.Add("Exported as data but left out of INSERT scripts (filled by SQL Server): " + string.Join(", ", generated) + ".");
            }

            string[] clr = table.Columns.Where(c => ExportQueryBuilder.IsClrType(c.TypeName)).Select(c => c.Name).ToArray();
            if (clr.Length > 0)
            {
                notes.Add("hierarchyid, geography and geometry columns are exported as text (as binary in SQL scripts): " + string.Join(", ", clr) + ".");
            }

            return notes;
        }

        // ------------------------------------------------------------------ selection, preview, count

        public IReadOnlyList<string> CheckSelection(TableSchemaInfo table, ExportTableSelection selection)
        {
            Guard.NotNull(table, nameof(table));
            Guard.NotNull(selection, nameof(selection));
            var problems = new List<string>();
            var notes = new List<string>();
            BuildQuery(table, selection, false, 0, problems, notes);
            return problems;
        }

        public string DescribeFilter(ExportTableSelection selection)
        {
            if (selection == null || selection.Filters == null || selection.Filters.Count == 0)
            {
                return null;
            }

            return string.Join(selection.MatchAllFilters ? " and " : " or ",
                selection.Filters.Select(f => f.Column + " " + ExportFilter.Describe(f.Operator) + (ExportFilter.TakesNoValue(f.Operator) ? string.Empty : " (value)")));
        }

        public async Task<OperationResult<ExportPreviewResult>> PreviewAsync(string databaseName, TableSchemaInfo table, ExportTableSelection selection, int rows, CancellationToken cancellationToken)
        {
            Guard.NotNull(table, nameof(table));
            Guard.NotNull(selection, nameof(selection));
            string refusal = CheckDatabase(databaseName) ?? await AuthorizeAsync(IsProduction(databaseName), databaseName, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult<ExportPreviewResult>.Failure(refusal);
            }

            var problems = new List<string>();
            var notes = new List<string>();
            ExportQuery query = BuildQuery(table, selection, false, 120, problems, notes);
            if (problems.Count > 0)
            {
                return OperationResult<ExportPreviewResult>.Failure(string.Join(" ", problems));
            }

            int top = Math.Max(1, Math.Min(MaxPreviewRows, rows));
            try
            {
                ExportPreview preview = await _exporter.PreviewAsync(ConnectionStringFor(databaseName), query, top, cancellationToken).ConfigureAwait(false);
                var sqlParameters = new List<SqlParameter>();
                _logger.Information("Export preview of {Database} {Table}: {Rows} row(s), {Columns} column(s), filter: {Filter}",
                    databaseName, table.FullName, preview.Rows.Count, query.Columns.Count, DescribeFilter(selection) ?? "none");
                return OperationResult<ExportPreviewResult>.Success(new ExportPreviewResult
                {
                    Columns = query.Columns,
                    Rows = preview.Rows,
                    HasMoreRows = preview.HasMoreRows,
                    Sql = ExportQueryBuilder.Build(query, top, sqlParameters),
                    Notes = notes
                });
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning("Export preview of {Database} {Table} failed: {Error}", databaseName, table.FullName, DataValueRedactor.Redact(FirstLine(ex.Message)));
                return OperationResult<ExportPreviewResult>.Failure("The preview could not be read: " + DataValueRedactor.Redact(FirstLine(ex.Message)));
            }
        }

        public async Task<OperationResult<long>> CountAsync(string databaseName, TableSchemaInfo table, ExportTableSelection selection, CancellationToken cancellationToken)
        {
            Guard.NotNull(table, nameof(table));
            Guard.NotNull(selection, nameof(selection));
            string refusal = CheckDatabase(databaseName) ?? await AuthorizeAsync(IsProduction(databaseName), databaseName, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult<long>.Failure(refusal);
            }

            var problems = new List<string>();
            ExportQuery query = BuildQuery(table, selection, false, 600, problems, new List<string>());
            if (problems.Count > 0)
            {
                return OperationResult<long>.Failure(string.Join(" ", problems));
            }

            try
            {
                long count = await _exporter.CountAsync(ConnectionStringFor(databaseName), query, cancellationToken).ConfigureAwait(false);
                return OperationResult<long>.Success(count, Count(count) + " row(s) " + (selection.IsFiltered ? "match the filter." : "in the table."));
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning("Counting the rows of {Database} {Table} failed: {Error}", databaseName, table.FullName, DataValueRedactor.Redact(FirstLine(ex.Message)));
                return OperationResult<long>.Failure("The rows could not be counted: " + DataValueRedactor.Redact(FirstLine(ex.Message)));
            }
        }

        /// <summary>
        /// The query of a table selection. Problems (unknown columns, values that do not fit the column, operators that do
        /// not apply) are added to <paramref name="problems"/>; their text never contains the filter value.
        /// </summary>
        internal static ExportQuery BuildQuery(TableSchemaInfo table, ExportTableSelection selection, bool clrAsBinary, int timeoutSeconds, IList<string> problems, IList<string> notes)
        {
            string prefix = table.FullName + ": ";
            var columns = new List<TableColumnInfo>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            IEnumerable<string> names = selection.Columns == null || selection.Columns.Count == 0 ? table.Columns.Select(c => c.Name) : selection.Columns;
            foreach (string name in names)
            {
                TableColumnInfo column = Find(table, name);
                if (column == null)
                {
                    problems.Add(prefix + "the column " + name + " no longer exists.");
                    continue;
                }

                if (seen.Add(column.Name))
                {
                    columns.Add(column);
                }
            }

            if (columns.Count == 0 && problems.Count == 0)
            {
                problems.Add(prefix + "select at least one column.");
            }

            var converter = new ImportValueConverter(new ImportFileOptions { CultureName = CultureInfo.CurrentCulture.Name, TrimValues = true, EmptyTextIsNull = false });
            var conditions = new List<ExportCondition>();
            int number = 0;
            foreach (ExportFilter filter in selection.Filters ?? new List<ExportFilter>())
            {
                number++;
                string where = prefix + "filter " + number.ToString(CultureInfo.InvariantCulture) + " (" + (filter.Column ?? "?") + "): ";
                TableColumnInfo column = Find(table, filter.Column);
                if (column == null)
                {
                    problems.Add(where + "choose a column of the table.");
                    continue;
                }

                var condition = new ExportCondition { Column = column, Operator = filter.Operator };
                if (ExportFilter.TakesNoValue(filter.Operator))
                {
                    conditions.Add(condition);
                    continue;
                }

                if (ExportFilter.IsTextOperator(filter.Operator))
                {
                    if (!ExportQueryBuilder.CanUseLike(column))
                    {
                        problems.Add(where + "'" + ExportFilter.Describe(filter.Operator) + "' works on text columns only; " + column.Name + " is " + column.DisplayType + ".");
                        continue;
                    }

                    if (string.IsNullOrEmpty(filter.Value))
                    {
                        problems.Add(where + "enter the text to look for.");
                        continue;
                    }

                    condition.Value = filter.Value;
                    conditions.Add(condition);
                    continue;
                }

                if (!ExportQueryBuilder.CanCompare(column))
                {
                    problems.Add(where + column.Name + " (" + column.DisplayType + ") cannot be compared with a value; use 'is empty' or 'is not empty'.");
                    continue;
                }

                object value;
                string error = ConvertFilterValue(converter, column, filter.Value, notes, where, out value);
                if (error != null)
                {
                    problems.Add(where + error);
                    continue;
                }

                condition.Value = value;
                if (filter.Operator == ExportFilterOperator.Between)
                {
                    object upper;
                    error = ConvertFilterValue(converter, column, filter.Value2, notes, where + "second value: ", out upper);
                    if (error != null)
                    {
                        problems.Add(where + "second value: " + error);
                        continue;
                    }

                    condition.Value2 = upper;
                }

                conditions.Add(condition);
            }

            var order = new List<ExportOrder>();
            var sorted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ExportSort sort in selection.Sort ?? new List<ExportSort>())
            {
                TableColumnInfo column = Find(table, sort.Column);
                if (column == null)
                {
                    problems.Add(prefix + "sort column " + (sort.Column ?? "?") + " does not exist.");
                    continue;
                }

                if (!ExportQueryBuilder.CanSort(column))
                {
                    problems.Add(prefix + column.Name + " (" + column.DisplayType + ") cannot be sorted.");
                    continue;
                }

                if (sorted.Add(column.Name))
                {
                    order.Add(new ExportOrder { Column = column, Descending = sort.Descending });
                }
            }

            return new ExportQuery
            {
                Table = table,
                Columns = columns,
                Conditions = conditions,
                MatchAll = selection.MatchAllFilters,
                Order = order,
                ClrTypesAsBinary = clrAsBinary,
                CommandTimeoutSeconds = Math.Max(0, timeoutSeconds)
            };
        }

        private static string ConvertFilterValue(ImportValueConverter converter, TableColumnInfo column, string text, IList<string> notes, string where, out object value)
        {
            value = null;
            if (string.IsNullOrWhiteSpace(text) && !ImportValueConverter.IsTextType(column.TypeName))
            {
                return "enter a value.";
            }

            ImportValueResult result = converter.Convert(text ?? string.Empty, column);
            switch (result.Kind)
            {
                case ImportValueKind.Value:
                    if (!string.IsNullOrEmpty(result.Warning))
                    {
                        notes.Add(where + result.Warning);
                    }

                    value = result.Value;
                    return null;
                case ImportValueKind.Empty:
                    // An empty text value compares with the empty string ('' is not NULL).
                    value = string.Empty;
                    return null;
                case ImportValueKind.Error:
                    return result.Error;
                default:
                    return "enter a literal value.";
            }
        }

        private static TableColumnInfo Find(TableSchemaInfo table, string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }

            return table.Columns.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.Ordinal))
                   ?? table.Columns.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        // ------------------------------------------------------------------ plan

        public async Task<OperationResult<ExportPlan>> PlanAsync(ExportRequest request, CancellationToken cancellationToken)
        {
            Guard.NotNull(request, nameof(request));
            if (!request.FileStamp.HasValue)
            {
                request.FileStamp = _clock.Now;
            }

            Prepared prepared = await PrepareAsync(request, cancellationToken).ConfigureAwait(false);
            return OperationResult<ExportPlan>.Success(prepared.Plan);
        }

        /// <summary>Everything needed to run an export, checked; nothing is written.</summary>
        private async Task<Prepared> PrepareAsync(ExportRequest request, CancellationToken cancellationToken)
        {
            var prepared = new Prepared { Request = request };
            ExportPlan plan = prepared.Plan;
            ExportFileOptions options = request.Options ?? new ExportFileOptions();
            request.Options = options;
            ActiveConnection connection = _activeConnection.Current;
            if (connection == null)
            {
                plan.Problems.Add(NotConnected);
                return prepared;
            }

            plan.ServerName = ServerNameOf(connection);
            plan.DatabaseName = request.DatabaseName;
            prepared.ProfileName = connection.ProfileName;
            string refusal = CheckDatabase(request.DatabaseName);
            if (refusal != null)
            {
                plan.Problems.Add(refusal);
                return prepared;
            }

            plan.IsProduction = IsProduction(request.DatabaseName);
            refusal = await AuthorizeAsync(plan.IsProduction, request.DatabaseName, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                plan.Problems.Add(refusal);
                return prepared;
            }

            List<ExportTableSelection> selections = (request.Tables ?? new List<ExportTableSelection>()).Where(t => t != null).ToList();
            if (selections.Count == 0)
            {
                plan.Problems.Add("Select at least one table to export.");
            }
            else if (selections.Count > ExportRequest.MaxTables)
            {
                plan.Problems.Add("Export at most " + ExportRequest.MaxTables + " tables at a time.");
            }

            string[] duplicates = selections.GroupBy(t => t.FullName, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToArray();
            if (duplicates.Length > 0)
            {
                plan.Problems.Add("Each table can be selected once: " + string.Join(", ", duplicates) + ".");
            }

            // Option problems do not stop the table checks, so the user sees every problem at once.
            bool selectionInvalid = plan.Problems.Count > 0;
            CheckOptions(options, plan);
            if (selectionInvalid || !Enum.IsDefined(typeof(ExportFileFormat), options.Format) || !Enum.IsDefined(typeof(ExportContent), options.Content))
            {
                return prepared;
            }

            string connectionString = ConnectionStringFor(request.DatabaseName);
            prepared.ConnectionString = connectionString;
            bool includeData = options.Content != ExportContent.StructureOnly;
            bool includeStructure = options.Content != ExportContent.DataOnly;
            bool sqlData = includeData && options.Format == ExportFileFormat.SqlInsert;
            foreach (ExportTableSelection selection in selections)
            {
                var table = new PreparedTable { Selection = selection.Clone() };
                try
                {
                    table.Info = await _tables.GetTableAsync(connectionString, selection.Schema, selection.Name, cancellationToken).ConfigureAwait(false);
                    if (table.Info == null)
                    {
                        plan.Problems.Add("The table " + selection.FullName + " does not exist in " + request.DatabaseName + " or is not visible to this login.");
                        continue;
                    }

                    if (includeStructure)
                    {
                        table.Definition = await _definitions.ReadAsync(connectionString, selection.Schema, selection.Name, cancellationToken).ConfigureAwait(false);
                        if (table.Definition == null)
                        {
                            plan.Problems.Add("The structure of " + selection.FullName + " could not be read.");
                            continue;
                        }
                    }
                }
                catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
                {
                    _logger.Warning("Reading the table {Table} for an export failed: {Error}", selection.FullName, FirstLine(ex.Message));
                    plan.Problems.Add("The table " + selection.FullName + " could not be read: " + FirstLine(ex.Message));
                    continue;
                }

                var notes = new List<string>();
                table.Query = BuildQuery(table.Info, table.Selection, sqlData, request.CommandTimeoutSeconds, plan.Problems, notes);
                foreach (string note in notes)
                {
                    plan.Warnings.Add(note);
                }

                table.Columns = table.Query.Columns.Select(ToExportColumn).ToArray();
                table.FilterDescription = DescribeFilter(table.Selection);
                if (sqlData && table.Columns.Length > 0 && table.Columns.All(c => !c.CanInsert || (c.IsIdentity && !options.KeepIdentityValues)))
                {
                    plan.Problems.Add(table.Info.FullName + ": none of the selected columns can be inserted (they are computed, rowversion, generated or identity columns). Select other columns or another format.");
                }

                if ((sqlData || includeStructure) && HasLineBreak(table.Info))
                {
                    plan.Problems.Add(table.Info.FullName + ": the table or a column name contains a line break, which cannot be written safely in a SQL script. Choose Excel, CSV, JSON or XML with data only.");
                }

                if (includeStructure && table.Definition != null)
                {
                    table.StructureBatches = TableScriptGenerator.ScriptTable(table.Definition);
                    table.ForeignKeyBatches = TableScriptGenerator.ScriptForeignKeys(table.Definition);
                    table.StructureNotes = TableScriptGenerator.Notes(table.Definition);
                    if (table.StructureBatches.Concat(table.ForeignKeyBatches).Any(SqlLiteralFormatter.ContainsSeparatorLine))
                    {
                        plan.Problems.Add(table.Info.FullName + ": a definition (default, check constraint, computed column or index filter) contains a line that starts with GO, which would split the script. Export the data only, or script this table in SSMS.");
                    }
                }

                prepared.Tables.Add(table);
            }

            if (plan.Problems.Count > 0)
            {
                return prepared;
            }

            if (includeData && options.Format == ExportFileFormat.Excel && prepared.Tables.Any(t => t.Info.RowCount.HasValue && t.Info.RowCount.Value >= XlsxExportWriter.MaxSheetRows))
            {
                plan.Warnings.Add("Some tables have more rows than an Excel sheet holds (1,048,575 plus the header); they continue on further sheets.");
            }

            PlanFiles(prepared, options, request.FileStamp ?? _clock.Now);
            return prepared;
        }

        private static void CheckOptions(ExportFileOptions options, ExportPlan plan)
        {
            if (!Enum.IsDefined(typeof(ExportFileFormat), options.Format))
            {
                plan.Problems.Add("Choose an export format.");
            }

            if (!Enum.IsDefined(typeof(ExportContent), options.Content))
            {
                plan.Problems.Add("Choose what to export (data, structure, or both).");
            }

            if (options.Format == ExportFileFormat.Csv)
            {
                if (options.Delimiter == '"' || options.Delimiter == '\r' || options.Delimiter == '\n' || options.Delimiter == '\0')
                {
                    plan.Problems.Add("The CSV delimiter cannot be a quote or a line break.");
                }

                if (!string.IsNullOrEmpty(options.NullText) && (options.NullText.IndexOf(options.Delimiter) >= 0 || options.NullText.IndexOf('"') >= 0 || options.NullText.IndexOfAny(new[] { '\r', '\n' }) >= 0))
                {
                    plan.Problems.Add("The text for NULL cannot contain the delimiter, a quote or a line break.");
                }

                string encoding = (options.EncodingName ?? "utf-8").ToLowerInvariant();
                if (encoding != "utf-8" && encoding != "utf-8-nobom" && encoding != "utf-16" && encoding != "windows-1252")
                {
                    plan.Problems.Add("Choose UTF-8, UTF-8 without BOM, UTF-16 or Windows-1252 as the encoding.");
                }
            }

            if (options.Format == ExportFileFormat.SqlInsert)
            {
                if (options.RowsPerInsert < ExportFileOptions.MinRowsPerInsert || options.RowsPerInsert > ExportFileOptions.MaxRowsPerInsert)
                {
                    plan.Problems.Add("Rows per INSERT must be between 1 and 1,000 (the SQL Server limit for VALUES).");
                }

                if (options.StatementsPerBatch < ExportFileOptions.MinStatementsPerBatch || options.StatementsPerBatch > ExportFileOptions.MaxStatementsPerBatch)
                {
                    plan.Problems.Add("Statements per batch must be between 1 and 10,000.");
                }
            }

            if (string.IsNullOrWhiteSpace(options.DestinationFolder))
            {
                plan.Problems.Add("Choose the folder to export to.");
                return;
            }

            try
            {
                if (!Path.IsPathRooted(options.DestinationFolder))
                {
                    plan.Problems.Add("Choose a complete folder path (for example C:\\Exports).");
                    return;
                }

                plan.DestinationFolder = Path.GetFullPath(options.DestinationFolder);
                if (File.Exists(plan.DestinationFolder))
                {
                    plan.Problems.Add("The destination is a file, not a folder: " + plan.DestinationFolder);
                }
                else if (!Directory.Exists(plan.DestinationFolder))
                {
                    plan.CreatesFolder = true;
                }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException || ex is System.Security.SecurityException)
            {
                plan.Problems.Add("The folder name is not valid: " + ex.Message);
            }
        }

        /// <summary>Decides the files: one per table (or one workbook / script for all tables) plus structure scripts.</summary>
        private static void PlanFiles(Prepared prepared, ExportFileOptions options, DateTime stamp)
        {
            ExportPlan plan = prepared.Plan;
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string time = stamp.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string database = SafeFilePart(prepared.Request.DatabaseName);
            bool includeData = options.Content != ExportContent.StructureOnly;
            bool includeStructure = options.Content != ExportContent.DataOnly;
            bool single = options.SingleFile && prepared.Tables.Count > 1 && (options.Format == ExportFileFormat.Excel || options.Format == ExportFileFormat.SqlInsert);

            Func<string, string, ExportFileFormat, ExportFileKind, IEnumerable<PreparedTable>, ExportPlannedFile> add = (stem, extension, format, kind, tables) =>
            {
                string name = UniqueName(stem, extension, names);
                var file = new ExportPlannedFile
                {
                    FileName = name,
                    FullPath = Path.Combine(plan.DestinationFolder, name),
                    Format = format,
                    Kind = kind,
                    Tables = tables.Select(t => t.Info.FullName).ToList()
                };
                file.Exists = File.Exists(file.FullPath);
                plan.Files.Add(file);
                foreach (PreparedTable table in tables)
                {
                    table.Files.Add(file);
                }

                return file;
            };

            if (single)
            {
                string stem = database + "_export_" + time;
                if (options.Format == ExportFileFormat.SqlInsert && includeData)
                {
                    add(stem, ".sql", ExportFileFormat.SqlInsert, includeStructure ? ExportFileKind.StructureAndData : ExportFileKind.Data, prepared.Tables);
                }
                else
                {
                    if (includeData)
                    {
                        add(stem, ExportFileOptions.ExtensionOf(options.Format), options.Format, ExportFileKind.Data, prepared.Tables);
                    }

                    if (includeStructure)
                    {
                        add(stem + ".schema", ".sql", ExportFileFormat.SqlInsert, ExportFileKind.Structure, prepared.Tables);
                    }
                }

                return;
            }

            foreach (PreparedTable table in prepared.Tables)
            {
                string stem = database + "." + SafeFilePart(table.Info.Schema) + "." + SafeFilePart(table.Info.Name) + "_" + time;
                var one = new[] { table };
                if (options.Format == ExportFileFormat.SqlInsert && includeData)
                {
                    add(stem, ".sql", ExportFileFormat.SqlInsert, includeStructure ? ExportFileKind.StructureAndData : ExportFileKind.Data, one);
                    continue;
                }

                if (includeData)
                {
                    add(stem, ExportFileOptions.ExtensionOf(options.Format), options.Format, ExportFileKind.Data, one);
                }

                if (includeStructure)
                {
                    add(stem + ".schema", ".sql", ExportFileFormat.SqlInsert, ExportFileKind.Structure, one);
                }
            }
        }

        /// <summary>Characters Windows does not allow in file names (listed so the rule is the same on every platform).</summary>
        private const string InvalidFileNameChars = "<>:\"/\\|?*";

        internal static string SafeFilePart(string text)
        {
            var builder = new StringBuilder();
            foreach (char c in text ?? string.Empty)
            {
                builder.Append(InvalidFileNameChars.IndexOf(c) >= 0 || Path.GetInvalidFileNameChars().Contains(c) || char.IsControl(c) ? '_' : c);
            }

            string result = builder.ToString().Trim().Trim('.');
            if (result.Length == 0)
            {
                result = "_";
            }

            return result.Length > 60 ? result.Substring(0, 60) : result;
        }

        private static string UniqueName(string stem, string extension, HashSet<string> names)
        {
            string name = stem + extension;
            int counter = 2;
            while (!names.Add(name))
            {
                name = stem + "_" + counter.ToString(CultureInfo.InvariantCulture) + extension;
                counter++;
            }

            return name;
        }

        // ------------------------------------------------------------------ export

        public async Task<ExportResult> ExportAsync(ExportRequest request, IProgress<ExportProgress> progress, CancellationToken cancellationToken)
        {
            Guard.NotNull(request, nameof(request));
            if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
            {
                return Refused(request, "An export is already running. Wait for it to finish.");
            }

            RaiseRunningChanged();
            try
            {
                ExportRequest copy = request.Clone();
                if (!copy.FileStamp.HasValue)
                {
                    copy.FileStamp = _clock.Now;
                }

                return await Task.Run(() => RunAsync(copy, progress, cancellationToken), CancellationToken.None).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Cancelled while the tables were being checked: nothing was written.
                ExportResult cancelled = Refused(request, "The export was cancelled before any file was written.");
                cancelled.Status = DataOperationStatus.Cancelled;
                return cancelled;
            }
            catch (Exception ex)
            {
                // Unexpected: logged without values (type, redacted message and stack trace).
                _logger.Error("Export failed unexpectedly: {ErrorType}: {Error}{NewLine}{StackTrace}", ex.GetType().Name, DataValueRedactor.Redact(FirstLine(ex.Message)), Environment.NewLine, ex.StackTrace);
                ExportResult failed = Refused(request, "The export failed unexpectedly: " + DataValueRedactor.Redact(FirstLine(ex.Message)));
                failed.Refused = false;
                return failed;
            }
            finally
            {
                Volatile.Write(ref _running, 0);
                RaiseRunningChanged();
            }
        }

        private async Task<ExportResult> RunAsync(ExportRequest request, IProgress<ExportProgress> progress, CancellationToken cancellationToken)
        {
            Prepared prepared = await PrepareAsync(request, cancellationToken).ConfigureAwait(false);
            ExportPlan plan = prepared.Plan;
            if (!plan.CanExport)
            {
                ExportResult refused = Refused(request, string.Join(" ", plan.Problems.Take(5)) + (plan.Problems.Count > 5 ? " (and " + (plan.Problems.Count - 5) + " more problem(s))" : string.Empty));
                refused.ServerName = plan.ServerName;
                refused.IsProduction = plan.IsProduction;
                return refused;
            }

            ExportFileOptions options = request.Options;
            ExportPlannedFile[] existing = plan.ExistingFiles.ToArray();
            if (existing.Length > 0 && !options.OverwriteExisting)
            {
                ExportResult refused = Refused(request, existing.Length + " file(s) already exist in " + plan.DestinationFolder + " (for example " + existing[0].FileName
                                                        + "). Choose \"Replace existing files\" or another folder.");
                refused.ServerName = plan.ServerName;
                return refused;
            }

            var result = new ExportResult
            {
                Id = Guid.NewGuid(),
                ServerName = plan.ServerName,
                DatabaseName = request.DatabaseName,
                IsProduction = plan.IsProduction,
                Options = options.Clone(),
                DestinationFolder = plan.DestinationFolder,
                StartedUtc = _clock.UtcNow,
                ExecutedBy = _currentUser.UserName
            };
            foreach (string warning in plan.Warnings)
            {
                result.Warnings.Add(warning);
            }

            var watch = Stopwatch.StartNew();
            try
            {
                Directory.CreateDirectory(plan.DestinationFolder);
                if (plan.CreatesFolder)
                {
                    Log(result, "Information", "Created the folder " + plan.DestinationFolder + ".");
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException)
            {
                result.Status = DataOperationStatus.Failed;
                result.Message = "The folder " + plan.DestinationFolder + " could not be created: " + ex.Message;
                result.Refused = true;
                Log(result, "Error", result.Message);
                return result;
            }

            // History and audit: one record per table.
            bool historyStarted = _appDatabase.IsConfigured;
            if (!historyStarted)
            {
                result.HistoryError = "The export is not recorded because the application database is not configured.";
            }

            for (int i = 0; i < prepared.Tables.Count; i++)
            {
                PreparedTable table = prepared.Tables[i];
                table.Result = new ExportTableResult
                {
                    HistoryId = Guid.NewGuid(),
                    Table = table.Info.FullName,
                    ColumnCount = table.Columns.Length,
                    Filtered = table.Selection.IsFiltered,
                    FilterDescription = table.FilterDescription,
                    Files = table.Files.Select(f => f.FileName).ToList()
                };
                result.Tables.Add(table.Result);
                table.Record = NewRecord(result, table, i + 1, prepared.Tables.Count);
                if (historyStarted)
                {
                    try
                    {
                        await _history.StartAsync(table.Record, cancellationToken).ConfigureAwait(false);
                        table.HistoryStarted = true;
                    }
                    catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
                    {
                        _logger.Warning(ex, "Recording export {ExportId} in the history failed", result.Id);
                        result.HistoryError = "The export could not be recorded in the application database: " + FirstLine(ex.Message);
                        historyStarted = false;
                    }
                }
            }

            string auditDetails = AuditDetails(result, prepared);
            await _audit.RecordAsync(AuditCategories.DataExport, "ExportData", AuditOutcomes.Info, "Started; " + auditDetails).ConfigureAwait(false);
            _logger.Information("Export {ExportId} from {Server}/{Database} started: {Tables} table(s), {Format}, {Content}, {Files} file(s) to {Folder}",
                result.Id, result.ServerName, result.DatabaseName, prepared.Tables.Count, options.Format, options.Content, plan.Files.Count, plan.DestinationFolder);
            Log(result, "Information", "Export of " + prepared.Tables.Count + " table(s) from " + result.ServerName + " / " + result.DatabaseName + " as "
                                       + ExportFileOptions.Describe(options.Format) + " (" + ExportFileOptions.Describe(options.Content).ToLowerInvariant() + ") to " + plan.DestinationFolder + ".");

            // Files in order; the export stops at the first failure.
            string stopReason = null;
            bool cancelled = false;
            long totalRows = 0;
            foreach (ExportPlannedFile file in plan.Files)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    cancelled = true;
                    stopReason = "Cancelled.";
                    break;
                }

                FileOutcome outcome = await WriteFileAsync(prepared, file, result, progress, totalRows, cancellationToken).ConfigureAwait(false);
                totalRows = result.TotalRows;
                if (outcome.Cancelled)
                {
                    cancelled = true;
                    stopReason = "Cancelled while writing " + file.FileName + ".";
                    break;
                }

                if (outcome.Error != null)
                {
                    stopReason = outcome.Error;
                    break;
                }
            }

            // Table outcomes.
            foreach (PreparedTable table in prepared.Tables)
            {
                ExportTableResult tableResult = table.Result;
                bool complete = table.Files.All(f => result.Files.Any(r => string.Equals(r.FileName, f.FileName, StringComparison.OrdinalIgnoreCase)));
                if (complete)
                {
                    tableResult.Status = DataOperationStatus.Succeeded;
                    tableResult.Message = (options.Content == ExportContent.StructureOnly ? "Structure exported" : Count(tableResult.Rows) + " row(s) exported")
                                          + " to " + string.Join(", ", tableResult.Files) + ".";
                }
                else
                {
                    if (tableResult.Status == DataOperationStatus.Running || tableResult.Status == DataOperationStatus.Succeeded)
                    {
                        tableResult.Status = cancelled ? DataOperationStatus.Cancelled : DataOperationStatus.Failed;
                        tableResult.Message = cancelled ? "Cancelled; the file was not completed." : "Not exported: the export stopped before its file was completed.";
                    }

                    // Rows written to a file that was deleted were not exported.
                    tableResult.Rows = 0;
                }
            }

            watch.Stop();
            result.Duration = watch.Elapsed;
            int succeeded = result.Tables.Count(t => t.Status == DataOperationStatus.Succeeded);
            if (cancelled)
            {
                result.Status = DataOperationStatus.Cancelled;
                result.Message = "The export was cancelled. " + succeeded + " of " + result.Tables.Count + " table(s) completed; files that were not complete were deleted.";
            }
            else if (stopReason != null)
            {
                result.Status = succeeded > 0 ? DataOperationStatus.PartiallyCompleted : DataOperationStatus.Failed;
                result.Message = "The export stopped: " + stopReason + " " + succeeded + " of " + result.Tables.Count + " table(s) completed; the incomplete file was deleted.";
            }
            else
            {
                result.Status = result.Warnings.Count > 0 ? DataOperationStatus.CompletedWithWarnings : DataOperationStatus.Succeeded;
                result.Message = "Export completed: " + Count(result.TotalRows) + " row(s) from " + result.Tables.Count + " table(s) in " + result.Files.Count + " file(s).";
            }

            Log(result, result.Status == DataOperationStatus.Failed ? "Error" : result.Status == DataOperationStatus.Succeeded ? "Information" : "Warning", result.Message);

            // History completion.
            foreach (PreparedTable table in prepared.Tables.Where(t => t.HistoryStarted))
            {
                ExportTableResult tableResult = table.Result;
                DataOperationRecord record = table.Record;
                ExportFileResult primary = result.Files.FirstOrDefault(f => tableResult.Files.Count > 0 && string.Equals(f.FileName, tableResult.Files[0], StringComparison.OrdinalIgnoreCase));
                record.Status = tableResult.Status;
                record.StatusMessage = tableResult.Message;
                record.RowsRead = tableResult.Rows;
                record.RowsReturned = tableResult.Rows;
                record.ErrorNumber = tableResult.ErrorNumber;
                record.ErrorMessage = tableResult.Status == DataOperationStatus.Failed ? tableResult.Message : null;
                record.FileSha256 = primary == null ? null : primary.Sha256;
                record.FileSizeBytes = primary == null ? (long?)null : primary.SizeBytes;
                record.CompletedUtc = _clock.UtcNow;
                try
                {
                    await _history.CompleteAsync(record, CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
                {
                    _logger.Warning(ex, "Saving the result of export {ExportId} failed", result.Id);
                    result.HistoryError = "The result could not be saved in the application database: " + FirstLine(ex.Message);
                }
            }

            string auditOutcome = result.Status == DataOperationStatus.Succeeded || result.Status == DataOperationStatus.CompletedWithWarnings ? AuditOutcomes.Success : AuditOutcomes.Failure;
            await _audit.RecordAsync(AuditCategories.DataExport, "ExportData", auditOutcome, string.Format(CultureInfo.InvariantCulture,
                "{0}; {1}; Rows={2}; Files={3}; Completed={4}", result.Status, auditDetails, result.TotalRows, result.Files.Count, succeeded)).ConfigureAwait(false);
            _logger.Information("Export {ExportId} finished: {Status}, {Rows} row(s), {Tables} of {TableCount} table(s), {Files} file(s) in {Duration}",
                result.Id, result.Status, result.TotalRows, succeeded, result.Tables.Count, result.Files.Count, result.Duration);
            return result;
        }

        /// <summary>Writes one file to name.partial and renames it when complete. Never throws for SQL or file errors.</summary>
        private async Task<FileOutcome> WriteFileAsync(Prepared prepared, ExportPlannedFile file, ExportResult result, IProgress<ExportProgress> progress, long rowsBefore, CancellationToken cancellationToken)
        {
            ExportFileOptions options = prepared.Request.Options;
            string partial = file.FullPath + PartialSuffix;
            var outcome = new FileOutcome();
            PreparedTable current = null;
            IExportWriter writer = null;
            string producer = ReportService.ProductName + (string.IsNullOrEmpty(_appVersion) ? string.Empty : " " + _appVersion);
            List<PreparedTable> tables = prepared.Tables.Where(t => t.Files.Contains(file)).ToList();
            Log(result, "Information", "Writing " + file.FileName + " (" + DescribeKind(file.Kind) + ", " + tables.Count + " table(s)).");
            try
            {
                var stream = new FileStream(partial, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16);
                writer = _writers.Create(file.Format, stream, options, producer);
                long total = rowsBefore;
                for (int i = 0; i < tables.Count; i++)
                {
                    current = tables[i];
                    var context = new ExportTableContext
                    {
                        ServerName = result.ServerName,
                        DatabaseName = result.DatabaseName,
                        Schema = current.Info.Schema,
                        Name = current.Info.Name,
                        Columns = current.Columns,
                        StructureBatches = file.HasStructure ? current.StructureBatches : null,
                        ForeignKeyBatches = file.HasStructure ? current.ForeignKeyBatches : null,
                        StructureNotes = file.HasStructure ? current.StructureNotes : null,
                        IncludeData = file.HasData,
                        FilterDescription = current.FilterDescription,
                        ExportedUtc = result.StartedUtc
                    };
                    writer.BeginTable(context);
                    long rows = 0;
                    if (file.HasData)
                    {
                        var tableWatch = Stopwatch.StartNew();
                        long estimate = current.Selection.IsFiltered ? -1 : current.Info.RowCount.GetValueOrDefault(-1);
                        int number = prepared.Tables.IndexOf(current) + 1;
                        Report(progress, current, number, prepared.Tables.Count, 0, estimate, total, "Exporting " + current.Info.FullName + "...");
                        IExportWriter target = writer;
                        PreparedTable reporting = current;
                        long start = total;
                        ExportReadOutcome read = await _exporter.ReadAsync(prepared.ConnectionString, current.Query, values =>
                        {
                            target.WriteRow(values);
                            rows++;
                            if (rows % ProgressEveryRows == 0)
                            {
                                Report(progress, reporting, number, prepared.Tables.Count, rows, estimate, start + rows, null);
                            }
                        }, cancellationToken).ConfigureAwait(false);
                        tableWatch.Stop();
                        current.Result.Rows = rows;
                        current.Result.Duration = tableWatch.Elapsed;
                        total = start + rows;
                        if (read.Cancelled)
                        {
                            outcome.Cancelled = true;
                            current.Result.Status = DataOperationStatus.Cancelled;
                            current.Result.Message = "Cancelled after " + Count(rows) + " row(s); the file was not completed.";
                            break;
                        }

                        Report(progress, current, number, prepared.Tables.Count, rows, estimate, total, Count(rows) + " row(s) of " + current.Info.FullName + " exported.");
                        Log(result, "Information", Count(rows) + " row(s) of " + current.Info.FullName + " written to " + file.FileName + " in " + FormatDuration(tableWatch.Elapsed) + ".");
                    }

                    writer.EndTable(rows);
                }

                if (!outcome.Cancelled)
                {
                    writer.Complete();
                    IReadOnlyList<string> warnings = writer.Warnings;
                    writer.Dispose();
                    writer = null;
                    if (options.OverwriteExisting && File.Exists(file.FullPath))
                    {
                        File.Delete(file.FullPath);
                    }

                    File.Move(partial, file.FullPath);
                    var info = new FileInfo(file.FullPath);
                    var written = new ExportFileResult
                    {
                        FileName = file.FileName,
                        FullPath = file.FullPath,
                        Format = file.Format,
                        Kind = file.Kind,
                        SizeBytes = info.Length,
                        Sha256 = Sha256Of(file.FullPath),
                        Tables = file.Tables.ToList()
                    };
                    result.Files.Add(written);
                    foreach (string warning in warnings)
                    {
                        string text = file.FileName + ": " + warning;
                        result.Warnings.Add(text);
                        Log(result, "Warning", text);
                    }

                    Log(result, "Information", file.FileName + " written: " + FormatHelper.FormatBytes(written.SizeBytes) + ".");
                }
            }
            catch (Exception ex) when (ex is SqlException || ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException || ex is InvalidOperationException)
            {
                string message = Describe(ex, file);
                outcome.Error = message;
                if (current != null)
                {
                    current.Result.Status = DataOperationStatus.Failed;
                    current.Result.Message = message;
                    var sql = ex as SqlException;
                    current.Result.ErrorNumber = sql == null ? (int?)null : sql.Number;
                }

                _logger.Warning("Export {ExportId}: writing {File} failed: {ErrorType}: {Error}", result.Id, file.FileName, ex.GetType().Name, message);
                Log(result, "Error", message);
            }
            catch (OperationCanceledException)
            {
                outcome.Cancelled = true;
                if (current != null)
                {
                    current.Result.Status = DataOperationStatus.Cancelled;
                    current.Result.Message = "Cancelled; the file was not completed.";
                }
            }
            finally
            {
                if (writer != null)
                {
                    try
                    {
                        writer.Dispose();
                    }
                    catch (Exception ex) when (ex is IOException || ex is InvalidOperationException || ex is ObjectDisposedException)
                    {
                        _logger.Debug("Closing the incomplete export file {File} failed: {Error}", file.FileName, ex.Message);
                    }
                }

                if (outcome.Cancelled || outcome.Error != null)
                {
                    TryDelete(partial);
                }
            }

            if (outcome.Cancelled)
            {
                Log(result, "Warning", "Cancelled while writing " + file.FileName + "; the incomplete file was deleted.");
            }

            return outcome;
        }

        private static string Describe(Exception ex, ExportPlannedFile file)
        {
            var sql = ex as SqlException;
            if (sql != null)
            {
                return "SQL error " + sql.Number.ToString(CultureInfo.InvariantCulture) + " while reading for " + file.FileName + ": " + DataValueRedactor.Redact(FirstLine(sql.Message));
            }

            if (ex is IOException)
            {
                return "The file " + file.FileName + " could not be written: " + ex.Message + " Check the free disk space and that the file is not open in another program.";
            }

            if (ex is UnauthorizedAccessException || ex is System.Security.SecurityException)
            {
                return "Access to " + file.FullPath + " was denied: " + ex.Message;
            }

            return "Writing " + file.FileName + " failed: " + DataValueRedactor.Redact(FirstLine(ex.Message));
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
                _logger.Warning("The incomplete export file {File} could not be deleted: {Error}", Path.GetFileName(path), ex.Message);
            }
        }

        private static void Report(IProgress<ExportProgress> progress, PreparedTable table, int number, int count, long rows, long estimate, long total, string message)
        {
            if (progress == null)
            {
                return;
            }

            progress.Report(new ExportProgress
            {
                Table = table.Info.FullName,
                TableNumber = number,
                TableCount = count,
                TableRows = rows,
                TableRowsEstimate = estimate >= 0 ? estimate : (long?)null,
                TotalRows = total,
                Message = message
            });
        }

        internal static string Sha256Of(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16))
            {
                byte[] hash = sha.ComputeHash(stream);
                var text = new StringBuilder(64);
                foreach (byte b in hash)
                {
                    text.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                }

                return text.ToString();
            }
        }

        private DataOperationRecord NewRecord(ExportResult result, PreparedTable table, int number, int count)
        {
            ExportPlannedFile primary = table.Files.FirstOrDefault();
            return new DataOperationRecord
            {
                DataOperationId = table.Result.HistoryId,
                OperationType = DataOperationTypes.Export,
                ServerName = result.ServerName,
                DatabaseName = result.DatabaseName,
                ObjectName = table.Info.FullName,
                IsProduction = result.IsProduction,
                SourceName = primary == null ? null : primary.FileName,
                SourceFormat = primary == null ? null : primary.Format.ToString(),
                Mode = result.Options.Content.ToString(),
                BatchSize = result.Options.Format == ExportFileFormat.SqlInsert ? result.Options.RowsPerInsert : (int?)null,
                Status = DataOperationStatus.Running,
                Details = HistoryDetails(result, table, number, count),
                ExecutedBy = _currentUser.UserName,
                MachineName = _currentUser.MachineName,
                AppVersion = _appVersion,
                StartedUtc = result.StartedUtc,
                InterruptRunningBeforeUtc = _instanceStartedUtc ?? result.StartedUtc
            };
        }

        /// <summary>Names and options only; never row values or filter values.</summary>
        internal static string HistoryDetails(ExportResult result, PreparedTable table, int number, int count)
        {
            ExportFileOptions options = result.Options;
            var parts = new List<string>
            {
                "Export=" + result.Id.ToString("D"),
                "Table=" + number.ToString(CultureInfo.InvariantCulture) + " of " + count.ToString(CultureInfo.InvariantCulture),
                "Format=" + options.Format,
                "Content=" + options.Content,
                "Columns=" + string.Join(",", table.Columns.Select(c => c.Name)),
                "Filter=" + (table.FilterDescription ?? "none"),
                "Sort=" + (table.Query.Order.Count == 0 ? "none" : string.Join(",", table.Query.Order.Select(o => o.Column.Name + (o.Descending ? " desc" : " asc")))),
                "Files=" + string.Join(",", table.Files.Select(f => f.FileName)),
                "Folder=" + result.DestinationFolder
            };
            if (options.Format == ExportFileFormat.Csv)
            {
                parts.Add("Delimiter=" + (options.Delimiter == '\t' ? "tab" : options.Delimiter.ToString()));
                parts.Add("Encoding=" + options.EncodingName);
                parts.Add("Headers=" + options.IncludeHeaders);
            }

            if (options.Format == ExportFileFormat.SqlInsert)
            {
                parts.Add("RowsPerInsert=" + options.RowsPerInsert.ToString(CultureInfo.InvariantCulture));
                parts.Add("KeepIdentity=" + options.KeepIdentityValues);
            }

            string details = string.Join("; ", parts);
            return details.Length > 4000 ? details.Substring(0, 3997) + "..." : details;
        }

        private static string AuditDetails(ExportResult result, Prepared prepared)
        {
            string tables = string.Join(",", prepared.Tables.Select(t => t.Info.FullName));
            if (tables.Length > 1000)
            {
                tables = tables.Substring(0, 997) + "...";
            }

            return string.Format(CultureInfo.InvariantCulture, "Id={0}; Server={1}; Database={2}; Production={3}; Tables={4}; Filtered={5}; Format={6}; Content={7}; Folder={8}",
                result.Id, result.ServerName, result.DatabaseName, result.IsProduction, tables, prepared.Tables.Count(t => t.Selection.IsFiltered),
                result.Options.Format, result.Options.Content, result.DestinationFolder);
        }

        private ExportResult Refused(ExportRequest request, string message)
        {
            var result = new ExportResult
            {
                Id = Guid.NewGuid(),
                Status = DataOperationStatus.Failed,
                Message = message,
                DatabaseName = request.DatabaseName,
                Options = (request.Options ?? new ExportFileOptions()).Clone(),
                DestinationFolder = request.Options == null ? null : request.Options.DestinationFolder,
                StartedUtc = _clock.UtcNow,
                ExecutedBy = _currentUser.UserName,
                Refused = true
            };
            Log(result, "Error", message);
            _logger.Warning("Export refused: {Reason}", message);
            return result;
        }

        private void Log(ExportResult result, string level, string message)
        {
            lock (result.Log)
            {
                result.Log.Add(new ExportLogLine { TimeUtc = _clock.UtcNow, Level = level, Message = message });
            }
        }

        // ------------------------------------------------------------------ reports and history

        public ReportDocument BuildReport(ExportResult result)
        {
            return ExportReportBuilder.Build(result, new ReportContext
            {
                GeneratedUtc = _clock.UtcNow,
                GeneratedBy = _currentUser.UserName,
                Producer = ReportService.ProductName + (string.IsNullOrEmpty(_appVersion) ? string.Empty : " " + _appVersion),
                TimeZone = TimeZoneInfo.Local
            });
        }

        public async Task<OperationResult<string>> ExportReportAsync(ReportDocument document, ReportFormat format, string filePath, CancellationToken cancellationToken)
        {
            Guard.NotNull(document, nameof(document));
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return OperationResult<string>.Failure("Choose a file to export to.");
            }

            string refusal = await _authorization.AuthorizeAsync(AppPermission.ExportReports, Path.GetFileName(filePath), cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult<string>.Failure(refusal);
            }

            string path;
            try
            {
                path = Path.GetFullPath(filePath);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
            {
                return OperationResult<string>.Failure("The file name is not valid: " + ex.Message);
            }

            string details = string.Format(CultureInfo.InvariantCulture, "Kind=Export; Title={0}; Format={1}; File={2}", document.Title, format, Path.GetFileName(path));
            try
            {
                byte[] content = await Task.Run(() => ReportService.Render(document, format), cancellationToken).ConfigureAwait(false);
                string folder = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(folder))
                {
                    Directory.CreateDirectory(folder);
                }

                using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
                {
                    await stream.WriteAsync(content, 0, content.Length, cancellationToken).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException)
            {
                _logger.Warning(ex, "Exporting the export report to {File} failed", Path.GetFileName(path));
                await _audit.RecordAsync(AuditCategories.Report, "Export", AuditOutcomes.Failure, details).ConfigureAwait(false);
                return OperationResult<string>.Failure("The report could not be written to " + path + ": " + ex.Message
                                                       + (ex is IOException ? " If the file is open in another program (for example Excel), close it and try again." : string.Empty));
            }

            _logger.Information("Export report written as {Format} to {File}", format, Path.GetFileName(path));
            await _audit.RecordAsync(AuditCategories.Report, "Export", AuditOutcomes.Success, details).ConfigureAwait(false);
            return OperationResult<string>.Success(path, "Report exported to " + path + ".");
        }

        public async Task<OperationResult<IReadOnlyList<DataOperationRecord>>> SearchHistoryAsync(DataOperationSearchCriteria criteria, CancellationToken cancellationToken)
        {
            criteria = criteria ?? new DataOperationSearchCriteria { OperationType = DataOperationTypes.Export };
            if (!_appDatabase.IsConfigured)
            {
                return OperationResult<IReadOnlyList<DataOperationRecord>>.Failure("Exports are not recorded because the application database is not configured.");
            }

            string refusal = await _authorization.AuthorizeAsync(AppPermission.ViewReports, "export history", cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult<IReadOnlyList<DataOperationRecord>>.Failure(refusal);
            }

            try
            {
                IReadOnlyList<DataOperationRecord> records = await _history.SearchAsync(criteria, cancellationToken).ConfigureAwait(false);
                return OperationResult<IReadOnlyList<DataOperationRecord>>.Success(records);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Reading the export history failed");
                return OperationResult<IReadOnlyList<DataOperationRecord>>.Failure("The export history could not be read: " + FirstLine(ex.Message));
            }
        }

        // ------------------------------------------------------------------ helpers

        private async Task<string> AuthorizeAsync(bool production, string databaseName, CancellationToken cancellationToken)
        {
            string refusal = await _authorization.AuthorizeAsync(AppPermission.ExportData, databaseName, cancellationToken).ConfigureAwait(false);
            if (refusal == null && production)
            {
                refusal = await _authorization.AuthorizeProductionAsync(ProductionOperation.DataExport, databaseName, cancellationToken).ConfigureAwait(false);
            }

            return refusal;
        }

        private bool IsProduction(string databaseName)
        {
            ActiveConnection connection = _activeConnection.Current;
            return connection != null && _productionDetector.AssessDatabase(connection.Settings, databaseName).IsProduction;
        }

        private string CheckDatabase(string databaseName)
        {
            if (_activeConnection.Current == null)
            {
                return NotConnected;
            }

            if (string.IsNullOrWhiteSpace(databaseName))
            {
                return "Select the database to export from.";
            }

            return RefusalFor(databaseName);
        }

        private string RefusalFor(string databaseName)
        {
            if (RestorePathRules.IsSystemDatabase(databaseName))
            {
                return databaseName + " is a system database. The tool does not export from system databases.";
            }

            string appServer, appDatabase;
            _appDatabase.GetTarget(out appServer, out appDatabase);
            if (!string.IsNullOrEmpty(appDatabase) && string.Equals(appDatabase, databaseName, StringComparison.OrdinalIgnoreCase))
            {
                return databaseName + " is the tool's own application database; its history is exported from the history and report pages.";
            }

            return null;
        }

        /// <summary>A connection string for a database of the active server (never logged or displayed).</summary>
        private string ConnectionStringFor(string databaseName)
        {
            var builder = new SqlConnectionStringBuilder(_activeConnection.BuildConnectionString(ConnectionPurpose.Work)) { InitialCatalog = databaseName };
            return builder.ConnectionString;
        }

        private static string ServerNameOf(ActiveConnection connection)
        {
            return connection.ServerInfo != null && !string.IsNullOrEmpty(connection.ServerInfo.ServerName)
                ? connection.ServerInfo.ServerName
                : connection.Settings.DisplayServer;
        }

        public static ExportColumn ToExportColumn(TableColumnInfo column)
        {
            return new ExportColumn
            {
                Name = column.Name,
                TypeName = column.TypeName,
                DisplayType = column.DisplayType,
                Scale = column.Scale,
                IsIdentity = column.IsIdentity,
                CanInsert = column.CanImport,
                IsClrType = ExportQueryBuilder.IsClrType(column.TypeName)
            };
        }

        private static bool HasLineBreak(TableSchemaInfo table)
        {
            return table.Schema.IndexOfAny(new[] { '\r', '\n' }) >= 0 || table.Name.IndexOfAny(new[] { '\r', '\n' }) >= 0
                   || table.Columns.Any(c => c.Name.IndexOfAny(new[] { '\r', '\n' }) >= 0);
        }

        public static string DescribeKind(ExportFileKind kind)
        {
            switch (kind)
            {
                case ExportFileKind.Structure:
                    return "structure script";
                case ExportFileKind.StructureAndData:
                    return "structure and data";
                default:
                    return "data";
            }
        }

        internal static string Count(long value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        internal static string FormatDuration(TimeSpan duration)
        {
            return duration.TotalSeconds < 1 ? ((int)duration.TotalMilliseconds).ToString(CultureInfo.InvariantCulture) + " ms"
                : duration.TotalMinutes < 1 ? duration.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + " s"
                : ((int)duration.TotalMinutes).ToString(CultureInfo.InvariantCulture) + " min " + duration.Seconds.ToString(CultureInfo.InvariantCulture) + " s";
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

        private void RaiseRunningChanged()
        {
            RunningChanged?.Invoke(this, EventArgs.Empty);
        }

        internal sealed class PreparedTable
        {
            public ExportTableSelection Selection;
            public TableSchemaInfo Info;
            public ExportQuery Query;
            public ExportColumn[] Columns = new ExportColumn[0];
            public string FilterDescription;
            public TableDefinition Definition;
            public IReadOnlyList<string> StructureBatches;
            public IReadOnlyList<string> ForeignKeyBatches;
            public IReadOnlyList<string> StructureNotes;
            public List<ExportPlannedFile> Files = new List<ExportPlannedFile>();
            public ExportTableResult Result;
            public DataOperationRecord Record;
            public bool HistoryStarted;
        }

        private sealed class Prepared
        {
            public ExportRequest Request;
            public string ProfileName;
            public string ConnectionString;
            public ExportPlan Plan = new ExportPlan();
            public List<PreparedTable> Tables = new List<PreparedTable>();
        }

        private sealed class FileOutcome
        {
            public bool Cancelled;
            public string Error;
        }
    }
}
