using System;
using System.Collections.Generic;

namespace DatabaseBackupRestoreTool.Common.Models
{
    public enum RestoreStatus
    {
        Running,
        Succeeded,
        Failed,
        Cancelled,
        Interrupted
    }

    /// <summary>One backup set in a backup file (RESTORE HEADERONLY) with its files (RESTORE FILELISTONLY).</summary>
    public sealed class BackupSetHeader
    {
        public int Position { get; set; }

        /// <summary>Null for backup kinds the tool does not restore (file, filegroup and partial backups).</summary>
        public BackupType? Type { get; set; }

        public string TypeDescription { get; set; }
        public string DatabaseName { get; set; }
        public string ServerName { get; set; }
        public string MachineName { get; set; }
        public string BackupName { get; set; }
        public string Description { get; set; }
        public string UserName { get; set; }

        /// <summary>Times as recorded in the backup (local time of the server that took it).</summary>
        public DateTime? StartDate { get; set; }

        public DateTime? FinishDate { get; set; }
        public long? SizeBytes { get; set; }
        public long? CompressedSizeBytes { get; set; }
        public decimal? FirstLsn { get; set; }
        public decimal? LastLsn { get; set; }
        public decimal? CheckpointLsn { get; set; }
        public decimal? DatabaseBackupLsn { get; set; }
        public string RecoveryModel { get; set; }
        public int? CompatibilityLevel { get; set; }
        public int? SoftwareVersionMajor { get; set; }
        public int? SoftwareVersionMinor { get; set; }
        public int? SoftwareVersionBuild { get; set; }
        public string Collation { get; set; }
        public bool HasChecksums { get; set; }
        public bool IsCopyOnly { get; set; }
        public bool IsDamaged { get; set; }
        public bool IsSnapshot { get; set; }
        public bool HasIncompleteMetadata { get; set; }
        public bool IsEncrypted { get; set; }
        public List<BackupFileEntry> Files { get; set; } = new List<BackupFileEntry>();

        public string SoftwareVersion => SoftwareVersionMajor.HasValue
            ? SoftwareVersionMajor + "." + SoftwareVersionMinor + "." + SoftwareVersionBuild
            : null;
    }

    /// <summary>A database file inside a backup set.</summary>
    public sealed class BackupFileEntry
    {
        public string LogicalName { get; set; }

        /// <summary>Path of the file on the server the backup was taken on.</summary>
        public string PhysicalName { get; set; }

        /// <summary>D = data, L = log, F = FILESTREAM / full-text, S = other.</summary>
        public string FileType { get; set; }

        public string FileGroupName { get; set; }
        public long SizeBytes { get; set; }
        public long FileId { get; set; }
    }

    /// <summary>A file of a database on the server (sys.master_files).</summary>
    public sealed class ServerDatabaseFile
    {
        public string DatabaseName { get; set; }
        public string LogicalName { get; set; }
        public string PhysicalName { get; set; }

        /// <summary>D = rows, L = log, F = FILESTREAM.</summary>
        public string FileType { get; set; }

        public long SizeBytes { get; set; }
    }

    /// <summary>A RESTORE statement to run. Every value is a parameter; options are fixed keywords.</summary>
    public sealed class RestoreCommand
    {
        public string DatabaseName { get; set; }
        public string FilePath { get; set; }
        public int Position { get; set; } = 1;
        public BackupType Type { get; set; }

        /// <summary>Logical file name to new physical path.</summary>
        public IList<KeyValuePair<string, string>> Moves { get; set; } = new List<KeyValuePair<string, string>>();

        public bool Replace { get; set; }

        /// <summary>True: WITH RECOVERY (database usable). False: WITH NORECOVERY (more backups can be applied).</summary>
        public bool Recovery { get; set; } = true;

        public bool Checksum { get; set; }
        public int StatsPercent { get; set; } = 5;
    }

    /// <summary>State of a database after a restore.</summary>
    public sealed class RestoredDatabaseSummary
    {
        public string State { get; set; }
        public string UserAccess { get; set; }
        public string RecoveryModel { get; set; }
        public bool IsReadOnly { get; set; }
        public int? CompatibilityLevel { get; set; }
        public int? UserTables { get; set; }
        public long? TotalRows { get; set; }
        public long? SizeBytes { get; set; }

        /// <summary>Database users whose login does not exist on this server (typical after a restore to another server).</summary>
        public IReadOnlyList<string> OrphanedUsers { get; set; } = new string[0];
    }

    /// <summary>A restore done with the tool (dbo.RestoreHistory).</summary>
    public sealed class RestoreHistoryRecord
    {
        public long RestoreHistoryId { get; set; }
        public string ServerName { get; set; }
        public string SourceFilePath { get; set; }
        public int BackupSetPosition { get; set; }
        public BackupType BackupType { get; set; }
        public string SourceServerName { get; set; }
        public string SourceDatabaseName { get; set; }
        public DateTime? BackupFinishDate { get; set; }
        public long? SourceBackupHistoryId { get; set; }
        public string TargetDatabaseName { get; set; }
        public bool ReplacedExisting { get; set; }
        public bool IsProductionTarget { get; set; }
        public bool WithRecovery { get; set; }
        public long? SafetyBackupHistoryId { get; set; }
        public string SafetyBackupFile { get; set; }
        public RestoreStatus Status { get; set; }
        public DateTime StartedUtc { get; set; }
        public DateTime? CompletedUtc { get; set; }
        public long? DurationMs { get; set; }
        public BackupVerificationStatus VerificationStatus { get; set; }
        public string VerificationMessage { get; set; }
        public int? ErrorNumber { get; set; }
        public string ErrorMessage { get; set; }
        public string AuthorizedBy { get; set; }
        public string ExecutedBy { get; set; }
        public string MachineName { get; set; }
    }
}
