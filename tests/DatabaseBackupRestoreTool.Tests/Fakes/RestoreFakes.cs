using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.BackupRestore;
using DatabaseBackupRestoreTool.Data.Repositories;

namespace DatabaseBackupRestoreTool.Tests.Fakes
{
    /// <summary>A SQL Server with backup files, database files and restore behaviour configurable per test.</summary>
    internal sealed class FakeRestoreOperations : ISqlRestoreOperations
    {
        public const string FullBackup = @"D:\Backups\SalesDb_Full.bak";

        public string DataFolder { get; set; } = @"D:\Data";
        public string LogFolder { get; set; } = @"L:\Logs";

        /// <summary>Backup sets by file path.</summary>
        public Dictionary<string, List<BackupSetHeader>> Backups { get; } = new Dictionary<string, List<BackupSetHeader>>(StringComparer.OrdinalIgnoreCase)
        {
            { FullBackup, new List<BackupSetHeader> { Header(1, BackupType.Full) } }
        };

        public List<BackupFileEntry> FileList { get; } = new List<BackupFileEntry>
        {
            new BackupFileEntry { LogicalName = "SalesDb", PhysicalName = @"E:\Data\SalesDb.mdf", FileType = "D", SizeBytes = 1_000_000_000, FileId = 1 },
            new BackupFileEntry { LogicalName = "SalesDb_log", PhysicalName = @"F:\Logs\SalesDb_log.ldf", FileType = "L", SizeBytes = 200_000_000, FileId = 2 }
        };

