using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>
    /// Rules for backup folders and file names. The folder is a path on the SQL Server computer, so its syntax
    /// follows the server's operating system (Windows: D:\Backups or \\server\share\folder; Linux: /var/opt/mssql/backup).
    /// </summary>
    public static class BackupPathRules
    {
        public const int MaxPathLength = 259;
        public const int MaxFileNameLength = 128;

        private static readonly Regex WindowsDrivePath = new Regex(@"^[A-Za-z]:\\", RegexOptions.Compiled);
        private static readonly Regex WindowsUncPath = new Regex(@"^\\\\[^\\/:*?""<>|]+\\[^\\/:*?""<>|]+", RegexOptions.Compiled);
        private static readonly char[] WindowsInvalid = { '<', '>', '"', '|', '?', '*', '/' };
        private static readonly char[] LinuxInvalid = { '"', '*', '?', '\\', '<', '>', '|', '`', '$' };
        private static readonly char[] FileNameInvalid = { '\\', '/', ':', '*', '?', '"', '<', '>', '|', '`', '$', '\'' };

        /// <summary>Checks a folder on the SQL Server computer. Returns null when valid, else the reason.</summary>
        public static string ValidateFolder(string folder, ServerHostPlatform platform)
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                return "Enter the backup folder (a folder on the SQL Server computer).";
            }

            if (folder != folder.Trim())
            {
                return "The folder must not start or end with spaces.";
            }

            if (folder.Any(char.IsControl))
            {
                return "The folder contains invalid characters.";
            }

            if (folder.Length > MaxPathLength - 40)
            {
                return "The folder path is too long.";
            }

            if (platform == ServerHostPlatform.Windows)
            {
                if (!WindowsDrivePath.IsMatch(folder) && !WindowsUncPath.IsMatch(folder))
                {
                    return "Use a full path on the SQL Server computer, for example D:\\Backups, or a network share such as \\\\fileserver\\backups.";
                }

                string rest = folder.StartsWith(@"\\", StringComparison.Ordinal) ? folder.Substring(2) : folder.Substring(3);
                if (rest.IndexOfAny(WindowsInvalid) >= 0 || rest.Contains(":"))
                {
                    return "The folder contains characters that are not allowed in Windows paths (< > \" | ? * / :).";
                }

                if (rest.Split('\\').Any(segment => segment == ".." || segment == "."))
                {
                    return "Relative segments ('.' or '..') are not allowed.";
                }

                return null;
            }

            if (!folder.StartsWith("/", StringComparison.Ordinal))
            {
                return "SQL Server runs on Linux: use a full path such as /var/opt/mssql/backup.";
            }

            if (folder.IndexOfAny(LinuxInvalid) >= 0)
            {
                return "The folder contains characters that are not allowed (\" * ? \\ < > | ` $).";
            }

            if (folder.Split('/').Any(segment => segment == ".." || segment == "."))
            {
                return "Relative segments ('.' or '..') are not allowed.";
            }

            return null;
        }

        /// <summary>Checks a backup file name (no folders). Returns null when valid, else the reason.</summary>
        public static string ValidateFileName(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return "Enter a backup file name.";
            }

            if (fileName != fileName.Trim() || fileName.Any(char.IsControl) || fileName.IndexOfAny(FileNameInvalid) >= 0)
            {
                return "The file name contains characters that are not allowed (\\ / : * ? \" < > | ' ` $).";
            }

            if (fileName.Length > MaxFileNameLength)
            {
                return "The file name is too long (at most " + MaxFileNameLength + " characters).";
            }

            if (fileName.StartsWith(".", StringComparison.Ordinal) || fileName.EndsWith(".", StringComparison.Ordinal))
            {
                return "The file name must not start or end with a dot.";
            }

            string extension = System.IO.Path.GetExtension(fileName).ToLowerInvariant();
            if (extension != ".bak" && extension != ".trn")
            {
                return "Use the extension .bak (database backups) or .trn (log backups).";
            }

            return null;
        }

        /// <summary>Joins a server folder and a file name with the server's separator.</summary>
        public static string Combine(string folder, string fileName, ServerHostPlatform platform)
        {
            char separator = platform == ServerHostPlatform.Windows ? '\\' : '/';
            string trimmed = folder.TrimEnd('\\', '/');
            if (trimmed.Length == 0 || (platform == ServerHostPlatform.Windows && trimmed.Length == 2 && trimmed[1] == ':'))
            {
                trimmed = platform == ServerHostPlatform.Windows ? trimmed : string.Empty;
            }

            return trimmed + separator + fileName;
        }

        /// <summary>
        /// &lt;Database&gt;_&lt;yyyyMMdd_HHmmss&gt;_&lt;Kind&gt;.bak, for example RecruitmentDB_20261129_131500_PreExecution.bak.
        /// Log backups use .trn.
        /// </summary>
        public static string BuildFileName(string databaseName, BackupType type, BackupPurpose purpose, DateTime localTime)
        {
            string kind = purpose == BackupPurpose.PreExecution ? "PreExecution"
                : purpose == BackupPurpose.PreRestore ? "PreRestore"
                : type == BackupType.Differential ? "Diff"
                : type == BackupType.Log ? "Log"
                : "Full";
            string name = SanitizeDatabaseName(databaseName);
            return string.Format(CultureInfo.InvariantCulture, "{0}_{1:yyyyMMdd_HHmmss}_{2}.{3}", name, localTime, kind, type == BackupType.Log ? "trn" : "bak");
        }

        internal static string SanitizeDatabaseName(string databaseName)
        {
            var builder = new StringBuilder();
            foreach (char c in databaseName ?? string.Empty)
            {
                builder.Append(char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_');
            }

            string name = builder.ToString().Trim('_');
            if (name.Length == 0)
            {
                name = "Database";
            }

            return name.Length > 80 ? name.Substring(0, 80) : name;
        }
    }
}
