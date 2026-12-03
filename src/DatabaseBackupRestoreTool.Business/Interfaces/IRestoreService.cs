using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Interfaces
{
    /// <summary>
    /// Restores of backup files into databases on the active connection's server. Backup files are read by the SQL Server
    /// service from paths on the SQL Server computer.
    /// <list type="bullet">
    /// <item>System databases and the tool's own application database are never restored.</item>
    /// <item>Replacing an existing database needs explicit confirmation with the typed database name; a production
    /// database also needs an explicit authorisation and always gets a safety backup first.</item>
    /// </list>
    /// </summary>
    public interface IRestoreService
    {
        event EventHandler RunningChanged;

        bool IsRunning { get; }

        /// <summary>Server facts, databases and default file folders of the active connection's server.</summary>
        Task<OperationResult<RestoreServer>> LoadAsync(CancellationToken cancellationToken);

        /// <summary>Reads the backup sets of a backup file (RESTORE HEADERONLY). Never throws for SQL errors: see the result.</summary>
        Task<RestoreSource> ReadBackupAsync(string filePath, CancellationToken cancellationToken);

        /// <summary>RESTORE VERIFYONLY of one backup set (WITH CHECKSUM when the backup has checksums).</summary>
        Task<BackupFileVerification> VerifyBackupAsync(string filePath, BackupSetHeader set, IProgress<RestoreProgress> progress, CancellationToken cancellationToken);

        /// <summary>Checks a restore before it starts: backup set, destination, file locations, sessions and what must be confirmed.</summary>
        Task<RestoreAssessment> AssessAsync(RestoreRequest request, CancellationToken cancellationToken);

        /// <summary>Null when the confirmation covers the assessment; else what is still missing.</summary>
        string ValidateConfirmation(RestoreAssessment assessment, RestoreConfirmation confirmation);

        /// <summary>
        /// Checks again, takes the safety backup, restores and verifies the restored database. Never throws for SQL
        /// errors: see the result.
        /// </summary>
        Task<RestoreResult> RestoreAsync(RestoreRequest request, RestoreConfirmation confirmation, IProgress<RestoreProgress> progress, CancellationToken cancellationToken);

        /// <summary>Restores done with the tool on the active server (optionally into one database), newest first.</summary>
        Task<OperationResult<IReadOnlyList<RestoreHistoryRecord>>> ListHistoryAsync(string databaseName, CancellationToken cancellationToken);
    }
}
