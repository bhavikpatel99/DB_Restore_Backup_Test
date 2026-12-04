using System;

namespace DatabaseBackupRestoreTool.Common.Security
{
    /// <summary>
    /// Application roles, lowest to highest. Each role includes the permissions of the roles below it.
    /// The numeric values equal dbo.AppRole.RoleRank in the application database.
    /// </summary>
    public enum AppRole
    {
        /// <summary>No access resolved (never assigned; used before roles are known).</summary>
        None = 0,

        /// <summary>Dashboard, execution history and reports; report exports.</summary>
        Viewer = 1,

        /// <summary>Viewer, plus profiles, downloads, execution, backups and tests on non-production databases.</summary>
        Developer = 2,

        /// <summary>Developer, plus restores, production operations and the audit log.</summary>
        Dba = 3,

        /// <summary>DBA, plus security policy, role assignments and audit retention.</summary>
        Administrator = 4
    }

    /// <summary>Names of <see cref="AppRole"/> as stored in the application database.</summary>
    public static class AppRoleNames
    {
        public const string Viewer = "Viewer";
        public const string Developer = "Developer";
        public const string Dba = "DBA";
        public const string Administrator = "Administrator";

        public static string ToName(AppRole role)
        {
            switch (role)
            {
                case AppRole.Viewer:
                    return Viewer;
                case AppRole.Developer:
                    return Developer;
                case AppRole.Dba:
                    return Dba;
                case AppRole.Administrator:
                    return Administrator;
                default:
                    return "None";
            }
        }

        /// <summary>Parses a role name (case-insensitive). Returns false for unknown names and for "None".</summary>
        public static bool TryParse(string name, out AppRole role)
        {
            role = AppRole.None;
            string value = name == null ? null : name.Trim();
            if (string.Equals(value, Viewer, StringComparison.OrdinalIgnoreCase))
            {
                role = AppRole.Viewer;
            }
            else if (string.Equals(value, Developer, StringComparison.OrdinalIgnoreCase))
            {
                role = AppRole.Developer;
            }
            else if (string.Equals(value, Dba, StringComparison.OrdinalIgnoreCase))
            {
                role = AppRole.Dba;
            }
            else if (string.Equals(value, Administrator, StringComparison.OrdinalIgnoreCase))
            {
                role = AppRole.Administrator;
            }

            return role != AppRole.None;
        }
    }
}
