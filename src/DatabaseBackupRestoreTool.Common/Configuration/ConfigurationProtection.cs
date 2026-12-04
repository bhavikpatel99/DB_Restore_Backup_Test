using System;
using System.Configuration;

namespace DatabaseBackupRestoreTool.Common.Configuration
{
    /// <summary>
    /// Protected configuration for the &lt;connectionStrings&gt; section of the application's configuration file
    /// (DatabaseBackupRestoreTool.exe.config). The section is encrypted with Windows DPAPI
    /// (DataProtectionConfigurationProvider, machine scope): any user of this computer can run the tool, but the
    /// file is useless on another computer. Used when the application database needs SQL Server authentication.
    /// </summary>
    public static class ConfigurationProtection
    {
        public const string ProviderName = "DataProtectionConfigurationProvider";
        public const string SectionName = "connectionStrings";

        /// <summary>True when the running application's &lt;connectionStrings&gt; section is encrypted. False on any error.</summary>
        public static bool IsConnectionStringsSectionProtected()
        {
            try
            {
                System.Configuration.Configuration configuration = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                ConfigurationSection section = configuration.GetSection(SectionName);
                return section != null && section.SectionInformation.IsProtected;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Full path of the running application's configuration file, or null when it cannot be determined.</summary>
        public static string GetConfigurationFilePath()
        {
            try
            {
                return ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None).FilePath;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Encrypts (or, with <paramref name="protect"/> false, decrypts) the &lt;connectionStrings&gt; section of the
        /// configuration file of <paramref name="exePath"/>. Needs write access to the file (normally an elevated prompt).
        /// Returns a message describing what was done.
        /// </summary>
        public static string SetConnectionStringsProtection(string exePath, bool protect)
        {
            System.Configuration.Configuration configuration = ConfigurationManager.OpenExeConfiguration(exePath);
            ConfigurationSection section = configuration.GetSection(SectionName);
            if (section == null)
            {
                return "The configuration file has no <connectionStrings> section.";
            }

            if (section.SectionInformation.IsProtected == protect)
            {
                return protect ? "The <connectionStrings> section is already encrypted." : "The <connectionStrings> section is not encrypted.";
            }

            if (protect)
            {
                section.SectionInformation.ProtectSection(ProviderName);
            }
            else
            {
                section.SectionInformation.UnprotectSection();
            }

            section.SectionInformation.ForceSave = true;
            configuration.Save(ConfigurationSaveMode.Modified);
            return (protect ? "Encrypted" : "Decrypted") + " the <connectionStrings> section of " + configuration.FilePath + ".";
        }
    }
}
