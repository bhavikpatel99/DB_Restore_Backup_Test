using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.BackupRestore;
using DatabaseBackupRestoreTool.Data.Preferences;
using DatabaseBackupRestoreTool.Data.Repositories;

namespace DatabaseBackupRestoreTool.Tests.Fakes
{
    /// <summary>A SQL Server that "writes" backup files into a set; behaviour is configurable per test.</summary>
    internal sealed class FakeBackupOperations : ISqlBackupOperations
    {
        public BackupServerInfo Server { get; set; } = new BackupServerInfo
        {
            ServerName = "SQL01", HostName = "SQL01", Platform = ServerHostPlatform.Windows, DefaultBackupFolder = @"D:\Backups",
            ServiceAccount = @"NT Service\MSSQLSERVER", SupportsCompression = true, CompressionDefault = false, SupportsDiskBackups = true
        };

        public DatabaseBackupInfo Database { get; set; } = new DatabaseBackupInfo
        {
            Name = "TargetDb", State = "ONLINE", RecoveryModel = "FULL", DataAllocatedBytes = 2_000_000_000, DataUsedBytes = 1_000_000_000,
            LogAllocatedBytes = 500_000_000, LogUsedBytes = 50_000_000, HasDifferentialBase = true, HasLogChain = true, CanBackupDatabase = true, CanBackupLog = true, HistoryVisible = true
        };

