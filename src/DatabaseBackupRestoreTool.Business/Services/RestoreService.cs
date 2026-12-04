using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Constants;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.BackupRestore;
using DatabaseBackupRestoreTool.Data.Repositories;
using DatabaseBackupRestoreTool.Data.SqlServer;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>
    /// Database restores on the server of the active connection.
    /// <list type="bullet">
    /// <item>Everything is checked before the restore (backup set, version, destination, file locations, sessions) and
    /// checked again when the restore starts.</item>
    /// <item>System databases and the tool's own application database are refused.</item>
    /// <item>Replacing a database needs the typed database name; a production database also needs an explicit
    /// authorisation and always gets a full, copy-only, verified safety backup first. If that backup fails, nothing is
    /// restored.</item>
    /// <item>After a restore WITH RECOVERY the database is checked (state, content, orphaned users, DBCC CHECKDB).</item>
    /// <item>Every restore is recorded in dbo.RestoreHistory and the audit trail.</item>
    /// </list>
    /// </summary>
    public sealed class RestoreService : IRestoreService
    {
        private const int HistoryRows = 100;

        private readonly IActiveConnectionContext _activeConnection;
        private readonly ISqlBackupOperations _backupOperations;
        private readonly ISqlRestoreOperations _operations;
        private readonly IRestoreHistoryRepository _history;
        private readonly IBackupHistoryRepository _backupHistory;
        private readonly IBackupService _backup;
        private readonly IAppDatabaseConnectionFactory _appDatabase;
        private readonly IProductionDetector _productionDetector;
        private readonly IAppSessionContext _session;
        private readonly IAuditService _audit;
        private readonly ICurrentUserService _currentUser;
        private readonly IAuthorizationService _authorization;
        private readonly IClock _clock;
        private readonly IAppLogger _logger;
        private int _running;

        public RestoreService(
            IActiveConnectionContext activeConnection,
            ISqlBackupOperations backupOperations,
            ISqlRestoreOperations operations,
            IRestoreHistoryRepository history,
            IBackupHistoryRepository backupHistory,
            IBackupService backup,
            IAppDatabaseConnectionFactory appDatabase,
            IProductionDetector productionDetector,
            IAppSessionContext session,
            IAuditService audit,
            ICurrentUserService currentUser,
            IAuthorizationService authorization,
            IClock clock,
            IAppLogger logger)
        {
            _activeConnection = Guard.NotNull(activeConnection, nameof(activeConnection));
            _backupOperations = Guard.NotNull(backupOperations, nameof(backupOperations));
            _operations = Guard.NotNull(operations, nameof(operations));
            _history = Guard.NotNull(history, nameof(history));
            _backupHistory = Guard.NotNull(backupHistory, nameof(backupHistory));
            _backup = Guard.NotNull(backup, nameof(backup));
            _appDatabase = Guard.NotNull(appDatabase, nameof(appDatabase));
            _productionDetector = Guard.NotNull(productionDetector, nameof(productionDetector));
            _session = Guard.NotNull(session, nameof(session));
            _audit = Guard.NotNull(audit, nameof(audit));
            _currentUser = Guard.NotNull(currentUser, nameof(currentUser));
            _authorization = Guard.NotNull(authorization, nameof(authorization));
            _clock = Guard.NotNull(clock, nameof(clock));
            _logger = Guard.NotNull(logger, nameof(logger)).ForContext<RestoreService>();
        }

        public event EventHandler RunningChanged;

        public bool IsRunning => Volatile.Read(ref _running) == 1;

        // ------------------------------------------------------------------ server and backup file

        public async Task<OperationResult<RestoreServer>> LoadAsync(CancellationToken cancellationToken)
        {
            ActiveConnection connection = _activeConnection.Current;
            if (connection == null)
            {
                return OperationResult<RestoreServer>.Failure("No database connection is active. Connect to the server in Database Connections first.");
            }

            try
            {
                string connectionString = _activeConnection.BuildConnectionString(ConnectionPurpose.Work);
                BackupServerInfo server = await _backupOperations.GetServerInfoAsync(connectionString, cancellationToken).ConfigureAwait(false);
                IReadOnlyList<BackupDatabaseItem> databases = await _backupOperations.ListDatabasesAsync(connectionString, cancellationToken).ConfigureAwait(false);
                KeyValuePair<string, string> folders = await _operations.GetDefaultFoldersAsync(connectionString, cancellationToken).ConfigureAwait(false);
                ProductionAssessment production = AssessServer(connection.Settings);
                return OperationResult<RestoreServer>.Success(new RestoreServer
                {
                    Server = server,
                    Databases = databases,
                    ConnectedDatabase = connection.DatabaseName,
                    DefaultDataFolder = folders.Key,
                    DefaultLogFolder = folders.Value,
                    BackupFolder = await _backup.GetPreExecutionFolderAsync(cancellationToken).ConfigureAwait(false) ?? server.DefaultBackupFolder,
                    SameComputer = IsSameComputer(server),
                    IsProductionServer = production.IsProduction,
                    ProductionReason = production.IsProduction ? production.Describe() : null
                });
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Reading restore information failed");
                return OperationResult<RestoreServer>.Failure("The server could not be queried: " + FirstLine(ex.Message));
            }
        }

        public async Task<RestoreSource> ReadBackupAsync(string filePath, CancellationToken cancellationToken)
        {
            var source = new RestoreSource { FilePath = filePath == null ? null : filePath.Trim() };
            if (_activeConnection.Current == null)
            {
                source.Problem = "No database connection is active.";
                return source;
            }

            string connectionString = _activeConnection.BuildConnectionString(ConnectionPurpose.Work);
            BackupServerInfo server;
            try
            {
                server = await _backupOperations.GetServerInfoAsync(connectionString, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException || ex is InvalidOperationException)
            {
                source.Problem = "The server could not be queried: " + FirstLine(ex.Message);
                return source;
            }

            string pathError = RestorePathRules.ValidateFilePath(source.FilePath, server.Platform, "backup file path");
            if (pathError != null)
            {
                source.Problem = pathError;
                return source;
            }

            try
            {
                source.Sets = await _operations.ReadHeadersAsync(connectionString, source.FilePath, cancellationToken).ConfigureAwait(false);
                if (source.Sets.Count == 0)
                {
                    source.Problem = "The file contains no backup sets.";
                }
            }
            catch (Microsoft.Data.SqlClient.SqlException ex)
            {
                List<SqlServerMessage> errors = ex.Errors.Cast<Microsoft.Data.SqlClient.SqlError>()
                    .Select(e => new SqlServerMessage { Number = e.Number, Severity = e.Class, Message = e.Message }).ToList();
                source.Problem = "The backup file cannot be read: " + FirstLine(errors.Count > 0 ? errors[0].Message : ex.Message);
                source.Hint = RestoreErrorAdvisor.GetHint(errors, server, null);
            }

            _logger.Information("Read backup file {File}: {Count} backup set(s){Problem}", source.FilePath, source.Sets.Count,
                source.Problem == null ? string.Empty : " - " + source.Problem);
            return source;
        }

        public async Task<BackupFileVerification> VerifyBackupAsync(string filePath, BackupSetHeader set, IProgress<RestoreProgress> progress, CancellationToken cancellationToken)
        {
            Guard.NotNull(set, nameof(set));
            var verification = new BackupFileVerification();
            if (_activeConnection.Current == null)
            {
                verification.Status = BackupVerificationStatus.NotVerified;
                verification.Message = "No database connection is active.";
                return verification;
            }

            string connectionString = _activeConnection.BuildConnectionString(ConnectionPurpose.Work);
            Report(progress, "Verifying", 0, "Verifying backup set " + set.Position + " (RESTORE VERIFYONLY" + (set.HasChecksums ? " WITH CHECKSUM" : string.Empty) + ")...");
            SqlCommandOutcome outcome = await _backupOperations.VerifyAsync(connectionString, filePath, set.Position, set.HasChecksums,
                (percent, message) => Report(progress, "Verifying", percent, message), cancellationToken).ConfigureAwait(false);
            verification.Duration = outcome.Duration;
            if (outcome.Succeeded)
            {
                verification.Status = BackupVerificationStatus.Verified;
                verification.Message = "The backup set is complete and readable" + (set.HasChecksums ? " and its checksums are correct." : " (it has no checksums to check).");
            }
            else if (outcome.Cancelled)
            {
                verification.Status = BackupVerificationStatus.NotVerified;
                verification.Message = "Verification was cancelled.";
            }
            else if (outcome.Errors.Any(e => e.Number == 262 || e.Number == 229 || e.Number == 916))
            {
                verification.Status = BackupVerificationStatus.NotVerified;
                verification.Message = "The login may not verify backups (RESTORE VERIFYONLY needs CREATE DATABASE permission).";
            }
            else
            {
                verification.Status = BackupVerificationStatus.Failed;
                verification.Message = "Verification FAILED: " + (outcome.Error == null ? "unknown error" : FirstLine(outcome.Error.Message));
                verification.Hint = RestoreErrorAdvisor.GetHint(outcome.Errors, null, null);
            }

            Report(progress, "Verifying", verification.Status == BackupVerificationStatus.Verified ? 100 : (int?)null, verification.Message);
            await _audit.RecordAsync(AuditCategories.Restore, "VerifyBackup", verification.Status == BackupVerificationStatus.Failed ? AuditOutcomes.Failure : AuditOutcomes.Success,
                string.Format(CultureInfo.InvariantCulture, "File={0}; Position={1}; Result={2}", filePath, set.Position, verification.Status)).ConfigureAwait(false);
            return verification;
        }

        // ------------------------------------------------------------------ checks

        public async Task<RestoreAssessment> AssessAsync(RestoreRequest request, CancellationToken cancellationToken)
        {
            Guard.NotNull(request, nameof(request));
            var items = new List<CheckItem>();
            var assessment = new RestoreAssessment
            {
                FilePath = request.FilePath == null ? null : request.FilePath.Trim(),
                TargetDatabase = request.TargetDatabase == null ? null : request.TargetDatabase.Trim()
            };

            ActiveConnection connection = _activeConnection.Current;
            if (connection == null)
            {
                return Finish(assessment, items, CheckLevel.Error, "No database connection is active.");
            }

            string connectionString = _activeConnection.BuildConnectionString(ConnectionPurpose.Work);
            BackupServerInfo server;
            IReadOnlyList<BackupDatabaseItem> databases;
            try
            {
                server = await _backupOperations.GetServerInfoAsync(connectionString, cancellationToken).ConfigureAwait(false);
                databases = await _backupOperations.ListDatabasesAsync(connectionString, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException || ex is InvalidOperationException)
            {
                return Finish(assessment, items, CheckLevel.Error, "The server could not be queried: " + FirstLine(ex.Message));
            }

            if (!server.SupportsDiskBackups)
            {
                return Finish(assessment, items, CheckLevel.Error, "This server cannot restore backups from disk (Azure SQL Database / Managed Instance).");
            }

            // 1. Backup set.
            string pathError = RestorePathRules.ValidateFilePath(assessment.FilePath, server.Platform, "backup file path");
            if (pathError != null)
            {
                return Finish(assessment, items, CheckLevel.Error, pathError);
            }

            IReadOnlyList<BackupSetHeader> sets;
            try
            {
                sets = await _operations.ReadHeadersAsync(connectionString, assessment.FilePath, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException || ex is InvalidOperationException)
            {
                return Finish(assessment, items, CheckLevel.Error, "The backup file cannot be read: " + FirstLine(ex.Message));
            }

            assessment.Set = sets.FirstOrDefault(s => s.Position == request.Position);
            if (assessment.Set == null)
            {
                return Finish(assessment, items, CheckLevel.Error, "The file has no backup set at position " + request.Position + ".");
            }

            BackupSetHeader set = assessment.Set;
            AddBackupSetItems(items, set, server);
            assessment.SuggestedTestName = RestorePathRules.SuggestTestName(set.DatabaseName, databases.Select(d => d.Name));

            // 2. Destination database.
            string nameError = RestorePathRules.ValidateDatabaseName(assessment.TargetDatabase);
            if (nameError != null)
            {
                items.Add(new CheckItem(CheckLevel.Error, nameError));
                assessment.Items = items;
                return assessment;
            }

            string target = assessment.TargetDatabase;
            string appServer, appDatabase;
            _appDatabase.GetTarget(out appServer, out appDatabase);
            if (!string.IsNullOrEmpty(appDatabase) && string.Equals(appDatabase, target, StringComparison.OrdinalIgnoreCase))
            {
                items.Add(new CheckItem(CheckLevel.Error, target + " is the name of the tool's own application database (history and audit). The tool never restores over it."));
            }

            BackupDatabaseItem existing = databases.FirstOrDefault(d => string.Equals(d.Name, target, StringComparison.OrdinalIgnoreCase));
            assessment.TargetExists = existing != null;
            assessment.TargetState = existing == null ? null : existing.State;
            if (existing != null)
            {
                assessment.TargetDatabase = target = existing.Name;
            }

            bool restoring = existing != null && string.Equals(existing.State, "RESTORING", StringComparison.OrdinalIgnoreCase);
            if (set.Type == BackupType.Full)
            {
                assessment.ReplacesExisting = existing != null;
                items.Add(existing == null
                    ? new CheckItem(CheckLevel.Ok, "A new database " + target + " is created. No existing database is changed.")
                    : new CheckItem(CheckLevel.Warning, "The existing database " + target + " (" + (existing.State ?? "unknown state").ToLowerInvariant()
                                                        + ") is REPLACED. All its current data is overwritten."));
                if (existing != null && !string.Equals(set.DatabaseName, target, StringComparison.OrdinalIgnoreCase))
                {
                    items.Add(new CheckItem(CheckLevel.Warning, "The backup is of " + set.DatabaseName + ", a different database than " + target + "."));
                }
            }
            else if (set.Type.HasValue)
            {
                assessment.AppliesToRestoring = restoring;
                items.Add(restoring
                    ? new CheckItem(CheckLevel.Ok, "The " + BackupService.Describe(set.Type.Value).ToLowerInvariant() + " backup is applied to " + target + ", which is waiting for more backups (RESTORING).")
                    : new CheckItem(CheckLevel.Error, "A " + BackupService.Describe(set.Type.Value).ToLowerInvariant() + " backup can only be applied to a database that was restored WITH NORECOVERY "
                                                      + "(RESTORING state)" + (existing == null ? ": " + target + " does not exist." : ": " + target + " is " + (existing.State ?? "not restoring").ToLowerInvariant() + ".")));
            }

            if (string.Equals(target, connection.DatabaseName, StringComparison.OrdinalIgnoreCase) && existing != null)
            {
                items.Add(new CheckItem(CheckLevel.Warning, target + " is the database of the active connection. Its connections from this application are closed for the restore."));
            }

            // 3. Production protection.
            ProductionAssessment production = AssessTarget(connection.Settings, target);
            assessment.IsProductionTarget = production.IsProduction;
            assessment.ProductionReason = production.IsProduction ? production.Describe() : null;
            if (production.IsProduction)
            {
                items.Add(new CheckItem(assessment.ReplacesExisting ? CheckLevel.Warning : CheckLevel.Information, "PRODUCTION: " + production.Describe()
                    + (assessment.ReplacesExisting ? " Replacing it needs your explicit authorisation, and a safety backup is always taken first." : string.Empty)));
            }
            else if (connection.Settings.Environment == DatabaseEnvironment.Production)
            {
                items.Add(new CheckItem(CheckLevel.Warning, "The connection profile is marked Production. " + target + " is not the profile's database, but it is on the same server."));
            }

            // 3b. Role and security policy.
            string refusal = await _authorization.AuthorizeAsync(AppPermission.RestoreDatabase, target, cancellationToken).ConfigureAwait(false);
            if (refusal == null && production.IsProduction)
            {
                refusal = await _authorization.AuthorizeProductionAsync(
                    assessment.ReplacesExisting || assessment.AppliesToRestoring ? ProductionOperation.ReplaceDatabase : ProductionOperation.Restore,
                    target, cancellationToken).ConfigureAwait(false);
            }

            if (refusal != null)
            {
                items.Add(new CheckItem(CheckLevel.Error, refusal));
            }

            if (assessment.ReplacesExisting && set.Type == BackupType.Full && !production.IsProduction
                && string.Equals(set.DatabaseName, target, StringComparison.OrdinalIgnoreCase))
            {
                items.Add(new CheckItem(CheckLevel.Information, "To test with a copy instead, restore into a separate database such as " + assessment.SuggestedTestName + "."));
            }

            // 4. Sessions and safety backup of the database being replaced.
            bool online = existing != null && string.Equals(existing.State, "ONLINE", StringComparison.OrdinalIgnoreCase);
            if (assessment.ReplacesExisting)
            {
                await AddReplaceItemsAsync(connectionString, request, assessment, items, server, online, cancellationToken).ConfigureAwait(false);
            }

            // 5. File locations (full restores create or overwrite the database files).
            if (set.Type == BackupType.Full)
            {
                await AddFileItemsAsync(connectionString, request, assessment, items, server, cancellationToken).ConfigureAwait(false);
            }

            // 6. Recovery.
            items.Add(request.Recovery
                ? new CheckItem(CheckLevel.Information, "WITH RECOVERY: the database is usable after the restore; no further backups can be applied to it.")
                : new CheckItem(CheckLevel.Information, "WITH NORECOVERY: the database stays in the RESTORING state (not usable) so that differential or log backups can be applied next."));
            if (request.Checksum && !set.HasChecksums)
            {
                items.Add(new CheckItem(CheckLevel.Information, "The backup has no checksums, so the restore runs without CHECKSUM."));
            }

            if (!request.Recovery && request.CheckIntegrity)
            {
                items.Add(new CheckItem(CheckLevel.Information, "The integrity check (DBCC CHECKDB) runs only after a restore WITH RECOVERY."));
            }

            assessment.Items = items;
            return assessment;
        }

        private static void AddBackupSetItems(List<CheckItem> items, BackupSetHeader set, BackupServerInfo server)
        {
            if (!set.Type.HasValue)
            {
                items.Add(new CheckItem(CheckLevel.Error, "Backup set " + set.Position + " is a " + (set.TypeDescription ?? "file, filegroup or partial").ToLowerInvariant()
                                                          + " backup. The tool restores full, differential and log backups only."));
            }
            else
            {
                items.Add(new CheckItem(CheckLevel.Ok, string.Format(CultureInfo.CurrentCulture, "{0} backup of {1} from {2}, taken {3}{4}.",
                    BackupService.Describe(set.Type.Value), set.DatabaseName, set.ServerName,
                    set.FinishDate.HasValue ? set.FinishDate.Value.ToString("g", CultureInfo.CurrentCulture) : "at an unknown time",
                    set.IsCopyOnly ? " (copy-only)" : string.Empty)));
            }

            if (set.IsSnapshot)
            {
                items.Add(new CheckItem(CheckLevel.Error, "The backup set is a snapshot backup (VSS / storage snapshot). Restore it with the tool that created it."));
            }

            if (set.IsDamaged)
            {
                items.Add(new CheckItem(CheckLevel.Error, "SQL Server marked the backup set as damaged. Use another backup."));
            }

            if (set.HasIncompleteMetadata)
            {
                items.Add(new CheckItem(CheckLevel.Warning, "The backup set has incomplete metadata (a tail-log backup of a damaged database)."));
            }

            int? serverMajor = RestorePathRules.MajorVersion(server.ProductVersion);
            if (set.SoftwareVersionMajor.HasValue && serverMajor.HasValue)
            {
                if (set.SoftwareVersionMajor.Value > serverMajor.Value)
                {
                    items.Add(new CheckItem(CheckLevel.Error, "The backup was taken on " + RestorePathRules.VersionName(set.SoftwareVersionMajor) + " (" + set.SoftwareVersion
                                                              + "). This server runs " + RestorePathRules.VersionName(serverMajor) + " (" + server.ProductVersion
                                                              + "). Backups cannot be restored on an older version."));
                }
                else if (set.SoftwareVersionMajor.Value < serverMajor.Value)
                {
                    items.Add(new CheckItem(CheckLevel.Information, "The backup is from " + RestorePathRules.VersionName(set.SoftwareVersionMajor)
                                                                    + "; the restored database is upgraded to this server's version and cannot be restored on the older version again."));
                }
            }

            if (set.IsEncrypted)
            {
                items.Add(new CheckItem(CheckLevel.Information, "The backup is encrypted: the certificate or key must exist in the master database of this server."));
            }
        }

        private async Task AddReplaceItemsAsync(string connectionString, RestoreRequest request, RestoreAssessment assessment, List<CheckItem> items,
            BackupServerInfo server, bool online, CancellationToken cancellationToken)
        {
            string target = assessment.TargetDatabase;
            if (online)
            {
                assessment.ActiveSessions = await _operations.CountSessionsAsync(connectionString, target, cancellationToken).ConfigureAwait(false);
                if (assessment.ActiveSessions > 0)
                {
                    items.Add(request.DisconnectUsers
                        ? new CheckItem(CheckLevel.Warning, assessment.ActiveSessions + " other session(s) use " + target + ". They are disconnected and their open transactions are rolled back.")
                        : new CheckItem(CheckLevel.Warning, assessment.ActiveSessions + " other session(s) use " + target + ". The restore fails unless they disconnect; select 'Disconnect other users' to end them."));
                }
                else if (assessment.ActiveSessions == 0)
                {
                    items.Add(new CheckItem(CheckLevel.Ok, "No other sessions use " + target + "."));
                }
                else
                {
                    items.Add(new CheckItem(CheckLevel.Information, "Other sessions using " + target + " cannot be counted (the login lacks VIEW SERVER STATE)."));
                }
            }

            assessment.SafetyBackupForced = assessment.IsProductionTarget;
            assessment.SafetyBackupPlanned = online && (request.SafetyBackup || assessment.IsProductionTarget);
            if (!online)
            {
                items.Add(new CheckItem(assessment.IsProductionTarget ? CheckLevel.Warning : CheckLevel.Information, "No safety backup can be taken: " + target + " is "
                    + (assessment.TargetState ?? "not online").ToLowerInvariant() + "."));
                return;
            }

            if (!assessment.SafetyBackupPlanned)
            {
                items.Add(new CheckItem(CheckLevel.Warning, "No safety backup is taken. The current contents of " + target + " cannot be recovered with this tool after the restore."));
                return;
            }

            string folder = !string.IsNullOrWhiteSpace(request.SafetyBackupFolder)
                ? request.SafetyBackupFolder.Trim()
                : await _backup.GetPreExecutionFolderAsync(cancellationToken).ConfigureAwait(false);
            assessment.SafetyBackupFolder = folder;
            string folderError = folder == null ? "The server has no default backup folder: enter a folder for the safety backup." : BackupPathRules.ValidateFolder(folder, server.Platform);
            items.Add(folderError != null
                ? new CheckItem(CheckLevel.Error, "Safety backup: " + folderError)
                : new CheckItem(CheckLevel.Ok, "A full, copy-only, verified safety backup of " + target + " is taken to " + folder + " before the restore"
                                               + (assessment.SafetyBackupForced ? " (always done for production databases)." : ".")));
        }

        private async Task AddFileItemsAsync(string connectionString, RestoreRequest request, RestoreAssessment assessment, List<CheckItem> items,
            BackupServerInfo server, CancellationToken cancellationToken)
        {
            IReadOnlyList<BackupFileEntry> entries;
            KeyValuePair<string, string> folders;
            try
            {
                entries = await _operations.ReadFileListAsync(connectionString, assessment.FilePath, assessment.Set.Position, cancellationToken).ConfigureAwait(false);
                folders = await _operations.GetDefaultFoldersAsync(connectionString, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException || ex is InvalidOperationException)
            {
                items.Add(new CheckItem(CheckLevel.Error, "The file list of the backup cannot be read: " + FirstLine(ex.Message)));
                return;
            }

            IReadOnlyList<ServerDatabaseFile> serverFiles = null;
            try
            {
                serverFiles = await _operations.GetServerFilesAsync(connectionString, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException || ex is InvalidOperationException)
            {
                items.Add(new CheckItem(CheckLevel.Warning, "The files of other databases are not visible to this login; conflicts are detected only when the restore runs."));
            }

            string target = assessment.TargetDatabase;
            StringComparer pathComparer = server.Platform == ServerHostPlatform.Windows ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
            List<ServerDatabaseFile> targetFiles = (serverFiles ?? new ServerDatabaseFile[0])
                .Where(f => assessment.ReplacesExisting && string.Equals(f.DatabaseName, target, StringComparison.OrdinalIgnoreCase)).ToList();
            var moves = new List<RestoreFileMove>();
            bool firstData = true, firstLog = true;
            foreach (BackupFileEntry entry in entries)
            {
                bool first = entry.FileType == "L" ? firstLog : entry.FileType == "D" && firstData;
                if (entry.FileType == "L")
                {
                    firstLog = false;
                }
                else if (entry.FileType == "D")
                {
                    firstData = false;
                }

                var move = new RestoreFileMove
                {
                    LogicalName = entry.LogicalName,
                    FileType = entry.FileType,
                    OriginalPath = entry.PhysicalName,
                    SizeBytes = entry.SizeBytes
                };

                string chosen;
                ServerDatabaseFile current = targetFiles.FirstOrDefault(f => string.Equals(f.LogicalName, entry.LogicalName, StringComparison.OrdinalIgnoreCase));
                if (request.FilePaths != null && request.FilePaths.TryGetValue(entry.LogicalName, out chosen) && !string.IsNullOrWhiteSpace(chosen))
                {
                    move.TargetPath = chosen.Trim();
                    move.Edited = true;
                }
                else if (current != null)
                {
                    move.TargetPath = current.PhysicalName;
                }
                else
                {
                    string folder = entry.FileType == "L" ? folders.Value : folders.Key;
                    move.TargetPath = folder == null ? null : RestorePathRules.ProposeFilePath(folder, target, entry, first, server.Platform);
                }

                move.ReusesTargetFile = current != null && move.TargetPath != null && pathComparer.Equals(current.PhysicalName, move.TargetPath);
                move.Problem = RestorePathRules.ValidateFilePath(move.TargetPath, server.Platform, "file path");
                if (move.Problem == null && serverFiles != null)
                {
                    ServerDatabaseFile other = serverFiles.FirstOrDefault(f => !string.Equals(f.DatabaseName, target, StringComparison.OrdinalIgnoreCase)
                                                                               && pathComparer.Equals(f.PhysicalName, move.TargetPath));
                    if (other != null)
                    {
                        move.Problem = "The file is used by the database " + other.DatabaseName + ".";
                    }
                }

                moves.Add(move);
            }

            foreach (IGrouping<string, RestoreFileMove> duplicate in moves.Where(m => m.TargetPath != null).GroupBy(m => m.TargetPath, pathComparer).Where(g => g.Count() > 1))
            {
                foreach (RestoreFileMove move in duplicate)
                {
                    move.Problem = move.Problem ?? "Two files of the backup would use the same path.";
                }
            }

            await CheckFilesOnDiskAsync(connectionString, moves, items, server, cancellationToken).ConfigureAwait(false);

            assessment.Files = moves;
            foreach (RestoreFileMove move in moves.Where(m => m.Problem != null))
            {
                items.Add(new CheckItem(CheckLevel.Error, move.LogicalName + ": " + move.Problem));
            }

            if (moves.All(m => m.Problem == null))
            {
                items.Add(new CheckItem(CheckLevel.Ok, string.Format(CultureInfo.CurrentCulture, "{0} database file(s), {1} in total{2}.", moves.Count,
                    FormatHelper.FormatBytes(moves.Sum(m => m.SizeBytes)),
                    moves.Any(m => m.ReusesTargetFile) ? "; the files of the replaced database are overwritten" : "; new files are created")));
            }
        }

        private async Task CheckFilesOnDiskAsync(string connectionString, List<RestoreFileMove> moves, List<CheckItem> items, BackupServerInfo server, CancellationToken cancellationToken)
        {
            List<RestoreFileMove> valid = moves.Where(m => m.Problem == null).ToList();
            if (valid.Count == 0)
            {
                return;
            }

            IDictionary<string, bool?> exists;
            try
            {
                exists = await _operations.FilesExistAsync(connectionString, valid.Where(m => !m.ReusesTargetFile).Select(m => m.TargetPath), cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException || ex is InvalidOperationException)
            {
                exists = new Dictionary<string, bool?>();
            }

            foreach (RestoreFileMove move in valid.Where(m => !m.ReusesTargetFile))
            {
                bool? found;
                if (exists.TryGetValue(move.TargetPath, out found) && found == true)
                {
                    move.Problem = "A file already exists at " + move.TargetPath + ". The tool does not overwrite files of other databases; choose another path.";
                }
            }

            // Free space and folder existence per folder (reused files of the replaced database already take their space).
            foreach (IGrouping<string, RestoreFileMove> group in valid.Where(m => m.Problem == null)
                         .GroupBy(m => RestorePathRules.FolderOf(m.TargetPath, server.Platform), server.Platform == ServerHostPlatform.Windows ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal))
            {
                BackupDestinationProbe probe;
                try
                {
                    probe = await _backupOperations.ProbeDestinationAsync(connectionString, group.Key, null, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException || ex is InvalidOperationException)
                {
                    continue;
                }

                if (probe.FolderExists == false && group.Any(m => m.FileType != "F"))
                {
                    foreach (RestoreFileMove move in group)
                    {
                        move.Problem = "The folder " + group.Key + " does not exist on " + HostLabel(server) + ", or the SQL Server service cannot access it.";
                    }

                    continue;
                }

                long needed = group.Where(m => !m.ReusesTargetFile).Sum(m => m.SizeBytes);
                if (probe.FreeBytes.HasValue && needed > probe.FreeBytes.Value)
                {
                    items.Add(new CheckItem(CheckLevel.Warning, string.Format(CultureInfo.CurrentCulture, "{0} needs {1}, but only {2} is free on {3}. The restore may fail.",
                        group.Key, FormatHelper.FormatBytes(needed), FormatHelper.FormatBytes(probe.FreeBytes.Value), probe.Volume)));
                }
            }
        }

        public string ValidateConfirmation(RestoreAssessment assessment, RestoreConfirmation confirmation)
        {
            if (assessment == null || !assessment.CanStart)
            {
                return "Resolve the problems listed in the checks first.";
            }

            confirmation = confirmation ?? new RestoreConfirmation();
            if (assessment.ReplacesExisting)
            {
                if (!confirmation.ConfirmReplace)
                {
                    return "Confirm that the existing database " + assessment.TargetDatabase + " is replaced.";
                }

                if (!string.Equals((confirmation.TypedDatabaseName ?? string.Empty).Trim(), assessment.TargetDatabase, StringComparison.Ordinal))
                {
                    return "Type the database name " + assessment.TargetDatabase + " exactly to confirm the replacement.";
                }
            }

            if (assessment.RequiresProductionAuthorization && !confirmation.AuthorizeProduction)
            {
                return "Confirm that you are authorised to replace the PRODUCTION database " + assessment.TargetDatabase + ".";
            }

            return null;
        }

        // ------------------------------------------------------------------ restore

        public async Task<RestoreResult> RestoreAsync(RestoreRequest request, RestoreConfirmation confirmation, IProgress<RestoreProgress> progress, CancellationToken cancellationToken)
        {
            Guard.NotNull(request, nameof(request));
            var log = new List<string>();
            var result = new RestoreResult
            {
                TargetDatabase = request.TargetDatabase,
                FilePath = request.FilePath,
                Position = request.Position,
                Recovery = request.Recovery,
                StartedUtc = _clock.UtcNow,
                Status = RestoreStatus.Failed,
                DatabaseUnchanged = true
            };

            if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
            {
                return Refuse(result, "Another restore is running. Wait until it has finished.", log);
            }

            RaiseRunningChanged();
            try
            {
                return await RunRestoreAsync(request, confirmation, progress, result, log, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                Volatile.Write(ref _running, 0);
                RaiseRunningChanged();
            }
        }

        private async Task<RestoreResult> RunRestoreAsync(RestoreRequest request, RestoreConfirmation confirmation, IProgress<RestoreProgress> progress,
            RestoreResult result, List<string> log, CancellationToken cancellationToken)
        {
            if (_activeConnection.Current == null)
            {
                return Refuse(result, "No database connection is active.", log);
            }

            // 1. Everything is checked again: the server may have changed since the page showed the checks.
            RestoreAssessment assessment = await AssessAsync(request, cancellationToken).ConfigureAwait(false);
            CheckItem blocking = assessment.Items.FirstOrDefault(i => i.Level == CheckLevel.Error);
            if (blocking != null || assessment.Set == null || !assessment.Set.Type.HasValue)
            {
                return Refuse(result, blocking != null ? blocking.Text : "The backup set cannot be restored.", log);
            }

            string missing = ValidateConfirmation(assessment, confirmation);
            if (missing != null)
            {
                return Refuse(result, "Not confirmed: " + missing, log);
            }

            string connectionString = _activeConnection.BuildConnectionString(ConnectionPurpose.Work);
            BackupServerInfo server = await _backupOperations.GetServerInfoAsync(connectionString, cancellationToken).ConfigureAwait(false);
            BackupSetHeader set = assessment.Set;
            string target = assessment.TargetDatabase;
            result.TargetDatabase = target;
            result.Type = set.Type;
            result.ReplacedExisting = assessment.ReplacesExisting;

            var record = new RestoreHistoryRecord
            {
                ServerName = server.ServerName,
                SourceFilePath = assessment.FilePath,
                BackupSetPosition = set.Position,
                BackupType = set.Type.Value,
                SourceServerName = set.ServerName,
                SourceDatabaseName = set.DatabaseName,
                BackupFinishDate = set.FinishDate,
                TargetDatabaseName = target,
                ReplacedExisting = assessment.ReplacesExisting,
                IsProductionTarget = assessment.IsProductionTarget,
                WithRecovery = request.Recovery,
                AuthorizedBy = assessment.ReplacesExisting ? _currentUser.UserName : null,
                ExecutedBy = _currentUser.UserName,
                MachineName = _currentUser.MachineName
            };

            // 2. Safety backup of the database being replaced. Without it, nothing is restored.
            if (assessment.SafetyBackupPlanned)
            {
                Log(log, progress, "Safety backup", 0, "Taking a safety backup of " + target + " before it is replaced...");
                result.SafetyBackup = await _backup.BackupBeforeRestoreAsync(target, assessment.SafetyBackupFolder,
                    new SynchronousProgress<BackupProgress>(p => Log(log, progress, "Safety backup", p.Percent, p.Message)), cancellationToken).ConfigureAwait(false);
                if (!result.SafetyBackup.Succeeded || result.SafetyBackup.Verification == BackupVerificationStatus.Failed)
                {
                    result.Status = result.SafetyBackup.Status == BackupStatus.Cancelled ? RestoreStatus.Cancelled : RestoreStatus.Failed;
                    result.Error = result.SafetyBackup.Error;
                    result.Hint = result.SafetyBackup.Hint;
                    result.Message = "The safety backup " + (result.SafetyBackup.Status == BackupStatus.Cancelled ? "was cancelled" : "FAILED")
                                     + ", so nothing was restored. " + target + " was not changed.";
                    record.SafetyBackupFile = result.SafetyBackup.FilePath;
                    record.SafetyBackupHistoryId = result.SafetyBackup.HistoryId;
                    return await FinishAsync(result, record, server, log, progress, recordStart: true).ConfigureAwait(false);
                }

                record.SafetyBackupFile = result.SafetyBackup.FilePath;
                record.SafetyBackupHistoryId = result.SafetyBackup.HistoryId;
            }

            // 3. History and audit before anything changes.
            record.SourceBackupHistoryId = await FindSourceBackupAsync(server.ServerName, set, assessment.FilePath).ConfigureAwait(false);
            await StartHistoryAsync(record, result).ConfigureAwait(false);
            bool checksum = request.Checksum && set.HasChecksums;
            bool disconnect = request.DisconnectUsers && assessment.ReplacesExisting && string.Equals(assessment.TargetState, "ONLINE", StringComparison.OrdinalIgnoreCase);
            Log(log, progress, "Restoring", 0, string.Format(CultureInfo.InvariantCulture, "{0} restore of {1} (set {2} of {3}) into {4} on {5}{6}{7}{8}.",
                BackupService.Describe(set.Type.Value), set.DatabaseName, set.Position, assessment.FilePath, target, server.ServerName,
                assessment.ReplacesExisting ? ", REPLACING the existing database" : string.Empty,
                request.Recovery ? ", WITH RECOVERY" : ", WITH NORECOVERY", checksum ? ", with checksum" : string.Empty));
            foreach (RestoreFileMove move in assessment.Files)
            {
                Log(log, progress, "Restoring", null, "  " + move.LogicalName + " -> " + move.TargetPath);
            }

            if (disconnect)
            {
                Log(log, progress, "Restoring", null, "Other sessions of " + target + " are disconnected (SINGLE_USER WITH ROLLBACK IMMEDIATE).");
            }

            await _audit.RecordAsync(AuditCategories.Restore, "RestoreDatabase", AuditOutcomes.Info, string.Format(CultureInfo.InvariantCulture,
                "Server={0}; Target={1}; File={2}; Position={3}; Type={4}; Replace={5}; Production={6}; Recovery={7}; SafetyBackup={8}; Disconnect={9}",
                server.ServerName, target, assessment.FilePath, set.Position, set.Type, assessment.ReplacesExisting, assessment.IsProductionTarget,
                request.Recovery, record.SafetyBackupFile, disconnect)).ConfigureAwait(false);

            // 4. Restore.
            var command = new RestoreCommand
            {
                DatabaseName = target,
                FilePath = assessment.FilePath,
                Position = set.Position,
                Type = set.Type.Value,
                Replace = assessment.ReplacesExisting,
                Recovery = request.Recovery,
                Checksum = checksum,
                Moves = assessment.Files.Select(m => new KeyValuePair<string, string>(m.LogicalName, m.TargetPath)).ToList()
            };
            SqlCommandOutcome outcome = await _operations.RestoreAsync(connectionString, command, disconnect,
                (percent, message) => Log(log, progress, "Restoring", percent, message), cancellationToken).ConfigureAwait(false);
            result.DatabaseUnchanged = false;

            if (outcome.Succeeded)
            {
                result.Status = RestoreStatus.Succeeded;
                await VerifyRestoredAsync(connectionString, request, result, log, progress, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                result.Status = outcome.Cancelled ? RestoreStatus.Cancelled : RestoreStatus.Failed;
                result.Error = outcome.Error;
                foreach (SqlServerMessage error in outcome.Errors)
                {
                    Log(log, progress, "Restoring", null, (error.Number != 0 ? "Msg " + error.Number + ": " : string.Empty) + error.Message);
                }

                result.Hint = outcome.Cancelled ? null : RestoreErrorAdvisor.GetHint(outcome.Errors, server, target);
                await DescribeStateAfterFailureAsync(connectionString, assessment, disconnect, result, log, progress).ConfigureAwait(false);
            }

            return await FinishAsync(result, record, server, log, progress, recordStart: false).ConfigureAwait(false);
        }

        private async Task VerifyRestoredAsync(string connectionString, RestoreRequest request, RestoreResult result, List<string> log, IProgress<RestoreProgress> progress, CancellationToken cancellationToken)
        {
            string target = result.TargetDatabase;
            try
            {
                result.Summary = await _operations.GetSummaryAsync(connectionString, target, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException || ex is InvalidOperationException)
            {
                Log(log, progress, "Checking", null, "The state of " + target + " could not be read: " + FirstLine(ex.Message));
            }

            RestoredDatabaseSummary summary = result.Summary;
            if (summary != null)
            {
                Log(log, progress, "Checking", null, string.Format(CultureInfo.CurrentCulture, "{0} is {1} ({2}, {3} recovery){4}{5}.", target, summary.State,
                    summary.UserAccess, summary.RecoveryModel,
                    summary.SizeBytes.HasValue ? ", " + FormatHelper.FormatBytes(summary.SizeBytes.Value) : string.Empty,
                    summary.UserTables.HasValue ? string.Format(CultureInfo.CurrentCulture, ", {0} user table(s), {1:N0} row(s)", summary.UserTables, summary.TotalRows ?? 0) : string.Empty));
                if (summary.OrphanedUsers.Count > 0)
                {
                    Log(log, progress, "Checking", null, "Database users without a login on this server (orphaned): " + string.Join(", ", summary.OrphanedUsers)
                                                         + ". Map them to logins (ALTER USER ... WITH LOGIN) if they need access.");
                }
            }

            if (!request.Recovery)
            {
                bool restoring = summary != null && string.Equals(summary.State, "RESTORING", StringComparison.OrdinalIgnoreCase);
                result.Verification = BackupVerificationStatus.NotVerified;
                result.VerificationMessage = restoring
                    ? target + " is in the RESTORING state, waiting for more backups. Restore the next differential or log backup, and the last one WITH RECOVERY."
                    : target + " is " + (summary == null ? "in an unknown state" : summary.State) + ".";
                return;
            }

            if (summary == null || !string.Equals(summary.State, "ONLINE", StringComparison.OrdinalIgnoreCase))
            {
                result.Verification = BackupVerificationStatus.Failed;
                result.VerificationMessage = target + " is not online after the restore (" + (summary == null ? "state unknown" : summary.State) + ").";
                return;
            }

            if (!request.CheckIntegrity)
            {
                result.Verification = BackupVerificationStatus.NotVerified;
                result.VerificationMessage = target + " is online. The integrity check (DBCC CHECKDB) was turned off.";
                return;
            }

            Log(log, progress, "Checking", null, "Checking the integrity of " + target + " (DBCC CHECKDB)...");
            SqlCommandOutcome check = await _operations.CheckDatabaseAsync(connectionString, target, (percent, message) => Log(log, progress, "Checking", percent, message), cancellationToken).ConfigureAwait(false);
            if (check.Succeeded)
            {
                result.Verification = BackupVerificationStatus.Verified;
                result.VerificationMessage = target + " is online and DBCC CHECKDB found no errors.";
            }
            else if (check.Cancelled)
            {
                result.Verification = BackupVerificationStatus.NotVerified;
                result.VerificationMessage = "The integrity check was cancelled; the restore itself completed.";
            }
            else if (check.Errors.Any(e => e.Number == 262 || e.Number == 229 || e.Number == 916 || e.Number == 2571))
            {
                result.Verification = BackupVerificationStatus.NotVerified;
                result.VerificationMessage = target + " is online. The login may not run DBCC CHECKDB (it needs db_owner or sysadmin).";
            }
            else
            {
                result.Verification = BackupVerificationStatus.Failed;
                result.VerificationMessage = "DBCC CHECKDB reported " + check.Errors.Count + " error(s) in " + target + ": " + (check.Error == null ? "unknown error" : FirstLine(check.Error.Message));
                foreach (SqlServerMessage error in check.Errors.Take(20))
                {
                    Log(log, progress, "Checking", null, "Msg " + error.Number + ": " + error.Message);
                }
            }
        }

        private async Task DescribeStateAfterFailureAsync(string connectionString, RestoreAssessment assessment, bool disconnected, RestoreResult result, List<string> log, IProgress<RestoreProgress> progress)
        {
            string target = assessment.TargetDatabase;
            RestoredDatabaseSummary summary = null;
            try
            {
                if (disconnected && await _operations.SetMultiUserAsync(connectionString, target, CancellationToken.None).ConfigureAwait(false))
                {
                    Log(log, progress, "Restoring", null, target + " was set back to MULTI_USER.");
                }

                summary = await _operations.GetSummaryAsync(connectionString, target, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException || ex is InvalidOperationException)
            {
                Log(log, progress, "Restoring", null, "The state of " + target + " could not be read: " + FirstLine(ex.Message));
            }

            result.Summary = summary;
            if (summary == null)
            {
                result.DatabaseUnchanged = !assessment.TargetExists;
                return;
            }

            bool restoringNow = string.Equals(summary.State, "RESTORING", StringComparison.OrdinalIgnoreCase);
            bool wasRestoring = string.Equals(assessment.TargetState, "RESTORING", StringComparison.OrdinalIgnoreCase);
            if (restoringNow && !wasRestoring)
            {
                string safety = result.SafetyBackup != null && result.SafetyBackup.Succeeded ? " The safety backup " + result.SafetyBackup.FilePath + " holds its previous contents." : string.Empty;
                string note = target + " was left in the RESTORING state and is not usable. Run the restore again" + (string.IsNullOrEmpty(safety) ? "." : ", or restore the safety backup." + safety);
                result.Hint = string.IsNullOrEmpty(result.Hint) ? note : result.Hint + " " + note;
            }
            else if (!restoringNow && assessment.TargetExists)
            {
                result.DatabaseUnchanged = true;
            }
        }

        private async Task<RestoreResult> FinishAsync(RestoreResult result, RestoreHistoryRecord record, BackupServerInfo server, List<string> log, IProgress<RestoreProgress> progress, bool recordStart)
        {
            if (recordStart)
            {
                await StartHistoryAsync(record, result).ConfigureAwait(false);
            }

            result.Duration = _clock.UtcNow - result.StartedUtc;
            result.Message = result.Message ?? Summarize(result);
            Log(log, progress, result.Succeeded ? "Completed" : "Failed", result.Succeeded ? 100 : (int?)null, result.Message + (result.Hint == null ? string.Empty : " " + result.Hint));
            result.Log = log;
            await CompleteHistoryAsync(record, result).ConfigureAwait(false);
            await _audit.RecordAsync(AuditCategories.Restore, "RestoreDatabase", result.Succeeded ? AuditOutcomes.Success : AuditOutcomes.Failure, string.Format(CultureInfo.InvariantCulture,
                "Server={0}; Target={1}; File={2}; Position={3}; Status={4}; Verification={5}; SafetyBackup={6}; Error={7}",
                server.ServerName, result.TargetDatabase, result.FilePath, result.Position, result.Status, result.Verification, record.SafetyBackupFile,
                result.Error == null ? null : result.Error.Number.ToString(CultureInfo.InvariantCulture))).ConfigureAwait(false);
            _logger.Information("Restore of {File} (set {Position}) into {Database} on {Server}: {Status}, verification {Verification}, {Duration}",
                result.FilePath, result.Position, result.TargetDatabase, server.ServerName, result.Status, result.Verification, FormatHelper.FormatDuration(result.Duration));
            if (!result.DatabaseUnchanged)
            {
                _session.Update(s =>
                {
                    s.LastRestoreServer = server.ServerName;
                    s.LastRestoreDatabase = result.TargetDatabase;
                    s.LastRestoreStatus = result.Status;
                    s.LastRestoreUtc = _clock.UtcNow;
                });
            }

            return result;
        }

        private async Task StartHistoryAsync(RestoreHistoryRecord record, RestoreResult result)
        {
            if (!_appDatabase.IsConfigured || record.RestoreHistoryId != 0)
            {
                return;
            }

            record.StartedUtc = result.StartedUtc;
            try
            {
                record.RestoreHistoryId = await _history.StartAsync(record, CancellationToken.None).ConfigureAwait(false);
                result.HistoryId = record.RestoreHistoryId;
            }
            catch (Exception ex)
            {
                result.HistoryError = "The restore could not be recorded in the application database: " + FirstLine(ex.Message);
                _logger.Warning(ex, "Recording the restore in the history failed");
            }
        }

        private async Task CompleteHistoryAsync(RestoreHistoryRecord record, RestoreResult result)
        {
            if (record.RestoreHistoryId == 0)
            {
                return;
            }

            record.Status = result.Status;
            record.CompletedUtc = _clock.UtcNow;
            record.VerificationStatus = result.Verification;
            record.VerificationMessage = result.VerificationMessage;
            record.ErrorNumber = result.Error == null || result.Error.Number == 0 ? (int?)null : result.Error.Number;
            record.ErrorMessage = result.Status == RestoreStatus.Succeeded ? null : result.Message + (result.Error == null ? string.Empty : " " + result.Error.Message);
            try
            {
                await _history.CompleteAsync(record, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                result.HistoryError = "The restore result could not be saved in the application database: " + FirstLine(ex.Message);
                _logger.Warning(ex, "Saving the restore result failed");
            }
        }

        /// <summary>The tool's own record of the backup being restored (links the restore to it), or null.</summary>
        private async Task<long?> FindSourceBackupAsync(string serverName, BackupSetHeader set, string filePath)
        {
            if (!_appDatabase.IsConfigured || string.IsNullOrEmpty(set.DatabaseName) || !string.Equals(set.ServerName, serverName, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            try
            {
                BackupHistoryRecord match = (await _backupHistory.ListAsync(serverName, set.DatabaseName, HistoryRows, CancellationToken.None).ConfigureAwait(false))
                    .FirstOrDefault(r => r.Status == BackupStatus.Succeeded && string.Equals(r.FilePath, filePath, StringComparison.OrdinalIgnoreCase)
                                         && (r.BackupSetPosition ?? 1) == set.Position);
                return match == null ? (long?)null : match.BackupHistoryId;
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Looking up the source backup in the history failed");
                return null;
            }
        }

        public async Task<OperationResult<IReadOnlyList<RestoreHistoryRecord>>> ListHistoryAsync(string databaseName, CancellationToken cancellationToken)
        {
            if (!_appDatabase.IsConfigured)
            {
                return OperationResult<IReadOnlyList<RestoreHistoryRecord>>.Failure("Restores are not recorded because the application database is not configured.");
            }

            if (_activeConnection.Current == null)
            {
                return OperationResult<IReadOnlyList<RestoreHistoryRecord>>.Success(new RestoreHistoryRecord[0]);
            }

            try
            {
                BackupServerInfo server = await _backupOperations.GetServerInfoAsync(_activeConnection.BuildConnectionString(ConnectionPurpose.Work), cancellationToken).ConfigureAwait(false);
                IReadOnlyList<RestoreHistoryRecord> records = await _history.ListAsync(server.ServerName, string.IsNullOrWhiteSpace(databaseName) ? null : databaseName, HistoryRows, cancellationToken).ConfigureAwait(false);
                return OperationResult<IReadOnlyList<RestoreHistoryRecord>>.Success(records);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Reading the restore history failed");
                return OperationResult<IReadOnlyList<RestoreHistoryRecord>>.Failure("The restore history could not be read: " + FirstLine(ex.Message));
            }
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>
        /// The destination is production when its name, the server or the instance matches a production pattern, or when it
        /// is the database of a connection profile whose environment is Production.
        /// </summary>
        private ProductionAssessment AssessTarget(ConnectionSettings settings, string targetDatabase)
        {
            return _productionDetector.AssessDatabase(settings, targetDatabase);
        }

        private ProductionAssessment AssessServer(ConnectionSettings settings)
        {
            ConnectionSettings candidate = settings.Clone();
            candidate.DatabaseName = null;
            return _productionDetector.Assess(candidate);
        }

        private bool IsSameComputer(BackupServerInfo server)
        {
            return !string.IsNullOrEmpty(server.HostName) && string.Equals(server.HostName, _currentUser.MachineName, StringComparison.OrdinalIgnoreCase);
        }

        private static RestoreAssessment Finish(RestoreAssessment assessment, List<CheckItem> items, CheckLevel level, string text)
        {
            items.Add(new CheckItem(level, text));
            assessment.Items = items;
            return assessment;
        }

        private RestoreResult Refuse(RestoreResult result, string message, List<string> log)
        {
            result.Status = RestoreStatus.Failed;
            result.DatabaseUnchanged = true;
            result.Message = message;
            log.Add(Timestamp() + message);
            result.Log = log;
            _logger.Warning("Restore into {Database} not started: {Reason}", result.TargetDatabase, message);
            return result;
        }

        private void Log(List<string> log, IProgress<RestoreProgress> progress, string stage, int? percent, string message)
        {
            lock (log)
            {
                log.Add(Timestamp() + message);
            }

            Report(progress, stage, percent, message);
        }

        private static void Report(IProgress<RestoreProgress> progress, string stage, int? percent, string message)
        {
            if (progress != null)
            {
                progress.Report(new RestoreProgress { Stage = stage, Percent = percent, Message = message });
            }
        }

        private string Timestamp()
        {
            return _clock.UtcNow.ToLocalTime().ToString("HH:mm:ss  ", CultureInfo.CurrentCulture);
        }

        private static string Summarize(RestoreResult result)
        {
            switch (result.Status)
            {
                case RestoreStatus.Succeeded:
                    return string.Format(CultureInfo.CurrentCulture, "Restore of {0} completed in {1}. {2}", result.TargetDatabase,
                        FormatHelper.FormatDuration(result.Duration), result.VerificationMessage);
                case RestoreStatus.Cancelled:
                    return "The restore of " + result.TargetDatabase + " was cancelled.";
                default:
                    return "The restore of " + result.TargetDatabase + " FAILED" + (result.Error == null ? "." : ": " + FirstLine(result.Error.Message));
            }
        }

        private static string HostLabel(BackupServerInfo server)
        {
            return string.IsNullOrEmpty(server.HostName) ? "the SQL Server computer" : server.HostName;
        }

        private static string FirstLine(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return string.Empty;
            }

            int newline = message.IndexOfAny(new[] { '\r', '\n' });
            return newline > 0 ? message.Substring(0, newline) : message;
        }

        private void RaiseRunningChanged()
        {
            EventHandler handler = RunningChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        /// <summary>Forwards progress on the reporting thread (keeps the order of messages; the UI marshals itself).</summary>
        private sealed class SynchronousProgress<T> : IProgress<T>
        {
            private readonly Action<T> _handler;

            public SynchronousProgress(Action<T> handler)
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
