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
using DatabaseBackupRestoreTool.Data.Preferences;
using DatabaseBackupRestoreTool.Data.Repositories;
using DatabaseBackupRestoreTool.Data.SqlServer;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>
    /// Database backups (Full, Differential, Transaction log) on the server of the active connection.
    /// <list type="bullet">
    /// <item>The folder is a folder on the SQL Server computer; SQL Server checks it (xp_fileexist) and reports the free space
    /// of its volume. The SQL Server service account writes the file.</item>
    /// <item>Existing files are never overwritten: a name that already exists is refused.</item>
    /// <item>Backups use CHECKSUM and are verified with RESTORE VERIFYONLY unless the user turns verification off.</item>
    /// <item>Every backup is recorded in dbo.BackupHistory and the audit trail.</item>
    /// </list>
    /// </summary>
    public sealed class BackupService : IBackupService
    {
        private const int HistoryRows = 100;

        private readonly IActiveConnectionContext _activeConnection;
        private readonly ISqlBackupOperations _operations;
        private readonly IBackupHistoryRepository _history;
        private readonly IAppDatabaseConnectionFactory _appDatabase;
        private readonly IUserPreferencesStore _preferences;
        private readonly IAppSessionContext _session;
        private readonly IAuditService _audit;
        private readonly ICurrentUserService _currentUser;
        private readonly IAuthorizationService _authorization;
        private readonly IProductionDetector _productionDetector;
        private readonly IClock _clock;
        private readonly IAppLogger _logger;
        private readonly object _cacheSync = new object();
        private string _cachedFingerprint;
        private BackupServerInfo _cachedServer;
        private int _running;

        public BackupService(
            IActiveConnectionContext activeConnection,
            ISqlBackupOperations operations,
            IBackupHistoryRepository history,
            IAppDatabaseConnectionFactory appDatabase,
            IUserPreferencesStore preferences,
            IAppSessionContext session,
            IAuditService audit,
            ICurrentUserService currentUser,
            IAuthorizationService authorization,
            IProductionDetector productionDetector,
            IClock clock,
            IAppLogger logger)
        {
            _activeConnection = Guard.NotNull(activeConnection, nameof(activeConnection));
            _operations = Guard.NotNull(operations, nameof(operations));
            _history = Guard.NotNull(history, nameof(history));
            _appDatabase = Guard.NotNull(appDatabase, nameof(appDatabase));
            _preferences = Guard.NotNull(preferences, nameof(preferences));
            _session = Guard.NotNull(session, nameof(session));
            _audit = Guard.NotNull(audit, nameof(audit));
            _currentUser = Guard.NotNull(currentUser, nameof(currentUser));
            _authorization = Guard.NotNull(authorization, nameof(authorization));
            _productionDetector = Guard.NotNull(productionDetector, nameof(productionDetector));
            _clock = Guard.NotNull(clock, nameof(clock));
            _logger = Guard.NotNull(logger, nameof(logger)).ForContext<BackupService>();
        }

        public event EventHandler RunningChanged;

        public bool IsRunning => Volatile.Read(ref _running) == 1;

        public bool BackupBeforeExecution
        {
            get { return _preferences.Load().BackupBeforeExecution; }
            set
            {
                UserPreferences preferences = _preferences.Load();
                preferences.BackupBeforeExecution = value;
                SavePreferences(preferences);
            }
        }

        // ------------------------------------------------------------------ target and checks

        public async Task<OperationResult<BackupTarget>> LoadTargetAsync(string databaseName, CancellationToken cancellationToken)
        {
            ActiveConnection connection = _activeConnection.Current;
            if (connection == null)
            {
                return OperationResult<BackupTarget>.Failure("No database connection is active. Connect to the server in Database Connections first.");
            }

            try
            {
                string connectionString = _activeConnection.BuildConnectionString(ConnectionPurpose.Work);
                BackupServerInfo server = await GetServerAsync(connectionString, cancellationToken).ConfigureAwait(false);
                IReadOnlyList<BackupDatabaseItem> databases = await _operations.ListDatabasesAsync(connectionString, cancellationToken).ConfigureAwait(false);
                string selected = !string.IsNullOrEmpty(databaseName) ? databaseName : connection.DatabaseName;
                DatabaseBackupInfo database = string.IsNullOrEmpty(selected)
                    ? null
                    : await _operations.GetDatabaseInfoAsync(connectionString, selected, cancellationToken).ConfigureAwait(false);
                var target = new BackupTarget
                {
                    Server = server,
                    Databases = databases,
                    ConnectedDatabase = connection.DatabaseName,
                    Database = database,
                    Types = GetTypeOptions(server, database),
                    PreferredFolder = PreferredFolder(server),
                    SameComputer = !string.IsNullOrEmpty(server.HostName)
                                   && string.Equals(server.HostName, _currentUser.MachineName, StringComparison.OrdinalIgnoreCase)
                };
                return database == null && !string.IsNullOrEmpty(selected)
                    ? OperationResult<BackupTarget>.Failure("The database '" + selected + "' does not exist on " + server.ServerName + " or is not visible to this login.")
                    : OperationResult<BackupTarget>.Success(target);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Reading backup information failed");
                return OperationResult<BackupTarget>.Failure("The server could not be queried: " + FirstLine(ex.Message));
            }
        }

        /// <summary>Which backup types the database supports, with the reason when one is not possible.</summary>
        internal static IReadOnlyList<BackupTypeOption> GetTypeOptions(BackupServerInfo server, DatabaseBackupInfo database)
        {
            var full = new BackupTypeOption { Type = BackupType.Full, Available = true };
            var differential = new BackupTypeOption { Type = BackupType.Differential, Available = true };
            var log = new BackupTypeOption { Type = BackupType.Log, Available = true };
            var all = new[] { full, differential, log };

            string common = null;
            if (server != null && !server.SupportsDiskBackups)
            {
                common = "This server cannot write backups to disk (Azure SQL Database / Managed Instance).";
            }
            else if (database == null)
            {
                common = "Select a database.";
            }
            else if (!string.Equals(database.State, "ONLINE", StringComparison.OrdinalIgnoreCase))
            {
                common = "The database is " + (database.State ?? "not online").ToLowerInvariant() + ".";
            }

            if (common != null)
            {
                foreach (BackupTypeOption option in all)
                {
                    option.Available = false;
                    option.Reason = common;
                }

                return all;
            }

            if (database.CanBackupDatabase == false)
            {
                full.Available = differential.Available = false;
                full.Reason = differential.Reason = "The login has no BACKUP DATABASE permission (db_backupoperator, db_owner or sysadmin).";
            }

            bool isMaster = string.Equals(database.Name, "master", StringComparison.OrdinalIgnoreCase);
            if (differential.Available && isMaster)
            {
                differential.Available = false;
                differential.Reason = "The master database supports only full backups.";
            }
            else if (differential.Available && !database.HasDifferentialBase)
            {
                differential.Available = false;
                differential.Reason = "A differential backup needs a full (not copy-only) backup as its base. Take a full backup first.";
            }

            if (isMaster || string.Equals(database.RecoveryModel, "SIMPLE", StringComparison.OrdinalIgnoreCase))
            {
                log.Available = false;
                log.Reason = "The database uses the SIMPLE recovery model, which has no transaction log backups.";
            }
            else if (database.CanBackupLog == false)
            {
                log.Available = false;
                log.Reason = "The login has no BACKUP LOG permission.";
            }
            else if (!database.HasLogChain)
            {
                log.Available = false;
                log.Reason = "No full backup has started the log chain yet. Take a full backup first.";
            }

            return all;
        }

        public async Task<DestinationAssessment> CheckDestinationAsync(BackupRequest request, CancellationToken cancellationToken)
        {
            Guard.NotNull(request, nameof(request));
            var items = new List<CheckItem>();
            var assessment = new DestinationAssessment();
            if (_activeConnection.Current == null)
            {
                items.Add(new CheckItem(CheckLevel.Error, "No database connection is active."));
                assessment.Items = items;
                return assessment;
            }

            string connectionString = _activeConnection.BuildConnectionString(ConnectionPurpose.Work);
            BackupServerInfo server;
            DatabaseBackupInfo database = null;
            try
            {
                server = await GetServerAsync(connectionString, cancellationToken).ConfigureAwait(false);
                if (!string.IsNullOrEmpty(request.DatabaseName))
                {
                    database = await _operations.GetDatabaseInfoAsync(connectionString, request.DatabaseName, cancellationToken).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException || ex is InvalidOperationException)
            {
                items.Add(new CheckItem(CheckLevel.Error, "The server could not be queried: " + FirstLine(ex.Message)));
                assessment.Items = items;
                return assessment;
            }

            string host = HostLabel(server);
            string folderError = BackupPathRules.ValidateFolder(request.Folder, server.Platform);
            string fileError = BackupPathRules.ValidateFileName(request.FileName);
            if (folderError != null)
            {
                items.Add(new CheckItem(CheckLevel.Error, folderError));
            }

            if (fileError != null)
            {
                items.Add(new CheckItem(CheckLevel.Error, fileError));
            }

            BackupTypeOption option = GetTypeOptions(server, database).First(o => o.Type == request.Type);
            if (!option.Available)
            {
                items.Add(new CheckItem(CheckLevel.Error, option.Reason));
            }

            bool sameComputer = !string.IsNullOrEmpty(server.HostName) && string.Equals(server.HostName, _currentUser.MachineName, StringComparison.OrdinalIgnoreCase);
            items.Add(new CheckItem(CheckLevel.Information, sameComputer
                ? "SQL Server runs on this computer (" + server.HostName + "): the folder is a folder of this computer."
                : "SQL Server runs on " + host + " (" + server.Platform + "): the folder is on " + host + ", not on this computer."));

            assessment.EstimatedBytes = Estimate(request.Type, database);
            if (folderError == null && fileError == null)
            {
                string path = BackupPathRules.Combine(request.Folder, request.FileName, server.Platform);
                assessment.FilePath = path;
                BackupDestinationProbe probe;
                try
                {
                    probe = await _operations.ProbeDestinationAsync(connectionString, request.Folder, path, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException || ex is InvalidOperationException)
                {
                    probe = new BackupDestinationProbe { Problem = FirstLine(ex.Message) };
                }

                AddProbeItems(items, probe, request, server, host, assessment);
            }

            items.Add(new CheckItem(CheckLevel.Information, "The file is written by "
                + (string.IsNullOrEmpty(server.ServiceAccount) ? "the SQL Server service account" : "the SQL Server service account " + server.ServiceAccount)
                + ", which needs write permission on the folder. The backup itself proves it."));
            assessment.Items = items;
            return assessment;
        }

        private static void AddProbeItems(List<CheckItem> items, BackupDestinationProbe probe, BackupRequest request, BackupServerInfo server, string host, DestinationAssessment assessment)
        {
            if (probe.FolderExists == true)
            {
                items.Add(new CheckItem(CheckLevel.Ok, "The folder exists on " + host + " (checked by SQL Server)."));
            }
            else if (probe.FolderExists == false)
            {
                items.Add(new CheckItem(CheckLevel.Error, "The folder " + request.Folder + " does not exist on " + host + ", or the SQL Server service cannot access it."));
            }
            else
            {
                items.Add(new CheckItem(CheckLevel.Warning, "SQL Server could not check the folder" + (probe.Problem == null ? "." : ": " + probe.Problem) + " It is checked when the backup starts."));
            }

            if (probe.FileExists == true)
            {
                items.Add(new CheckItem(CheckLevel.Error, "A file named " + request.FileName + " already exists in the folder. Backups never overwrite files: choose another name."));
            }
            else if (probe.FileExists == false)
            {
                items.Add(new CheckItem(CheckLevel.Ok, "No file with this name exists yet."));
            }

            assessment.FreeBytes = probe.FreeBytes;
            string estimate = assessment.EstimatedBytes.HasValue ? "up to about " + FormatHelper.FormatBytes(assessment.EstimatedBytes.Value) + " (before compression)" : "unknown";
            if (probe.FreeBytes.HasValue)
            {
                bool tooSmall = assessment.EstimatedBytes.HasValue && probe.FreeBytes.Value < assessment.EstimatedBytes.Value;
                items.Add(new CheckItem(tooSmall ? CheckLevel.Warning : CheckLevel.Ok, string.Format(CultureInfo.CurrentCulture,
                    "{0} free on {1} ({2}); estimated backup size {3}.{4}", FormatHelper.FormatBytes(probe.FreeBytes.Value), probe.Volume, host, estimate,
                    tooSmall ? " The backup may not fit unless compression reduces it enough." : string.Empty)));
            }
            else
            {
                items.Add(new CheckItem(CheckLevel.Information, "The free space of the destination is not known (network path, or the login lacks VIEW SERVER STATE). Estimated backup size " + estimate + "."));
            }
        }

        internal static long? Estimate(BackupType type, DatabaseBackupInfo database)
        {
            if (database == null)
            {
                return null;
            }

            switch (type)
            {
                case BackupType.Log:
                    return database.LogUsedBytes ?? database.LogAllocatedBytes;
                default:
                    long? data = database.DataUsedBytes ?? database.DataAllocatedBytes;
                    return data.HasValue ? data.Value + (database.LogUsedBytes ?? 0) : (long?)null;
            }
        }

        // ------------------------------------------------------------------ backup

        public string SuggestFileName(string databaseName, BackupType type, BackupPurpose purpose)
        {
            return BackupPathRules.BuildFileName(databaseName, type, purpose, _clock.UtcNow.ToLocalTime());
        }

        public async Task<string> GetPreExecutionFolderAsync(CancellationToken cancellationToken)
        {
            if (_activeConnection.Current == null)
            {
                return null;
            }

            try
            {
                BackupServerInfo server = await GetServerAsync(_activeConnection.BuildConnectionString(ConnectionPurpose.Work), cancellationToken).ConfigureAwait(false);
                return server.SupportsDiskBackups ? PreferredFolder(server) : null;
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException || ex is InvalidOperationException)
            {
                _logger.Warning(ex, "Reading the backup folder of the server failed");
                return null;
            }
        }

        public Task<BackupResult> BackupBeforeExecutionAsync(string databaseName, string folder, Guid? executionSessionId, IProgress<BackupProgress> progress, CancellationToken cancellationToken)
        {
            return BackupAsync(new BackupRequest
            {
                DatabaseName = databaseName,
                Type = BackupType.Full,
                Purpose = BackupPurpose.PreExecution,
                Folder = folder,
                FileName = SuggestFileName(databaseName, BackupType.Full, BackupPurpose.PreExecution),
                CopyOnly = true,
                Checksum = true,
                Verify = true,
                ExecutionSessionId = executionSessionId
            }, progress, cancellationToken);
        }

        public Task<BackupResult> BackupBeforeRestoreAsync(string databaseName, string folder, IProgress<BackupProgress> progress, CancellationToken cancellationToken)
        {
            return BackupAsync(new BackupRequest
            {
                DatabaseName = databaseName,
                Type = BackupType.Full,
                Purpose = BackupPurpose.PreRestore,
                Folder = folder,
                FileName = SuggestFileName(databaseName, BackupType.Full, BackupPurpose.PreRestore),
                CopyOnly = true,
                Checksum = true,
                Verify = true
            }, progress, cancellationToken);
        }

        public async Task<BackupResult> BackupAsync(BackupRequest request, IProgress<BackupProgress> progress, CancellationToken cancellationToken)
        {
            Guard.NotNull(request, nameof(request));
            var log = new List<string>();
            var result = new BackupResult { DatabaseName = request.DatabaseName, Type = request.Type, StartedUtc = _clock.UtcNow, Status = BackupStatus.Failed };
            if (request.Purpose != BackupPurpose.Manual && (request.Type != BackupType.Full || !request.CopyOnly))
            {
                return Refuse(result, request.Purpose == BackupPurpose.PreRestore
                    ? "A backup before a restore must be a full, copy-only backup."
                    : "A backup before script execution must be a full, copy-only backup.", log);
            }

            string refusal = await AuthorizeAsync(request.DatabaseName, cancellationToken).ConfigureAwait(false);
            if (refusal != null)
            {
                return Refuse(result, refusal, log);
            }

            if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
            {
                return Refuse(result, "Another backup is running. Wait until it has finished.", log);
            }

            RaiseRunningChanged();
            try
            {
                return await RunBackupAsync(request, progress, result, log, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                Volatile.Write(ref _running, 0);
                RaiseRunningChanged();
            }
        }

        private async Task<BackupResult> RunBackupAsync(BackupRequest request, IProgress<BackupProgress> progress, BackupResult result, List<string> log, CancellationToken cancellationToken)
        {
            if (_activeConnection.Current == null)
            {
                return Refuse(result, "No database connection is active.", log);
            }

            string connectionString = _activeConnection.BuildConnectionString(ConnectionPurpose.Work);

            // 1. Checks before anything is written.
            DestinationAssessment assessment = await CheckDestinationAsync(request, cancellationToken).ConfigureAwait(false);
            CheckItem blocking = assessment.Items.FirstOrDefault(i => i.Level == CheckLevel.Error);
            if (blocking != null)
            {
                return Refuse(result, blocking.Text, log);
            }

            BackupServerInfo server = await GetServerAsync(connectionString, cancellationToken).ConfigureAwait(false);
            result.FilePath = assessment.FilePath;
            bool compressed = request.Compression ?? server.CompressionDefault;
            if (compressed && !server.SupportsCompression)
            {
                return Refuse(result, "This edition of SQL Server does not support backup compression.", log);
            }

            // 2. History: the backup is recorded before it starts (failures here do not prevent the backup).
            var record = new BackupHistoryRecord
            {
                ServerName = server.ServerName,
                DatabaseName = request.DatabaseName,
                BackupType = request.Type,
                IsCopyOnly = request.CopyOnly,
                Purpose = request.Purpose,
                FilePath = result.FilePath,
                IsCompressed = compressed,
                HasChecksum = request.Checksum,
                ExecutionSessionId = request.ExecutionSessionId,
                ExecutedBy = _currentUser.UserName,
                MachineName = _currentUser.MachineName,
                StartedUtc = result.StartedUtc
            };
            if (_appDatabase.IsConfigured)
            {
                try
                {
                    record.BackupHistoryId = await _history.StartAsync(record, CancellationToken.None).ConfigureAwait(false);
                    result.HistoryId = record.BackupHistoryId;
                }
                catch (Exception ex)
                {
                    result.HistoryError = "The backup could not be recorded in the application database: " + FirstLine(ex.Message);
                    _logger.Warning(ex, "Recording the backup in the history failed");
                }
            }

            Log(log, progress, "Backing up", null, string.Format(CultureInfo.InvariantCulture, "{0} backup of {1} on {2} to {3}{4}{5}{6}.",
                Describe(request.Type), request.DatabaseName, server.ServerName, result.FilePath, request.CopyOnly ? ", copy-only" : string.Empty,
                compressed ? ", compressed" : string.Empty, request.Checksum ? ", with checksum" : string.Empty));
            await _audit.RecordAsync(AuditCategories.Backup, "BackupDatabase", AuditOutcomes.Info, string.Format(CultureInfo.InvariantCulture,
                "Server={0}; Database={1}; Type={2}; CopyOnly={3}; Purpose={4}; File={5}; ExecutionSession={6}",
                server.ServerName, request.DatabaseName, request.Type, request.CopyOnly, request.Purpose, result.FilePath, request.ExecutionSessionId)).ConfigureAwait(false);

            // 3. Backup.
            SqlCommandOutcome outcome = await _operations.BackupAsync(connectionString, new BackupCommand
            {
                DatabaseName = request.DatabaseName,
                Type = request.Type,
                FilePath = result.FilePath,
                CopyOnly = request.CopyOnly,
                Compression = request.Compression,
                Checksum = request.Checksum,
                Name = request.DatabaseName + " " + Describe(request.Type).ToLowerInvariant() + " backup",
                Description = (request.Purpose == BackupPurpose.PreExecution ? "Before script execution " + request.ExecutionSessionId
                               : request.Purpose == BackupPurpose.PreRestore ? "Before a restore replaced the database" : "Manual backup")
                              + " by " + _currentUser.UserName + " with " + AppConstants.ApplicationName
            }, (percent, message) => Log(log, progress, "Backing up", percent, message), cancellationToken).ConfigureAwait(false);

            if (outcome.Succeeded)
            {
                result.Status = BackupStatus.Succeeded;
                await ReadBackupSetAsync(connectionString, request, result, log).ConfigureAwait(false);
                if (request.Verify)
                {
                    await VerifyAsync(connectionString, request, result, log, progress, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    result.Verification = BackupVerificationStatus.NotVerified;
                    result.VerificationMessage = "Verification was turned off.";
                }

                SavePreferredFolder(server, request.Folder);
            }
            else
            {
                result.Status = outcome.Cancelled ? BackupStatus.Cancelled : BackupStatus.Failed;
                result.Error = outcome.Error;
                result.Hint = outcome.Cancelled ? "An incomplete file may remain at " + result.FilePath + " on " + HostLabel(server) + "; it is not a usable backup."
                    : BackupErrorAdvisor.GetHint(outcome.Errors, server, request.Folder);
                foreach (SqlServerMessage error in outcome.Errors)
                {
                    Log(log, progress, "Backing up", null, (error.Number != 0 ? "Msg " + error.Number + ": " : string.Empty) + error.Message);
                }
            }

            // 4. Outcome.
            result.Duration = _clock.UtcNow - result.StartedUtc;
            result.Message = Summarize(result);
            Log(log, progress, result.Succeeded ? "Completed" : "Failed", result.Succeeded ? 100 : (int?)null, result.Message + (result.Hint == null ? string.Empty : " " + result.Hint));
            result.Log = log;
            await CompleteHistoryAsync(record, result).ConfigureAwait(false);
            await _audit.RecordAsync(AuditCategories.Backup, "BackupDatabase", result.Succeeded ? AuditOutcomes.Success : AuditOutcomes.Failure, string.Format(CultureInfo.InvariantCulture,
                "Server={0}; Database={1}; Type={2}; File={3}; Status={4}; Verification={5}; Size={6}; Error={7}",
                server.ServerName, request.DatabaseName, request.Type, result.FilePath, result.Status, result.Verification, result.SizeBytes,
                result.Error == null ? null : result.Error.Number.ToString(CultureInfo.InvariantCulture))).ConfigureAwait(false);
            _logger.Information("Backup of {Database} on {Server} to {File}: {Status}, verification {Verification}, {Duration}",
                request.DatabaseName, server.ServerName, result.FilePath, result.Status, result.Verification, FormatHelper.FormatDuration(result.Duration));

            if (string.Equals(request.DatabaseName, _activeConnection.Current == null ? null : _activeConnection.Current.DatabaseName, StringComparison.OrdinalIgnoreCase))
            {
                _session.Update(s =>
                {
                    s.BackupOutcome = result.Succeeded ? OperationOutcome.Succeeded : OperationOutcome.Failed;
                    if (result.Succeeded)
                    {
                        s.LastBackupFile = result.FilePath;
                        s.LastBackupUtc = _clock.UtcNow;
                    }
                });
            }

            return result;
        }

        private async Task ReadBackupSetAsync(string connectionString, BackupRequest request, BackupResult result, List<string> log)
        {
            try
            {
                ServerBackupSet set = await _operations.FindBackupSetAsync(connectionString, request.DatabaseName, result.FilePath, CancellationToken.None).ConfigureAwait(false);
                if (set != null)
                {
                    result.SizeBytes = set.SizeBytes;
                    result.CompressedSizeBytes = set.CompressedSizeBytes;
                    result.Position = set.Position;
                    result.FirstLsn = set.FirstLsn;
                    result.LastLsn = set.LastLsn;
                    if (result.Appended)
                    {
                        log.Add(Timestamp() + "The file already contained backup sets; this backup was added as set " + set.Position + ".");
                    }
                }
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException || ex is InvalidOperationException)
            {
                log.Add(Timestamp() + "The backup details could not be read from msdb (" + FirstLine(ex.Message) + ").");
            }
        }

        private async Task VerifyAsync(string connectionString, BackupRequest request, BackupResult result, List<string> log, IProgress<BackupProgress> progress, CancellationToken cancellationToken)
        {
            Log(log, progress, "Verifying", 0, "Verifying the backup (RESTORE VERIFYONLY" + (request.Checksum ? " WITH CHECKSUM" : string.Empty) + ")...");
            SqlCommandOutcome verify = await _operations.VerifyAsync(connectionString, result.FilePath, result.Position ?? 1, request.Checksum,
                (percent, message) => Log(log, progress, "Verifying", percent, message), cancellationToken).ConfigureAwait(false);
            if (verify.Succeeded)
            {
                result.Verification = BackupVerificationStatus.Verified;
                result.VerificationMessage = "The backup set is valid" + (request.Checksum ? " and its checksums are correct." : ".");
            }
            else if (verify.Cancelled)
            {
                result.Verification = BackupVerificationStatus.NotVerified;
                result.VerificationMessage = "Verification was cancelled; the backup itself completed.";
            }
            else if (verify.Errors.Any(e => e.Number == 262 || e.Number == 229 || e.Number == 916))
            {
                result.Verification = BackupVerificationStatus.NotVerified;
                result.VerificationMessage = "The login may not verify backups (RESTORE VERIFYONLY needs CREATE DATABASE permission).";
            }
            else
            {
                result.Verification = BackupVerificationStatus.Failed;
                result.VerificationMessage = "Verification FAILED: " + (verify.Error == null ? "unknown error" : FirstLine(verify.Error.Message));
            }

            Log(log, progress, "Verifying", result.Verification == BackupVerificationStatus.Verified ? 100 : (int?)null, result.VerificationMessage);
        }

        private async Task CompleteHistoryAsync(BackupHistoryRecord record, BackupResult result)
        {
            if (record.BackupHistoryId == 0)
            {
                return;
            }

            record.Status = result.Status;
            record.CompletedUtc = _clock.UtcNow;
            record.BackupSizeBytes = result.SizeBytes;
            record.CompressedSizeBytes = result.CompressedSizeBytes;
            record.BackupSetPosition = result.Position;
            record.FirstLsn = result.FirstLsn;
            record.LastLsn = result.LastLsn;
            record.VerificationStatus = result.Verification;
            record.VerificationMessage = result.VerificationMessage;
            record.ErrorNumber = result.Error == null || result.Error.Number == 0 ? (int?)null : result.Error.Number;
            record.ErrorMessage = result.Error == null ? null : result.Error.Message;
            try
            {
                await _history.CompleteAsync(record, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                result.HistoryError = "The backup result could not be saved in the application database: " + FirstLine(ex.Message);
                _logger.Warning(ex, "Saving the backup result failed");
            }
        }

        // ------------------------------------------------------------------ existing backups

        public async Task<BackupList> ListBackupsAsync(string databaseName, CancellationToken cancellationToken)
        {
            var notes = new List<string>();
            var items = new List<BackupListItem>();
            if (_activeConnection.Current == null || string.IsNullOrEmpty(databaseName))
            {
                return new BackupList();
            }

            string connectionString = _activeConnection.BuildConnectionString(ConnectionPurpose.Work);
            string serverName = null;
            try
            {
                serverName = (await GetServerAsync(connectionString, cancellationToken).ConfigureAwait(false)).ServerName;
                foreach (ServerBackupSet set in await _operations.GetServerHistoryAsync(connectionString, databaseName, HistoryRows, cancellationToken).ConfigureAwait(false))
                {
                    items.Add(new BackupListItem
                    {
                        FinishedUtc = set.FinishUtc,
                        Type = set.Type,
                        IsCopyOnly = set.IsCopyOnly,
                        SizeBytes = set.SizeBytes,
                        CompressedSizeBytes = set.CompressedSizeBytes,
                        FilePath = set.DevicePath,
                        Position = set.Position,
                        Status = set.IsDamaged ? "Damaged" : "Succeeded",
                        TakenBy = set.UserName,
                        FromServer = true,
                        IsDamaged = set.IsDamaged,
                        HasChecksums = set.HasChecksums,
                        DeviceType = set.DeviceType
                    });
                }
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException || ex is InvalidOperationException)
            {
                notes.Add("The server's backup history (msdb) is not visible to this login: " + FirstLine(ex.Message));
            }

            if (!_appDatabase.IsConfigured)
            {
                notes.Add("Backups taken with this tool are not listed separately because the application database is not configured.");
            }
            else if (serverName != null)
            {
                try
                {
                    foreach (BackupHistoryRecord record in await _history.ListAsync(serverName, databaseName, HistoryRows, cancellationToken).ConfigureAwait(false))
                    {
                        BackupListItem match = items.FirstOrDefault(i => i.FromServer && !i.FromTool
                            && string.Equals(i.FilePath, record.FilePath, StringComparison.OrdinalIgnoreCase)
                            && (record.BackupSetPosition == null || i.Position == record.BackupSetPosition));
                        if (match != null && record.Status == BackupStatus.Succeeded)
                        {
                            match.FromTool = true;
                            match.Verification = record.VerificationStatus;
                            match.Purpose = record.Purpose;
                            match.TakenBy = record.ExecutedBy ?? match.TakenBy;
                            continue;
                        }

                        items.Add(new BackupListItem
                        {
                            FinishedUtc = record.CompletedUtc ?? record.StartedUtc,
                            Type = record.BackupType,
                            IsCopyOnly = record.IsCopyOnly,
                            SizeBytes = record.BackupSizeBytes,
                            CompressedSizeBytes = record.CompressedSizeBytes,
                            FilePath = record.FilePath,
                            Position = record.BackupSetPosition ?? 1,
                            Status = record.Status.ToString(),
                            Verification = record.VerificationStatus,
                            Purpose = record.Purpose,
                            TakenBy = record.ExecutedBy,
                            FromTool = true,
                            HasChecksums = record.HasChecksum
                        });
                    }
                }
                catch (Exception ex)
                {
                    notes.Add("The tool's backup history could not be read: " + FirstLine(ex.Message));
                }
            }

            return new BackupList { Items = items.OrderByDescending(i => i.FinishedUtc ?? DateTime.MinValue).ToList(), Notes = notes };
        }

        // ------------------------------------------------------------------ helpers

        private async Task<BackupServerInfo> GetServerAsync(string connectionString, CancellationToken cancellationToken)
        {
            string fingerprint = _activeConnection.Current == null ? null : _activeConnection.Current.Settings.GetConnectionFingerprint();
            lock (_cacheSync)
            {
                if (_cachedServer != null && fingerprint != null && string.Equals(fingerprint, _cachedFingerprint, StringComparison.Ordinal))
                {
                    return _cachedServer;
                }
            }

            BackupServerInfo server = await _operations.GetServerInfoAsync(connectionString, cancellationToken).ConfigureAwait(false);
            lock (_cacheSync)
            {
                _cachedServer = server;
                _cachedFingerprint = fingerprint;
            }

            return server;
        }

        private string PreferredFolder(BackupServerInfo server)
        {
            string folder;
            UserPreferences preferences = _preferences.Load();
            return !string.IsNullOrEmpty(server.ServerName) && preferences.BackupFolders.TryGetValue(server.ServerName, out folder)
                   && BackupPathRules.ValidateFolder(folder, server.Platform) == null
                ? folder
                : server.DefaultBackupFolder;
        }

        private void SavePreferredFolder(BackupServerInfo server, string folder)
        {
            if (string.IsNullOrEmpty(server.ServerName))
            {
                return;
            }

            UserPreferences preferences = _preferences.Load();
            preferences.BackupFolders[server.ServerName] = folder;
            SavePreferences(preferences);
        }

        private void SavePreferences(UserPreferences preferences)
        {
            try
            {
                _preferences.Save(preferences);
            }
            catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException)
            {
                _logger.Warning(ex, "Saving the user preferences failed");
            }
        }

        /// <summary>CreateBackup; a production database also needs DBA. Null when allowed.</summary>
        private async Task<string> AuthorizeAsync(string databaseName, CancellationToken cancellationToken)
        {
            string refusal = await _authorization.AuthorizeAsync(AppPermission.CreateBackup, databaseName, cancellationToken).ConfigureAwait(false);
            ActiveConnection connection = _activeConnection.Current;
            if (refusal == null && connection != null && !string.IsNullOrWhiteSpace(databaseName)
                && _productionDetector.AssessDatabase(connection.Settings, databaseName.Trim()).IsProduction)
            {
                refusal = await _authorization.AuthorizeProductionAsync(ProductionOperation.Backup, databaseName.Trim(), cancellationToken).ConfigureAwait(false);
            }

            return refusal;
        }

        private BackupResult Refuse(BackupResult result, string message, List<string> log)
        {
            result.Status = BackupStatus.Failed;
            result.Message = message;
            log.Add(Timestamp() + message);
            result.Log = log;
            _logger.Warning("Backup of {Database} not started: {Reason}", result.DatabaseName, message);
            return result;
        }

        private void Log(List<string> log, IProgress<BackupProgress> progress, string stage, int? percent, string message)
        {
            lock (log)
            {
                log.Add(Timestamp() + message);
            }

            if (progress != null)
            {
                progress.Report(new BackupProgress { Stage = stage, Percent = percent, Message = message });
            }
        }

        private string Timestamp()
        {
            return _clock.UtcNow.ToLocalTime().ToString("HH:mm:ss  ", CultureInfo.CurrentCulture);
        }

        private static string Summarize(BackupResult result)
        {
            switch (result.Status)
            {
                case BackupStatus.Succeeded:
                    return string.Format(CultureInfo.CurrentCulture, "Backup completed in {0}: {1}{2}. {3}",
                        FormatHelper.FormatDuration(result.Duration),
                        result.SizeBytes.HasValue ? FormatHelper.FormatBytes(result.SizeBytes.Value) : "size unknown",
                        result.CompressedSizeBytes.HasValue && result.SizeBytes.HasValue && result.CompressedSizeBytes.Value < result.SizeBytes.Value
                            ? " (" + FormatHelper.FormatBytes(result.CompressedSizeBytes.Value) + " compressed)" : string.Empty,
                        result.Verification == BackupVerificationStatus.Verified ? "Verified." : result.VerificationMessage);
                case BackupStatus.Cancelled:
                    return "The backup was cancelled.";
                default:
                    return "The backup FAILED" + (result.Error == null ? "." : ": " + FirstLine(result.Error.Message));
            }
        }

        public static string Describe(BackupType type)
        {
            return type == BackupType.Differential ? "Differential" : type == BackupType.Log ? "Transaction log" : "Full";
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
    }
}
