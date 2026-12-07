using System.Collections.Generic;
using System.Linq;

namespace DatabaseBackupRestoreTool.Common.Security
{
    /// <summary>Operations that are controlled by the user's <see cref="AppRole"/>.</summary>
    public enum AppPermission
    {
        /// <summary>Execution history, test runs and reports.</summary>
        ViewReports,

        /// <summary>PDF, Excel, CSV and TXT exports.</summary>
        ExportReports,

        /// <summary>Testing connections and switching to saved connection profiles.</summary>
        ConnectToDatabase,

        /// <summary>Creating, changing and deleting connection profiles.</summary>
        ManageConnectionProfiles,

        /// <summary>Saving and deleting repository profiles.</summary>
        ManageRepositories,

        /// <summary>Downloading scripts and changing the execution order.</summary>
        DownloadScripts,

        /// <summary>Running SQL scripts (non-production databases).</summary>
        ExecuteScripts,

        /// <summary>Running test scripts and checks (non-production databases).</summary>
        RunTests,

        /// <summary>Taking backups (non-production databases).</summary>
        CreateBackup,

        /// <summary>Importing data into tables (non-production databases).</summary>
        ImportData,

        /// <summary>Exporting table data and structure to files (production databases need the DBA role).</summary>
        ExportData,

        /// <summary>Running custom queries in the SQL Query Editor (production databases need the DBA role).</summary>
        RunQueries,

        /// <summary>Browsing the structure of databases in the Database Explorer (catalog only, no table data).</summary>
        BrowseDatabases,

        /// <summary>Viewing, searching and exporting table rows in the Database Explorer (production databases need the DBA role).</summary>
        ViewTableData,

        /// <summary>Inserting, changing and deleting table rows in the Database Explorer (production: script-execution policy).</summary>
        EditTableData,

        /// <summary>Restoring backups.</summary>
        RestoreDatabase,

        /// <summary>Any execution, import, backup, restore or test on a production database.</summary>
        ProductionOperations,

        /// <summary>Reading the audit log.</summary>
        ViewAuditLog,

        /// <summary>Changing the security policy and purging the audit log.</summary>
        ManageSettings,

        /// <summary>Assigning roles to Windows accounts and groups.</summary>
        ManageRoles
    }

    /// <summary>The role-permission matrix. Higher roles include every permission of lower roles.</summary>
    public static class RolePermissions
    {
        private static readonly Dictionary<AppPermission, AppRole> Minimum = new Dictionary<AppPermission, AppRole>
        {
            { AppPermission.ViewReports, AppRole.Viewer },
            { AppPermission.ExportReports, AppRole.Viewer },
            { AppPermission.ConnectToDatabase, AppRole.Viewer },
            { AppPermission.ManageConnectionProfiles, AppRole.Developer },
            { AppPermission.ManageRepositories, AppRole.Developer },
            { AppPermission.DownloadScripts, AppRole.Developer },
            { AppPermission.ExecuteScripts, AppRole.Developer },
            { AppPermission.RunTests, AppRole.Developer },
            { AppPermission.CreateBackup, AppRole.Developer },
            { AppPermission.ImportData, AppRole.Developer },
            { AppPermission.ExportData, AppRole.Developer },
            { AppPermission.RunQueries, AppRole.Developer },
            { AppPermission.BrowseDatabases, AppRole.Viewer },
            { AppPermission.ViewTableData, AppRole.Developer },
            { AppPermission.EditTableData, AppRole.Developer },
            { AppPermission.RestoreDatabase, AppRole.Dba },
            { AppPermission.ProductionOperations, AppRole.Dba },
            { AppPermission.ViewAuditLog, AppRole.Dba },
            { AppPermission.ManageSettings, AppRole.Administrator },
            { AppPermission.ManageRoles, AppRole.Administrator }
        };

        /// <summary>Every permission, in declaration order.</summary>
        public static IReadOnlyList<AppPermission> All { get; } = Minimum.Keys.OrderBy(p => (int)p).ToArray();

        /// <summary>The lowest role that has the permission.</summary>
        public static AppRole MinimumRole(AppPermission permission)
        {
            AppRole role;
            return Minimum.TryGetValue(permission, out role) ? role : AppRole.Administrator;
        }

        public static bool Has(AppRole role, AppPermission permission)
        {
            return role != AppRole.None && role >= MinimumRole(permission);
        }

        public static IReadOnlyList<AppPermission> For(AppRole role)
        {
            return All.Where(p => Has(role, p)).ToArray();
        }

        /// <summary>Plain-language description, e.g. "run SQL scripts".</summary>
        public static string Describe(AppPermission permission)
        {
            switch (permission)
            {
                case AppPermission.ViewReports:
                    return "view the execution history and reports";
                case AppPermission.ExportReports:
                    return "export reports";
                case AppPermission.ConnectToDatabase:
                    return "connect to databases";
                case AppPermission.ManageConnectionProfiles:
                    return "save or delete connection profiles";
                case AppPermission.ManageRepositories:
                    return "save or delete repository profiles";
                case AppPermission.DownloadScripts:
                    return "download scripts or change their order";
                case AppPermission.ExecuteScripts:
                    return "execute SQL scripts";
                case AppPermission.RunTests:
                    return "run tests";
                case AppPermission.CreateBackup:
                    return "back up databases";
                case AppPermission.ImportData:
                    return "import data into tables";
                case AppPermission.ExportData:
                    return "export table data to files";
                case AppPermission.RunQueries:
                    return "run custom SQL queries";
                case AppPermission.BrowseDatabases:
                    return "browse database structures";
                case AppPermission.ViewTableData:
                    return "view table data";
                case AppPermission.EditTableData:
                    return "change table data";
                case AppPermission.RestoreDatabase:
                    return "restore databases";
                case AppPermission.ProductionOperations:
                    return "change production databases";
                case AppPermission.ViewAuditLog:
                    return "view the audit log";
                case AppPermission.ManageSettings:
                    return "change the security settings";
                case AppPermission.ManageRoles:
                    return "assign roles";
                default:
                    return permission.ToString();
            }
        }
    }
}
