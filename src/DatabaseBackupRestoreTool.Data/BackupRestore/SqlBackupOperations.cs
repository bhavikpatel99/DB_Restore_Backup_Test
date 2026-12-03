using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.SqlServer;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Data.BackupRestore
{
    /// <summary>
    /// Backup-related commands on the target SQL Server. Everything runs on the server: file paths are paths on the
    /// SQL Server computer and are written by the SQL Server service account, not by this application.
    /// </summary>
    public interface ISqlBackupOperations
    {
        Task<BackupServerInfo> GetServerInfoAsync(string connectionString, CancellationToken cancellationToken);

        Task<IReadOnlyList<BackupDatabaseItem>> ListDatabasesAsync(string connectionString, CancellationToken cancellationToken);

        /// <summary>Returns null when the database does not exist or is not visible.</summary>
        Task<DatabaseBackupInfo> GetDatabaseInfoAsync(string connectionString, string databaseName, CancellationToken cancellationToken);

        Task<BackupDestinationProbe> ProbeDestinationAsync(string connectionString, string folder, string filePath, CancellationToken cancellationToken);

        /// <summary>Backup history of the database from msdb, newest first. Throws when msdb is not readable.</summary>
        Task<IReadOnlyList<ServerBackupSet>> GetServerHistoryAsync(string connectionString, string databaseName, int top, CancellationToken cancellationToken);

        /// <summary>Runs BACKUP DATABASE / BACKUP LOG. Never throws for SQL errors or cancellation: see the outcome.</summary>
        Task<SqlCommandOutcome> BackupAsync(string connectionString, BackupCommand command, Action<int?, string> onMessage, CancellationToken cancellationToken);

        /// <summary>The msdb record of the backup just written to <paramref name="filePath"/>, or null.</summary>
        Task<ServerBackupSet> FindBackupSetAsync(string connectionString, string databaseName, string filePath, CancellationToken cancellationToken);

        /// <summary>RESTORE VERIFYONLY. Never throws for SQL errors or cancellation.</summary>
        Task<SqlCommandOutcome> VerifyAsync(string connectionString, string filePath, int position, bool checksum, Action<int?, string> onMessage, CancellationToken cancellationToken);
    }

    public sealed class SqlBackupOperations : ISqlBackupOperations
    {
        private const int QueryTimeoutSeconds = 60;
        private static readonly Regex PercentMessage = new Regex(@"^\s*(\d{1,3})\s+percent\s+processed", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        internal const string ServerInfoQuery = @"
SET NOCOUNT ON;
DECLARE @platform nvarchar(60) = N'Windows', @path nvarchar(512) = NULL, @account nvarchar(256) = NULL;
BEGIN TRY
    SELECT TOP (1) @platform = host_platform FROM sys.dm_os_host_info;
END TRY
BEGIN CATCH
    SET @platform = N'Windows';
END CATCH;
SET @path = CAST(SERVERPROPERTY(N'InstanceDefaultBackupPath') AS nvarchar(512));
IF @path IS NULL AND @platform = N'Windows'
BEGIN
    BEGIN TRY
        EXEC master.dbo.xp_instance_regread N'HKEY_LOCAL_MACHINE', N'Software\Microsoft\MSSQLServer\MSSQLServer', N'BackupDirectory', @path OUTPUT;
    END TRY
    BEGIN CATCH
        SET @path = NULL;
    END CATCH;
END;
BEGIN TRY
    SELECT TOP (1) @account = service_account FROM sys.dm_server_services WHERE servicename LIKE N'SQL Server (%';
END TRY
BEGIN CATCH
    SET @account = NULL;
END CATCH;
SELECT
    ServerName         = CAST(@@SERVERNAME AS nvarchar(256)),
    HostName           = CAST(SERVERPROPERTY(N'ComputerNamePhysicalNetBIOS') AS nvarchar(256)),
    HostPlatform       = @platform,
    DefaultBackupPath  = @path,
    ServiceAccount     = @account,
    Edition            = CAST(SERVERPROPERTY(N'Edition') AS nvarchar(128)),
    EngineEdition      = CAST(SERVERPROPERTY(N'EngineEdition') AS int),
    ProductVersion     = CAST(SERVERPROPERTY(N'ProductVersion') AS nvarchar(128)),
    CompressionDefault = (SELECT CAST(value_in_use AS int) FROM sys.configurations WHERE name = N'backup compression default'),
    IsSysAdmin         = CAST(CASE WHEN IS_SRVROLEMEMBER(N'sysadmin') = 1 THEN 1 ELSE 0 END AS bit);";

        internal const string ListDatabasesQuery = @"
SET NOCOUNT ON;
SELECT name, state_desc, recovery_model_desc, IsSystem = CAST(CASE WHEN database_id <= 4 THEN 1 ELSE 0 END AS bit)
FROM sys.databases
WHERE name <> N'tempdb'
ORDER BY CASE WHEN database_id <= 4 THEN 1 ELSE 0 END, name;";

        internal const string DatabaseInfoQuery = @"
SET NOCOUNT ON;
SELECT d.name, d.state_desc, d.recovery_model_desc, d.is_read_only,
       IsSystem           = CAST(CASE WHEN d.database_id <= 4 THEN 1 ELSE 0 END AS bit),
       DataAllocatedBytes = (SELECT SUM(CAST(mf.size AS bigint)) * 8192 FROM sys.master_files AS mf WHERE mf.database_id = d.database_id AND mf.type = 0),
       LogAllocatedBytes  = (SELECT SUM(CAST(mf.size AS bigint)) * 8192 FROM sys.master_files AS mf WHERE mf.database_id = d.database_id AND mf.type = 1),
       HasDifferentialBase = CAST(CASE WHEN EXISTS (SELECT 1 FROM sys.master_files AS mf WHERE mf.database_id = d.database_id
                                                    AND mf.type = 0 AND mf.differential_base_lsn IS NOT NULL) THEN 1 ELSE 0 END AS bit),
       HasLogChain        = CAST(CASE WHEN rs.last_log_backup_lsn IS NOT NULL THEN 1 ELSE 0 END AS bit),
       CanBackupDatabase  = HAS_PERMS_BY_NAME(d.name, N'DATABASE', N'BACKUP DATABASE'),
       CanBackupLog       = HAS_PERMS_BY_NAME(d.name, N'DATABASE', N'BACKUP LOG')
FROM sys.databases AS d
LEFT JOIN sys.database_recovery_status AS rs ON rs.database_id = d.database_id
WHERE d.name = @DatabaseName;";

        internal const string LastBackupsQuery = @"
SET NOCOUNT ON;
DECLARE @offset int = DATEDIFF(MINUTE, GETDATE(), GETUTCDATE());
SELECT type, LastFinishUtc = DATEADD(MINUTE, @offset, MAX(backup_finish_date))
FROM msdb.dbo.backupset
WHERE database_name = @DatabaseName AND is_copy_only = 0
GROUP BY type;";

        internal const string UsedSpaceQuery = @"
SET NOCOUNT ON;
SELECT DataUsedBytes = SUM(CASE WHEN type = 0 THEN CAST(FILEPROPERTY(name, 'SpaceUsed') AS bigint) ELSE 0 END) * 8192 FROM sys.database_files;
SELECT LogUsedBytes = CAST(used_log_space_in_bytes AS bigint) FROM sys.dm_db_log_space_usage;";

        internal const string FileExistsQuery = @"
SET NOCOUNT ON;
DECLARE @r TABLE (FileExists int, IsDirectory int, ParentExists int);
INSERT INTO @r EXEC master.dbo.xp_fileexist @Path;
SELECT TOP (1) FileExists, IsDirectory, ParentExists FROM @r;";

        internal const string VolumesQuery = @"
SET NOCOUNT ON;
DECLARE @v TABLE (Volume nvarchar(512), FreeBytes bigint);
BEGIN TRY
    INSERT INTO @v SELECT DISTINCT vs.volume_mount_point, CAST(vs.available_bytes AS bigint)
    FROM sys.master_files AS mf CROSS APPLY sys.dm_os_volume_stats(mf.database_id, mf.file_id) AS vs;
END TRY
BEGIN CATCH
END CATCH;
BEGIN TRY
    INSERT INTO @v SELECT fixed_drive_path, CAST(free_space_in_bytes AS bigint) FROM sys.dm_os_enumerate_fixed_drives;
END TRY
BEGIN CATCH
END CATCH;
SELECT Volume, FreeBytes = MIN(FreeBytes) FROM @v WHERE Volume IS NOT NULL GROUP BY Volume;";

        internal const string HistoryQuery = @"
SET NOCOUNT ON;
DECLARE @offset int = DATEDIFF(MINUTE, GETDATE(), GETUTCDATE());
SELECT TOP (@Top)
       b.backup_set_id, b.type, StartUtc = DATEADD(MINUTE, @offset, b.backup_start_date), FinishUtc = DATEADD(MINUTE, @offset, b.backup_finish_date),
       b.backup_size, b.compressed_backup_size, b.is_copy_only, b.has_backup_checksums, b.is_damaged, b.position, b.name, b.user_name,
       m.physical_device_name, m.device_type, b.first_lsn, b.last_lsn, b.database_backup_lsn
FROM msdb.dbo.backupset AS b
JOIN msdb.dbo.backupmediafamily AS m ON m.media_set_id = b.media_set_id
WHERE b.database_name = @DatabaseName
ORDER BY b.backup_finish_date DESC, b.backup_set_id DESC;";

        internal const string FindBackupSetQuery = @"
SET NOCOUNT ON;
DECLARE @offset int = DATEDIFF(MINUTE, GETDATE(), GETUTCDATE());
SELECT TOP (1)
       b.backup_set_id, b.type, StartUtc = DATEADD(MINUTE, @offset, b.backup_start_date), FinishUtc = DATEADD(MINUTE, @offset, b.backup_finish_date),
       b.backup_size, b.compressed_backup_size, b.is_copy_only, b.has_backup_checksums, b.is_damaged, b.position, b.name, b.user_name,
       m.physical_device_name, m.device_type, b.first_lsn, b.last_lsn, b.database_backup_lsn
FROM msdb.dbo.backupset AS b
JOIN msdb.dbo.backupmediafamily AS m ON m.media_set_id = b.media_set_id
WHERE b.database_name = @DatabaseName AND m.physical_device_name = @Path
ORDER BY b.backup_set_id DESC;";

        public async Task<BackupServerInfo> GetServerInfoAsync(string connectionString, CancellationToken cancellationToken)
        {
            using (SqlConnection connection = await OpenAsync(connectionString, null, cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = Command(connection, ServerInfoQuery))
            using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
            {
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    throw new InvalidOperationException("The server returned no information.");
                }

                int? engineEdition = reader.GetNullableInt32("EngineEdition");
                string platform = reader.GetNullableString("HostPlatform");
                return new BackupServerInfo
                {
                    ServerName = reader.GetNullableString("ServerName"),
                    HostName = reader.GetNullableString("HostName"),
                    Platform = string.Equals(platform, "Linux", StringComparison.OrdinalIgnoreCase) ? ServerHostPlatform.Linux : ServerHostPlatform.Windows,
                    DefaultBackupFolder = NullIfEmpty(reader.GetNullableString("DefaultBackupPath")),
                    ServiceAccount = NullIfEmpty(reader.GetNullableString("ServiceAccount")),
                    Edition = reader.GetNullableString("Edition"),
                    EngineEdition = engineEdition,
                    ProductVersion = reader.GetNullableString("ProductVersion"),
                    // 2 Standard, 3 Enterprise/Developer, 8 Managed Instance support compression; 4 Express does not.
                    SupportsCompression = engineEdition == 2 || engineEdition == 3 || engineEdition == 8,
                    CompressionDefault = reader.GetNullableInt32("CompressionDefault") == 1,
                    // 5 Azure SQL Database and 8 Managed Instance cannot back up to disk.
                    SupportsDiskBackups = engineEdition != 5 && engineEdition != 8,
                    IsSysAdmin = reader.GetBoolean(reader.GetOrdinal("IsSysAdmin"))
                };
            }
        }

        public async Task<IReadOnlyList<BackupDatabaseItem>> ListDatabasesAsync(string connectionString, CancellationToken cancellationToken)
        {
            var databases = new List<BackupDatabaseItem>();
            using (SqlConnection connection = await OpenAsync(connectionString, null, cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = Command(connection, ListDatabasesQuery))
            using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
            {
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    databases.Add(new BackupDatabaseItem
                    {
                        Name = reader.GetNullableString("name"),
                        State = reader.GetNullableString("state_desc"),
                        RecoveryModel = reader.GetNullableString("recovery_model_desc"),
                        IsSystem = reader.GetBoolean(reader.GetOrdinal("IsSystem"))
                    });
                }
            }

            return databases;
        }

        public async Task<DatabaseBackupInfo> GetDatabaseInfoAsync(string connectionString, string databaseName, CancellationToken cancellationToken)
        {
            Guard.NotNullOrWhiteSpace(databaseName, nameof(databaseName));
            DatabaseBackupInfo info;
            using (SqlConnection connection = await OpenAsync(connectionString, null, cancellationToken).ConfigureAwait(false))
            {
                using (SqlCommand command = Command(connection, DatabaseInfoQuery))
                {
                    command.AddInput("@DatabaseName", SqlDbType.NVarChar, databaseName, 128);
                    using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                    {
                        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            return null;
                        }

                        info = new DatabaseBackupInfo
                        {
                            Name = reader.GetNullableString("name"),
                            State = reader.GetNullableString("state_desc"),
                            RecoveryModel = reader.GetNullableString("recovery_model_desc"),
                            IsReadOnly = reader.GetBoolean(reader.GetOrdinal("is_read_only")),
                            IsSystem = reader.GetBoolean(reader.GetOrdinal("IsSystem")),
                            DataAllocatedBytes = GetNullableInt64(reader, "DataAllocatedBytes"),
                            LogAllocatedBytes = GetNullableInt64(reader, "LogAllocatedBytes"),
                            HasDifferentialBase = reader.GetBoolean(reader.GetOrdinal("HasDifferentialBase")),
                            HasLogChain = reader.GetBoolean(reader.GetOrdinal("HasLogChain")),
                            CanBackupDatabase = ToBool(reader.GetNullableInt32("CanBackupDatabase")),
                            CanBackupLog = ToBool(reader.GetNullableInt32("CanBackupLog"))
                        };
                    }
                }

                try
                {
                    using (SqlCommand command = Command(connection, LastBackupsQuery))
                    {
                        command.AddInput("@DatabaseName", SqlDbType.NVarChar, databaseName, 128);
                        using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                        {
                            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                            {
                                DateTime? finished = reader.GetNullableDateTime("LastFinishUtc");
                                switch (reader.GetNullableString("type"))
                                {
                                    case "D": info.LastFullUtc = finished; break;
                                    case "I": info.LastDifferentialUtc = finished; break;
                                    case "L": info.LastLogUtc = finished; break;
                                }
                            }
                        }
                    }

                    info.HistoryVisible = true;
                }
                catch (SqlException)
                {
                    info.HistoryVisible = false;
                }
            }

            // Used space needs a connection in the database itself; without access the allocated sizes are used.
            try
            {
                using (SqlConnection connection = await OpenAsync(connectionString, databaseName, cancellationToken).ConfigureAwait(false))
                using (SqlCommand command = Command(connection, UsedSpaceQuery))
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        info.DataUsedBytes = GetNullableInt64(reader, "DataUsedBytes");
                    }

                    if (await reader.NextResultAsync(cancellationToken).ConfigureAwait(false) && await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        info.LogUsedBytes = GetNullableInt64(reader, "LogUsedBytes");
                    }
                }
            }
            catch (SqlException)
            {
                // No access to the database: estimates use the allocated sizes.
            }

            return info;
        }

        public async Task<BackupDestinationProbe> ProbeDestinationAsync(string connectionString, string folder, string filePath, CancellationToken cancellationToken)
        {
            var probe = new BackupDestinationProbe();
            using (SqlConnection connection = await OpenAsync(connectionString, null, cancellationToken).ConfigureAwait(false))
            {
                try
                {
                    int[] folderState = await FileExistsAsync(connection, folder, cancellationToken).ConfigureAwait(false);
                    probe.FolderExists = folderState != null && folderState[1] == 1;
                    if (!string.IsNullOrEmpty(filePath))
                    {
                        int[] fileState = await FileExistsAsync(connection, filePath, cancellationToken).ConfigureAwait(false);
                        probe.FileExists = fileState != null && (fileState[0] == 1 || fileState[1] == 1);
                    }
                }
                catch (SqlException ex)
                {
                    probe.FolderExists = null;
                    probe.FileExists = null;
                    probe.Problem = "SQL Server could not check the folder (" + ex.Message + ")";
                }

                try
                {
                    using (SqlCommand command = Command(connection, VolumesQuery))
                    using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                    {
                        var volumes = new List<KeyValuePair<string, long>>();
                        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            long? free = GetNullableInt64(reader, "FreeBytes");
                            string volume = reader.GetNullableString("Volume");
                            if (free.HasValue && !string.IsNullOrEmpty(volume))
                            {
                                volumes.Add(new KeyValuePair<string, long>(volume, free.Value));
                            }
                        }

                        KeyValuePair<string, long>? match = MatchVolume(folder, volumes);
                        if (match.HasValue)
                        {
                            probe.Volume = match.Value.Key;
                            probe.FreeBytes = match.Value.Value;
                        }
                    }
                }
                catch (SqlException)
                {
                    // Free space is unknown without VIEW SERVER STATE.
                }
            }

            return probe;
        }

        public async Task<IReadOnlyList<ServerBackupSet>> GetServerHistoryAsync(string connectionString, string databaseName, int top, CancellationToken cancellationToken)
        {
            var sets = new List<ServerBackupSet>();
            using (SqlConnection connection = await OpenAsync(connectionString, null, cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = Command(connection, HistoryQuery))
            {
                command.AddInput("@DatabaseName", SqlDbType.NVarChar, databaseName, 128);
                command.AddInput("@Top", SqlDbType.Int, Math.Max(1, Math.Min(top, 1000)));
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        sets.Add(ReadBackupSet(reader));
                    }
                }
            }

            return sets;
        }

        public async Task<ServerBackupSet> FindBackupSetAsync(string connectionString, string databaseName, string filePath, CancellationToken cancellationToken)
        {
            using (SqlConnection connection = await OpenAsync(connectionString, null, cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = Command(connection, FindBackupSetQuery))
            {
                command.AddInput("@DatabaseName", SqlDbType.NVarChar, databaseName, 128);
                command.AddInput("@Path", SqlDbType.NVarChar, filePath, 260);
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? ReadBackupSet(reader) : null;
                }
            }
        }

        public Task<SqlCommandOutcome> BackupAsync(string connectionString, BackupCommand command, Action<int?, string> onMessage, CancellationToken cancellationToken)
        {
            Guard.NotNull(command, nameof(command));
            return RunAsync(connectionString, BuildBackupStatement(command), c =>
            {
                c.Parameters.Add(new SqlParameter("@Database", SqlDbType.NVarChar, 128) { Value = command.DatabaseName });
                c.Parameters.Add(new SqlParameter("@Path", SqlDbType.NVarChar, 260) { Value = command.FilePath });
                c.Parameters.Add(new SqlParameter("@Name", SqlDbType.NVarChar, 128) { Value = Truncate(command.Name ?? command.DatabaseName, 128) });
                c.Parameters.Add(new SqlParameter("@Description", SqlDbType.NVarChar, 255) { Value = (object)Truncate(command.Description, 255) ?? DBNull.Value });
            }, onMessage, cancellationToken);
        }

        public Task<SqlCommandOutcome> VerifyAsync(string connectionString, string filePath, int position, bool checksum, Action<int?, string> onMessage, CancellationToken cancellationToken)
        {
            string sql = "RESTORE VERIFYONLY FROM DISK = @Path WITH FILE = @Position" + (checksum ? ", CHECKSUM" : string.Empty) + ", STATS = 10;";
            return RunAsync(connectionString, sql, c =>
            {
                c.Parameters.Add(new SqlParameter("@Path", SqlDbType.NVarChar, 260) { Value = filePath });
                c.Parameters.Add(new SqlParameter("@Position", SqlDbType.Int) { Value = Math.Max(1, position) });
            }, onMessage, cancellationToken);
        }

        /// <summary>
        /// The statement uses variables for the database, path, name and description (no concatenated values); only
        /// fixed option keywords vary.
        /// </summary>
        internal static string BuildBackupStatement(BackupCommand command)
        {
            var options = new List<string>();
            if (command.Type == BackupType.Differential)
            {
                options.Add("DIFFERENTIAL");
            }

            if (command.CopyOnly)
            {
                options.Add("COPY_ONLY");
            }

            if (command.Compression.HasValue)
            {
                options.Add(command.Compression.Value ? "COMPRESSION" : "NO_COMPRESSION");
            }

            options.Add(command.Checksum ? "CHECKSUM" : "NO_CHECKSUM");
            options.Add("NAME = @Name");
            options.Add("DESCRIPTION = @Description");
            options.Add("STATS = " + Math.Max(1, Math.Min(command.StatsPercent, 50)).ToString(CultureInfo.InvariantCulture));
            return (command.Type == BackupType.Log ? "BACKUP LOG @Database" : "BACKUP DATABASE @Database")
                   + " TO DISK = @Path WITH " + string.Join(", ", options) + ";";
        }

        internal static int? ParsePercent(string message)
        {
            Match match = PercentMessage.Match(message ?? string.Empty);
            int value;
            return match.Success && int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out value) ? Math.Min(100, value) : (int?)null;
        }

        internal static KeyValuePair<string, long>? MatchVolume(string folder, IEnumerable<KeyValuePair<string, long>> volumes)
        {
            if (string.IsNullOrEmpty(folder))
            {
                return null;
            }

            bool windows = folder.Length >= 2 && folder[1] == ':';
            StringComparison comparison = windows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            string path = folder.EndsWith("/", StringComparison.Ordinal) || folder.EndsWith("\\", StringComparison.Ordinal) ? folder : folder + (windows ? "\\" : "/");
            KeyValuePair<string, long>? best = null;
            foreach (KeyValuePair<string, long> volume in volumes)
            {
                string mount = volume.Key;
                if (!mount.EndsWith("/", StringComparison.Ordinal) && !mount.EndsWith("\\", StringComparison.Ordinal))
                {
                    mount += windows ? "\\" : "/";
                }

                if (path.StartsWith(mount, comparison) && (best == null || mount.Length > best.Value.Key.Length))
                {
                    best = new KeyValuePair<string, long>(mount, volume.Value);
                }
            }

            return best;
        }

        internal static async Task<SqlCommandOutcome> RunAsync(string connectionString, string sql, Action<SqlCommand> parameters, Action<int?, string> onMessage, CancellationToken cancellationToken)
        {
            var outcome = new SqlCommandOutcome();
            var reportedErrors = new List<SqlServerMessage>();
            Stopwatch stopwatch = Stopwatch.StartNew();

            // With FireInfoMessageEventOnUserErrors, SqlClient raises messages as they arrive (live STATS progress);
            // otherwise they are queued until the command ends. Errors up to severity 16 then also arrive here
            // instead of as an exception, so they are collected and turned into a failed outcome.
            SqlInfoMessageEventHandler handler = (sender, e) =>
            {
                foreach (SqlError error in e.Errors)
                {
                    if (error.Class > 10)
                    {
                        lock (reportedErrors)
                        {
                            reportedErrors.Add(new SqlServerMessage { Number = error.Number, Severity = error.Class, State = error.State, LineNumber = error.LineNumber, Procedure = error.Procedure, Message = error.Message });
                        }
                    }
                    else if (onMessage != null)
                    {
                        onMessage(ParsePercent(error.Message), error.Message);
                    }
                }
            };

            var builder = new SqlConnectionStringBuilder(connectionString) { Pooling = false };
            using (var connection = new SqlConnection(builder.ConnectionString))
            {
                try
                {
                    await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                    connection.FireInfoMessageEventOnUserErrors = true;
                    connection.InfoMessage += handler;
                    using (SqlCommand command = connection.CreateCommand())
                    using (cancellationToken.Register(() => TryCancel(command)))
                    {
                        command.CommandText = sql;
                        command.CommandTimeout = 0;
                        parameters(command);

                        // The token is deliberately not passed: SqlClient's own token handling does not stop a running
                        // BACKUP/RESTORE on the server, while SqlCommand.Cancel (registered above) aborts it at once.
                        await command.ExecuteNonQueryAsync(CancellationToken.None).ConfigureAwait(false);
                    }

                    lock (reportedErrors)
                    {
                        if (reportedErrors.Count > 0)
                        {
                            outcome.Errors = reportedErrors.ToList();
                            outcome.Error = reportedErrors[0];
                            outcome.Cancelled = cancellationToken.IsCancellationRequested;
                        }
                        else
                        {
                            // Completed without errors (a cancellation that came too late does not undo it).
                            outcome.Succeeded = true;
                        }
                    }
                }
                catch (SqlException ex)
                {
                    var errors = new List<SqlServerMessage>();
                    lock (reportedErrors)
                    {
                        errors.AddRange(reportedErrors);
                    }

                    foreach (SqlError error in ex.Errors)
                    {
                        errors.Add(new SqlServerMessage { Number = error.Number, Severity = error.Class, State = error.State, LineNumber = error.LineNumber, Procedure = error.Procedure, Message = error.Message });
                    }

                    outcome.Errors = errors;
                    outcome.Error = errors.Count > 0 ? errors[0] : new SqlServerMessage { Number = ex.Number, Severity = ex.Class, Message = ex.Message };
                    outcome.Cancelled = cancellationToken.IsCancellationRequested;
                }
                catch (OperationCanceledException)
                {
                    outcome.Cancelled = true;
                }
                catch (InvalidOperationException ex)
                {
                    outcome.Error = new SqlServerMessage { Severity = 20, Message = ex.Message };
                    outcome.Errors = new[] { outcome.Error };
                    outcome.Cancelled = cancellationToken.IsCancellationRequested;
                }
                finally
                {
                    connection.InfoMessage -= handler;
                    stopwatch.Stop();
                    outcome.Duration = stopwatch.Elapsed;
                }
            }

            if (outcome.Cancelled)
            {
                outcome.Error = new SqlServerMessage { Severity = 11, Message = "Cancelled by the user." };
                outcome.Errors = new[] { outcome.Error };
            }

            return outcome;
        }

        private static void TryCancel(SqlCommand command)
        {
            try
            {
                command.Cancel();
            }
            catch (InvalidOperationException)
            {
                // Already completed.
            }
            catch (SqlException)
            {
                // The server could not be told; the token still ends the wait.
            }
        }

        internal static async Task<int[]> FileExistsAsync(SqlConnection connection, string path, CancellationToken cancellationToken)
        {
            using (SqlCommand command = Command(connection, FileExistsQuery))
            {
                command.AddInput("@Path", SqlDbType.NVarChar, path, 512);
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        return null;
                    }

                    return new[] { reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2) };
                }
            }
        }

        internal static async Task<SqlConnection> OpenAsync(string connectionString, string database, CancellationToken cancellationToken)
        {
            var builder = new SqlConnectionStringBuilder(connectionString);
            if (!string.IsNullOrEmpty(database))
            {
                builder.InitialCatalog = database;

                // A pooled connection would stay open in the database after use and block restores of it (error 3101).
                builder.Pooling = string.Equals(database, "master", StringComparison.OrdinalIgnoreCase);
            }

            var connection = new SqlConnection(builder.ConnectionString);
            try
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                return connection;
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        internal static SqlCommand Command(SqlConnection connection, string sql)
        {
            SqlCommand command = connection.CreateCommand();
            command.CommandType = CommandType.Text;
            command.CommandText = sql;
            command.CommandTimeout = QueryTimeoutSeconds;
            return command;
        }

        private static ServerBackupSet ReadBackupSet(SqlDataReader reader)
        {
            string type = reader.GetNullableString("type");
            return new ServerBackupSet
            {
                BackupSetId = GetNullableInt64(reader, "backup_set_id") ?? 0,
                Type = type == "I" ? BackupType.Differential : type == "L" ? BackupType.Log : BackupType.Full,
                StartUtc = reader.GetNullableDateTime("StartUtc"),
                FinishUtc = reader.GetNullableDateTime("FinishUtc"),
                SizeBytes = GetNullableInt64(reader, "backup_size"),
                CompressedSizeBytes = GetNullableInt64(reader, "compressed_backup_size"),
                IsCopyOnly = GetBool(reader, "is_copy_only"),
                HasChecksums = GetBool(reader, "has_backup_checksums"),
                IsDamaged = GetBool(reader, "is_damaged"),
                Position = reader.GetNullableInt32("position") ?? 1,
                Name = reader.GetNullableString("name"),
                UserName = reader.GetNullableString("user_name"),
                DevicePath = reader.GetNullableString("physical_device_name"),
                DeviceType = reader.GetNullableInt32("device_type") ?? 2,
                FirstLsn = GetNullableDecimal(reader, "first_lsn"),
                LastLsn = GetNullableDecimal(reader, "last_lsn"),
                DatabaseBackupLsn = GetNullableDecimal(reader, "database_backup_lsn")
            };
        }

        internal static long? GetNullableInt64(SqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? (long?)null : Convert.ToInt64(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
        }

        internal static decimal? GetNullableDecimal(SqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? (decimal?)null : Convert.ToDecimal(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
        }

        internal static bool GetBool(SqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);
            return !reader.IsDBNull(ordinal) && Convert.ToBoolean(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
        }

        private static bool? ToBool(int? value)
        {
            return value.HasValue ? value.Value == 1 : (bool?)null;
        }

        private static string NullIfEmpty(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static string Truncate(string value, int length)
        {
            return value == null || value.Length <= length ? value : value.Substring(0, length);
        }
    }
}
