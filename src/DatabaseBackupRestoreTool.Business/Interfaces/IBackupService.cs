using System;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Interfaces
{
    /// <summary>
    /// Backups of databases on the active connection's server. Backup files are written by the SQL Server service to a
    /// folder on the SQL Server computer.
    /// </summary>
    public interface IBackupService
    {
        event EventHandler RunningChanged;

        bool IsRunning { get; }

        /// <summary>Server facts, databases and the state of <paramref name="databaseName"/> (null: the connected database).</summary>
        Task<OperationResult<BackupTarget>> LoadTargetAsync(string databaseName, CancellationToken cancellationToken);

        /// <summary>Checks folder, file name, folder visibility, existing file and free space before a backup.</summary>
        Task<DestinationAssessment> CheckDestinationAsync(BackupRequest request, CancellationToken cancellationToken);

        /// <summary>Takes a backup and, when requested, verifies it. Never throws for SQL errors: see the result.</summary>
        Task<BackupResult> BackupAsync(BackupRequest request, IProgress<BackupProgress> progress, CancellationToken cancellationToken);

        /// <summary>Backups of a database recorded by SQL Server (msdb) and by this tool.</summary>
        Task<BackupList> ListBackupsAsync(string databaseName, CancellationToken cancellationToken);

        /// <summary>&lt;Database&gt;_&lt;timestamp&gt;_&lt;Kind&gt;.bak (or .trn), using the time on this computer.</summary>
        string SuggestFileName(string databaseName, BackupType type, BackupPurpose purpose);

        /// <summary>Folder for backups before script executions on the active server, or null when unknown.</summary>
        Task<string> GetPreExecutionFolderAsync(CancellationToken cancellationToken);

        /// <summary>The user's choice "Automatically create a backup before SQL execution".</summary>
        bool BackupBeforeExecution { get; set; }

        /// <summary>A full, copy-only, verified backup of the database before scripts run.</summary>
        Task<BackupResult> BackupBeforeExecutionAsync(string databaseName, string folder, Guid? executionSessionId, IProgress<BackupProgress> progress, CancellationToken cancellationToken);

        /// <summary>A full, copy-only, verified backup of a database that a restore is about to replace.</summary>
        Task<BackupResult> BackupBeforeRestoreAsync(string databaseName, string folder, IProgress<BackupProgress> progress, CancellationToken cancellationToken);
    }
}
