using System.Collections.Generic;

namespace DatabaseBackupRestoreTool.Common.Configuration
{
    /// <summary>
    /// Strongly typed application settings. Paths are always absolute after loading.
    /// Instances are created by <see cref="IAppSettingsProvider"/> and registered as a singleton.
    /// </summary>
    public sealed class AppSettings
    {
        /// <summary>Root folder for all local application data (scripts, logs, reports).</summary>
        public string DataRootFolder { get; set; }

        /// <summary>Folder that receives SQL scripts downloaded from Git (DatabaseScripts\Repository\Branch\...).</summary>
        public string ScriptsFolder { get; set; }

        public string LogsFolder { get; set; }

        public string ReportsFolder { get; set; }

        /// <summary>Default SqlCommand timeout for script execution, in seconds.</summary>
        public int DefaultCommandTimeoutSeconds { get; set; } = 300;

        /// <summary>Default connection timeout, in seconds.</summary>
        public int ConnectionTimeoutSeconds { get; set; } = 15;

        public int LogRetentionDays { get; set; } = 30;

        /// <summary>Serilog level name: Verbose, Debug, Information, Warning, Error or Fatal.</summary>
        public string MinimumLogLevel { get; set; } = "Information";

        /// <summary>When false (default) only one instance of the application may run per Windows session.</summary>
        public bool AllowMultipleInstances { get; set; }

        /// <summary>
        /// Case-insensitive name fragments that mark a server or database as production
        /// e.g. "prod", "prd", "live", "production" (see ProductionDetector for the matching rules).
        /// </summary>
        public IReadOnlyList<string> ProductionNamePatterns { get; set; } = new string[0];

        /// <summary>
        /// Connection string of the application's own database (connection profiles, history, audit).
        /// Null or empty when not configured.
        /// </summary>
        public string AppDatabaseConnectionString { get; set; }

        /// <summary>
        /// True when the &lt;connectionStrings&gt; section of the configuration file is encrypted (protected configuration,
        /// for example with "DatabaseBackupRestoreTool.exe /protect-config").
        /// </summary>
        public bool AppDatabaseConnectionStringProtected { get; set; }

        /// <summary>
        /// Role used when the roles cannot be read from the application database (not configured, unavailable or an older
        /// schema). Production operations, restores and the Settings page need roles from the database in any case.
        /// </summary>
        public string OfflineRole { get; set; } = "Developer";
    }
}
