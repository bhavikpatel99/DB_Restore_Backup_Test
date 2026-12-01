using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.SqlServer;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Data.BackupRestore
{
    /// <summary>
    /// Restore-related commands on the target SQL Server. Backup files are read by the SQL Server service from paths on
    /// the SQL Server computer. All statements run in the master database; every value is a parameter.
    /// </summary>
    public interface ISqlRestoreOperations
    {
        /// <summary>The instance's default folders for data and log files (either can be null).</summary>
        Task<KeyValuePair<string, string>> GetDefaultFoldersAsync(string connectionString, CancellationToken cancellationToken);

        /// <summary>RESTORE HEADERONLY: the backup sets in the file. Throws SqlException when the file cannot be read.</summary>
        Task<IReadOnlyList<BackupSetHeader>> ReadHeadersAsync(string connectionString, string filePath, CancellationToken cancellationToken);

        /// <summary>RESTORE FILELISTONLY: the database files of one backup set.</summary>
        Task<IReadOnlyList<BackupFileEntry>> ReadFileListAsync(string connectionString, string filePath, int position, CancellationToken cancellationToken);

        /// <summary>Files of every database on the server (sys.master_files). Throws when not visible.</summary>
        Task<IReadOnlyList<ServerDatabaseFile>> GetServerFilesAsync(string connectionString, CancellationToken cancellationToken);

        /// <summary>Whether each path exists on the SQL Server computer (null: could not be checked).</summary>
        Task<IDictionary<string, bool?>> FilesExistAsync(string connectionString, IEnumerable<string> paths, CancellationToken cancellationToken);

        /// <summary>Other sessions using the database, or null when not visible (needs VIEW SERVER STATE).</summary>
        Task<int?> CountSessionsAsync(string connectionString, string databaseName, CancellationToken cancellationToken);

        /// <summary>
        /// Runs RESTORE DATABASE / RESTORE LOG. With <paramref name="disconnectUsers"/>, the database is first set to
        /// SINGLE_USER WITH ROLLBACK IMMEDIATE in the same batch. Never throws for SQL errors or cancellation.
        /// </summary>
        Task<SqlCommandOutcome> RestoreAsync(string connectionString, RestoreCommand command, bool disconnectUsers, Action<int?, string> onMessage, CancellationToken cancellationToken);

        /// <summary>Sets an existing, online database back to MULTI_USER (after a failed restore that disconnected users).</summary>
        Task<bool> SetMultiUserAsync(string connectionString, string databaseName, CancellationToken cancellationToken);

        /// <summary>State, size, tables, rows and orphaned users of a database; null when it does not exist.</summary>
        Task<RestoredDatabaseSummary> GetSummaryAsync(string connectionString, string databaseName, CancellationToken cancellationToken);

        /// <summary>DBCC CHECKDB WITH NO_INFOMSGS, ALL_ERRORMSGS. Never throws for SQL errors or cancellation.</summary>
        Task<SqlCommandOutcome> CheckDatabaseAsync(string connectionString, string databaseName, Action<int?, string> onMessage, CancellationToken cancellationToken);
    }

    public sealed class SqlRestoreOperations : ISqlRestoreOperations
    {
        internal const string DefaultFoldersQuery = @"
SET NOCOUNT ON;
SELECT DataPath = CAST(SERVERPROPERTY(N'InstanceDefaultDataPath') AS nvarchar(512)),
       LogPath  = CAST(SERVERPROPERTY(N'InstanceDefaultLogPath') AS nvarchar(512)),
       MasterData = (SELECT TOP (1) physical_name FROM sys.master_files WHERE database_id = 1 AND type = 0 ORDER BY file_id),
       MasterLog  = (SELECT TOP (1) physical_name FROM sys.master_files WHERE database_id = 1 AND type = 1 ORDER BY file_id);";

        internal const string ServerFilesQuery = @"
SET NOCOUNT ON;
SELECT DatabaseName = DB_NAME(database_id), name, physical_name,
       FileType = CASE type WHEN 0 THEN 'D' WHEN 1 THEN 'L' WHEN 2 THEN 'F' ELSE 'S' END,
       SizeBytes = CAST(size AS bigint) * 8192
FROM sys.master_files
ORDER BY database_id, file_id;";

        internal const string SessionsQuery = @"
SET NOCOUNT ON;
SELECT COUNT(*) FROM sys.dm_exec_sessions WHERE database_id = DB_ID(@Database) AND session_id <> @@SPID;";

        internal const string MultiUserStatement = @"
SET NOCOUNT ON;
IF DB_ID(@Database) IS NOT NULL
   AND CAST(DATABASEPROPERTYEX(@Database, 'Status') AS nvarchar(60)) = N'ONLINE'
   AND CAST(DATABASEPROPERTYEX(@Database, 'UserAccess') AS nvarchar(60)) <> N'MULTI_USER'
BEGIN
    DECLARE @sql nvarchar(400) = N'ALTER DATABASE ' + QUOTENAME(@Database) + N' SET MULTI_USER;';
    EXEC sys.sp_executesql @sql;
    SELECT 1;
END
ELSE
    SELECT 0;";

        /// <summary>The name is quoted with QUOTENAME inside dynamic SQL; it is never concatenated by the application.</summary>
        internal const string SingleUserPrefix = @"IF @DisconnectUsers = 1 AND DB_ID(@Database) IS NOT NULL
   AND CAST(DATABASEPROPERTYEX(@Database, 'Status') AS nvarchar(60)) = N'ONLINE'
BEGIN
    DECLARE @singleUser nvarchar(400) = N'ALTER DATABASE ' + QUOTENAME(@Database) + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE;';
    EXEC sys.sp_executesql @singleUser;
END;
";

        internal const string SummaryQuery = @"
SET NOCOUNT ON;
SELECT d.state_desc, d.user_access_desc, d.recovery_model_desc, d.is_read_only, d.compatibility_level,
       SizeBytes = (SELECT SUM(CAST(mf.size AS bigint)) * 8192 FROM sys.master_files AS mf WHERE mf.database_id = d.database_id)
FROM sys.databases AS d
WHERE d.name = @Database;";

        internal const string ContentQuery = @"
SET NOCOUNT ON;
SELECT UserTables = (SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped = 0),
       TotalRows  = (SELECT SUM(CAST(p.rows AS bigint)) FROM sys.partitions AS p
                     JOIN sys.tables AS t ON t.object_id = p.object_id
                     WHERE p.index_id IN (0, 1) AND t.is_ms_shipped = 0);
SELECT dp.name
FROM sys.database_principals AS dp
LEFT JOIN sys.server_principals AS sp ON sp.sid = dp.sid
WHERE dp.type IN ('S', 'U', 'G') AND dp.authentication_type = 1 AND dp.principal_id > 4 AND sp.sid IS NULL
ORDER BY dp.name;";

        public async Task<KeyValuePair<string, string>> GetDefaultFoldersAsync(string connectionString, CancellationToken cancellationToken)
        {
            using (SqlConnection connection = await SqlBackupOperations.OpenAsync(connectionString, "master", cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = SqlBackupOperations.Command(connection, DefaultFoldersQuery))
            using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
            {
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    return new KeyValuePair<string, string>(null, null);
                }

                string data = Trim(reader.GetNullableString("DataPath")) ?? FolderOf(reader.GetNullableString("MasterData"));
                string log = Trim(reader.GetNullableString("LogPath")) ?? FolderOf(reader.GetNullableString("MasterLog")) ?? data;
                return new KeyValuePair<string, string>(data, log);
            }
        }

        public async Task<IReadOnlyList<BackupSetHeader>> ReadHeadersAsync(string connectionString, string filePath, CancellationToken cancellationToken)
        {
            Guard.NotNullOrWhiteSpace(filePath, nameof(filePath));
            var headers = new List<BackupSetHeader>();
            using (SqlConnection connection = await SqlBackupOperations.OpenAsync(connectionString, "master", cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = SqlBackupOperations.Command(connection, "RESTORE HEADERONLY FROM DISK = @Path;"))
            {
                command.CommandTimeout = 300;
                command.AddInput("@Path", SqlDbType.NVarChar, filePath, 260);
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    var columns = Columns(reader);
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        headers.Add(ReadHeader(reader, columns));
                    }
                }
            }

            return headers;
        }

        public async Task<IReadOnlyList<BackupFileEntry>> ReadFileListAsync(string connectionString, string filePath, int position, CancellationToken cancellationToken)
        {
            var files = new List<BackupFileEntry>();
            using (SqlConnection connection = await SqlBackupOperations.OpenAsync(connectionString, "master", cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = SqlBackupOperations.Command(connection, "RESTORE FILELISTONLY FROM DISK = @Path WITH FILE = @Position;"))
            {
                command.CommandTimeout = 300;
                command.AddInput("@Path", SqlDbType.NVarChar, filePath, 260);
                command.AddInput("@Position", SqlDbType.Int, Math.Max(1, position));
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    var columns = Columns(reader);
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        files.Add(new BackupFileEntry
                        {
                            LogicalName = Text(reader, columns, "LogicalName"),
                            PhysicalName = Text(reader, columns, "PhysicalName"),
                            FileType = Text(reader, columns, "Type"),
                            FileGroupName = Text(reader, columns, "FileGroupName"),
                            SizeBytes = Int64(reader, columns, "Size") ?? 0,
                            FileId = Int64(reader, columns, "FileId") ?? 0
                        });
                    }
                }
            }

            return files;
        }

        public async Task<IReadOnlyList<ServerDatabaseFile>> GetServerFilesAsync(string connectionString, CancellationToken cancellationToken)
        {
            var files = new List<ServerDatabaseFile>();
            using (SqlConnection connection = await SqlBackupOperations.OpenAsync(connectionString, "master", cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = SqlBackupOperations.Command(connection, ServerFilesQuery))
            using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
            {
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    files.Add(new ServerDatabaseFile
                    {
                        DatabaseName = reader.GetNullableString("DatabaseName"),
                        LogicalName = reader.GetNullableString("name"),
                        PhysicalName = reader.GetNullableString("physical_name"),
                        FileType = reader.GetNullableString("FileType"),
                        SizeBytes = SqlBackupOperations.GetNullableInt64(reader, "SizeBytes") ?? 0
                    });
                }
            }

            return files;
        }

        public async Task<IDictionary<string, bool?>> FilesExistAsync(string connectionString, IEnumerable<string> paths, CancellationToken cancellationToken)
        {
            var result = new Dictionary<string, bool?>(StringComparer.Ordinal);
            using (SqlConnection connection = await SqlBackupOperations.OpenAsync(connectionString, "master", cancellationToken).ConfigureAwait(false))
            {
                foreach (string path in paths)
                {
                    if (string.IsNullOrEmpty(path) || result.ContainsKey(path))
                    {
                        continue;
                    }

                    try
                    {
                        int[] state = await SqlBackupOperations.FileExistsAsync(connection, path, cancellationToken).ConfigureAwait(false);
                        result[path] = state == null ? (bool?)null : state[0] == 1 || state[1] == 1;
                    }
                    catch (SqlException)
                    {
                        result[path] = null;
                    }
                }
            }

            return result;
        }

        public async Task<int?> CountSessionsAsync(string connectionString, string databaseName, CancellationToken cancellationToken)
        {
            // Idle pooled connections of this application are not "other users": they are closed before counting.
            SqlConnection.ClearAllPools();
            try
            {
                using (SqlConnection connection = await SqlBackupOperations.OpenAsync(connectionString, "master", cancellationToken).ConfigureAwait(false))
                using (SqlCommand command = SqlBackupOperations.Command(connection, SessionsQuery))
                {
                    command.AddInput("@Database", SqlDbType.NVarChar, databaseName, 128);
                    object value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                    return value == null || value is DBNull ? (int?)null : Convert.ToInt32(value, CultureInfo.InvariantCulture);
                }
            }
            catch (SqlException)
            {
                return null;
            }
        }

        public Task<SqlCommandOutcome> RestoreAsync(string connectionString, RestoreCommand command, bool disconnectUsers, Action<int?, string> onMessage, CancellationToken cancellationToken)
        {
            Guard.NotNull(command, nameof(command));
            Guard.NotNullOrWhiteSpace(command.DatabaseName, nameof(command.DatabaseName));

            // Idle pooled connections of this application to the database would block the restore (error 3101).
            SqlConnection.ClearAllPools();

            string sql = SingleUserPrefix + BuildRestoreStatement(command);
            return SqlBackupOperations.RunAsync(Master(connectionString), sql, c =>
            {
                c.Parameters.Add(new SqlParameter("@Database", SqlDbType.NVarChar, 128) { Value = command.DatabaseName });
                c.Parameters.Add(new SqlParameter("@Path", SqlDbType.NVarChar, 260) { Value = command.FilePath });
                c.Parameters.Add(new SqlParameter("@Position", SqlDbType.Int) { Value = Math.Max(1, command.Position) });
                c.Parameters.Add(new SqlParameter("@DisconnectUsers", SqlDbType.Bit) { Value = disconnectUsers });
                for (int i = 0; i < command.Moves.Count; i++)
                {
                    c.Parameters.Add(new SqlParameter("@Logical" + i.ToString(CultureInfo.InvariantCulture), SqlDbType.NVarChar, 128) { Value = command.Moves[i].Key });
                    c.Parameters.Add(new SqlParameter("@Physical" + i.ToString(CultureInfo.InvariantCulture), SqlDbType.NVarChar, 260) { Value = command.Moves[i].Value });
                }
            }, onMessage, cancellationToken);
        }

        /// <summary>
        /// RESTORE DATABASE|LOG @Database FROM DISK = @Path WITH FILE = @Position, MOVE @Logical0 TO @Physical0, ...
        /// Values are variables; only fixed option keywords vary.
        /// </summary>
        internal static string BuildRestoreStatement(RestoreCommand command)
        {
            var options = new List<string> { "FILE = @Position" };
            for (int i = 0; i < command.Moves.Count; i++)
            {
                string n = i.ToString(CultureInfo.InvariantCulture);
                options.Add("MOVE @Logical" + n + " TO @Physical" + n);
            }

            if (command.Replace)
            {
                options.Add("REPLACE");
            }

            options.Add(command.Recovery ? "RECOVERY" : "NORECOVERY");
            if (command.Checksum)
            {
                options.Add("CHECKSUM");
            }

            options.Add("STATS = " + Math.Max(1, Math.Min(command.StatsPercent, 50)).ToString(CultureInfo.InvariantCulture));
            var sql = new StringBuilder();
            sql.Append(command.Type == BackupType.Log ? "RESTORE LOG @Database" : "RESTORE DATABASE @Database");
            sql.Append(" FROM DISK = @Path WITH ").Append(string.Join(", ", options)).Append(';');
            return sql.ToString();
        }

        public async Task<bool> SetMultiUserAsync(string connectionString, string databaseName, CancellationToken cancellationToken)
        {
            using (SqlConnection connection = await SqlBackupOperations.OpenAsync(connectionString, "master", cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = SqlBackupOperations.Command(connection, MultiUserStatement))
            {
                command.AddInput("@Database", SqlDbType.NVarChar, databaseName, 128);
                object value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                return value != null && !(value is DBNull) && Convert.ToInt32(value, CultureInfo.InvariantCulture) == 1;
            }
        }

        public async Task<RestoredDatabaseSummary> GetSummaryAsync(string connectionString, string databaseName, CancellationToken cancellationToken)
        {
            RestoredDatabaseSummary summary;
            using (SqlConnection connection = await SqlBackupOperations.OpenAsync(connectionString, "master", cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = SqlBackupOperations.Command(connection, SummaryQuery))
            {
                command.AddInput("@Database", SqlDbType.NVarChar, databaseName, 128);
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        return null;
                    }

                    summary = new RestoredDatabaseSummary
                    {
                        State = reader.GetNullableString("state_desc"),
                        UserAccess = reader.GetNullableString("user_access_desc"),
                        RecoveryModel = reader.GetNullableString("recovery_model_desc"),
                        IsReadOnly = SqlBackupOperations.GetBool(reader, "is_read_only"),
                        CompatibilityLevel = reader.GetNullableInt32("compatibility_level"),
                        SizeBytes = SqlBackupOperations.GetNullableInt64(reader, "SizeBytes")
                    };
                }
            }

            if (!string.Equals(summary.State, "ONLINE", StringComparison.OrdinalIgnoreCase))
            {
                return summary;
            }

            try
            {
                using (SqlConnection connection = await SqlBackupOperations.OpenAsync(connectionString, databaseName, cancellationToken).ConfigureAwait(false))
                using (SqlCommand command = SqlBackupOperations.Command(connection, ContentQuery))
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        summary.UserTables = reader.GetNullableInt32("UserTables");
                        summary.TotalRows = SqlBackupOperations.GetNullableInt64(reader, "TotalRows") ?? 0;
                    }

                    var orphaned = new List<string>();
                    if (await reader.NextResultAsync(cancellationToken).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            orphaned.Add(reader.GetString(0));
                        }
                    }

                    summary.OrphanedUsers = orphaned;
                }
            }
            catch (SqlException)
            {
                // No access to the restored database (the login is not a user in it): content counts stay unknown.
            }

            return summary;
        }

        public Task<SqlCommandOutcome> CheckDatabaseAsync(string connectionString, string databaseName, Action<int?, string> onMessage, CancellationToken cancellationToken)
        {
            return SqlBackupOperations.RunAsync(Master(connectionString), "DBCC CHECKDB (@Database) WITH NO_INFOMSGS, ALL_ERRORMSGS;", c =>
            {
                c.Parameters.Add(new SqlParameter("@Database", SqlDbType.NVarChar, 128) { Value = databaseName });
            }, onMessage, cancellationToken);
        }

        // ------------------------------------------------------------------ helpers

        private static string Master(string connectionString)
        {
            return new SqlConnectionStringBuilder(connectionString) { InitialCatalog = "master" }.ConnectionString;
        }

        /// <summary>Column names of the result (HEADERONLY / FILELISTONLY columns differ between SQL Server versions).</summary>
        private static Dictionary<string, int> Columns(SqlDataReader reader)
        {
            var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < reader.FieldCount; i++)
            {
                columns[reader.GetName(i)] = i;
            }

            return columns;
        }

        internal static BackupSetHeader ReadHeader(IDataRecord reader, IDictionary<string, int> columns)
        {
            return new BackupSetHeader
            {
                Position = (int)(Int64(reader, columns, "Position") ?? 1),
                Type = MapBackupType(Int64(reader, columns, "BackupType")),
                TypeDescription = Text(reader, columns, "BackupTypeDescription"),
                DatabaseName = Text(reader, columns, "DatabaseName"),
                ServerName = Text(reader, columns, "ServerName"),
                MachineName = Text(reader, columns, "MachineName"),
                BackupName = Text(reader, columns, "BackupName"),
                Description = Text(reader, columns, "BackupDescription"),
                UserName = Text(reader, columns, "UserName"),
                StartDate = Date(reader, columns, "BackupStartDate"),
                FinishDate = Date(reader, columns, "BackupFinishDate"),
                SizeBytes = Int64(reader, columns, "BackupSize"),
                CompressedSizeBytes = Int64(reader, columns, "CompressedBackupSize"),
                FirstLsn = Decimal(reader, columns, "FirstLSN"),
                LastLsn = Decimal(reader, columns, "LastLSN"),
                CheckpointLsn = Decimal(reader, columns, "CheckpointLSN"),
                DatabaseBackupLsn = Decimal(reader, columns, "DatabaseBackupLSN"),
                RecoveryModel = Text(reader, columns, "RecoveryModel"),
                CompatibilityLevel = (int?)Int64(reader, columns, "CompatibilityLevel"),
                SoftwareVersionMajor = (int?)Int64(reader, columns, "SoftwareVersionMajor"),
                SoftwareVersionMinor = (int?)Int64(reader, columns, "SoftwareVersionMinor"),
                SoftwareVersionBuild = (int?)Int64(reader, columns, "SoftwareVersionBuild"),
                Collation = Text(reader, columns, "Collation"),
                HasChecksums = Bool(reader, columns, "HasBackupChecksums"),
                IsCopyOnly = Bool(reader, columns, "IsCopyOnly"),
                IsDamaged = Bool(reader, columns, "IsDamaged"),
                IsSnapshot = Bool(reader, columns, "IsSnapshot"),
                HasIncompleteMetadata = Bool(reader, columns, "HasIncompleteMetaData"),
                IsEncrypted = !string.IsNullOrEmpty(Text(reader, columns, "EncryptorThumbprint"))
                              || !string.IsNullOrEmpty(Text(reader, columns, "KeyAlgorithm"))
            };
        }

        /// <summary>HEADERONLY BackupType: 1 database, 2 log, 5 differential database; 4, 6, 7, 8 are file/partial backups.</summary>
        internal static BackupType? MapBackupType(long? code)
        {
            switch (code)
            {
                case 1: return BackupType.Full;
                case 2: return BackupType.Log;
                case 5: return BackupType.Differential;
                default: return null;
            }
        }

        private static object Value(IDataRecord reader, IDictionary<string, int> columns, string name)
        {
            int ordinal;
            if (!columns.TryGetValue(name, out ordinal) || reader.IsDBNull(ordinal))
            {
                return null;
            }

            return reader.GetValue(ordinal);
        }

        private static string Text(IDataRecord reader, IDictionary<string, int> columns, string name)
        {
            object value = Value(reader, columns, name);
            if (value == null)
            {
                return null;
            }

            byte[] bytes = value as byte[];
            if (bytes != null)
            {
                return bytes.Length == 0 ? null : BitConverter.ToString(bytes);
            }

            string text = Convert.ToString(value, CultureInfo.InvariantCulture);
            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }

        private static long? Int64(IDataRecord reader, IDictionary<string, int> columns, string name)
        {
            object value = Value(reader, columns, name);
            return value == null ? (long?)null : Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }

        private static decimal? Decimal(IDataRecord reader, IDictionary<string, int> columns, string name)
        {
            object value = Value(reader, columns, name);
            return value == null ? (decimal?)null : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
        }

        private static DateTime? Date(IDataRecord reader, IDictionary<string, int> columns, string name)
        {
            object value = Value(reader, columns, name);
            return value is DateTime ? (DateTime)value : (DateTime?)null;
        }

        private static bool Bool(IDataRecord reader, IDictionary<string, int> columns, string name)
        {
            object value = Value(reader, columns, name);
            return value != null && Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }

        /// <summary>Trims spaces and a trailing separator (SERVERPROPERTY returns "/var/opt/mssql/data/", "D:\\Data\\").</summary>
        internal static string Trim(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            string trimmed = value.Trim();
            while (trimmed.Length > 1 && (trimmed.EndsWith("/", StringComparison.Ordinal) || trimmed.EndsWith("\\", StringComparison.Ordinal))
                   && !(trimmed.Length == 3 && trimmed[1] == ':'))
            {
                trimmed = trimmed.Substring(0, trimmed.Length - 1);
            }

            return trimmed;
        }

        /// <summary>Folder part of a server path, with its trailing separator removed.</summary>
        internal static string FolderOf(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            int slash = Math.Max(path.LastIndexOf('\\'), path.LastIndexOf('/'));
            return slash <= 0 ? null : path.Substring(0, slash);
        }
    }
}
