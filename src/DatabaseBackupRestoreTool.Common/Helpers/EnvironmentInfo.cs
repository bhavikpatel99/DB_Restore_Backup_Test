using System;
using Microsoft.Win32;

namespace DatabaseBackupRestoreTool.Common.Helpers
{
    /// <summary>Information about the machine and runtime the application is running on.</summary>
    public static class EnvironmentInfo
    {
        /// <summary>
        /// Returns the installed .NET Framework 4.x version (for example "4.8.1"), read from the documented
        /// registry key. Returns the CLR version when the registry is unavailable.
        /// </summary>
        public static string GetDotNetFrameworkVersion()
        {
            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32))
                using (RegistryKey ndpKey = baseKey.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full\"))
                {
                    object release = ndpKey == null ? null : ndpKey.GetValue("Release");
                    if (release is int)
                    {
                        return MapReleaseToVersion((int)release);
                    }
                }
            }
            catch (Exception)
            {
                // Registry access can be blocked by policy; fall back to the CLR version below.
            }

            return "CLR " + Environment.Version;
        }

        /// <summary>Maps the NDP "Release" DWORD to a version string (values from Microsoft documentation).</summary>
        public static string MapReleaseToVersion(int release)
        {
            if (release >= 533320) return "4.8.1";
            if (release >= 528040) return "4.8";
            if (release >= 461808) return "4.7.2";
            if (release >= 461308) return "4.7.1";
            if (release >= 460798) return "4.7";
            if (release >= 394802) return "4.6.2";
            return "4.6.1 or earlier (unsupported)";
        }

        public static string GetOperatingSystem()
        {
            return Environment.OSVersion.VersionString + (Environment.Is64BitOperatingSystem ? " (64-bit)" : " (32-bit)");
        }

        public static string GetProcessArchitecture()
        {
            return Environment.Is64BitProcess ? "64-bit process" : "32-bit process";
        }
    }
}