        public List<ServerDatabaseFile> ServerFiles { get; } = new List<ServerDatabaseFile>();
        public HashSet<string> ExistingFiles { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public bool ServerFilesHidden { get; set; }
        public Dictionary<string, int?> Sessions { get; } = new Dictionary<string, int?>(StringComparer.OrdinalIgnoreCase);
        public List<RestoreCommand> Commands { get; } = new List<RestoreCommand>();
        public List<bool> DisconnectFlags { get; } = new List<bool>();
        public List<string> Events { get; } = new List<string>();
        public List<string> MultiUserCalls { get; } = new List<string>();
        public Func<RestoreCommand, SqlCommandOutcome> RestoreBehavior { get; set; }
        public Func<string, SqlCommandOutcome> CheckBehavior { get; set; }
        public CancellationTokenSource CancelDuringRestore { get; set; }

        /// <summary>State of each database after the last command (null: does not exist).</summary>
        public Dictionary<string, string> States { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public static BackupSetHeader Header(int position, BackupType? type, string database = "SalesDb")
        {
            return new BackupSetHeader
            {
                Position = position, Type = type, TypeDescription = type == null ? "File or filegroup" : type.ToString(), DatabaseName = database, ServerName = "PRODSQL01",
                FinishDate = new DateTime(2026, 11, 30, 22, 0, 0), SizeBytes = 900_000_000, HasChecksums = true, SoftwareVersionMajor = 16, SoftwareVersionMinor = 0,
                SoftwareVersionBuild = 4135, RecoveryModel = "FULL", CompatibilityLevel = 160
            };
        }

        public Task<KeyValuePair<string, string>> GetDefaultFoldersAsync(string connectionString, CancellationToken cancellationToken)
        {
            return Task.FromResult(new KeyValuePair<string, string>(DataFolder, LogFolder));
        }

        public Task<IReadOnlyList<BackupSetHeader>> ReadHeadersAsync(string connectionString, string filePath, CancellationToken cancellationToken)
        {
            List<BackupSetHeader> sets;
            return Task.FromResult<IReadOnlyList<BackupSetHeader>>(Backups.TryGetValue(filePath, out sets) ? sets : new List<BackupSetHeader>());
        }

        public Task<IReadOnlyList<BackupFileEntry>> ReadFileListAsync(string connectionString, string filePath, int position, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<BackupFileEntry>>(FileList);
        }

        public Task<IReadOnlyList<ServerDatabaseFile>> GetServerFilesAsync(string connectionString, CancellationToken cancellationToken)
        {
            if (ServerFilesHidden)
            {
                throw new InvalidOperationException("not visible");
            }

            return Task.FromResult<IReadOnlyList<ServerDatabaseFile>>(ServerFiles);
        }

        public Task<IDictionary<string, bool?>> FilesExistAsync(string connectionString, IEnumerable<string> paths, CancellationToken cancellationToken)
        {
            return Task.FromResult<IDictionary<string, bool?>>(paths.Distinct(StringComparer.OrdinalIgnoreCase).ToDictionary(p => p, p => (bool?)ExistingFiles.Contains(p)));
        }

        public Task<int?> CountSessionsAsync(string connectionString, string databaseName, CancellationToken cancellationToken)
        {
            int? count;
            return Task.FromResult(Sessions.TryGetValue(databaseName, out count) ? count : 0);
        }

        public Task<SqlCommandOutcome> RestoreAsync(string connectionString, RestoreCommand command, bool disconnectUsers, Action<int?, string> onMessage, CancellationToken cancellationToken)
        {
            Commands.Add(command);
            DisconnectFlags.Add(disconnectUsers);
            Events.Add("RESTORE " + command.DatabaseName);
            for (int percent = 25; percent <= 100; percent += 25)
            {
                if (percent == 50 && CancelDuringRestore != null)
                {
                    CancelDuringRestore.Cancel();
                }

                if (cancellationToken.IsCancellationRequested)
                {
                    States[command.DatabaseName] = "RESTORING";
                    return Task.FromResult(new SqlCommandOutcome { Cancelled = true, Error = new SqlServerMessage { Severity = 11, Message = "Cancelled by the user." } });
                }

                onMessage(percent, percent + " percent processed.");
            }

            SqlCommandOutcome outcome = RestoreBehavior != null ? RestoreBehavior(command) : new SqlCommandOutcome { Succeeded = true };
            if (outcome.Succeeded)
            {
                States[command.DatabaseName] = command.Recovery ? "ONLINE" : "RESTORING";
            }

            return Task.FromResult(outcome);
        }

        public Task<bool> SetMultiUserAsync(string connectionString, string databaseName, CancellationToken cancellationToken)
        {
            MultiUserCalls.Add(databaseName);
            return Task.FromResult(true);
        }

        public Task<RestoredDatabaseSummary> GetSummaryAsync(string connectionString, string databaseName, CancellationToken cancellationToken)
        {
            string state;
            if (!States.TryGetValue(databaseName, out state) || state == null)
            {
                return Task.FromResult<RestoredDatabaseSummary>(null);
            }

            return Task.FromResult(new RestoredDatabaseSummary
            {
                State = state, UserAccess = "MULTI_USER", RecoveryModel = "FULL", UserTables = state == "ONLINE" ? 12 : (int?)null, TotalRows = state == "ONLINE" ? 5000 : (long?)null,
                SizeBytes = 1_200_000_000, OrphanedUsers = state == "ONLINE" ? new[] { "app_user" } : new string[0]
            });
        }

        public Task<SqlCommandOutcome> CheckDatabaseAsync(string connectionString, string databaseName, Action<int?, string> onMessage, CancellationToken cancellationToken)
        {
            Events.Add("CHECKDB " + databaseName);
            return Task.FromResult(CheckBehavior != null ? CheckBehavior(databaseName) : new SqlCommandOutcome { Succeeded = true });
        }

        public static SqlCommandOutcome Error(int number, string message)
        {
            var error = new SqlServerMessage { Number = number, Severity = 16, State = 1, Message = message };
            return new SqlCommandOutcome { Error = error, Errors = new[] { error, new SqlServerMessage { Number = 3013, Severity = 16, Message = "RESTORE DATABASE is terminating abnormally." } } };
        }
    }

    internal sealed class FakeRestoreHistory : IRestoreHistoryRepository
    {
        private long _nextId = 1;

        public bool FailStart { get; set; }
        public List<RestoreHistoryRecord> Records { get; } = new List<RestoreHistoryRecord>();
        public List<RestoreHistoryRecord> Completed { get; } = new List<RestoreHistoryRecord>();

        public Task<long> StartAsync(RestoreHistoryRecord record, CancellationToken cancellationToken)
        {
            if (FailStart)
            {
                throw new InvalidOperationException("Could not find stored procedure 'dbo.usp_RestoreHistory_Start'.");
            }

            if (record.ReplacedExisting && record.IsProductionTarget && string.IsNullOrEmpty(record.AuthorizedBy))
            {
                throw new InvalidOperationException("50602: Replacing a production database requires the name of the user who authorised it.");
            }

            record.RestoreHistoryId = _nextId++;
            record.Status = RestoreStatus.Running;
            Records.Add(record);
            return Task.FromResult(record.RestoreHistoryId);
        }

        public Task CompleteAsync(RestoreHistoryRecord record, CancellationToken cancellationToken)
        {
            Completed.Add(record);
            return Task.FromResult(0);
        }

        public Task<IReadOnlyList<RestoreHistoryRecord>> ListAsync(string serverName, string databaseName, int top, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<RestoreHistoryRecord>>(Records.Where(r => r.ServerName == serverName && (databaseName == null || r.TargetDatabaseName == databaseName)).ToList());
        }
    }
}
