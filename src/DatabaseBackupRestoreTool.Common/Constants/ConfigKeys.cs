namespace DatabaseBackupRestoreTool.Common.Constants
{
    /// <summary>Keys of the &lt;appSettings&gt; entries read from App.config.</summary>
    public static class ConfigKeys
    {
        public const string DataRootFolder = "DataRootFolder";
        public const string ScriptsFolder = "ScriptsFolder";
        public const string LogsFolder = "LogsFolder";
        public const string ReportsFolder = "ReportsFolder";
        public const string DefaultCommandTimeoutSeconds = "DefaultCommandTimeoutSeconds";
        public const string ConnectionTimeoutSeconds = "ConnectionTimeoutSeconds";
        public const string LogRetentionDays = "LogRetentionDays";
        public const string MinimumLogLevel = "MinimumLogLevel";
        public const string AllowMultipleInstances = "AllowMultipleInstances";
        public const string ProductionNamePatterns = "ProductionNamePatterns";
        public const string OfflineRole = "OfflineRole";
    }
}
