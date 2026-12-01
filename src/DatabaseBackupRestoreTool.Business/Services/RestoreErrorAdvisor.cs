using System.Collections.Generic;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>Plain-language advice for SQL Server restore errors.</summary>
    public static class RestoreErrorAdvisor
    {
        public static string GetHint(IEnumerable<SqlServerMessage> errors, BackupServerInfo server, string databaseName)
        {
            List<SqlServerMessage> list = (errors ?? Enumerable.Empty<SqlServerMessage>()).ToList();
            string text = string.Join(" ", list.Select(e => e.Message ?? string.Empty));
            string host = server == null || string.IsNullOrEmpty(server.HostName) ? "the SQL Server computer" : server.HostName;
            string account = server == null || string.IsNullOrEmpty(server.ServiceAccount) ? "the SQL Server service account" : "the SQL Server service account (" + server.ServiceAccount + ")";

            if (Has(list, 3101))
            {
                return "Other sessions are using " + databaseName + ". Close them, or select 'Disconnect other users' to end them "
                       + "(their open transactions are rolled back).";
            }

            if (Has(list, 3159))
            {
                return "The tail of the log of " + databaseName + " has not been backed up. Take a log backup of the existing database first, "
                       + "or restore into a new database name. The tool does not discard a log tail for you.";
            }

            if (Has(list, 3154))
            {
                return "The backup is of a different database than the existing " + databaseName + ". Confirm the replacement (WITH REPLACE), or restore into a new database.";
            }

            if (Has(list, 1834) || Has(list, 1802) || Has(list, 5170))
            {
                return "A database file cannot be created because the file is in use by another database or already exists. Choose other file paths.";
            }

            if (Has(list, 3169))
            {
                return "The backup was taken on a newer SQL Server version than this server. Backups can only be restored on the same or a newer version.";
            }

            if (Has(list, 3201) || Has(list, 3013) && text.Contains("Cannot open backup device"))
            {
                if (text.Contains("error 5(") || text.Contains("Access is denied") || text.Contains("ermission denied"))
                {
                    return "Access denied: " + account + " cannot read the backup file on " + host + ". Grant it read permission on the file and folder.";
                }

                return "SQL Server cannot open the backup file on " + host + ". Check the path: it is a path on the SQL Server computer, not on this computer.";
            }

            if (Has(list, 5120) || Has(list, 5123) || Has(list, 5133) || Has(list, 3156))
            {
                return "SQL Server cannot create or open a database file. Check that the folders exist on " + host + " and that " + account
                       + " can write to them, or choose other file paths.";
            }

            if (Has(list, 3257) || text.Contains("error 112(") || text.Contains("No space left"))
            {
                return "There is not enough free disk space on " + host + " for the database files.";
            }

            if (Has(list, 4305) || Has(list, 4326) || Has(list, 4330))
            {
                return "The backup does not follow the backups already restored (log chain / LSN mismatch). Apply the backups in order, starting with the full backup.";
            }

            if (Has(list, 3117))
            {
                return "Differential and log backups can only be applied to a database that was restored WITH NORECOVERY (RESTORING state).";
            }

            if (Has(list, 3187) || Has(list, 3183) || Has(list, 3241) || Has(list, 3266) || Has(list, 3203))
            {
                return "The backup file is damaged or incomplete, or it is not a SQL Server backup. Verify it, or use another backup.";
            }

            if (Has(list, 33111))
            {
                return "The backup is encrypted (or the database uses TDE): the certificate must exist in the master database of this server.";
            }

            if (Has(list, 262) || Has(list, 229) || Has(list, 916) || Has(list, 3110))
            {
                return "The login lacks permission. Restoring a new database needs CREATE DATABASE permission (dbcreator); replacing an existing database needs "
                       + "membership in sysadmin or dbcreator, or ownership of the database.";
            }

            if (Has(list, 3013))
            {
                return "SQL Server stopped the restore. The messages above give the cause.";
            }

            return null;
        }

        private static bool Has(IEnumerable<SqlServerMessage> errors, int number)
        {
            return errors.Any(e => e.Number == number);
        }
    }
}