        public HashSet<string> Folders { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { @"D:\Backups", "/var/opt/mssql/backup" };
        public HashSet<string> Files { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public long? FreeBytes { get; set; } = 100_000_000_000;
        public bool CannotCheckFolders { get; set; }
        public bool HistoryUnreadable { get; set; }
        public List<ServerBackupSet> History { get; } = new List<ServerBackupSet>();
        public List<BackupCommand> Commands { get; } = new List<BackupCommand>();
        public List<string> Events { get; } = new List<string>();
        public Func<BackupCommand, SqlCommandOutcome> BackupBehavior { get; set; }
        public Func<SqlCommandOutcome> VerifyBehavior { get; set; }
        public CancellationTokenSource CancelDuringBackup { get; set; }

        public Task<BackupServerInfo> GetServerInfoAsync(string connectionString, CancellationToken cancellationToken)
        {
            return Task.FromResult(Server);
        }

        /// <summary>Further databases on the server (besides <see cref="Database"/> and master).</summary>
        public List<BackupDatabaseItem> OtherDatabases { get; } = new List<BackupDatabaseItem>();

        public Task<IReadOnlyList<BackupDatabaseItem>> ListDatabasesAsync(string connectionString, CancellationToken cancellationToken)
        {
            var databases = new List<BackupDatabaseItem>
            {
                new BackupDatabaseItem { Name = Database.Name, State = Database.State, RecoveryModel = Database.RecoveryModel },
                new BackupDatabaseItem { Name = "master", State = "ONLINE", RecoveryModel = "SIMPLE", IsSystem = true }
            };
            databases.AddRange(OtherDatabases);
            return Task.FromResult<IReadOnlyList<BackupDatabaseItem>>(databases);
        }

        public Task<DatabaseBackupInfo> GetDatabaseInfoAsync(string connectionString, string databaseName, CancellationToken cancellationToken)
        {
            if (string.Equals(databaseName, Database.Name, StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(Database);
            }

            BackupDatabaseItem other = OtherDatabases.FirstOrDefault(d => string.Equals(d.Name, databaseName, StringComparison.OrdinalIgnoreCase));
            return Task.FromResult(other == null ? null : new DatabaseBackupInfo
            {
                Name = other.Name, State = other.State, RecoveryModel = other.RecoveryModel ?? "FULL", DataAllocatedBytes = 100_000_000, DataUsedBytes = 50_000_000,
                LogAllocatedBytes = 10_000_000, LogUsedBytes = 1_000_000, HasDifferentialBase = true, HasLogChain = true, CanBackupDatabase = true, CanBackupLog = true, HistoryVisible = true
            });
        }

        public Task<BackupDestinationProbe> ProbeDestinationAsync(string connectionString, string folder, string filePath, CancellationToken cancellationToken)
        {
            if (CannotCheckFolders)
            {
                return Task.FromResult(new BackupDestinationProbe { Problem = "xp_fileexist is not permitted" });
            }

            return Task.FromResult(new BackupDestinationProbe
            {
                FolderExists = Folders.Contains(folder.TrimEnd('\\', '/')),
                FileExists = Files.Contains(filePath),
                FreeBytes = FreeBytes,
                Volume = FreeBytes.HasValue ? folder.Substring(0, Math.Min(3, folder.Length)) : null
            });
        }

        public Task<IReadOnlyList<ServerBackupSet>> GetServerHistoryAsync(string connectionString, string databaseName, int top, CancellationToken cancellationToken)
        {
            if (HistoryUnreadable)
            {
                throw new InvalidOperationException("The SELECT permission was denied on the object 'backupset'.");
            }

            return Task.FromResult<IReadOnlyList<ServerBackupSet>>(History.OrderByDescending(h => h.FinishUtc).Take(top).ToList());
        }

        public Task<SqlCommandOutcome> BackupAsync(string connectionString, BackupCommand command, Action<int?, string> onMessage, CancellationToken cancellationToken)
        {
            Commands.Add(command);
            Events.Add("BACKUP " + command.FilePath);
            for (int percent = 25; percent <= 100; percent += 25)
            {
                if (percent == 50 && CancelDuringBackup != null)
                {
                    CancelDuringBackup.Cancel();
                }

                if (cancellationToken.IsCancellationRequested)
                {
                    return Task.FromResult(new SqlCommandOutcome { Cancelled = true, Error = new SqlServerMessage { Severity = 11, Message = "Cancelled by the user." } });
                }

                onMessage(percent, percent + " percent processed.");
            }

            SqlCommandOutcome outcome = BackupBehavior != null ? BackupBehavior(command) : new SqlCommandOutcome { Succeeded = true };
            if (outcome.Succeeded)
            {
                Files.Add(command.FilePath);
                History.Add(new ServerBackupSet
                {
                    BackupSetId = History.Count + 1, Type = command.Type, IsCopyOnly = command.CopyOnly, FinishUtc = DateTime.UtcNow, SizeBytes = 1_000_000_000,
                    CompressedSizeBytes = command.Compression == true ? 300_000_000 : 1_000_000_000, DevicePath = command.FilePath, Position = 1, HasChecksums = command.Checksum,
                    UserName = "sa", DeviceType = 2, FirstLsn = 100, LastLsn = 200
                });
            }

            return Task.FromResult(outcome);
        }

        public Task<ServerBackupSet> FindBackupSetAsync(string connectionString, string databaseName, string filePath, CancellationToken cancellationToken)
        {
            return Task.FromResult(History.LastOrDefault(h => string.Equals(h.DevicePath, filePath, StringComparison.OrdinalIgnoreCase)));
        }

        public Task<SqlCommandOutcome> VerifyAsync(string connectionString, string filePath, int position, bool checksum, Action<int?, string> onMessage, CancellationToken cancellationToken)
        {
            Events.Add("VERIFY " + filePath + (checksum ? " CHECKSUM" : string.Empty));
            return Task.FromResult(VerifyBehavior != null ? VerifyBehavior() : new SqlCommandOutcome { Succeeded = true });
        }

        public static SqlCommandOutcome Error(int number, string message)
        {
            var error = new SqlServerMessage { Number = number, Severity = 16, State = 1, Message = message };
            return new SqlCommandOutcome { Error = error, Errors = new[] { error, new SqlServerMessage { Number = 3013, Severity = 16, Message = "BACKUP DATABASE is terminating abnormally." } } };
        }
    }

    internal sealed class FakeBackupHistory : IBackupHistoryRepository
    {
        private long _nextId = 1;

        public bool FailStart { get; set; }
        public List<BackupHistoryRecord> Records { get; } = new List<BackupHistoryRecord>();

        public Task<long> StartAsync(BackupHistoryRecord record, CancellationToken cancellationToken)
        {
            if (FailStart)
            {
                throw new InvalidOperationException("Could not find stored procedure 'dbo.usp_BackupHistory_Start'.");
            }

            record.BackupHistoryId = _nextId++;
            record.Status = BackupStatus.Running;
            Records.Add(record);
            return Task.FromResult(record.BackupHistoryId);
        }

        public Task CompleteAsync(BackupHistoryRecord record, CancellationToken cancellationToken)
        {
            return Task.FromResult(0);
        }

        public Task<IReadOnlyList<BackupHistoryRecord>> ListAsync(string serverName, string databaseName, int top, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<BackupHistoryRecord>>(Records.Where(r => r.ServerName == serverName && r.DatabaseName == databaseName).ToList());
        }
    }

    internal sealed class FakeUserPreferences : IUserPreferencesStore
    {
        public UserPreferences Current { get; private set; } = new UserPreferences();
        public int Saves { get; private set; }

        public UserPreferences Load()
        {
            return new UserPreferences
            {
                BackupBeforeExecution = Current.BackupBeforeExecution,
                VerifyBackups = Current.VerifyBackups,
                QueryTimeoutSeconds = Current.QueryTimeoutSeconds,
                QueryMaxRows = Current.QueryMaxRows,
                QueryReadOnly = Current.QueryReadOnly,
                BackupFolders = new Dictionary<string, string>(Current.BackupFolders, StringComparer.OrdinalIgnoreCase)
            };
        }

        public void Save(UserPreferences preferences)
        {
            Current = preferences;
            Saves++;
        }
    }
}
