using System;
using System.Collections.Generic;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Models
{
    /// <summary>The server restores go to, as shown on the Database Restore page.</summary>
    public sealed class RestoreServer
    {
        public BackupServerInfo Server { get; set; }
        public IReadOnlyList<BackupDatabaseItem> Databases { get; set; } = new BackupDatabaseItem[0];

        /// <summary>The database of the active connection.</summary>
        public string ConnectedDatabase { get; set; }

        /// <summary>Default folders for new data and log files on the SQL Server computer (null when unknown).</summary>
        public string DefaultDataFolder { get; set; }

        public string DefaultLogFolder { get; set; }

        /// <summary>Folder to start browsing for backup files: the last backup folder used on this server, else the default.</summary>
        public string BackupFolder { get; set; }

        /// <summary>SQL Server runs on this computer, so its paths are this computer's paths (Browse is possible).</summary>
        public bool SameComputer { get; set; }

        /// <summary>The server itself looks like a production server (connection profile or name pattern).</summary>
        public bool IsProductionServer { get; set; }

        public string ProductionReason { get; set; }
    }

    /// <summary>The backup sets of a backup file (RESTORE HEADERONLY).</summary>
    public sealed class RestoreSource
    {
        public string FilePath { get; set; }
        public IReadOnlyList<BackupSetHeader> Sets { get; set; } = new BackupSetHeader[0];

        /// <summary>Why the file cannot be used (null when it was read).</summary>
        public string Problem { get; set; }

        public string Hint { get; set; }

        public bool IsReadable => Problem == null;
    }

    /// <summary>Result of RESTORE VERIFYONLY on a backup set chosen for restore.</summary>
    public sealed class BackupFileVerification
    {
        public BackupVerificationStatus Status { get; set; }
        public string Message { get; set; }
        public string Hint { get; set; }
        public TimeSpan Duration { get; set; }
    }

    /// <summary>A database file of the backup set and where the restore puts it.</summary>
    public sealed class RestoreFileMove
    {
        public string LogicalName { get; set; }

        /// <summary>D = data, L = log, F = FILESTREAM / full-text.</summary>
        public string FileType { get; set; }

        /// <summary>Path on the server the backup was taken on.</summary>
        public string OriginalPath { get; set; }

        /// <summary>Path on this server's SQL Server computer.</summary>
        public string TargetPath { get; set; }

        public long SizeBytes { get; set; }

        /// <summary>The path was entered by the user instead of proposed.</summary>
        public bool Edited { get; set; }

        /// <summary>The target path is a file of the database being replaced (it is overwritten).</summary>
        public bool ReusesTargetFile { get; set; }

        public string Problem { get; set; }

        public string FileTypeText => FileType == "L" ? "Log" : FileType == "F" ? "FILESTREAM" : FileType == "D" ? "Data" : "Other";
    }

    /// <summary>A restore to check or run.</summary>
    public sealed class RestoreRequest
    {
        /// <summary>Backup file on the SQL Server computer.</summary>
        public string FilePath { get; set; }

        public int Position { get; set; } = 1;
        public string TargetDatabase { get; set; }

        /// <summary>True: WITH RECOVERY (usable). False: WITH NORECOVERY (more differential or log backups follow).</summary>
        public bool Recovery { get; set; } = true;

        public bool Checksum { get; set; } = true;

        /// <summary>SINGLE_USER WITH ROLLBACK IMMEDIATE before the restore (ends other sessions, rolls back their work).</summary>
        public bool DisconnectUsers { get; set; }

        /// <summary>Back up the existing target before it is replaced (always done for production databases).</summary>
        public bool SafetyBackup { get; set; } = true;

        /// <summary>Folder on the SQL Server computer for the safety backup (null: the preferred backup folder).</summary>
        public string SafetyBackupFolder { get; set; }

        /// <summary>DBCC CHECKDB after a restore WITH RECOVERY.</summary>
        public bool CheckIntegrity { get; set; } = true;

        /// <summary>Paths chosen by the user, by logical file name (others are proposed).</summary>
        public IDictionary<string, string> FilePaths { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Everything checked before a restore, and what the user must confirm.</summary>
    public sealed class RestoreAssessment
    {
        public string FilePath { get; set; }
        public BackupSetHeader Set { get; set; }
        public string TargetDatabase { get; set; }

        public bool TargetExists { get; set; }
        public string TargetState { get; set; }

        /// <summary>A full restore over an existing database (WITH REPLACE): needs the typed-name confirmation.</summary>
        public bool ReplacesExisting { get; set; }

        /// <summary>A differential or log backup applied to a database in the RESTORING state.</summary>
        public bool AppliesToRestoring { get; set; }

        public bool IsProductionTarget { get; set; }
        public string ProductionReason { get; set; }

        /// <summary>Replacing a production database: the user must also authorise it explicitly.</summary>
        public bool RequiresProductionAuthorization => ReplacesExisting && IsProductionTarget;

        /// <summary>A safety backup of the existing database is taken first.</summary>
        public bool SafetyBackupPlanned { get; set; }

        /// <summary>Safety backup is mandatory (production target).</summary>
        public bool SafetyBackupForced { get; set; }

        public string SafetyBackupFolder { get; set; }
        public int? ActiveSessions { get; set; }
        public IReadOnlyList<RestoreFileMove> Files { get; set; } = new RestoreFileMove[0];
        public IReadOnlyList<CheckItem> Items { get; set; } = new CheckItem[0];

        /// <summary>A free name for a test copy, e.g. RecruitmentDB_Test.</summary>
        public string SuggestedTestName { get; set; }

        public bool CanStart => Set != null && Items.All(i => i.Level != CheckLevel.Error);
    }

    /// <summary>What the user confirmed in the restore dialog.</summary>
    public sealed class RestoreConfirmation
    {
        /// <summary>"I understand that the existing database is replaced."</summary>
        public bool ConfirmReplace { get; set; }

        /// <summary>The target database name typed by the user.</summary>
        public string TypedDatabaseName { get; set; }

        /// <summary>"I am authorised to replace this production database."</summary>
        public bool AuthorizeProduction { get; set; }
    }

    public sealed class RestoreProgress
    {
        /// <summary>"Safety backup", "Restoring", "Checking"...</summary>
        public string Stage { get; set; }

        public int? Percent { get; set; }
        public string Message { get; set; }
    }

    public sealed class RestoreResult
    {
        public bool Succeeded => Status == RestoreStatus.Succeeded;
        public RestoreStatus Status { get; set; }
        public string TargetDatabase { get; set; }
        public string FilePath { get; set; }
        public int Position { get; set; }
        public BackupType? Type { get; set; }
        public bool Recovery { get; set; }
        public bool ReplacedExisting { get; set; }
        public DateTime StartedUtc { get; set; }
        public TimeSpan Duration { get; set; }

        /// <summary>The backup of the replaced database (null when none was taken).</summary>
        public BackupResult SafetyBackup { get; set; }

        /// <summary>The database was not changed (the restore was refused or stopped before RESTORE ran).</summary>
        public bool DatabaseUnchanged { get; set; }

        public RestoredDatabaseSummary Summary { get; set; }
        public BackupVerificationStatus Verification { get; set; }
        public string VerificationMessage { get; set; }
        public SqlServerMessage Error { get; set; }
        public string Hint { get; set; }
        public string Message { get; set; }
        public long? HistoryId { get; set; }
        public string HistoryError { get; set; }
        public IReadOnlyList<string> Log { get; set; } = new string[0];
    }
}
