using System.Collections.Generic;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>Plain-language advice for SQL Server backup and verification errors.</summary>
    public static class BackupErrorAdvisor
    {
        public static string GetHint(IEnumerable<SqlServerMessage> errors, BackupServerInfo server, string folder)
        {
            List<SqlServerMessage> list = (errors ?? Enumerable.Empty<SqlServerMessage>()).ToList();
            string text = string.Join(" ", list.Select(e => e.Message ?? string.Empty));
            string host = server == null || string.IsNullOrEmpty(server.HostName) ? "the SQL Server computer" : server.HostName;
            string account = server == null || string.IsNullOrEmpty(server.ServiceAccount) ? "the SQL Server service account" : "the SQL Server service account (" + server.ServiceAccount + ")";

            if (Has(list, 3201) || Has(list, 3013) && text.Contains("Cannot open backup device"))
            {
                if (text.Contains("error 5(") || text.Contains("Access is denied") || text.Contains("ermission denied"))
                {
                    return "Access denied: " + account + " has no write permission on " + folder + " on " + host
                           + ". Grant it Modify permission on the folder, or choose another folder.";
                }

                if (text.Contains("error 3(") || text.Contains("error 2(") || text.Contains("No such file or directory") || text.Contains("cannot find the path"))
                {
                    return "The folder " + folder + " does not exist on " + host + ". Remember that the path is on the SQL Server computer, not on this computer.";
                }

                return "SQL Server cannot create the file in " + folder + " on " + host + ". Check the folder and that " + account + " can write to it.";
            }

            if (text.Contains("error 112(") || text.Contains("not enough space") || text.Contains("No space left"))
            {
                return "The disk is full on " + host + ". Free some space or choose a folder on another volume.";
            }

            if (Has(list, 4214))
            {
                return "No full backup exists yet, so there is no log chain. Take a full backup first.";
            }

            if (Has(list, 4208))
            {
                return "The database uses the SIMPLE recovery model, which has no log backups. Use full or differential backups.";
            }

            if (Has(list, 3035))
            {
                return "A differential backup needs a full (not copy-only) backup as its base. Take a full backup first.";
            }

            if (Has(list, 262) || Has(list, 229) || Has(list, 916))
            {
                return "The login lacks permission. Backups need BACKUP DATABASE / BACKUP LOG permission (db_backupoperator, db_owner or sysadmin); "
                       + "verification needs CREATE DATABASE permission.";
            }

            if (Has(list, 3241) || Has(list, 3266) || Has(list, 3183))
            {
                return "The file is not a valid backup of this kind, or it is damaged.";
            }

            if (Has(list, 3007) || Has(list, 3254))
            {
                return "The backup set or file was not found on the server.";
            }

            return null;
        }

        private static bool Has(IEnumerable<SqlServerMessage> errors, int number)
        {
            return errors.Any(e => e.Number == number);
        }
    }
}
