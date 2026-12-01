using System;
using System.Collections.Generic;

namespace DatabaseBackupRestoreTool.Common.Models
{
    public enum BackupType
    {
        Full,
        Differential,
        Log
    }

    public enum BackupPurpose
    {
        Manual,

        /// <summary>Taken automatically before a script execution (always a full, copy-only backup).</summary>
        PreExecution,

        /// <summary>Taken automatically before a restore replaces the database (always a full, copy-only backup).</summary>
        PreRestore
    }

    public enum BackupStatus
    {
        Running,
        Succeeded,
        Failed,
        Cancelled,
        Interrupted
    }

    public enum BackupVerificationStatus
    {
        NotVerified,
        Verified,
        Failed
    }

    /// <summary>Operating system of the computer that runs SQL Server (decides the path syntax of backup files).</summary>
    public enum ServerHostPlatform
    {
        Windows,
        Linux
    }

    /// <summary>Facts about the SQL Server instance that matter for backups. Paths are paths on the SQL Server computer.</summary>
    public sealed class BackupServerInfo
    {
        public string ServerName { get; set; }

        /// <summary>Name of the computer that runs SQL Server.</summary>
        public string HostName { get; set; }

        public ServerHostPlatform Platform { get; set; }

        /// <summary>The instance's default backup folder, or null when it cannot be read.</summary>
        public string DefaultBackupFolder { get; set; }

        /// <summary>Account the SQL Server service runs as (needs write access to the backup folder), or null when not visible.</summary>
        public string ServiceAccount { get; set; }

        public string Edition { get; set; }
        public int? EngineEdition { get; set; }
        public string ProductVersion { get; set; }
        public bool SupportsCompression { get; set; }
        public bool CompressionDefault { get; set; }

        /// <summary>Azure SQL Database and Managed Instance cannot write backups to disk.</summary>
        public bool SupportsDiskBackups { get; set; } = true;

        public bool IsSysAdmin { get; set; }
    }

    /// <summary>A database as listed for backup.</summary>
    public sealed class BackupDatabaseItem
    {
        public string Name { get; set; }
        public string State { get; set; }
        public string RecoveryModel { get; set; }
        public bool IsSystem { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }

    /// <summary>Backup-relevant state of one database.</summary>
    public sealed class DatabaseBackupInfo
    {
        public string Name { get; set; }
        public string State { get; set; }
        public string RecoveryModel { get; set; }
        public bool IsReadOnly { get; set; }
        public bool IsSystem { get; set; }
        public long? DataAllocatedBytes { get; set; }
        public long? LogAllocatedBytes { get; set; }
        public long? DataUsedBytes { get; set; }
        public long? LogUsedBytes { get; set; }

        /// <summary>A (non copy-only) full backup exists, so differential backups are possible.</summary>
        public bool HasDifferentialBase { get; set; }

        /// <summary>The log backup chain has started (FULL or BULK_LOGGED recovery and a full backup exists).</summary>
        public bool HasLogChain { get; set; }

        public bool? CanBackupDatabase { get; set; }
        public bool? CanBackupLog { get; set; }

        public DateTime? LastFullUtc { get; set; }
        public DateTime? LastDifferentialUtc { get; set; }
        public DateTime? LastLogUtc { get; set; }

        /// <summary>False when msdb backup history is not readable for this login.</summary>
        public bool HistoryVisible { get; set; }
    }

    /// <summary>What SQL Server can see of a destination folder and file.</summary>
    public sealed class BackupDestinationProbe
    {
        /// <summary>Null when it cannot be checked (xp_fileexist not permitted).</summary>
        public bool? FolderExists { get; set; }

        public bool? FileExists { get; set; }

        /// <summary>Free bytes of the volume holding the folder, when SQL Server reports it.</summary>
        public long? FreeBytes { get; set; }

        public string Volume { get; set; }

        public string Problem { get; set; }
    }

    /// <summary>A backup set recorded in msdb (any tool, any user).</summary>
    public sealed class ServerBackupSet
    {
        public long BackupSetId { get; set; }
        public BackupType Type { get; set; }
        public DateTime? StartUtc { get; set; }
        public DateTime? FinishUtc { get; set; }
        public long? SizeBytes { get; set; }
        public long? CompressedSizeBytes { get; set; }
        public bool IsCopyOnly { get; set; }
        public bool HasChecksums { get; set; }
        public bool IsDamaged { get; set; }
        public int Position { get; set; }
        public string Name { get; set; }
        public string UserName { get; set; }

        /// <summary>File path on the SQL Server computer (or URL / device name for other device types).</summary>
        public string DevicePath { get; set; }

        /// <summary>2 = disk, 7 = virtual device (VSS / third-party tools), 9 = URL.</summary>
        public int DeviceType { get; set; }

        public decimal? FirstLsn { get; set; }
        public decimal? LastLsn { get; set; }
        public decimal? DatabaseBackupLsn { get; set; }
    }

    /// <summary>A BACKUP statement to run. Every value is passed as a parameter; options are fixed keywords.</summary>
    public sealed class BackupCommand
    {
        public string DatabaseName { get; set; }
        public BackupType Type { get; set; }
        public string FilePath { get; set; }
        public bool CopyOnly { get; set; }

        /// <summary>Null uses the server default.</summary>
        public bool? Compression { get; set; }

        public bool Checksum { get; set; } = true;
        public string Name { get; set; }
        public string Description { get; set; }

        /// <summary>Progress messages every N percent.</summary>
        public int StatsPercent { get; set; } = 5;
    }

    public sealed class SqlCommandOutcome
    {
        public bool Succeeded { get; set; }
        public bool Cancelled { get; set; }
        public SqlServerMessage Error { get; set; }
        public IReadOnlyList<SqlServerMessage> Errors { get; set; } = new SqlServerMessage[0];
        public TimeSpan Duration { get; set; }
    }

    /// <summary>A backup taken with the tool (dbo.BackupHistory).</summary>
    public sealed class BackupHistoryRecord
    {
        public long BackupHistoryId { get; set; }
        public string ServerName { get; set; }
        public string DatabaseName { get; set; }
        public BackupType BackupType { get; set; }
        public bool IsCopyOnly { get; set; }
        public BackupPurpose Purpose { get; set; }
        public string FilePath { get; set; }
        public bool IsCompressed { get; set; }
        public bool HasChecksum { get; set; }
        public BackupStatus Status { get; set; }
        public DateTime StartedUtc { get; set; }
        public DateTime? CompletedUtc { get; set; }
        public long? DurationMs { get; set; }
        public long? BackupSizeBytes { get; set; }
        public long? CompressedSizeBytes { get; set; }
        public int? BackupSetPosition { get; set; }
        public decimal? FirstLsn { get; set; }
        public decimal? LastLsn { get; set; }
        public BackupVerificationStatus VerificationStatus { get; set; }
        public string VerificationMessage { get; set; }
        public int? ErrorNumber { get; set; }
        public string ErrorMessage { get; set; }
        public Guid? ExecutionSessionId { get; set; }
        public string ExecutedBy { get; set; }
        public string MachineName { get; set; }
    }
}
