using System;
using System.Collections.Generic;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Models
{
    /// <summary>Whether a backup type can be used for a database, and why not.</summary>
    public sealed class BackupTypeOption
    {
        public BackupType Type { get; set; }
        public bool Available { get; set; }
        public string Reason { get; set; }
    }

    /// <summary>The server and database a backup is taken from, as shown on the Database Backup page.</summary>
    public sealed class BackupTarget
    {
        public BackupServerInfo Server { get; set; }
        public IReadOnlyList<BackupDatabaseItem> Databases { get; set; } = new BackupDatabaseItem[0];

        /// <summary>The database of the active connection.</summary>
        public string ConnectedDatabase { get; set; }

        public DatabaseBackupInfo Database { get; set; }
        public IReadOnlyList<BackupTypeOption> Types { get; set; } = new BackupTypeOption[0];

        /// <summary>Folder to propose: the last folder used on this server, else the server's default backup folder.</summary>
        public string PreferredFolder { get; set; }

        /// <summary>SQL Server runs on this computer, so its folders are this computer's folders.</summary>
        public bool SameComputer { get; set; }

        public BackupTypeOption Option(BackupType type)
        {
            return Types.FirstOrDefault(t => t.Type == type) ?? new BackupTypeOption { Type = type };
        }
    }

    /// <summary>A backup to take.</summary>
    public sealed class BackupRequest
    {
        public string DatabaseName { get; set; }
        public BackupType Type { get; set; }
        public BackupPurpose Purpose { get; set; }

        /// <summary>Folder on the SQL Server computer.</summary>
        public string Folder { get; set; }

        public string FileName { get; set; }
        public bool CopyOnly { get; set; }

        /// <summary>Null uses the server default.</summary>
        public bool? Compression { get; set; }

        public bool Checksum { get; set; } = true;
        public bool Verify { get; set; } = true;
        public Guid? ExecutionSessionId { get; set; }
    }

    public enum CheckLevel
    {
        Ok,
        Information,
        Warning,
        Error
    }

    public sealed class CheckItem
    {
        public CheckItem(CheckLevel level, string text)
        {
            Level = level;
            Text = text;
        }

        public CheckLevel Level { get; }
        public string Text { get; }

        public override string ToString()
        {
            return Level + ": " + Text;
        }
    }

    /// <summary>Result of checking a backup destination before the backup starts.</summary>
    public sealed class DestinationAssessment
    {
        /// <summary>Full path of the backup file on the SQL Server computer (null when the input is invalid).</summary>
        public string FilePath { get; set; }

        public IReadOnlyList<CheckItem> Items { get; set; } = new CheckItem[0];
        public long? EstimatedBytes { get; set; }
        public long? FreeBytes { get; set; }

        public bool CanStart => Items.All(i => i.Level != CheckLevel.Error);
    }

    public sealed class BackupProgress
    {
        /// <summary>"Backing up" or "Verifying".</summary>
        public string Stage { get; set; }

        public int? Percent { get; set; }
        public string Message { get; set; }
    }

    public sealed class BackupResult
    {
        public bool Succeeded => Status == BackupStatus.Succeeded;
        public BackupStatus Status { get; set; }
        public string DatabaseName { get; set; }
        public BackupType Type { get; set; }
        public string FilePath { get; set; }
        public DateTime StartedUtc { get; set; }
        public TimeSpan Duration { get; set; }
        public long? SizeBytes { get; set; }
        public long? CompressedSizeBytes { get; set; }
        public int? Position { get; set; }
        public decimal? FirstLsn { get; set; }
        public decimal? LastLsn { get; set; }
        public BackupVerificationStatus Verification { get; set; }
        public string VerificationMessage { get; set; }
        public SqlServerMessage Error { get; set; }

        /// <summary>Advice for the error (permissions, missing folder, disk full...).</summary>
        public string Hint { get; set; }

        public string Message { get; set; }
        public long? HistoryId { get; set; }
        public string HistoryError { get; set; }

        /// <summary>The file already held backup sets; this one was appended (position &gt; 1).</summary>
        public bool Appended => Position.HasValue && Position.Value > 1;

        public IReadOnlyList<string> Log { get; set; } = new string[0];
    }

    /// <summary>One line of the existing-backups list (msdb and/or the tool's own history).</summary>
    public sealed class BackupListItem
    {
        public DateTime? FinishedUtc { get; set; }
        public BackupType Type { get; set; }
        public bool IsCopyOnly { get; set; }
        public long? SizeBytes { get; set; }
        public long? CompressedSizeBytes { get; set; }
        public string FilePath { get; set; }
        public int Position { get; set; } = 1;

        /// <summary>"Succeeded", "Failed", "Cancelled"...</summary>
        public string Status { get; set; }

        public BackupVerificationStatus? Verification { get; set; }
        public BackupPurpose? Purpose { get; set; }
        public string TakenBy { get; set; }

        /// <summary>Recorded by this tool (dbo.BackupHistory).</summary>
        public bool FromTool { get; set; }

        /// <summary>Recorded by SQL Server (msdb).</summary>
        public bool FromServer { get; set; }

        public bool IsDamaged { get; set; }
        public bool HasChecksums { get; set; }

        /// <summary>2 = disk, 7 = virtual device, 9 = URL.</summary>
        public int DeviceType { get; set; } = 2;
    }

    public sealed class BackupList
    {
        public IReadOnlyList<BackupListItem> Items { get; set; } = new BackupListItem[0];

        /// <summary>Why a source is missing (msdb not readable, application database not configured).</summary>
        public IReadOnlyList<string> Notes { get; set; } = new string[0];
    }
}
