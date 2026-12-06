using System;
using System.Collections.Generic;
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
using DatabaseBackupRestoreTool.Data.Import;
using DatabaseBackupRestoreTool.Data.Repositories;
using DatabaseBackupRestoreTool.Data.SqlServer;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>
    /// The Data Import workflow. Safety rules:
    /// <list type="bullet">
    /// <item>Only databases of the active connection's server; never system databases or the tool's own database.</item>
    /// <item>The ImportData permission, and on production the DBA role and the policy (like script execution).</item>
    /// <item>Validation changes nothing. The import runs only a validated plan, once, and only while the file (SHA-256),
    /// the table (object id and columns) and the connection are unchanged.</item>
    /// <item>Replace Data and production imports need typed confirmation; the policy can require a verified backup first.</item>
    /// <item>SQL INSERT files are parsed for their values; their statements are never executed.</item>
    /// <item>Logs, audit entries and the history never contain values from the file, passwords or connection strings.</item>
    /// </list>
    /// </summary>
    public sealed class DataImportService : IDataImportService
    {
        internal const int ProgressEveryRows = 2000;
        private const int MaxTrackedSummaries = 500;

        private readonly IActiveConnectionContext _activeConnection;
        private readonly IImportFileReaderFactory _readers;
        private readonly ISqlTableImporter _importer;
        private readonly ISqlBackupOperations _serverOperations;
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
        private readonly HashSet<Guid> _usedPlans = new HashSet<Guid>();
        private int _running;

        public DataImportService(
            IActiveConnectionContext activeConnection,
            IImportFileReaderFactory readers,
            ISqlTableImporter importer,
            ISqlBackupOperations serverOperations,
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
            _readers = Guard.NotNull(readers, nameof(readers));
            _importer = Guard.NotNull(importer, nameof(importer));
            _serverOperations = Guard.NotNull(serverOperations, nameof(serverOperations));
            _history = Guard.NotNull(history, nameof(history));
            _appDatabase = Guard.NotNull(appDatabase, nameof(appDatabase));
            _productionDetector = Guard.NotNull(productionDetector, nameof(productionDetector));
            _authorization = Guard.NotNull(authorization, nameof(authorization));
            _audit = Guard.NotNull(audit, nameof(audit));
            _currentUser = Guard.NotNull(currentUser, nameof(currentUser));
            _clock = Guard.NotNull(clock, nameof(clock));
            _logger = Guard.NotNull(logger, nameof(logger)).ForContext<DataImportService>();
            _appVersion = runtime == null ? null : runtime.Version;
            _instanceStartedUtc = runtime == null ? (DateTime?)null : runtime.StartedUtc;
            _backup = backup;
        }

        public event EventHandler RunningChanged;

        public bool IsRunning => Volatile.Read(ref _running) == 1;

        public ImportFileFormat? DetectFormat(string filePath)
        {
            return _readers.DetectFormat(filePath);
        }

        // ------------------------------------------------------------------ target, tables, file

        public async Task<OperationResult<ImportTarget>> LoadTargetAsync(CancellationToken cancellationToken)
        {
            ActiveConnection connection = _activeConnection.Current;
            if (connection == null)
            {
                return OperationResult<ImportTarget>.Failure(NotConnected);
            }

            try
            {
                string connectionString = _activeConnection.BuildConnectionString(ConnectionPurpose.Work);
                IReadOnlyList<BackupDatabaseItem> databases = await _serverOperations.ListDatabasesAsync(connectionString, cancellationToken).ConfigureAwait(false);
                var target = new ImportTarget
                {
                    ServerName = ServerNameOf(connection),
                    ProfileName = connection.ProfileName,
                    ConnectedDatabase = connection.DatabaseName,
                    Databases = databases
                        .Select(d => new ImportDatabaseItem
                        {
                            Name = d.Name,
                            State = d.State,
                            Refusal = RefusalFor(d.Name),
                            IsProduction = _productionDetector.AssessDatabase(connection.Settings, d.Name).IsProduction
                        })
                        .OrderBy(d => d.Refusal != null)
                        .ThenBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
                        .ToArray()
                };
                return OperationResult<ImportTarget>.Success(target);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Listing the databases for an import failed");
                return OperationResult<ImportTarget>.Failure("The server could not be queried: " + FirstLine(ex.Message));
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
                IReadOnlyList<ImportTableItem> tables = await _importer.ListTablesAsync(ConnectionStringFor(databaseName), cancellationToken).ConfigureAwait(false);
                return OperationResult<IReadOnlyList<ImportTableItem>>.Success(tables);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Listing the tables of {Database} failed", databaseName);
                return OperationResult<IReadOnlyList<ImportTableItem>>.Failure("The tables of " + databaseName + " could not be listed: " + FirstLine(ex.Message));
            }
        }

        public async Task<OperationResult<ImportTableDetails>> GetTableAsync(string databaseName, string schema, string table, CancellationToken cancellationToken)
        {
            string refusal = CheckDatabase(databaseName);
            if (refusal != null)
            {
                return OperationResult<ImportTableDetails>.Failure(refusal);
            }

            if (string.IsNullOrWhiteSpace(schema) || string.IsNullOrWhiteSpace(table))
            {
                return OperationResult<ImportTableDetails>.Failure("Select the destination table.");
            }

            try
            {
                TableSchemaInfo info = await _importer.GetTableAsync(ConnectionStringFor(databaseName), schema, table, cancellationToken).ConfigureAwait(false);
                if (info == null)
                {
                    return OperationResult<ImportTableDetails>.Failure("The table " + schema + "." + table + " does not exist in " + databaseName + " or is not visible to this login.");
                }

                return OperationResult<ImportTableDetails>.Success(new ImportTableDetails
                {
                    Table = info,
                    IsProduction = _productionDetector.AssessDatabase(_activeConnection.Current.Settings, databaseName).IsProduction,
                    Notes = DescribeTable(info)
                });
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Reading the table {Schema}.{Table} of {Database} failed", schema, table, databaseName);
                return OperationResult<ImportTableDetails>.Failure("The table could not be read: " + FirstLine(ex.Message));
            }
        }

        internal static IReadOnlyList<string> DescribeTable(TableSchemaInfo table)
        {
            var notes = new List<string>();
            if (table.PrimaryKey.Count > 0)
            {
                notes.Add("Primary key: " + string.Join(", ", table.PrimaryKey.Select(c => c.Name)) + ".");
            }
            else
            {
                notes.Add("The table has no primary key.");
            }

            TableColumnInfo identity = table.IdentityColumn;
            if (identity != null)
            {
                notes.Add("Identity column: " + identity.Name + " (SQL Server generates its values unless you keep the file's values).");
            }

            string[] notImportable = table.Columns.Where(c => !c.CanImport).Select(c => c.Name + " (" + c.NotImportableReason + ")").ToArray();
            if (notImportable.Length > 0)
            {
                notes.Add("Not imported: " + string.Join(", ", notImportable) + ".");
            }

            if (table.TriggerCount > 0)
            {
                notes.Add(table.TriggerCount + " enabled trigger(s) run for the imported rows.");
            }

            if (table.ReferencedByCount > 0)
            {
                notes.Add(table.ReferencedByCount + " foreign key(s) of other tables reference this table.");
            }

            if (table.IsSystemVersioned)
            {
                notes.Add("System-versioned (temporal) table: changed rows are kept in its history table.");
            }

            if (table.IsMemoryOptimized)
            {
                notes.Add("Memory-optimized table: not supported by the import.");
            }

            return notes;
        }

        public async Task<OperationResult<ImportFileInfo>> InspectFileAsync(ImportFileOptions options, CancellationToken cancellationToken)
        {
            Guard.NotNull(options, nameof(options));
            string problem = CheckFile(options);
            if (problem != null)
            {
                return OperationResult<ImportFileInfo>.Failure(problem);
            }

            try
            {
                ImportFileOptions copy = options.Clone();
                ImportFileInfo info = await Task.Run(() => _readers.Inspect(copy, ImportFileOptions.DefaultPreviewRows, cancellationToken), cancellationToken).ConfigureAwait(false);
                _logger.Information("Import file {File} inspected: {Format}, {Columns} column(s), {Rows} preview row(s)", info.FileName, info.Format, info.Columns.Count, info.PreviewRows.Count);
                return OperationResult<ImportFileInfo>.Success(info);
            }
            catch (ImportFileException ex)
            {
                return OperationResult<ImportFileInfo>.Failure(ex.Message);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return OperationResult<ImportFileInfo>.Failure("The file could not be read: " + ex.Message + (ex is IOException ? " If it is open in another program (for example Excel), close it and try again." : string.Empty));
            }
        }

        private static string CheckFile(ImportFileOptions options)
        {
            if (string.IsNullOrWhiteSpace(options.FilePath))
            {
                return "Choose the file to import.";
            }

            try
            {
                if (!File.Exists(options.FilePath))
                {
                    return "The file " + options.FilePath + " does not exist.";
                }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException)
            {
                return "The file name is not valid.";
            }

            try
            {
                ImportValueConverter.ResolveCulture(options.CultureName);
            }
            catch (ArgumentException ex)
            {
                return ex.Message;
            }

            return null;
        }

        // ------------------------------------------------------------------ mapping

        public IList<ImportColumnMapping> AutoMap(TableSchemaInfo table, IReadOnlyList<ImportSourceColumn> sourceColumns, ImportMode mode, ImportIdentityHandling identity)
        {
            Guard.NotNull(table, nameof(table));
            sourceColumns = sourceColumns ?? new ImportSourceColumn[0];
            var used = new HashSet<string>(StringComparer.Ordinal);
            var mappings = new List<ImportColumnMapping>();
            foreach (TableColumnInfo column in table.Columns.Where(c => c.CanImport))
            {
                ImportSourceColumn source = FindSource(sourceColumns, column.Name, used);
                var mapping = new ImportColumnMapping
                {
                    TargetColumn = column.Name,
                    SourceColumn = source == null ? null : source.Name,
                    EmptyValues = column.HasDefault ? ImportEmptyValueHandling.ColumnDefault : column.IsNullable ? ImportEmptyValueHandling.Null : ImportEmptyValueHandling.Error
                };
                if (column.IsIdentity && identity == ImportIdentityHandling.GenerateNew && mode != ImportMode.UpdateExisting)
                {
                    mapping.SourceColumn = null;
                }

                if (mapping.SourceColumn != null)
                {
                    used.Add(mapping.SourceColumn);
                }

                mappings.Add(mapping);
            }

            // Keys: the primary key when fully mapped, else the first fully mapped unique key.
            var mapped = new HashSet<string>(mappings.Where(m => m.IsMapped).Select(m => m.TargetColumn), StringComparer.OrdinalIgnoreCase);
            IReadOnlyList<string> key = table.PrimaryKey.Count > 0 && table.PrimaryKey.All(c => mapped.Contains(c.Name))
                ? table.PrimaryKey.Select(c => c.Name).ToArray()
                : table.UniqueKeys.FirstOrDefault(k => k.Count > 0 && k.All(mapped.Contains));
            if (key != null)
            {
                foreach (ImportColumnMapping mapping in mappings.Where(m => key.Contains(m.TargetColumn, StringComparer.OrdinalIgnoreCase)))
                {
                    mapping.IsKey = true;
                }
            }

            return mappings;
        }

        private static ImportSourceColumn FindSource(IReadOnlyList<ImportSourceColumn> sources, string name, HashSet<string> used)
        {
            ImportSourceColumn match = sources.FirstOrDefault(s => !used.Contains(s.Name) && string.Equals(s.Name, name, StringComparison.Ordinal))
                                       ?? sources.FirstOrDefault(s => !used.Contains(s.Name) && string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase));
            if (match != null)
            {
                return match;
            }

            string normalized = Normalize(name);
            return sources.FirstOrDefault(s => !used.Contains(s.Name) && Normalize(s.Name) == normalized);
        }

        internal static string Normalize(string name)
        {
            var builder = new StringBuilder();
            foreach (char c in name ?? string.Empty)
            {
                if (char.IsLetterOrDigit(c))
                {
                    builder.Append(char.ToUpperInvariant(c));
                }
            }

            return builder.ToString();
        }

        // ------------------------------------------------------------------ validation

        public async Task<OperationResult<ImportValidationReport>> ValidateAsync(ImportRequest request, IProgress<ImportProgress> progress, CancellationToken cancellationToken)
        {
            Guard.NotNull(request, nameof(request));
            if (IsRunning)
            {
                return OperationResult<ImportValidationReport>.Failure("An import is running. Wait for it to finish.");
            }

            ActiveConnection connection = _activeConnection.Current;
            if (connection == null)
            {
                return OperationResult<ImportValidationReport>.Failure(NotConnected);
            }

            string problem = CheckRequest(request) ?? CheckDatabase(request.DatabaseName) ?? CheckFile(request.File);
            if (problem != null)
            {
                return OperationResult<ImportValidationReport>.Failure(problem);
            }

            bool production = _productionDetector.AssessDatabase(connection.Settings, request.DatabaseName).IsProduction;
            string refusal = await AuthorizeAsync(production, request.DatabaseName, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult<ImportValidationReport>.Failure(refusal);
            }

            ImportRequest copy = request.Clone();
            string connectionString;
            TableSchemaInfo table;
            try
            {
                connectionString = ConnectionStringFor(copy.DatabaseName);
                table = await _importer.GetTableAsync(connectionString, copy.Table.Schema, copy.Table.Name, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Reading the destination table for validation failed");
                return OperationResult<ImportValidationReport>.Failure("The table could not be read: " + FirstLine(ex.Message));
            }

            string tableChange = DescribeTableChange(copy.Table, table);
            if (tableChange != null)
            {
                return OperationResult<ImportValidationReport>.Failure(tableChange);
            }

            copy.Table = table;
            var report = new ImportValidationReport
            {
                Id = Guid.NewGuid(),
                ValidatedUtc = _clock.UtcNow,
                Request = copy,
                ServerName = ServerNameOf(connection),
                ProfileName = connection.ProfileName,
                DatabaseName = copy.DatabaseName,
                TableName = table.FullName,
                IsProduction = production,
                TableRowCount = table.RowCount,
                TableSignature = Signature(table)
            };

            try
            {
                progress?.Report(new ImportProgress { Stage = ImportStage.Validating, Message = "Reading the file..." });
                FileFacts facts = await Task.Run(() => ReadFacts(copy.File.FilePath, cancellationToken), cancellationToken).ConfigureAwait(false);
                report.FileName = Path.GetFileName(copy.File.FilePath);
                report.FileSizeBytes = facts.Size;
                report.FileLastWriteUtc = facts.LastWriteUtc;
                report.FileSha256 = facts.Sha256;

                // Column names of the file (and its effective options) without reading all rows yet.
                using (IImportRowReader reader = _readers.Open(copy.File))
                {
                    report.SourceColumns = reader.Columns;
                    copy.File = reader.EffectiveOptions.Clone();
                }

                BuildPlan(report);
                if (report.BlockingErrors.Count == 0)
                {
                    await Task.Run(() => ValidateRows(report, progress, cancellationToken), cancellationToken).ConfigureAwait(false);
                }
            }
            catch (ImportFileException ex)
            {
                return OperationResult<ImportValidationReport>.Failure(ex.Message);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return OperationResult<ImportValidationReport>.Failure("The file could not be read: " + ex.Message);
            }

            if (report.BlockingErrors.Count == 0 && report.ValidRows > 0)
            {
                OperationResult keyCheck = await CompareKeysAsync(report, connectionString, progress, cancellationToken).ConfigureAwait(false);
                if (!keyCheck.Succeeded)
                {
                    return OperationResult<ImportValidationReport>.Failure(keyCheck.Message);
                }
            }

            AddModeWarnings(report);
            await FindPreviousImportAsync(report, cancellationToken).ConfigureAwait(false);
            await PrepareSafetyAsync(report, connection, cancellationToken).ConfigureAwait(false);
            report.RequestFingerprint = Fingerprint(report.Request);

            _logger.Information("Import into {Server}/{Database} {Table} validated: {Rows} row(s), {Valid} valid, {Invalid} invalid, {Blocking} blocking problem(s), mode {Mode}",
                report.ServerName, report.DatabaseName, report.TableName, report.RowsRead, report.ValidRows, report.InvalidRows, report.BlockingErrors.Count, copy.Mode);
            return OperationResult<ImportValidationReport>.Success(report);
        }

        private static string CheckRequest(ImportRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.DatabaseName))
            {
                return "Select the destination database.";
            }

            if (request.Table == null)
            {
                return "Select the destination table.";
            }

            if (request.File == null)
            {
                return "Choose the file to import.";
            }

            if (request.BatchSize < ImportRequest.MinBatchSize || request.BatchSize > ImportRequest.MaxBatchSize)
            {
                return "The batch size must be between " + ImportRequest.MinBatchSize.ToString("N0", CultureInfo.InvariantCulture) + " and "
                       + ImportRequest.MaxBatchSize.ToString("N0", CultureInfo.InvariantCulture) + " rows.";
            }

            if (request.CommandTimeoutSeconds < 30 || request.CommandTimeoutSeconds > 86400)
            {
                return "The command timeout must be between 30 seconds and 24 hours.";
            }

            return null;
        }

        /// <summary>Checks the mapping against the table and the file and fills the engine plan. Problems go to BlockingErrors.</summary>
        internal static void BuildPlan(ImportValidationReport report)
        {
            ImportRequest request = report.Request;
            TableSchemaInfo table = request.Table;
            IList<string> errors = report.BlockingErrors;
            IList<string> warnings = report.Warnings;
            bool inserts = request.Mode != ImportMode.UpdateExisting;

            if (table.IsMemoryOptimized)
            {
                errors.Add(table.FullName + " is a memory-optimized table, which the import does not support.");
            }

            var byTarget = new Dictionary<string, ImportColumnMapping>(StringComparer.OrdinalIgnoreCase);
            foreach (ImportColumnMapping mapping in request.Mappings.Where(m => m != null && !string.IsNullOrEmpty(m.TargetColumn)))
            {
                if (byTarget.ContainsKey(mapping.TargetColumn))
                {
                    errors.Add("The column " + mapping.TargetColumn + " is mapped more than once.");
                    continue;
                }

                byTarget.Add(mapping.TargetColumn, mapping);
            }

            var columns = new List<TableColumnInfo>();
            var ordinals = new List<int>();
            foreach (TableColumnInfo column in table.Columns)
            {
                ImportColumnMapping mapping;
                if (!byTarget.TryGetValue(column.Name, out mapping) || !mapping.IsMapped)
                {
                    if (mapping != null && mapping.IsKey)
                    {
                        errors.Add("The key column " + column.Name + " has no source column. Map it or clear its key mark.");
                    }

                    continue;
                }

                if (!column.CanImport)
                {
                    errors.Add(column.Name + " is a " + column.NotImportableReason + " and cannot receive values. Remove its mapping.");
                    continue;
                }

                ImportSourceColumn source = report.SourceColumns.FirstOrDefault(s => string.Equals(s.Name, mapping.SourceColumn, StringComparison.Ordinal))
                                            ?? report.SourceColumns.FirstOrDefault(s => string.Equals(s.Name, mapping.SourceColumn, StringComparison.OrdinalIgnoreCase));
                if (source == null)
                {
                    errors.Add("The file has no column named " + mapping.SourceColumn + " (mapped to " + column.Name + ").");
                    continue;
                }

                columns.Add(column);
                ordinals.Add(source.Ordinal);
            }

            foreach (string unknown in byTarget.Keys.Where(k => table.Find(k) == null && byTarget[k].IsMapped))
            {
                errors.Add("The table has no column named " + unknown + ". Select the table again.");
            }

            if (columns.Count == 0)
            {
                errors.Add("Map at least one file column to a table column.");
                return;
            }

            Func<TableColumnInfo, ImportColumnMapping> mapOf = c => byTarget[c.Name];
            List<TableColumnInfo> keys = columns.Where(c => mapOf(c).IsKey).ToList();
            if ((request.Mode == ImportMode.UpdateExisting || request.Mode == ImportMode.Upsert) && keys.Count == 0)
            {
                errors.Add("Choose the key columns that identify existing records (for example the primary key).");
            }

            if (request.Mode == ImportMode.UpdateExisting && columns.All(c => mapOf(c).IsKey))
            {
                errors.Add("Map at least one column to update besides the key columns.");
            }

            // Identity.
            TableColumnInfo identity = table.IdentityColumn;
            bool identityMapped = identity != null && columns.Contains(identity);
            if (identityMapped)
            {
                bool identityKey = mapOf(identity).IsKey;
                if (request.Identity == ImportIdentityHandling.GenerateNew && !(request.Mode == ImportMode.UpdateExisting && identityKey))
                {
                    errors.Add("The identity column " + identity.Name + " gets new values from SQL Server. Remove its mapping, or choose to keep the file's identity values.");
                }

                if (request.Mode == ImportMode.UpdateExisting && !identityKey)
                {
                    errors.Add("Identity values cannot be updated. Use " + identity.Name + " as a key column or remove its mapping.");
                }
            }
            else if (identity != null && request.Identity == ImportIdentityHandling.KeepSourceValues && inserts)
            {
                warnings.Add("The identity column " + identity.Name + " is not mapped, so SQL Server generates its values.");
            }

            // Required columns.
            if (inserts)
            {
                foreach (TableColumnInfo column in table.Columns.Where(c => c.IsRequired && !columns.Contains(c)))
                {
                    errors.Add(column.Name + " is required (NOT NULL without a default) but has no source column.");
                }
            }

            // Keys.
            if (keys.Count > 0 && !table.IsUniqueKey(keys.Select(k => k.Name)))
            {
                warnings.Add("The key columns (" + string.Join(", ", keys.Select(k => k.Name)) + ") are not the primary key or a unique key of " + table.FullName
                             + (request.Mode == ImportMode.InsertOnly || request.Mode == ImportMode.ReplaceData
                                 ? ". Duplicates are checked on these columns only."
                                 : ". If a key matches several records, the import stops before changing anything."));
            }
            else if (keys.Count == 0 && request.Mode == ImportMode.InsertOnly)
            {
                warnings.Add("No key columns are selected, so duplicate rows (in the file or already in the table) are not detected.");
            }

            // Columns whose empty values mean "default" (insert) or "keep the current value" (update).
            var defaultable = columns
                .Where(c => !mapOf(c).IsKey && (mapOf(c).EmptyValues == ImportEmptyValueHandling.ColumnDefault
                                                || (request.File.Format == ImportFileFormat.SqlInsert && c.HasDefault)))
                .Select(c => c.Name)
                .ToList();
            if (defaultable.Count > 63)
            {
                errors.Add("At most 63 columns can use \"column default\" for empty values; " + defaultable.Count + " do. Choose NULL or Error for some of them.");
            }

            if (request.Mode == ImportMode.ReplaceData && request.TransactionMode == ImportTransactionMode.PerBatch)
            {
                warnings.Add("Replace Data always runs in one transaction (all or nothing), whatever the transaction setting.");
            }

            if (table.TriggerCount > 0)
            {
                warnings.Add(table.FullName + " has " + table.TriggerCount + " enabled trigger(s). They run for the imported rows and may change other tables.");
            }

            if (table.IsSystemVersioned)
            {
                warnings.Add(table.FullName + " is system-versioned: updated and deleted rows are kept in its history table.");
            }

            report.EnginePlan = new SqlImportPlan
            {
                Table = table,
                Columns = columns,
                KeyColumns = keys.Select(k => k.Name).ToArray(),
                DefaultableColumns = defaultable,
                Mode = request.Mode,
                TransactionMode = request.Mode == ImportMode.ReplaceData ? ImportTransactionMode.AllOrNothing : request.TransactionMode,
                ExistingRows = request.ExistingRows,
                KeepIdentity = identityMapped && request.Identity == ImportIdentityHandling.KeepSourceValues && request.Mode != ImportMode.UpdateExisting,
                BatchSize = request.BatchSize,
                CommandTimeoutSeconds = request.CommandTimeoutSeconds
            };
            report.SourceOrdinals = ordinals.ToArray();
        }

        private void ValidateRows(ImportValidationReport report, IProgress<ImportProgress> progress, CancellationToken cancellationToken)
        {
            var summaries = new Dictionary<string, ImportIssueSummary>(StringComparer.Ordinal);
            using (IImportRowReader reader = _readers.Open(report.Request.File))
            {
                var evaluator = new RowEvaluator(report);
                while (reader.Read())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    report.RowsRead++;
                    RowEvaluation row = evaluator.Evaluate(reader);
                    bool hasWarning = false;
                    foreach (ImportIssue issue in row.Issues)
                    {
                        AddIssue(report, summaries, issue);
                        hasWarning |= issue.Severity == ImportIssueSeverity.Warning;
                    }

                    if (row.Row == null)
                    {
                        report.InvalidRows++;
                        if (row.DuplicateKey)
                        {
                            report.DuplicateKeyRows++;
                        }
                    }
                    else
                    {
                        report.ValidRows++;
                        if (hasWarning)
                        {
                            report.RowsWithWarnings++;
                        }
                    }

                    if (progress != null && report.RowsRead % ProgressEveryRows == 0)
                    {
                        progress.Report(new ImportProgress
                        {
                            Stage = ImportStage.Validating,
                            RowsRead = report.RowsRead,
                            Message = "Validating: " + report.RowsRead.ToString("N0", CultureInfo.InvariantCulture) + " row(s) read, "
                                      + report.InvalidRows.ToString("N0", CultureInfo.InvariantCulture) + " invalid..."
                        });
                    }
                }

                foreach (string warning in reader.Warnings)
                {
                    report.FileWarnings.Add(warning);
                }
            }

            foreach (ImportIssueSummary summary in summaries.Values.OrderByDescending(s => s.Severity == ImportIssueSeverity.Error).ThenByDescending(s => s.Count))
            {
                report.IssueSummary.Add(summary);
            }
        }

        private static void AddIssue(ImportValidationReport report, Dictionary<string, ImportIssueSummary> summaries, ImportIssue issue)
        {
            if (issue.Severity == ImportIssueSeverity.Error)
            {
                report.ErrorCount++;
            }
            else
            {
                report.WarningCount++;
            }

            if (report.Issues.Count < ImportValidationReport.MaxListedIssues)
            {
                report.Issues.Add(issue);
            }

            string key = issue.Severity + "\u001F" + issue.Column + "\u001F" + issue.Message;
            ImportIssueSummary summary;
            if (summaries.TryGetValue(key, out summary))
            {
                summary.Count++;
            }
            else if (summaries.Count < MaxTrackedSummaries)
            {
                summaries.Add(key, new ImportIssueSummary
                {
                    Column = issue.Column,
                    Severity = issue.Severity,
                    Message = issue.Message,
                    Count = 1,
                    FirstRowNumber = issue.RowNumber,
                    FirstLocation = issue.Location
                });
            }
        }

        private async Task<OperationResult> CompareKeysAsync(ImportValidationReport report, string connectionString, IProgress<ImportProgress> progress, CancellationToken cancellationToken)
        {
            SqlImportPlan plan = report.EnginePlan;
            ImportMode mode = report.Request.Mode;
            long valid = report.ValidRows;
            if (mode == ImportMode.ReplaceData)
            {
                report.ExpectedDeletes = report.Request.Table.RowCount ?? 0;
                report.ExpectedInserts = valid;
                return OperationResult.Success();
            }

            if (plan.KeyColumns.Count == 0)
            {
                report.ExpectedInserts = valid;
                return OperationResult.Success();
            }

            progress?.Report(new ImportProgress { Stage = ImportStage.CheckingKeys, Message = "Comparing the key values with " + report.TableName + "..." });
            KeyCheckResult keys;
            try
            {
                IEnumerable<StagedRow> rows = StreamRows(report, null, cancellationToken);
                keys = await Task.Run(() => _importer.CheckKeysAsync(connectionString, plan, rows, cancellationToken), cancellationToken).ConfigureAwait(false);
            }
            catch (ImportFileException ex)
            {
                return OperationResult.Failure(ex.Message);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException || ex is IOException)
            {
                // The message can quote a key value, so only the redacted text is logged.
                string error = DataValueRedactor.Redact(FirstLine(ex.Message));
                _logger.Warning("Comparing the import keys with {Table} failed: {ErrorType}: {Error}", report.TableName, ex.GetType().Name, error);
                return OperationResult.Failure("The key values could not be compared with the table: " + error);
            }

            report.KeysChecked = true;
            report.KeysMatched = keys.Matched;
            report.KeysNotMatched = keys.RowsChecked - keys.Matched;
            report.KeysAmbiguous = keys.AmbiguousRows;
            string keyText = string.Join(", ", plan.KeyColumns);
            switch (mode)
            {
                case ImportMode.InsertOnly:
                    report.ExpectedInserts = report.KeysNotMatched;
                    report.ExpectedSkips = report.KeysMatched;
                    if (keys.Matched > 0 && report.Request.ExistingRows == ImportExistingRowHandling.Fail)
                    {
                        report.BlockingErrors.Add(Count(keys.Matched) + " row(s) have a key (" + keyText + ") that already exists in " + report.TableName
                                                  + ", for example row " + keys.MatchedRows.FirstOrDefault().ToString(CultureInfo.InvariantCulture)
                                                  + ". Choose to skip existing records, or use Upsert.");
                    }
                    else if (keys.Matched > 0)
                    {
                        report.Warnings.Add(Count(keys.Matched) + " row(s) have a key that already exists and will be skipped.");
                    }

                    break;
                case ImportMode.UpdateExisting:
                    report.ExpectedUpdates = report.KeysMatched;
                    report.ExpectedSkips = report.KeysNotMatched;
                    if (report.KeysNotMatched > 0)
                    {
                        report.Warnings.Add(Count(report.KeysNotMatched) + " row(s) have no matching record and will be skipped, for example row "
                                            + keys.UnmatchedRows.FirstOrDefault().ToString(CultureInfo.InvariantCulture) + ".");
                    }

                    break;
                case ImportMode.Upsert:
                    report.ExpectedUpdates = report.KeysMatched;
                    report.ExpectedInserts = report.KeysNotMatched;
                    break;
            }

            if (keys.AmbiguousRows > 0 && mode != ImportMode.InsertOnly)
            {
                report.BlockingErrors.Add(Count(keys.AmbiguousRows) + " row(s) match more than one record on the key columns (" + keyText
                                          + "). Choose key columns that identify one record.");
            }

            return OperationResult.Success();
        }

        private static void AddModeWarnings(ImportValidationReport report)
        {
            TableSchemaInfo table = report.Request.Table;
            if (report.Request.Mode == ImportMode.ReplaceData)
            {
                report.Warnings.Insert(0, "Replace Data deletes all " + (table.RowCount.HasValue ? Count(table.RowCount.Value) + " " : string.Empty)
                                          + "existing row(s) of " + table.FullName + " before inserting. If anything fails, everything is rolled back.");
                if (table.ReferencedByCount > 0)
                {
                    report.Warnings.Add(table.ReferencedByCount + " foreign key(s) of other tables reference " + table.FullName
                                        + ". If referenced rows exist, the delete fails and the import is rolled back.");
                }
            }

            if (report.InvalidRows > 0 && report.Request.InvalidRows == ImportInvalidRowHandling.SkipRow)
            {
                report.Warnings.Add(Count(report.InvalidRows) + " invalid row(s) will be left out and listed in the report.");
            }

            if (report.RowsWithWarnings > 0)
            {
                report.Warnings.Add(Count(report.RowsWithWarnings) + " row(s) have values that are adjusted on import (see the warnings).");
            }
        }

        private async Task FindPreviousImportAsync(ImportValidationReport report, CancellationToken cancellationToken)
        {
            if (!_appDatabase.IsConfigured || string.IsNullOrEmpty(report.FileSha256))
            {
                return;
            }

            try
            {
                report.PreviousImport = await _history.FindPreviousAsync(DataOperationTypes.Import, report.ServerName, report.DatabaseName, report.TableName, report.FileSha256, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Checking the import history failed");
                return;
            }

            if (report.PreviousImport != null)
            {
                report.Warnings.Insert(0, "This file (same content) was already imported into " + report.TableName + " on "
                                          + report.PreviousImport.StartedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                                          + " by " + (report.PreviousImport.ExecutedBy ?? "?") + " (" + report.PreviousImport.Status + ").");
            }
        }

        private async Task PrepareSafetyAsync(ImportValidationReport report, ActiveConnection connection, CancellationToken cancellationToken)
        {
            report.BackupRequired = report.IsProduction && _authorization.Policy.RequireBackupBeforeProductionExecution;
            report.BackupRecommended = report.BackupRequired || report.IsProduction || report.Request.Mode == ImportMode.ReplaceData
                                       || (_backup != null && _backup.BackupBeforeExecution);
            report.ConfirmationText = report.Request.Mode == ImportMode.ReplaceData ? report.TableName : report.IsProduction ? report.DatabaseName : null;

            if (_backup == null)
            {
                report.BackupUnavailableReason = "backups are not available in this configuration";
            }
            else if (connection.ServerInfo != null && !connection.ServerInfo.CanBackupDatabase
                     && string.Equals(connection.DatabaseName, report.DatabaseName, StringComparison.OrdinalIgnoreCase))
            {
                report.BackupUnavailableReason = "the login has no BACKUP DATABASE permission on " + report.DatabaseName;
            }
            else
            {
                try
                {
                    report.BackupFolder = await _backup.GetPreExecutionFolderAsync(cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
                {
                    _logger.Warning(ex, "Reading the backup folder failed");
                }

                if (string.IsNullOrEmpty(report.BackupFolder))
                {
                    report.BackupUnavailableReason = "no backup folder is known for this server; set one on the Database Backup page";
                }
                else
                {
                    report.BackupAvailable = true;
                    report.BackupFileName = _backup.SuggestFileName(report.DatabaseName, BackupType.Full, BackupPurpose.PreExecution);
                }
            }

            if (report.BackupRequired && !report.BackupAvailable)
            {
                report.BlockingErrors.Add("The security policy requires a backup before changing a production database, but no backup is possible: "
                                          + report.BackupUnavailableReason + ".");
            }
        }

        // ------------------------------------------------------------------ rows

        /// <summary>The valid rows of the file, converted, in file order. Invalid rows are counted in <paramref name="rejected"/>.</summary>
        private IEnumerable<StagedRow> StreamRows(ImportValidationReport report, RowCounter rejected, CancellationToken cancellationToken)
        {
            using (IImportRowReader reader = _readers.Open(report.Request.File))
            {
                var evaluator = new RowEvaluator(report);
                while (reader.Read())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (rejected != null)
                    {
                        rejected.Read++;
                    }

                    RowEvaluation row = evaluator.Evaluate(reader);
                    if (row.Row != null)
                    {
                        yield return row.Row;
                    }
                    else if (rejected != null)
                    {
                        if (report.Request.InvalidRows == ImportInvalidRowHandling.StopImport)
                        {
                            throw new ImportFileException("Row " + reader.RowNumber.ToString(CultureInfo.InvariantCulture) + " (" + reader.Location
                                                          + ") is invalid, and invalid rows stop the import. Validate again.");
                        }

                        rejected.Rejected++;
                    }
                }
            }
        }

        internal sealed class RowCounter
        {
            public long Read;

            public long Rejected;
        }

        internal sealed class RowEvaluation
        {
            public StagedRow Row;

            public bool DuplicateKey;

            public List<ImportIssue> Issues = new List<ImportIssue>();
        }

        /// <summary>Converts and checks one record. Keeps the keys seen so far to find duplicates within the file.</summary>
        internal sealed class RowEvaluator
        {
            private readonly ImportValidationReport _report;
            private readonly TableColumnInfo[] _columns;
            private readonly ImportColumnMapping[] _mappings;
            private readonly int[] _ordinals;
            private readonly int[] _defaultBits;
            private readonly int[] _keyIndexes;
            private readonly bool[] _caseInsensitive;
            private readonly ImportValueConverter _converter;
            private readonly Dictionary<string, long> _keys = new Dictionary<string, long>(StringComparer.Ordinal);
            private readonly string _keyText;
            private readonly bool _insertOnlyMode;

            public RowEvaluator(ImportValidationReport report)
            {
                _report = report;
                SqlImportPlan plan = report.EnginePlan;
                _columns = plan.Columns.ToArray();
                _ordinals = report.SourceOrdinals;
                _mappings = _columns.Select(c => report.Request.Mappings.First(m => string.Equals(m.TargetColumn, c.Name, StringComparison.OrdinalIgnoreCase))).ToArray();
                _defaultBits = _columns.Select(c => IndexOf(plan.DefaultableColumns, c.Name)).ToArray();
                _keyIndexes = plan.KeyColumns.Select(k => Array.FindIndex(_columns, c => string.Equals(c.Name, k, StringComparison.OrdinalIgnoreCase))).ToArray();
                _caseInsensitive = _columns.Select(c => c.CollationName != null && c.CollationName.IndexOf("_CI", StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
                _converter = new ImportValueConverter(report.Request.File);
                _keyText = string.Join(", ", plan.KeyColumns);
                _insertOnlyMode = report.Request.Mode == ImportMode.InsertOnly || report.Request.Mode == ImportMode.ReplaceData;
            }

            public RowEvaluation Evaluate(IImportRowReader reader)
            {
                var result = new RowEvaluation();
                long rowNumber = reader.RowNumber;
                string location = reader.Location;
                if (!string.IsNullOrEmpty(reader.Problem))
                {
                    result.Issues.Add(Issue(rowNumber, location, null, ImportIssueSeverity.Error, reader.Problem, null));
                    return result;
                }

                object[] raw = reader.Values ?? new object[0];
                var values = new object[_columns.Length];
                long mask = 0;
                bool anyValue = false;
                bool failed = false;
                for (int i = 0; i < _columns.Length; i++)
                {
                    TableColumnInfo column = _columns[i];
                    ImportColumnMapping mapping = _mappings[i];
                    bool isKey = Array.IndexOf(_keyIndexes, i) >= 0;
                    object source = _ordinals[i] < raw.Length ? raw[_ordinals[i]] : null;
                    ImportValueResult converted = _converter.Convert(source, column);
                    switch (converted.Kind)
                    {
                        case ImportValueKind.Value:
                            values[i] = converted.Value;
                            anyValue = true;
                            if (converted.Warning != null)
                            {
                                result.Issues.Add(Issue(rowNumber, location, column.Name, ImportIssueSeverity.Warning, converted.Warning, source));
                            }

                            break;

                        case ImportValueKind.Error:
                            result.Issues.Add(Issue(rowNumber, location, column.Name, ImportIssueSeverity.Error, converted.Error, source));
                            failed = true;
                            break;

                        case ImportValueKind.Default:
                            if (isKey)
                            {
                                result.Issues.Add(Issue(rowNumber, location, column.Name, ImportIssueSeverity.Error, "A key column needs a value; DEFAULT cannot be used.", null));
                                failed = true;
                            }
                            else if (_defaultBits[i] >= 0)
                            {
                                mask |= 1L << _defaultBits[i];
                            }
                            else if (!column.IsNullable)
                            {
                                result.Issues.Add(Issue(rowNumber, location, column.Name, ImportIssueSeverity.Error, "DEFAULT is used, but the column has no default and does not allow NULL.", null));
                                failed = true;
                            }

                            break;

                        default:
                            if (isKey)
                            {
                                result.Issues.Add(Issue(rowNumber, location, column.Name, ImportIssueSeverity.Error, "The key column is empty.", null));
                                failed = true;
                                break;
                            }

                            switch (mapping.EmptyValues)
                            {
                                case ImportEmptyValueHandling.Null:
                                    if (!column.IsNullable)
                                    {
                                        result.Issues.Add(Issue(rowNumber, location, column.Name, ImportIssueSeverity.Error, "The value is empty, and the column does not allow NULL.", null));
                                        failed = true;
                                    }

                                    break;
                                case ImportEmptyValueHandling.ColumnDefault:
                                    if (_insertOnlyMode && !column.HasDefault && !column.IsNullable)
                                    {
                                        result.Issues.Add(Issue(rowNumber, location, column.Name, ImportIssueSeverity.Error,
                                            "The value is empty, and the column has no default and does not allow NULL.", null));
                                        failed = true;
                                    }
                                    else if (_defaultBits[i] >= 0)
                                    {
                                        mask |= 1L << _defaultBits[i];
                                    }

                                    break;
                                default:
                                    result.Issues.Add(Issue(rowNumber, location, column.Name, ImportIssueSeverity.Error, "The value is empty, but a value is required.", null));
                                    failed = true;
                                    break;
                            }

                            break;
                    }
                }

                if (failed)
                {
                    return result;
                }

                if (!anyValue)
                {
                    result.Issues.Add(Issue(rowNumber, location, null, ImportIssueSeverity.Error, "The row has no values.", null));
                    return result;
                }

                if (_keyIndexes.Length > 0)
                {
                    string key = KeyOf(values);
                    long first;
                    if (_keys.TryGetValue(key, out first))
                    {
                        result.DuplicateKey = true;
                        result.Issues.Add(Issue(rowNumber, location, _keyText, ImportIssueSeverity.Error,
                            "The key is the same as in row " + first.ToString(CultureInfo.InvariantCulture) + " (duplicate in the file).", null));
                        return result;
                    }

                    _keys.Add(key, rowNumber);
                }

                result.Row = new StagedRow { RowNumber = rowNumber, Values = values, DefaultMask = mask };
                return result;
            }

            private string KeyOf(object[] values)
            {
                var builder = new StringBuilder();
                foreach (int index in _keyIndexes)
                {
                    object value = values[index];
                    string text;
                    var s = value as string;
                    var bytes = value as byte[];
                    if (s != null)
                    {
                        // SQL Server ignores trailing spaces when comparing; case depends on the collation.
                        text = s.TrimEnd(' ');
                        if (_caseInsensitive[index])
                        {
                            text = text.ToUpperInvariant();
                        }
                    }
                    else if (bytes != null)
                    {
                        text = ImportValueConverter.ToHex(bytes);
                    }
                    else if (value is DateTime)
                    {
                        text = ((DateTime)value).Ticks.ToString(CultureInfo.InvariantCulture);
                    }
                    else
                    {
                        text = Convert.ToString(value, CultureInfo.InvariantCulture);
                    }

                    builder.Append(text).Append('\u001F');
                }

                return builder.ToString();
            }

            private static int IndexOf(IReadOnlyList<string> names, string name)
            {
                for (int i = 0; i < names.Count; i++)
                {
                    if (string.Equals(names[i], name, StringComparison.OrdinalIgnoreCase))
                    {
                        return i;
                    }
                }

                return -1;
            }

            private static ImportIssue Issue(long rowNumber, string location, string column, ImportIssueSeverity severity, string message, object value)
            {
                return new ImportIssue
                {
                    RowNumber = rowNumber,
                    Location = location,
                    Column = column,
                    Severity = severity,
                    Message = message,
                    Value = ImportValueConverter.Display(value)
                };
            }
        }

        // ------------------------------------------------------------------ import

        public async Task<ImportResult> ImportAsync(ImportValidationReport plan, ImportConfirmation confirmation, IProgress<ImportProgress> progress, CancellationToken cancellationToken)
        {
            Guard.NotNull(plan, nameof(plan));
            Guard.NotNull(confirmation, nameof(confirmation));
            if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
            {
                return Refused(plan, "An import is already running. Wait for it to finish.");
            }

            RaiseRunningChanged();
            try
            {
                return await RunAsync(plan, confirmation, progress, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                Volatile.Write(ref _running, 0);
                RaiseRunningChanged();
            }
        }

        private async Task<ImportResult> RunAsync(ImportValidationReport plan, ImportConfirmation confirmation, IProgress<ImportProgress> progress, CancellationToken cancellationToken)
        {
            // 1. The plan is still what the user validated and confirmed.
            if (plan.EnginePlan == null || plan.Request == null)
            {
                return Refused(plan, "Validate the import first.");
            }

            if (!plan.CanImport)
            {
                return Refused(plan, plan.CannotImportReason);
            }

            if (Fingerprint(plan.Request) != plan.RequestFingerprint)
            {
                return Refused(plan, "The import settings changed since the validation. Validate again.");
            }

            lock (_usedPlans)
            {
                if (_usedPlans.Contains(plan.Id))
                {
                    return Refused(plan, "This validation was already used for an import. Validate again before importing again.");
                }
            }

            ActiveConnection connection = _activeConnection.Current;
            if (connection == null)
            {
                return Refused(plan, NotConnected);
            }

            if (!string.Equals(ServerNameOf(connection), plan.ServerName, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(connection.ProfileName ?? string.Empty, plan.ProfileName ?? string.Empty, StringComparison.Ordinal))
            {
                return Refused(plan, "The active connection changed since the validation. Validate again.");
            }

            string refusal = CheckDatabase(plan.DatabaseName)
                             ?? await AuthorizeAsync(plan.IsProduction, plan.DatabaseName, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return Refused(plan, refusal);
            }

            if (plan.RequiresTypedConfirmation
                && !string.Equals((confirmation.TypedConfirmation ?? string.Empty).Trim(), plan.ConfirmationText, StringComparison.Ordinal))
            {
                return Refused(plan, "Type " + plan.ConfirmationText + " exactly to confirm the import.");
            }

            if (plan.BackupRequired && !confirmation.CreateBackup)
            {
                return Refused(plan, "The security policy requires a verified backup before changing a production database.");
            }

            if (confirmation.CreateBackup && !plan.BackupAvailable)
            {
                return Refused(plan, "A backup is not possible: " + plan.BackupUnavailableReason + ".");
            }

            progress?.Report(new ImportProgress { Stage = ImportStage.Validating, Message = "Checking that the file and the table are unchanged..." });
            string connectionString;
            try
            {
                FileFacts facts = await Task.Run(() => ReadFacts(plan.Request.File.FilePath, cancellationToken), cancellationToken).ConfigureAwait(false);
                if (facts.Sha256 != plan.FileSha256)
                {
                    return Refused(plan, "The file changed since the validation. Validate again.");
                }

                connectionString = ConnectionStringFor(plan.DatabaseName);
                TableSchemaInfo table = await _importer.GetTableAsync(connectionString, plan.Request.Table.Schema, plan.Request.Table.Name, cancellationToken).ConfigureAwait(false);
                string change = DescribeTableChange(plan.Request.Table, table);
                if (change != null)
                {
                    return Refused(plan, change);
                }

                // Compared with the signature captured at validation, not with the selected table object.
                if (Signature(table) != plan.TableSignature)
                {
                    return Refused(plan, "The columns of " + plan.TableName + " changed since the validation. Validate again.");
                }
            }
            catch (OperationCanceledException)
            {
                return Refused(plan, "The import was cancelled before it started. Nothing was changed.", DataOperationStatus.Cancelled);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is SqlException || ex is InvalidOperationException)
            {
                return Refused(plan, "The file or the table could not be checked: " + FirstLine(ex.Message));
            }

            lock (_usedPlans)
            {
                if (!_usedPlans.Add(plan.Id))
                {
                    return Refused(plan, "This validation was already used for an import. Validate again before importing again.");
                }
            }

            // 2. History, backup, import.
            var result = new ImportResult
            {
                Id = Guid.NewGuid(),
                Plan = plan,
                StartedUtc = _clock.UtcNow,
                ExecutedBy = _currentUser.UserName,
                RowsRead = plan.RowsRead
            };
            DataOperationRecord record = NewRecord(plan, result);
            bool historyStarted = await StartHistoryAsync(record, result, cancellationToken).ConfigureAwait(false);
            string auditDetails = AuditDetails(plan, result.Id);
            await _audit.RecordAsync(AuditCategories.DataImport, "ImportData", AuditOutcomes.Info, "Started; " + auditDetails).ConfigureAwait(false);
            _logger.Information("Import {ImportId} into {Server}/{Database} {Table} started: {Mode}, {Transaction}, batches of {BatchSize}, {Rows} valid row(s) from {File}",
                result.Id, plan.ServerName, plan.DatabaseName, plan.TableName, plan.Request.Mode, plan.EnginePlan.TransactionMode, plan.EnginePlan.BatchSize, plan.ValidRows, plan.FileName);
            Log(result, "Information", "Import into " + plan.ServerName + " / " + plan.DatabaseName + " / " + plan.TableName + " from " + plan.FileName + " ("
                                       + Describe(plan.Request.Mode) + ", " + Describe(plan.EnginePlan.TransactionMode) + ").");

            if (confirmation.CreateBackup)
            {
                bool backedUp = await RunBackupAsync(plan, result, progress, cancellationToken).ConfigureAwait(false);
                record.BackupHistoryId = result.Backup == null ? null : result.Backup.HistoryId;
                if (!backedUp)
                {
                    result.Status = result.Backup != null && result.Backup.Status == BackupStatus.Cancelled ? DataOperationStatus.Cancelled : DataOperationStatus.Failed;
                    result.Message = (result.Status == DataOperationStatus.Cancelled ? "The backup was cancelled." : "The backup before the import failed.") + " Nothing was imported.";
                    return await FinishAsync(plan, result, record, historyStarted, auditDetails).ConfigureAwait(false);
                }
            }

            var counter = new RowCounter();
            string lastMessage = null;
            var engineProgress = new InlineProgress<SqlImportProgress>(p =>
            {
                if (!string.IsNullOrEmpty(p.Message) && p.Message != lastMessage)
                {
                    lastMessage = p.Message;
                    Log(result, "Information", p.Message);
                }

                progress?.Report(new ImportProgress
                {
                    Stage = ImportStage.Importing,
                    Message = p.Message,
                    Batch = p.Batch,
                    RowsRead = counter.Read,
                    RowsSent = p.RowsSent,
                    Inserted = p.Inserted,
                    Updated = p.Updated,
                    Deleted = p.Deleted,
                    Skipped = p.Skipped,
                    Percent = plan.ValidRows > 0 ? (int?)Math.Min(100, (int)(p.RowsSent * 100 / plan.ValidRows)) : null
                });
            });

            SqlImportOutcome outcome;
            try
            {
                IEnumerable<StagedRow> rows = StreamRows(plan, counter, cancellationToken);
                outcome = await Task.Run(() => _importer.ImportAsync(connectionString, plan.EnginePlan, rows, engineProgress, cancellationToken), CancellationToken.None)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException))
            {
                // The engine reports SQL errors in the outcome; anything else is unexpected.
                // The message can quote row data, so only the redacted text and the stack trace are logged.
                _logger.Error("Import {ImportId} failed unexpectedly: {ErrorType}: {Error}{NewLine}{StackTrace}", result.Id, ex.GetType().Name,
                    DataValueRedactor.Redact(FirstLine(ex.Message)), Environment.NewLine, ex.StackTrace);
                outcome = new SqlImportOutcome { ErrorMessage = DataValueRedactor.Redact(FirstLine(ex.Message)) };
            }

            Apply(outcome, result, counter, plan);
            return await FinishAsync(plan, result, record, historyStarted, auditDetails).ConfigureAwait(false);
        }

        private static void Apply(SqlImportOutcome outcome, ImportResult result, RowCounter counter, ImportValidationReport plan)
        {
            result.RowsRead = Math.Max(counter.Read, result.RowsRead);
            result.RowsSent = outcome.RowsSent;
            result.Inserted = outcome.Inserted;
            result.Updated = outcome.Updated;
            result.Deleted = outcome.Deleted;
            result.SkippedExisting = outcome.SkippedExisting;
            result.NotFound = outcome.NotFound;
            result.Rejected = counter.Rejected;
            result.Batches = outcome.Batches;
            result.BatchesCommitted = outcome.BatchesCommitted;
            result.RowsCommitted = outcome.RowsCommitted;
            result.RolledBack = outcome.RolledBack;
            result.ErrorNumber = outcome.ErrorNumber;
            result.ErrorMessage = DataValueRedactor.Redact(outcome.ErrorMessage);
            result.FailedFirstRow = outcome.FailedFirstRow;
            result.FailedLastRow = outcome.FailedLastRow;
            result.ConflictRowNumber = outcome.ConflictRowNumber;
            result.Hint = HintFor(outcome.ErrorNumber, plan);

            bool perBatch = plan.EnginePlan.TransactionMode == ImportTransactionMode.PerBatch;
            if (outcome.Succeeded)
            {
                bool skipped = result.Rejected > 0 || result.SkippedExisting > 0 || result.NotFound > 0;
                result.Status = skipped ? DataOperationStatus.CompletedWithWarnings : DataOperationStatus.Succeeded;
                result.Message = "Import completed: " + Summary(result) + ".";
            }
            else if (outcome.Cancelled)
            {
                result.Status = DataOperationStatus.Cancelled;
                result.Message = "The import was cancelled. " + (perBatch && result.BatchesCommitted > 0
                    ? Count(result.RowsCommitted) + " row(s) of " + result.BatchesCommitted + " committed batch(es) stay in the table."
                    : "Everything was rolled back; the table is unchanged.");
            }
            else
            {
                result.Status = perBatch && result.BatchesCommitted > 0 ? DataOperationStatus.PartiallyCompleted : DataOperationStatus.Failed;
                result.Message = "The import failed: " + (result.ErrorMessage ?? "unknown error") + " " + (result.Status == DataOperationStatus.PartiallyCompleted
                    ? Count(result.RowsCommitted) + " row(s) of " + result.BatchesCommitted + " earlier batch(es) stay committed; the failed batch was rolled back."
                    : "Everything was rolled back; the table is unchanged.");
            }
        }

        private async Task<bool> RunBackupAsync(ImportValidationReport plan, ImportResult result, IProgress<ImportProgress> progress, CancellationToken cancellationToken)
        {
            Log(result, "Information", "Backing up " + plan.DatabaseName + " before the import (full, copy-only, verified) to " + plan.BackupFolder + "...");
            var backupProgress = new InlineProgress<BackupProgress>(p => progress?.Report(new ImportProgress
            {
                Stage = ImportStage.BackingUp,
                Percent = p.Percent,
                Message = "Backup: " + (p.Stage ?? string.Empty) + (p.Percent.HasValue ? " " + p.Percent.Value + "%" : string.Empty)
            }));
            BackupResult backup;
            try
            {
                backup = await _backup.BackupBeforeExecutionAsync(plan.DatabaseName, plan.BackupFolder, null, backupProgress, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException))
            {
                _logger.Warning(ex, "The backup before the import failed unexpectedly");
                backup = new BackupResult { Status = BackupStatus.Failed, DatabaseName = plan.DatabaseName, Message = "The backup FAILED: " + FirstLine(ex.Message) };
            }

            result.Backup = backup;
            bool usable = backup.Succeeded && backup.Verification != BackupVerificationStatus.Failed;
            if (usable)
            {
                Log(result, "Information", "Backup completed: " + backup.FilePath + (backup.SizeBytes.HasValue ? " (" + FormatHelper.FormatBytes(backup.SizeBytes.Value) + ")" : string.Empty)
                                           + ". " + backup.VerificationMessage);
                return true;
            }

            Log(result, "Error", (backup.Status == BackupStatus.Cancelled ? "The backup was cancelled." : backup.Succeeded
                    ? "The backup could not be verified: " + backup.VerificationMessage
                    : backup.Message + (string.IsNullOrEmpty(backup.Hint) ? string.Empty : " " + backup.Hint))
                + " Nothing was imported.");
            return false;
        }

        private async Task<ImportResult> FinishAsync(ImportValidationReport plan, ImportResult result, DataOperationRecord record, bool historyStarted, string auditDetails)
        {
            result.Duration = _clock.UtcNow - result.StartedUtc;
            Log(result, result.Status == DataOperationStatus.Succeeded ? "Information" : result.Status == DataOperationStatus.CompletedWithWarnings ? "Warning" : "Error", result.Message
                + (string.IsNullOrEmpty(result.Hint) ? string.Empty : " " + result.Hint));

            if (historyStarted)
            {
                record.Status = result.Status;
                record.StatusMessage = result.Message;
                record.RowsRead = result.RowsRead;
                record.RowsInserted = result.Inserted;
                record.RowsUpdated = result.Updated;
                record.RowsDeleted = result.Deleted;
                record.RowsSkipped = result.SkippedExisting + result.NotFound;
                record.RowsRejected = result.Rejected;
                record.ErrorNumber = result.ErrorNumber;
                record.ErrorMessage = result.ErrorMessage;
                record.CompletedUtc = result.StartedUtc + result.Duration;
                record.DurationMs = (long)result.Duration.TotalMilliseconds;
                try
                {
                    await _history.CompleteAsync(record, CancellationToken.None).ConfigureAwait(false);
                    // Row, location, column and message only: values from the file are never stored.
                    var issues = plan.Issues.Take(DataOperationRepository.MaxIssues - 1)
                        .Select(i => new ImportIssue { RowNumber = i.RowNumber, Location = i.Location, Column = i.Column, Severity = i.Severity, Message = i.Message })
                        .ToList();
                    if (!string.IsNullOrEmpty(result.ErrorMessage))
                    {
                        issues.Insert(0, new ImportIssue
                        {
                            RowNumber = result.ConflictRowNumber ?? result.FailedFirstRow ?? 0,
                            Location = result.FailedFirstRow.HasValue ? "rows " + result.FailedFirstRow + "-" + result.FailedLastRow : null,
                            Severity = ImportIssueSeverity.Error,
                            Message = result.ErrorMessage
                        });
                    }

                    if (issues.Count > 0)
                    {
                        await _history.SaveIssuesAsync(result.Id, issues, CancellationToken.None).ConfigureAwait(false);
                    }
                }
                catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
                {
                    _logger.Warning(ex, "Saving the result of import {ImportId} failed", result.Id);
                    result.HistoryError = "The result could not be saved in the application database: " + FirstLine(ex.Message);
                }
            }

            string outcome = result.Status == DataOperationStatus.Succeeded || result.Status == DataOperationStatus.CompletedWithWarnings ? AuditOutcomes.Success : AuditOutcomes.Failure;
            await _audit.RecordAsync(AuditCategories.DataImport, "ImportData", outcome, string.Format(CultureInfo.InvariantCulture,
                "{0}; {1}; Inserted={2}; Updated={3}; Deleted={4}; Skipped={5}; Rejected={6}; Error={7}",
                result.Status, auditDetails, result.Inserted, result.Updated, result.Deleted, result.SkippedExisting + result.NotFound, result.Rejected,
                result.ErrorNumber.HasValue ? result.ErrorNumber.Value.ToString(CultureInfo.InvariantCulture) : "-")).ConfigureAwait(false);
            _logger.Information("Import {ImportId} finished: {Status}, {Inserted} inserted, {Updated} updated, {Deleted} deleted, {Skipped} skipped, {Rejected} rejected in {Duration}",
                result.Id, result.Status, result.Inserted, result.Updated, result.Deleted, result.SkippedExisting + result.NotFound, result.Rejected, result.Duration);
            return result;
        }

        private async Task<bool> StartHistoryAsync(DataOperationRecord record, ImportResult result, CancellationToken cancellationToken)
        {
            if (!_appDatabase.IsConfigured)
            {
                result.HistoryError = "The import is not recorded because the application database is not configured.";
                return false;
            }

            try
            {
                await _history.StartAsync(record, cancellationToken).ConfigureAwait(false);
                return true;
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Recording import {ImportId} in the history failed", result.Id);
                result.HistoryError = "The import could not be recorded in the application database: " + FirstLine(ex.Message);
                return false;
            }
        }

        private DataOperationRecord NewRecord(ImportValidationReport plan, ImportResult result)
        {
            return new DataOperationRecord
            {
                DataOperationId = result.Id,
                OperationType = DataOperationTypes.Import,
                ServerName = plan.ServerName,
                DatabaseName = plan.DatabaseName,
                ObjectName = plan.TableName,
                IsProduction = plan.IsProduction,
                SourceName = plan.FileName,
                SourceFormat = plan.Request.File.Format.ToString(),
                FileSha256 = plan.FileSha256,
                FileSizeBytes = plan.FileSizeBytes,
                Mode = plan.Request.Mode.ToString(),
                TransactionMode = plan.EnginePlan.TransactionMode.ToString(),
                BatchSize = plan.EnginePlan.BatchSize,
                Status = DataOperationStatus.Running,
                Details = HistoryDetails(plan),
                ExecutedBy = _currentUser.UserName,
                MachineName = _currentUser.MachineName,
                AppVersion = _appVersion,
                StartedUtc = result.StartedUtc,
                InterruptRunningBeforeUtc = _instanceStartedUtc ?? result.StartedUtc
            };
        }

        /// <summary>Options and mapping (names only; never values).</summary>
        internal static string HistoryDetails(ImportValidationReport plan)
        {
            ImportRequest request = plan.Request;
            SqlImportPlan engine = plan.EnginePlan;
            var parts = new List<string>
            {
                "Columns=" + string.Join(",", engine.Columns.Select((c, i) => c.Name + "<" + plan.SourceColumns.First(s => s.Ordinal == plan.SourceOrdinals[i]).Name)),
                "Keys=" + string.Join(",", engine.KeyColumns),
                "Defaults=" + string.Join(",", engine.DefaultableColumns),
                "ExistingRows=" + request.ExistingRows,
                "InvalidRows=" + request.InvalidRows,
                "Identity=" + (engine.KeepIdentity ? "Keep" : "Generate"),
                "ValidRows=" + plan.ValidRows.ToString(CultureInfo.InvariantCulture),
                "InvalidRowCount=" + plan.InvalidRows.ToString(CultureInfo.InvariantCulture),
                "Culture=" + (string.IsNullOrEmpty(request.File.CultureName) ? "invariant" : request.File.CultureName)
            };
            if (request.File.Format == ImportFileFormat.Excel && !string.IsNullOrEmpty(request.File.SheetName))
            {
                parts.Add("Sheet=" + request.File.SheetName);
            }

            if (request.File.Format == ImportFileFormat.Csv)
            {
                parts.Add("Delimiter=" + (request.File.Delimiter == '\t' ? "tab" : Convert.ToString(request.File.Delimiter, CultureInfo.InvariantCulture)));
                parts.Add("Encoding=" + request.File.EncodingName);
            }

            return string.Join("; ", parts);
        }

        private static string AuditDetails(ImportValidationReport plan, Guid id)
        {
            return string.Format(CultureInfo.InvariantCulture, "Id={0}; Server={1}; Database={2}; Table={3}; Production={4}; File={5}; Format={6}; Mode={7}; Rows={8}",
                id, plan.ServerName, plan.DatabaseName, plan.TableName, plan.IsProduction, plan.FileName, plan.Request.File.Format, plan.Request.Mode, plan.ValidRows);
        }

        private ImportResult Refused(ImportValidationReport plan, string message, DataOperationStatus status = DataOperationStatus.Failed)
        {
            _logger.Warning("Import not started: {Reason}", message);
            var result = new ImportResult { Id = Guid.NewGuid(), Plan = plan, Status = status, Message = message, StartedUtc = _clock.UtcNow, ExecutedBy = _currentUser.UserName };
            Log(result, "Error", message);
            return result;
        }

        private void Log(ImportResult result, string level, string message)
        {
            lock (result.Log)
            {
                result.Log.Add(new ImportLogLine { TimeUtc = _clock.UtcNow, Level = level, Message = message });
            }
        }

        internal static string HintFor(int? errorNumber, ImportValidationReport plan)
        {
            if (!errorNumber.HasValue)
            {
                return null;
            }

            switch (errorNumber.Value)
            {
                case 2627:
                case 2601:
                    return "A row has a key that already exists in the table (or in another unique index). Use Upsert, choose to skip existing records, or select the unique columns as keys.";
                case 547:
                    return "A value violates a foreign key or check constraint: a referenced record is missing, or a value is not allowed.";
                case 515:
                    return "A column that does not allow NULL received no value. Map it, or change how empty values are handled.";
                case 2628:
                case 8152:
                    return "A text value is longer than its column allows.";
                case 1205:
                    return "The import was chosen as a deadlock victim. Run it again when the table is less busy.";
                case -2:
                    return "A statement took longer than the command timeout. Use a smaller batch size or a longer timeout.";
                case 1088:
                case 8104:
                case 8107:
                    return "Keeping identity values (IDENTITY_INSERT) needs ALTER permission on " + (plan == null ? "the table" : plan.TableName) + ".";
                case 229:
                case 230:
                    return "The login does not have INSERT, UPDATE, DELETE or SELECT permission on the table.";
                case 1222:
                    return "The table is locked by another session. Try again later.";
                case 9002:
                    return "The transaction log is full. Use per-batch commits, a smaller batch size, or ask the DBA to free log space.";
                default:
                    return null;
            }
        }

        // ------------------------------------------------------------------ reports and history

        public ReportDocument BuildValidationReport(ImportValidationReport report)
        {
            return ImportReportBuilder.BuildValidation(report, ReportContext());
        }

        public ReportDocument BuildResultReport(ImportResult result)
        {
            return ImportReportBuilder.BuildResult(result, ReportContext());
        }

        private ReportContext ReportContext()
        {
            return new ReportContext
            {
                GeneratedUtc = _clock.UtcNow,
                GeneratedBy = _currentUser.UserName,
                Producer = ReportService.ProductName + (string.IsNullOrEmpty(_appVersion) ? string.Empty : " " + _appVersion),
                TimeZone = TimeZoneInfo.Local
            };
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

            string details = string.Format(CultureInfo.InvariantCulture, "Kind=Import; Title={0}; Format={1}; File={2}", document.Title, format, Path.GetFileName(path));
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
                _logger.Warning(ex, "Exporting the import report to {File} failed", Path.GetFileName(path));
                await _audit.RecordAsync(AuditCategories.Report, "Export", AuditOutcomes.Failure, details).ConfigureAwait(false);
                return OperationResult<string>.Failure("The report could not be written to " + path + ": " + ex.Message
                                                       + (ex is IOException ? " If the file is open in another program (for example Excel), close it and try again." : string.Empty));
            }

            _logger.Information("Import report exported as {Format} to {File}", format, Path.GetFileName(path));
            await _audit.RecordAsync(AuditCategories.Report, "Export", AuditOutcomes.Success, details).ConfigureAwait(false);
            return OperationResult<string>.Success(path, "Report exported to " + path + ".");
        }

        public async Task<OperationResult<IReadOnlyList<DataOperationRecord>>> SearchHistoryAsync(DataOperationSearchCriteria criteria, CancellationToken cancellationToken)
        {
            criteria = criteria ?? new DataOperationSearchCriteria { OperationType = DataOperationTypes.Import };
            if (!_appDatabase.IsConfigured)
            {
                return OperationResult<IReadOnlyList<DataOperationRecord>>.Failure("Imports are not recorded because the application database is not configured.");
            }

            string refusal = await _authorization.AuthorizeAsync(AppPermission.ViewReports, "import history", cancellationToken).ConfigureAwait(false);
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
                _logger.Warning(ex, "Reading the import history failed");
                return OperationResult<IReadOnlyList<DataOperationRecord>>.Failure("The import history could not be read: " + FirstLine(ex.Message));
            }
        }

        public async Task<OperationResult<DataOperationDetail>> GetHistoryAsync(Guid dataOperationId, CancellationToken cancellationToken)
        {
            if (!_appDatabase.IsConfigured)
            {
                return OperationResult<DataOperationDetail>.Failure("Imports are not recorded because the application database is not configured.");
            }

            string refusal = await _authorization.AuthorizeAsync(AppPermission.ViewReports, "import history", cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return OperationResult<DataOperationDetail>.Failure(refusal);
            }

            try
            {
                DataOperationDetail detail = await _history.GetAsync(dataOperationId, cancellationToken).ConfigureAwait(false);
                return detail == null
                    ? OperationResult<DataOperationDetail>.Failure("The history entry no longer exists.")
                    : OperationResult<DataOperationDetail>.Success(detail);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Reading import {ImportId} from the history failed", dataOperationId);
                return OperationResult<DataOperationDetail>.Failure("The history entry could not be read: " + FirstLine(ex.Message));
            }
        }

        // ------------------------------------------------------------------ helpers

        private const string NotConnected = "No database connection is active. Connect to the server in Database Connections first.";

        private async Task<string> AuthorizeAsync(bool production, string databaseName, CancellationToken cancellationToken)
        {
            string refusal = await _authorization.AuthorizeAsync(AppPermission.ImportData, databaseName, cancellationToken).ConfigureAwait(false);
            if (refusal == null && production)
            {
                refusal = await _authorization.AuthorizeProductionAsync(ProductionOperation.DataImport, databaseName, cancellationToken).ConfigureAwait(false);
            }

            return refusal;
        }

        private string CheckDatabase(string databaseName)
        {
            if (_activeConnection.Current == null)
            {
                return NotConnected;
            }

            if (string.IsNullOrWhiteSpace(databaseName))
            {
                return "Select the destination database.";
            }

            return RefusalFor(databaseName);
        }

        private string RefusalFor(string databaseName)
        {
            if (RestorePathRules.IsSystemDatabase(databaseName))
            {
                return databaseName + " is a system database. The tool never imports into system databases.";
            }

            string appServer, appDatabase;
            _appDatabase.GetTarget(out appServer, out appDatabase);
            if (!string.IsNullOrEmpty(appDatabase) && string.Equals(appDatabase, databaseName, StringComparison.OrdinalIgnoreCase))
            {
                return databaseName + " is the tool's own application database (history and audit). The tool never imports into it.";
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

        /// <summary>Why the table no longer matches the one the user selected, or null.</summary>
        internal static string DescribeTableChange(TableSchemaInfo selected, TableSchemaInfo current)
        {
            if (current == null)
            {
                return "The table " + selected.FullName + " no longer exists.";
            }

            if (selected.ObjectId != 0 && current.ObjectId != selected.ObjectId)
            {
                return "The table " + selected.FullName + " was dropped and re-created since it was selected. Select it again.";
            }

            if (selected.Columns.Count > 0 && Signature(selected) != Signature(current))
            {
                return "The columns of " + selected.FullName + " changed since the table was selected. Select it again and check the mapping.";
            }

            return null;
        }

        internal static string Signature(TableSchemaInfo table)
        {
            return string.Join("|", table.Columns.Select(c => string.Join(",",
                c.Name, c.TypeName, c.MaxLength.ToString(CultureInfo.InvariantCulture), c.Precision.ToString(CultureInfo.InvariantCulture), c.Scale.ToString(CultureInfo.InvariantCulture),
                c.IsNullable ? "1" : "0", c.IsIdentity ? "1" : "0", c.CanImport ? "1" : "0", c.HasDefault ? "1" : "0", c.IsPrimaryKey ? "1" : "0")));
        }

        /// <summary>The settings of a request as text: a validation applies only while this is unchanged.</summary>
        public static string Fingerprint(ImportRequest request)
        {
            return string.Join("|", request.DatabaseName, request.Table == null ? null : request.Table.FullName, request.File == null ? null : request.File.Fingerprint(),
                request.Mode, request.TransactionMode, request.ExistingRows, request.InvalidRows, request.Identity, request.BatchSize, request.CommandTimeoutSeconds,
                string.Join(";", request.Mappings.Select(m => m.TargetColumn + "<" + m.SourceColumn + "," + m.EmptyValues + "," + m.IsKey)));
        }

        private sealed class FileFacts
        {
            public long Size;

            public DateTime LastWriteUtc;

            public string Sha256;
        }

        private static FileFacts ReadFacts(string path, CancellationToken cancellationToken)
        {
            var info = new FileInfo(path);
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 16))
            using (SHA256 sha = SHA256.Create())
            {
                var buffer = new byte[1 << 16];
                int read;
                while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    sha.TransformBlock(buffer, 0, read, null, 0);
                }

                sha.TransformFinalBlock(buffer, 0, 0);
                return new FileFacts
                {
                    Size = info.Length,
                    LastWriteUtc = info.LastWriteTimeUtc,
                    Sha256 = ImportValueConverter.ToHex(sha.Hash).ToLowerInvariant()
                };
            }
        }

        public static string Describe(ImportMode mode)
        {
            switch (mode)
            {
                case ImportMode.InsertOnly: return "insert only";
                case ImportMode.UpdateExisting: return "update existing";
                case ImportMode.Upsert: return "insert or update";
                case ImportMode.ReplaceData: return "replace data";
                default: return mode.ToString();
            }
        }

        public static string Describe(ImportTransactionMode mode)
        {
            return mode == ImportTransactionMode.AllOrNothing ? "one transaction" : "commit per batch";
        }

        internal static string Summary(ImportResult result)
        {
            var parts = new List<string> { Count(result.Inserted) + " inserted" };
            if (result.Updated > 0 || result.Plan.Request.Mode == ImportMode.UpdateExisting || result.Plan.Request.Mode == ImportMode.Upsert)
            {
                parts.Add(Count(result.Updated) + " updated");
            }

            if (result.Deleted > 0)
            {
                parts.Add(Count(result.Deleted) + " deleted first");
            }

            if (result.SkippedExisting > 0)
            {
                parts.Add(Count(result.SkippedExisting) + " skipped (key exists)");
            }

            if (result.NotFound > 0)
            {
                parts.Add(Count(result.NotFound) + " skipped (no matching record)");
            }

            if (result.Rejected > 0)
            {
                parts.Add(Count(result.Rejected) + " invalid row(s) left out");
            }

            return string.Join(", ", parts);
        }

        internal static string Count(long value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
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

        /// <summary>Reports synchronously on the calling thread (no synchronization context).</summary>
        private sealed class InlineProgress<T> : IProgress<T>
        {
            private readonly Action<T> _handler;

            public InlineProgress(Action<T> handler)
            {
                _handler = handler;
            }

            public void Report(T value)
            {
                _handler(value);
            }
        }
    }
}
