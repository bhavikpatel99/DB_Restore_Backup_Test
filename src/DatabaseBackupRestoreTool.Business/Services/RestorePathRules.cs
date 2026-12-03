using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>
    /// Rules for restore paths and database names. Paths are paths on the SQL Server computer, so their syntax follows the
    /// server's operating system.
    /// </summary>
    public static class RestorePathRules
    {
        public const int MaxDatabaseNameLength = 128;

        private static readonly string[] SystemDatabases = { "master", "model", "msdb", "tempdb", "distribution" };
        private static readonly char[] FileNameInvalid = { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };

        public static bool IsSystemDatabase(string name)
        {
            return SystemDatabases.Contains((name ?? string.Empty).Trim(), StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>Checks the name of the database to restore into. Returns null when valid, else the reason.</summary>
        public static string ValidateDatabaseName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "Enter or select the destination database.";
            }

            if (name != name.Trim())
            {
                return "The database name must not start or end with spaces.";
            }

            if (name.Length > MaxDatabaseNameLength)
            {
                return "The database name is too long (at most " + MaxDatabaseNameLength + " characters).";
            }

            if (name.Any(char.IsControl) || name.IndexOfAny(new[] { '[', ']', '\'', '"' }) >= 0)
            {
                return "The database name contains characters that are not allowed ([ ] ' \" or control characters).";
            }

            if (IsSystemDatabase(name))
            {
                return name + " is a system database. The tool never restores system databases.";
            }

            return null;
        }

        /// <summary>Checks a full file path on the SQL Server computer (backup file or database file).</summary>
        public static string ValidateFilePath(string path, ServerHostPlatform platform, string what)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return "Enter the " + what + " (a full path on the SQL Server computer).";
            }

            char separator = platform == ServerHostPlatform.Windows ? '\\' : '/';
            int slash = path.LastIndexOf(separator);
            if (slash <= 0 || slash == path.Length - 1)
            {
                return platform == ServerHostPlatform.Windows
                    ? "The " + what + " must be a full path such as D:\\Backups\\RecruitmentDB.bak (on the SQL Server computer)."
                    : "SQL Server runs on Linux: the " + what + " must be a full path such as /var/opt/mssql/backup/RecruitmentDB.bak.";
            }

            string folder = path.Substring(0, slash);
            if (platform == ServerHostPlatform.Windows && folder.Length == 2 && folder[1] == ':')
            {
                folder += "\\";
            }

            string folderError = BackupPathRules.ValidateFolder(folder, platform);
            if (folderError != null)
            {
                return folderError.Replace("backup folder", what);
            }

            string fileName = path.Substring(slash + 1);
            if (fileName != fileName.Trim() || fileName.Any(char.IsControl) || fileName.IndexOfAny(FileNameInvalid) >= 0)
            {
                return "The file name in the " + what + " contains characters that are not allowed.";
            }

            return path.Length > BackupPathRules.MaxPathLength ? "The " + what + " is too long." : null;
        }

        /// <summary>Folder part of a server path (null when there is none).</summary>
        public static string FolderOf(string path, ServerHostPlatform platform)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            int slash = path.LastIndexOf(platform == ServerHostPlatform.Windows ? '\\' : '/');
            if (slash <= 0)
            {
                return null;
            }

            string folder = path.Substring(0, slash);
            return platform == ServerHostPlatform.Windows && folder.Length == 2 && folder[1] == ':' ? folder + "\\" : folder;
        }

        /// <summary>
        /// Proposed path of a database file of the restored database, named after the destination:
        /// first data file &lt;Db&gt;.mdf, log &lt;Db&gt;_log.ldf, others &lt;Db&gt;_&lt;logical name&gt;.ndf / .ldf, FILESTREAM &lt;Db&gt;_&lt;logical name&gt;.
        /// </summary>
        public static string ProposeFilePath(string folder, string databaseName, BackupFileEntry file, bool firstOfType, ServerHostPlatform platform)
        {
            string db = BackupPathRules.SanitizeDatabaseName(databaseName);
            string logical = BackupPathRules.SanitizeDatabaseName(file.LogicalName);
            string name;
            switch (file.FileType)
            {
                case "L":
                    name = firstOfType ? db + "_log" + Extension(file, ".ldf") : db + "_" + logical + Extension(file, ".ldf");
                    break;
                case "D":
                    name = firstOfType ? db + Extension(file, ".mdf") : db + "_" + logical + Extension(file, ".ndf");
                    break;
                default:
                    name = db + "_" + logical;
                    break;
            }

            return BackupPathRules.Combine(folder, name, platform);
        }

        private static string Extension(BackupFileEntry file, string fallback)
        {
            string original = file.PhysicalName ?? string.Empty;
            int slash = Math.Max(original.LastIndexOf('\\'), original.LastIndexOf('/'));
            string name = original.Substring(slash + 1);
            int dot = name.LastIndexOf('.');
            string extension = dot > 0 ? name.Substring(dot).ToLowerInvariant() : null;
            return extension == ".mdf" || extension == ".ndf" || extension == ".ldf" ? extension : fallback;
        }

        /// <summary>&lt;Source&gt;_Test, or &lt;Source&gt;_Test2, _Test3... when the name is taken.</summary>
        public static string SuggestTestName(string sourceDatabase, IEnumerable<string> existingDatabases)
        {
            string source = string.IsNullOrWhiteSpace(sourceDatabase) ? "Restored" : sourceDatabase.Trim();
            if (source.EndsWith("_Test", StringComparison.OrdinalIgnoreCase))
            {
                source = source.Substring(0, source.Length - 5);
            }

            var taken = new HashSet<string>(existingDatabases ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            for (int i = 1; i < 100; i++)
            {
                string candidate = source + "_Test" + (i == 1 ? string.Empty : i.ToString(CultureInfo.InvariantCulture));
                if (candidate.Length > MaxDatabaseNameLength)
                {
                    candidate = candidate.Substring(candidate.Length - MaxDatabaseNameLength);
                }

                if (!taken.Contains(candidate))
                {
                    return candidate;
                }
            }

            return source + "_Test_" + DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        }

        /// <summary>Major version of a SQL Server product version such as 16.0.4135.4 (null when unknown).</summary>
        public static int? MajorVersion(string productVersion)
        {
            if (string.IsNullOrEmpty(productVersion))
            {
                return null;
            }

            int dot = productVersion.IndexOf('.');
            int major;
            return int.TryParse(dot > 0 ? productVersion.Substring(0, dot) : productVersion, NumberStyles.None, CultureInfo.InvariantCulture, out major) ? major : (int?)null;
        }

        /// <summary>Product name of a SQL Server major version, for messages.</summary>
        public static string VersionName(int? major)
        {
            switch (major)
            {
                case 10: return "SQL Server 2008";
                case 11: return "SQL Server 2012";
                case 12: return "SQL Server 2014";
                case 13: return "SQL Server 2016";
                case 14: return "SQL Server 2017";
                case 15: return "SQL Server 2019";
                case 16: return "SQL Server 2022";
                case 17: return "SQL Server 2025";
                default: return major.HasValue ? "SQL Server version " + major.Value : "an unknown SQL Server version";
            }
        }
    }
}
