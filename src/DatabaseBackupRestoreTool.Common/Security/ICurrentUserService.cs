using System;
using System.Security.Principal;

namespace DatabaseBackupRestoreTool.Common.Security
{
    /// <summary>The Windows user running the application (basis for audit and, in Phase 10, roles).</summary>
    public interface ICurrentUserService
    {
        /// <summary>DOMAIN\user form.</summary>
        string UserName { get; }

        /// <summary>User name without domain, for display.</summary>
        string DisplayName { get; }

        string MachineName { get; }

        /// <summary>True when the process runs elevated as a local administrator.</summary>
        bool IsElevatedAdministrator { get; }
    }

    public sealed class WindowsCurrentUserService : ICurrentUserService
    {
        public WindowsCurrentUserService()
        {
            string name = null;
            bool elevated = false;
            try
            {
                using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                {
                    name = identity.Name;
                    elevated = new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch (Exception)
            {
                // Not running on Windows or identity unavailable: fall back to environment values.
            }

            UserName = string.IsNullOrEmpty(name) ? Environment.UserDomainName + "\\" + Environment.UserName : name;
            int slash = UserName.LastIndexOf('\\');
            DisplayName = slash >= 0 ? UserName.Substring(slash + 1) : UserName;
            MachineName = Environment.MachineName;
            IsElevatedAdministrator = elevated;
        }

        public string UserName { get; }

        public string DisplayName { get; }

        public string MachineName { get; }

        public bool IsElevatedAdministrator { get; }
    }
}
