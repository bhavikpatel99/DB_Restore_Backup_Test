using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Principal;

namespace DatabaseBackupRestoreTool.Common.Security
{
    /// <summary>The Windows user running the application (basis for audit and roles).</summary>
    public interface ICurrentUserService
    {
        /// <summary>DOMAIN\user form.</summary>
        string UserName { get; }

        /// <summary>User name without domain, for display.</summary>
        string DisplayName { get; }

        string MachineName { get; }

        /// <summary>True when the process runs elevated as a local administrator.</summary>
        bool IsElevatedAdministrator { get; }

        /// <summary>
        /// DOMAIN\group names of the Windows groups in the user's token (used to match group role assignments when the
        /// application database cannot verify the identity itself). Empty when unavailable.
        /// </summary>
        IReadOnlyList<string> GroupNames { get; }
    }

    public sealed class WindowsCurrentUserService : ICurrentUserService
    {
        private readonly Lazy<IReadOnlyList<string>> _groupNames;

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
            _groupNames = new Lazy<IReadOnlyList<string>>(ReadCurrentGroupNames);
        }

        public string UserName { get; }

        public string DisplayName { get; }

        public string MachineName { get; }

        public bool IsElevatedAdministrator { get; }

        /// <summary>Read on first use (translating group SIDs may query a domain controller).</summary>
        public IReadOnlyList<string> GroupNames => _groupNames.Value;

        private static IReadOnlyList<string> ReadCurrentGroupNames()
        {
            try
            {
                using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                {
                    return ReadGroupNames(identity);
                }
            }
            catch (Exception)
            {
                return new string[0];
            }
        }

        /// <summary>Translates the group SIDs of the token to names; groups that cannot be translated are skipped.</summary>
        private static IReadOnlyList<string> ReadGroupNames(WindowsIdentity identity)
        {
            var names = new List<string>();
            if (identity.Groups == null)
            {
                return names;
            }

            foreach (IdentityReference group in identity.Groups)
            {
                try
                {
                    var account = group.Translate(typeof(NTAccount)) as NTAccount;
                    if (account != null && !string.IsNullOrEmpty(account.Value))
                    {
                        names.Add(account.Value);
                    }
                }
                catch (Exception)
                {
                    // SIDs without a name (for example logon-session SIDs) or an unreachable domain controller.
                }
            }

            return names.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }
    }
}
